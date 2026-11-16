namespace BajoCero.Api.Features.Clientes;

// Contratos (DTO) de actualizacion de clientes y direcciones.

public sealed record ActualizarClienteRequest(
    string? RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string? PreferidoCanal,
    string? Estado);

public sealed record DireccionRequest(
    string? Alias,
    string? Direccion,
    string? Referencias,
    decimal? Latitud,
    decimal? Longitud,
    string? ContactoRecepcion,
    string? TelefonoRecepcion,
    int? ZonaId,
    string? Estado);

public sealed record DireccionResponse(
    int DireccionId,
    int ClienteId,
    string? Alias,
    string Direccion,
    string? Referencias,
    decimal Latitud,
    decimal Longitud,
    string ContactoRecepcion,
    string TelefonoRecepcion,
    int? ZonaId,
    string Estado);

public sealed record ClienteActualizadoResponse(
    int ClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string PreferidoCanal,
    string Estado,
    DateOnly FechaRegistro);
