using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Reparto;

public static class RepartoEndpoints
{
    public static IEndpointRouteBuilder MapRepartoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/logistica").WithTags("Cobertura y logística (RF57-RF73)");
        group.MapGet("/zonas", (ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaLeer, () => s.ListarZonasAsync(ct)));
        group.MapPost("/zonas", (GuardarZonaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.CrearZonaAsync(a.Id, r, ct)));
        group.MapPut("/zonas/{id:int}", (int id, GuardarZonaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.ActualizarZonaAsync(a.Id, id, r, ct)));
        group.MapPost("/tarifas", (GuardarTarifaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.CrearTarifaAsync(a.Id, r, ct)));
        group.MapPut("/tarifas/{id:int}", (int id, GuardarTarifaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.ActualizarTarifaAsync(a.Id, id, r, ct)));
        group.MapGet("/vehiculos", (ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaLeer, () => s.ListarVehiculosAsync(ct)));
        group.MapPost("/vehiculos", (GuardarVehiculoRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.CrearVehiculoAsync(a.Id, r, ct)));
        group.MapPut("/vehiculos/{id:int}", (int id, GuardarVehiculoRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.ActualizarVehiculoAsync(a.Id, id, r, ct)));
        group.MapGet("/repartidores", (ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaLeer, () => s.ListarRepartidoresAsync(ct)));
        group.MapPost("/repartidores", (GuardarRepartidorRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.CrearRepartidorAsync(a.Id, r, ct)));
        group.MapPut("/repartidores/{id:int}", (int id, GuardarRepartidorRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.ActualizarRepartidorAsync(a.Id, id, r, ct)));
        group.MapPost("/asignaciones", (AsignarVehiculoRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.AsignarVehiculoAsync(a.Id, r, ct)));
        group.MapPost("/asignaciones/{id:int}/cerrar", (int id, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaGestionar, () => s.CerrarAsignacionAsync(a.Id, id, ct)));
        group.MapPost("/recorridos", (CrearRecorridoRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.CrearRecorridoAsync(a.Id, r, ct)));
        group.MapPost("/recorridos/{id:int}/pedidos", (int id, AsignarPedidosRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.AsignarPedidosAsync(a.Id, id, r, ct)));
        group.MapGet("/recorridos/{id:int}", (int id, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.LogisticaLeer, () => s.ObtenerRecorridoAsync(id, ct)));
        group.MapPost("/recorridos/{id:int}/carga", (int id, ConfirmarCargaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.ConfirmarCargaAsync(a.Id, id, r, ct)));
        group.MapPost("/recorridos/{id:int}/cierre", (int id, CerrarRecorridoRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.CerrarRecorridoAsync(a.Id, id, r, ct)));

        var entregas = app.MapGroup("/api/reparto/entregas").WithTags("Operación de entregas (RF66-RF73)");
        entregas.MapGet("/mias", (ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.EntregasDelRepartidorAsync(a.Id, ct)));
        entregas.MapPost("/{id:int}/estado", (int id, EstadoEntregaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.ActualizarEstadoEntregaAsync(a.Id, id, r, ct)));
        entregas.MapPost("/{id:int}/confirmar", (int id, EstadoEntregaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.ConfirmarEntregaAsync(a.Id, id, r, ct)));
        entregas.MapPost("/{id:int}/fallida", (int id, IntentoEntregaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.RegistrarFalloAsync(a.Id, id, r, ct)));
        entregas.MapPost("/{id:int}/resolver", (int id, ResolverEntregaRequest r, ActorActual a, RepartoServicio s, CancellationToken ct) => Guard(a, Permisos.RepartoEjecutar, () => s.ResolverFalloAsync(a.Id, id, r, ct)));
        return app;
    }

    private static async Task<IResult> Guard<T>(ActorActual actor, string permission, Func<Task<Resultado<T>>> run)
    {
        if (actor.ExigirEmpleado(permission) is { } denied) return denied;
        return (await run()).ARespuesta();
    }
}
