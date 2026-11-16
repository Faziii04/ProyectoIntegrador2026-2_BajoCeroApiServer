using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Almacenes;

/// <summary>Capa HTTP de almacenes.</summary>
public static class AlmacenEndpoints
{
    public static IEndpointRouteBuilder MapAlmacenEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/almacenes").WithTags("Almacenes (RF101)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista los almacenes con filtro por texto, tipo y estado (permiso almacenes.leer)");

        grupo.MapGet("/{almacenId:int}", ObtenerAsync)
            .WithSummary("Detalle de un almacen (permiso almacenes.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra un almacen (permiso almacenes.crear)");

        grupo.MapPut("/{almacenId:int}", ActualizarAsync)
            .WithSummary("Actualiza un almacen (permiso almacenes.actualizar)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? tipo,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        AlmacenServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlmacenesLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroAlmacenes(texto, tipo, estado, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int almacenId,
        ActorActual actor,
        AlmacenServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlmacenesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(almacenId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearAlmacenRequest peticion,
        ActorActual actor,
        AlmacenServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlmacenesCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int almacenId,
        ActualizarAlmacenRequest peticion,
        ActorActual actor,
        AlmacenServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.AlmacenesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, almacenId, peticion, ct)).ARespuesta();
    }
}
