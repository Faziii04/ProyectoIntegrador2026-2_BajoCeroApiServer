using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Auditoria;

/// <summary>Capa HTTP de auditoria.</summary>
public static class AuditoriaEndpoints
{
    public static IEndpointRouteBuilder MapAuditoriaEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auditoria").WithTags("Auditoria (RF96)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Consulta el registro de auditoria con filtros (permiso auditoria.leer)");

        grupo.MapGet("/entidades", ListarEntidadesAsync)
            .WithSummary("Entidades registradas en la auditoria, para filtros (permiso auditoria.leer)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? entidad,
        string? operacion,
        int? empleadoId,
        int? clienteId,
        DateOnly? desde,
        DateOnly? hasta,
        int? pagina,
        int? tamano,
        ActorActual actor,
        AuditoriaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AuditoriaLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroAuditoria(entidad, operacion, empleadoId, clienteId, desde, hasta, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarEntidadesAsync(
        ActorActual actor,
        AuditoriaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AuditoriaLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarEntidadesAsync(ct)).ARespuesta();
    }
}
