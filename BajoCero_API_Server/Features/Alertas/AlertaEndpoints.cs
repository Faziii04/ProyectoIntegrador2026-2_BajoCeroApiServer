using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Alertas;

/// <summary>Capa HTTP de alertas.</summary>
public static class AlertaEndpoints
{
    public static IEndpointRouteBuilder MapAlertaEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/alertas").WithTags("Alertas (RF21, RF22, RF24, RF91)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista alertas por tipo y estado (permiso alertas.leer)");

        grupo.MapPost("/generar", GenerarAsync)
            .WithSummary("Recalcula y crea alertas de minimos y vencimientos (permiso alertas.atender)");

        grupo.MapPost("/{alertaId:long}/atender", AtenderAsync)
            .WithSummary("Registra la atencion de una alerta con observacion (permiso alertas.atender)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? tipo,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        AlertaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlertasLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroAlertas(tipo, estado, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> GenerarAsync(
        ActorActual actor,
        AlertaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlertasAtender) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.GenerarAsync(ct)).ARespuesta();
    }

    private static async Task<IResult> AtenderAsync(
        long alertaId,
        AtenderAlertaRequest peticion,
        ActorActual actor,
        AlertaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlertasAtender) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.AtenderAsync(actor.Id, alertaId, peticion, ct)).ARespuesta();
    }
}
