using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Inventario;

/// <summary>
/// Casos de uso de inventario (RF23 a RF27, RF103, RF104). Sin dependencias de HTTP.
/// </summary>
public sealed class InventarioServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<ExistenciaProductoResponse>>> ListarExistenciasAsync(
        FiltroExistencias filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);
        var hoy = Reloj.Hoy;

        var consulta = db.StocksLote.AsNoTracking();

        if (filtro.ProductoId is not null)
        {
            consulta = consulta.Where(s => s.Formato.ProductoId == filtro.ProductoId.Value);
        }

        if (filtro.LoteId is not null)
        {
            consulta = consulta.Where(s => s.LoteId == filtro.LoteId.Value);
        }

        if (filtro.FormatoId is not null)
        {
            consulta = consulta.Where(s => s.FormatoId == filtro.FormatoId.Value);
        }

        if (filtro.AlmacenamientoId is not null)
        {
            consulta = consulta.Where(s => s.AlmacenamientoId == filtro.AlmacenamientoId.Value);
        }

        if (filtro.SoloDisponibles is true)
        {
            consulta = consulta.Where(s => s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta > 0);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderBy(s => s.Formato.Producto.Nombre)
            .ThenBy(s => s.Formato.Nombre)
            .ThenBy(s => s.Lote.FechaVencimiento)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(s => new ExistenciaProductoResponse(
                s.LoteId,
                s.Lote.CodigoLote,
                s.Lote.FechaVencimiento,
                s.FormatoId,
                s.Formato.Nombre,
                s.Formato.ProductoId,
                s.Formato.Producto.Nombre,
                s.AlmacenamientoId,
                s.Almacenamiento.Nombre,
                s.CantidadFisica,
                s.CantidadReservada,
                s.CantidadNoApta,
                s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta,
                s.Lote.FechaVencimiento != null && s.Lote.FechaVencimiento < hoy))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<ExistenciaProductoResponse>>.Ok(
            new ResultadoPaginado<ExistenciaProductoResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<ResultadoPaginado<LoteInventarioResponse>>> ListarLotesAsync(
        FiltroLotes filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);
        var hoy = Reloj.Hoy;

        var consulta = db.Lotes.AsNoTracking();

        if (filtro.ProductoId is not null)
        {
            consulta = consulta.Where(l => l.Orden.ProductoId == filtro.ProductoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(l => l.Estado == estado);
        }

        if (filtro.Vencidos is true)
        {
            consulta = consulta.Where(l => l.FechaVencimiento != null && l.FechaVencimiento < hoy);
        }

        if (filtro.ProximosAVencer is true)
        {
            consulta = consulta.Where(l =>
                l.FechaVencimiento != null
                && l.FechaVencimiento >= hoy
                && l.FechaVencimiento <= hoy.AddDays(l.Orden.Producto.PlazoAlertaVencimiento ?? 0));
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderBy(l => l.FechaVencimiento)
            .ThenBy(l => l.CodigoLote)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(l => new LoteInventarioResponse(
                l.LoteId,
                l.CodigoLote,
                l.Orden.ProductoId,
                l.Orden.Producto.Nombre,
                l.FechaElaboracion,
                l.FechaVencimiento,
                l.CantidadAprobada,
                l.CantidadRechazada,
                l.Estado,
                l.Existencias.Sum(e => e.CantidadFisica - e.CantidadReservada - e.CantidadNoApta),
                l.Existencias.Sum(e => e.CantidadReservada),
                l.Existencias.Sum(e => e.CantidadNoApta),
                l.FechaVencimiento != null && l.FechaVencimiento < hoy,
                l.FechaVencimiento != null
                && l.FechaVencimiento >= hoy
                && l.FechaVencimiento <= hoy.AddDays(l.Orden.Producto.PlazoAlertaVencimiento ?? 0)))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<LoteInventarioResponse>>.Ok(
            new ResultadoPaginado<LoteInventarioResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<ResultadoPaginado<MovimientoResponse>>> ListarMovimientosAsync(
        FiltroMovimientos filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.MovimientosInventario.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Tipo))
        {
            var tipo = filtro.Tipo.Trim().ToLowerInvariant();
            consulta = consulta.Where(m => m.Tipo == tipo);
        }

        if (filtro.InsumoId is not null)
        {
            consulta = consulta.Where(m => m.InsumoId == filtro.InsumoId.Value);
        }

        if (filtro.ProductoId is not null)
        {
            consulta = consulta.Where(m => m.FormatoId != null
                                           && db.FormatosPaquete.Any(f =>
                                               f.FormatoId == m.FormatoId && f.ProductoId == filtro.ProductoId.Value));
        }

        if (filtro.Desde is not null)
        {
            var desde = filtro.Desde.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            consulta = consulta.Where(m => m.FechaHora >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var hasta = filtro.Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            consulta = consulta.Where(m => m.FechaHora < hasta);
        }

        var total = await consulta.CountAsync(ct);

        var filas = await consulta
            .OrderByDescending(m => m.FechaHora)
            .ThenByDescending(m => m.MovimientoId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        var insumoIds = filas.Where(m => m.InsumoId != null).Select(m => m.InsumoId!.Value).Distinct().ToList();
        var formatoIds = filas.Where(m => m.FormatoId != null).Select(m => m.FormatoId!.Value).Distinct().ToList();
        var almacenIds = filas
            .SelectMany(m => new[] { m.AlmacenamientoOrigenId, m.AlmacenamientoDestinoId })
            .Where(id => id != null)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var insumos = await db.Insumos
            .Where(i => insumoIds.Contains(i.InsumoId))
            .ToDictionaryAsync(i => i.InsumoId, i => i.Nombre, ct);

        var formatos = await db.FormatosPaquete
            .Where(f => formatoIds.Contains(f.FormatoId))
            .Select(f => new { f.FormatoId, Producto = f.Producto.Nombre })
            .ToDictionaryAsync(f => f.FormatoId, f => f.Producto, ct);

        var almacenes = await db.Almacenamientos
            .Where(a => almacenIds.Contains(a.AlmacenamientoId))
            .ToDictionaryAsync(a => a.AlmacenamientoId, a => a.Nombre, ct);

        var items = filas.Select(m => new MovimientoResponse(
            m.MovimientoId,
            m.Tipo,
            m.FechaHora,
            m.InsumoId,
            m.InsumoId is null ? null : insumos.GetValueOrDefault(m.InsumoId.Value),
            m.LoteId,
            m.FormatoId,
            m.FormatoId is null ? null : formatos.GetValueOrDefault(m.FormatoId.Value),
            m.AlmacenamientoOrigenId,
            m.AlmacenamientoOrigenId is null ? null : almacenes.GetValueOrDefault(m.AlmacenamientoOrigenId.Value),
            m.AlmacenamientoDestinoId,
            m.AlmacenamientoDestinoId is null ? null : almacenes.GetValueOrDefault(m.AlmacenamientoDestinoId.Value),
            m.Cantidad,
            m.Motivo,
            m.EmpleadoId,
            m.OperacionOrigen,
            m.OperacionOrigenId)).ToList();

        return Resultado<ResultadoPaginado<MovimientoResponse>>.Ok(
            new ResultadoPaginado<MovimientoResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<SeleccionResponse>> SeleccionarLotesAsync(
        int formatoId,
        int cantidad,
        int? almacenamientoId,
        CancellationToken ct)
    {
        if (cantidad <= 0)
        {
            return Resultado<SeleccionResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["cantidad"] = ["Debe ser mayor que cero."]
            });
        }

        var formato = await db.FormatosPaquete.AsNoTracking().FirstOrDefaultAsync(f => f.FormatoId == formatoId, ct);

        if (formato is null)
        {
            return Resultado<SeleccionResponse>.NoEncontrado($"No existe el formato {formatoId}.");
        }

        var hoy = Reloj.Hoy;

        var existencias = await db.StocksLote
            .AsNoTracking()
            .Include(s => s.Lote)
            .Where(s => s.FormatoId == formatoId
                        && (almacenamientoId == null || s.AlmacenamientoId == almacenamientoId.Value)
                        && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
            .Where(s => s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta > 0)
            .OrderBy(s => s.Lote.FechaVencimiento)
            .ThenBy(s => s.Lote.FechaElaboracion)
            .ToListAsync(ct);

        var restante = cantidad;
        var seleccion = new List<SeleccionLoteResponse>();

        foreach (var existencia in existencias)
        {
            var disponible = existencia.CantidadFisica - existencia.CantidadReservada - existencia.CantidadNoApta;
            var asignar = Math.Min(disponible, restante);

            seleccion.Add(new SeleccionLoteResponse(
                existencia.LoteId,
                existencia.Lote.CodigoLote,
                existencia.Lote.FechaVencimiento,
                disponible,
                asignar));

            restante -= asignar;

            if (restante <= 0)
            {
                break;
            }
        }

        var producto = await db.Productos.AsNoTracking().FirstAsync(p => p.ProductoId == formato.ProductoId, ct);

        return Resultado<SeleccionResponse>.Ok(new SeleccionResponse(
            formato.FormatoId,
            formato.Nombre,
            formato.ProductoId,
            producto.Nombre,
            cantidad,
            cantidad - restante,
            restante,
            seleccion));
    }

    public async Task<Resultado<AjusteResponse>> AjustarInsumoAsync(
        int empleadoId,
        AjusteInsumoRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.InsumoId is null)
        {
            validador.Agregar("insumoId", "Es obligatorio.");
        }

        if (peticion.AlmacenamientoId is null)
        {
            validador.Agregar("almacenamientoId", "Es obligatorio.");
        }

        if (peticion.CantidadResultante is null or < 0)
        {
            validador.Agregar("cantidadResultante", "Es obligatoria y no puede ser negativa.");
        }

        validador.Requerido("motivo", peticion.Motivo, 500);

        if (validador.HayErrores)
        {
            return Resultado<AjusteResponse>.Invalido(validador.Errores);
        }

        var insumo = await db.Insumos.FirstOrDefaultAsync(i => i.InsumoId == peticion.InsumoId, ct);
        if (insumo is null)
        {
            return Resultado<AjusteResponse>.NoEncontrado($"No existe el insumo {peticion.InsumoId}.");
        }

        var almacen = await db.Almacenamientos
            .FirstOrDefaultAsync(a => a.AlmacenamientoId == peticion.AlmacenamientoId, ct);
        if (almacen is null)
        {
            return Resultado<AjusteResponse>.NoEncontrado($"No existe el almacen {peticion.AlmacenamientoId}.");
        }

        var stock = await db.InsumosAlmacenamiento.FirstOrDefaultAsync(
            s => s.InsumoId == insumo.InsumoId && s.AlmacenamientoId == almacen.AlmacenamientoId, ct);

        if (stock is null)
        {
            stock = new InsumoAlmacenamiento
            {
                InsumoId = insumo.InsumoId,
                AlmacenamientoId = almacen.AlmacenamientoId,
                CantidadActual = 0m,
                FechaUltimaActualizacion = Reloj.Ahora
            };
            db.InsumosAlmacenamiento.Add(stock);
        }

        var anterior = stock.CantidadActual;
        var resultante = peticion.CantidadResultante!.Value;
        var ahora = Reloj.Ahora;

        stock.CantidadActual = resultante;
        stock.FechaUltimaActualizacion = ahora;

        var movimiento = new MovimientoInventario
        {
            Tipo = "ajuste",
            FechaHora = ahora,
            InsumoId = insumo.InsumoId,
            AlmacenamientoDestinoId = almacen.AlmacenamientoId,
            Cantidad = resultante - anterior,
            Motivo = peticion.Motivo!.Trim(),
            EmpleadoId = empleadoId,
            OperacionOrigen = "ajuste_inventario"
        };

        db.MovimientosInventario.Add(movimiento);
        await db.SaveChangesAsync(ct);

        var ajuste = new AjusteInventario
        {
            MovimientoId = movimiento.MovimientoId,
            CantidadAnterior = anterior,
            CantidadResultante = resultante,
            Motivo = peticion.Motivo!.Trim(),
            EmpleadoId = empleadoId,
            FechaHora = ahora
        };

        db.AjustesInventario.Add(ajuste);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "ajuste_inventario",
            ajuste.AjusteId.ToString(),
            "INSERT",
            new { cantidad = anterior },
            new { cantidad = resultante, insumo = insumo.Nombre, almacen = almacen.Nombre, motivo = ajuste.Motivo },
            empleadoId,
            null,
            ct);

        return Resultado<AjusteResponse>.Creado(
            new AjusteResponse(
                ajuste.AjusteId,
                ajuste.MovimientoId,
                "insumo",
                insumo.InsumoId,
                null,
                null,
                almacen.AlmacenamientoId,
                anterior,
                resultante,
                ajuste.Motivo),
            $"/api/inventario/ajustes/{ajuste.AjusteId}");
    }

    public async Task<Resultado<AjusteResponse>> AjustarProductoAsync(
        int empleadoId,
        AjusteProductoRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.LoteId is null)
        {
            validador.Agregar("loteId", "Es obligatorio.");
        }

        if (peticion.FormatoId is null)
        {
            validador.Agregar("formatoId", "Es obligatorio.");
        }

        if (peticion.AlmacenamientoId is null)
        {
            validador.Agregar("almacenamientoId", "Es obligatorio.");
        }

        if (peticion.CantidadResultante is null or < 0)
        {
            validador.Agregar("cantidadResultante", "Es obligatoria y no puede ser negativa.");
        }

        validador.Requerido("motivo", peticion.Motivo, 500);

        if (validador.HayErrores)
        {
            return Resultado<AjusteResponse>.Invalido(validador.Errores);
        }

        var lote = await db.Lotes
            .Include(l => l.Orden)
            .FirstOrDefaultAsync(l => l.LoteId == peticion.LoteId, ct);

        if (lote is null)
        {
            return Resultado<AjusteResponse>.NoEncontrado($"No existe el lote {peticion.LoteId}.");
        }

        var formato = await db.FormatosPaquete.FirstOrDefaultAsync(f => f.FormatoId == peticion.FormatoId, ct);
        if (formato is null)
        {
            return Resultado<AjusteResponse>.NoEncontrado($"No existe el formato {peticion.FormatoId}.");
        }

        if (formato.ProductoId != lote.Orden.ProductoId)
        {
            return Resultado<AjusteResponse>.Conflicto("formato_ajeno",
                "El formato no pertenece al producto del lote.");
        }

        var stock = await db.StocksLote.FirstOrDefaultAsync(
            s => s.LoteId == lote.LoteId
                 && s.FormatoId == formato.FormatoId
                 && s.AlmacenamientoId == peticion.AlmacenamientoId, ct);

        if (stock is null)
        {
            return Resultado<AjusteResponse>.NoEncontrado(
                "No hay existencias registradas para ese lote, formato y almacen.");
        }

        var resultante = peticion.CantidadResultante!.Value;

        if (resultante < stock.CantidadReservada)
        {
            return Resultado<AjusteResponse>.Conflicto("afecta_reservas",
                $"La cantidad resultante ({resultante}) es menor que las unidades reservadas " +
                $"({stock.CantidadReservada}). Resuelve las reservas antes de ajustar.");
        }

        var anterior = stock.CantidadFisica;
        var ahora = Reloj.Ahora;

        stock.CantidadFisica = resultante;
        stock.FechaUltimaActualizacion = ahora;

        var movimiento = new MovimientoInventario
        {
            Tipo = "ajuste",
            FechaHora = ahora,
            LoteId = lote.LoteId,
            FormatoId = formato.FormatoId,
            AlmacenamientoDestinoId = peticion.AlmacenamientoId,
            Cantidad = resultante - anterior,
            Motivo = peticion.Motivo!.Trim(),
            EmpleadoId = empleadoId,
            OperacionOrigen = "ajuste_inventario"
        };

        db.MovimientosInventario.Add(movimiento);
        await db.SaveChangesAsync(ct);

        var ajuste = new AjusteInventario
        {
            MovimientoId = movimiento.MovimientoId,
            CantidadAnterior = anterior,
            CantidadResultante = resultante,
            Motivo = peticion.Motivo!.Trim(),
            EmpleadoId = empleadoId,
            FechaHora = ahora
        };

        db.AjustesInventario.Add(ajuste);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "ajuste_inventario",
            ajuste.AjusteId.ToString(),
            "INSERT",
            new { cantidad = anterior },
            new
            {
                cantidad = resultante,
                lote = lote.CodigoLote,
                formato = formato.Nombre,
                motivo = ajuste.Motivo
            },
            empleadoId,
            null,
            ct);

        return Resultado<AjusteResponse>.Creado(
            new AjusteResponse(
                ajuste.AjusteId,
                ajuste.MovimientoId,
                "producto",
                null,
                lote.LoteId,
                formato.FormatoId,
                peticion.AlmacenamientoId,
                anterior,
                resultante,
                ajuste.Motivo),
            $"/api/inventario/ajustes/{ajuste.AjusteId}");
    }

    public async Task<Resultado<ExclusionLoteResponse>> ExcluirLoteAsync(
        int empleadoId,
        int loteId,
        CancellationToken ct)
    {
        var lote = await db.Lotes
            .Include(l => l.Existencias)
            .FirstOrDefaultAsync(l => l.LoteId == loteId, ct);

        if (lote is null)
        {
            return Resultado<ExclusionLoteResponse>.NoEncontrado($"No existe el lote {loteId}.");
        }

        var hoy = Reloj.Hoy;

        if (lote.FechaVencimiento is null || lote.FechaVencimiento >= hoy)
        {
            return Resultado<ExclusionLoteResponse>.Conflicto("lote_vigente",
                "Solo pueden excluirse lotes cuya fecha de vencimiento ya paso.");
        }

        var reservado = lote.Existencias.Sum(e => e.CantidadReservada);
        var ahora = Reloj.Ahora;
        var excluidas = 0;

        foreach (var existencia in lote.Existencias)
        {
            var disponible = existencia.CantidadFisica - existencia.CantidadReservada - existencia.CantidadNoApta;
            if (disponible <= 0)
            {
                continue;
            }

            existencia.CantidadNoApta += disponible;
            existencia.FechaUltimaActualizacion = ahora;
            excluidas += disponible;
        }

        lote.Estado = "no_apto";

        if (reservado > 0)
        {
            db.Alertas.Add(new Alerta
            {
                Tipo = "vencimiento",
                ReferenciaTabla = "lote",
                ReferenciaId = lote.LoteId,
                FechaGeneracion = ahora,
                Estado = "activa",
                Observacion = $"El lote {lote.CodigoLote} vencio con {reservado} unidades reservadas; " +
                              "su entrega esta bloqueada hasta resolver las reservas."
            });
        }

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "lote",
            lote.LoteId.ToString(),
            "UPDATE",
            new { estado = "disponible" },
            new { estado = lote.Estado, unidadesExcluidas = excluidas },
            empleadoId,
            null,
            ct);

        return Resultado<ExclusionLoteResponse>.Ok(new ExclusionLoteResponse(
            lote.LoteId,
            lote.CodigoLote,
            lote.Estado,
            excluidas,
            reservado));
    }

    public async Task<Resultado<ConversionResponse>> ConvertirFormatoAsync(
        int empleadoId,
        ConversionRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.LoteId is null)
        {
            validador.Agregar("loteId", "Es obligatorio.");
        }

        if (peticion.FormatoOrigenId is null)
        {
            validador.Agregar("formatoOrigenId", "Es obligatorio.");
        }

        if (peticion.FormatoDestinoId is null)
        {
            validador.Agregar("formatoDestinoId", "Es obligatorio.");
        }

        if (peticion.AlmacenamientoId is null)
        {
            validador.Agregar("almacenamientoId", "Es obligatorio.");
        }

        if (peticion.CantidadPaquetes is null or <= 0)
        {
            validador.Agregar("cantidadPaquetes", "Es obligatoria y debe ser mayor que cero.");
        }

        if (validador.HayErrores)
        {
            return Resultado<ConversionResponse>.Invalido(validador.Errores);
        }

        var lote = await db.Lotes
            .Include(l => l.Orden)
            .FirstOrDefaultAsync(l => l.LoteId == peticion.LoteId, ct);

        if (lote is null)
        {
            return Resultado<ConversionResponse>.NoEncontrado($"No existe el lote {peticion.LoteId}.");
        }

        var origen = await db.FormatosPaquete.FirstOrDefaultAsync(f => f.FormatoId == peticion.FormatoOrigenId, ct);
        var destino = await db.FormatosPaquete.FirstOrDefaultAsync(f => f.FormatoId == peticion.FormatoDestinoId, ct);

        if (origen is null || destino is null)
        {
            return Resultado<ConversionResponse>.NoEncontrado("El formato de origen o destino no existe.");
        }

        var productoId = lote.Orden.ProductoId;

        if (origen.ProductoId != productoId || destino.ProductoId != productoId)
        {
            return Resultado<ConversionResponse>.Conflicto("formato_ajeno",
                "Ambos formatos deben pertenecer al producto del lote.");
        }

        if (origen.FormatoId == destino.FormatoId)
        {
            return Resultado<ConversionResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["formatoDestinoId"] = ["Debe ser distinto del formato de origen."]
            });
        }

        if (destino.UnidadesPorPaquete <= 0)
        {
            return Resultado<ConversionResponse>.Conflicto("formato_invalido",
                "El formato destino no tiene unidades por paquete.");
        }

        var paquetes = peticion.CantidadPaquetes!.Value;
        var unidades = paquetes * origen.UnidadesPorPaquete;

        if (unidades % destino.UnidadesPorPaquete != 0)
        {
            return Resultado<ConversionResponse>.Conflicto("conversion_no_entera",
                $"{unidades} unidades no equivalen a paquetes completos del formato '{destino.Nombre}' " +
                $"({destino.UnidadesPorPaquete} unidades por paquete).");
        }

        var paquetesDestino = unidades / destino.UnidadesPorPaquete;

        var stockOrigen = await db.StocksLote.FirstOrDefaultAsync(
            s => s.LoteId == lote.LoteId
                 && s.FormatoId == origen.FormatoId
                 && s.AlmacenamientoId == peticion.AlmacenamientoId, ct);

        if (stockOrigen is null)
        {
            return Resultado<ConversionResponse>.NoEncontrado(
                "No hay existencias del formato de origen en ese almacen.");
        }

        var disponibleOrigen = stockOrigen.CantidadFisica - stockOrigen.CantidadReservada - stockOrigen.CantidadNoApta;
        if (disponibleOrigen < paquetes)
        {
            return Resultado<ConversionResponse>.Conflicto("existencias_insuficientes",
                $"Solo hay {disponibleOrigen} paquetes disponibles del formato '{origen.Nombre}'.");
        }

        var ahora = Reloj.Ahora;

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        stockOrigen.CantidadFisica -= paquetes;
        stockOrigen.FechaUltimaActualizacion = ahora;

        var stockDestino = await db.StocksLote.FirstOrDefaultAsync(
            s => s.LoteId == lote.LoteId
                 && s.FormatoId == destino.FormatoId
                 && s.AlmacenamientoId == peticion.AlmacenamientoId, ct);

        if (stockDestino is null)
        {
            stockDestino = new StockLote
            {
                LoteId = lote.LoteId,
                FormatoId = destino.FormatoId,
                AlmacenamientoId = peticion.AlmacenamientoId!.Value,
                CantidadFisica = 0,
                CantidadReservada = 0,
                CantidadNoApta = 0,
                FechaUltimaActualizacion = ahora
            };
            db.StocksLote.Add(stockDestino);
        }

        stockDestino.CantidadFisica += paquetesDestino;
        stockDestino.FechaUltimaActualizacion = ahora;

        db.MovimientosInventario.Add(new MovimientoInventario
        {
            Tipo = "conversion",
            FechaHora = ahora,
            LoteId = lote.LoteId,
            FormatoId = destino.FormatoId,
            AlmacenamientoOrigenId = peticion.AlmacenamientoId,
            AlmacenamientoDestinoId = peticion.AlmacenamientoId,
            Cantidad = unidades,
            Motivo = $"Conversion de {origen.Nombre} a {destino.Nombre}",
            EmpleadoId = empleadoId,
            OperacionOrigen = "conversion_formato"
        });

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "stock_lote",
            lote.LoteId.ToString(),
            "UPDATE",
            new { formato = origen.Nombre, paquetes },
            new { formato = destino.Nombre, paquetes = paquetesDestino, unidades },
            empleadoId,
            null,
            ct);

        return Resultado<ConversionResponse>.Ok(new ConversionResponse(
            lote.LoteId,
            origen.FormatoId,
            origen.Nombre,
            paquetes,
            destino.FormatoId,
            destino.Nombre,
            paquetesDestino,
            unidades));
    }
}
