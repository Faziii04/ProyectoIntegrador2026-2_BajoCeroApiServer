using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Roles;

/// <summary>Capa HTTP de roles y permisos (RF02).</summary>
public static class RolEndpoints
{
    public static IEndpointRouteBuilder MapRolEndpoints(this IEndpointRouteBuilder app)
    {
        var roles = app.MapGroup("/api/roles").WithTags("Roles y permisos (RF02)");

        roles.MapGet("", ListarAsync)
            .WithSummary("Lista los roles con su cantidad de permisos y empleados vigentes (permiso roles.leer)");

        roles.MapGet("/{rolId:int}", ObtenerAsync)
            .WithSummary("Detalle de un rol con sus permisos (permiso roles.leer)");

        roles.MapPost("", CrearAsync)
            .WithSummary("Crea un rol con su conjunto inicial de permisos (permiso roles.crear)");

        roles.MapPut("/{rolId:int}", ActualizarAsync)
            .WithSummary("Actualiza descripcion y estado de un rol (permiso roles.actualizar)");

        roles.MapPut("/{rolId:int}/permisos", ActualizarPermisosAsync)
            .WithSummary("Reemplaza los permisos de un rol (permiso roles.actualizar)");

        var permisos = app.MapGroup("/api/permisos").WithTags("Roles y permisos (RF02)");

        permisos.MapGet("", ListarPermisosAsync)
            .WithSummary("Catalogo de permisos disponibles (permiso roles.leer)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        ActorActual actor,
        RolServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarAsync(ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int rolId,
        ActorActual actor,
        RolServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(rolId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearRolRequest peticion,
        ActorActual actor,
        RolServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int rolId,
        ActualizarRolRequest peticion,
        ActorActual actor,
        RolServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, rolId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarPermisosAsync(
        int rolId,
        ActualizarPermisosRolRequest peticion,
        ActorActual actor,
        RolServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarPermisosAsync(actor.Id, rolId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarPermisosAsync(
        ActorActual actor,
        RolServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarPermisosAsync(ct)).ARespuesta();
    }
}
