namespace BajoCero.Api.Common;

/// <summary>Desenlace de un caso de uso, independiente de HTTP.</summary>
public enum EstadoResultado
{
    Ok = 0,
    Creado = 1,
    NoEncontrado = 2,
    Conflicto = 3,
    Validacion = 4,
    Prohibido = 5,
    NoAutorizado = 6,
    NoDisponible = 7,
    Fallo = 8
}

/// <summary>
/// Resultado de un caso de uso (patron Result). Permite que la logica de negocio
/// viva en un servicio sin depender de <see cref="IResult"/> ni del contexto HTTP:
/// el endpoint decide como traducirlo a una respuesta.
/// </summary>
public sealed record Resultado<T>(
    EstadoResultado Estado,
    T? Valor = default,
    string? Codigo = null,
    string? Detalle = null,
    IDictionary<string, string[]>? Errores = null,
    IDictionary<string, object?>? Extra = null,
    string? Ubicacion = null)
{
    public static Resultado<T> Ok(T valor) => new(EstadoResultado.Ok, valor);

    public static Resultado<T> Creado(T valor, string ubicacion)
        => new(EstadoResultado.Creado, valor, Ubicacion: ubicacion);

    public static Resultado<T> NoEncontrado(string detalle, string codigo = "no_encontrado")
        => new(EstadoResultado.NoEncontrado, Codigo: codigo, Detalle: detalle);

    public static Resultado<T> Conflicto(
        string codigo,
        string detalle,
        IDictionary<string, object?>? extra = null)
        => new(EstadoResultado.Conflicto, Codigo: codigo, Detalle: detalle, Extra: extra);

    public static Resultado<T> Invalido(IDictionary<string, string[]> errores)
        => new(EstadoResultado.Validacion, Errores: errores);

    public static Resultado<T> Prohibido(string codigo, string detalle)
        => new(EstadoResultado.Prohibido, Codigo: codigo, Detalle: detalle);

    public static Resultado<T> NoAutorizado(string codigo, string detalle)
        => new(EstadoResultado.NoAutorizado, Codigo: codigo, Detalle: detalle);

    /// <summary>Servicio temporalmente no disponible (503).</summary>
    public static Resultado<T> NoDisponible(string codigo, string detalle)
        => new(EstadoResultado.NoDisponible, Codigo: codigo, Detalle: detalle);

    /// <summary>Error interno no controlado (500).</summary>
    public static Resultado<T> Fallo(string codigo, string detalle)
        => new(EstadoResultado.Fallo, Codigo: codigo, Detalle: detalle);
}

/// <summary>Traduce un <see cref="Resultado{T}"/> al contrato HTTP de la API.</summary>
public static class ResultadoExtensions
{
    public static IResult ARespuesta<T>(this Resultado<T> resultado) => resultado.Estado switch
    {
        EstadoResultado.Ok => Results.Ok(resultado.Valor),
        EstadoResultado.Creado => Results.Created(resultado.Ubicacion!, resultado.Valor),
        EstadoResultado.NoEncontrado => ApiResults.NoEncontrado(
            resultado.Detalle!, resultado.Codigo ?? "no_encontrado"),
        EstadoResultado.Conflicto => ApiResults.Conflicto(
            resultado.Codigo!, resultado.Detalle!, resultado.Extra),
        EstadoResultado.Validacion => ApiResults.Validacion(resultado.Errores!),
        EstadoResultado.Prohibido => ApiResults.Prohibido(resultado.Codigo!, resultado.Detalle!),
        EstadoResultado.NoAutorizado => ApiResults.NoAutorizado(resultado.Codigo!, resultado.Detalle!),
        EstadoResultado.NoDisponible => ApiResults.Problema(
            StatusCodes.Status503ServiceUnavailable,
            resultado.Codigo!,
            "Servicio no disponible",
            resultado.Detalle),
        EstadoResultado.Fallo => ApiResults.Problema(
            StatusCodes.Status500InternalServerError,
            resultado.Codigo!,
            "Error interno",
            resultado.Detalle),
        _ => ApiResults.Problema(500, "error_interno", "Error interno")
    };
}
