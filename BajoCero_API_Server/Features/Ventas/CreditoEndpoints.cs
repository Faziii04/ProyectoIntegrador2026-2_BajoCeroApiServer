using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Ventas;

/// <summary>Capa HTTP de credito y saldos por cliente.</summary>
public static class CreditoEndpoints
{
    public static IEndpointRouteBuilder MapCreditoEndpoints(this IEndpointRouteBuilder app)
    {
        var credito = app.MapGroup("/api/clientes/{clienteId:int}/credito")
            .WithTags("Credito (RF36, RF37)");

        credito.MapGet("", ObtenerAsync)
            .WithSummary("Credito vigente del cliente (permiso credito.leer)");

        credito.MapPut("", ActualizarAsync)
            .WithSummary("Habilita o suspende el credito conservando el historial (permiso credito.actualizar)");

        var saldos = app.MapGroup("/api/clientes/{clienteId:int}/saldos")
            .WithTags("Credito (RF36, RF37)");

        saldos.MapGet("", SaldosAsync)
            .WithSummary("Deuda total, ventas adeudadas y pendientes de pedidos no entregados (permiso credito.leer)");

        return app;
    }

    private static async Task<IResult> ObtenerAsync(
        int clienteId,
        ActorActual actor,
        CreditoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.CreditoLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(clienteId, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int clienteId,
        ActualizarCreditoRequest peticion,
        ActorActual actor,
        CreditoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.CreditoActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, clienteId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> SaldosAsync(
        int clienteId,
        ActorActual actor,
        CreditoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.CreditoLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.SaldosAsync(clienteId, ct)).ARespuesta();
    }
}
