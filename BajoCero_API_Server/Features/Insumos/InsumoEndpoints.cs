using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Insumos;

/// <summary>Capa HTTP de insumos.</summary>
public static class InsumoEndpoints
{
    public static IEndpointRouteBuilder MapInsumoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/insumos").WithTags("Insumos (RF08, RF09)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista insumos con su existencia total y alerta de minimo (permiso insumos.leer)");

        grupo.MapGet("/{insumoId:int}", ObtenerAsync)
            .WithSummary("Detalle de un insumo con sus existencias por almacen (permiso insumos.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra un insumo y su ubicacion inicial por almacen (permiso insumos.crear)");

        grupo.MapPut("/{insumoId:int}", ActualizarAsync)
            .WithSummary("Actualiza un insumo sin tocar existencias ni movimientos (permiso insumos.actualizar)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? estado,
        bool? bajoMinimo,
        int? pagina,
        int? tamano,
        ActorActual actor,
        InsumoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InsumosLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroInsumos(texto, estado, bajoMinimo, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int insumoId,
        ActorActual actor,
        InsumoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InsumosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(insumoId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearInsumoRequest peticion,
        ActorActual actor,
        InsumoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InsumosCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int insumoId,
        ActualizarInsumoRequest peticion,
        ActorActual actor,
        InsumoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InsumosActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, insumoId, peticion, ct)).ARespuesta();
    }
}
