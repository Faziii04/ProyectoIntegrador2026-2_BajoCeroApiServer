namespace BajoCero.Api.Features.Insumos;

// Contratos (DTO) del modulo de insumos.

public sealed record CrearInsumoRequest(
    string? Nombre,
    string? Descripcion,
    string? ImagenUrl,
    string? UnidadMedida,
    decimal? NivelMinimo,
    List<int>? AlmacenamientoIds);

public sealed record ActualizarInsumoRequest(
    string? Nombre,
    string? Descripcion,
    string? ImagenUrl,
    string? UnidadMedida,
    decimal? NivelMinimo,
    string? Estado);

public sealed record ExistenciaInsumoResponse(int AlmacenamientoId, string Almacen, decimal Cantidad);

public sealed record InsumoResumenResponse(
    int InsumoId,
    string Nombre,
    string UnidadMedida,
    decimal NivelMinimo,
    decimal CostoPromedio,
    string Estado,
    decimal ExistenciaTotal,
    bool BajoMinimo);

public sealed record InsumoDetalleResponse(
    int InsumoId,
    string Nombre,
    string? Descripcion,
    string? ImagenUrl,
    string UnidadMedida,
    decimal NivelMinimo,
    decimal CostoPromedio,
    string Estado,
    decimal ExistenciaTotal,
    bool BajoMinimo,
    IReadOnlyList<ExistenciaInsumoResponse> Existencias);

public sealed record FiltroInsumos(string? Texto, string? Estado, bool? BajoMinimo, int? Pagina, int? Tamano);
