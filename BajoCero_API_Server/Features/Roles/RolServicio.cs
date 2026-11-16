using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Roles;

/// <summary>Casos de uso de roles y permisos (RF02). Sin dependencias de HTTP.</summary>
public sealed class RolServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<List<RolResumenResponse>>> ListarAsync(CancellationToken ct)
    {
        var hoy = Reloj.Hoy;

        var roles = await db.Roles
            .AsNoTracking()
            .OrderBy(r => r.Nombre)
            .Select(r => new RolResumenResponse(
                r.RolId,
                r.Nombre,
                r.Descripcion,
                r.Estado,
                r.Permisos.Count,
                r.Asignaciones.Count(a => a.Empleado.Estado == "activo"
                                          && a.FechaInicio <= hoy
                                          && (a.FechaFin == null || a.FechaFin > hoy))))
            .ToListAsync(ct);

        return Resultado<List<RolResumenResponse>>.Ok(roles);
    }

    public async Task<Resultado<RolDetalleResponse>> ObtenerAsync(int rolId, CancellationToken ct)
    {
        var hoy = Reloj.Hoy;

        var rol = await db.Roles
            .AsNoTracking()
            .Where(r => r.RolId == rolId)
            .Select(r => new RolDetalleResponse(
                r.RolId,
                r.Nombre,
                r.Descripcion,
                r.Estado,
                r.Permisos.Select(rp => rp.Permiso.Codigo).OrderBy(codigo => codigo).ToList(),
                r.Asignaciones.Count(a => a.Empleado.Estado == "activo"
                                          && a.FechaInicio <= hoy
                                          && (a.FechaFin == null || a.FechaFin > hoy))))
            .FirstOrDefaultAsync(ct);

        return rol is null
            ? Resultado<RolDetalleResponse>.NoEncontrado($"No existe el rol {rolId}.")
            : Resultado<RolDetalleResponse>.Ok(rol);
    }

    public async Task<Resultado<RolDetalleResponse>> CrearAsync(
        int empleadoId,
        CrearRolRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 60);
        validador.Requerido("descripcion", peticion.Descripcion, 500);

        var nombre = (peticion.Nombre ?? string.Empty).Trim().ToLowerInvariant();
        if (nombre.Length > 0 && !NombreRolValido(nombre))
        {
            validador.Agregar("nombre", "Solo se permiten minusculas, numeros, punto, guion y guion bajo (3 a 60).");
        }

        if (validador.HayErrores)
        {
            return Resultado<RolDetalleResponse>.Invalido(validador.Errores);
        }

        if (await db.Roles.AnyAsync(r => r.Nombre == nombre, ct))
        {
            return Resultado<RolDetalleResponse>.Conflicto("rol_duplicado", $"Ya existe un rol llamado '{nombre}'.");
        }

        var codigos = (peticion.Permisos ?? new List<string>())
            .Where(codigo => !string.IsNullOrWhiteSpace(codigo))
            .Select(codigo => codigo.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var permisosDb = await db.Permisos
            .Where(p => codigos.Contains(p.Codigo))
            .ToListAsync(ct);

        var inexistentes = codigos.Except(permisosDb.Select(p => p.Codigo), StringComparer.OrdinalIgnoreCase).ToList();
        if (inexistentes.Count > 0)
        {
            return Resultado<RolDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["permisos"] = [$"Permisos inexistentes: {string.Join(", ", inexistentes)}."]
            });
        }

        var rol = new Rol
        {
            Nombre = nombre,
            Descripcion = peticion.Descripcion!.Trim(),
            Estado = "activo"
        };

        db.Roles.Add(rol);
        await db.SaveChangesAsync(ct);

        if (permisosDb.Count > 0)
        {
            db.RolPermisos.AddRange(permisosDb.Select(permiso => new RolPermiso
            {
                RolId = rol.RolId,
                PermisoId = permiso.PermisoId
            }));
            await db.SaveChangesAsync(ct);
        }

        await auditoria.RegistrarAsync(
            "rol",
            rol.RolId.ToString(),
            "INSERT",
            null,
            new { rol.RolId, rol.Nombre, rol.Descripcion, rol.Estado, permisos = permisosDb.Select(p => p.Codigo).ToArray() },
            empleadoId,
            null,
            ct);

        return Resultado<RolDetalleResponse>.Creado(
            new RolDetalleResponse(
                rol.RolId,
                rol.Nombre,
                rol.Descripcion,
                rol.Estado,
                permisosDb.Select(p => p.Codigo).OrderBy(c => c).ToList(),
                0),
            $"/api/roles/{rol.RolId}");
    }

    public async Task<Resultado<RolResumenResponse>> ActualizarAsync(
        int empleadoId,
        int rolId,
        ActualizarRolRequest peticion,
        CancellationToken ct)
    {
        var rol = await db.Roles.FirstOrDefaultAsync(r => r.RolId == rolId, ct);
        if (rol is null)
        {
            return Resultado<RolResumenResponse>.NoEncontrado($"No existe el rol {rolId}.");
        }

        var validador = new Validador();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado) ? rol.Estado : peticion.Estado.Trim().ToLowerInvariant();
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (validador.HayErrores)
        {
            return Resultado<RolResumenResponse>.Invalido(validador.Errores);
        }

        if (RolesBase.EsAdministrador(rol.Nombre) && estado != "activo")
        {
            return Resultado<RolResumenResponse>.Conflicto("rol_protegido",
                "El rol administrador no puede desactivarse.");
        }

        var anterior = new { rol.Descripcion, rol.Estado };

        rol.Descripcion = string.IsNullOrWhiteSpace(peticion.Descripcion) ? rol.Descripcion : peticion.Descripcion.Trim();
        rol.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "rol",
            rol.RolId.ToString(),
            "UPDATE",
            anterior,
            new { rol.Descripcion, rol.Estado },
            empleadoId,
            null,
            ct);

        var hoy = Reloj.Hoy;

        return Resultado<RolResumenResponse>.Ok(new RolResumenResponse(
            rol.RolId,
            rol.Nombre,
            rol.Descripcion,
            rol.Estado,
            await db.RolPermisos.CountAsync(rp => rp.RolId == rolId, ct),
            await db.AsignacionesRol.CountAsync(a =>
                a.RolId == rolId
                && a.Empleado.Estado == "activo"
                && a.FechaInicio <= hoy
                && (a.FechaFin == null || a.FechaFin > hoy), ct)));
    }

    public async Task<Resultado<RolDetalleResponse>> ActualizarPermisosAsync(
        int empleadoId,
        int rolId,
        ActualizarPermisosRolRequest peticion,
        CancellationToken ct)
    {
        var rol = await db.Roles.FirstOrDefaultAsync(r => r.RolId == rolId, ct);
        if (rol is null)
        {
            return Resultado<RolDetalleResponse>.NoEncontrado($"No existe el rol {rolId}.");
        }

        if (RolesBase.EsAdministrador(rol.Nombre))
        {
            return Resultado<RolDetalleResponse>.Conflicto("rol_protegido",
                "El rol administrador conserva todos los permisos para evitar bloquear el sistema.");
        }

        var codigos = (peticion.Permisos ?? new List<string>())
            .Where(codigo => !string.IsNullOrWhiteSpace(codigo))
            .Select(codigo => codigo.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var permisosDb = await db.Permisos
            .Where(p => codigos.Contains(p.Codigo))
            .ToListAsync(ct);

        var inexistentes = codigos.Except(permisosDb.Select(p => p.Codigo), StringComparer.OrdinalIgnoreCase).ToList();
        if (inexistentes.Count > 0)
        {
            return Resultado<RolDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["permisos"] = [$"Permisos inexistentes: {string.Join(", ", inexistentes)}."]
            });
        }

        var actuales = await db.RolPermisos
            .Where(rp => rp.RolId == rolId)
            .Select(rp => rp.PermisoId)
            .ToListAsync(ct);

        var codigosActuales = await db.Permisos
            .Where(p => actuales.Contains(p.PermisoId))
            .Select(p => p.Codigo)
            .ToListAsync(ct);

        var idsNuevos = permisosDb.Select(p => p.PermisoId).ToHashSet();

        var aQuitar = await db.RolPermisos
            .Where(rp => rp.RolId == rolId && !idsNuevos.Contains(rp.PermisoId))
            .ToListAsync(ct);

        db.RolPermisos.RemoveRange(aQuitar);

        var aAgregar = idsNuevos.Except(actuales).Select(permisoId => new RolPermiso
        {
            RolId = rolId,
            PermisoId = permisoId
        });

        db.RolPermisos.AddRange(aAgregar);

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "rol_permiso",
            rolId.ToString(),
            "UPDATE",
            new { permisos = codigosActuales.OrderBy(c => c).ToArray() },
            new { permisos = permisosDb.Select(p => p.Codigo).OrderBy(c => c).ToArray() },
            empleadoId,
            null,
            ct);

        var hoy = Reloj.Hoy;

        return Resultado<RolDetalleResponse>.Ok(new RolDetalleResponse(
            rol.RolId,
            rol.Nombre,
            rol.Descripcion,
            rol.Estado,
            permisosDb.Select(p => p.Codigo).OrderBy(c => c).ToList(),
            await db.AsignacionesRol.CountAsync(a =>
                a.RolId == rolId
                && a.Empleado.Estado == "activo"
                && a.FechaInicio <= hoy
                && (a.FechaFin == null || a.FechaFin > hoy), ct)));
    }

    public async Task<Resultado<List<PermisoResponse>>> ListarPermisosAsync(CancellationToken ct)
    {
        var permisos = await db.Permisos
            .AsNoTracking()
            .OrderBy(p => p.Codigo)
            .Select(p => new PermisoResponse(p.PermisoId, p.Codigo, p.Descripcion))
            .ToListAsync(ct);

        return Resultado<List<PermisoResponse>>.Ok(permisos);
    }

    private static bool NombreRolValido(string nombre)
        => nombre.Length is >= 3 and <= 60
           && nombre.All(caracter => char.IsAsciiLetterOrDigit(caracter) || caracter is '.' or '_' or '-');
}
