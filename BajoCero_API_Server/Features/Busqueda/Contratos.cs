namespace BajoCero.Api.Features.Busqueda;

// Contratos (DTO) de la busqueda transversal.

public sealed record ResultadoBusquedaResponse(string Tipo, int Id, string Titulo, string? Detalle);

public sealed record BusquedaResponse(
    string Texto,
    IReadOnlyList<string> Tipos,
    int Total,
    IReadOnlyList<ResultadoBusquedaResponse> Resultados);
