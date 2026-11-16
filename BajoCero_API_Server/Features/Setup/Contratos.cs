namespace BajoCero.Api.Features.Setup;

// Contratos (DTO) de la configuracion inicial.

public sealed record ConfiguracionInicialRequest(
    string? Token,
    string? NombreUsuario,
    string? Contrasena,
    string? Nombres,
    string? Apellidos,
    string? Ci,
    string? Correo,
    string? Telefono);

public sealed record EstadoSetupResponse(
    bool AdministradorConfigurado,
    int Roles,
    int Permisos,
    string SiguientePaso);

public sealed record AdministradorCreadoResponse(
    int EmpleadoId,
    int CuentaEmpleadoId,
    string Usuario,
    string Nombre,
    string Rol,
    string Estado);
