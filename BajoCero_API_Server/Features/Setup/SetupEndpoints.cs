using BajoCero.Api.Common;

namespace BajoCero.Api.Features.Setup;

/// <summary>Capa HTTP de la configuracion inicial.</summary>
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

    private static async Task<IResult> EstadoAsync(SetupServicio servicio, CancellationToken ct)
        => (await servicio.EstadoAsync(ct)).ARespuesta();

    private static async Task<IResult> CrearAdministradorAsync(
        ConfiguracionInicialRequest peticion,
        SetupServicio servicio,
        CancellationToken ct)
        => (await servicio.CrearAdministradorAsync(peticion, ct)).ARespuesta();
}
