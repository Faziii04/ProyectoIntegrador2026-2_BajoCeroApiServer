using BajoCero.Api.Common;
using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Reportes;

/// <summary>Reportes de ventas, produccion y costos e inventario (RF77, RF78, RF79).</summary>
public sealed class ReporteServicio(BajoCeroDbContext db)
{
    public async Task<Resultado<ReporteVentasResponse>> VentasAsync(
        FiltroReporteVentas filtro,
        CancellationToken ct)
    {
        var (inicio, fin) = Rango(filtro.Desde, filtro.Hasta);

        var ventas = await db.Ventas
            .AsNoTracking()
            .Where(v => v.Estado == "confirmada" && v.Fecha >= inicio && v.Fecha < fin)
            .Where(v => filtro.ClienteId == null || v.ClienteId == filtro.ClienteId.Value)
            .Select(v => new { v.VentaId, v.Total, v.DescuentoTotal, v.CostoEnvio, v.EstadoPago })
            .ToListAsync(ct);

        var ids = ventas.Select(v => v.VentaId).ToList();

        var lineas = await db.DetallesVenta
            .AsNoTracking()
            .Where(d => ids.Contains(d.VentaId))
            .Where(d => filtro.ProductoId == null || d.Formato.ProductoId == filtro.ProductoId.Value)
            .Select(d => new
            {
                d.Formato.ProductoId,
                Producto = d.Formato.Producto.Nombre,
                d.CantidadPaquetes,
                d.UnidadesEquivalentes,
                d.PrecioUnitarioCobrado,
                d.DescuentoLinea
            })
            .ToListAsync(ct);

        var pagos = await db.Pagos
            .AsNoTracking()
            .Where(p => ids.Contains(p.VentaId) && p.Estado == "confirmado")
            .Select(p => new { p.Medio, p.Importe })
            .ToListAsync(ct);

        var porProducto = lineas
            .GroupBy(l => new { l.ProductoId, l.Producto })
            .Select(g => new ReporteVentasFilaResponse(
                g.Key.ProductoId,
                g.Key.Producto,
                g.Sum(x => x.CantidadPaquetes),
                g.Sum(x => x.UnidadesEquivalentes),
                g.Sum(x => x.CantidadPaquetes * x.PrecioUnitarioCobrado),
                g.Sum(x => x.DescuentoLinea),
                g.Sum(x => (x.CantidadPaquetes * x.PrecioUnitarioCobrado) - x.DescuentoLinea)))
            .OrderByDescending(f => f.ImporteNeto)
            .ToList();

        var porMedio = pagos
            .GroupBy(p => p.Medio)
            .Select(g => new MedioPagoResponse(g.Key, g.Count(), g.Sum(x => x.Importe)))
            .OrderByDescending(m => m.Importe)
            .ToList();

        var porEstado = ventas
            .GroupBy(v => v.EstadoPago)
            .Select(g => new EstadoCobroResponse(g.Key, g.Count(), g.Sum(x => x.Total)))
            .OrderBy(e => e.EstadoPago)
            .ToList();

        var descuentosVenta = ventas.Sum(v => v.DescuentoTotal);
        var costoEnvio = ventas.Sum(v => v.CostoEnvio);

        return Resultado<ReporteVentasResponse>.Ok(new ReporteVentasResponse(
            DateOnly.FromDateTime(inicio),
            DateOnly.FromDateTime(fin.AddDays(-1)),
            ventas.Count,
            porProducto.Sum(p => p.ImporteBruto),
            porProducto.Sum(p => p.Descuentos) + descuentosVenta,
            costoEnvio,
            porProducto.Sum(p => p.ImporteNeto) - descuentosVenta + costoEnvio,
            porProducto,
            porMedio,
            porEstado));
    }

    public async Task<Resultado<ReporteProduccionResponse>> ProduccionAsync(
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken ct)
    {
        var (inicio, fin) = Rango(desde, hasta);

        var ordenes = await db.OrdenesProduccion
            .AsNoTracking()
            .Where(o => o.FechaCreacion >= inicio && o.FechaCreacion < fin)
            .Select(o => new
            {
                o.OrdenId,
                Producto = o.Producto.Nombre,
                o.Estado,
                o.CantidadPlanificada
            })
            .ToListAsync(ct);

        var ids = ordenes.Select(o => o.OrdenId).ToList();

        var lotes = await db.Lotes
            .AsNoTracking()
            .Where(l => ids.Contains(l.OrdenId))
            .Select(l => new { l.OrdenId, l.LoteId, l.CantidadAprobada, l.CantidadRechazada })
            .ToListAsync(ct);

        var loteIds = lotes.Select(l => l.LoteId).ToList();

        var perdidas = await db.PerdidasProduccion
            .AsNoTracking()
            .Where(p => loteIds.Contains(p.LoteId))
            .Select(p => new { p.LoteId, p.Motivo, p.Cantidad })
            .ToListAsync(ct);

        var consumos = await db.ConsumosInsumo
            .AsNoTracking()
            .Where(c => ids.Contains(c.OrdenId))
            .Select(c => new { c.OrdenId, Costo = (c.CantidadConsumida ?? 0m) * (c.CostoUnitario ?? 0m) })
            .ToListAsync(ct);

        var detalle = ordenes.Select(o =>
        {
            var lotesOrden = lotes.Where(l => l.OrdenId == o.OrdenId).ToList();
            var aprobada = lotesOrden.Sum(l => l.CantidadAprobada);
            var rechazada = lotesOrden.Sum(l => l.CantidadRechazada);
            var costo = consumos.Where(c => c.OrdenId == o.OrdenId).Sum(c => c.Costo);

            var motivos = perdidas
                .Where(p => lotesOrden.Any(l => l.LoteId == p.LoteId))
                .Select(p => $"{p.Motivo} ({p.Cantidad})")
                .Distinct()
                .ToList();

            return new ReporteProduccionFilaResponse(
                o.OrdenId,
                o.Producto,
                o.Estado,
                o.CantidadPlanificada,
                aprobada,
                rechazada,
                aprobada + rechazada,
                costo,
                aprobada > 0 ? costo / aprobada : null,
                motivos);
        }).ToList();

        var ganancia = await GananciaBrutaAsync(inicio, fin, ct);

        return Resultado<ReporteProduccionResponse>.Ok(new ReporteProduccionResponse(
            DateOnly.FromDateTime(inicio),
            DateOnly.FromDateTime(fin.AddDays(-1)),
            detalle.Count,
            detalle.Sum(d => d.Planificada),
            detalle.Sum(d => d.Aprobada),
            detalle.Sum(d => d.Rechazada),
            detalle.Sum(d => d.CostoTotal),
            detalle,
            ganancia));
    }

    public async Task<Resultado<ReporteInventarioResponse>> InventarioAsync(
        FiltroReporteInventario filtro,
        CancellationToken ct)
    {
        var hoy = Reloj.Hoy;

        var insumos = await db.InsumosAlmacenamiento
            .AsNoTracking()
            .Where(e => filtro.AlmacenamientoId == null || e.AlmacenamientoId == filtro.AlmacenamientoId.Value)
            .Select(e => new ExistenciaInsumoReporteResponse(
                e.InsumoId,
                e.Insumo.Nombre,
                e.Insumo.UnidadMedida,
                e.AlmacenamientoId,
                e.Almacenamiento.Nombre,
                e.CantidadActual))
            .ToListAsync(ct);

        var productos = await db.StocksLote
            .AsNoTracking()
            .Where(s => filtro.AlmacenamientoId == null || s.AlmacenamientoId == filtro.AlmacenamientoId.Value)
            .Where(s => filtro.ProductoId == null || s.Formato.ProductoId == filtro.ProductoId.Value)
            .Select(s => new ExistenciaProductoReporteResponse(
                s.Formato.ProductoId,
                s.Formato.Producto.Nombre,
                s.Formato.Nombre,
                s.LoteId,
                s.Lote.CodigoLote,
                s.Lote.FechaVencimiento,
                s.Almacenamiento.Nombre,
                s.CantidadFisica,
                s.CantidadReservada,
                s.CantidadNoApta,
                s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta,
                s.Lote.FechaVencimiento != null && s.Lote.FechaVencimiento < hoy))
            .ToListAsync(ct);

        return Resultado<ReporteInventarioResponse>.Ok(new ReporteInventarioResponse(
            insumos,
            productos,
            insumos.Sum(i => i.Cantidad),
            productos.Sum(p => p.Fisica),
            productos.Sum(p => p.Reservada),
            productos.Sum(p => p.NoApta),
            productos.Sum(p => p.Disponible)));
    }

    /// <summary>RF78 - ganancia bruta usando el costo historico de cada lote.</summary>
    private async Task<List<GananciaProductoResponse>> GananciaBrutaAsync(
        DateTime inicio,
        DateTime fin,
        CancellationToken ct)
    {
        var ventasIds = await db.Ventas
            .Where(v => v.Estado == "confirmada" && v.Fecha >= inicio && v.Fecha < fin)
            .Select(v => v.VentaId)
            .ToListAsync(ct);

        var lineas = await db.DetallesVenta
            .AsNoTracking()
            .Where(d => ventasIds.Contains(d.VentaId))
            .Select(d => new
            {
                d.LoteId,
                d.Formato.ProductoId,
                Producto = d.Formato.Producto.Nombre,
                d.CantidadPaquetes,
                d.UnidadesEquivalentes,
                d.PrecioUnitarioCobrado,
                d.DescuentoLinea
            })
            .ToListAsync(ct);

        var costosLote = await db.Lotes
            .AsNoTracking()
            .Where(l => l.CostoUnitario != null)
            .Select(l => new { l.LoteId, l.CostoUnitario })
            .ToDictionaryAsync(l => l.LoteId, l => l.CostoUnitario!.Value, ct);

        return lineas
            .GroupBy(l => new { l.ProductoId, l.Producto })
            .Select(g =>
            {
                var neto = g.Sum(x => (x.CantidadPaquetes * x.PrecioUnitarioCobrado) - x.DescuentoLinea);
                var costo = g.Sum(x => x.UnidadesEquivalentes * costosLote.GetValueOrDefault(x.LoteId));
                return new GananciaProductoResponse(g.Key.ProductoId, g.Key.Producto, neto, costo, neto - costo);
            })
            .OrderByDescending(g => g.GananciaBruta)
            .ToList();
    }

    private static (DateTime Inicio, DateTime Fin) Rango(DateOnly? desde, DateOnly? hasta)
    {
        var finDia = hasta ?? Reloj.Hoy;
        var inicioDia = desde ?? finDia.AddDays(-30);

        return (
            inicioDia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            finDia.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }
}
