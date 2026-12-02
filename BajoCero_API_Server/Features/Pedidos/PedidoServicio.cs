using System.Text.Json;
using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Features.Ventas;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Pedidos;

public sealed class PedidoServicio(BajoCeroDbContext db, AuditoriaService auditoria, VentaServicio ventas)
{
    private static readonly string[] Modalidades = ["domicilio", "retiro"];

    public async Task<Resultado<object>> CotizarAsync(int clienteId, CrearPedidoRequest request, CancellationToken ct)
    {
        var modalidad = request.Modalidad?.Trim().ToLowerInvariant();
        if (!Modalidades.Contains(modalidad)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["modalidad"] = ["Usa domicilio o retiro."] });
        var lines = request.Lineas ?? [];
        if (lines.Count == 0 || lines.Any(l => l.FormatoId is null or <= 0 || l.CantidadPaquetes is null or <= 0)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["Incluye formatos y cantidades mayores que cero."] });
        if (lines.GroupBy(l => l.FormatoId).Any(g => g.Count() > 1)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["No repitas formatos."] });
        var formats = await db.FormatosPaquete.Include(f => f.Producto).Where(f => lines.Select(l => l.FormatoId!.Value).Contains(f.FormatoId) && f.Estado == "activo" && f.Producto.Estado == "activo").ToDictionaryAsync(f => f.FormatoId, ct);
        if (formats.Count != lines.Count) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["Un formato no existe o no está habilitado para venta."] });
        var resultLines = new List<object>(); decimal subtotal = 0m;
        foreach (var line in lines)
        {
            var f = formats[line.FormatoId!.Value];
            var price = f.PrecioPaquete ?? f.Producto.Precio; var amount = line.CantidadPaquetes!.Value * price; subtotal += amount;
            var available = await db.StocksLote.Where(s => s.FormatoId == f.FormatoId && s.Lote.Estado != "no_apto" && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= Reloj.Hoy))
                .SumAsync(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta), ct) ?? 0;
            resultLines.Add(new { f.FormatoId, formato = f.Nombre, productoId = f.ProductoId, producto = f.Producto.Nombre, cantidadPaquetes = line.CantidadPaquetes, precioUnitario = price, importe = amount, paquetesDisponibles = available });
        }
        decimal shipping = 0m; int? tariffId = null;
        if (modalidad == "domicilio")
        {
            if (request.DireccionId is null) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["direccionId"] = ["Es obligatoria para entrega a domicilio."] });
            var address = await db.DireccionesCliente.FirstOrDefaultAsync(d => d.DireccionId == request.DireccionId && d.ClienteId == clienteId && d.Estado == "activa", ct);
            if (address?.ZonaId is null) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["direccionId"] = ["La dirección debe pertenecer al cliente y tener una zona asignada."] });
            var zone = await db.ZonasCobertura.FirstOrDefaultAsync(z => z.ZonaId == address.ZonaId && z.Estado == "activa", ct);
            if (zone is null || !ContienePunto(zone.Limites, (double)address.Longitud, (double)address.Latitud)) return Resultado<object>.Conflicto("fuera_cobertura", "La ubicación está fuera de cobertura activa. Puedes elegir retiro en el local.");
            var tariff = await db.TarifasEnvio.Where(t => t.ZonaId == zone.ZonaId && t.Estado == "activa" && t.FechaInicio <= Reloj.Hoy && (t.FechaFin == null || t.FechaFin >= Reloj.Hoy)).OrderByDescending(t => t.FechaInicio).FirstOrDefaultAsync(ct);
            if (tariff is null) return Resultado<object>.Conflicto("tarifa_no_disponible", "No hay una tarifa vigente para esta zona.");
            shipping = tariff.Costo; tariffId = tariff.TarifaId;
        }
        var promoIds = request.PromocionIds?.Distinct().ToList() ?? [];
        var promos = promoIds.Count == 0 ? [] : await db.Promociones.Include(p => p.Productos).Where(p => promoIds.Contains(p.PromocionId)).ToListAsync(ct);
        if (promos.Count != promoIds.Count || promos.Any(p => p.Estado != "activa" || p.FechaInicio > Reloj.Hoy || p.FechaFin < Reloj.Hoy)) return Resultado<object>.Conflicto("promocion_no_vigente", "Selecciona promociones existentes y vigentes.");
        if (promos.Count > 1 && promos.Any(p => !p.Combinable)) return Resultado<object>.Conflicto("combinacion_no_permitida", "Las promociones seleccionadas no se pueden combinar.");
        var discount = promos.Sum(p =>
        {
            var included = p.Productos.Select(x => x.ProductoId).ToHashSet();
            var basis = lines.Where(l => included.Count == 0 || included.Contains(formats[l.FormatoId!.Value].ProductoId)).Sum(l => l.CantidadPaquetes!.Value * (formats[l.FormatoId!.Value].PrecioPaquete ?? formats[l.FormatoId!.Value].Producto.Precio));
            return p.TipoDescuento.Contains("porcentaje", StringComparison.OrdinalIgnoreCase) ? basis * p.ValorDescuento / 100m : Math.Min(basis, p.ValorDescuento);
        });
        if (discount > subtotal) return Resultado<object>.Conflicto("descuento_excesivo", "El descuento supera el subtotal.");
        return Resultado<object>.Ok(new { modalidad, lineas = resultLines, promociones = promos.Select(p => new { p.PromocionId, p.Nombre }), subtotal, descuento = discount, costoEnvio = shipping, tarifaId = tariffId, total = subtotal - discount + shipping });
    }

    public async Task<Resultado<List<object>>> CatalogoAsync(string? texto, string? categoria, bool soloDisponibles, CancellationToken ct)
    {
        var hoy = Reloj.Hoy;
        var query = db.Productos.AsNoTracking().Where(p => p.Estado == "activo");
        if (!string.IsNullOrWhiteSpace(texto)) query = query.Where(p => p.Nombre.ToLower().Contains(texto.Trim().ToLower()));
        if (!string.IsNullOrWhiteSpace(categoria)) query = query.Where(p => p.Categoria.ToLower() == categoria.Trim().ToLower());

        var productos = await query.OrderBy(p => p.Nombre).Select(p => new
        {
            p.ProductoId, p.Nombre, p.Descripcion, p.Categoria, p.Presentacion, p.UnidadVenta, p.PesoUnitario,
            p.Precio, p.ImagenUrl,
            formatos = p.Formatos.Where(f => f.Estado == "activo").Select(f => new
            {
                f.FormatoId, f.Nombre, f.UnidadesPorPaquete, f.PesoPaquete,
                precio = f.PrecioPaquete ?? p.Precio,
                disponible = db.StocksLote.Where(s => s.FormatoId == f.FormatoId && s.Lote.Estado != "no_apto"
                    && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
                    .Sum(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)) ?? 0
            }).ToList(),
            promociones = db.Promociones.Where(promo => promo.Estado == "activa" && promo.FechaInicio <= hoy && promo.FechaFin >= hoy
                && promo.Productos.Any(pp => pp.ProductoId == p.ProductoId))
                .Select(promo => new { promo.PromocionId, promo.Nombre, promo.Descripcion, promo.TipoDescuento, promo.ValorDescuento, promo.Condiciones, promo.Combinable, promo.FechaInicio, promo.FechaFin }).ToList()
        }).ToListAsync(ct);

        var result = productos.Where(p => !soloDisponibles || p.formatos.Any(f => f.disponible > 0))
            .Select(p => (object)new { p.ProductoId, p.Nombre, p.Descripcion, p.Categoria, p.Presentacion, p.UnidadVenta,
                p.PesoUnitario, p.Precio, p.ImagenUrl, formatos = p.formatos, promociones = p.promociones }).ToList();
        return Resultado<List<object>>.Ok(result);
    }

    public async Task<Resultado<PedidoResponse>> CrearAsync(int clienteId, CrearPedidoRequest request, CancellationToken ct)
    {
        var v = new Validador();
        var modalidad = request.Modalidad?.Trim().ToLowerInvariant() ?? string.Empty;
        v.EnConjunto("modalidad", modalidad, Modalidades);
        var lineas = request.Lineas ?? [];
        if (lineas.Count == 0) v.Agregar("lineas", "Incluye al menos un producto.");
        if (modalidad == "domicilio" && request.DireccionId is null) v.Agregar("direccionId", "Es obligatoria para entrega a domicilio.");
        var duplicados = lineas.Where(l => l.FormatoId.HasValue).GroupBy(l => l.FormatoId).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        for (var i = 0; i < lineas.Count; i++)
        {
            if (lineas[i].FormatoId is null or <= 0) v.Agregar($"lineas[{i}].formatoId", "Selecciona un formato válido.");
            if (lineas[i].CantidadPaquetes is null or <= 0) v.Agregar($"lineas[{i}].cantidadPaquetes", "Debe ser mayor que cero.");
            if (lineas[i].FormatoId is not null && duplicados.Contains(lineas[i].FormatoId)) v.Agregar($"lineas[{i}].formatoId", "El formato está repetido.");
        }
        if (v.HayErrores) return Resultado<PedidoResponse>.Invalido(v.Errores);

        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ClienteId == clienteId && c.Estado == "activo", ct);
        if (cliente is null) return Resultado<PedidoResponse>.Prohibido("cliente_inactivo", "La cuenta de cliente no está activa.");
        DireccionCliente? direccion = null;
        if (modalidad == "domicilio")
        {
            direccion = await db.DireccionesCliente.FirstOrDefaultAsync(d => d.DireccionId == request.DireccionId && d.ClienteId == clienteId && d.Estado == "activa", ct);
            if (direccion is null) return Resultado<PedidoResponse>.Invalido(new Dictionary<string, string[]> { ["direccionId"] = ["La dirección no existe, no está activa o no pertenece al cliente."] });
        }
        var formatoIds = lineas.Select(l => l.FormatoId!.Value).ToList();
        var formatos = await db.FormatosPaquete.Include(f => f.Producto).Where(f => formatoIds.Contains(f.FormatoId) && f.Estado == "activo").ToListAsync(ct);
        if (formatos.Count != formatoIds.Count) return Resultado<PedidoResponse>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["Uno o más formatos no existen o están inactivos."] });

        var pedido = new PedidoCliente
        {
            ClienteId = clienteId, FechaPedido = Reloj.Ahora, Modalidad = modalidad, Estado = "borrador",
            DireccionId = direccion?.DireccionId, DestinoDireccion = direccion?.Direccion,
            DestinoLatitud = direccion?.Latitud, DestinoLongitud = direccion?.Longitud,
            Observaciones = request.Observaciones?.Trim()
        };
        foreach (var linea in lineas)
        {
            var formato = formatos.Single(f => f.FormatoId == linea.FormatoId);
            pedido.Detalles.Add(new DetallePedidoCliente
            {
                FormatoId = formato.FormatoId, CantidadPaquetes = linea.CantidadPaquetes!.Value,
                UnidadesEquivalentes = linea.CantidadPaquetes.Value * formato.UnidadesPorPaquete,
                PrecioUnitarioPactado = formato.PrecioPaquete ?? formato.Producto.Precio
            });
        }
        db.PedidosCliente.Add(pedido);
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { Pedido = pedido, EstadoNuevo = "borrador", FechaHora = Reloj.Ahora, ClienteId = clienteId });
        await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("pedido_cliente", pedido.PedidoClienteId.ToString(), "INSERT", null,
            new { pedido.ClienteId, pedido.Modalidad, pedido.Estado, pedido.DireccionId, lineas = pedido.Detalles.Select(d => new { d.FormatoId, d.CantidadPaquetes }) }, null, clienteId, ct);
        return Resultado<PedidoResponse>.Creado(await ConstruirAsync(pedido.PedidoClienteId, ct), $"/api/pedidos/{pedido.PedidoClienteId}");
    }

    public async Task<Resultado<PedidoResponse>> ObtenerAsync(int pedidoId, int actorId, bool esCliente, CancellationToken ct)
    {
        var pedido = await db.PedidosCliente.AsNoTracking().FirstOrDefaultAsync(p => p.PedidoClienteId == pedidoId, ct);
        if (pedido is null) return Resultado<PedidoResponse>.NoEncontrado($"No existe el pedido {pedidoId}.");
        if (esCliente && pedido.ClienteId != actorId) return Resultado<PedidoResponse>.Prohibido("acceso_restringido", "Solo puedes consultar tus propios pedidos.");
        return Resultado<PedidoResponse>.Ok(await ConstruirAsync(pedidoId, ct));
    }

    public async Task<Resultado<object>> SeguimientoAsync(int pedidoId, int clienteId, CancellationToken ct)
    {
        var pedido = await db.PedidosCliente.AsNoTracking().FirstOrDefaultAsync(p => p.PedidoClienteId == pedidoId && p.ClienteId == clienteId, ct);
        if (pedido is null) return Resultado<object>.NoEncontrado("No existe ese pedido para este cliente.");
        var orderHistory = await db.HistorialEstadosPedido.AsNoTracking().Where(h => h.PedidoClienteId == pedidoId).OrderBy(h => h.FechaHora)
            .Select(h => new { h.EstadoNuevo, h.FechaHora }).ToListAsync(ct);
        var delivery = await db.Entregas.AsNoTracking().Where(e => e.PedidoClienteId == pedidoId).Select(e => new { e.EntregaId, e.Estado, e.FechaHoraEstado,
            intentos = db.IntentosEntrega.Where(i => i.EntregaId == e.EntregaId).OrderBy(i => i.NumeroIntento).Select(i => new { i.NumeroIntento, i.FechaHora, i.Resultado, i.MotivoFallo }).ToList() }).FirstOrDefaultAsync(ct);
        var sale = await db.Ventas.AsNoTracking().Where(v => v.PedidoClienteId == pedidoId).Select(v => new { v.EstadoPago,
            pagado = v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m,
            total = v.Total }).FirstOrDefaultAsync(ct);
        return Resultado<object>.Ok(new { pedido.PedidoClienteId, pedido.FechaPedido, pedido.Modalidad, pedido.Estado,
            entrega = delivery is null ? null : new { delivery.Estado, delivery.FechaHoraEstado, intentos = delivery.intentos },
            estadoPago = sale?.EstadoPago, saldoPendiente = sale is null ? (decimal?)null : Math.Max(0m, sale.total - sale.pagado), historial = orderHistory });
    }

    public async Task<Resultado<PedidoResponse>> ActualizarEstadoAsync(int pedidoId, int empleadoId, ActualizarEstadoPedidoRequest request, CancellationToken ct)
    {
        var pedido = await db.PedidosCliente.FirstOrDefaultAsync(p => p.PedidoClienteId == pedidoId, ct);
        if (pedido is null) return Resultado<PedidoResponse>.NoEncontrado($"No existe el pedido {pedidoId}.");
        var next = request.Estado?.Trim().ToLowerInvariant();
        var valid = pedido.Estado == "confirmado" && next == "en_preparacion"
            || pedido.Estado == "en_preparacion" && (pedido.Modalidad == "domicilio" && next == "pendiente_reparto" || pedido.Modalidad == "retiro" && next == "listo_retiro");
        if (!valid) return Resultado<PedidoResponse>.Conflicto("transicion_invalida", $"No se permite pasar de '{pedido.Estado}' a '{next}'.");
        var previous = pedido.Estado; pedido.Estado = next!;
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = pedidoId, EstadoAnterior = previous, EstadoNuevo = next!, FechaHora = Reloj.Ahora, EmpleadoId = empleadoId });
        db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = pedido.ClienteId, PedidoClienteId = pedidoId, Tipo = "pedido_" + next, FechaHora = Reloj.Ahora, Resultado = "pendiente", Intentos = 0 });
        await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("pedido_cliente", pedidoId.ToString(), "UPDATE", new { estado = previous }, new { estado = next }, empleadoId, null, ct);
        return Resultado<PedidoResponse>.Ok(await ConstruirAsync(pedidoId, ct));
    }

    public async Task<Resultado<PedidoResponse>> ConfirmarAsync(int pedidoId, int actorId, bool esCliente, ConfirmarPedidoRequest request, CancellationToken ct)
    {
        var pedido = await db.PedidosCliente.Include(p => p.Detalles).FirstOrDefaultAsync(p => p.PedidoClienteId == pedidoId, ct);
        if (pedido is null) return Resultado<PedidoResponse>.NoEncontrado($"No existe el pedido {pedidoId}.");
        if (esCliente && pedido.ClienteId != actorId) return Resultado<PedidoResponse>.Prohibido("acceso_restringido", "Solo puedes confirmar tus propios pedidos.");
        if (pedido.Estado != "borrador") return Resultado<PedidoResponse>.Conflicto("transicion_invalida", "Solo se pueden confirmar pedidos en borrador.");
        if (await db.Ventas.AnyAsync(v => v.PedidoClienteId == pedidoId, ct)) return Resultado<PedidoResponse>.Conflicto("venta_duplicada", "El pedido ya tiene una venta.");

        var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        try
        {
            var ahora = Reloj.Ahora;
            decimal envio = 0m;
            if (pedido.Modalidad == "domicilio")
            {
                var direccion = await db.DireccionesCliente.FirstOrDefaultAsync(d => d.DireccionId == pedido.DireccionId && d.ClienteId == pedido.ClienteId && d.Estado == "activa", ct);
                if (direccion is null || direccion.ZonaId is null) return await InvalidarConfirmacion(tx, "direccionId", "Falta una dirección válida con zona asignada.");
                var zona = await db.ZonasCobertura.FirstOrDefaultAsync(z => z.ZonaId == direccion.ZonaId && z.Estado == "activa", ct);
                if (zona is null || !ContienePunto(zona.Limites, (double)direccion.Longitud, (double)direccion.Latitud))
                    return await InvalidarConfirmacion(tx, "cobertura", "La ubicación no pertenece a una zona activa; selecciona retiro en local.");
                var tarifa = await db.TarifasEnvio.Where(t => t.ZonaId == zona.ZonaId && t.Estado == "activa" && t.FechaInicio <= Reloj.Hoy && (t.FechaFin == null || t.FechaFin >= Reloj.Hoy))
                    .OrderByDescending(t => t.FechaInicio).FirstOrDefaultAsync(ct);
                if (tarifa is null) return await InvalidarConfirmacion(tx, "tarifa", "La zona no tiene una tarifa de envío vigente.");
                envio = tarifa.Costo; pedido.TarifaId = tarifa.TarifaId; pedido.CostoEnvio = envio;
            }

            var formatoIds = pedido.Detalles.Select(d => d.FormatoId).ToList();
            var formatos = await db.FormatosPaquete.Include(f => f.Producto).Where(f => formatoIds.Contains(f.FormatoId)).ToDictionaryAsync(f => f.FormatoId, ct);
            var detallesVenta = new List<DetalleVenta>();
            foreach (var linea in pedido.Detalles)
            {
                var formato = formatos[linea.FormatoId];
                var restantes = linea.CantidadPaquetes;
                var stocks = await db.StocksLote.Include(s => s.Lote)
                    .Where(s => s.FormatoId == linea.FormatoId && s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta > 0
                        && s.Lote.Estado != "no_apto" && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= Reloj.Hoy))
                    .OrderBy(s => s.Lote.FechaVencimiento ?? DateOnly.MaxValue).ThenBy(s => s.Lote.FechaElaboracion).ToListAsync(ct);
                foreach (var stock in stocks)
                {
                    if (restantes == 0) break;
                    var disponible = stock.CantidadFisica - stock.CantidadReservada - stock.CantidadNoApta;
                    var toma = Math.Min(disponible, restantes);
                    if (toma <= 0) continue;
                    stock.CantidadReservada += toma; stock.FechaUltimaActualizacion = ahora; restantes -= toma;
                    var reserva = await db.ReservasStock.FirstOrDefaultAsync(r => r.PedidoClienteId == pedidoId && r.LoteId == stock.LoteId && r.FormatoId == stock.FormatoId && r.AlmacenamientoId == stock.AlmacenamientoId, ct);
                    if (reserva is null) db.ReservasStock.Add(new ReservaStock { PedidoClienteId = pedidoId, LoteId = stock.LoteId, FormatoId = stock.FormatoId, AlmacenamientoId = stock.AlmacenamientoId, CantidadPaquetes = toma, FechaReserva = ahora });
                    else { reserva.CantidadPaquetes += toma; reserva.Estado = "activa"; }
                    var actual = detallesVenta.FirstOrDefault(d => d.LoteId == stock.LoteId && d.FormatoId == stock.FormatoId);
                    if (actual is null) detallesVenta.Add(new DetalleVenta { LoteId = stock.LoteId, FormatoId = stock.FormatoId, CantidadPaquetes = toma, UnidadesEquivalentes = toma * formato.UnidadesPorPaquete, PrecioUnitarioCobrado = linea.PrecioUnitarioPactado });
                    else { actual.CantidadPaquetes += toma; actual.UnidadesEquivalentes += toma * formato.UnidadesPorPaquete; }
                }
                if (restantes > 0) return await InvalidarConfirmacion(tx, "existencias", $"Faltan {restantes} paquetes del formato {formato.Nombre}.");
            }

            var subtotal = pedido.Detalles.Sum(d => d.CantidadPaquetes * d.PrecioUnitarioPactado);
            var promoIds = request.PromocionIds?.Distinct().ToList() ?? [];
            var promos = promoIds.Count == 0 ? [] : await db.Promociones.Include(p => p.Productos)
                .Where(p => promoIds.Contains(p.PromocionId)).ToListAsync(ct);
            if (promos.Count != promoIds.Count) return await InvalidarConfirmacion(tx, "promocionIds", "Una o más promociones no existen.");
            if (promos.Any(p => p.Estado != "activa" || p.FechaInicio > Reloj.Hoy || p.FechaFin < Reloj.Hoy)) return await InvalidarConfirmacion(tx, "promocionIds", "Todas las promociones deben estar vigentes.");
            if (promos.Count > 1 && promos.Any(p => !p.Combinable)) return await InvalidarConfirmacion(tx, "promocionIds", "Las promociones seleccionadas no se pueden combinar.");
            decimal descuentoPromociones = 0m;
            var snapshots = new List<(Promocion Promocion, decimal Descuento, decimal Base)>();
            foreach (var promo in promos)
            {
                var productIds = promo.Productos.Select(p => p.ProductoId).ToHashSet();
                var basePromo = pedido.Detalles.Where(d => productIds.Count == 0 || productIds.Contains(formatos[d.FormatoId].ProductoId))
                    .Sum(d => d.CantidadPaquetes * d.PrecioUnitarioPactado);
                if (basePromo <= 0) return await InvalidarConfirmacion(tx, "promocionIds", $"La promoción '{promo.Nombre}' no aplica a los productos del pedido.");
                var discount = promo.TipoDescuento.Contains("porcentaje", StringComparison.OrdinalIgnoreCase)
                    ? basePromo * promo.ValorDescuento / 100m : Math.Min(basePromo, promo.ValorDescuento);
                snapshots.Add((promo, discount, basePromo)); descuentoPromociones += discount;
            }
            if (descuentoPromociones > subtotal) return await InvalidarConfirmacion(tx, "promocionIds", "Los descuentos no pueden superar el subtotal del pedido.");
            var venta = new Venta { ClienteId = pedido.ClienteId, PedidoClienteId = pedidoId, Tipo = "pedido", Fecha = ahora,
                Subtotal = subtotal, DescuentoTotal = descuentoPromociones, CostoEnvio = envio, Total = subtotal - descuentoPromociones + envio, Estado = "pendiente", EstadoPago = "pendiente" };
            db.Ventas.Add(venta); await db.SaveChangesAsync(ct);
            foreach (var d in detallesVenta) d.VentaId = venta.VentaId;
            db.DetallesVenta.AddRange(detallesVenta);
            foreach (var snapshot in snapshots) db.VentasPromocion.Add(new VentaPromocion { VentaId = venta.VentaId, PromocionId = snapshot.Promocion.PromocionId,
                DescuentoAplicado = snapshot.Descuento, CondicionesAplicadas = JsonSerializer.Serialize(new { snapshot.Promocion.Nombre, snapshot.Promocion.TipoDescuento, snapshot.Promocion.ValorDescuento, baseAplicada = snapshot.Base, snapshot.Promocion.Condiciones }) });
            var estadoAnterior = pedido.Estado; pedido.Estado = "confirmado";
            db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = pedidoId, EstadoAnterior = estadoAnterior, EstadoNuevo = pedido.Estado, FechaHora = ahora, EmpleadoId = esCliente ? null : actorId, ClienteId = esCliente ? actorId : null });
            if (pedido.Modalidad == "domicilio") db.Entregas.Add(new Entrega { PedidoClienteId = pedidoId, Estado = "pendiente", FechaHoraEstado = ahora });
            db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = pedido.ClienteId, PedidoClienteId = pedidoId, Tipo = "pedido_confirmado", FechaHora = ahora, Resultado = "pendiente", Intentos = 0 });
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            await auditoria.RegistrarAsync("pedido_cliente", pedidoId.ToString(), "UPDATE", new { estado = estadoAnterior }, new { estado = pedido.Estado, venta.VentaId, envio, reserva = true }, esCliente ? null : actorId, esCliente ? actorId : null, ct);
            return Resultado<PedidoResponse>.Ok(await ConstruirAsync(pedidoId, ct));
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<Resultado<PedidoResponse>> CancelarAsync(int pedidoId, int actorId, bool esCliente, CancelarPedidoRequest request, CancellationToken ct)
    {
        var pedido = await db.PedidosCliente.FirstOrDefaultAsync(p => p.PedidoClienteId == pedidoId, ct);
        if (pedido is null) return Resultado<PedidoResponse>.NoEncontrado($"No existe el pedido {pedidoId}.");
        if (esCliente && pedido.ClienteId != actorId) return Resultado<PedidoResponse>.Prohibido("acceso_restringido", "Solo puedes cancelar tus propios pedidos.");
        if (pedido.Estado is "cancelado" or "entregado" or "retirado" or "en_camino") return Resultado<PedidoResponse>.Conflicto("pedido_no_cancelable", "El pedido ya fue despachado, entregado o cancelado.");
        if (string.IsNullOrWhiteSpace(request.Motivo)) return Resultado<PedidoResponse>.Invalido(new Dictionary<string, string[]> { ["motivo"] = ["Indica el motivo de cancelación."] });
        var entregaAsignada = await db.Entregas.AnyAsync(e => e.PedidoClienteId == pedidoId && e.RecorridoId != null, ct);
        if (entregaAsignada) return Resultado<PedidoResponse>.Conflicto("pedido_despachado", "Retira el pedido del recorrido antes de cancelarlo.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var reservas = await db.ReservasStock.Where(r => r.PedidoClienteId == pedidoId && r.Estado == "activa").ToListAsync(ct);
        foreach (var r in reservas)
        {
            var stock = await db.StocksLote.FirstOrDefaultAsync(s => s.LoteId == r.LoteId && s.FormatoId == r.FormatoId && s.AlmacenamientoId == r.AlmacenamientoId, ct);
            if (stock is not null) { stock.CantidadReservada = Math.Max(0, stock.CantidadReservada - r.CantidadPaquetes); stock.FechaUltimaActualizacion = Reloj.Ahora; }
            r.Estado = "liberada";
        }
        var venta = await db.Ventas.Include(v => v.Pagos).FirstOrDefaultAsync(v => v.PedidoClienteId == pedidoId, ct);
        if (venta is not null)
        {
            venta.Estado = "cancelada";
            foreach (var pago in venta.Pagos.Where(p => p.Estado == "confirmado"))
            {
                var yaDevuelto = await db.Reembolsos.Where(r => r.PagoId == pago.PagoId && r.Estado != "rechazado").SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;
                var disponible = pago.Importe - yaDevuelto;
                if (disponible > 0) db.Reembolsos.Add(new Reembolso
                {
                    PagoId = pago.PagoId, PedidoClienteId = pedidoId, Importe = disponible, Medio = pago.Medio,
                    Estado = "pendiente", Fecha = Reloj.Ahora,
                    // The ERD requires an employee on every refund. For customer initiated
                    // cancellation, retain the employee who recorded the original payment;
                    // the cancellation actor is separately kept in pedido_cliente/history.
                    EmpleadoId = esCliente ? pago.EmpleadoId : actorId
                });
            }
        }
        var anterior = pedido.Estado; pedido.Estado = "cancelado"; pedido.MotivoCancelacion = request.Motivo.Trim(); pedido.FechaCancelacion = Reloj.Ahora; pedido.EmpleadoCancelaId = esCliente ? null : actorId;
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = pedidoId, EstadoAnterior = anterior, EstadoNuevo = pedido.Estado, FechaHora = Reloj.Ahora, EmpleadoId = esCliente ? null : actorId, ClienteId = esCliente ? actorId : null });
        db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = pedido.ClienteId, PedidoClienteId = pedidoId, Tipo = "pedido_cancelado", FechaHora = Reloj.Ahora, Resultado = "pendiente", Intentos = 0 });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        await auditoria.RegistrarAsync("pedido_cliente", pedidoId.ToString(), "UPDATE", new { estado = anterior }, new { estado = pedido.Estado, motivo = pedido.MotivoCancelacion }, esCliente ? null : actorId, esCliente ? actorId : null, ct);
        return Resultado<PedidoResponse>.Ok(await ConstruirAsync(pedidoId, ct));
    }

    public async Task<Resultado<List<object>>> ListarReembolsosAsync(int? pedidoId, string? estado, CancellationToken ct)
    {
        var q = db.Reembolsos.AsNoTracking().AsQueryable();
        if (pedidoId.HasValue) q = q.Where(r => r.PedidoClienteId == pedidoId);
        if (!string.IsNullOrWhiteSpace(estado)) q = q.Where(r => r.Estado == estado.Trim().ToLowerInvariant());
        var items = await q.OrderByDescending(r => r.Fecha).Select(r => new { r.ReembolsoId, r.PagoId, r.PedidoClienteId, r.Importe, r.Medio, r.Estado, r.Fecha, r.EmpleadoId }).ToListAsync(ct);
        return Resultado<List<object>>.Ok(items.Select(x => (object)x).ToList());
    }

    public async Task<Resultado<object>> CrearReembolsoAsync(int empleadoId, CrearReembolsoRequest request, CancellationToken ct)
    {
        if (request.PagoId is null || request.Importe is null or <= 0 || string.IsNullOrWhiteSpace(request.Medio))
            return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["pagoId"] = ["Pago, importe positivo y medio son obligatorios."] });
        var medium = request.Medio.Trim().ToLowerInvariant();
        if (medium is not ("efectivo" or "qr" or "tarjeta" or "transferencia" or "otro")) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["medio"] = ["Medio de reembolso inválido."] });
        var pago = await db.Pagos.Include(p => p.Venta).FirstOrDefaultAsync(p => p.PagoId == request.PagoId, ct);
        if (pago is null || pago.Estado != "confirmado" || pago.Venta.PedidoClienteId is null)
            return Resultado<object>.Conflicto("pago_no_reembolsable", "Solo se reembolsan pagos confirmados asociados a pedidos.");
        var pedido = await db.PedidosCliente.FirstOrDefaultAsync(p => p.PedidoClienteId == pago.Venta.PedidoClienteId && p.Estado == "cancelado", ct);
        if (pedido is null) return Resultado<object>.Conflicto("pedido_no_cancelado", "El reembolso requiere un pedido cancelado.");
        var reservado = await db.Reembolsos.Where(r => r.PagoId == pago.PagoId && r.Estado != "rechazado").SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;
        if (request.Importe > pago.Importe - reservado) return Resultado<object>.Conflicto("reembolso_excede_pago", "El reembolso supera el importe confirmado todavía disponible.");
        var refund = new Reembolso { PagoId = pago.PagoId, PedidoClienteId = pedido.PedidoClienteId, Importe = request.Importe.Value,
            Medio = medium, Estado = "pendiente", Fecha = Reloj.Ahora, EmpleadoId = empleadoId };
        db.Reembolsos.Add(refund); await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("reembolso", refund.ReembolsoId.ToString(), "INSERT", null, new { refund.PagoId, refund.PedidoClienteId, refund.Importe, refund.Estado }, empleadoId, null, ct);
        return Resultado<object>.Creado(new { refund.ReembolsoId, refund.PagoId, refund.PedidoClienteId, refund.Importe, refund.Medio, refund.Estado, refund.Fecha }, $"/api/reembolsos/{refund.ReembolsoId}");
    }

    public async Task<Resultado<object>> RevisarReembolsoAsync(int empleadoId, int reembolsoId, RevisarReembolsoRequest request, CancellationToken ct)
    {
        if (request.Aprobar is null) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["aprobar"] = ["Indica si se confirma o rechaza el reembolso."] });
        var refund = await db.Reembolsos.FirstOrDefaultAsync(r => r.ReembolsoId == reembolsoId, ct);
        if (refund is null) return Resultado<object>.NoEncontrado($"No existe el reembolso {reembolsoId}.");
        if (refund.Estado != "pendiente") return Resultado<object>.Conflicto("reembolso_revisado", "El reembolso ya fue revisado.");
        if (!request.Aprobar.Value && string.IsNullOrWhiteSpace(request.Motivo)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["motivo"] = ["El rechazo requiere un motivo."] });
        refund.Estado = request.Aprobar.Value ? "confirmado" : "rechazado";
        await db.SaveChangesAsync(ct);
        var payment = await db.Pagos.Include(p => p.Venta).FirstAsync(p => p.PagoId == refund.PagoId, ct);
        var confirmedPayments = await db.Pagos.Where(p => p.VentaId == payment.VentaId && p.Estado == "confirmado").SumAsync(p => (decimal?)p.Importe, ct) ?? 0m;
        var confirmedRefunds = await db.Reembolsos.Where(r => r.Estado == "confirmado" && db.Pagos.Any(p => p.PagoId == r.PagoId && p.VentaId == payment.VentaId)).SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;
        var net = Math.Max(0m, confirmedPayments - confirmedRefunds);
        payment.Venta.EstadoPago = net <= 0m ? "pendiente" : net >= payment.Venta.Total ? "pagado" : "parcial";
        var invoice = await db.Facturas.FirstOrDefaultAsync(f => f.VentaId == payment.VentaId, ct);
        if (invoice is not null) invoice.EstadoPago = payment.Venta.EstadoPago;
        await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("reembolso", reembolsoId.ToString(), "UPDATE", new { estado = "pendiente" }, new { estado = refund.Estado, request.Motivo }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { refund.ReembolsoId, refund.Estado, refund.Fecha, refund.Importe });
    }

    public async Task<Resultado<PedidoResponse>> RetirarAsync(int pedidoId, int empleadoId, CancellationToken ct)
    {
        var pedido = await db.PedidosCliente.FirstOrDefaultAsync(p => p.PedidoClienteId == pedidoId, ct);
        if (pedido is null) return Resultado<PedidoResponse>.NoEncontrado($"No existe el pedido {pedidoId}.");
        if (pedido.Modalidad != "retiro" || pedido.Estado is not ("confirmado" or "en_preparacion" or "listo_retiro"))
            return Resultado<PedidoResponse>.Conflicto("transicion_invalida", "Solo se puede retirar un pedido listo para retiro en local.");
        var venta = await db.Ventas.FirstOrDefaultAsync(v => v.PedidoClienteId == pedidoId, ct);
        if (venta is null) return Resultado<PedidoResponse>.Conflicto("pedido_sin_venta", "El pedido confirmado no tiene su venta pendiente.");
        var anterior = pedido.Estado; pedido.Estado = "entrega_confirmada";
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = pedidoId, EstadoAnterior = anterior, EstadoNuevo = pedido.Estado, FechaHora = Reloj.Ahora, EmpleadoId = empleadoId });
        await db.SaveChangesAsync(ct);
        var confirmacion = await ventas.ConfirmarAsync(empleadoId, venta.VentaId, new ConfirmarVentaRequest(true), ct);
        if (confirmacion.Estado != EstadoResultado.Ok)
        {
            pedido.Estado = anterior; await db.SaveChangesAsync(ct);
            return Resultado<PedidoResponse>.Conflicto(confirmacion.Codigo ?? "venta_no_confirmada", confirmacion.Detalle ?? "No se pudo completar la venta.");
        }
        pedido.Estado = "retirado";
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = pedidoId, EstadoAnterior = "entrega_confirmada", EstadoNuevo = pedido.Estado, FechaHora = Reloj.Ahora, EmpleadoId = empleadoId });
        var pickup = await db.Entregas.FirstOrDefaultAsync(e => e.PedidoClienteId == pedidoId, ct);
        if (pickup is null) { pickup = new Entrega { PedidoClienteId = pedidoId, Estado = "retirada", FechaHoraEstado = Reloj.Ahora }; db.Entregas.Add(pickup); }
        else { var oldDelivery = pickup.Estado; pickup.Estado = "retirada"; pickup.FechaHoraEstado = Reloj.Ahora; db.HistorialEstadosEntrega.Add(new HistorialEstadoEntrega { EntregaId = pickup.EntregaId, EstadoAnterior = oldDelivery, EstadoNuevo = pickup.Estado, FechaHora = pickup.FechaHoraEstado, EmpleadoId = empleadoId }); }
        db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = pedido.ClienteId, PedidoClienteId = pedidoId, Tipo = "pedido_retirado", FechaHora = Reloj.Ahora, Resultado = "pendiente", Intentos = 0 });
        await db.SaveChangesAsync(ct);
        return Resultado<PedidoResponse>.Ok(await ConstruirAsync(pedidoId, ct));
    }

    private async Task<Resultado<PedidoResponse>> InvalidarConfirmacion(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx, string campo, string detalle)
    {
        await tx.RollbackAsync();
        return Resultado<PedidoResponse>.Invalido(new Dictionary<string, string[]> { [campo] = [detalle] });
    }

    private async Task<PedidoResponse> ConstruirAsync(int pedidoId, CancellationToken ct)
    {
        var p = await db.PedidosCliente.AsNoTracking().Include(x => x.Detalles).ThenInclude(x => x.Formato).ThenInclude(x => x.Producto)
            .Include(x => x.HistorialEstados).FirstAsync(x => x.PedidoClienteId == pedidoId, ct);
        var venta = await db.Ventas.AsNoTracking().FirstOrDefaultAsync(v => v.PedidoClienteId == pedidoId, ct);
        return new PedidoResponse(p.PedidoClienteId, p.ClienteId, p.FechaPedido, p.Modalidad, p.Estado, p.DestinoDireccion,
            p.CostoEnvio, p.Detalles.Sum(d => d.CantidadPaquetes * d.PrecioUnitarioPactado), venta?.DescuentoTotal ?? 0m,
            p.Detalles.Sum(d => d.CantidadPaquetes * d.PrecioUnitarioPactado) - (venta?.DescuentoTotal ?? 0m) + p.CostoEnvio, venta?.VentaId,
            p.Detalles.Select(d => new PedidoLineaResponse(d.FormatoId, d.Formato.Nombre, d.Formato.ProductoId, d.Formato.Producto.Nombre,
                d.CantidadPaquetes, d.PrecioUnitarioPactado, d.CantidadPaquetes * d.PrecioUnitarioPactado)).ToList(),
            p.HistorialEstados.OrderBy(h => h.FechaHora).Select(h => (object)new { h.EstadoAnterior, h.EstadoNuevo, h.FechaHora, h.EmpleadoId, h.ClienteId }).ToList());
    }

    private static bool ContienePunto(string limites, double longitud, double latitud)
    {
        try
        {
            using var document = JsonDocument.Parse(limites);
            var coordinates = document.RootElement;
            if (coordinates.ValueKind == JsonValueKind.Object && coordinates.TryGetProperty("coordinates", out var geo)) coordinates = geo;
            while (coordinates.ValueKind == JsonValueKind.Array && coordinates.GetArrayLength() > 0
                   && coordinates[0].ValueKind == JsonValueKind.Array && coordinates[0].GetArrayLength() > 0
                   && coordinates[0][0].ValueKind == JsonValueKind.Array) coordinates = coordinates[0];
            if (coordinates.ValueKind != JsonValueKind.Array || coordinates.GetArrayLength() < 3) return false;
            var inside = false;
            var points = coordinates.EnumerateArray().Where(p => p.ValueKind == JsonValueKind.Array && p.GetArrayLength() >= 2)
                .Select(p => (X: p[0].GetDouble(), Y: p[1].GetDouble())).ToList();
            for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
                if ((points[i].Y > latitud) != (points[j].Y > latitud)
                    && longitud < (points[j].X - points[i].X) * (latitud - points[i].Y) / (points[j].Y - points[i].Y) + points[i].X) inside = !inside;
            return inside;
        }
        catch (JsonException) { return false; }
    }
}
