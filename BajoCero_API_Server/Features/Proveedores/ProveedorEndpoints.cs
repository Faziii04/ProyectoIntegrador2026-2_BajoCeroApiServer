using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Proveedores;

/// <summary>Capa HTTP de proveedores.</summary>
public static class ProveedorEndpoints
{
    public static IEndpointRouteBuilder MapProveedorEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/proveedores").WithTags("Proveedores (RF06, RF07)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista proveedores con filtro por texto y estado (permiso proveedores.leer)");

        grupo.MapGet("/{proveedorId:int}", ObtenerAsync)
            .WithSummary("Detalle de un proveedor (permiso proveedores.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra un proveedor con sus telefonos (permiso proveedores.crear)");

        grupo.MapPut("/{proveedorId:int}", ActualizarAsync)
            .WithSummary("Actualiza un proveedor sin afectar las compras asociadas (permiso proveedores.actualizar)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        ProveedorServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProveedoresLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroProveedores(texto, estado, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int proveedorId,
        ActorActual actor,
        ProveedorServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProveedoresLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(proveedorId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearProveedorRequest peticion,
        ActorActual actor,
        ProveedorServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProveedoresCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int proveedorId,
        ActualizarProveedorRequest peticion,
        ActorActual actor,
        ProveedorServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProveedoresActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, proveedorId, peticion, ct)).ARespuesta();
    }
}
