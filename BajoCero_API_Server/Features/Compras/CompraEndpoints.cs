using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Compras;

/// <summary>Capa HTTP de compras y recepcion.</summary>
public static class CompraEndpoints
{
    public static IEndpointRouteBuilder MapCompraEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/compras").WithTags("Compras y recepcion (RF10, RF11)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista compras por proveedor, estado y fechas (permiso compras.leer)");

        grupo.MapGet("/{pedidoId:int}", ObtenerAsync)
            .WithSummary("Detalle de una compra con cantidades recibidas y pendientes (permiso compras.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra una compra de insumos a un proveedor (permiso compras.crear)");

        grupo.MapGet("/{pedidoId:int}/recepciones", ListarRecepcionesAsync)
            .WithSummary("Recepciones registradas de una compra (permiso compras.leer)");

        grupo.MapPost("/{pedidoId:int}/recepciones", RecibirAsync)
            .WithSummary("Registra una recepcion total o parcial e incrementa existencias (permiso compras.recibir)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        int? proveedorId,
        string? estado,
        DateOnly? desde,
        DateOnly? hasta,
        int? pagina,
        int? tamano,
        ActorActual actor,
        CompraServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ComprasLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroCompras(proveedorId, estado, desde, hasta, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int pedidoId,
        ActorActual actor,
        CompraServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ComprasLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(pedidoId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearCompraRequest peticion,
        ActorActual actor,
        CompraServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ComprasCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarRecepcionesAsync(
        int pedidoId,
        ActorActual actor,
        CompraServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ComprasLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarRecepcionesAsync(pedidoId, ct)).ARespuesta();
    }

    private static async Task<IResult> RecibirAsync(
        int pedidoId,
        RecibirCompraRequest peticion,
        ActorActual actor,
        CompraServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ComprasRecibir) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RecibirAsync(actor.Id, pedidoId, peticion, ct)).ARespuesta();
    }
}
