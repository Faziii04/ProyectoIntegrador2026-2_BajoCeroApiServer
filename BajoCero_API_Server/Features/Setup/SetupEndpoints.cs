using System.Security.Cryptography;
using System.Text;
using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Setup;

public sealed record ConfiguracionInicialRequest(
    string? Token,
    string? NombreUsuario,
    string? Contrasena,
    string? Nombres,
    string? Apellidos,
    string? Ci,
    string? Correo,
    string? Telefono);

/// <summary>
/// Configuracion inicial: crea el primer administrador para poder usar el resto de endpoints.
/// </summary>
public static class SetupEndpoints
{
    public static IEndpointRouteBuilder MapSetupEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/setup").WithTags("Configuracion inicial");

        grupo.MapGet("/estado", EstadoAsync)
            .WithSummary("Indica si ya existe un administrador activo y cuantos roles/permisos hay registrados");

        grupo.MapPost("/administrador", CrearAdministradorAsync)
            .WithSummary("Crea el primer administrador del sistema")
            .WithDescription(
                "Requiere el valor de configuracion Setup:BootstrapToken y solo funciona mientras no exista " +
                "un administrador activo. Si los roles/permisos base no existen, los siembra antes de crear la cuenta.");

        return app;
    }

    private static async Task<IResult> EstadoAsync(BajoCeroDbContext db, CancellationToken ct)
    {
        var hayAdministrador = await ExisteAdministradorActivoAsync(db, ct);
        var roles = await db.Roles.CountAsync(ct);
        var permisos = await db.Permisos.CountAsync(ct);

        return Results.Ok(new
        {
            administradorConfigurado = hayAdministrador,
            roles,
            permisos,
            siguientePaso = hayAdministrador
                ? "Inicia sesion con POST /api/auth/login."
                : "Crea el administrador con POST /api/setup/administrador."
        });
    }

    private static async Task<IResult> CrearAdministradorAsync(
        ConfiguracionInicialRequest peticion,
        IConfiguration configuracion,
        BajoCeroDbContext db,
        GeneradorHash generador,
        SeguridadSeeder seeder,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        var tokenEsperado = configuracion["Setup:BootstrapToken"];
        if (string.IsNullOrWhiteSpace(tokenEsperado))
        {
            return ApiResults.Problema(
                StatusCodes.Status503ServiceUnavailable,
                "setup_deshabilitado",
                "Configuracion inicial deshabilitada",
                "Define Setup:BootstrapToken en la configuracion para habilitar este endpoint.");
        }

        if (!TokensIguales(peticion.Token, tokenEsperado))
        {
            return ApiResults.NoAutorizado("token_invalido", "El token de configuracion no es valido.");
        }

        var validador = new Validador();
        validador.Usuario("nombreUsuario", peticion.NombreUsuario);
        validador.Contrasena("contrasena", peticion.Contrasena);
        validador.Requerido("nombres", peticion.Nombres, 100);
        validador.Requerido("apellidos", peticion.Apellidos, 100);
        validador.Identificacion("ci", peticion.Ci);
        validador.Correo("correo", peticion.Correo);
        validador.Telefono("telefono", peticion.Telefono);

        if (validador.HayErrores)
        {
            return ApiResults.Validacion(validador.Errores);
        }

        await seeder.EjecutarAsync(ct);

        if (await ExisteAdministradorActivoAsync(db, ct))
        {
            return ApiResults.Conflicto("setup_ya_realizado",
                "Ya existe un administrador activo. Usa /api/auth/login en lugar de la configuracion inicial.");
        }

        var usuario = peticion.NombreUsuario!.Trim();
        var ci = peticion.Ci!.Trim().ToUpperInvariant();

        if (await db.CuentasEmpleado.AnyAsync(c => c.NombreUsuario == usuario, ct)
            || await db.CuentasCliente.AnyAsync(c => c.NombreUsuario == usuario, ct))
        {
            return ApiResults.Conflicto("usuario_duplicado", $"Ya existe una cuenta con el identificador '{usuario}'.");
        }

        if (await db.Empleados.AnyAsync(e => e.Ci == ci, ct))
        {
            return ApiResults.Conflicto("identificacion_duplicada", $"Ya existe un empleado con la CI '{ci}'.");
        }

        var rolAdministrador = await db.Roles
            .FirstOrDefaultAsync(r => r.Nombre == RolesBase.Administrador, ct);

        if (rolAdministrador is null)
        {
            return ApiResults.Problema(
                StatusCodes.Status500InternalServerError,
                "rol_administrador_ausente",
                "No se pudo preparar el rol administrador",
                "Ejecuta de nuevo el arranque del servicio para sembrar los roles base.");
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var cuenta = new CuentaEmpleado
        {
            NombreUsuario = usuario,
            ContrasenaHash = generador.Hashear(peticion.Contrasena!),
            Estado = "activo",
            FechaCreacion = Reloj.Ahora
        };

        db.CuentasEmpleado.Add(cuenta);
        await db.SaveChangesAsync(ct);

        var empleado = new Empleado
        {
            CuentaEmpleadoId = cuenta.CuentaEmpleadoId,
            Nombres = peticion.Nombres!.Trim(),
            Apellidos = peticion.Apellidos!.Trim(),
            Ci = ci,
            Telefono = string.IsNullOrWhiteSpace(peticion.Telefono) ? null : peticion.Telefono.Trim(),
            Correo = string.IsNullOrWhiteSpace(peticion.Correo) ? null : peticion.Correo.Trim().ToLowerInvariant(),
            Estado = "activo",
            IngresoFecha = Reloj.Hoy
        };

        db.Empleados.Add(empleado);
        await db.SaveChangesAsync(ct);

        db.AsignacionesRol.Add(new AsignacionRol
        {
            EmpleadoId = empleado.EmpleadoId,
            RolId = rolAdministrador.RolId,
            FechaInicio = Reloj.Hoy,
            FechaFin = null,
            AsignadoPorId = null
        });

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "empleado",
            empleado.EmpleadoId.ToString(),
            "INSERT",
            null,
            new
            {
                empleado.EmpleadoId,
                empleado.Nombres,
                empleado.Apellidos,
                empleado.Ci,
                empleado.Correo,
                estado = empleado.Estado,
                cuenta.NombreUsuario,
                estadoCuenta = cuenta.Estado,
                rol = rolAdministrador.Nombre,
                origen = "configuracion_inicial"
            },
            empleado.EmpleadoId,
            null,
            ct);

        await transaccion.CommitAsync(ct);

        return Results.Created($"/api/empleados/{empleado.EmpleadoId}", new
        {
            empleadoId = empleado.EmpleadoId,
            cuentaEmpleadoId = cuenta.CuentaEmpleadoId,
            usuario = cuenta.NombreUsuario,
            nombre = $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
            rol = rolAdministrador.Nombre,
            estado = cuenta.Estado
        });
    }

    private static async Task<bool> ExisteAdministradorActivoAsync(BajoCeroDbContext db, CancellationToken ct)
    {
        var hoy = Reloj.Hoy;

        return await (
                from empleado in db.Empleados
                join asignacion in db.AsignacionesRol on empleado.EmpleadoId equals asignacion.EmpleadoId
                join rol in db.Roles on asignacion.RolId equals rol.RolId
                where empleado.Estado == "activo"
                      && rol.Nombre == RolesBase.Administrador
                      && asignacion.FechaInicio <= hoy
                      && (asignacion.FechaFin == null || asignacion.FechaFin > hoy)
                select empleado.EmpleadoId)
            .AnyAsync(ct);
    }

    private static bool TokensIguales(string? recibido, string? esperado)
    {
        if (string.IsNullOrEmpty(recibido) || string.IsNullOrEmpty(esperado))
        {
            return false;
        }

        var a = Encoding.UTF8.GetBytes(recibido);
        var b = Encoding.UTF8.GetBytes(esperado);

        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}
