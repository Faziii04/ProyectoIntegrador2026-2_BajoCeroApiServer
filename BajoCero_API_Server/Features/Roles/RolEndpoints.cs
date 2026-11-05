using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Roles;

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

/// <summary>RF02 - Gestion de roles, permisos y asignaciones con historial.</summary>
public static class RolEndpoints
{
    public static IEndpointRouteBuilder MapRolEndpoints(this IEndpointRouteBuilder app)
    {
        var roles = app.MapGroup("/api/roles").WithTags("Roles y permisos (RF02)");

        roles.MapGet("", ListarAsync)
            .WithSummary("Lista los roles con su cantidad de permisos y empleados vigentes (permiso roles.leer)");

        roles.MapGet("/{rolId:int}", ObtenerAsync)
            .WithSummary("Detalle de un rol con sus permisos (permiso roles.leer)");

        roles.MapPost("", CrearAsync)
            .WithSummary("Crea un rol con su conjunto inicial de permisos (permiso roles.crear)");

        roles.MapPut("/{rolId:int}", ActualizarAsync)
            .WithSummary("Actualiza descripcion y estado de un rol (permiso roles.actualizar)");

        roles.MapPut("/{rolId:int}/permisos", ActualizarPermisosAsync)
            .WithSummary("Reemplaza los permisos de un rol (permiso roles.actualizar)");

        var permisos = app.MapGroup("/api/permisos").WithTags("Roles y permisos (RF02)");

        permisos.MapGet("", ListarPermisosAsync)
            .WithSummary("Catalogo de permisos disponibles (permiso roles.leer)");

        return app;
    }

    private static async Task<IResult> ListarAsync(
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesLeer) is { } denegado)
        {
            return denegado;
        }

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
                r.Asignaciones.Count(a => a.Empleado.Estado == "activo" && a.FechaInicio <= hoy && (a.FechaFin == null || a.FechaFin > hoy))))
            .ToListAsync(ct);

        return Results.Ok(roles);
    }

    private static async Task<IResult> ObtenerAsync(
        int rolId,
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesLeer) is { } denegado)
        {
            return denegado;
        }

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
                r.Asignaciones.Count(a => a.Empleado.Estado == "activo" && a.FechaInicio <= hoy && (a.FechaFin == null || a.FechaFin > hoy))))
            .FirstOrDefaultAsync(ct);

        return rol is null
            ? ApiResults.NoEncontrado($"No existe el rol {rolId}.")
            : Results.Ok(rol);
    }

    private static async Task<IResult> CrearAsync(
        CrearRolRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesCrear) is { } denegado)
        {
            return denegado;
        }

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
            return ApiResults.Validacion(validador.Errores);
        }

        if (await db.Roles.AnyAsync(r => r.Nombre == nombre, ct))
        {
            return ApiResults.Conflicto("rol_duplicado", $"Ya existe un rol llamado '{nombre}'.");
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
            return ApiResults.Validacion(new Dictionary<string, string[]>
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
            actor.Id,
            null,
            ct);

        return Results.Created($"/api/roles/{rol.RolId}", new RolDetalleResponse(
            rol.RolId,
            rol.Nombre,
            rol.Descripcion,
            rol.Estado,
            permisosDb.Select(p => p.Codigo).OrderBy(c => c).ToList(),
            0));
    }

    private static async Task<IResult> ActualizarAsync(
        int rolId,
        ActualizarRolRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesActualizar) is { } denegado)
        {
            return denegado;
        }

        var rol = await db.Roles.FirstOrDefaultAsync(r => r.RolId == rolId, ct);
        if (rol is null)
        {
            return ApiResults.NoEncontrado($"No existe el rol {rolId}.");
        }

        var validador = new Validador();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado) ? rol.Estado : peticion.Estado.Trim().ToLowerInvariant();
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (validador.HayErrores)
        {
            return ApiResults.Validacion(validador.Errores);
        }

        if (RolesBase.EsAdministrador(rol.Nombre) && estado != "activo")
        {
            return ApiResults.Conflicto("rol_protegido", "El rol administrador no puede desactivarse.");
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
            actor.Id,
            null,
            ct);

        return Results.Ok(new RolResumenResponse(
            rol.RolId,
            rol.Nombre,
            rol.Descripcion,
            rol.Estado,
            await db.RolPermisos.CountAsync(rp => rp.RolId == rolId, ct),
            await db.AsignacionesRol.CountAsync(a =>
                a.RolId == rolId
                && a.Empleado.Estado == "activo"
                && a.FechaInicio <= Reloj.Hoy
                && (a.FechaFin == null || a.FechaFin > Reloj.Hoy), ct)));
    }

    private static async Task<IResult> ActualizarPermisosAsync(
        int rolId,
        ActualizarPermisosRolRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesActualizar) is { } denegado)
        {
            return denegado;
        }

        var rol = await db.Roles.FirstOrDefaultAsync(r => r.RolId == rolId, ct);
        if (rol is null)
        {
            return ApiResults.NoEncontrado($"No existe el rol {rolId}.");
        }

        if (RolesBase.EsAdministrador(rol.Nombre))
        {
            return ApiResults.Conflicto("rol_protegido",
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
            return ApiResults.Validacion(new Dictionary<string, string[]>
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
            actor.Id,
            null,
            ct);

        return Results.Ok(new RolDetalleResponse(
            rol.RolId,
            rol.Nombre,
            rol.Descripcion,
            rol.Estado,
            permisosDb.Select(p => p.Codigo).OrderBy(c => c).ToList(),
            await db.AsignacionesRol.CountAsync(a =>
                a.RolId == rolId
                && a.Empleado.Estado == "activo"
                && a.FechaInicio <= Reloj.Hoy
                && (a.FechaFin == null || a.FechaFin > Reloj.Hoy), ct)));
    }

    private static async Task<IResult> ListarPermisosAsync(
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesLeer) is { } denegado)
        {
            return denegado;
        }

        var permisos = await db.Permisos
            .AsNoTracking()
            .OrderBy(p => p.Codigo)
            .Select(p => new PermisoResponse(p.PermisoId, p.Codigo, p.Descripcion))
            .ToListAsync(ct);

        return Results.Ok(permisos);
    }

    private static bool NombreRolValido(string nombre)
        => nombre.Length is >= 3 and <= 60
           && nombre.All(caracter => char.IsAsciiLetterOrDigit(caracter) || caracter is '.' or '_' or '-');
}
