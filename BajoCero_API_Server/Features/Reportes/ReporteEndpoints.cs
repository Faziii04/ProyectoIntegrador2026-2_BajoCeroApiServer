using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Reportes;

/// <summary>Capa HTTP de reportes.</summary>
public static class ReporteEndpoints
{
    public static IEndpointRouteBuilder MapReporteEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/reportes").WithTags("Reportes (RF77 a RF79)");

        grupo.MapGet("/ventas", VentasAsync)
            .WithSummary("Ventas confirmadas por periodo, producto, medio de pago y estado de cobro (permiso reportes.leer)");

        grupo.MapGet("/produccion", ProduccionAsync)
            .WithSummary("Produccion, perdidas, costos y ganancia bruta por producto (permiso reportes.leer)");

        grupo.MapGet("/inventario", InventarioAsync)
            .WithSummary("Existencias por insumo, producto, lote, formato y almacen (permiso reportes.leer)");

        return app;
    }

    private static async Task<IResult> VentasAsync(
        DateOnly? desde,
        DateOnly? hasta,
        int? productoId,
        int? clienteId,
        ActorActual actor,
        ReporteServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ReportesLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroReporteVentas(desde, hasta, productoId, clienteId);
        return (await servicio.VentasAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ProduccionAsync(
        DateOnly? desde,
        DateOnly? hasta,
        ActorActual actor,
        ReporteServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ReportesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ProduccionAsync(desde, hasta, ct)).ARespuesta();
    }

    private static async Task<IResult> InventarioAsync(
        int? almacenamientoId,
        int? productoId,
        ActorActual actor,
        ReporteServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ReportesLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroReporteInventario(almacenamientoId, productoId);
        return (await servicio.InventarioAsync(filtro, ct)).ARespuesta();
    }
}
