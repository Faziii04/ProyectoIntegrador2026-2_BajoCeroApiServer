using Microsoft.AspNetCore.Diagnostics;

namespace BajoCero.Api.Common;

/// <summary>Convierte cualquier excepcion no controlada en un ProblemDetails con codigo estable.</summary>
public sealed class ManejadorErroresGlobal(ILogger<ManejadorErroresGlobal> registro, IHostEnvironment entorno)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excepcion, CancellationToken ct)
    {
        if (excepcion is BadHttpRequestException solicitudInvalida)
        {
            contexto.Response.StatusCode = solicitudInvalida.StatusCode;
            await ApiResults.Problema(
                solicitudInvalida.StatusCode,
                "solicitud_invalida",
                "Solicitud invalida",
                solicitudInvalida.Message).ExecuteAsync(contexto);
            return true;
        }

        registro.LogError(excepcion, "Error no controlado en {Metodo} {Ruta}",
            contexto.Request.Method, contexto.Request.Path);

        var detalle = entorno.IsDevelopment()
            ? excepcion.GetBaseException().Message
            : "Ocurrio un error inesperado. Intenta de nuevo o contacta al administrador.";

        contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var resultado = ApiResults.Problema(
            StatusCodes.Status500InternalServerError,
            "error_interno",
            "Error interno del servidor",
            detalle);

        await resultado.ExecuteAsync(contexto);
        return true;
    }
}
