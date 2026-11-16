using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Busqueda;

/// <summary>Capa HTTP de la busqueda transversal (RF93).</summary>
public static class BusquedaEndpoints
{
    public static IEndpointRouteBuilder MapBusquedaEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/busqueda").WithTags("Busqueda (RF93)");

        grupo.MapGet("", BuscarAsync)
            .WithSummary("Busca clientes, productos, ventas y pedidos; respeta los permisos del usuario");

        return app;
    }

    private static async Task<IResult> BuscarAsync(
        string? texto,
        string? tipos,
        int? limite,
        ActorActual actor,
        BusquedaServicio servicio,
        CancellationToken ct)
    {
        if (actor.Tipo != TipoActor.Empleado)
        {
            return ApiResults.NoAutorizado("requiere_empleado",
                "Debes enviar el header X-Empleado-Id con un empleado activo.");
        }

        // Solo se ofrecen los tipos que el empleado puede consultar.
        var permitidos = new List<string>();

        if (actor.TienePermiso(Permisos.ClientesLeer))
        {
            permitidos.Add("clientes");
        }

        if (actor.TienePermiso(Permisos.ProductosLeer))
        {
            permitidos.Add("productos");
        }

        if (actor.TienePermiso(Permisos.VentasLeer))
        {
            permitidos.Add("ventas");
        }

        if (actor.TienePermiso(Permisos.ClientesHistorialLeer))
        {
            permitidos.Add("pedidos");
        }

        return (await servicio.BuscarAsync(permitidos, texto, tipos, limite, ct)).ARespuesta();
    }
}
