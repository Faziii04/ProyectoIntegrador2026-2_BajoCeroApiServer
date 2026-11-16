namespace BajoCero.Api.Features.Auth;

// Contratos (DTO) de autenticacion.

public sealed record LoginRequest(string? Usuario, string? Contrasena, string? Tipo);

public sealed record PerfilEmpleado(
    int EmpleadoId,
    string Nombres,
    string Apellidos,
    string Ci,
    string? Telefono,
    string? Correo,
    string? PerfilFotoUrl);

public sealed record PerfilCliente(
    int ClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string PreferidoCanal);

public sealed record LoginResponse(
    string Tipo,
    int CuentaId,
    string Usuario,
    string Nombre,
    string Estado,
    DateTime? UltimoAcceso,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permisos,
    PerfilEmpleado? Empleado,
    PerfilCliente? Cliente);

public sealed record ContextoResponse(
    string Tipo,
    int Id,
    string Usuario,
    string Nombre,
    string Estado,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permisos);
