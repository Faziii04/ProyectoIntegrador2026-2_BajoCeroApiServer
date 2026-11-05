namespace BajoCero.Api.Common;

/// <summary>Metadatos de paginacion de una consulta.</summary>
public sealed record Paginacion(int Pagina, int Tamano, int Total)
{
    public int TotalPaginas => Tamano <= 0 ? 0 : (int)Math.Ceiling(Total / (double)Tamano);
}

/// <summary>Respuesta paginada generica.</summary>
public sealed record ResultadoPaginado<T>(IReadOnlyList<T> Items, Paginacion Paginacion);

public static class PaginacionHelper
{
    public const int TamanoPorDefecto = 20;
    public const int TamanoMaximo = 100;

    public static (int Pagina, int Tamano) Normalizar(int? pagina, int? tamano)
    {
        var paginaNormalizada = pagina is null or < 1 ? 1 : pagina.Value;
        var tamanoNormalizado = tamano is null or < 1
            ? TamanoPorDefecto
            : Math.Min(tamano.Value, TamanoMaximo);

        return (paginaNormalizada, tamanoNormalizado);
    }
}
