using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Pedidos;

public static class PedidoEndpoints
{
    public static IEndpointRouteBuilder MapPedidoEndpoints(this IEndpointRouteBuilder app)
    {
        var pedidos = app.MapGroup("/api/pedidos").WithTags("Pedidos y reservas (RF47-RF56)");
        pedidos.MapGet("/catalogo", CatalogoAsync).WithSummary("Catalogo web con disponibilidad y promociones activas");
        pedidos.MapPost("/cotizar", CotizarAsync).WithSummary("Valida productos, disponibilidad, promoción y envío antes de confirmar");
        pedidos.MapPost("", CrearAsync).WithSummary("Registra un borrador de pedido web");
        pedidos.MapGet("/{pedidoId:int}", ObtenerAsync).WithSummary("Consulta un pedido propio o con permiso de ventas");
        pedidos.MapGet("/{pedidoId:int}/seguimiento", SeguimientoAsync).WithSummary("Seguimiento público del pedido propio para el cliente");
        pedidos.MapPost("/{pedidoId:int}/estado", ActualizarEstadoAsync).WithSummary("Avanza preparación o disponibilidad de retiro del pedido");
        pedidos.MapPost("/{pedidoId:int}/confirmar", ConfirmarAsync).WithSummary("Valida promociones, cobertura y confirma pedido junto con su reserva de existencias");
        pedidos.MapPost("/{pedidoId:int}/cancelar", CancelarAsync).WithSummary("Cancela antes del despacho, libera reservas y prepara reembolsos");
        pedidos.MapPost("/{pedidoId:int}/retiro", RetirarAsync).WithSummary("Registra el retiro en local y completa la venta existente");

        var reembolsos = app.MapGroup("/api/reembolsos").WithTags("Reembolsos (RF38)");
        reembolsos.MapGet("", ListarReembolsosAsync);
        reembolsos.MapPost("", CrearReembolsoAsync);
        reembolsos.MapPost("/{reembolsoId:int}/revision", RevisarReembolsoAsync);
        return app;
    }

    private static async Task<IResult> CatalogoAsync(string? texto, string? categoria, bool? disponibles,
        PedidoServicio servicio, CancellationToken ct)
        => (await servicio.CatalogoAsync(texto, categoria, disponibles ?? false, ct)).ARespuesta();

    private static async Task<IResult> CrearAsync(CrearPedidoRequest request, ActorActual actor,
        PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirCliente() is { } denied) return denied;
        return (await servicio.CrearAsync(actor.Id, request, ct)).ARespuesta();
    }

    private static async Task<IResult> CotizarAsync(CrearPedidoRequest request, ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirCliente() is { } denied) return denied;
        return (await servicio.CotizarAsync(actor.Id, request, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(int pedidoId, ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (!actor.EsCliente && actor.ExigirEmpleado(Permisos.VentasLeer) is { } denied) return denied;
        return (await servicio.ObtenerAsync(pedidoId, actor.Id, actor.EsCliente, ct)).ARespuesta();
    }

    private static async Task<IResult> SeguimientoAsync(int pedidoId, ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirCliente() is { } denied) return denied;
        return (await servicio.SeguimientoAsync(pedidoId, actor.Id, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarEstadoAsync(int pedidoId, ActualizarEstadoPedidoRequest request,
        ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PedidosGestionar) is { } denied) return denied;
        return (await servicio.ActualizarEstadoAsync(pedidoId, actor.Id, request, ct)).ARespuesta();
    }

    private static async Task<IResult> ConfirmarAsync(int pedidoId, ConfirmarPedidoRequest request, ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (!actor.EsCliente && actor.ExigirEmpleado(Permisos.PedidosGestionar) is { } denied) return denied;
        return (await servicio.ConfirmarAsync(pedidoId, actor.Id, actor.EsCliente, request, ct)).ARespuesta();
    }

    private static async Task<IResult> CancelarAsync(int pedidoId, CancelarPedidoRequest request, ActorActual actor,
        PedidoServicio servicio, CancellationToken ct)
    {
        if (!actor.EsCliente && actor.ExigirEmpleado(Permisos.PedidosGestionar) is { } denied) return denied;
        return (await servicio.CancelarAsync(pedidoId, actor.Id, actor.EsCliente, request, ct)).ARespuesta();
    }

    private static async Task<IResult> RetirarAsync(int pedidoId, ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PedidosGestionar) is { } denied) return denied;
        return (await servicio.RetirarAsync(pedidoId, actor.Id, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarReembolsosAsync(int? pedidoId, string? estado, ActorActual actor,
        PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ReportesLeer) is { } denied) return denied;
        return (await servicio.ListarReembolsosAsync(pedidoId, estado, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearReembolsoAsync(CrearReembolsoRequest request, ActorActual actor,
        PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PedidosGestionar) is { } denied) return denied;
        return (await servicio.CrearReembolsoAsync(actor.Id, request, ct)).ARespuesta();
    }

    private static async Task<IResult> RevisarReembolsoAsync(int reembolsoId, RevisarReembolsoRequest request,
        ActorActual actor, PedidoServicio servicio, CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PedidosGestionar) is { } denied) return denied;
        return (await servicio.RevisarReembolsoAsync(actor.Id, reembolsoId, request, ct)).ARespuesta();
    }
}

public sealed record CancelarPedidoRequest(string? Motivo);
