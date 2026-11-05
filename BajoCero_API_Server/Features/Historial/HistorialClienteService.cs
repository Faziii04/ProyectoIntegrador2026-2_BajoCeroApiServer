using BajoCero.Api.Common;
using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Historial;

public sealed record FacturaHistorialDto(string Numero, DateTime FechaEmision, decimal Total, string EstadoPago);

public sealed record DetalleVentaHistorialDto(
    int FormatoId,
    string Formato,
    string Producto,
    string Presentacion,
    string Categoria,
    int CantidadPaquetes,
    int UnidadesEquivalentes,
    decimal PrecioUnitario,
    decimal DescuentoLinea,
    decimal Importe);

public sealed record PagoHistorialDto(
    int PagoId,
    DateTime Fecha,
    decimal Importe,
    string Medio,
    string Estado,
    string? MotivoRechazo);

public sealed record VentaHistorialDto(
    int VentaId,
    DateTime Fecha,
    string Tipo,
    string Estado,
    string EstadoPago,
    decimal Subtotal,
    decimal DescuentoTotal,
    decimal CostoEnvio,
    decimal Total,
    int? PedidoClienteId,
    DateOnly? FechaVencimientoPago,
    FacturaHistorialDto? Factura,
    IReadOnlyList<DetalleVentaHistorialDto> Productos,
    IReadOnlyList<PagoHistorialDto> Pagos);

public sealed record DetallePedidoHistorialDto(
    int FormatoId,
    string Formato,
    string Producto,
    int CantidadPaquetes,
    int UnidadesEquivalentes,
    decimal PrecioUnitario,
    decimal Importe);

public sealed record CambioEstadoPedidoDto(
    string? EstadoAnterior,
    string EstadoNuevo,
    DateTime FechaHora,
    int? EmpleadoId,
    int? ClienteId);

public sealed record PedidoHistorialDto(
    int PedidoClienteId,
    DateTime FechaPedido,
    string Modalidad,
    string Estado,
    decimal CostoEnvio,
    string? DestinoDireccion,
    string? Observaciones,
    string? MotivoCancelacion,
    DateTime? FechaCancelacion,
    int? VentaId,
    decimal? Total,
    string? EstadoPago,
    string? NumeroFactura,
    IReadOnlyList<DetallePedidoHistorialDto> Productos,
    IReadOnlyList<CambioEstadoPedidoDto> Historial);

public sealed record ClienteHistorialResumenDto(
    int ClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Correo,
    string? Telefono,
    string Estado,
    DateOnly FechaRegistro);

public sealed record ResumenHistorialDto(
    int TotalCompras,
    decimal ImporteTotal,
    decimal SaldoPendiente,
    int TotalPedidos,
    int PedidosCancelados,
    DateTime? UltimaCompra);

public sealed record HistorialClienteDto(
    ClienteHistorialResumenDto Cliente,
    ResumenHistorialDto Resumen,
    IReadOnlyList<VentaHistorialDto> Compras,
    IReadOnlyList<PedidoHistorialDto> Pedidos);

/// <summary>RF30 - Historial de compras y pedidos por cliente.</summary>
public sealed class HistorialClienteService(BajoCeroDbContext db)
{
    public async Task<bool> ClienteExisteAsync(int clienteId, CancellationToken ct)
        => await db.Clientes.AnyAsync(c => c.ClienteId == clienteId, ct);

    public async Task<ResultadoPaginado<VentaHistorialDto>> ComprasAsync(
        int clienteId,
        DateOnly? desde,
        DateOnly? hasta,
        string? estado,
        int pagina,
        int tamano,
        CancellationToken ct)
    {
        var consulta = db.Ventas.AsNoTracking().Where(v => v.ClienteId == clienteId);

        if (desde is not null)
        {
            var desdeUtc = FechaUtc(desde.Value, TimeOnly.MinValue);
            consulta = consulta.Where(v => v.Fecha >= desdeUtc);
        }

        if (hasta is not null)
        {
            var hastaUtc = FechaUtc(hasta.Value, TimeOnly.MaxValue);
            consulta = consulta.Where(v => v.Fecha <= hastaUtc);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoFiltro = estado.Trim();
            consulta = consulta.Where(v => v.Estado == estadoFiltro || v.EstadoPago == estadoFiltro);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(v => v.Fecha)
            .ThenByDescending(v => v.VentaId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(v => new VentaHistorialDto(
                v.VentaId,
                v.Fecha,
                v.Tipo,
                v.Estado,
                v.EstadoPago,
                v.Subtotal,
                v.DescuentoTotal,
                v.CostoEnvio,
                v.Total,
                v.PedidoClienteId,
                v.FechaVencimientoPago,
                v.Factura == null
                    ? null
                    : new FacturaHistorialDto(v.Factura.Numero, v.Factura.FechaEmision, v.Factura.Total, v.Factura.EstadoPago),
                v.Detalles
                    .OrderBy(d => d.FormatoId)
                    .Select(d => new DetalleVentaHistorialDto(
                        d.FormatoId,
                        d.Formato.Nombre,
                        d.Formato.Producto.Nombre,
                        d.Formato.Producto.Presentacion,
                        d.Formato.Producto.Categoria,
                        d.CantidadPaquetes,
                        d.UnidadesEquivalentes,
                        d.PrecioUnitarioCobrado,
                        d.DescuentoLinea,
                        Math.Round(d.CantidadPaquetes * d.PrecioUnitarioCobrado - d.DescuentoLinea, 2)))
                    .ToList(),
                v.Pagos
                    .OrderBy(p => p.Fecha)
                    .Select(p => new PagoHistorialDto(p.PagoId, p.Fecha, p.Importe, p.Medio, p.Estado, p.MotivoRechazo))
                    .ToList()))
            .ToListAsync(ct);

        return new ResultadoPaginado<VentaHistorialDto>(items, new Paginacion(pagina, tamano, total));
    }

    public async Task<ResultadoPaginado<PedidoHistorialDto>> PedidosAsync(
        int clienteId,
        DateOnly? desde,
        DateOnly? hasta,
        string? estado,
        int pagina,
        int tamano,
        CancellationToken ct)
    {
        var consulta = db.PedidosCliente.AsNoTracking().Where(p => p.ClienteId == clienteId);

        if (desde is not null)
        {
            var desdeUtc = FechaUtc(desde.Value, TimeOnly.MinValue);
            consulta = consulta.Where(p => p.FechaPedido >= desdeUtc);
        }

        if (hasta is not null)
        {
            var hastaUtc = FechaUtc(hasta.Value, TimeOnly.MaxValue);
            consulta = consulta.Where(p => p.FechaPedido <= hastaUtc);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoFiltro = estado.Trim();
            consulta = consulta.Where(p => p.Estado == estadoFiltro);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(p => p.FechaPedido)
            .ThenByDescending(p => p.PedidoClienteId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(p => new PedidoHistorialDto(
                p.PedidoClienteId,
                p.FechaPedido,
                p.Modalidad,
                p.Estado,
                p.CostoEnvio,
                p.DestinoDireccion,
                p.Observaciones,
                p.MotivoCancelacion,
                p.FechaCancelacion,
                p.Venta == null ? null : p.Venta.VentaId,
                p.Venta == null ? null : p.Venta.Total,
                p.Venta == null ? null : p.Venta.EstadoPago,
                p.Venta != null && p.Venta.Factura != null ? p.Venta.Factura.Numero : null,
                p.Detalles
                    .OrderBy(d => d.FormatoId)
                    .Select(d => new DetallePedidoHistorialDto(
                        d.FormatoId,
                        d.Formato.Nombre,
                        d.Formato.Producto.Nombre,
                        d.CantidadPaquetes,
                        d.UnidadesEquivalentes,
                        d.PrecioUnitarioPactado,
                        Math.Round(d.CantidadPaquetes * d.PrecioUnitarioPactado, 2)))
                    .ToList(),
                p.HistorialEstados
                    .OrderBy(h => h.FechaHora)
                    .Select(h => new CambioEstadoPedidoDto(h.EstadoAnterior, h.EstadoNuevo, h.FechaHora, h.EmpleadoId, h.ClienteId))
                    .ToList()))
            .ToListAsync(ct);

        return new ResultadoPaginado<PedidoHistorialDto>(items, new Paginacion(pagina, tamano, total));
    }

    public async Task<HistorialClienteDto?> ResumenAsync(int clienteId, CancellationToken ct)
    {
        var cliente = await db.Clientes
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId)
            .Select(c => new ClienteHistorialResumenDto(
                c.ClienteId,
                c.Tipo,
                c.RazonSocial,
                c.Ci,
                c.Nit,
                c.Correo,
                c.Telefono,
                c.Estado,
                c.FechaRegistro))
            .FirstOrDefaultAsync(ct);

        if (cliente is null)
        {
            return null;
        }

        var estadisticasCompras = await db.Ventas
            .Where(v => v.ClienteId == clienteId)
            .GroupBy(_ => 1)
            .Select(grupo => new
            {
                Total = grupo.Count(),
                Importe = grupo.Sum(v => v.Total),
                SaldoPendiente = grupo.Sum(v => v.EstadoPago == "pagado" ? 0m : v.Total),
                UltimaCompra = grupo.Max(v => (DateTime?)v.Fecha)
            })
            .FirstOrDefaultAsync(ct);

        var estadisticasPedidos = await db.PedidosCliente
            .Where(p => p.ClienteId == clienteId)
            .GroupBy(_ => 1)
            .Select(grupo => new
            {
                Total = grupo.Count(),
                Cancelados = grupo.Sum(p => p.Estado == "cancelado" ? 1 : 0)
            })
            .FirstOrDefaultAsync(ct);

        var totalCompras = estadisticasCompras?.Total ?? 0;
        var importeTotal = estadisticasCompras?.Importe ?? 0m;
        var saldoPendiente = estadisticasCompras?.SaldoPendiente ?? 0m;
        var ultimaCompra = estadisticasCompras?.UltimaCompra;
        var totalPedidos = estadisticasPedidos?.Total ?? 0;
        var pedidosCancelados = estadisticasPedidos?.Cancelados ?? 0;

        var compras = await ComprasAsync(clienteId, null, null, null, 1, 10, ct);
        var pedidos = await PedidosAsync(clienteId, null, null, null, 1, 10, ct);

        return new HistorialClienteDto(
            cliente,
            new ResumenHistorialDto(totalCompras, importeTotal, saldoPendiente, totalPedidos, pedidosCancelados, ultimaCompra),
            compras.Items,
            pedidos.Items);
    }

    private static DateTime FechaUtc(DateOnly fecha, TimeOnly hora)
        => DateTime.SpecifyKind(fecha.ToDateTime(hora), DateTimeKind.Utc);
}
