using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Clientes;

/// <summary>Capa HTTP de actualizacion de clientes (RF29).</summary>
public static class ClienteActualizacionEndpoints
{
    public static IEndpointRouteBuilder MapClienteActualizacionEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clientes").WithTags("Clientes (RF29)");

        grupo.MapPut("/{clienteId:int}", ActualizarAsync)
            .WithSummary("Actualiza los datos del cliente (permiso clientes.actualizar)");

        grupo.MapGet("/{clienteId:int}/direcciones", ListarDireccionesAsync)
            .WithSummary("Direcciones de entrega guardadas del cliente (permiso clientes.leer)");

        grupo.MapPost("/{clienteId:int}/direcciones", CrearDireccionAsync)
            .WithSummary("Registra una direccion de entrega (permiso clientes.actualizar)");

        grupo.MapPut("/{clienteId:int}/direcciones/{direccionId:int}", ActualizarDireccionAsync)
            .WithSummary("Actualiza una direccion de entrega (permiso clientes.actualizar)");

        return app;
    }

    private static async Task<IResult> ActualizarAsync(
        int clienteId,
        ActualizarClienteRequest peticion,
        ActorActual actor,
        ClienteActualizacionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarAsync(actor.Id, clienteId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarDireccionesAsync(
        int clienteId,
        ActorActual actor,
        ClienteActualizacionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesLeer) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ListarDireccionesAsync(clienteId, ct)).ARespuesta();
    }

    private static async Task<IResult> CrearDireccionAsync(
        int clienteId,
        DireccionRequest peticion,
        ActorActual actor,
        ClienteActualizacionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.CrearDireccionAsync(actor.Id, clienteId, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ActualizarDireccionAsync(
        int clienteId,
        int direccionId,
        DireccionRequest peticion,
        ActorActual actor,
        ClienteActualizacionServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesActualizar) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.ActualizarDireccionAsync(actor.Id, clienteId, direccionId, peticion, ct)).ARespuesta();
    }
}
