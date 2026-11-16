using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Promociones;

/// <summary>Capa HTTP de promociones.</summary>
public static class PromocionEndpoints
{
    public static IEndpointRouteBuilder MapPromocionEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/promociones").WithTags("Promociones (RF42 a RF44)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista promociones por estado o vigencia (permiso promociones.leer)");

        grupo.MapGet("/{promocionId:int}", ObtenerAsync)
            .WithSummary("Detalle de una promocion con sus productos (permiso promociones.leer)");

        grupo.MapGet("/aplicables", ListarAplicablesAsync)
            .WithSummary("Promociones vigentes aplicables a un producto (permiso promociones.leer)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra una promocion con sus productos y reglas (permiso promociones.crear)");

        grupo.MapPut("/{promocionId:int}", ActualizarAsync)
            .WithSummary("Actualiza una promocion sin alterar el historial de ventas (permiso promociones.actualizar)");

        var historial = app.MapGroup("/api/ventas/{ventaId:int}/promociones")
            .WithTags("Promociones (RF42 a RF44)");

        historial.MapGet("", ListarAplicadasAsync)
            .WithSummary("Promociones y descuentos aplicados a una venta (permiso promociones.leer)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        string? estado,
        bool? vigentes,
        int? pagina,
        int? tamano,
        ActorActual actor,
        PromocionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PromocionesLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroPromociones(estado, vigentes, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int promocionId,
        ActorActual actor,
        PromocionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PromocionesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerAsync(promocionId, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarAplicablesAsync(
        int productoId,
        ActorActual actor,
        PromocionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PromocionesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarAplicablesAsync(productoId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearAsync(
        CrearPromocionRequest peticion,
        ActorActual actor,
        PromocionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PromocionesCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarAsync(
        int promocionId,
        ActualizarPromocionRequest peticion,
        ActorActual actor,
        PromocionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PromocionesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, promocionId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarAplicadasAsync(
        int ventaId,
        ActorActual actor,
        PromocionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.PromocionesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarAplicadasAsync(ventaId, ct)).ARespuesta();
    }
}
