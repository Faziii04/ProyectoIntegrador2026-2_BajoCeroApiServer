namespace BajoCero.Api.Features.Compras;

// Contratos (DTO) del modulo de compras.

public sealed record LineaCompraRequest(int? InsumoId, decimal? Cantidad, decimal? CostoUnitario);

public sealed record CrearCompraRequest(
    int? ProveedorId,
    DateOnly? FechaPedido,
    DateOnly? FechaRecepcionEsperada,
    string? Observaciones,
    List<LineaCompraRequest>? Lineas);

public sealed record LineaRecepcionRequest(int? InsumoId, int? AlmacenamientoId, decimal? Cantidad);

public sealed record RecibirCompraRequest(string? Observaciones, List<LineaRecepcionRequest>? Lineas);

public sealed record CompraResumenResponse(
    int PedidoId,
    int ProveedorId,
    string Proveedor,
    DateOnly FechaPedido,
    DateOnly? FechaRecepcionEsperada,
    string Estado,
    int Lineas,
    decimal Importe);

public sealed record LineaCompraResponse(
    int InsumoId,
    string Insumo,
    string UnidadMedida,
    decimal CantidadSolicitada,
    decimal CantidadRecibida,
    decimal CantidadPendiente,
    decimal CostoUnitario,
    decimal Importe);

public sealed record LineaRecepcionResponse(
    int InsumoId,
    string Insumo,
    int AlmacenamientoId,
    string Almacen,
    decimal CantidadRecibida);

public sealed record RecepcionResponse(
    int RecepcionId,
    DateTime FechaRecepcion,
    int EmpleadoId,
    string? Observaciones,
    IReadOnlyList<LineaRecepcionResponse> Lineas);

public sealed record CompraDetalleResponse(
    int PedidoId,
    int ProveedorId,
    string Proveedor,
    DateOnly FechaPedido,
    DateOnly? FechaRecepcionEsperada,
    string Estado,
    string? Observaciones,
    decimal Importe,
    IReadOnlyList<LineaCompraResponse> Lineas,
    IReadOnlyList<RecepcionResponse> Recepciones);

public sealed record FiltroCompras(
    int? ProveedorId,
    string? Estado,
    DateOnly? Desde,
    DateOnly? Hasta,
    int? Pagina,
    int? Tamano);
