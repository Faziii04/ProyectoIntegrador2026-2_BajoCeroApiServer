namespace BajoCero.Api.Features.Almacenes;

// Contratos (DTO) del modulo de almacenes.

public sealed record CrearAlmacenRequest(
    string? Nombre,
    string? Tipo,
    string? Descripcion,
    string? DireccionReferencia,
    decimal? Capacidad);

public sealed record ActualizarAlmacenRequest(
    string? Nombre,
    string? Tipo,
    string? Descripcion,
    string? DireccionReferencia,
    decimal? Capacidad,
    string? Estado);

public sealed record AlmacenResponse(
    int AlmacenamientoId,
    string Nombre,
    string Tipo,
    string? Descripcion,
    string? DireccionReferencia,
    decimal? Capacidad,
    string Estado);

public sealed record FiltroAlmacenes(string? Texto, string? Tipo, string? Estado, int? Pagina, int? Tamano);
