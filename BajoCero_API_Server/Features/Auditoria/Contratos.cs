namespace BajoCero.Api.Features.Auditoria;

// Contratos (DTO) del modulo de auditoria.

public sealed record AuditoriaResponse(
    long AuditoriaId,
    DateTime FechaHora,
    int? EmpleadoId,
    int? ClienteId,
    string Entidad,
    string RegistroId,
    string Operacion,
    string? ValorAnterior,
    string? ValorNuevo);

public sealed record FiltroAuditoria(
    string? Entidad,
    string? Operacion,
    int? EmpleadoId,
    int? ClienteId,
    DateOnly? Desde,
    DateOnly? Hasta,
    int? Pagina,
    int? Tamano);
