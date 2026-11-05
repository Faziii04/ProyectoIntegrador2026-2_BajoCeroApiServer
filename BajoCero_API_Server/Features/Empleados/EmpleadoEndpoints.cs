using System.Linq.Expressions;
using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BajoCero.Api.Features.Empleados;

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

public sealed record AsignarRolRequest(int RolId, DateOnly? FechaInicio, DateOnly? FechaFin);

public sealed record CerrarAsignacionRolRequest(DateOnly? FechaFin);

/// <summary>RF01 (registro de empleados) y RF03 (desactivacion de cuentas).</summary>
public static class EmpleadoEndpoints
{
    public static IEndpointRouteBuilder MapEmpleadoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/empleados").WithTags("Empleados (RF01, RF03)");

        grupo.MapPost("", CrearAsync)
            .WithSummary("Registra un empleado con su cuenta y los roles indicados (permiso empleados.crear)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista empleados con sus roles vigentes (permiso empleados.leer)");

        grupo.MapGet("/{empleadoId:int}", ObtenerAsync)
            .WithSummary("Detalle de un empleado, con historial de roles");

        grupo.MapPost("/{empleadoId:int}/desactivar", DesactivarAsync)
            .WithSummary("Desactiva la cuenta y el empleado (permiso empleados.desactivar)")
            .WithDescription(
                "RF03: impide nuevos accesos, cierra las asignaciones de rol vigentes y conserva todo el historial. " +
                "Como el estado se valida en cada request, cualquier sesion abierta deja de funcionar de inmediato.");

        grupo.MapPost("/{empleadoId:int}/reactivar", ReactivarAsync)
            .WithSummary("Reactiva la cuenta de un empleado (permiso empleados.desactivar)")
            .WithDescription("Los roles no se restauran automaticamente: deben asignarse de nuevo con vigencia.");

        grupo.MapGet("/{empleadoId:int}/roles", ListarRolesAsync)
            .WithSummary("Historial de roles de un empleado, con fechas de vigencia");

        grupo.MapPost("/{empleadoId:int}/roles", AsignarRolAsync)
            .WithSummary("Asigna un rol a un empleado (permiso roles.asignar)");

        grupo.MapPut("/{empleadoId:int}/roles/{rolId:int}", CerrarAsignacionAsync)
            .WithSummary("Cierra la vigencia de un rol sin borrar el historial (permiso roles.asignar)");

        return app;
    }

    private static async Task<IResult> CrearAsync(
        CrearEmpleadoRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        GeneradorHash generador,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosCrear) is { } denegado)
        {
            return denegado;
        }

        var validador = new Validador();
        validador.Usuario("nombreUsuario", peticion.NombreUsuario);
        validador.Contrasena("contrasena", peticion.Contrasena);
        validador.Requerido("nombres", peticion.Nombres, 100);
        validador.Requerido("apellidos", peticion.Apellidos, 100);
        validador.Identificacion("ci", peticion.Ci);
        validador.Correo("correo", peticion.Correo);
        validador.Telefono("telefono", peticion.Telefono);

        if (peticion.Roles is null || peticion.Roles.Count == 0)
        {
            validador.Agregar("roles", "Debes asignar al menos un rol (RF01).");
        }

        if (validador.HayErrores)
        {
            return ApiResults.Validacion(validador.Errores);
        }

        var usuario = peticion.NombreUsuario!.Trim();
        var ci = peticion.Ci!.Trim().ToUpperInvariant();
        var hoy = Reloj.Hoy;

        if (await db.CuentasEmpleado.AnyAsync(c => c.NombreUsuario == usuario, ct)
            || await db.CuentasCliente.AnyAsync(c => c.NombreUsuario == usuario, ct))
        {
            return ApiResults.Conflicto("usuario_duplicado", $"Ya existe una cuenta con el identificador '{usuario}'.");
        }

        if (await db.Empleados.AnyAsync(e => e.Ci == ci, ct))
        {
            return ApiResults.Conflicto("identificacion_duplicada", $"Ya existe un empleado con la CI '{ci}'.");
        }

        var solicitudesRol = peticion.Roles!;
        var idsRol = solicitudesRol.Select(r => r.RolId).Distinct().ToList();
        var rolesDb = await db.Roles.Where(r => idsRol.Contains(r.RolId)).ToListAsync(ct);

        var inexistentes = idsRol.Except(rolesDb.Select(r => r.RolId)).ToList();
        if (inexistentes.Count > 0)
        {
            validador.Agregar("roles", $"Roles inexistentes: {string.Join(", ", inexistentes)}.");
        }

        var inactivos = rolesDb.Where(r => !ConsultasSeguridad.EstaActivo(r.Estado)).Select(r => r.Nombre).ToList();
        if (inactivos.Count > 0)
        {
            validador.Agregar("roles", $"Roles inactivos: {string.Join(", ", inactivos)}.");
        }

        foreach (var solicitud in solicitudesRol)
        {
            if (solicitud.FechaFin is not null && solicitud.FechaFin < hoy)
            {
                validador.Agregar("roles", $"La fecha fin del rol {solicitud.RolId} no puede ser anterior a hoy.");
            }
        }

        if (validador.HayErrores)
        {
            return ApiResults.Validacion(validador.Errores);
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
            IngresoFecha = peticion.IngresoFecha ?? hoy,
            PerfilFotoUrl = string.IsNullOrWhiteSpace(peticion.PerfilFotoUrl) ? null : peticion.PerfilFotoUrl.Trim()
        };

        db.Empleados.Add(empleado);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg
                                           && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return RestriccionUnicidad(pg.ConstraintName);
        }

        foreach (var solicitud in solicitudesRol)
        {
            db.AsignacionesRol.Add(new AsignacionRol
            {
                EmpleadoId = empleado.EmpleadoId,
                RolId = solicitud.RolId,
                FechaInicio = hoy,
                FechaFin = solicitud.FechaFin,
                AsignadoPorId = actor.Id
            });
        }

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
                empleado.Telefono,
                empleado.Correo,
                estado = empleado.Estado,
                empleado.IngresoFecha,
                cuenta.NombreUsuario,
                estadoCuenta = cuenta.Estado,
                roles = rolesDb.Select(r => r.Nombre).ToArray()
            },
            actor.Id,
            null,
            ct);

        await transaccion.CommitAsync(ct);

        var respuesta = await db.Empleados
            .AsNoTracking()
            .Where(e => e.EmpleadoId == empleado.EmpleadoId)
            .Select(Proyeccion(hoy))
            .FirstAsync(ct);

        return Results.Created($"/api/empleados/{empleado.EmpleadoId}", respuesta);
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? estado,
        int? rolId,
        int? pagina,
        int? tamano,
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosLeer) is { } denegado)
        {
            return denegado;
        }

        var (paginaNormalizada, tamanoNormalizado) = PaginacionHelper.Normalizar(pagina, tamano);
        var hoy = Reloj.Hoy;
        var consulta = db.Empleados.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim()}%";
            consulta = consulta.Where(e =>
                EF.Functions.ILike(e.Nombres, patron)
                || EF.Functions.ILike(e.Apellidos, patron)
                || EF.Functions.ILike(e.Ci, patron)
                || EF.Functions.ILike(e.Cuenta.NombreUsuario, patron));
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoFiltro = estado.Trim();
            consulta = consulta.Where(e => e.Estado == estadoFiltro);
        }

        if (rolId is not null)
        {
            consulta = consulta.Where(e => e.Asignaciones.Any(a =>
                a.RolId == rolId
                && a.FechaInicio <= hoy
                && (a.FechaFin == null || a.FechaFin > hoy)));
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderBy(e => e.Apellidos)
            .ThenBy(e => e.Nombres)
            .Skip((paginaNormalizada - 1) * tamanoNormalizado)
            .Take(tamanoNormalizado)
            .Select(e => new EmpleadoResumenResponse(
                e.EmpleadoId,
                e.Cuenta.NombreUsuario,
                e.Nombres,
                e.Apellidos,
                e.Ci,
                e.Estado,
                e.Cuenta.Estado,
                e.IngresoFecha,
                e.Asignaciones
                    .Where(a => a.FechaInicio <= hoy && (a.FechaFin == null || a.FechaFin > hoy))
                    .Select(a => a.Rol.Nombre)
                    .ToList()))
            .ToListAsync(ct);

        return Results.Ok(new ResultadoPaginado<EmpleadoResumenResponse>(
            items,
            new Paginacion(paginaNormalizada, tamanoNormalizado, total)));
    }

    private static async Task<IResult> ObtenerAsync(
        int empleadoId,
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        var esPropio = actor.EsEmpleado && actor.Id == empleadoId;

        if (!esPropio)
        {
            if (!actor.EsEmpleado)
            {
                return ApiResults.Prohibido("acceso_restringido", "Solo puedes consultar tu propia informacion.");
            }

            if (!actor.TienePermiso(Permisos.EmpleadosLeer))
            {
                return ApiResults.Prohibido("permiso_insuficiente", $"Falta el permiso '{Permisos.EmpleadosLeer}'.");
            }
        }

        var respuesta = await db.Empleados
            .AsNoTracking()
            .Where(e => e.EmpleadoId == empleadoId)
            .Select(Proyeccion(Reloj.Hoy))
            .FirstOrDefaultAsync(ct);

        return respuesta is null
            ? ApiResults.NoEncontrado($"No existe el empleado {empleadoId}.")
            : Results.Ok(respuesta);
    }

    private static async Task<IResult> DesactivarAsync(
        int empleadoId,
        DesactivarEmpleadoRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosDesactivar) is { } denegado)
        {
            return denegado;
        }

        var empleado = await db.Empleados
            .Include(e => e.Cuenta)
            .FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId, ct);

        if (empleado is null)
        {
            return ApiResults.NoEncontrado($"No existe el empleado {empleadoId}.");
        }

        if (empleado.EmpleadoId == actor.Id)
        {
            return ApiResults.Conflicto("operacion_no_permitida", "No puedes desactivar tu propia cuenta.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Estado) && !ConsultasSeguridad.EstaActivo(empleado.Cuenta.Estado))
        {
            return ApiResults.Conflicto("cuenta_ya_inactiva", "La cuenta del empleado ya esta inactiva.");
        }

        var hoy = Reloj.Hoy;
        var rolesVigentes = await db.AsignacionesRol
            .Where(a => a.EmpleadoId == empleadoId && a.FechaInicio <= hoy && (a.FechaFin == null || a.FechaFin > hoy))
            .Select(a => a.Rol.Nombre)
            .ToListAsync(ct);

        if (rolesVigentes.Any(RolesBase.EsAdministrador))
        {
            var otrosAdministradores = await (
                    from e in db.Empleados
                    join asignacion in db.AsignacionesRol on e.EmpleadoId equals asignacion.EmpleadoId
                    join rol in db.Roles on asignacion.RolId equals rol.RolId
                    where e.EmpleadoId != empleadoId
                          && e.Estado == "activo"
                          && rol.Nombre == RolesBase.Administrador
                          && asignacion.FechaInicio <= hoy
                          && (asignacion.FechaFin == null || asignacion.FechaFin > hoy)
                    select e.EmpleadoId)
                .Distinct()
                .CountAsync(ct);

            if (otrosAdministradores == 0)
            {
                return ApiResults.Conflicto("ultimo_administrador",
                    "No se puede desactivar al ultimo administrador activo del sistema.");
            }
        }

        var anterior = new
        {
            estado = empleado.Estado,
            estadoCuenta = empleado.Cuenta.Estado,
            rolesVigentes
        };

        empleado.Estado = "inactivo";
        empleado.Cuenta.Estado = "inactivo";

        var asignacionesAbiertas = await db.AsignacionesRol
            .Where(a => a.EmpleadoId == empleadoId && (a.FechaFin == null || a.FechaFin > hoy))
            .ToListAsync(ct);

        foreach (var asignacion in asignacionesAbiertas)
        {
            asignacion.FechaFin = asignacion.FechaInicio > hoy ? asignacion.FechaInicio : hoy;
        }

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "empleado",
            empleadoId.ToString(),
            "UPDATE",
            anterior,
            new
            {
                estado = empleado.Estado,
                estadoCuenta = empleado.Cuenta.Estado,
                motivo = string.IsNullOrWhiteSpace(peticion.Motivo) ? null : peticion.Motivo.Trim(),
                rolesCerrados = asignacionesAbiertas.Select(a => a.RolId).ToArray(),
                fecha = Reloj.Ahora
            },
            actor.Id,
            null,
            ct);

        return Results.Ok(new
        {
            empleadoId,
            estado = empleado.Estado,
            estadoCuenta = empleado.Cuenta.Estado,
            accesoRevocado = true,
            sesionesInvalidadas = true,
            rolesCerrados = asignacionesAbiertas.Count,
            fecha = Reloj.Ahora
        });
    }

    private static async Task<IResult> ReactivarAsync(
        int empleadoId,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.EmpleadosDesactivar) is { } denegado)
        {
            return denegado;
        }

        var empleado = await db.Empleados
            .Include(e => e.Cuenta)
            .FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId, ct);

        if (empleado is null)
        {
            return ApiResults.NoEncontrado($"No existe el empleado {empleadoId}.");
        }

        if (ConsultasSeguridad.EstaActivo(empleado.Estado) && ConsultasSeguridad.EstaActivo(empleado.Cuenta.Estado))
        {
            return ApiResults.Conflicto("cuenta_ya_activa", "La cuenta del empleado ya esta activa.");
        }

        var anterior = new { estado = empleado.Estado, estadoCuenta = empleado.Cuenta.Estado };

        empleado.Estado = "activo";
        empleado.Cuenta.Estado = "activo";
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "empleado",
            empleadoId.ToString(),
            "UPDATE",
            anterior,
            new { estado = empleado.Estado, estadoCuenta = empleado.Cuenta.Estado, fecha = Reloj.Ahora },
            actor.Id,
            null,
            ct);

        return Results.Ok(new
        {
            empleadoId,
            estado = empleado.Estado,
            estadoCuenta = empleado.Cuenta.Estado,
            rolesRestaurados = false,
            observacion = "Asigna de nuevo los roles con vigencia; el historial anterior se conserva."
        });
    }

    private static async Task<IResult> ListarRolesAsync(
        int empleadoId,
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        var esPropio = actor.EsEmpleado && actor.Id == empleadoId;

        if (!esPropio)
        {
            if (!actor.EsEmpleado)
            {
                return ApiResults.Prohibido("acceso_restringido", "Solo puedes consultar tus propios roles.");
            }

            if (!actor.TienePermiso(Permisos.EmpleadosLeer))
            {
                return ApiResults.Prohibido("permiso_insuficiente", $"Falta el permiso '{Permisos.EmpleadosLeer}'.");
            }
        }

        var empleado = await db.Empleados
            .AsNoTracking()
            .Where(e => e.EmpleadoId == empleadoId)
            .Select(e => new { e.Estado })
            .FirstOrDefaultAsync(ct);

        if (empleado is null)
        {
            return ApiResults.NoEncontrado($"No existe el empleado {empleadoId}.");
        }

        var activo = ConsultasSeguridad.EstaActivo(empleado.Estado);
        var hoy = Reloj.Hoy;
        var roles = await db.AsignacionesRol
            .AsNoTracking()
            .Where(a => a.EmpleadoId == empleadoId)
            .OrderByDescending(a => a.FechaInicio)
            .ThenBy(a => a.RolId)
            .Select(a => new RolAsignadoResponse(
                a.RolId,
                a.Rol.Nombre,
                a.FechaInicio,
                a.FechaFin,
                activo && a.FechaInicio <= hoy && (a.FechaFin == null || a.FechaFin > hoy),
                a.AsignadoPorId))
            .ToListAsync(ct);

        return Results.Ok(roles);
    }

    private static async Task<IResult> AsignarRolAsync(
        int empleadoId,
        AsignarRolRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesAsignar) is { } denegado)
        {
            return denegado;
        }

        var validador = new Validador();
        var hoy = Reloj.Hoy;
        var fechaInicio = peticion.FechaInicio ?? hoy;

        if (peticion.RolId <= 0)
        {
            validador.Agregar("rolId", "Debe ser un rol valido.");
        }

        if (peticion.FechaFin is not null && peticion.FechaFin <= fechaInicio)
        {
            validador.Agregar("fechaFin", "Debe ser posterior a la fecha de inicio (la fecha fin es exclusiva).");
        }

        if (validador.HayErrores)
        {
            return ApiResults.Validacion(validador.Errores);
        }

        var empleado = await db.Empleados.AsNoTracking().FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId, ct);
        if (empleado is null)
        {
            return ApiResults.NoEncontrado($"No existe el empleado {empleadoId}.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Estado))
        {
            return ApiResults.Conflicto("empleado_inactivo", "No se pueden asignar roles a un empleado inactivo.");
        }

        var rol = await db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.RolId == peticion.RolId, ct);
        if (rol is null)
        {
            return ApiResults.NoEncontrado($"No existe el rol {peticion.RolId}.");
        }

        if (!ConsultasSeguridad.EstaActivo(rol.Estado))
        {
            return ApiResults.Conflicto("rol_inactivo", $"El rol '{rol.Nombre}' esta inactivo.");
        }

        var asignacionMismaFecha = await db.AsignacionesRol
            .FirstOrDefaultAsync(a => a.EmpleadoId == empleadoId
                                      && a.RolId == peticion.RolId
                                      && a.FechaInicio == fechaInicio, ct);

        if (asignacionMismaFecha is not null)
        {
            if (asignacionMismaFecha.FechaFin is null || asignacionMismaFecha.FechaFin > hoy)
            {
                return ApiResults.Conflicto("asignacion_solapada",
                    $"El empleado ya tiene el rol '{rol.Nombre}' vigente desde {asignacionMismaFecha.FechaInicio:yyyy-MM-dd}.");
            }

            var cierreAnterior = new
            {
                asignacionMismaFecha.FechaInicio,
                asignacionMismaFecha.FechaFin
            };

            asignacionMismaFecha.FechaFin = peticion.FechaFin;
            asignacionMismaFecha.AsignadoPorId = actor.Id;
            await db.SaveChangesAsync(ct);

            await auditoria.RegistrarAsync(
                "asignacion_rol",
                $"{empleadoId}-{peticion.RolId}-{fechaInicio:yyyy-MM-dd}",
                "UPDATE",
                cierreAnterior,
                new { fechaInicio, fechaFin = peticion.FechaFin, accion = "reapertura" },
                actor.Id,
                null,
                ct);

            return Results.Ok(new RolAsignadoResponse(
                peticion.RolId,
                rol.Nombre,
                asignacionMismaFecha.FechaInicio,
                asignacionMismaFecha.FechaFin,
                fechaInicio <= hoy && (peticion.FechaFin is null || peticion.FechaFin > hoy),
                actor.Id));
        }

        var fin = peticion.FechaFin ?? DateOnly.MaxValue;
        var solapada = await db.AsignacionesRol
            .AsNoTracking()
            .Where(a => a.EmpleadoId == empleadoId
                        && a.RolId == peticion.RolId
                        && a.FechaInicio <= fin
                        && (a.FechaFin == null || a.FechaFin > fechaInicio))
            .Select(a => new { a.FechaInicio, a.FechaFin })
            .FirstOrDefaultAsync(ct);

        if (solapada is not null)
        {
            return ApiResults.Conflicto("asignacion_solapada",
                $"Ya existe una asignacion de '{rol.Nombre}' que se solapa con el rango solicitado.",
                new Dictionary<string, object?>
                {
                    ["asignacionExistente"] = new { solapada.FechaInicio, solapada.FechaFin }
                });
        }

        db.AsignacionesRol.Add(new AsignacionRol
        {
            EmpleadoId = empleadoId,
            RolId = peticion.RolId,
            FechaInicio = fechaInicio,
            FechaFin = peticion.FechaFin,
            AsignadoPorId = actor.Id
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg
                                           && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return ApiResults.Conflicto("asignacion_duplicada",
                "Ya existe una asignacion de ese rol con la misma fecha de inicio.");
        }

        await auditoria.RegistrarAsync(
            "asignacion_rol",
            $"{empleadoId}-{peticion.RolId}-{fechaInicio:yyyy-MM-dd}",
            "INSERT",
            null,
            new { empleadoId, rol.RolId, rol.Nombre, fechaInicio, peticion.FechaFin },
            actor.Id,
            null,
            ct);

        return Results.Created(
            $"/api/empleados/{empleadoId}/roles",
            new RolAsignadoResponse(
                peticion.RolId,
                rol.Nombre,
                fechaInicio,
                peticion.FechaFin,
                fechaInicio <= hoy && (peticion.FechaFin == null || peticion.FechaFin > hoy),
                actor.Id));
    }

    private static async Task<IResult> CerrarAsignacionAsync(
        int empleadoId,
        int rolId,
        CerrarAsignacionRolRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.RolesAsignar) is { } denegado)
        {
            return denegado;
        }

        var asignacion = await db.AsignacionesRol
            .Where(a => a.EmpleadoId == empleadoId
                        && a.RolId == rolId
                        && a.FechaInicio <= Reloj.Hoy
                        && (a.FechaFin == null || a.FechaFin > Reloj.Hoy))
            .OrderByDescending(a => a.FechaInicio)
            .FirstOrDefaultAsync(ct);

        if (asignacion is null)
        {
            return ApiResults.NoEncontrado(
                $"El empleado {empleadoId} no tiene una asignacion vigente del rol {rolId}.");
        }

        var fechaFin = peticion.FechaFin ?? Reloj.Hoy;
        if (fechaFin < asignacion.FechaInicio)
        {
            return ApiResults.Validacion(new Dictionary<string, string[]>
            {
                ["fechaFin"] = ["No puede ser anterior a la fecha de inicio de la asignacion."]
            });
        }

        asignacion.FechaFin = fechaFin;
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "asignacion_rol",
            $"{empleadoId}-{rolId}-{asignacion.FechaInicio:yyyy-MM-dd}",
            "UPDATE",
            new { fechaFin = (DateOnly?)null },
            new { fechaFin },
            actor.Id,
            null,
            ct);

        return Results.Ok(new
        {
            empleadoId,
            rolId,
            asignacion.FechaInicio,
            asignacion.FechaFin,
            historialConservado = true
        });
    }

    private static Expression<Func<Empleado, EmpleadoResponse>> Proyeccion(DateOnly hoy) => empleado =>
        new EmpleadoResponse(
            empleado.EmpleadoId,
            empleado.CuentaEmpleadoId,
            empleado.Cuenta.NombreUsuario,
            empleado.Nombres,
            empleado.Apellidos,
            empleado.Ci,
            empleado.Telefono,
            empleado.Correo,
            empleado.Estado,
            empleado.Cuenta.Estado,
            empleado.IngresoFecha,
            empleado.PerfilFotoUrl,
            empleado.Asignaciones
                .OrderByDescending(a => a.FechaInicio)
                .ThenBy(a => a.RolId)
                .Select(a => new RolAsignadoResponse(
                    a.RolId,
                    a.Rol.Nombre,
                    a.FechaInicio,
                    a.FechaFin,
                    empleado.Estado == "activo" && a.FechaInicio <= hoy && (a.FechaFin == null || a.FechaFin > hoy),
                    a.AsignadoPorId))
                .ToList());

    private static IResult RestriccionUnicidad(string? restriccion) => restriccion switch
    {
        "empleado_ci_key" => ApiResults.Conflicto("identificacion_duplicada", "Ya existe un empleado con esa CI."),
        "cuenta_empleado_nombre_usuario_key" => ApiResults.Conflicto("usuario_duplicado", "Ese identificador de acceso ya esta en uso."),
        _ => ApiResults.Conflicto("restriccion_violada", $"Se violo una restriccion de unicidad ({restriccion}).")
    };
}
