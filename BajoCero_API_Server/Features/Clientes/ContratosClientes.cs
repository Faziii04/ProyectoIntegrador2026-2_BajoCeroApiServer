namespace BajoCero.Api.Features.Clientes;

// Contratos (DTO) del modulo de registro y consulta de clientes.

public sealed record RegistroClienteRequest(
    string? Tipo,
    string? NombreUsuario,
    string? Contrasena,
    string? RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string? PreferidoCanal);

public sealed record ClienteResponse(
    int ClienteId,
    int? CuentaClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string PreferidoCanal,
    string Estado,
    DateOnly FechaRegistro,
    string? NombreUsuario,
    string? EstadoCuenta,
    bool VerificadoCorreo);

public sealed record ClienteResumenResponse(
    int ClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string Estado,
    DateOnly FechaRegistro,
    string? NombreUsuario);

public sealed record FiltroClientes(string? Texto, string? Estado, string? Tipo, int? Pagina, int? Tamano);
