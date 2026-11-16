using BajoCero.Api.Common;
using BajoCero.Api.Seguridad;

namespace BajoCero.Api.Features.Auth;

/// <summary>Capa HTTP de autenticacion (RF04).</summary>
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
        AuthServicio servicio,
        CancellationToken ct)
        => (await servicio.LoginAsync(peticion, ct)).ARespuesta();

    private static IResult Contexto(ActorActual actor)
    {
        if (actor.Tipo == TipoActor.Ninguno)
        {
            return ApiResults.NoAutorizado("sin_actor", "Envia el header X-Empleado-Id o X-Cliente-Id.");
        }

        return Results.Ok(new ContextoResponse(
            actor.Tipo == TipoActor.Empleado ? "empleado" : "cliente",
            actor.Id,
            actor.NombreUsuario,
            actor.Nombre,
            actor.Estado,
            actor.Roles,
            actor.Permisos));
    }
}
