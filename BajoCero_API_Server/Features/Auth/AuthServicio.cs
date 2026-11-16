using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Auth;

/// <summary>Inicio de sesion de clientes y empleados (RF04). Sin dependencias de HTTP.</summary>
public sealed class AuthServicio(BajoCeroDbContext db, GeneradorHash generador)
{
    public async Task<Resultado<LoginResponse>> LoginAsync(LoginRequest peticion, CancellationToken ct)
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
            return Resultado<LoginResponse>.Invalido(validador.Errores);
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
            return Resultado<LoginResponse>.NoAutorizado("credenciales_invalidas",
                "Usuario o contrasena incorrectos.");
        }

        if (empleado is not null && cliente is not null)
        {
            return Resultado<LoginResponse>.Conflicto("usuario_ambiguo",
                "El identificador existe como cliente y como empleado. Envia 'tipo' en la peticion.");
        }

        return empleado is not null
            ? await LoginEmpleadoAsync(empleado, contrasena, ct)
            : await LoginClienteAsync(cliente!, contrasena, ct);
    }

    private async Task<Resultado<LoginResponse>> LoginEmpleadoAsync(
        Data.Entities.Empleado empleado,
        string contrasena,
        CancellationToken ct)
    {
        if (!generador.Verificar(contrasena, empleado.Cuenta.ContrasenaHash))
        {
            return Resultado<LoginResponse>.NoAutorizado("credenciales_invalidas",
                "Usuario o contrasena incorrectos.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Cuenta.Estado))
        {
            return Resultado<LoginResponse>.Prohibido("cuenta_inactiva",
                "La cuenta del empleado no esta activa.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Estado))
        {
            return Resultado<LoginResponse>.Prohibido("cuenta_inactiva", "El empleado no esta activo.");
        }

        var (roles, permisos) = await ConsultasSeguridad.CargarRolesYPermisosAsync(db, empleado.EmpleadoId, ct);

        empleado.Cuenta.UltimoAcceso = Reloj.Ahora;
        await db.SaveChangesAsync(ct);

        return Resultado<LoginResponse>.Ok(new LoginResponse(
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

    private async Task<Resultado<LoginResponse>> LoginClienteAsync(
        Data.Entities.Cliente cliente,
        string contrasena,
        CancellationToken ct)
    {
        var cuenta = cliente.Cuenta!;

        if (!generador.Verificar(contrasena, cuenta.ContrasenaHash))
        {
            return Resultado<LoginResponse>.NoAutorizado("credenciales_invalidas",
                "Usuario o contrasena incorrectos.");
        }

        if (!ConsultasSeguridad.EstaActivo(cuenta.Estado))
        {
            return Resultado<LoginResponse>.Prohibido("cuenta_inactiva",
                string.Equals(cuenta.Estado, "pendiente_activacion", StringComparison.OrdinalIgnoreCase)
                    ? "La cuenta esta pendiente de activacion."
                    : "La cuenta del cliente no esta activa.");
        }

        if (!ConsultasSeguridad.EstaActivo(cliente.Estado))
        {
            return Resultado<LoginResponse>.Prohibido("cuenta_inactiva", "El cliente no esta activo.");
        }

        cuenta.UltimoAcceso = Reloj.Ahora;
        await db.SaveChangesAsync(ct);

        return Resultado<LoginResponse>.Ok(new LoginResponse(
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
}
