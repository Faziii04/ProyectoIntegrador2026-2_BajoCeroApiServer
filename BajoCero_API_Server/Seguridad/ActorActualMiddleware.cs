using BajoCero.Api.Common;
using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Seguridad;

/// <summary>
/// Resuelve el actor de la peticion desde los headers X-Empleado-Id / X-Cliente-Id
/// y valida en cada request que la cuenta siga activa. Si no vienen headers, el
/// request continua como anonimo y cada endpoint decide si lo exige.
/// </summary>
public sealed class ActorActualMiddleware(RequestDelegate siguiente)
{
    public const string HeaderEmpleado = "X-Empleado-Id";
    public const string HeaderCliente = "X-Cliente-Id";

    public async Task InvokeAsync(HttpContext contexto, ActorActual actor, BajoCeroDbContext db)
    {
        var empleadoCrudo = contexto.Request.Headers[HeaderEmpleado].ToString();
        var clienteCrudo = contexto.Request.Headers[HeaderCliente].ToString();

        var hayEmpleado = !string.IsNullOrWhiteSpace(empleadoCrudo);
        var hayCliente = !string.IsNullOrWhiteSpace(clienteCrudo);

        if (hayEmpleado && hayCliente)
        {
            await EscribirAsync(contexto, ApiResults.Problema(
                StatusCodes.Status400BadRequest,
                "actor_ambiguo",
                "Identificacion de actor ambigua",
                "Envia solo uno de los headers X-Empleado-Id o X-Cliente-Id."));
            return;
        }

        if (hayEmpleado)
        {
            if (!int.TryParse(empleadoCrudo, out var empleadoId) || empleadoId <= 0)
            {
                await EscribirAsync(contexto, ApiResults.Validacion(new Dictionary<string, string[]>
                {
                    [HeaderEmpleado] = ["Debe ser un identificador numerico positivo."]
                }));
                return;
            }

            var error = await CargarEmpleadoAsync(db, actor, empleadoId, contexto.RequestAborted);
            if (error is not null)
            {
                await EscribirAsync(contexto, error);
                return;
            }
        }
        else if (hayCliente)
        {
            if (!int.TryParse(clienteCrudo, out var clienteId) || clienteId <= 0)
            {
                await EscribirAsync(contexto, ApiResults.Validacion(new Dictionary<string, string[]>
                {
                    [HeaderCliente] = ["Debe ser un identificador numerico positivo."]
                }));
                return;
            }

            var error = await CargarClienteAsync(db, actor, clienteId, contexto.RequestAborted);
            if (error is not null)
            {
                await EscribirAsync(contexto, error);
                return;
            }
        }

        await siguiente(contexto);
    }

    private static async Task<IResult?> CargarEmpleadoAsync(BajoCeroDbContext db, ActorActual actor, int empleadoId, CancellationToken ct)
    {
        var empleado = await db.Empleados
            .AsNoTracking()
            .Include(e => e.Cuenta)
            .FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId, ct);

        if (empleado is null)
        {
            return ApiResults.NoAutorizado("actor_no_valido", $"No existe un empleado con id {empleadoId}.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Cuenta.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "La cuenta de acceso del empleado no esta activa.");
        }

        if (!ConsultasSeguridad.EstaActivo(empleado.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "El empleado no esta activo.");
        }

        var (roles, permisos) = await ConsultasSeguridad.CargarRolesYPermisosAsync(db, empleadoId, ct);

        actor.EstablecerEmpleado(
            empleado.EmpleadoId,
            empleado.Cuenta.NombreUsuario,
            $"{empleado.Nombres} {empleado.Apellidos}".Trim(),
            empleado.Cuenta.Estado,
            roles,
            permisos);

        return null;
    }

    private static async Task<IResult?> CargarClienteAsync(BajoCeroDbContext db, ActorActual actor, int clienteId, CancellationToken ct)
    {
        var cliente = await db.Clientes
            .AsNoTracking()
            .Include(c => c.Cuenta)
            .FirstOrDefaultAsync(c => c.ClienteId == clienteId, ct);

        if (cliente is null)
        {
            return ApiResults.NoAutorizado("actor_no_valido", $"No existe un cliente con id {clienteId}.");
        }

        if (cliente.Cuenta is null)
        {
            return ApiResults.Prohibido("cuenta_inactiva", "El cliente no tiene una cuenta de acceso asociada.");
        }

        if (!ConsultasSeguridad.EstaActivo(cliente.Cuenta.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "La cuenta de acceso del cliente no esta activa.");
        }

        if (!ConsultasSeguridad.EstaActivo(cliente.Estado))
        {
            return ApiResults.Prohibido("cuenta_inactiva", "El cliente no esta activo.");
        }

        actor.EstablecerCliente(cliente.ClienteId, cliente.Cuenta.NombreUsuario, cliente.RazonSocial, cliente.Cuenta.Estado);
        return null;
    }

    private static async Task EscribirAsync(HttpContext contexto, IResult resultado)
        => await resultado.ExecuteAsync(contexto);
}
