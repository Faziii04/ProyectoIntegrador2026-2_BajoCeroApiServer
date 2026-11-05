using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Seguridad;

/// <summary>Consultas compartidas de autorizacion (roles vigentes y permisos).</summary>
public static class ConsultasSeguridad
{
    /// <summary>
    /// Roles y permisos vigentes de un empleado. Solo cuentan las asignaciones con
    /// fecha_inicio &lt;= hoy y sin fecha_fin o con fecha_fin &gt;= hoy (RF02).
    /// </summary>
    public static async Task<(List<string> Roles, List<string> Permisos)> CargarRolesYPermisosAsync(
        BajoCeroDbContext db, int empleadoId, CancellationToken ct)
    {
        var hoy = Common.Reloj.Hoy;

        var roles = await (
                from asignacion in db.AsignacionesRol
                join rol in db.Roles on asignacion.RolId equals rol.RolId
                where asignacion.EmpleadoId == empleadoId
                      && rol.Estado == "activo"
                      && asignacion.FechaInicio <= hoy
                      && (asignacion.FechaFin == null || asignacion.FechaFin > hoy)
                select rol.Nombre)
            .Distinct()
            .OrderBy(nombre => nombre)
            .ToListAsync(ct);

        var permisos = await (
                from asignacion in db.AsignacionesRol
                join rol in db.Roles on asignacion.RolId equals rol.RolId
                join rolPermiso in db.RolPermisos on rol.RolId equals rolPermiso.RolId
                join permiso in db.Permisos on rolPermiso.PermisoId equals permiso.PermisoId
                where asignacion.EmpleadoId == empleadoId
                      && rol.Estado == "activo"
                      && asignacion.FechaInicio <= hoy
                      && (asignacion.FechaFin == null || asignacion.FechaFin > hoy)
                select permiso.Codigo)
            .Distinct()
            .OrderBy(codigo => codigo)
            .ToListAsync(ct);

        return (roles, permisos);
    }

    public static bool EstaActivo(string? estado)
        => string.Equals(estado, "activo", StringComparison.OrdinalIgnoreCase);
}
