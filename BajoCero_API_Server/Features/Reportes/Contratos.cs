namespace BajoCero.Api.Features.Reportes;

// Contratos (DTO) del modulo de reportes.

public sealed record ReporteVentasFilaResponse(
    int? ProductoId,
    string? Producto,
    int CantidadPaquetes,
    int Unidades,
    decimal ImporteBruto,
    decimal Descuentos,
    decimal ImporteNeto);

public sealed record MedioPagoResponse(string Medio, int Cantidad, decimal Importe);

public sealed record EstadoCobroResponse(string EstadoPago, int Ventas, decimal Importe);

public sealed record ReporteVentasResponse(
    DateOnly Desde,
    DateOnly Hasta,
    int VentasConfirmadas,
    decimal ImporteBruto,
    decimal Descuentos,
    decimal CostoEnvio,
    decimal ImporteNeto,
    IReadOnlyList<ReporteVentasFilaResponse> PorProducto,
    IReadOnlyList<MedioPagoResponse> PorMedioPago,
    IReadOnlyList<EstadoCobroResponse> PorEstadoCobro);

public sealed record ReporteProduccionFilaResponse(
    int OrdenId,
    string Producto,
    string Estado,
    int Planificada,
    int Aprobada,
    int Rechazada,
    int Obtenida,
    decimal CostoTotal,
    decimal? CostoUnitario,
    IReadOnlyList<string> MotivosPerdida);

public sealed record GananciaProductoResponse(
    int ProductoId,
    string Producto,
    decimal ImporteNeto,
    decimal CostoHistorico,
    decimal GananciaBruta);

public sealed record ReporteProduccionResponse(
    DateOnly Desde,
    DateOnly Hasta,
    int Ordenes,
    int Planificadas,
    int Aprobadas,
    int Rechazadas,
    decimal CostoTotal,
    IReadOnlyList<ReporteProduccionFilaResponse> OrdenesDetalle,
    IReadOnlyList<GananciaProductoResponse> GananciaBruta);

public sealed record ExistenciaInsumoReporteResponse(
    int InsumoId,
    string Insumo,
    string UnidadMedida,
    int AlmacenamientoId,
    string Almacen,
    decimal Cantidad);

public sealed record ExistenciaProductoReporteResponse(
    int ProductoId,
    string Producto,
    string Formato,
    int LoteId,
    string CodigoLote,
    DateOnly? FechaVencimiento,
    string Almacen,
    int Fisica,
    int Reservada,
    int NoApta,
    int Disponible,
    bool Vencido);

public sealed record ReporteInventarioResponse(
    IReadOnlyList<ExistenciaInsumoReporteResponse> Insumos,
    IReadOnlyList<ExistenciaProductoReporteResponse> Productos,
    decimal TotalInsumos,
    int TotalUnidadesFisicas,
    int TotalReservadas,
    int TotalNoAptas,
    int TotalDisponibles);

public sealed record FiltroReporteVentas(DateOnly? Desde, DateOnly? Hasta, int? ProductoId, int? ClienteId);

public sealed record FiltroReporteInventario(int? AlmacenamientoId, int? ProductoId);
