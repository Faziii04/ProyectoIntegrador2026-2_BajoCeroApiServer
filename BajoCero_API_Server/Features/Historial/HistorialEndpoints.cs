using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Historial;

/// <summary>
/// RF30 - El cliente consulta unicamente su propia informacion; los empleados
/// con permiso clientes.historial.leer pueden consultar el historial de cualquier cliente.
/// </summary>
public static class HistorialEndpoints
{
    public static IEndpointRouteBuilder MapHistorialEndpoints(this IEndpointRouteBuilder app)
    {
        var propios = app.MapGroup("/api/clientes/yo/historial").WithTags("Historial del cliente (RF30)");

        propios.MapGet("", ResumenPropioAsync)
            .WithSummary("Resumen del historial del cliente autenticado por header X-Cliente-Id");

        propios.MapGet("/compras", ComprasPropiasAsync)
            .WithSummary("Compras del cliente autenticado, paginadas y filtrables por fecha y estado");

        propios.MapGet("/pedidos", PedidosPropiosAsync)
            .WithSummary("Pedidos del cliente autenticado, paginados y filtrables por fecha y estado");

        var ajenos = app.MapGroup("/api/clientes/{clienteId:int}/historial")
            .WithTags("Historial del cliente (RF30)");

        ajenos.MapGet("", ResumenAjenoAsync)
            .WithSummary("Resumen del historial de un cliente (permiso clientes.historial.leer)");

        ajenos.MapGet("/compras", ComprasAjenasAsync)
            .WithSummary("Compras de un cliente (permiso clientes.historial.leer)");

        ajenos.MapGet("/pedidos", PedidosAjenosAsync)
            .WithSummary("Pedidos de un cliente (permiso clientes.historial.leer)");

        return app;
    }

    private static async Task<IResult> ResumenPropioAsync(
        ActorActual actor,
        HistorialClienteService servicio,
        CancellationToken ct)
    {
        if (actor.ExigirCliente() is { } denegado)
        {
            return denegado;
        }

        var historial = await servicio.ResumenAsync(actor.Id, ct);

        return historial is null
            ? ApiResults.NoEncontrado("No se encontro el cliente asociado a la cuenta.")
            : Results.Ok(historial);
    }

    private static async Task<IResult> ComprasPropiasAsync(
        DateOnly? desde,
        DateOnly? hasta,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        HistorialClienteService servicio,
        CancellationToken ct)
    {
        if (actor.ExigirCliente() is { } denegado)
        {
            return denegado;
        }

        var (paginaNormalizada, tamanoNormalizado) = PaginacionHelper.Normalizar(pagina, tamano);
        var compras = await servicio.ComprasAsync(actor.Id, desde, hasta, estado, paginaNormalizada, tamanoNormalizado, ct);
        return Results.Ok(compras);
    }

    private static async Task<IResult> PedidosPropiosAsync(
        DateOnly? desde,
        DateOnly? hasta,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        HistorialClienteService servicio,
        CancellationToken ct)
    {
        if (actor.ExigirCliente() is { } denegado)
        {
            return denegado;
        }

        var (paginaNormalizada, tamanoNormalizado) = PaginacionHelper.Normalizar(pagina, tamano);
        var pedidos = await servicio.PedidosAsync(actor.Id, desde, hasta, estado, paginaNormalizada, tamanoNormalizado, ct);
        return Results.Ok(pedidos);
    }

    private static async Task<IResult> ResumenAjenoAsync(
        int clienteId,
        ActorActual actor,
        HistorialClienteService servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesHistorialLeer) is { } denegado)
        {
            return denegado;
        }

        var historial = await servicio.ResumenAsync(clienteId, ct);

        return historial is null
            ? ApiResults.NoEncontrado($"No existe el cliente {clienteId}.")
            : Results.Ok(historial);
    }

    private static async Task<IResult> ComprasAjenasAsync(
        int clienteId,
        DateOnly? desde,
        DateOnly? hasta,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        HistorialClienteService servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesHistorialLeer) is { } denegado)
        {
            return denegado;
        }

        if (!await servicio.ClienteExisteAsync(clienteId, ct))
        {
            return ApiResults.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var (paginaNormalizada, tamanoNormalizado) = PaginacionHelper.Normalizar(pagina, tamano);
        var compras = await servicio.ComprasAsync(clienteId, desde, hasta, estado, paginaNormalizada, tamanoNormalizado, ct);
        return Results.Ok(compras);
    }

    private static async Task<IResult> PedidosAjenosAsync(
        int clienteId,
        DateOnly? desde,
        DateOnly? hasta,
        string? estado,
        int? pagina,
        int? tamano,
        ActorActual actor,
        HistorialClienteService servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesHistorialLeer) is { } denegado)
        {
            return denegado;
        }

        if (!await servicio.ClienteExisteAsync(clienteId, ct))
        {
            return ApiResults.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var (paginaNormalizada, tamanoNormalizado) = PaginacionHelper.Normalizar(pagina, tamano);
        var pedidos = await servicio.PedidosAsync(clienteId, desde, hasta, estado, paginaNormalizada, tamanoNormalizado, ct);
        return Results.Ok(pedidos);
    }
}
