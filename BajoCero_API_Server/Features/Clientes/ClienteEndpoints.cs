using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Clientes;

/// <summary>Capa HTTP de registro y consulta de clientes (RF28).</summary>
public static class ClienteEndpoints
{
    public static IEndpointRouteBuilder MapClienteEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clientes").WithTags("Clientes (RF28)");

        grupo.MapPost("/autorregistro", AutorregistroAsync)
            .WithSummary("Autorregistro web de un cliente particular o empresa")
            .WithDescription(
                "Crea la cuenta de acceso y el cliente en una sola operacion. Impide identificadores de acceso duplicados " +
                "y valida la identificacion segun el tipo (CI para particular, NIT para empresa). " +
                "La cuenta queda activa de inmediato (demo sin verificacion por correo).");

        grupo.MapPost("", RegistroInternoAsync)
            .WithSummary("Registro interno de un cliente (permiso clientes.crear)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista clientes con busqueda y paginacion (permiso clientes.leer)");

        grupo.MapGet("/{clienteId:int}", ObtenerAsync)
            .WithSummary("Obtiene un cliente por id (permiso clientes.leer o el propio cliente)");

        return app;
    }

    private static async Task<IResult> AutorregistroAsync(
        RegistroClienteRequest peticion,
        ClienteServicio servicio,
        CancellationToken ct)
        => (await servicio.AutorregistroAsync(peticion, ct)).ARespuesta();

    private static async Task<IResult> RegistroInternoAsync(
        RegistroClienteRequest peticion,
        ActorActual actor,
        ClienteServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesCrear) is { } denegado)
        {
            return denegado;
        }

        return (await servicio.RegistroInternoAsync(actor.Id, peticion, ct)).ARespuesta();
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? estado,
        string? tipo,
        int? pagina,
        int? tamano,
        ActorActual actor,
        ClienteServicio servicio,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesLeer) is { } denegado)
        {
            return denegado;
        }

        var filtro = new FiltroClientes(texto, estado, tipo, pagina, tamano);
        return (await servicio.ListarAsync(filtro, ct)).ARespuesta();
    }

    private static async Task<IResult> ObtenerAsync(
        int clienteId,
        ActorActual actor,
        ClienteServicio servicio,
        CancellationToken ct)
    {
        var esPropio = actor.EsCliente && actor.Id == clienteId;

        if (!esPropio)
        {
            if (!actor.EsEmpleado)
            {
                return ApiResults.Prohibido("acceso_restringido", "Solo puedes consultar tu propia informacion.");
            }

            if (!actor.TienePermiso(Permisos.ClientesLeer))
            {
                return ApiResults.Prohibido("permiso_insuficiente", $"Falta el permiso '{Permisos.ClientesLeer}'.");
            }
        }

        return (await servicio.ObtenerAsync(clienteId, ct)).ARespuesta();
    }
}
