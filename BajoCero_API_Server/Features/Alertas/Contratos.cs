namespace BajoCero.Api.Features.Alertas;

// Contratos (DTO) del modulo de alertas.

public sealed record AlertaResponse(
    long AlertaId,
    string Tipo,
    string ReferenciaTabla,
    long ReferenciaId,
    string? Referencia,
    DateTime FechaGeneracion,
    string Estado,
    int? EmpleadoAtiendeId,
    DateTime? FechaAtencion,
    string? Observacion);

public sealed record AtenderAlertaRequest(string? Observacion);

public sealed record GeneracionAlertasResponse(
    int ProductosBajoMinimo,
    int InsumosBajoMinimo,
    int LotesProximosAVencer,
    int LotesVencidos,
    int TotalCreadas);

public sealed record FiltroAlertas(string? Tipo, string? Estado, int? Pagina, int? Tamano);
