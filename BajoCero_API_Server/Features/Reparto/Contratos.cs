namespace BajoCero.Api.Features.Reparto;

public sealed record GuardarZonaRequest(string? Nombre, string? Descripcion, string? Limites, string? Estado);
public sealed record GuardarTarifaRequest(int? ZonaId, decimal? Costo, DateOnly? FechaInicio, DateOnly? FechaFin, string? Estado);
public sealed record GuardarVehiculoRequest(string? Placa, string? Marca, string? Modelo, decimal? CapacidadCarga, string? EstadoOperativo, DateOnly? VencimientoSoat);
public sealed record GuardarRepartidorRequest(int? EmpleadoId, string? Licencia, string? Estado);
public sealed record AsignarVehiculoRequest(int? VehiculoId, int? RepartidorId, DateTime? FechaInicio);
public sealed record CrearRecorridoRequest(int? AsignacionId, DateOnly? Fecha, string? PuntoSalida, decimal? LatitudSalida, decimal? LongitudSalida);
public sealed record AsignarPedidosRequest(List<int>? PedidoIds, bool? OptimizarOrden = true);
public sealed record EstadoEntregaRequest(string? Estado, string? Observacion);
public sealed record IntentoEntregaRequest(string? Motivo);
public sealed record ResolverEntregaRequest(int? NumeroIntento, string? Decision);
public sealed record ConfirmarCargaRequest(List<LineaCargaRequest>? Lineas);
public sealed record LineaCargaRequest(int? LoteId, int? FormatoId, int? Cantidad);
public sealed record CerrarRecorridoRequest(List<LineaCierreRequest>? Lineas);
public sealed record LineaCierreRequest(int? LoteId, int? FormatoId, int? Entregados, int? Retornados, int? Perdidos, string? Justificacion, int? DestinoAlmacenamientoId);
