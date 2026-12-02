using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml;
using BajoCero.Api.Common;
using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Reportes;

public sealed class ReporteExtendidoServicio(BajoCeroDbContext db)
{
    public async Task<Resultado<object>> RepartoAsync(DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var (start, end) = Range(desde, hasta);
        var deliveries = await db.Entregas.AsNoTracking().Where(e => e.FechaHoraEstado >= start && e.FechaHoraEstado < end)
            .OrderByDescending(e => e.FechaHoraEstado).Select(e => new { e.EntregaId, e.PedidoClienteId, e.RecorridoId, e.OrdenParada, e.Estado, e.Incidencias, e.FechaHoraEstado,
                cliente = db.PedidosCliente.Where(p => p.PedidoClienteId == e.PedidoClienteId).Select(p => p.Cliente.RazonSocial).FirstOrDefault(),
                repartidor = db.Recorridos.Where(r => r.RecorridoId == e.RecorridoId).Select(r => r.Asignacion.Repartidor.Empleado.Nombres + " " + r.Asignacion.Repartidor.Empleado.Apellidos).FirstOrDefault(),
                placa = db.Recorridos.Where(r => r.RecorridoId == e.RecorridoId).Select(r => r.Asignacion.Vehiculo.Placa).FirstOrDefault(),
                intentos = db.IntentosEntrega.Where(i => i.EntregaId == e.EntregaId).Select(i => new { i.NumeroIntento, i.FechaHora, i.Resultado, i.MotivoFallo }).ToList() }).ToListAsync(ct);
        var closings = await db.CargasRecorrido.AsNoTracking().Where(c => db.Recorridos.Any(r => r.RecorridoId == c.RecorridoId && r.Fecha >= DateOnly.FromDateTime(start) && r.Fecha < DateOnly.FromDateTime(end)))
            .Select(c => new { c.RecorridoId, c.LoteId, c.FormatoId, c.CantidadCargada, c.CantidadEntregada, c.CantidadRetornada, c.CantidadPerdida, c.Justificacion }).ToListAsync(ct);
        return Resultado<object>.Ok(new { desde = DateOnly.FromDateTime(start), hasta = DateOnly.FromDateTime(end.AddDays(-1)), entregas = deliveries,
            recorridos = closings.GroupBy(c => c.RecorridoId).Select(g => new { recorridoId = g.Key, carga = g.ToList(), unidadesCargadas = g.Sum(x => x.CantidadCargada), unidadesEntregadas = g.Sum(x => x.CantidadEntregada), unidadesRetornadas = g.Sum(x => x.CantidadRetornada), unidadesPerdidas = g.Sum(x => x.CantidadPerdida) }) });
    }

    public async Task<Resultado<object>> CuentasCobrarAsync(DateOnly? hasta, CancellationToken ct)
    {
        var cutoff = hasta ?? Reloj.Hoy; var when = cutoff.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var sales = await db.Ventas.AsNoTracking().Where(v => v.Estado == "confirmada" && v.Fecha < when)
            .Select(v => new { v.VentaId, v.ClienteId, cliente = v.Cliente.RazonSocial, v.Fecha, v.FechaVencimientoPago, v.Total,
                pagos = v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m,
                reembolsos = db.Reembolsos.Where(r => r.Estado == "confirmado" && v.Pagos.Any(p => p.PagoId == r.PagoId)).Sum(r => (decimal?)r.Importe) ?? 0m }).ToListAsync(ct);
        var debt = sales.Select(s => new { s.VentaId, s.ClienteId, s.cliente, s.Fecha, s.FechaVencimientoPago, s.Total, s.pagos, s.reembolsos,
            saldo = Math.Max(0m, s.Total - s.pagos + s.reembolsos), vencida = s.FechaVencimientoPago != null && s.FechaVencimientoPago < cutoff })
            .Where(s => s.saldo > 0).ToList();
        var charges = await db.CargosReposicion.AsNoTracking().Where(c => c.Estado != "pagado")
            .Select(c => new { c.CargoId, c.Prestamo.ClienteId, cliente = c.Prestamo.Cliente.RazonSocial, c.PrestamoId, c.Cantidad, c.Importe, c.Fecha, c.Estado,
                cobrado = c.Pagos.Sum(p => (decimal?)p.Importe) ?? 0m }).ToListAsync(ct);
        var pendingOrders = await db.PedidosCliente.AsNoTracking().Where(p => new[] { "confirmado", "en_preparacion", "pendiente_reparto", "en_camino", "listo_retiro" }.Contains(p.Estado))
            .Select(p => new { p.PedidoClienteId, p.ClienteId, cliente = p.Cliente.RazonSocial, p.FechaPedido, ventaId = p.Venta == null ? (int?)null : p.Venta.VentaId,
                importe = p.Venta == null ? p.Detalles.Sum(d => d.CantidadPaquetes * d.PrecioUnitarioPactado) + p.CostoEnvio : p.Venta.Total,
                anticipos = p.Venta == null ? 0m : p.Venta.Pagos.Where(pg => pg.Estado == "confirmado").Sum(pg => (decimal?)pg.Importe) ?? 0m }).ToListAsync(ct);
        return Resultado<object>.Ok(new { hasta = cutoff, ventasAdeudadas = debt, cargosReposicion = charges,
            pendientesPedidosNoEntregados = pendingOrders.Select(o => new { o.PedidoClienteId, o.ClienteId, o.cliente, o.FechaPedido, o.ventaId, o.importe, o.anticipos, saldoAnticipado = o.importe - o.anticipos }),
            totalDeudaVentas = debt.Sum(x => x.saldo), totalCargosPendientes = charges.Sum(x => Math.Max(0m, x.Importe - x.cobrado)), totalPedidosPendientes = pendingOrders.Sum(x => Math.Max(0m, x.importe - x.anticipos)) });
    }

    public async Task<Resultado<object>> ActivosAsync(int? clienteId, CancellationToken ct)
    {
        var loans = await db.PrestamosActivo.AsNoTracking().Where(p => clienteId == null || p.ClienteId == clienteId)
            .OrderByDescending(p => p.FechaEntrega).Select(p => new { p.PrestamoId, p.ClienteId, cliente = p.Cliente.RazonSocial, tipoActivo = p.TipoActivo.Nombre,
                p.Cantidad, p.FechaEntrega, p.PlazoDevolucion, p.Estado, valorUnitario = p.TipoActivo.ValorReposicion,
                devuelto = p.Devoluciones.Sum(d => (int?)d.Cantidad) ?? 0, cargos = p.Cargos.Select(c => new { c.CargoId, c.Cantidad, c.Importe, c.Estado, c.Fecha }).ToList() }).ToListAsync(ct);
        return Resultado<object>.Ok(new { prestamos = loans.Select(p => new { p.PrestamoId, p.ClienteId, p.cliente, p.tipoActivo, p.Cantidad, p.FechaEntrega, p.PlazoDevolucion,
            entregados = p.Cantidad, devueltos = p.devuelto, pendientes = Math.Max(0, p.Cantidad - p.devuelto), vencido = p.PlazoDevolucion < Reloj.Hoy && p.Cantidad > p.devuelto,
            p.valorUnitario, p.cargos }), totales = new { unidades = loans.Sum(x => x.Cantidad), devueltas = loans.Sum(x => x.devuelto), pendientes = loans.Sum(x => Math.Max(0, x.Cantidad - x.devuelto)) } });
    }

    public async Task<Resultado<object>> PromocionesAsync(DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var (start, end) = Range(desde, hasta);
        var rows = await db.VentasPromocion.AsNoTracking().Where(vp => db.Ventas.Any(v => v.VentaId == vp.VentaId && v.Estado == "confirmada" && v.Fecha >= start && v.Fecha < end))
            .Select(vp => new { vp.PromocionId, promocion = vp.Promocion.Nombre, vp.VentaId, fecha = vp.Venta.Fecha, cliente = vp.Venta.Cliente.RazonSocial, vp.DescuentoAplicado, vp.CondicionesAplicadas }).ToListAsync(ct);
        return Resultado<object>.Ok(new { desde = DateOnly.FromDateTime(start), hasta = DateOnly.FromDateTime(end.AddDays(-1)), aplicaciones = rows,
            resumen = rows.GroupBy(x => new { x.PromocionId, x.promocion }).Select(g => new { g.Key.PromocionId, g.Key.promocion, ventas = g.Select(x => x.VentaId).Distinct().Count(), descuentoTotal = g.Sum(x => x.DescuentoAplicado) }) });
    }

    public async Task<Resultado<object>> VencimientosAsync(int? dias, CancellationToken ct)
    {
        var today = Reloj.Hoy; var extraDays = dias is null ? (int?)null : Math.Clamp(dias.Value, 0, 365);
        var lots = await db.Lotes.AsNoTracking().Where(l => l.FechaVencimiento != null && l.Estado != "no_apto"
                && l.FechaVencimiento <= today.AddDays(extraDays ?? l.Orden.Producto.PlazoAlertaVencimiento ?? 30))
            .Select(l => new { l.LoteId, l.CodigoLote, producto = l.Orden.Producto.Nombre, l.FechaElaboracion, l.FechaVencimiento,
                plazoAlerta = l.Orden.Producto.PlazoAlertaVencimiento, l.Estado,
                ubicaciones = l.Existencias.Select(s => new { s.AlmacenamientoId, almacen = s.Almacenamiento.Nombre, s.FormatoId, formato = s.Formato.Nombre, s.CantidadFisica, s.CantidadReservada, s.CantidadNoApta }) }).ToListAsync(ct);
        return Resultado<object>.Ok(new { hoy = today, diasAnticipacion = extraDays,
            lotes = lots.Select(l => new { l.LoteId, l.CodigoLote, l.producto, l.FechaElaboracion, l.FechaVencimiento, l.plazoAlerta, l.Estado,
                vencido = l.FechaVencimiento < today, ubicaciones = l.ubicaciones,
                fisico = l.ubicaciones.Sum(x => x.CantidadFisica), disponible = l.ubicaciones.Sum(x => x.CantidadFisica - x.CantidadReservada - x.CantidadNoApta) }) });
    }

    public async Task<Resultado<object>> MovimientosAsync(DateOnly? desde, DateOnly? hasta, int? productoId, int? insumoId, CancellationToken ct)
    {
        var (start, end) = Range(desde, hasta);
        var q = db.MovimientosInventario.AsNoTracking().Where(m => m.FechaHora >= start && m.FechaHora < end);
        if (insumoId.HasValue) q = q.Where(m => m.InsumoId == insumoId);
        if (productoId.HasValue) q = q.Where(m => m.Formato != null && m.Formato.ProductoId == productoId);
        var rows = await q.OrderByDescending(m => m.FechaHora).Select(m => new { m.MovimientoId, m.Tipo, m.Cantidad, m.FechaHora, m.LoteId,
            productoId = m.Formato == null ? null : (int?)m.Formato.ProductoId, producto = m.Formato == null ? null : m.Formato.Producto.Nombre,
            m.FormatoId, formato = m.Formato == null ? null : m.Formato.Nombre, m.InsumoId, insumo = m.Insumo == null ? null : m.Insumo.Nombre,
            m.AlmacenamientoOrigenId, origen = m.AlmacenamientoOrigen == null ? null : m.AlmacenamientoOrigen.Nombre,
            m.AlmacenamientoDestinoId, destino = m.AlmacenamientoDestino == null ? null : m.AlmacenamientoDestino.Nombre,
            m.Motivo, m.EmpleadoId, empleado = m.Empleado == null ? null : m.Empleado.Nombres + " " + m.Empleado.Apellidos, m.OperacionOrigen, m.OperacionOrigenId }).ToListAsync(ct);
        return Resultado<object>.Ok(new { desde = DateOnly.FromDateTime(start), hasta = DateOnly.FromDateTime(end.AddDays(-1)), movimientos = rows });
    }

    public async Task<Resultado<object>> ComprasAsync(DateOnly? desde, DateOnly? hasta, int? proveedorId, CancellationToken ct)
    {
        var (start, end) = Range(desde, hasta);
        var rows = await db.PedidosInsumo.AsNoTracking().Where(p => p.FechaPedido >= DateOnly.FromDateTime(start) && p.FechaPedido < DateOnly.FromDateTime(end))
            .Where(p => proveedorId == null || p.ProveedorId == proveedorId)
            .Select(p => new { p.PedidoId, p.ProveedorId, proveedor = p.Proveedor.RazonSocial, p.FechaPedido, p.Estado,
                lineas = p.Detalles.Select(d => new { d.InsumoId, insumo = d.Insumo.Nombre, d.CantidadSolicitada, d.CostoUnitario,
                    recibida = db.DetallesRecepcion.Where(r => r.InsumoId == d.InsumoId && p.Recepciones.Any(pr => pr.RecepcionId == r.RecepcionId)).Sum(r => (decimal?)r.CantidadRecibida) ?? 0m }).ToList() }).ToListAsync(ct);
        return Resultado<object>.Ok(new { desde = DateOnly.FromDateTime(start), hasta = DateOnly.FromDateTime(end.AddDays(-1)), compras = rows.Select(p => new { p.PedidoId, p.ProveedorId, p.proveedor, p.FechaPedido, p.Estado,
            lineas = p.lineas.Select(l => new { l.InsumoId, l.insumo, l.CantidadSolicitada, l.recibida, pendiente = Math.Max(0m, l.CantidadSolicitada - l.recibida), l.CostoUnitario,
                costoSolicitado = l.CantidadSolicitada * l.CostoUnitario, costoRecibido = l.recibida * l.CostoUnitario }) }) });
    }

    public async Task<Resultado<object>> MasVendidosAsync(DateOnly? desde, DateOnly? hasta, string? ordenarPor, int? limite, CancellationToken ct)
    {
        var (start, end) = Range(desde, hasta); var mode = (ordenarPor ?? "unidades").Trim().ToLowerInvariant();
        if (mode is not ("unidades" or "importe")) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["ordenarPor"] = ["Usa unidades o importe."] });
        var rows = await db.DetallesVenta.AsNoTracking().Where(d => db.Ventas.Any(v => v.VentaId == d.VentaId && v.Estado == "confirmada" && v.Fecha >= start && v.Fecha < end))
            .GroupBy(d => new { d.Formato.ProductoId, d.Formato.Producto.Nombre })
            .Select(g => new { g.Key.ProductoId, producto = g.Key.Nombre, paquetes = g.Sum(x => x.CantidadPaquetes), unidades = g.Sum(x => x.UnidadesEquivalentes),
                bruto = g.Sum(x => x.CantidadPaquetes * x.PrecioUnitarioCobrado), descuentos = g.Sum(x => x.DescuentoLinea), neto = g.Sum(x => x.CantidadPaquetes * x.PrecioUnitarioCobrado - x.DescuentoLinea) }).ToListAsync(ct);
        var ordered = mode == "unidades" ? rows.OrderByDescending(x => x.unidades) : rows.OrderByDescending(x => x.neto);
        return Resultado<object>.Ok(new { desde = DateOnly.FromDateTime(start), hasta = DateOnly.FromDateTime(end.AddDays(-1)), ordenarPor = mode, productos = ordered.Take(Math.Clamp(limite ?? 20, 1, 100)).ToList() });
    }

    public async Task<Resultado<object>> CancelacionesAsync(DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var (start, end) = Range(desde, hasta);
        var rows = await db.PedidosCliente.AsNoTracking().Where(p => p.Estado == "cancelado" && p.FechaCancelacion >= start && p.FechaCancelacion < end)
            .Select(p => new { p.PedidoClienteId, p.FechaCancelacion, p.MotivoCancelacion, p.EmpleadoCancelaId, p.ClienteId, cliente = p.Cliente.RazonSocial,
                ventaId = p.Venta == null ? (int?)null : p.Venta.VentaId,
                pagos = p.Venta == null ? 0m : p.Venta.Pagos.Where(x => x.Estado == "confirmado").Sum(x => (decimal?)x.Importe) ?? 0m,
                reembolsado = db.Reembolsos.Where(r => r.PedidoClienteId == p.PedidoClienteId && r.Estado == "confirmado").Sum(r => (decimal?)r.Importe) ?? 0m }).ToListAsync(ct);
        return Resultado<object>.Ok(new { desde = DateOnly.FromDateTime(start), hasta = DateOnly.FromDateTime(end.AddDays(-1)), cancelaciones = rows.Select(x => new { x.PedidoClienteId, x.FechaCancelacion, x.MotivoCancelacion, x.EmpleadoCancelaId, x.ClienteId, x.cliente, x.ventaId, importePagado = x.pagos, importeReembolsado = x.reembolsado, importePendiente = Math.Max(0m, x.pagos - x.reembolsado) }) });
    }

    public async Task<Resultado<object>> PanelAsync(CancellationToken ct)
    {
        var today = Reloj.Hoy.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc); var tomorrow = today.AddDays(1);
        var sales = await db.Ventas.Where(v => v.Estado == "confirmada" && v.Fecha >= today && v.Fecha < tomorrow).Select(v => v.Total).ToListAsync(ct);
        var counts = await db.PedidosCliente.GroupBy(p => p.Estado).Select(g => new { estado = g.Key, cantidad = g.Count() }).ToListAsync(ct);
        var openDeliveries = await db.Entregas.CountAsync(e => new[] { "en_camino", "en_atencion" }.Contains(e.Estado), ct);
        var debts = await db.Ventas.Where(v => v.Estado == "confirmada").Select(v => new { v.Total,
            pagado = v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m,
            reembolsado = db.Reembolsos.Where(r => r.Estado == "confirmado" && v.Pagos.Any(p => p.PagoId == r.PagoId)).Sum(r => (decimal?)r.Importe) ?? 0m }).ToListAsync(ct);
        var debt = debts.Sum(v => Math.Max(0m, v.Total - v.pagado + v.reembolsado));
        var pendingRefunds = await db.Reembolsos.Where(r => r.Estado == "pendiente").SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;
        var alerts = await db.Alertas.CountAsync(a => a.Estado == "activa", ct);
        var pendingOrders = await db.PedidosCliente.CountAsync(p => new[] { "confirmado", "en_preparacion", "pendiente_reparto", "en_camino", "listo_retiro", "entrega_fallida" }.Contains(p.Estado), ct);
        var pendingOrderValue = await db.Ventas.Where(v => v.Estado == "pendiente" && v.PedidoClienteId != null)
            .SumAsync(v => (decimal?)v.Total - (v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m), ct) ?? 0m;
        return Resultado<object>.Ok(new { fecha = Reloj.Hoy, ventasConfirmadas = sales.Count, importeVentas = sales.Sum(), pedidos = counts,
            pedidosPendientes = pendingOrders, pedidosNoEntregados = Math.Max(0m, pendingOrderValue),
            entregasEnCurso = openDeliveries, cuentasPorCobrar = Math.Max(0m, debt), reembolsosPendientes = pendingRefunds, alertasActivas = alerts });
    }

    public async Task<Resultado<byte[]>> ExportarAsync(string reporte, DateOnly? desde, DateOnly? hasta,
        int? clienteId, int? dias, int? productoId, int? insumoId, int? proveedorId,
        string? ordenarPor, int? limite, CancellationToken ct)
    {
        var result = reporte.Trim().ToLowerInvariant() switch
        {
            "reparto" => await RepartoAsync(desde, hasta, ct),
            "cobranza" => await CuentasCobrarAsync(hasta, ct),
            "activos" => await ActivosAsync(clienteId, ct),
            "promociones" => await PromocionesAsync(desde, hasta, ct),
            "vencimientos" => await VencimientosAsync(dias, ct),
            "movimientos" => await MovimientosAsync(desde, hasta, productoId, insumoId, ct),
            "compras" => await ComprasAsync(desde, hasta, proveedorId, ct),
            "mas-vendidos" => await MasVendidosAsync(desde, hasta, ordenarPor ?? "unidades", limite ?? 100, ct),
            "cancelaciones" => await CancelacionesAsync(desde, hasta, ct),
            _ => Resultado<object>.NoEncontrado("Tipo de reporte no soportado para exportación.")
        };
        if (result.Estado != EstadoResultado.Ok) return Resultado<byte[]>.NoEncontrado(result.Detalle ?? "No se pudo generar el reporte.", result.Codigo ?? "reporte_no_encontrado");
        return Resultado<byte[]>.Ok(ExcelSimple.Crear(result.Valor));
    }

    private static (DateTime Start, DateTime End) Range(DateOnly? from, DateOnly? to)
    {
        var startDate = from ?? Reloj.Hoy.AddDays(-30); var endDate = to ?? Reloj.Hoy;
        return (startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), endDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }
}

internal static class ExcelSimple
{
    public static byte[] Crear(object? value)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            Write(zip, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            Write(zip, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Write(zip, "xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Reporte\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Write(zip, "xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            var rows = new List<(string Path, string Value)> { ("Ruta", "Valor") };
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(value)); Flatten(doc.RootElement, "", rows);
            var entry = zip.CreateEntry("xl/worksheets/sheet1.xml"); using var stream = entry.Open(); using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), OmitXmlDeclaration = false });
            writer.WriteStartDocument(); writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main"); writer.WriteStartElement("sheetData");
            for (var i = 0; i < rows.Count; i++) { writer.WriteStartElement("row"); writer.WriteAttributeString("r", (i + 1).ToString()); Cell(writer, "A" + (i + 1), rows[i].Path); Cell(writer, "B" + (i + 1), rows[i].Value); writer.WriteEndElement(); }
            writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndDocument();
        }
        return output.ToArray();
    }
    private static void Flatten(JsonElement node, string path, List<(string Path, string Value)> rows)
    {
        if (node.ValueKind == JsonValueKind.Object) { foreach (var prop in node.EnumerateObject()) Flatten(prop.Value, string.IsNullOrEmpty(path) ? prop.Name : path + "." + prop.Name, rows); }
        else if (node.ValueKind == JsonValueKind.Array) { var i = 0; foreach (var item in node.EnumerateArray()) Flatten(item, $"{path}[{i++}]", rows); }
        else rows.Add((path, node.ValueKind == JsonValueKind.String ? node.GetString() ?? "" : node.ToString()));
    }
    private static void Cell(XmlWriter writer, string reference, string value)
    {
        writer.WriteStartElement("c"); writer.WriteAttributeString("r", reference); writer.WriteAttributeString("t", "inlineStr"); writer.WriteStartElement("is"); writer.WriteStartElement("t"); writer.WriteAttributeString("xml", "space", null, "preserve"); writer.WriteString(value); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
    }
    private static void Write(ZipArchive zip, string name, string content) { var entry = zip.CreateEntry(name); using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)); writer.Write(content); }
}
