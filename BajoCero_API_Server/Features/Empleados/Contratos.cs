namespace BajoCero.Api.Features.Empleados;

// Contratos (DTO) del modulo de empleados.

public sealed record RolAsignacionRequest(int RolId, DateOnly? FechaFin);

public sealed record CrearEmpleadoRequest(
    string? NombreUsuario,
    string? Contrasena,
    string? Nombres,
    string? Apellidos,
    string? Ci,
    string? Telefono,
    string? Correo,
    string? PerfilFotoUrl,
    DateOnly? IngresoFecha,
    List<RolAsignacionRequest>? Roles);

public sealed record RolAsignadoResponse(
    int RolId,
    string Nombre,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    bool Vigente,
    int? AsignadoPorId);

public sealed record EmpleadoResponse(
    int EmpleadoId,
    int CuentaEmpleadoId,
    string NombreUsuario,
    string Nombres,
    string Apellidos,
    string Ci,
    string? Telefono,
    string? Correo,
    string Estado,
    string EstadoCuenta,
    DateOnly IngresoFecha,
    string? PerfilFotoUrl,
    IReadOnlyList<RolAsignadoResponse> Roles);

public sealed record EmpleadoResumenResponse(
    int EmpleadoId,
    string NombreUsuario,
    string Nombres,
    string Apellidos,
    string Ci,
    string Estado,
    string EstadoCuenta,
    DateOnly IngresoFecha,
    IReadOnlyList<string> RolesVigentes);

public sealed record DesactivarEmpleadoRequest(string? Motivo);

public sealed record DesactivacionResponse(
    int EmpleadoId,
    string Estado,
    string EstadoCuenta,
    bool AccesoRevocado,
    bool SesionesInvalidadas,
    int RolesCerrados,
    DateTime Fecha);

public sealed record ReactivacionResponse(
    int EmpleadoId,
    string Estado,
    string EstadoCuenta,
    bool RolesRestaurados,
    string Observacion);

public sealed record AsignarRolRequest(int RolId, DateOnly? FechaInicio, DateOnly? FechaFin);

public sealed record CerrarAsignacionRolRequest(DateOnly? FechaFin);

public sealed record CierreAsignacionResponse(
    int EmpleadoId,
    int RolId,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    bool HistorialConservado);

public sealed record FiltroEmpleados(string? Texto, string? Estado, int? RolId, int? Pagina, int? Tamano);
