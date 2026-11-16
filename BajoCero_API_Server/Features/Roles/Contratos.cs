namespace BajoCero.Api.Features.Roles;

// Contratos (DTO) del modulo de roles y permisos.

public sealed record CrearRolRequest(string? Nombre, string? Descripcion, List<string>? Permisos);

public sealed record ActualizarRolRequest(string? Descripcion, string? Estado);

public sealed record ActualizarPermisosRolRequest(List<string>? Permisos);

public sealed record RolResumenResponse(
    int RolId,
    string Nombre,
    string? Descripcion,
    string Estado,
    int CantidadPermisos,
    int EmpleadosVigentes);

public sealed record RolDetalleResponse(
    int RolId,
    string Nombre,
    string? Descripcion,
    string Estado,
    IReadOnlyList<string> Permisos,
    int EmpleadosVigentes);

public sealed record PermisoResponse(int PermisoId, string Codigo, string? Descripcion);
