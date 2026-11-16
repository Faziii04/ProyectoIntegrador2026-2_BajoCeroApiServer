namespace BajoCero.Api.Features.Produccion;

// Contratos (DTO) del modulo de produccion. Solo forma de datos.

public sealed record LineaRecetaRequest(int? InsumoId, decimal? CantidadPorUnidad);

public sealed record GuardarRecetaRequest(List<LineaRecetaRequest>? Lineas);

public sealed record LineaRecetaResponse(
    int InsumoId,
    string Insumo,
    string UnidadMedida,
    decimal CantidadPorUnidad,
    decimal CostoPromedio,
    decimal CostoLinea);

public sealed record RecetaResponse(
    int ProductoId,
    string Producto,
    decimal CostoEstimadoPorUnidad,
    IReadOnlyList<LineaRecetaResponse> Lineas);

public sealed record RequerimientoResponse(
    int InsumoId,
    string Insumo,
    string UnidadMedida,
    decimal Requerido,
    decimal Disponible,
    bool Suficiente,
    decimal Faltante);

public sealed record CrearOrdenRequest(int? ProductoId, int? CantidadPlanificada, string? Observaciones);

public sealed record ConsumoOrdenResponse(
    int InsumoId,
    string Insumo,
    string UnidadMedida,
    decimal CantidadPrevista,
    decimal CantidadConsumida,
    decimal? CostoUnitario,
    decimal ImporteConsumido);

public sealed record LoteResumenResponse(
    int LoteId,
    string CodigoLote,
    DateOnly FechaElaboracion,
    DateOnly? FechaVencimiento,
    int CantidadAprobada,
    int CantidadRechazada,
    decimal? CostoUnitario,
    string Estado);

public sealed record PerdidaResponse(int PerdidaId, string Motivo, int Cantidad);

public sealed record OrdenResumenResponse(
    int OrdenId,
    int ProductoId,
    string Producto,
    DateTime FechaCreacion,
    DateTime? FechaInicio,
    DateTime? FechaFinalizacion,
    int CantidadPlanificada,
    string Estado,
    int CantidadLotes);

public sealed record OrdenDetalleResponse(
    int OrdenId,
    int ProductoId,
    string Producto,
    DateTime FechaCreacion,
    DateTime? FechaInicio,
    DateTime? FechaFinalizacion,
    int CantidadPlanificada,
    string Estado,
    string? Observaciones,
    decimal CostoTotal,
    decimal? CostoUnitarioLote,
    bool CostoComoPerdida,
    IReadOnlyList<ConsumoOrdenResponse> Consumos,
    IReadOnlyList<LoteResumenResponse> Lotes,
    IReadOnlyList<PerdidaResponse> Perdidas);

public sealed record LineaConsumoRequest(int? InsumoId, int? AlmacenamientoId, decimal? Cantidad);

public sealed record RegistrarConsumoRequest(List<LineaConsumoRequest>? Lineas);

public sealed record PerdidaRequest(string? Motivo, int? Cantidad);

public sealed record DistribucionRequest(int? FormatoId, int? AlmacenamientoId, int? CantidadPaquetes);

public sealed record FinalizarOrdenRequest(
    int? CantidadObtenida,
    int? CantidadAprobada,
    List<PerdidaRequest>? Perdidas,
    DateOnly? FechaElaboracion,
    DateOnly? FechaVencimiento,
    List<DistribucionRequest>? Distribucion,
    int? AlmacenamientoId);

public sealed record FiltroOrdenes(int? ProductoId, string? Estado, int? Pagina, int? Tamano);
