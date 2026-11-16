using BajoCero.Api.Common;
using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Auditoria;

/// <summary>Consulta del registro de auditoria (RF96). Solo lectura, sin dependencias de HTTP.</summary>
public sealed class AuditoriaServicio(BajoCeroDbContext db)
{
    public async Task<Resultado<ResultadoPaginado<AuditoriaResponse>>> ListarAsync(
        FiltroAuditoria filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.Auditorias.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Entidad))
        {
            var entidad = filtro.Entidad.Trim().ToLowerInvariant();
            consulta = consulta.Where(a => a.Entidad.ToLower() == entidad);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Operacion))
        {
            var operacion = filtro.Operacion.Trim().ToUpperInvariant();
            consulta = consulta.Where(a => a.Operacion.ToUpper() == operacion);
        }

        if (filtro.EmpleadoId is not null)
        {
            consulta = consulta.Where(a => a.EmpleadoId == filtro.EmpleadoId.Value);
        }

        if (filtro.ClienteId is not null)
        {
            consulta = consulta.Where(a => a.ClienteId == filtro.ClienteId.Value);
        }

        if (filtro.Desde is not null)
        {
            var desde = filtro.Desde.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            consulta = consulta.Where(a => a.FechaHora >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var hasta = filtro.Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            consulta = consulta.Where(a => a.FechaHora < hasta);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(a => a.FechaHora)
            .ThenByDescending(a => a.AuditoriaId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(a => new AuditoriaResponse(
                a.AuditoriaId,
                a.FechaHora,
                a.EmpleadoId,
                a.ClienteId,
                a.Entidad,
                a.RegistroId,
                a.Operacion,
                a.ValorAnterior,
                a.ValorNuevo))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<AuditoriaResponse>>.Ok(
            new ResultadoPaginado<AuditoriaResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<List<string>>> ListarEntidadesAsync(CancellationToken ct)
    {
        var entidades = await db.Auditorias
            .AsNoTracking()
            .Select(a => a.Entidad)
            .Distinct()
            .OrderBy(e => e)
            .ToListAsync(ct);

        return Resultado<List<string>>.Ok(entidades);
    }
}
