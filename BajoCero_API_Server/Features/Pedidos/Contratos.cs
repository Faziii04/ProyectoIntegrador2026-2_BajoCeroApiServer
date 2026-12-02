namespace BajoCero.Api.Features.Pedidos;

public sealed record LineaPedidoRequest(int? FormatoId, int? CantidadPaquetes);
public sealed record ConfirmarPedidoRequest(List<int>? PromocionIds);
public sealed record ActualizarEstadoPedidoRequest(string? Estado);
public sealed record CrearPedidoRequest(string? Modalidad, int? DireccionId, string? Direccion, decimal? Latitud,
    decimal? Longitud, string? Referencias, string? ContactoRecepcion, string? TelefonoRecepcion,
    List<LineaPedidoRequest>? Lineas, string? Observaciones, List<int>? PromocionIds = null);
public sealed record PedidoLineaResponse(int FormatoId, string Formato, int ProductoId, string Producto,
    int CantidadPaquetes, decimal PrecioUnitario, decimal Importe);
public sealed record PedidoResponse(int PedidoClienteId, int ClienteId, DateTime FechaPedido, string Modalidad,
    string Estado, string? Direccion, decimal CostoEnvio, decimal Subtotal, decimal Descuento, decimal Total,
    int? VentaId, IReadOnlyList<PedidoLineaResponse> Lineas, IReadOnlyList<object> Historial);
public sealed record CrearReembolsoRequest(int? PagoId, decimal? Importe, string? Medio);
public sealed record RevisarReembolsoRequest(bool? Aprobar, string? Motivo);
