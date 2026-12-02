namespace BajoCero.Api.Features.Activos;

// Contratos (DTO) del modulo de activos retornables.

public sealed record TipoActivoRequest(string? Nombre, decimal? ValorReposicion, string? Estado);

public sealed record TipoActivoResponse(int TipoActivoId, string Nombre, decimal ValorReposicion, string Estado);

public sealed record CrearPrestamoRequest(
    int? ClienteId,
    int? TipoActivoId,
    int? Cantidad,
    DateOnly? FechaEntrega,
    DateOnly? PlazoDevolucion);

public sealed record RegistrarDevolucionRequest(int? Cantidad, string? EstadoActivo, int? EntregaId = null);

public sealed record RegistrarReposicionRequest(int? Cantidad, decimal? ImporteUnitario);

public sealed record CobrarCargoRequest(decimal? Importe, string? Medio);

public sealed record PrestamoResponse(
    int PrestamoId,
    int ClienteId,
    string Cliente,
    int TipoActivoId,
    string TipoActivo,
    int Cantidad,
    int Devuelto,
    int Cargado,
    int Pendiente,
    decimal ValorReposicion,
    DateOnly FechaEntrega,
    DateOnly? PlazoDevolucion,
    bool Vencido,
    string Estado,
    decimal TotalCargado,
    decimal TotalCobrado);

public sealed record DevolucionResponse(int DevolucionId, int Cantidad, DateTime Fecha, string EstadoActivo, int EmpleadoId);

public sealed record CargoResponse(
    int CargoId,
    int PrestamoId,
    int ClienteId,
    string Cliente,
    int Cantidad,
    decimal Importe,
    decimal Cobrado,
    decimal Saldo,
    DateOnly Fecha,
    string Estado);

public sealed record PrestamoDetalleResponse(
    PrestamoResponse Prestamo,
    IReadOnlyList<DevolucionResponse> Devoluciones,
    IReadOnlyList<CargoResponse> Cargos);

public sealed record FiltroPrestamos(int? ClienteId, string? Estado, bool? Vencidos, int? Pagina, int? Tamano);

public sealed record FiltroCargos(string? Estado, int? ClienteId, int? Pagina, int? Tamano);
