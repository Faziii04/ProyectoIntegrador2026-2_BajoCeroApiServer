namespace BajoCero.Api.Features.Proveedores;

// Contratos (DTO) del modulo de proveedores.

public sealed record CrearProveedorRequest(
    string? RazonSocial,
    string? Nit,
    string? Direccion,
    string? NombreContacto,
    string? Correo,
    List<string>? Telefonos);

public sealed record ActualizarProveedorRequest(
    string? RazonSocial,
    string? Nit,
    string? Direccion,
    string? NombreContacto,
    string? Correo,
    List<string>? Telefonos,
    string? Estado);

public sealed record ProveedorResponse(
    int ProveedorId,
    string RazonSocial,
    string Nit,
    string? Direccion,
    string? NombreContacto,
    string? Correo,
    string Estado,
    DateOnly? FechaRegistro,
    IReadOnlyList<string> Telefonos);

public sealed record FiltroProveedores(string? Texto, string? Estado, int? Pagina, int? Tamano);
