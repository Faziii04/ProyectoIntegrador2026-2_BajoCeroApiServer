using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Notificaciones;

public static class NotificacionEndpoints
{
    public static IEndpointRouteBuilder MapNotificacionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notificaciones").WithTags("Comprobantes y notificaciones (RF75-RF76)");
        group.MapGet("", ListarAsync);
        group.MapPost("/{id:long}/reintentar", ReintentarAsync);
        group.MapPost("/comprobantes/{id:int}/reintentar", ReintentarComprobanteAsync);
        return app;
    }
    private static async Task<IResult> ListarAsync(string? estado, ActorActual actor, NotificacionServicio service, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.NotificacionesGestionar) is { } denied) return denied;
        return (await service.ListarAsync(estado, ct)).ARespuesta();
    }
    private static async Task<IResult> ReintentarAsync(long id, ActorActual actor, NotificacionServicio service, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.NotificacionesGestionar) is { } denied) return denied;
        return (await service.ReintentarNotificacionAsync(id, ct)).ARespuesta();
    }
    private static async Task<IResult> ReintentarComprobanteAsync(int id, ActorActual actor, NotificacionServicio service, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.NotificacionesGestionar) is { } denied) return denied;
        return (await service.ReintentarComprobanteAsync(id, ct)).ARespuesta();
    }
}
