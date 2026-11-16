using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Ventas;

/// <summary>
/// Capa HTTP del modulo de ventas: autoriza, delega en <see cref="VentaServicio"/>
/// y traduce el resultado. Sin reglas de negocio ni consultas.
/// </summary>
public static class VentaEndpoints
{
    public static IEndpointRouteBuilder MapVentaEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/ventas").WithTags("Ventas y pagos (RF31 a RF37, RF74, RF92)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista ventas con su saldo (permiso ventas.leer)");

        grupo.MapGet("/{ventaId:int}", ObtenerAsync)
            .WithSummary("Detalle de una venta con lineas, pagos y comprobante (permiso ventas.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra una venta directa o el pendiente de un pedido (permiso ventas.crear)");

        grupo.MapPost("/{ventaId:int}/confirmar", ConfirmarAsync)
            .WithSummary("Confirma la venta, descuenta existencias y genera el comprobante (permiso ventas.confirmar)");

        grupo.MapGet("/{ventaId:int}/pagos", ListarPagosAsync)
            .WithSummary("Pagos de una venta (permiso pagos.leer)");

        grupo.MapPost("/{ventaId:int}/pagos", RegistrarPagoAsync)
            .WithSummary("Registra un pago total o parcial (permiso pagos.crear)");

        grupo.MapPost("/{ventaId:int}/pagos/{pagoId:int}/comprobante", AdjuntarComprobanteAsync)
            .WithSummary("Adjunta la imagen del comprobante de un pago QR (permiso pagos.crear)");

        grupo.MapPost("/{ventaId:int}/pagos/{pagoId:int}/revision", RevisarPagoAsync)
            .WithSummary("Confirma o rechaza un pago QR pendiente (permiso pagos.revisar)");

        grupo.MapGet("/{ventaId:int}/comprobante", ObtenerComprobanteAsync)
            .WithSummary("Comprobante digital de una venta confirmada (permiso ventas.leer)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        int? clienteId,
        string? estado,
        string? estadoPago,
        DateOnly? desde,
        DateOnly? hasta,
        int? pagina,
        int? tamano,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.VentasLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroVentas(clienteId, estado, estadoPago, desde, hasta, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int ventaId,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.VentasLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(ventaId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearVentaRequest peticion,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.VentasCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ConfirmarAsync(
        int ventaId,
        ConfirmarVentaRequest peticion,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.VentasConfirmar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ConfirmarAsync(actor.Id, ventaId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarPagosAsync(
        int ventaId,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PagosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarPagosAsync(ventaId, ct)).ARespuesta();
    }

    private static async Task<IResult> RegistrarPagoAsync(
        int ventaId,
        CrearPagoRequest peticion,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PagosCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RegistrarPagoAsync(actor.Id, ventaId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> AdjuntarComprobanteAsync(
        int ventaId,
        int pagoId,
        AdjuntarComprobanteRequest peticion,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PagosCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.AdjuntarComprobanteAsync(actor.Id, ventaId, pagoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> RevisarPagoAsync(
        int ventaId,
        int pagoId,
        RevisarPagoRequest peticion,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PagosRevisar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RevisarPagoAsync(actor.Id, ventaId, pagoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerComprobanteAsync(
        int ventaId,
        ActorActual actor,
        VentaServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.VentasLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerComprobanteAsync(ventaId, ct)).ARespuesta();
    }
}
