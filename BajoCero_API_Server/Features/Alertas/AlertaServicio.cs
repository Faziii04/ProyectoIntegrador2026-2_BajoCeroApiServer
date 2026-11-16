using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Alertas;

/// <summary>
/// Casos de uso de alertas (RF21, RF22, RF24, RF25, RF91). Sin dependencias de HTTP.
/// </summary>
public sealed class AlertaServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<AlertaResponse>>> ListarAsync(
        FiltroAlertas filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.Alertas.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Tipo))
        {
            var tipo = filtro.Tipo.Trim().ToLowerInvariant();
            consulta = consulta.Where(a => a.Tipo == tipo);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(a => a.Estado == estado);
        }

        var total = await consulta.CountAsync(ct);

        var filas = await consulta
            .OrderByDescending(a => a.FechaGeneracion)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        var referencias = await ResolverReferenciasAsync(filas, ct);

        var items = filas.Select(a => new AlertaResponse(
            a.AlertaId,
            a.Tipo,
            a.ReferenciaTabla,
            a.ReferenciaId,
            referencias.GetValueOrDefault((a.ReferenciaTabla, a.ReferenciaId)),
            a.FechaGeneracion,
            a.Estado,
            a.EmpleadoAtiendeId,
            a.FechaAtencion,
            a.Observacion)).ToList();

        return Resultado<ResultadoPaginado<AlertaResponse>>.Ok(
            new ResultadoPaginado<AlertaResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    /// <summary>Recalcula minimos y vencimientos. Solo crea alertas que no existan como activas.</summary>
    public async Task<Resultado<GeneracionAlertasResponse>> GenerarAsync(CancellationToken ct)
    {
        var hoy = Reloj.Hoy;
        var ahora = Reloj.Ahora;

        var activas = await db.Alertas
            .Where(a => a.Estado == "activa")
            .Select(a => new { a.Tipo, a.ReferenciaTabla, a.ReferenciaId })
            .ToListAsync(ct);

        var existentes = activas
            .Select(a => (a.Tipo, a.ReferenciaTabla, a.ReferenciaId))
            .ToHashSet();

        var nuevas = new List<Alerta>();
        var productosBajoMinimo = 0;
        var insumosBajoMinimo = 0;
        var proximos = 0;
        var vencidos = 0;

        var productos = await db.Productos
            .AsNoTracking()
            .Where(p => p.Estado == "activo")
            .Select(p => new
            {
                p.ProductoId,
                p.Nombre,
                p.NivelMinimo,
                Disponible = db.StocksLote
                    .Where(s => s.Formato.ProductoId == p.ProductoId
                                && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
                    .Sum(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)) ?? 0
            })
            .ToListAsync(ct);

        foreach (var producto in productos.Where(p => p.Disponible <= p.NivelMinimo))
        {
            productosBajoMinimo++;

            if (existentes.Contains(("producto", "producto", (long)producto.ProductoId)))
            {
                continue;
            }

            nuevas.Add(new Alerta
            {
                Tipo = "producto",
                ReferenciaTabla = "producto",
                ReferenciaId = producto.ProductoId,
                FechaGeneracion = ahora,
                Estado = "activa",
                Observacion = $"'{producto.Nombre}' tiene {producto.Disponible} unidades disponibles " +
                              $"y el minimo es {producto.NivelMinimo}."
            });
        }

        var insumos = await db.Insumos
            .AsNoTracking()
            .Where(i => i.Estado == "activo")
            .Select(i => new
            {
                i.InsumoId,
                i.Nombre,
                i.UnidadMedida,
                i.NivelMinimo,
                Disponible = i.Existencias.Sum(e => (decimal?)e.CantidadActual) ?? 0m
            })
            .ToListAsync(ct);

        foreach (var insumo in insumos.Where(i => i.Disponible <= i.NivelMinimo))
        {
            insumosBajoMinimo++;

            if (existentes.Contains(("insumo", "insumo", (long)insumo.InsumoId)))
            {
                continue;
            }

            nuevas.Add(new Alerta
            {
                Tipo = "insumo",
                ReferenciaTabla = "insumo",
                ReferenciaId = insumo.InsumoId,
                FechaGeneracion = ahora,
                Estado = "activa",
                Observacion = $"'{insumo.Nombre}' tiene {insumo.Disponible:0.####} {insumo.UnidadMedida} " +
                              $"y el minimo es {insumo.NivelMinimo:0.####}."
            });
        }

        var lotes = await db.Lotes
            .AsNoTracking()
            .Where(l => l.FechaVencimiento != null)
            .Select(l => new
            {
                l.LoteId,
                l.CodigoLote,
                l.FechaVencimiento,
                Plazo = l.Orden.Producto.PlazoAlertaVencimiento ?? 0,
                Producto = l.Orden.Producto.Nombre
            })
            .ToListAsync(ct);

        foreach (var lote in lotes)
        {
            var vencido = lote.FechaVencimiento < hoy;
            var proximo = !vencido && lote.FechaVencimiento <= hoy.AddDays(lote.Plazo);

            if (!vencido && !proximo)
            {
                continue;
            }

            if (vencido)
            {
                vencidos++;
            }
            else
            {
                proximos++;
            }

            if (existentes.Contains(("vencimiento", "lote", (long)lote.LoteId)))
            {
                continue;
            }

            nuevas.Add(new Alerta
            {
                Tipo = "vencimiento",
                ReferenciaTabla = "lote",
                ReferenciaId = lote.LoteId,
                FechaGeneracion = ahora,
                Estado = "activa",
                Observacion = vencido
                    ? $"El lote {lote.CodigoLote} de '{lote.Producto}' vencio el {lote.FechaVencimiento:yyyy-MM-dd}."
                    : $"El lote {lote.CodigoLote} de '{lote.Producto}' vence el {lote.FechaVencimiento:yyyy-MM-dd}."
            });
        }

        if (nuevas.Count > 0)
        {
            db.Alertas.AddRange(nuevas);
            await db.SaveChangesAsync(ct);
        }

        return Resultado<GeneracionAlertasResponse>.Ok(new GeneracionAlertasResponse(
            productosBajoMinimo,
            insumosBajoMinimo,
            proximos,
            vencidos,
            nuevas.Count));
    }

    public async Task<Resultado<AlertaResponse>> AtenderAsync(
        int empleadoId,
        long alertaId,
        AtenderAlertaRequest peticion,
        CancellationToken ct)
    {
        var alerta = await db.Alertas.FirstOrDefaultAsync(a => a.AlertaId == alertaId, ct);
        if (alerta is null)
        {
            return Resultado<AlertaResponse>.NoEncontrado($"No existe la alerta {alertaId}.");
        }

        if (alerta.Estado != "activa")
        {
            return Resultado<AlertaResponse>.Conflicto("alerta_atendida", "La alerta ya fue atendida.");
        }

        var validador = new Validador();
        validador.Requerido("observacion", peticion.Observacion, 500);

        if (validador.HayErrores)
        {
            return Resultado<AlertaResponse>.Invalido(validador.Errores);
        }

        var anterior = new { alerta.Estado, alerta.EmpleadoAtiendeId, alerta.FechaAtencion, alerta.Observacion };

        alerta.Estado = "atendida";
        alerta.EmpleadoAtiendeId = empleadoId;
        alerta.FechaAtencion = Reloj.Ahora;
        alerta.Observacion = peticion.Observacion!.Trim();

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "alerta",
            alerta.AlertaId.ToString(),
            "UPDATE",
            anterior,
            new { alerta.Estado, alerta.EmpleadoAtiendeId, alerta.FechaAtencion, alerta.Observacion },
            empleadoId,
            null,
            ct);

        return Resultado<AlertaResponse>.Ok(new AlertaResponse(
            alerta.AlertaId,
            alerta.Tipo,
            alerta.ReferenciaTabla,
            alerta.ReferenciaId,
            null,
            alerta.FechaGeneracion,
            alerta.Estado,
            alerta.EmpleadoAtiendeId,
            alerta.FechaAtencion,
            alerta.Observacion));
    }

    private async Task<Dictionary<(string, long), string>> ResolverReferenciasAsync(
        List<Alerta> alertas,
        CancellationToken ct)
    {
        var resultado = new Dictionary<(string, long), string>();

        var productoIds = alertas
            .Where(a => a.ReferenciaTabla == "producto")
            .Select(a => (int)a.ReferenciaId)
            .Distinct()
            .ToList();

        foreach (var producto in await db.Productos
                     .Where(p => productoIds.Contains(p.ProductoId))
                     .Select(p => new { p.ProductoId, p.Nombre })
                     .ToListAsync(ct))
        {
            resultado[("producto", producto.ProductoId)] = producto.Nombre;
        }

        var insumoIds = alertas
            .Where(a => a.ReferenciaTabla == "insumo")
            .Select(a => (int)a.ReferenciaId)
            .Distinct()
            .ToList();

        foreach (var insumo in await db.Insumos
                     .Where(i => insumoIds.Contains(i.InsumoId))
                     .Select(i => new { i.InsumoId, i.Nombre })
                     .ToListAsync(ct))
        {
            resultado[("insumo", insumo.InsumoId)] = insumo.Nombre;
        }

        var loteIds = alertas
            .Where(a => a.ReferenciaTabla == "lote")
            .Select(a => (int)a.ReferenciaId)
            .Distinct()
            .ToList();

        foreach (var lote in await db.Lotes
                     .Where(l => loteIds.Contains(l.LoteId))
                     .Select(l => new { l.LoteId, l.CodigoLote })
                     .ToListAsync(ct))
        {
            resultado[("lote", lote.LoteId)] = lote.CodigoLote;
        }

        return resultado;
    }
}
