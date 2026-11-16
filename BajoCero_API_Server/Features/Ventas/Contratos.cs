namespace BajoCero.Api.Features.Ventas;

// Contratos (DTO) del modulo de ventas. Solo forma de datos: sin logica ni EF.

public sealed record LineaVentaRequest(
    int? LoteId,
    int? FormatoId,
    int? AlmacenamientoId,
    int? CantidadPaquetes,
    decimal? PrecioUnitario,
    decimal? DescuentoLinea);

public sealed record PromocionVentaRequest(int? PromocionId, decimal? DescuentoAplicado);

public sealed record CrearVentaRequest(
    int? ClienteId,
    string? Tipo,
    int? PedidoClienteId,
    decimal? CostoEnvio,
    decimal? DescuentoTotal,
    List<LineaVentaRequest>? Lineas,
    List<PromocionVentaRequest>? Promociones);

public sealed record ConfirmarVentaRequest(bool? ConfirmarEntrega);

public sealed record CrearPagoRequest(decimal? Importe, string? Medio, string? Estado);

public sealed record AdjuntarComprobanteRequest(string? ImagenUrl);

public sealed record RevisarPagoRequest(bool? Aprobar, string? Motivo);

public sealed record LineaVentaResponse(
    int LoteId,
    string? CodigoLote,
    int FormatoId,
    string Formato,
    int ProductoId,
    string Producto,
    int CantidadPaquetes,
    int UnidadesEquivalentes,
    decimal PrecioUnitarioCobrado,
    decimal DescuentoLinea,
    decimal Importe);

public sealed record PagoResponse(
    int PagoId,
    DateTime Fecha,
    decimal Importe,
    string Medio,
    string Estado,
    int EmpleadoId,
    string? MotivoRechazo,
    int? EmpleadoRevisorId,
    DateTime? FechaRevision,
    IReadOnlyList<string> Comprobantes);

public sealed record FacturaResponse(
    int ComprobanteId,
    string Numero,
    DateTime FechaEmision,
    decimal Total,
    string EstadoPago);

public sealed record VentaResumenResponse(
    int VentaId,
    int ClienteId,
    string Cliente,
    string Tipo,
    int? PedidoClienteId,
    DateTime Fecha,
    decimal Subtotal,
    decimal DescuentoTotal,
    decimal CostoEnvio,
    decimal Total,
    decimal Pagado,
    decimal Reembolsado,
    decimal Saldo,
    string Estado,
    string EstadoPago,
    bool TieneComprobante);

public sealed record VentaDetalleResponse(
    int VentaId,
    int ClienteId,
    string Cliente,
    string Tipo,
    int? PedidoClienteId,
    DateTime Fecha,
    decimal Subtotal,
    decimal DescuentoTotal,
    decimal CostoEnvio,
    decimal Total,
    decimal Pagado,
    decimal Reembolsado,
    decimal Saldo,
    string Estado,
    string EstadoPago,
    DateOnly? FechaVencimientoPago,
    FacturaResponse? Comprobante,
    IReadOnlyList<LineaVentaResponse> Lineas,
    IReadOnlyList<PagoResponse> Pagos);

/// <summary>Filtro de listado de ventas.</summary>
public sealed record FiltroVentas(
    int? ClienteId,
    string? Estado,
    string? EstadoPago,
    DateOnly? Desde,
    DateOnly? Hasta,
    int? Pagina,
    int? Tamano);

public sealed record ComprobantePagoResponse(
    int ComprobantePagoId,
    string ImagenUrl,
    string EstadoPago);
