namespace BajoCero.Api.Features.Productos;

// Contratos (DTO) del modulo de productos y formatos de empaque.

public sealed record CrearProductoRequest(
    string? Nombre,
    string? Descripcion,
    string? Categoria,
    string? Presentacion,
    string? UnidadVenta,
    decimal? PesoUnitario,
    decimal? Precio,
    string? ImagenUrl,
    int? NivelMinimo,
    bool? SujetoVencimiento,
    int? PlazoAlertaVencimiento,
    bool? EsRetornable);

public sealed record ActualizarProductoRequest(
    string? Nombre,
    string? Descripcion,
    string? Categoria,
    string? Presentacion,
    string? UnidadVenta,
    decimal? PesoUnitario,
    decimal? Precio,
    string? ImagenUrl,
    int? NivelMinimo,
    bool? SujetoVencimiento,
    int? PlazoAlertaVencimiento,
    bool? EsRetornable,
    string? Estado);

public sealed record CrearFormatoRequest(
    string? Nombre,
    int? UnidadesPorPaquete,
    decimal? PesoPaquete,
    decimal? PrecioPaquete);

public sealed record ActualizarFormatoRequest(
    string? Nombre,
    int? UnidadesPorPaquete,
    decimal? PesoPaquete,
    decimal? PrecioPaquete,
    string? Estado);

public sealed record FormatoResponse(
    int FormatoId,
    int ProductoId,
    string Nombre,
    int UnidadesPorPaquete,
    decimal? PesoPaquete,
    decimal? PrecioPaquete,
    decimal PrecioVenta,
    string Estado,
    int Disponible);

public sealed record ProductoResumenResponse(
    int ProductoId,
    string Nombre,
    string Categoria,
    string Presentacion,
    string UnidadVenta,
    decimal Precio,
    string? ImagenUrl,
    string Estado,
    bool SujetoVencimiento,
    bool EsRetornable,
    int CantidadFormatos,
    int Disponible,
    bool BajoMinimo);

public sealed record ProductoDetalleResponse(
    int ProductoId,
    string Nombre,
    string? Descripcion,
    string Categoria,
    string Presentacion,
    string UnidadVenta,
    decimal PesoUnitario,
    decimal Precio,
    string? ImagenUrl,
    int NivelMinimo,
    bool SujetoVencimiento,
    int? PlazoAlertaVencimiento,
    bool EsRetornable,
    string Estado,
    int Disponible,
    bool BajoMinimo,
    IReadOnlyList<FormatoResponse> Formatos);

public sealed record FiltroProductos(
    string? Texto,
    string? Categoria,
    string? Estado,
    bool? SoloDisponibles,
    int? Pagina,
    int? Tamano);
