using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Auth;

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

/// <summary>RF04 - Inicio de sesion de clientes y empleados.</summary>
public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auth").WithTags("Autenticacion (RF04)");

        grupo.MapPost("/login", LoginAsync)
            .WithSummary("Valida las credenciales de un cliente o de un empleado")
            .WithDescription(
                "Autoriza el inicio de sesion solo cuando las credenciales son validas y la cuenta esta activa. " +
                "No emite tokens ni cookies: el cliente web conserva el tipo y el id para enviarlos en los headers X-Empleado-Id / X-Cliente-Id.");

        grupo.MapGet("/contexto", Contexto)
            .WithSummary("Devuelve el actor resuelto desde los headers X-Empleado-Id / X-Cliente-Id");

        return app;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest peticion,
        BajoCeroDbContext db,
        GeneradorHash generador,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("usuario", peticion.Usuario, 60);
        validador.Requerido("contrasena", peticion.Contrasena, 200);

        var tipo = string.IsNullOrWhiteSpace(peticion.Tipo) ? null : peticion.Tipo.Trim().ToLowerInvariant();
        if (tipo is not null)
        {
            validador.EnConjunto("tipo", tipo, "empleado", "cliente");
        }

        if (validador.HayErrores)
        {
            return ApiResults.Validacion(validador.Errores);
        }

        var usuario = peticion.Usuario!.Trim();
        var contrasena = peticion.Contrasena!;

        var empleado = tipo is null or "empleado"
            ? await db.Empleados
                .Include(e => e.Cuenta)
                .FirstOrDefaultAsync(e => e.Cuenta.NombreUsuario == usuario, ct)
            : null;

        var cliente = tipo is null or "cliente"
            ? await db.Clientes
                .Include(c => c.Cuenta)
                .FirstOrDefaultAsync(c => c.Cuenta != null && c.Cuenta.NombreUsuario == usuario, ct)
            : null;

        if (empleado is null && cliente is null)
        {
            return ApiResults.NoAutorizado("credenciales_invalidas", "Usuario o contrasena incorrectos.");
        }

        if (empleado is not null && cliente is not null)
        {
            return ApiResults.Conflicto("usuario_ambiguo",
                "El identificador existe como cliente y como empleado. Envia 'tipo' en la peticion.");
        }

        if (empleado is not null)
        {
            return await LoginEmpleadoAsync(empleado, contrasena, db, generador, ct);
        }

        return await LoginClienteAsync(cliente!, contrasena, db, generador, ct);
    }

    private static async Task<IResult> LoginEmpleadoAsync(
        Data.Entities.Empleado empleado,
        string contrasena,
        BajoCeroDbContext db,
        GeneradorHash generador,
        CancellationToken ct)
    {
        if (!generador.Verificar(contrasena, empleado.Cuenta.ContrasenaHash))
        {
            return ApiResults.NoAutorizado("credenciales_invalidas", "Usuario o contrasena incorrectos.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Cuenta.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "La cuenta del empleado no esta activa.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "El empleado no esta activo.");
        }

        var (roles, permisos) = await ConsultasSeguridad.CargarRolesYPermisosAsync(db, empleado.EmpleadoId, ct);

        empleado.Cuenta.UltimoAcceso = Reloj.Ahora;
        await db.SaveChangesAsync(ct);

        return Results.Ok(new LoginResponse(
            "empleado",
            empleado.Cuenta.CuentaEmpleadoId,
            empleado.Cuenta.NombreUsuario,
            $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
            empleado.Cuenta.Estado,
            empleado.Cuenta.UltimoAcceso,
            roles,
            permisos,
            new PerfilEmpleado(
                empleado.EmpleadoId,
                empleado.Nombres,
                empleado.Apellidos,
                empleado.Ci,
                empleado.Telefono,
                empleado.Correo,
                empleado.PerfilFotoUrl),
            null));
    }

    private static async Task<IResult> LoginClienteAsync(
        Data.Entities.Cliente cliente,
        string contrasena,
        BajoCeroDbContext db,
        GeneradorHash generador,
        CancellationToken ct)
    {
        var cuenta = cliente.Cuenta!;

        if (!generador.Verificar(contrasena, cuenta.ContrasenaHash))
        {
            return ApiResults.NoAutorizado("credenciales_invalidas", "Usuario o contrasena incorrectos.");
        }

        if (!ConsultasSeguridad.EstaActivo(cuenta.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva",
                string.Equals(cuenta.Estado, "pendiente_activacion", StringComparison.OrdinalIgnoreCase)
                    ? "La cuenta esta pendiente de activacion."
                    : "La cuenta del cliente no esta activa.");
        }

        if (!ConsultasSeguridad.EstaActivo(cliente.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "El cliente no esta activo.");
        }

        cuenta.UltimoAcceso = Reloj.Ahora;
        await db.SaveChangesAsync(ct);

        return Results.Ok(new LoginResponse(
            "cliente",
            cuenta.CuentaClienteId,
            cuenta.NombreUsuario,
            cliente.RazonSocial,
            cuenta.Estado,
            cuenta.UltimoAcceso,
            Array.Empty<string>(),
            Array.Empty<string>(),
            null,
            new PerfilCliente(
                cliente.ClienteId,
                cliente.Tipo,
                cliente.RazonSocial,
                cliente.Ci,
                cliente.Nit,
                cliente.Telefono,
                cliente.Correo,
                cliente.PreferidoCanal)));
    }

    private static IResult Contexto(ActorActual actor)
    {
        if (actor.Tipo == TipoActor.Ninguno)
        {
            return ApiResults.NoAutorizado("sin_actor", "Envia el header X-Empleado-Id o X-Cliente-Id.");
        }

        return Results.Ok(new
        {
            tipo = actor.Tipo == TipoActor.Empleado ? "empleado" : "cliente",
            id = actor.Id,
            usuario = actor.NombreUsuario,
            nombre = actor.Nombre,
            estado = actor.Estado,
            roles = actor.Roles,
            permisos = actor.Permisos
        });
    }
}
