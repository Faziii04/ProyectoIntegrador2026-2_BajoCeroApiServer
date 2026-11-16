using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Activos;

/// <summary>Capa HTTP de activos retornables.</summary>
public static class ActivoEndpoints
{
    public static IEndpointRouteBuilder MapActivoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/activos").WithTags("Activos retornables (RF39 a RF41, RF105)");

        grupo.MapGet("/tipos", ListarTiposAsync)
            .WithSummary("Tipos de activos prestables con su valor de reposicion (permiso activos.leer)");

        grupo.MapPost("/tipos", CrearTipoAsync)
            .WithSummary("Registra un tipo de activo prestable (permiso activos.reponer)");

        grupo.MapPut("/tipos/{tipoActivoId:int}", ActualizarTipoAsync)
            .WithSummary("Actualiza un tipo de activo (permiso activos.reponer)");

        grupo.MapGet("/prestamos", ListarPrestamosAsync)
            .WithSummary("Lista prestamos por cliente, estado y vencimiento (permiso activos.leer)");

        grupo.MapGet("/prestamos/{prestamoId:int}", ObtenerPrestamoAsync)
            .WithSummary("Detalle de un prestamo con devoluciones y cargos (permiso activos.leer)");

        grupo.MapPost("/prestamos", CrearPrestamoAsync)
            .WithSummary("Registra la entrega en prestamo de botellones o dispensers (permiso activos.prestar)");

        grupo.MapGet("/prestamos/{prestamoId:int}/devoluciones", ListarDevolucionesAsync)
            .WithSummary("Devoluciones de un prestamo (permiso activos.leer)");

        grupo.MapPost("/prestamos/{prestamoId:int}/devoluciones", RegistrarDevolucionAsync)
            .WithSummary("Registra la devolucion de activos prestados (permiso activos.devolver)");

        grupo.MapPost("/prestamos/{prestamoId:int}/reposiciones", RegistrarReposicionAsync)
            .WithSummary("Genera el cargo de reposicion por activos no devueltos (permiso activos.reponer)");

        grupo.MapGet("/cargos", ListarCargosAsync)
            .WithSummary("Cargos de reposicion por estado o cliente (permiso activos.leer)");

        grupo.MapPost("/cargos/{cargoId:int}/pagos", CobrarCargoAsync)
            .WithSummary("Registra el cobro de un cargo de reposicion (permiso activos.reponer)");

        return app;
    }

    private static async Task<IResult> ListarTiposAsync(
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarTiposAsync(ct)).ARespuesta();
    }

    private static async Task<IResult> CrearTipoAsync(
        TipoActivoRequest peticion,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosReponer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearTipoAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarTipoAsync(
        int tipoActivoId,
        TipoActivoRequest peticion,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosReponer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarTipoAsync(actor.Id, tipoActivoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarPrestamosAsync(
        int? clienteId,
        string? estado,
        bool? vencidos,
        int? pagina,
        int? tamano,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroPrestamos(clienteId, estado, vencidos, pagina, tamano);
        return (await servicio.ListarPrestamosAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerPrestamoAsync(
        int prestamoId,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ObtenerPrestamoAsync(prestamoId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearPrestamoAsync(
        CrearPrestamoRequest peticion,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosPrestar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearPrestamoAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarDevolucionesAsync(
        int prestamoId,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarDevolucionesAsync(prestamoId, ct)).ARespuesta();
    }

    private static async Task<IResult> RegistrarDevolucionAsync(
        int prestamoId,
        RegistrarDevolucionRequest peticion,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosDevolver) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RegistrarDevolucionAsync(actor.Id, prestamoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> RegistrarReposicionAsync(
        int prestamoId,
        RegistrarReposicionRequest peticion,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosReponer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RegistrarReposicionAsync(actor.Id, prestamoId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarCargosAsync(
        string? estado,
        int? clienteId,
        int? pagina,
        int? tamano,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroCargos(estado, clienteId, pagina, tamano);
        return (await servicio.ListarCargosAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> CobrarCargoAsync(
        int cargoId,
        CobrarCargoRequest peticion,
        ActorActual actor,
        ActivoServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ActivosReponer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CobrarCargoAsync(actor.Id, cargoId, peticion, ct)).ARespuesta();
    }
}
