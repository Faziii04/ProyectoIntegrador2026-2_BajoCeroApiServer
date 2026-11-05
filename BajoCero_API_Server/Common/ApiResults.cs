namespace BajoCero.Api.Common;

/// <summary>Helpers para responder con ProblemDetails (RFC 9457) y un codigo estable.</summary>
public static class ApiResults
{
    public static IResult Validacion(IDictionary<string, string[]> errores)
        => Results.ValidationProblem(
            errores,
            title: "Datos invalidos",
            detail: "Revisa los campos marcados.",
            extensions: new Dictionary<string, object?> { ["code"] = "datos_invalidos" });

    public static IResult NoEncontrado(string detalle, string codigo = "no_encontrado")
        => Problema(StatusCodes.Status404NotFound, codigo, "Recurso no encontrado", detalle);

    public static IResult Conflicto(string codigo, string detalle, IDictionary<string, object?>? extra = null)
        => Problema(StatusCodes.Status409Conflict, codigo, "Conflicto con el estado actual", detalle, extra);

    public static IResult NoAutorizado(string codigo, string detalle)
        => Problema(StatusCodes.Status401Unauthorized, codigo, "No autorizado", detalle);

    public static IResult Prohibido(string codigo, string detalle)
        => Problema(StatusCodes.Status403Forbidden, codigo, "Acceso denegado", detalle);

    public static IResult Problema(int estado, string codigo, string titulo, string? detalle = null,
        IDictionary<string, object?>? extra = null)
    {
        var extensiones = new Dictionary<string, object?> { ["code"] = codigo };
        if (extra is not null)
        {
            foreach (var par in extra)
            {
                extensiones[par.Key] = par.Value;
            }
        }

        return Results.Problem(statusCode: estado, title: titulo, detail: detalle, extensions: extensiones);
    }
}
