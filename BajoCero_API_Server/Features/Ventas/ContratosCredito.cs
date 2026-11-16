namespace BajoCero.Api.Features.Ventas;

// Contratos (DTO) del modulo de credito y saldos.

public sealed record ActualizarCreditoRequest(string? Estado, decimal? Limite, int? PlazoDias, string? Condiciones);

public sealed record CreditoResponse(
    int? CreditoId,
    int ClienteId,
    string Estado,
    decimal? Limite,
    int? PlazoDias,
    string? Condiciones,
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    int? EmpleadoAutorizaId);

public sealed record SaldoVentaResponse(
    int VentaId,
    DateTime Fecha,
    decimal Total,
    decimal Pagado,
    decimal Saldo,
    DateOnly? FechaVencimientoPago,
    string Estado,
    string EstadoPago);

public sealed record SaldosClienteResponse(
    int ClienteId,
    string Cliente,
    bool TieneCreditoVigente,
    decimal? LimiteCredito,
    decimal DeudaTotal,
    decimal DeudaVentasConfirmadas,
    decimal PendientePedidosNoEntregados,
    IReadOnlyList<SaldoVentaResponse> Ventas);
