using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Reportes;

public static class ReporteExtendidoEndpoints
{
    public static IEndpointRouteBuilder MapReporteExtendidoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reportes").WithTags("Reportes operativos (RF80-RF90)");
        group.MapGet("/reparto", (DateOnly? desde, DateOnly? hasta, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.RepartoAsync(desde, hasta, ct)));
        group.MapGet("/cobranza", (DateOnly? hasta, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.CuentasCobrarAsync(hasta, ct)));
        group.MapGet("/activos", (int? clienteId, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.ActivosAsync(clienteId, ct)));
        group.MapGet("/promociones", (DateOnly? desde, DateOnly? hasta, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.PromocionesAsync(desde, hasta, ct)));
        group.MapGet("/vencimientos", (int? dias, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.VencimientosAsync(dias, ct)));
        group.MapGet("/movimientos", (DateOnly? desde, DateOnly? hasta, int? productoId, int? insumoId, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.MovimientosAsync(desde, hasta, productoId, insumoId, ct)));
        group.MapGet("/compras", (DateOnly? desde, DateOnly? hasta, int? proveedorId, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.ComprasAsync(desde, hasta, proveedorId, ct)));
        group.MapGet("/mas-vendidos", (DateOnly? desde, DateOnly? hasta, string? ordenarPor, int? limite, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.MasVendidosAsync(desde, hasta, ordenarPor, limite, ct)));
        group.MapGet("/cancelaciones", (DateOnly? desde, DateOnly? hasta, ActorActual a, ReporteExtendidoServicio s, CancellationToken ct) => Get(a, () => s.CancelacionesAsync(desde, hasta, ct)));
        group.MapGet("/{reporte}/exportar", ExportarAsync).WithSummary("Exporta reportes operativos a Excel (.xlsx), respetando filtros admitidos");
        app.MapGet("/api/panel", PanelAsync).WithTags("Panel (RF90)");
        return app;
    }

    private static async Task<IResult> Get(ActorActual actor, Func<Task<Resultado<object>>> action)
    {
        if (actor.ExigirEmpleado(Permisos.ReportesLeer) is { } denied) return denied;
        return (await action()).ARespuesta();
    }

    private static async Task<IResult> ExportarAsync(string reporte, DateOnly? desde, DateOnly? hasta,
        int? clienteId, int? dias, int? productoId, int? insumoId, int? proveedorId,
        string? ordenarPor, int? limite,
        ActorActual actor, ReporteExtendidoServicio service, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ReportesLeer) is { } denied) return denied;
        var result = await service.ExportarAsync(reporte, desde, hasta, clienteId, dias, productoId, insumoId, proveedorId, ordenarPor, limite, ct);
        if (result.Estado != EstadoResultado.Ok) return result.ARespuesta();
        return Results.File(result.Valor!, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"reporte-{reporte}-{Reloj.Hoy:yyyyMMdd}.xlsx");
    }

    private static async Task<IResult> PanelAsync(ActorActual actor, ReporteExtendidoServicio service, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PanelLeer) is { } denied) return denied;
        return (await service.PanelAsync(ct)).ARespuesta();
    }
}
