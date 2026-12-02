using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Ventas;

/// <summary>
/// Casos de uso del modulo de ventas (RF31 a RF37, RF74, RF92).
/// No conoce HTTP: recibe el id del empleado que actua y devuelve <see cref="Resultado{T}"/>.
/// </summary>
public sealed class VentaServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    private static readonly string[] MediosValidos = ["efectivo", "qr", "tarjeta", "credito", "otro"];

    public async Task<Resultado<ResultadoPaginado<VentaResumenResponse>>> ListarAsync(
        FiltroVentas filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.Ventas.AsNoTracking();

        if (filtro.ClienteId is not null)
        {
            consulta = consulta.Where(v => v.ClienteId == filtro.ClienteId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(v => v.Estado == estado);
        }

        if (!string.IsNullOrWhiteSpace(filtro.EstadoPago))
        {
            var estadoPago = filtro.EstadoPago.Trim().ToLowerInvariant();
            consulta = consulta.Where(v => v.EstadoPago == estadoPago);
        }

        if (filtro.Desde is not null)
        {
            var desde = filtro.Desde.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            consulta = consulta.Where(v => v.Fecha >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var hasta = filtro.Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            consulta = consulta.Where(v => v.Fecha < hasta);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(v => v.Fecha)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(v => new VentaResumenResponse(
                v.VentaId,
                v.ClienteId,
                v.Cliente.RazonSocial,
                v.Tipo,
                v.PedidoClienteId,
                v.Fecha,
                v.Subtotal,
                v.DescuentoTotal,
                v.CostoEnvio,
                v.Total,
                v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m,
                db.Reembolsos
                    .Where(r => r.Estado == "confirmado"
                                && db.Pagos.Any(p => p.PagoId == r.PagoId && p.VentaId == v.VentaId))
                    .Sum(r => (decimal?)r.Importe) ?? 0m,
                v.Total
                - (v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m)
                + (db.Reembolsos
                    .Where(r => r.Estado == "confirmado"
                                && db.Pagos.Any(p => p.PagoId == r.PagoId && p.VentaId == v.VentaId))
                    .Sum(r => (decimal?)r.Importe) ?? 0m),
                v.Estado,
                v.EstadoPago,
                v.Factura != null))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<VentaResumenResponse>>.Ok(
            new ResultadoPaginado<VentaResumenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<VentaDetalleResponse>> ObtenerAsync(int ventaId, CancellationToken ct)
    {
        var detalle = await ConstruirDetalleAsync(ventaId, ct);

        return detalle is null
            ? Resultado<VentaDetalleResponse>.NoEncontrado($"No existe la venta {ventaId}.")
            : Resultado<VentaDetalleResponse>.Ok(detalle);
    }

    public async Task<Resultado<VentaDetalleResponse>> CrearAsync(
        int empleadoId,
        CrearVentaRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.ClienteId is null)
        {
            validador.Agregar("clienteId", "Es obligatorio: toda venta tiene un cliente registrado.");
        }

        var tipo = string.IsNullOrWhiteSpace(peticion.Tipo) ? "directa" : peticion.Tipo.Trim().ToLowerInvariant();
        validador.EnConjunto("tipo", tipo, "directa", "pedido");

        if (tipo == "pedido" && peticion.PedidoClienteId is null)
        {
            validador.Agregar("pedidoClienteId", "Es obligatorio cuando la venta proviene de un pedido.");
        }

        if (peticion.CostoEnvio is < 0)
        {
            validador.Agregar("costoEnvio", "No puede ser negativo.");
        }

        if (peticion.DescuentoTotal is < 0)
        {
            validador.Agregar("descuentoTotal", "No puede ser negativo.");
        }

        var lineas = peticion.Lineas ?? new List<LineaVentaRequest>();
        if (lineas.Count == 0)
        {
            validador.Agregar("lineas", "Debe incluir al menos un producto.");
        }

        var vistos = new HashSet<(int, int)>();

        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];

            if (linea.LoteId is null)
            {
                validador.Agregar($"lineas[{i}].loteId", "Es obligatorio.");
                continue;
            }

            if (linea.FormatoId is null)
            {
                validador.Agregar($"lineas[{i}].formatoId", "Es obligatorio.");
                continue;
            }

            if (!vistos.Add((linea.LoteId.Value, linea.FormatoId.Value)))
            {
                validador.Agregar($"lineas[{i}].formatoId", "La combinacion lote y formato esta repetida.");
            }

            if (linea.CantidadPaquetes is null or <= 0)
            {
                validador.Agregar($"lineas[{i}].cantidadPaquetes", "Debe ser mayor que cero.");
            }

            if (linea.PrecioUnitario is < 0)
            {
                validador.Agregar($"lineas[{i}].precioUnitario", "No puede ser negativo.");
            }

            if (linea.DescuentoLinea is < 0)
            {
                validador.Agregar($"lineas[{i}].descuentoLinea", "No puede ser negativo.");
            }
        }

        if (validador.HayErrores)
        {
            return Resultado<VentaDetalleResponse>.Invalido(validador.Errores);
        }

        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ClienteId == peticion.ClienteId, ct);
        if (cliente is null)
        {
            return Resultado<VentaDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["clienteId"] = [$"No existe el cliente {peticion.ClienteId}."]
            });
        }

        if (cliente.Estado != "activo")
        {
            return Resultado<VentaDetalleResponse>.Conflicto("cliente_inactivo",
                $"El cliente '{cliente.RazonSocial}' esta inactivo.");
        }

        if (tipo == "pedido")
        {
            if (!await db.PedidosCliente.AnyAsync(p => p.PedidoClienteId == peticion.PedidoClienteId, ct))
            {
                return Resultado<VentaDetalleResponse>.Invalido(new Dictionary<string, string[]>
                {
                    ["pedidoClienteId"] = [$"No existe el pedido {peticion.PedidoClienteId}."]
                });
            }

            if (await db.Ventas.AnyAsync(v => v.PedidoClienteId == peticion.PedidoClienteId, ct))
            {
                return Resultado<VentaDetalleResponse>.Conflicto("venta_duplicada",
                    $"El pedido {peticion.PedidoClienteId} ya tiene una venta asociada.");
            }
        }

        var formatoIds = lineas.Select(l => l.FormatoId!.Value).Distinct().ToList();
        var lotesIds = lineas.Select(l => l.LoteId!.Value).Distinct().ToList();

        var formatos = await db.FormatosPaquete
            .Include(f => f.Producto)
            .Where(f => formatoIds.Contains(f.FormatoId))
            .ToDictionaryAsync(f => f.FormatoId, ct);

        var lotes = await db.Lotes
            .Include(l => l.Orden)
            .Where(l => lotesIds.Contains(l.LoteId))
            .ToDictionaryAsync(l => l.LoteId, ct);

        var faltantesFormato = formatoIds.Except(formatos.Keys).ToList();
        var faltantesLote = lotesIds.Except(lotes.Keys).ToList();

        if (faltantesFormato.Count > 0 || faltantesLote.Count > 0)
        {
            return Resultado<VentaDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["lineas"] =
                [
                    $"No existen: formatos {string.Join(", ", faltantesFormato)}, lotes {string.Join(", ", faltantesLote)}."
                ]
            });
        }

        var hoy = Reloj.Hoy;
        var detalles = new List<DetalleVenta>();
        decimal subtotal = 0m;

        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];
            var formato = formatos[linea.FormatoId!.Value];
            var lote = lotes[linea.LoteId!.Value];

            if (formato.ProductoId != lote.Orden.ProductoId)
            {
                validador.Agregar($"lineas[{i}].formatoId", "El formato no pertenece al producto del lote.");
                continue;
            }

            if (formato.Estado != "activo")
            {
                validador.Agregar($"lineas[{i}].formatoId", "El formato esta inactivo.");
            }

            if (lote.FechaVencimiento is not null && lote.FechaVencimiento < hoy)
            {
                validador.Agregar($"lineas[{i}].loteId", "El lote esta vencido y no puede venderse.");
            }

            if (lote.Estado == "no_apto")
            {
                validador.Agregar($"lineas[{i}].loteId", "El lote esta marcado como no apto para la venta.");
            }

            var disponible = await db.StocksLote
                .Where(s => s.LoteId == lote.LoteId
                            && s.FormatoId == formato.FormatoId
                            && (linea.AlmacenamientoId == null || s.AlmacenamientoId == linea.AlmacenamientoId.Value))
                .SumAsync(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta), ct) ?? 0;

            if (disponible < linea.CantidadPaquetes!.Value)
            {
                validador.Agregar($"lineas[{i}].cantidadPaquetes",
                    $"Solo hay {disponible} paquetes disponibles del formato '{formato.Nombre}' en ese lote.");
            }

            var precio = linea.PrecioUnitario ?? formato.PrecioPaquete ?? formato.Producto.Precio;
            var descuento = linea.DescuentoLinea ?? 0m;
            var paquetes = linea.CantidadPaquetes!.Value;

            subtotal += (paquetes * precio) - descuento;

            detalles.Add(new DetalleVenta
            {
                LoteId = lote.LoteId,
                FormatoId = formato.FormatoId,
                CantidadPaquetes = paquetes,
                UnidadesEquivalentes = paquetes * formato.UnidadesPorPaquete,
                PrecioUnitarioCobrado = precio,
                DescuentoLinea = descuento
            });
        }

        if (validador.HayErrores)
        {
            return Resultado<VentaDetalleResponse>.Invalido(validador.Errores);
        }

        var descuentoTotal = peticion.DescuentoTotal ?? 0m;
        var costoEnvio = peticion.CostoEnvio ?? 0m;
        var total = subtotal - descuentoTotal + costoEnvio;

        if (total < 0)
        {
            return Resultado<VentaDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["descuentoTotal"] = ["El descuento produce un importe total negativo."]
            });
        }

        var promociones = new List<(int PromocionId, decimal Descuento, bool Combinable, string Nombre)>();

        foreach (var promo in peticion.Promociones ?? new List<PromocionVentaRequest>())
        {
            if (promo.PromocionId is null)
            {
                continue;
            }

            var existente = await db.Promociones.FirstOrDefaultAsync(p => p.PromocionId == promo.PromocionId, ct);
            if (existente is null)
            {
                return Resultado<VentaDetalleResponse>.Invalido(new Dictionary<string, string[]>
                {
                    ["promociones"] = [$"No existe la promocion {promo.PromocionId}."]
                });
            }

            if (existente.Estado != "activa" || existente.FechaInicio > hoy || existente.FechaFin < hoy)
            {
                return Resultado<VentaDetalleResponse>.Conflicto("promocion_no_vigente",
                    $"La promocion '{existente.Nombre}' no esta vigente.");
            }

            promociones.Add((
                existente.PromocionId,
                promo.DescuentoAplicado ?? existente.ValorDescuento,
                existente.Combinable,
                existente.Nombre));
        }

        // RF43 - rechaza combinaciones no autorizadas.
        if (promociones.Count > 1)
        {
            var noCombinables = promociones.Where(p => !p.Combinable).Select(p => p.Nombre).ToList();
            if (noCombinables.Count > 0)
            {
                return Resultado<VentaDetalleResponse>.Conflicto("combinacion_no_permitida",
                    $"No pueden combinarse estas promociones: {string.Join(", ", noCombinables)}.");
            }
        }

        var venta = new Venta
        {
            ClienteId = cliente.ClienteId,
            PedidoClienteId = peticion.PedidoClienteId,
            Tipo = tipo,
            Fecha = Reloj.Ahora,
            Subtotal = subtotal,
            DescuentoTotal = descuentoTotal,
            CostoEnvio = costoEnvio,
            Total = total,
            Estado = "pendiente",
            EstadoPago = "pendiente",
            EmpleadoId = empleadoId
        };

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        db.Ventas.Add(venta);
        await db.SaveChangesAsync(ct);

        foreach (var detalle in detalles)
        {
            detalle.VentaId = venta.VentaId;
        }

        db.DetallesVenta.AddRange(detalles);

        if (promociones.Count > 0)
        {
            db.VentasPromocion.AddRange(promociones.Select(p => new VentaPromocion
            {
                VentaId = venta.VentaId,
                PromocionId = p.PromocionId,
                DescuentoAplicado = p.Descuento
            }));
        }

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "venta",
            venta.VentaId.ToString(),
            "INSERT",
            null,
            new
            {
                venta.VentaId,
                venta.ClienteId,
                venta.Tipo,
                venta.Total,
                lineas = detalles.Select(d => new { d.LoteId, d.FormatoId, d.CantidadPaquetes, d.PrecioUnitarioCobrado })
            },
            empleadoId,
            null,
            ct);

        return Resultado<VentaDetalleResponse>.Creado(
            (await ConstruirDetalleAsync(venta.VentaId, ct))!,
            $"/api/ventas/{venta.VentaId}");
    }

    public async Task<Resultado<VentaDetalleResponse>> ConfirmarAsync(
        int empleadoId,
        int ventaId,
        ConfirmarVentaRequest peticion,
        CancellationToken ct)
    {
        var venta = await db.Ventas
            .Include(v => v.Detalles)
            .FirstOrDefaultAsync(v => v.VentaId == ventaId, ct);

        if (venta is null)
        {
            return Resultado<VentaDetalleResponse>.NoEncontrado($"No existe la venta {ventaId}.");
        }

        if (venta.Estado == "confirmada")
        {
            return Resultado<VentaDetalleResponse>.Conflicto("venta_ya_confirmada", "La venta ya fue confirmada.");
        }

        if (venta.Estado == "cancelada")
        {
            return Resultado<VentaDetalleResponse>.Conflicto("venta_cancelada", "La venta fue cancelada.");
        }

        if (venta.Tipo == "pedido" && peticion.ConfirmarEntrega is not true)
        {
            return Resultado<VentaDetalleResponse>.Conflicto("requiere_entrega",
                "Una venta proveniente de un pedido solo se confirma con la entrega o el retiro de los productos.");
        }

        if (venta.Tipo == "pedido")
        {
            var pedido = await db.PedidosCliente.FirstOrDefaultAsync(p => p.PedidoClienteId == venta.PedidoClienteId, ct);
            if (pedido is null || pedido.Estado != "entrega_confirmada")
            {
                return Resultado<VentaDetalleResponse>.Conflicto("entrega_no_confirmada",
                    "La entrega o el retiro debe registrarse en el pedido antes de confirmar su venta.");
            }
        }

        var pagado = await db.Pagos
            .Where(p => p.VentaId == ventaId && p.Estado == "confirmado")
            .SumAsync(p => (decimal?)p.Importe, ct) ?? 0m;

        var saldo = venta.Total - pagado;

        if (saldo > 0)
        {
            var hoy = Reloj.Hoy;

            var credito = await db.CreditosCliente
                .Where(c => c.ClienteId == venta.ClienteId
                            && c.Estado == "activo"
                            && c.FechaInicio <= hoy
                            && (c.FechaFin == null || c.FechaFin > hoy))
                .OrderByDescending(c => c.FechaInicio)
                .FirstOrDefaultAsync(ct);

            if (credito is null)
            {
                return Resultado<VentaDetalleResponse>.Conflicto("pago_insuficiente",
                    $"La venta tiene un saldo de {saldo:0.00} y el cliente no tiene credito vigente.",
                    new Dictionary<string, object?> { ["saldo"] = saldo });
            }

            var ventasAbiertas = await db.Ventas.AsNoTracking()
                .Where(v => v.ClienteId == venta.ClienteId && v.VentaId != ventaId && v.Estado != "cancelada")
                .Select(v => new { v.VentaId, v.Total })
                .ToListAsync(ct);
            var ventaIds = ventasAbiertas.Select(v => v.VentaId).ToList();
            var pagosExistentes = await db.Pagos.AsNoTracking()
                .Where(p => ventaIds.Contains(p.VentaId) && p.Estado == "confirmado")
                .GroupBy(p => p.VentaId)
                .Select(g => new { VentaId = g.Key, Importe = g.Sum(p => p.Importe) })
                .ToDictionaryAsync(x => x.VentaId, x => x.Importe, ct);
            var pagosPorIdItems = await db.Pagos.AsNoTracking()
                .Where(p => ventaIds.Contains(p.VentaId) && p.Estado == "confirmado")
                .Select(p => new { p.PagoId, p.VentaId })
                .ToListAsync(ct);
            var pagosPorId = pagosPorIdItems.ToDictionary(p => p.PagoId, p => p.VentaId);
            var pagoIdsExistentes = pagosPorIdItems.Select(p => p.PagoId).ToList();
            var reembolsosPorPago = await db.Reembolsos.AsNoTracking()
                .Where(r => pagoIdsExistentes.Contains(r.PagoId) && r.Estado == "confirmado")
                .GroupBy(r => r.PagoId)
                .Select(g => new { PagoId = g.Key, Importe = g.Sum(r => r.Importe) })
                .ToListAsync(ct);
            var reembolsosExistentes = reembolsosPorPago
                .GroupBy(r => pagosPorId[r.PagoId])
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Importe));
            var exposicionExistente = ventasAbiertas.Sum(v => Math.Max(0m,
                v.Total - pagosExistentes.GetValueOrDefault(v.VentaId) + reembolsosExistentes.GetValueOrDefault(v.VentaId)));
            var exposicionNueva = exposicionExistente + saldo;

            if (credito.Limite is not null && credito.Limite < exposicionNueva)
            {
                return Resultado<VentaDetalleResponse>.Conflicto("credito_insuficiente",
                    $"El limite de credito ({credito.Limite:0.00}) no cubre la exposicion total ({exposicionNueva:0.00}).",
                    new Dictionary<string, object?> { ["saldo"] = saldo, ["deudaExistente"] = exposicionExistente, ["exposicion"] = exposicionNueva, ["limite"] = credito.Limite });
            }

            venta.FechaVencimientoPago = hoy.AddDays(credito.PlazoDias ?? 0);
        }

        var ahora = Reloj.Ahora;

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var reservasPedido = venta.Tipo == "pedido" && venta.PedidoClienteId is not null
            ? await db.ReservasStock.Where(r => r.PedidoClienteId == venta.PedidoClienteId && r.Estado == "activa").ToListAsync(ct)
            : [];

        foreach (var detalle in venta.Detalles)
        {
            if (venta.Tipo == "pedido")
            {
                var pendientes = detalle.CantidadPaquetes;
                var reservas = reservasPedido.Where(r => r.LoteId == detalle.LoteId && r.FormatoId == detalle.FormatoId).ToList();
                foreach (var reserva in reservas)
                {
                    if (pendientes == 0) break;
                    var stock = await db.StocksLote.FirstOrDefaultAsync(s => s.LoteId == reserva.LoteId && s.FormatoId == reserva.FormatoId && s.AlmacenamientoId == reserva.AlmacenamientoId, ct);
                    var toma = Math.Min(reserva.CantidadPaquetes, pendientes);
                    if (stock is null || stock.CantidadFisica < toma || stock.CantidadReservada < toma)
                    {
                        await transaccion.RollbackAsync(ct);
                        return Resultado<VentaDetalleResponse>.Conflicto("reserva_inconsistente", "La reserva del pedido ya no coincide con las existencias.");
                    }
                    stock.CantidadFisica -= toma; stock.CantidadReservada -= toma; stock.FechaUltimaActualizacion = ahora; pendientes -= toma;
                    reserva.CantidadPaquetes -= toma;
                    if (reserva.CantidadPaquetes == 0) reserva.Estado = "consumida";
                    db.MovimientosInventario.Add(new MovimientoInventario { Tipo = "venta", FechaHora = ahora, LoteId = detalle.LoteId,
                        FormatoId = detalle.FormatoId, AlmacenamientoOrigenId = stock.AlmacenamientoId, Cantidad = toma,
                        Motivo = "Salida de reserva por entrega", EmpleadoId = empleadoId, OperacionOrigen = "venta", OperacionOrigenId = venta.VentaId });
                }
                if (pendientes > 0)
                {
                    await transaccion.RollbackAsync(ct);
                    return Resultado<VentaDetalleResponse>.Conflicto("reserva_insuficiente", "La venta supera las unidades reservadas para el pedido.");
                }
            }
            else
            {
                var stock = await db.StocksLote
                    .Where(s => s.LoteId == detalle.LoteId && s.FormatoId == detalle.FormatoId)
                    .Where(s => s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta > 0)
                    .OrderByDescending(s => s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)
                    .FirstOrDefaultAsync(ct);
                var disponible = stock is null ? 0 : stock.CantidadFisica - stock.CantidadReservada - stock.CantidadNoApta;
                if (stock is null || disponible < detalle.CantidadPaquetes)
                {
                    await transaccion.RollbackAsync(ct);
                    return Resultado<VentaDetalleResponse>.Conflicto("existencias_insuficientes",
                        $"Solo hay {disponible} paquetes del formato {detalle.FormatoId} en el lote {detalle.LoteId}.");
                }
                stock.CantidadFisica -= detalle.CantidadPaquetes; stock.FechaUltimaActualizacion = ahora;
                db.MovimientosInventario.Add(new MovimientoInventario { Tipo = "venta", FechaHora = ahora, LoteId = detalle.LoteId,
                    FormatoId = detalle.FormatoId, AlmacenamientoOrigenId = stock.AlmacenamientoId, Cantidad = detalle.CantidadPaquetes,
                    Motivo = "Salida por venta", EmpleadoId = empleadoId, OperacionOrigen = "venta", OperacionOrigenId = venta.VentaId });
            }
        }

        venta.Estado = "confirmada";
        venta.EstadoPago = pagado <= 0 ? "pendiente" : pagado >= venta.Total ? "pagado" : "parcial";

        await db.SaveChangesAsync(ct);

        // RF74 - comprobante digital unico al confirmar la venta.
        if (!await db.Facturas.AnyAsync(f => f.VentaId == venta.VentaId, ct))
        {
            db.Facturas.Add(new Factura
            {
                VentaId = venta.VentaId,
                Numero = $"FAC-{ahora:yyyyMMdd}-{venta.VentaId:0000}",
                FechaEmision = ahora,
                Total = venta.Total,
                EstadoPago = venta.EstadoPago
            });
        }

        await db.SaveChangesAsync(ct);
        var facturaEmitida = await db.Facturas.FirstAsync(f => f.VentaId == venta.VentaId, ct);
        var clienteComprobante = await db.Clientes.FirstOrDefaultAsync(c => c.ClienteId == venta.ClienteId, ct);
        if (clienteComprobante is not null)
        {
            var canal = clienteComprobante.PreferidoCanal == "whatsapp" ? "whatsapp" : "correo";
            var destino = canal == "whatsapp" ? clienteComprobante.Telefono : clienteComprobante.Correo;
            if (!string.IsNullOrWhiteSpace(destino)) db.EnviosComprobante.Add(new EnvioComprobante
            {
                ComprobanteId = facturaEmitida.ComprobanteId, Canal = canal, Destino = destino,
                FechaHora = ahora, Resultado = "pendiente", Intentos = 0
            });
        }
        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "venta",
            venta.VentaId.ToString(),
            "UPDATE",
            new { estado = "pendiente" },
            new { estado = venta.Estado, venta.EstadoPago, pagado, saldo },
            empleadoId,
            null,
            ct);

        return Resultado<VentaDetalleResponse>.Ok((await ConstruirDetalleAsync(venta.VentaId, ct))!);
    }

    public async Task<Resultado<List<PagoResponse>>> ListarPagosAsync(int ventaId, CancellationToken ct)
    {
        if (!await db.Ventas.AnyAsync(v => v.VentaId == ventaId, ct))
        {
            return Resultado<List<PagoResponse>>.NoEncontrado($"No existe la venta {ventaId}.");
        }

        var pagos = await db.Pagos
            .AsNoTracking()
            .Where(p => p.VentaId == ventaId)
            .OrderBy(p => p.Fecha)
            .ToListAsync(ct);

        var ids = pagos.Select(p => p.PagoId).ToList();

        var comprobantes = await db.ComprobantesPago
            .Where(c => ids.Contains(c.PagoId))
            .GroupBy(c => c.PagoId)
            .Select(g => new { PagoId = g.Key, Urls = g.Select(c => c.ImagenUrl).ToList() })
            .ToDictionaryAsync(x => x.PagoId, x => x.Urls, ct);

        var items = pagos.Select(p => new PagoResponse(
            p.PagoId,
            p.Fecha,
            p.Importe,
            p.Medio,
            p.Estado,
            p.EmpleadoId,
            p.MotivoRechazo,
            p.EmpleadoRevisorId,
            p.FechaRevision,
            comprobantes.GetValueOrDefault(p.PagoId) ?? new List<string>())).ToList();

        return Resultado<List<PagoResponse>>.Ok(items);
    }

    public async Task<Resultado<PagoResponse>> RegistrarPagoAsync(
        int empleadoId,
        int ventaId,
        CrearPagoRequest peticion,
        CancellationToken ct)
    {
        var venta = await db.Ventas.FirstOrDefaultAsync(v => v.VentaId == ventaId, ct);
        if (venta is null)
        {
            return Resultado<PagoResponse>.NoEncontrado($"No existe la venta {ventaId}.");
        }

        var validador = new Validador();

        if (peticion.Importe is null or <= 0)
        {
            validador.Agregar("importe", "Es obligatorio y debe ser mayor que cero.");
        }

        var medio = (peticion.Medio ?? "efectivo").Trim().ToLowerInvariant();
        if (!MediosValidos.Contains(medio))
        {
            validador.Agregar("medio", $"Valor invalido. Permitidos: {string.Join(", ", MediosValidos)}.");
        }

        if (validador.HayErrores)
        {
            return Resultado<PagoResponse>.Invalido(validador.Errores);
        }

        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? (medio == "qr" ? "pendiente_revision" : "confirmado")
            : peticion.Estado.Trim().ToLowerInvariant();

        if (estado is not ("confirmado" or "pendiente_revision"))
        {
            return Resultado<PagoResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["estado"] = ["Valor invalido. Permitidos: confirmado, pendiente_revision."]
            });
        }

        var pago = new Pago
        {
            VentaId = venta.VentaId,
            Fecha = Reloj.Ahora,
            Importe = peticion.Importe!.Value,
            Medio = medio,
            Estado = estado,
            EmpleadoId = empleadoId
        };

        db.Pagos.Add(pago);
        await db.SaveChangesAsync(ct);

        if (estado == "confirmado")
        {
            await RecalcularEstadoPagoAsync(venta, ct);
        }

        await auditoria.RegistrarAsync(
            "pago",
            pago.PagoId.ToString(),
            "INSERT",
            null,
            new { pago.PagoId, pago.VentaId, pago.Importe, pago.Medio, pago.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<PagoResponse>.Creado(
            new PagoResponse(
                pago.PagoId,
                pago.Fecha,
                pago.Importe,
                pago.Medio,
                pago.Estado,
                pago.EmpleadoId,
                null,
                null,
                null,
                Array.Empty<string>()),
            $"/api/ventas/{ventaId}/pagos/{pago.PagoId}");
    }

    public async Task<Resultado<ComprobantePagoResponse>> AdjuntarComprobanteAsync(
        int empleadoId,
        int ventaId,
        int pagoId,
        AdjuntarComprobanteRequest peticion,
        CancellationToken ct)
    {
        var pago = await db.Pagos.FirstOrDefaultAsync(p => p.PagoId == pagoId && p.VentaId == ventaId, ct);
        if (pago is null)
        {
            return Resultado<ComprobantePagoResponse>.NoEncontrado(
                $"No existe el pago {pagoId} en la venta {ventaId}.");
        }

        var validador = new Validador();
        validador.Requerido("imagenUrl", peticion.ImagenUrl, 255);

        if (validador.HayErrores)
        {
            return Resultado<ComprobantePagoResponse>.Invalido(validador.Errores);
        }

        var comprobante = new ComprobantePago
        {
            PagoId = pago.PagoId,
            ImagenUrl = peticion.ImagenUrl!.Trim(),
            FechaAdjunto = Reloj.Ahora,
            EmpleadoId = empleadoId
        };

        db.ComprobantesPago.Add(comprobante);

        // RF34 - un pago QR con comprobante queda pendiente hasta su revision.
        if (pago.Estado == "confirmado")
        {
            pago.Estado = "pendiente_revision";
        }

        await db.SaveChangesAsync(ct);

        var venta = await db.Ventas.FirstAsync(v => v.VentaId == ventaId, ct);
        await RecalcularEstadoPagoAsync(venta, ct);

        await auditoria.RegistrarAsync(
            "comprobante_pago",
            comprobante.ComprobantePagoId.ToString(),
            "INSERT",
            null,
            new { comprobante.ComprobantePagoId, comprobante.PagoId, comprobante.ImagenUrl },
            empleadoId,
            null,
            ct);

        return Resultado<ComprobantePagoResponse>.Creado(
            new ComprobantePagoResponse(comprobante.ComprobantePagoId, comprobante.ImagenUrl, pago.Estado),
            $"/api/ventas/{ventaId}/pagos/{pagoId}/comprobante");
    }

    public async Task<Resultado<PagoResponse>> RevisarPagoAsync(
        int empleadoId,
        int ventaId,
        int pagoId,
        RevisarPagoRequest peticion,
        CancellationToken ct)
    {
        var pago = await db.Pagos.FirstOrDefaultAsync(p => p.PagoId == pagoId && p.VentaId == ventaId, ct);
        if (pago is null)
        {
            return Resultado<PagoResponse>.NoEncontrado($"No existe el pago {pagoId} en la venta {ventaId}.");
        }

        if (pago.Estado != "pendiente_revision")
        {
            return Resultado<PagoResponse>.Conflicto("pago_no_pendiente",
                $"El pago esta en estado '{pago.Estado}' y no requiere revision.");
        }

        var validador = new Validador();

        if (peticion.Aprobar is null)
        {
            validador.Agregar("aprobar", "Es obligatorio indicar si se aprueba o rechaza.");
        }

        if (peticion.Aprobar is false)
        {
            validador.Requerido("motivo", peticion.Motivo, 500);
        }

        if (validador.HayErrores)
        {
            return Resultado<PagoResponse>.Invalido(validador.Errores);
        }

        var anterior = pago.Estado;

        pago.Estado = peticion.Aprobar is true ? "confirmado" : "rechazado";
        pago.EmpleadoRevisorId = empleadoId;
        pago.FechaRevision = Reloj.Ahora;
        pago.MotivoRechazo = peticion.Aprobar is true ? null : peticion.Motivo!.Trim();

        await db.SaveChangesAsync(ct);

        var venta = await db.Ventas.FirstAsync(v => v.VentaId == ventaId, ct);
        await RecalcularEstadoPagoAsync(venta, ct);

        await auditoria.RegistrarAsync(
            "pago",
            pago.PagoId.ToString(),
            "UPDATE",
            new { estado = anterior },
            new { pago.Estado, pago.EmpleadoRevisorId, pago.FechaRevision, pago.MotivoRechazo },
            empleadoId,
            null,
            ct);

        return Resultado<PagoResponse>.Ok(new PagoResponse(
            pago.PagoId,
            pago.Fecha,
            pago.Importe,
            pago.Medio,
            pago.Estado,
            pago.EmpleadoId,
            pago.MotivoRechazo,
            pago.EmpleadoRevisorId,
            pago.FechaRevision,
            Array.Empty<string>()));
    }

    public async Task<Resultado<FacturaResponse>> ObtenerComprobanteAsync(int ventaId, CancellationToken ct)
    {
        var factura = await db.Facturas
            .AsNoTracking()
            .Where(f => f.VentaId == ventaId)
            .Select(f => new FacturaResponse(f.ComprobanteId, f.Numero, f.FechaEmision, f.Total, f.EstadoPago))
            .FirstOrDefaultAsync(ct);

        return factura is null
            ? Resultado<FacturaResponse>.NoEncontrado(
                "La venta no tiene comprobante; se genera al confirmar una venta.")
            : Resultado<FacturaResponse>.Ok(factura);
    }

    private async Task RecalcularEstadoPagoAsync(Venta venta, CancellationToken ct)
    {
        var pagado = await db.Pagos
            .Where(p => p.VentaId == venta.VentaId && p.Estado == "confirmado")
            .SumAsync(p => (decimal?)p.Importe, ct) ?? 0m;

        var pagoIds = await db.Pagos.Where(p => p.VentaId == venta.VentaId).Select(p => p.PagoId).ToListAsync(ct);
        var reembolsado = await db.Reembolsos.Where(r => r.Estado == "confirmado" && pagoIds.Contains(r.PagoId)).SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;
        var pagadoNeto = Math.Max(0m, pagado - reembolsado);
        venta.EstadoPago = pagadoNeto <= 0
            ? "pendiente"
            : pagadoNeto >= venta.Total ? "pagado" : "parcial";

        var invoice = await db.Facturas.FirstOrDefaultAsync(f => f.VentaId == venta.VentaId, ct);
        if (invoice is not null) invoice.EstadoPago = venta.EstadoPago;

        await db.SaveChangesAsync(ct);
    }

    private async Task<VentaDetalleResponse?> ConstruirDetalleAsync(int ventaId, CancellationToken ct)
    {
        var venta = await db.Ventas
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Detalles).ThenInclude(d => d.Formato).ThenInclude(f => f.Producto)
            .Include(v => v.Pagos)
            .Include(v => v.Factura)
            .FirstOrDefaultAsync(v => v.VentaId == ventaId, ct);

        if (venta is null)
        {
            return null;
        }

        var loteIds = venta.Detalles.Select(d => d.LoteId).Distinct().ToList();
        var lotes = await db.Lotes
            .Where(l => loteIds.Contains(l.LoteId))
            .Select(l => new { l.LoteId, l.CodigoLote })
            .ToDictionaryAsync(l => l.LoteId, l => l.CodigoLote, ct);

        var pagoIds = venta.Pagos.Select(p => p.PagoId).ToList();

        var comprobantes = await db.ComprobantesPago
            .Where(c => pagoIds.Contains(c.PagoId))
            .GroupBy(c => c.PagoId)
            .Select(g => new { PagoId = g.Key, Urls = g.Select(c => c.ImagenUrl).ToList() })
            .ToDictionaryAsync(x => x.PagoId, x => x.Urls, ct);

        var reembolsado = await db.Reembolsos
            .Where(r => r.Estado == "confirmado" && pagoIds.Contains(r.PagoId))
            .SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;

        var pagado = venta.Pagos
            .Where(p => p.Estado == "confirmado")
            .Sum(p => p.Importe);

        var lineas = venta.Detalles
            .OrderBy(d => d.Formato.Producto.Nombre)
            .Select(d => new LineaVentaResponse(
                d.LoteId,
                lotes.GetValueOrDefault(d.LoteId),
                d.FormatoId,
                d.Formato.Nombre,
                d.Formato.ProductoId,
                d.Formato.Producto.Nombre,
                d.CantidadPaquetes,
                d.UnidadesEquivalentes,
                d.PrecioUnitarioCobrado,
                d.DescuentoLinea,
                (d.CantidadPaquetes * d.PrecioUnitarioCobrado) - d.DescuentoLinea))
            .ToList();

        var pagos = venta.Pagos
            .OrderBy(p => p.Fecha)
            .Select(p => new PagoResponse(
                p.PagoId,
                p.Fecha,
                p.Importe,
                p.Medio,
                p.Estado,
                p.EmpleadoId,
                p.MotivoRechazo,
                p.EmpleadoRevisorId,
                p.FechaRevision,
                comprobantes.GetValueOrDefault(p.PagoId) ?? new List<string>()))
            .ToList();

        var factura = venta.Factura is null
            ? null
            : new FacturaResponse(
                venta.Factura.ComprobanteId,
                venta.Factura.Numero,
                venta.Factura.FechaEmision,
                venta.Factura.Total,
                venta.Factura.EstadoPago);

        return new VentaDetalleResponse(
            venta.VentaId,
            venta.ClienteId,
            venta.Cliente.RazonSocial,
            venta.Tipo,
            venta.PedidoClienteId,
            venta.Fecha,
            venta.Subtotal,
            venta.DescuentoTotal,
            venta.CostoEnvio,
            venta.Total,
            pagado,
            reembolsado,
            Math.Max(0m, venta.Total - pagado + reembolsado),
            venta.Estado,
            venta.EstadoPago,
            venta.FechaVencimientoPago,
            factura,
            lineas,
            pagos);
    }
}
