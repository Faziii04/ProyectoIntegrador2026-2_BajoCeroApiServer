using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Inventario;

/// <summary>Capa HTTP de inventario.</summary>
public static class InventarioEndpoints
{
    public static IEndpointRouteBuilder MapInventarioEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/inventario").WithTags("Inventario (RF23 a RF27, RF103, RF104)");

        grupo.MapGet("/existencias", ListarExistenciasAsync)
            .WithSummary("Existencias por lote, formato y almacen (permiso inventario.leer)");

        grupo.MapGet("/lotes", ListarLotesAsync)
            .WithSummary("Lotes con su disponibilidad y vencimiento (permiso inventario.leer)");

        grupo.MapGet("/movimientos", ListarMovimientosAsync)
            .WithSummary("Kardex de movimientos de inventario (permiso inventario.leer)");

        grupo.MapGet("/seleccion-lotes", SeleccionarLotesAsync)
            .WithSummary("Propone lotes por vencimiento proximo para cubrir una cantidad (permiso inventario.leer)");

        grupo.MapPost("/ajustes/insumo", AjustarInsumoAsync)
            .WithSummary("Ajusta existencias de un insumo en un almacen (permiso inventario.ajustar)");

        grupo.MapPost("/ajustes/producto", AjustarProductoAsync)
            .WithSummary("Ajusta existencias de un lote por formato y almacen (permiso inventario.ajustar)");

        grupo.MapPost("/lotes/{loteId:int}/excluir", ExcluirLoteAsync)
            .WithSummary("Marca como no aptas las unidades de un lote vencido (permiso inventario.ajustar)");

        grupo.MapPost("/conversiones", ConvertirFormatoAsync)
            .WithSummary("Convierte paquetes de un formato a otro dentro del mismo lote (permiso inventario.convertir)");

        return app;
    }

    private static async Task<IResult> ListarExistenciasAsync(
        int? productoId,
        int? loteId,
        int? formatoId,
        int? almacenamientoId,
        bool? soloDisponibles,
        int? pagina,
        int? tamano,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroExistencias(productoId, loteId, formatoId, almacenamientoId, soloDisponibles, pagina, tamano);
        return (await servicio.ListarExistenciasAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarLotesAsync(
        int? productoId,
        string? estado,
        bool? vencidos,
        bool? proximosAVencer,
        int? pagina,
        int? tamano,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroLotes(productoId, estado, vencidos, proximosAVencer, pagina, tamano);
        return (await servicio.ListarLotesAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarMovimientosAsync(
        string? tipo,
        int? insumoId,
        int? productoId,
        DateOnly? desde,
        DateOnly? hasta,
        int? pagina,
        int? tamano,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroMovimientos(tipo, insumoId, productoId, desde, hasta, pagina, tamano);
        return (await servicio.ListarMovimientosAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> SeleccionarLotesAsync(
        int formatoId,
        int cantidad,
        int? almacenamientoId,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.SeleccionarLotesAsync(formatoId, cantidad, almacenamientoId, ct)).ARespuesta();
    }

    private static async Task<IResult> AjustarInsumoAsync(
        AjusteInsumoRequest peticion,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioAjustar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.AjustarInsumoAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> AjustarProductoAsync(
        AjusteProductoRequest peticion,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioAjustar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.AjustarProductoAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ExcluirLoteAsync(
        int loteId,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioAjustar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ExcluirLoteAsync(actor.Id, loteId, ct)).ARespuesta();
    }

    private static async Task<IResult> ConvertirFormatoAsync(
        ConversionRequest peticion,
        ActorActual actor,
        InventarioServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.InventarioConvertir) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ConvertirFormatoAsync(actor.Id, peticion, ct)).ARespuesta();
    }
}
