using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Productos;

/// <summary>Capa HTTP de productos y formatos de empaque.</summary>
public static class ProductoEndpoints
{
    public static IEndpointRouteBuilder MapProductoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/productos").WithTags("Productos y formatos (RF19, RF20, RF102)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista productos con su disponibilidad total (permiso productos.leer)");

        grupo.MapGet("/categorias", ListarCategoriasAsync)
            .WithSummary("Categorias registradas, para filtros del frontend (permiso productos.leer)");

        grupo.MapGet("/{productoId:int}", ObtenerAsync)
            .WithSummary("Detalle de un producto con sus formatos y existencias (permiso productos.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra un producto (permiso productos.crear)");

        grupo.MapPut("/{productoId:int}", ActualizarAsync)
            .WithSummary("Actualiza un producto sin tocar existencias ni ventas anteriores (permiso productos.actualizar)");

        grupo.MapGet("/{productoId:int}/formatos", ListarFormatosAsync)
            .WithSummary("Formatos de empaque de un producto (permiso formatos.leer)");

        grupo.MapPost("/{productoId:int}/formatos", CrearFormatoAsync)
            .WithSummary("Registra un formato de empaque (permiso formatos.crear)");

        grupo.MapPut("/{productoId:int}/formatos/{formatoId:int}", ActualizarFormatoAsync)
            .WithSummary("Actualiza un formato de empaque (permiso formatos.actualizar)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? categoria,
        string? estado,
        bool? soloDisponibles,
        int? pagina,
        int? tamano,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProductosLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroProductos(texto, categoria, estado, soloDisponibles, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarCategoriasAsync(
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProductosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarCategoriasAsync(ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int productoId,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProductosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(productoId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearProductoRequest peticion,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProductosCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int productoId,
        ActualizarProductoRequest peticion,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProductosActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, productoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarFormatosAsync(
        int productoId,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.FormatosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarFormatosAsync(productoId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearFormatoAsync(
        int productoId,
        CrearFormatoRequest peticion,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.FormatosCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearFormatoAsync(actor.Id, productoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarFormatoAsync(
        int productoId,
        int formatoId,
        ActualizarFormatoRequest peticion,
        ActorActual actor,
        ProductoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.FormatosActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarFormatoAsync(actor.Id, productoId, formatoId, peticion, ct)).ARespuesta();
    }
}
