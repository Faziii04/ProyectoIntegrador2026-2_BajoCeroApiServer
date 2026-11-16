namespace BajoCero.Api.Features.Inventario;

// Contratos (DTO) del modulo de inventario.

public sealed record ExistenciaProductoResponse(
    int LoteId,
    string CodigoLote,
    DateOnly? FechaVencimiento,
    int FormatoId,
    string Formato,
    int ProductoId,
    string Producto,
    int AlmacenamientoId,
    string Almacen,
    int CantidadFisica,
    int CantidadReservada,
    int CantidadNoApta,
    int Disponible,
    bool Vencido);

public sealed record MovimientoResponse(
    long MovimientoId,
    string Tipo,
    DateTime FechaHora,
    int? InsumoId,
    string? Insumo,
    int? LoteId,
    int? FormatoId,
    string? Producto,
    int? AlmacenamientoOrigenId,
    string? AlmacenOrigen,
    int? AlmacenamientoDestinoId,
    string? AlmacenDestino,
    decimal Cantidad,
    string? Motivo,
    int? EmpleadoId,
    string? OperacionOrigen,
    long? OperacionOrigenId);

public sealed record LoteInventarioResponse(
    int LoteId,
    string CodigoLote,
    int ProductoId,
    string Producto,
    DateOnly FechaElaboracion,
    DateOnly? FechaVencimiento,
    int CantidadAprobada,
    int CantidadRechazada,
    string Estado,
    int Disponible,
    int Reservado,
    int NoApta,
    bool Vencido,
    bool ProximoAVencer);

public sealed record AjusteInsumoRequest(int? InsumoId, int? AlmacenamientoId, decimal? CantidadResultante, string? Motivo);

public sealed record AjusteProductoRequest(
    int? LoteId,
    int? FormatoId,
    int? AlmacenamientoId,
    int? CantidadResultante,
    string? Motivo);

public sealed record AjusteResponse(
    int AjusteId,
    long MovimientoId,
    string Alcance,
    int? InsumoId,
    int? LoteId,
    int? FormatoId,
    int? AlmacenamientoId,
    decimal CantidadAnterior,
    decimal CantidadResultante,
    string Motivo);

public sealed record ConversionRequest(
    int? LoteId,
    int? FormatoOrigenId,
    int? FormatoDestinoId,
    int? AlmacenamientoId,
    int? CantidadPaquetes);

public sealed record ConversionResponse(
    int LoteId,
    int FormatoOrigenId,
    string FormatoOrigen,
    int PaquetesOrigen,
    int FormatoDestinoId,
    string FormatoDestino,
    int PaquetesDestino,
    int Unidades);

public sealed record SeleccionLoteResponse(int LoteId, string CodigoLote, DateOnly? FechaVencimiento, int Disponible, int Asignar);

public sealed record SeleccionResponse(
    int FormatoId,
    string Formato,
    int ProductoId,
    string Producto,
    int CantidadSolicitada,
    int Asignado,
    int Faltante,
    IReadOnlyList<SeleccionLoteResponse> Lotes);

public sealed record ExclusionLoteResponse(
    int LoteId,
    string CodigoLote,
    string Estado,
    int UnidadesExcluidas,
    int ReservasBloqueadas);

public sealed record FiltroExistencias(
    int? ProductoId,
    int? LoteId,
    int? FormatoId,
    int? AlmacenamientoId,
    bool? SoloDisponibles,
    int? Pagina,
    int? Tamano);

public sealed record FiltroLotes(
    int? ProductoId,
    string? Estado,
    bool? Vencidos,
    bool? ProximosAVencer,
    int? Pagina,
    int? Tamano);

public sealed record FiltroMovimientos(
    string? Tipo,
    int? InsumoId,
    int? ProductoId,
    DateOnly? Desde,
    DateOnly? Hasta,
    int? Pagina,
    int? Tamano);
