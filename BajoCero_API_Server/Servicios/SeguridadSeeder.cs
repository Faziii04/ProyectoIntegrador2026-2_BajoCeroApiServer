using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Servicios;

/// <summary>
/// Siembra idempotente del catalogo de permisos y de los roles base.
/// Solo agrega lo que falta: nunca borra ni pisa cambios hechos por los usuarios.
/// </summary>
public sealed class SeguridadSeeder(BajoCeroDbContext db, ILogger<SeguridadSeeder> registro)
{
    public async Task EjecutarAsync(CancellationToken ct = default)
    {
        var permisosExistentes = await db.Permisos
            .ToDictionaryAsync(p => p.Codigo, StringComparer.OrdinalIgnoreCase, ct);

        var permisosNuevos = 0;
        foreach (var (codigo, descripcion) in Permisos.Catalogo)
        {
            if (permisosExistentes.ContainsKey(codigo))
            {
                continue;
            }

            var permiso = new Permiso { Codigo = codigo, Descripcion = descripcion };
            db.Permisos.Add(permiso);
            permisosExistentes[codigo] = permiso;
            permisosNuevos++;
        }

        if (permisosNuevos > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        var rolesExistentes = await db.Roles
            .ToDictionaryAsync(r => r.Nombre, StringComparer.OrdinalIgnoreCase, ct);

        foreach (var (nombre, codigos) in RolesBase.PermisosPorRol)
        {
            if (!rolesExistentes.TryGetValue(nombre, out var rol))
            {
                rol = new Rol
                {
                    Nombre = nombre,
                    Descripcion = RolesBase.Descripciones[nombre],
                    Estado = "activo"
                };
                db.Roles.Add(rol);
                await db.SaveChangesAsync(ct);
                rolesExistentes[nombre] = rol;
            }

            var idsEsperados = codigos
                .Where(codigo => permisosExistentes.ContainsKey(codigo))
                .Select(codigo => permisosExistentes[codigo].PermisoId)
                .ToList();

            var idsActuales = await db.RolPermisos
                .Where(rp => rp.RolId == rol.RolId)
                .Select(rp => rp.PermisoId)
                .ToListAsync(ct);

            var faltantes = idsEsperados.Except(idsActuales).ToList();
            if (faltantes.Count > 0)
            {
                db.RolPermisos.AddRange(faltantes.Select(permisoId => new RolPermiso
                {
                    RolId = rol.RolId,
                    PermisoId = permisoId
                }));
                await db.SaveChangesAsync(ct);
            }
        }

        registro.LogInformation(
            "Seguridad base verificada: {Permisos} permisos y {Roles} roles disponibles.",
            Permisos.Catalogo.Count,
            RolesBase.PermisosPorRol.Count);
    }
}

public static class SeguridadSeedExtensions
{
    /// <summary>Verifica permisos y roles base al arrancar. Si la BD no responde, solo advierte.</summary>
    public static async Task SembrarSeguridadAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Seed:EjecutarAlIniciar", true))
        {
            return;
        }

        await using var alcance = app.Services.CreateAsyncScope();
        var seeder = alcance.ServiceProvider.GetRequiredService<SeguridadSeeder>();

        try
        {
            await seeder.EjecutarAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "No se pudieron sembrar los roles/permisos base. La API arranca igual.");
        }
    }
}
