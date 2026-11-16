using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Produccion;

/// <summary>
/// Capa HTTP de produccion: autoriza, delega en <see cref="ProduccionServicio"/> y responde.
/// </summary>
public static class ProduccionEndpoints
{
    public static IEndpointRouteBuilder MapProduccionEndpoints(this IEndpointRouteBuilder app)
    {
        var recetas = app.MapGroup("/api/productos/{productoId:int}/receta").WithTags("Recetas (RF12)");

        recetas.MapGet("", ObtenerRecetaAsync)
            .WithSummary("Receta del producto con su costo estimado por unidad (permiso produccion.leer)");

        recetas.MapPut("", GuardarRecetaAsync)
            .WithSummary("Reemplaza la receta: insumos y cantidades por unidad (permiso produccion.crear)");

        var grupo = app.MapGroup("/api/produccion").WithTags("Produccion (RF13 a RF18)");

        grupo.MapGet("/requerimientos", RequerimientosAsync)
            .WithSummary("Calcula los insumos requeridos para una cantidad de producto (permiso produccion.leer)");

        grupo.MapGet("/ordenes", ListarAsync)
            .WithSummary("Lista ordenes de produccion por producto y estado (permiso produccion.leer)");

        grupo.MapGet("/ordenes/{ordenId:int}", ObtenerAsync)
            .WithSummary("Detalle de una orden con consumos, lotes y costos (permiso produccion.leer)");

        grupo.MapPost("/ordenes", CrearAsync)
            .WithSummary("Registra una orden con su lote unico y los insumos previstos (permiso produccion.crear)");

        grupo.MapPost("/ordenes/{ordenId:int}/iniciar", IniciarAsync)
            .WithSummary("Valida existencias y marca la orden en proceso (permiso produccion.ejecutar)");

        grupo.MapPost("/ordenes/{ordenId:int}/consumos", RegistrarConsumoAsync)
            .WithSummary("Registra el consumo real de insumos y descuenta existencias (permiso produccion.ejecutar)");

        grupo.MapPost("/ordenes/{ordenId:int}/resultados", FinalizarAsync)
            .WithSummary("Registra resultados, perdidas, ingreso de lotes y costos (permiso produccion.ejecutar)");

        return app;
    }

    private static async Task<IResult> ObtenerRecetaAsync(
        int productoId,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerRecetaAsync(productoId, ct)).ARespuesta();
    }

    private static async Task<IResult> GuardarRecetaAsync(
        int productoId,
        GuardarRecetaRequest peticion,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.GuardarRecetaAsync(actor.Id, productoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> RequerimientosAsync(
        int productoId,
        int cantidad,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RequerimientosAsync(productoId, cantidad, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarAsync(
        int? productoId,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarAsync(new FiltroOrdenes(productoId, estado, pagina, tamano), ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int ordenId,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(ordenId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearOrdenRequest peticion,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> IniciarAsync(
        int ordenId,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionEjecutar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.IniciarAsync(actor.Id, ordenId, ct)).ARespuesta();
    }

    private static async Task<IResult> RegistrarConsumoAsync(
        int ordenId,
        RegistrarConsumoRequest peticion,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionEjecutar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RegistrarConsumoAsync(actor.Id, ordenId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> FinalizarAsync(
        int ordenId,
        FinalizarOrdenRequest peticion,
        ActorActual actor,
        ProduccionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ProduccionEjecutar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.FinalizarAsync(actor.Id, ordenId, peticion, ct)).ARespuesta();
    }
}
