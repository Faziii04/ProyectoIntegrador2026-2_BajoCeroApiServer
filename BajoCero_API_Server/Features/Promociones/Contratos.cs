namespace BajoCero.Api.Features.Promociones;

// Contratos (DTO) del modulo de promociones.

public sealed record CrearPromocionRequest(
    string? Nombre,
    string? Descripcion,
    string? TipoDescuento,
    decimal? ValorDescuento,
    string? Condiciones,
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    bool? Combinable,
    List<int>? ProductoIds);

public sealed record ActualizarPromocionRequest(
    string? Nombre,
    string? Descripcion,
    string? TipoDescuento,
    decimal? ValorDescuento,
    string? Condiciones,
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    bool? Combinable,
    string? Estado,
    List<int>? ProductoIds);

public sealed record PromocionResponse(
    int PromocionId,
    string Nombre,
    string? Descripcion,
    string TipoDescuento,
    decimal ValorDescuento,
    string? Condiciones,
    DateOnly FechaInicio,
    DateOnly FechaFin,
    bool Combinable,
    string Estado,
    bool Vigente,
    IReadOnlyList<int> ProductoIds);

public sealed record PromocionAplicadaResponse(
    int PromocionId,
    string Nombre,
    decimal DescuentoAplicado,
    string? CondicionesAplicadas);

public sealed record FiltroPromociones(string? Estado, bool? Vigentes, int? Pagina, int? Tamano);
