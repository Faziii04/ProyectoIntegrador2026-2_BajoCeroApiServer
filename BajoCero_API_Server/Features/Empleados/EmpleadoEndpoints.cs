using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Empleados;

/// <summary>Capa HTTP de empleados (RF01, RF03) y de sus roles (RF02).</summary>
public static class EmpleadoEndpoints
{
    public static IEndpointRouteBuilder MapEmpleadoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/empleados").WithTags("Empleados (RF01, RF03)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra un empleado con su cuenta y los roles indicados (permiso empleados.crear)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista empleados con sus roles vigentes (permiso empleados.leer)");

        grupo.MapGet("/{empleadoId:int}", ObtenerAsync)
            .WithSummary("Detalle de un empleado, con historial de roles");

        grupo.MapPost("/{empleadoId:int}/desactivar", DesactivarAsync)
            .WithSummary("Desactiva la cuenta y el empleado (permiso empleados.desactivar)")
            .WithDescription(
                "RF03: impide nuevos accesos, cierra las asignaciones de rol vigentes y conserva todo el historial. " +
                "Como el estado se valida en cada request, cualquier sesion abierta deja de funcionar de inmediato.");

        grupo.MapPost("/{empleadoId:int}/reactivar", ReactivarAsync)
            .WithSummary("Reactiva la cuenta de un empleado (permiso empleados.desactivar)")
            .WithDescription("Los roles no se restauran automaticamente: deben asignarse de nuevo con vigencia.");

        grupo.MapGet("/{empleadoId:int}/roles", ListarRolesAsync)
            .WithSummary("Historial de roles de un empleado, con fechas de vigencia");

        grupo.MapPost("/{empleadoId:int}/roles", AsignarRolAsync)
            .WithSummary("Asigna un rol a un empleado (permiso roles.asignar)");

        grupo.MapPut("/{empleadoId:int}/roles/{rolId:int}", CerrarAsignacionAsync)
            .WithSummary("Cierra la vigencia de un rol sin borrar el historial (permiso roles.asignar)");

        return app;
    }

    private static async Task<IResult> CrearAsync(
        CrearEmpleadoRequest peticion,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? estado,
        int? rolId,
        int? pagina,
        int? tamano,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroEmpleados(texto, estado, rolId, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int empleadoId,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (AutorizarConsultaPropia(empleadoId, actor, "consultar") is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(empleadoId, ct)).ARespuesta();
    }

    private static async Task<IResult> DesactivarAsync(
        int empleadoId,
        DesactivarEmpleadoRequest peticion,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosDesactivar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.DesactivarAsync(empleadoId, actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ReactivarAsync(
        int empleadoId,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosDesactivar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ReactivarAsync(empleadoId, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarRolesAsync(
        int empleadoId,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (AutorizarConsultaPropia(empleadoId, actor, "tus propios roles") is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarRolesAsync(empleadoId, ct)).ARespuesta();
    }

    private static async Task<IResult> AsignarRolAsync(
        int empleadoId,
        AsignarRolRequest peticion,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesAsignar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.AsignarRolAsync(empleadoId, actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> CerrarAsignacionAsync(
        int empleadoId,
        int rolId,
        CerrarAsignacionRolRequest peticion,
        ActorActual actor,
        EmpleadoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesAsignar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CerrarAsignacionAsync(empleadoId, rolId, peticion, ct)).ARespuesta();
    }

    /// <summary>
    /// Un empleado puede consultar su propio registro sin permiso especial;
    /// para consultar a otro hace falta <c>empleados.leer</c>.
    /// </summary>
    private static IResult? AutorizarConsultaPropia(int empleadoId, ActorActual actor, string accion)
    {
        if (actor.EsEmpleado && actor.Id == empleadoId)
        {
            return null;
        }

        if (!actor.EsEmpleado)
        {
            return ApiResults.Prohibido("acceso_restringido", $"Solo puedes consultar {accion}.");
        }

        return actor.TienePermiso(Permisos.EmpleadosLeer)
            ? null
            : ApiResults.Prohibido("permiso_insuficiente", $"Falta el permiso '{Permisos.EmpleadosLeer}'.");
    }
}
