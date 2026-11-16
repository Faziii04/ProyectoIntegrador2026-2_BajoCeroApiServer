using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Produccion;

/// <summary>
/// Casos de uso de produccion (RF12 a RF18): recetas, ordenes, consumo, lotes y costos.
/// Sin dependencias de HTTP.
/// </summary>
public sealed class ProduccionServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    // ---------- RF12: recetas ----------

    public async Task<Resultado<RecetaResponse>> ObtenerRecetaAsync(int productoId, CancellationToken ct)
    {
        var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.ProductoId == productoId, ct);

        if (producto is null)
        {
            return Resultado<RecetaResponse>.NoEncontrado($"No existe el producto {productoId}.");
        }

        return Resultado<RecetaResponse>.Ok(new RecetaResponse(
            producto.ProductoId,
            producto.Nombre,
            await CostoEstimadoAsync(productoId, ct),
            await LineasRecetaAsync(productoId, ct)));
    }

    public async Task<Resultado<RecetaResponse>> GuardarRecetaAsync(
        int empleadoId,
        int productoId,
        GuardarRecetaRequest peticion,
        CancellationToken ct)
    {
        if (!await db.Productos.AnyAsync(p => p.ProductoId == productoId, ct))
        {
            return Resultado<RecetaResponse>.NoEncontrado($"No existe el producto {productoId}.");
        }

        var validador = new Validador();
        var lineas = peticion.Lineas ?? new List<LineaRecetaRequest>();

        if (lineas.Count == 0)
        {
            validador.Agregar("lineas", "La receta debe incluir al menos un insumo.");
        }

        var vistos = new HashSet<int>();
        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];

            if (linea.InsumoId is null)
            {
                validador.Agregar($"lineas[{i}].insumoId", "Es obligatorio.");
                continue;
            }

            if (!vistos.Add(linea.InsumoId.Value))
            {
                validador.Agregar($"lineas[{i}].insumoId", "El insumo esta repetido.");
            }

            if (linea.CantidadPorUnidad is null or <= 0)
            {
                validador.Agregar($"lineas[{i}].cantidadPorUnidad", "Debe ser mayor que cero.");
            }
        }

        if (validador.HayErrores)
        {
            return Resultado<RecetaResponse>.Invalido(validador.Errores);
        }

        var ids = lineas.Select(l => l.InsumoId!.Value).ToList();

        var existentes = await db.Insumos
            .Where(i => ids.Contains(i.InsumoId))
            .Select(i => new { i.InsumoId, i.Nombre, i.Estado })
            .ToListAsync(ct);

        var faltantes = ids.Except(existentes.Select(i => i.InsumoId)).ToList();
        if (faltantes.Count > 0)
        {
            return Resultado<RecetaResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["lineas"] = [$"Insumos inexistentes: {string.Join(", ", faltantes)}."]
            });
        }

        var inactivos = existentes.Where(i => i.Estado != "activo").Select(i => i.Nombre).ToList();
        if (inactivos.Count > 0)
        {
            return Resultado<RecetaResponse>.Conflicto("insumo_inactivo",
                $"Insumos inactivos: {string.Join(", ", inactivos)}.");
        }

        var anterior = await db.Recetas
            .Where(r => r.ProductoId == productoId)
            .Select(r => new { r.InsumoId, r.CantidadPorUnidad })
            .ToListAsync(ct);

        var previas = await db.Recetas.Where(r => r.ProductoId == productoId).ToListAsync(ct);
        db.Recetas.RemoveRange(previas);
        await db.SaveChangesAsync(ct);

        db.Recetas.AddRange(lineas.Select(l => new RecetaProducto
        {
            ProductoId = productoId,
            InsumoId = l.InsumoId!.Value,
            CantidadPorUnidad = l.CantidadPorUnidad!.Value
        }));

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "receta_producto",
            productoId.ToString(),
            "UPDATE",
            anterior,
            lineas.Select(l => new { l.InsumoId, l.CantidadPorUnidad }),
            empleadoId,
            null,
            ct);

        var producto = await db.Productos.AsNoTracking().FirstAsync(p => p.ProductoId == productoId, ct);

        return Resultado<RecetaResponse>.Ok(new RecetaResponse(
            productoId,
            producto.Nombre,
            await CostoEstimadoAsync(productoId, ct),
            await LineasRecetaAsync(productoId, ct)));
    }

    public async Task<Resultado<List<RequerimientoResponse>>> RequerimientosAsync(
        int productoId,
        int cantidad,
        CancellationToken ct)
    {
        if (cantidad <= 0)
        {
            return Resultado<List<RequerimientoResponse>>.Invalido(new Dictionary<string, string[]>
            {
                ["cantidad"] = ["Debe ser mayor que cero."]
            });
        }

        if (!await db.Productos.AnyAsync(p => p.ProductoId == productoId, ct))
        {
            return Resultado<List<RequerimientoResponse>>.NoEncontrado($"No existe el producto {productoId}.");
        }

        return Resultado<List<RequerimientoResponse>>.Ok(
            await CalcularRequerimientosAsync(productoId, cantidad, ct));
    }

    // ---------- RF13: ordenes ----------

    public async Task<Resultado<ResultadoPaginado<OrdenResumenResponse>>> ListarAsync(
        FiltroOrdenes filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.OrdenesProduccion.AsNoTracking();

        if (filtro.ProductoId is not null)
        {
            consulta = consulta.Where(o => o.ProductoId == filtro.ProductoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(o => o.Estado == estado);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(o => o.FechaCreacion)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(o => new OrdenResumenResponse(
                o.OrdenId,
                o.ProductoId,
                o.Producto.Nombre,
                o.FechaCreacion,
                o.FechaInicio,
                o.FechaFinalizacion,
                o.CantidadPlanificada,
                o.Estado,
                o.Lotes.Count()))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<OrdenResumenResponse>>.Ok(
            new ResultadoPaginado<OrdenResumenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<OrdenDetalleResponse>> ObtenerAsync(int ordenId, CancellationToken ct)
    {
        var orden = await CargarOrdenAsync(ordenId, ct);

        return orden is null
            ? Resultado<OrdenDetalleResponse>.NoEncontrado($"No existe la orden de produccion {ordenId}.")
            : Resultado<OrdenDetalleResponse>.Ok(ConstruirDetalle(orden));
    }

    public async Task<Resultado<OrdenDetalleResponse>> CrearAsync(
        int empleadoId,
        CrearOrdenRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.ProductoId is null)
        {
            validador.Agregar("productoId", "Es obligatorio.");
        }

        if (peticion.CantidadPlanificada is null or <= 0)
        {
            validador.Agregar("cantidadPlanificada", "Es obligatoria y debe ser mayor que cero.");
        }

        if (validador.HayErrores)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(validador.Errores);
        }

        var producto = await db.Productos.FirstOrDefaultAsync(p => p.ProductoId == peticion.ProductoId, ct);

        if (producto is null)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["productoId"] = [$"No existe el producto {peticion.ProductoId}."]
            });
        }

        if (producto.Estado != "activo")
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("producto_inactivo",
                $"El producto '{producto.Nombre}' esta inactivo.");
        }

        var receta = await db.Recetas
            .Where(r => r.ProductoId == producto.ProductoId)
            .Select(r => new { r.InsumoId, r.CantidadPorUnidad })
            .ToListAsync(ct);

        if (receta.Count == 0)
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("receta_vacia",
                $"El producto '{producto.Nombre}' no tiene receta definida.");
        }

        var cantidad = peticion.CantidadPlanificada!.Value;
        var ahora = Reloj.Ahora;

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var orden = new OrdenProduccion
        {
            ProductoId = producto.ProductoId,
            EmpleadoId = empleadoId,
            FechaCreacion = ahora,
            CantidadPlanificada = cantidad,
            Estado = "planificada",
            Observaciones = Limpio(peticion.Observaciones)
        };

        db.OrdenesProduccion.Add(orden);
        await db.SaveChangesAsync(ct);

        var lote = new Lote
        {
            OrdenId = orden.OrdenId,
            CodigoLote = $"LOTE-{ahora:yyyyMMdd}-{orden.OrdenId:0000}",
            FechaElaboracion = Reloj.Hoy,
            Estado = "disponible"
        };

        db.Lotes.Add(lote);

        db.ConsumosInsumo.AddRange(receta.Select(r => new ConsumoInsumo
        {
            OrdenId = orden.OrdenId,
            InsumoId = r.InsumoId,
            CantidadPrevista = r.CantidadPorUnidad * cantidad
        }));

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "orden_produccion",
            orden.OrdenId.ToString(),
            "INSERT",
            null,
            new
            {
                orden.OrdenId,
                orden.ProductoId,
                orden.CantidadPlanificada,
                orden.Estado,
                lote = new { lote.LoteId, lote.CodigoLote }
            },
            empleadoId,
            null,
            ct);

        var creada = await CargarOrdenAsync(orden.OrdenId, ct);

        return Resultado<OrdenDetalleResponse>.Creado(
            ConstruirDetalle(creada!),
            $"/api/produccion/ordenes/{orden.OrdenId}");
    }

    // ---------- RF14: validacion de inicio ----------

    public async Task<Resultado<OrdenDetalleResponse>> IniciarAsync(
        int empleadoId,
        int ordenId,
        CancellationToken ct)
    {
        var orden = await db.OrdenesProduccion
            .Include(o => o.Consumos).ThenInclude(c => c.Insumo)
            .FirstOrDefaultAsync(o => o.OrdenId == ordenId, ct);

        if (orden is null)
        {
            return Resultado<OrdenDetalleResponse>.NoEncontrado(
                $"No existe la orden de produccion {ordenId}.");
        }

        if (orden.Estado != "planificada")
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("estado_invalido",
                $"La orden esta en estado '{orden.Estado}' y no puede iniciarse.");
        }

        var faltantes = new List<RequerimientoResponse>();

        foreach (var consumo in orden.Consumos)
        {
            var disponible = await db.InsumosAlmacenamiento
                .Where(s => s.InsumoId == consumo.InsumoId)
                .SumAsync(s => (decimal?)s.CantidadActual, ct) ?? 0m;

            if (disponible < consumo.CantidadPrevista)
            {
                faltantes.Add(new RequerimientoResponse(
                    consumo.InsumoId,
                    consumo.Insumo.Nombre,
                    consumo.Insumo.UnidadMedida,
                    consumo.CantidadPrevista,
                    disponible,
                    false,
                    consumo.CantidadPrevista - disponible));
            }
        }

        if (faltantes.Count > 0)
        {
            var ahora = Reloj.Ahora;

            db.Alertas.AddRange(faltantes.Select(f => new Alerta
            {
                Tipo = "insumo",
                ReferenciaTabla = "insumo",
                ReferenciaId = f.InsumoId,
                FechaGeneracion = ahora,
                Estado = "activa",
                Observacion = $"La orden {ordenId} requiere {f.Requerido:0.####} {f.UnidadMedida} de '{f.Insumo}' y solo hay {f.Disponible:0.####}."
            }));

            await db.SaveChangesAsync(ct);

            return Resultado<OrdenDetalleResponse>.Conflicto(
                "insumos_insuficientes",
                "No se puede iniciar la produccion: hay insumos con existencias insuficientes.",
                new Dictionary<string, object?> { ["faltantes"] = faltantes });
        }

        var estadoAnterior = orden.Estado;
        orden.Estado = "en_proceso";
        orden.FechaInicio = Reloj.Ahora;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "orden_produccion",
            orden.OrdenId.ToString(),
            "UPDATE",
            new { estado = estadoAnterior },
            new { estado = orden.Estado, orden.FechaInicio },
            empleadoId,
            null,
            ct);

        var detalle = await CargarOrdenAsync(orden.OrdenId, ct);

        return Resultado<OrdenDetalleResponse>.Ok(ConstruirDetalle(detalle!));
    }

    // ---------- RF15: consumo de insumos ----------

    public async Task<Resultado<OrdenDetalleResponse>> RegistrarConsumoAsync(
        int empleadoId,
        int ordenId,
        RegistrarConsumoRequest peticion,
        CancellationToken ct)
    {
        var orden = await db.OrdenesProduccion
            .Include(o => o.Consumos)
            .FirstOrDefaultAsync(o => o.OrdenId == ordenId, ct);

        if (orden is null)
        {
            return Resultado<OrdenDetalleResponse>.NoEncontrado($"No existe la orden de produccion {ordenId}.");
        }

        if (orden.Estado != "en_proceso")
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("estado_invalido",
                $"La orden esta en estado '{orden.Estado}'; inicia la produccion antes de consumir insumos.");
        }

        var validador = new Validador();
        var lineas = peticion.Lineas ?? new List<LineaConsumoRequest>();

        if (lineas.Count == 0)
        {
            validador.Agregar("lineas", "Debe incluir al menos un insumo consumido.");
        }

        var previstos = orden.Consumos.ToDictionary(c => c.InsumoId, c => c.CantidadPrevista);
        var vistos = new HashSet<int>();

        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];

            if (linea.InsumoId is null)
            {
                validador.Agregar($"lineas[{i}].insumoId", "Es obligatorio.");
                continue;
            }

            if (!previstos.ContainsKey(linea.InsumoId.Value))
            {
                validador.Agregar($"lineas[{i}].insumoId", "El insumo no forma parte de la receta de la orden.");
            }

            if (!vistos.Add(linea.InsumoId.Value))
            {
                validador.Agregar($"lineas[{i}].insumoId", "El insumo esta repetido.");
            }

            if (linea.AlmacenamientoId is null)
            {
                validador.Agregar($"lineas[{i}].almacenamientoId", "Es obligatorio.");
            }

            if (linea.Cantidad is null or <= 0)
            {
                validador.Agregar($"lineas[{i}].cantidad", "Debe ser mayor que cero.");
            }
        }

        if (validador.HayErrores)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(validador.Errores);
        }

        var ahora = Reloj.Ahora;
        var movimientos = new List<(int InsumoId, int AlmacenamientoId, decimal Cantidad)>();
        var stocks = new Dictionary<(int, int), InsumoAlmacenamiento>();

        foreach (var linea in lineas)
        {
            var clave = (linea.InsumoId!.Value, linea.AlmacenamientoId!.Value);

            if (!stocks.ContainsKey(clave))
            {
                var stock = await db.InsumosAlmacenamiento
                    .FirstOrDefaultAsync(s => s.InsumoId == clave.Item1 && s.AlmacenamientoId == clave.Item2, ct);

                if (stock is null)
                {
                    validador.Agregar("lineas",
                        $"No hay existencias del insumo {clave.Item1} en el almacen {clave.Item2}.");
                    continue;
                }

                stocks[clave] = stock;
            }

            if (stocks[clave].CantidadActual < linea.Cantidad!.Value)
            {
                validador.Agregar("lineas",
                    $"Consumo superior a las existencias del insumo {clave.Item1} en el almacen {clave.Item2} " +
                    $"(disponible {stocks[clave].CantidadActual:0.####}).");
            }

            movimientos.Add((clave.Item1, clave.Item2, linea.Cantidad!.Value));
        }

        if (validador.HayErrores)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(validador.Errores);
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        foreach (var (insumoId, almacenId, cantidad) in movimientos)
        {
            var stock = stocks[(insumoId, almacenId)];
            stock.CantidadActual -= cantidad;
            stock.FechaUltimaActualizacion = ahora;

            db.MovimientosInventario.Add(new MovimientoInventario
            {
                Tipo = "consumo",
                FechaHora = ahora,
                InsumoId = insumoId,
                AlmacenamientoOrigenId = almacenId,
                Cantidad = cantidad,
                Motivo = "Consumo de produccion",
                EmpleadoId = empleadoId,
                OperacionOrigen = "orden_produccion",
                OperacionOrigenId = ordenId
            });

            var consumo = orden.Consumos.First(c => c.InsumoId == insumoId);
            var insumo = await db.Insumos.FirstAsync(i => i.InsumoId == insumoId, ct);

            var consumidaPrevia = consumo.CantidadConsumida ?? 0m;
            var costoPrevio = consumo.CostoUnitario ?? insumo.CostoPromedio;

            var nuevaCantidad = consumidaPrevia + cantidad;
            consumo.CantidadConsumida = nuevaCantidad;
            consumo.CostoUnitario = nuevaCantidad > 0
                ? ((consumidaPrevia * costoPrevio) + (cantidad * insumo.CostoPromedio)) / nuevaCantidad
                : insumo.CostoPromedio;
        }

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "consumo_insumo",
            ordenId.ToString(),
            "UPDATE",
            null,
            movimientos.Select(m => new { m.InsumoId, m.AlmacenamientoId, m.Cantidad }),
            empleadoId,
            null,
            ct);

        var detalle = await CargarOrdenAsync(ordenId, ct);

        return Resultado<OrdenDetalleResponse>.Ok(ConstruirDetalle(detalle!));
    }

    // ---------- RF16/RF17/RF18: resultados, lotes y costos ----------

    public async Task<Resultado<OrdenDetalleResponse>> FinalizarAsync(
        int empleadoId,
        int ordenId,
        FinalizarOrdenRequest peticion,
        CancellationToken ct)
    {
        var orden = await db.OrdenesProduccion
            .Include(o => o.Producto)
            .Include(o => o.Consumos)
            .Include(o => o.Lotes).ThenInclude(l => l.Existencias)
            .FirstOrDefaultAsync(o => o.OrdenId == ordenId, ct);

        if (orden is null)
        {
            return Resultado<OrdenDetalleResponse>.NoEncontrado($"No existe la orden de produccion {ordenId}.");
        }

        if (orden.Estado == "finalizada")
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("orden_ya_finalizada", "La orden ya fue finalizada.");
        }

        if (orden.Estado != "en_proceso")
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("estado_invalido",
                $"La orden esta en estado '{orden.Estado}'; debe iniciarse antes de registrar resultados.");
        }

        var lote = orden.Lotes.FirstOrDefault();
        if (lote is null)
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("lote_ausente", "La orden no tiene lote asociado.");
        }

        if (lote.Existencias.Count > 0)
        {
            return Resultado<OrdenDetalleResponse>.Conflicto("lote_ya_ingresado",
                "El lote ya tiene existencias registradas; no se puede ingresar dos veces.");
        }

        var validador = new Validador();

        if (peticion.CantidadObtenida is null or <= 0)
        {
            validador.Agregar("cantidadObtenida", "Es obligatoria y debe ser mayor que cero.");
        }

        var obtenida = peticion.CantidadObtenida ?? 0;
        var aprobada = peticion.CantidadAprobada ?? 0;

        if (aprobada < 0)
        {
            validador.Agregar("cantidadAprobada", "No puede ser negativa.");
        }

        if (aprobada > obtenida)
        {
            validador.Agregar("cantidadAprobada", "No puede superar la cantidad obtenida.");
        }

        var perdidas = peticion.Perdidas ?? new List<PerdidaRequest>();
        var totalPerdidas = 0;

        for (var i = 0; i < perdidas.Count; i++)
        {
            var perdida = perdidas[i];

            if (string.IsNullOrWhiteSpace(perdida.Motivo))
            {
                validador.Agregar($"perdidas[{i}].motivo", "Es obligatorio.");
            }

            if (perdida.Cantidad is null or <= 0)
            {
                validador.Agregar($"perdidas[{i}].cantidad", "Debe ser mayor que cero.");
                continue;
            }

            totalPerdidas += perdida.Cantidad.Value;
        }

        if (totalPerdidas != obtenida - aprobada)
        {
            validador.Agregar("perdidas",
                $"La suma de perdidas ({totalPerdidas}) debe ser igual a obtenidas menos aprobadas ({obtenida - aprobada}).");
        }

        var fechaElaboracion = peticion.FechaElaboracion ?? Reloj.Hoy;

        if (orden.Producto.SujetoVencimiento && peticion.FechaVencimiento is null)
        {
            validador.Agregar("fechaVencimiento",
                $"El producto '{orden.Producto.Nombre}' esta sujeto a vencimiento.");
        }

        if (peticion.FechaVencimiento is not null && peticion.FechaVencimiento <= fechaElaboracion)
        {
            validador.Agregar("fechaVencimiento", "Debe ser posterior a la fecha de elaboracion.");
        }

        var distribucion = peticion.Distribucion ?? new List<DistribucionRequest>();

        if (validador.HayErrores)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(validador.Errores);
        }

        var formatos = await db.FormatosPaquete
            .Where(f => f.ProductoId == orden.ProductoId)
            .ToDictionaryAsync(f => f.FormatoId, ct);

        var activos = formatos.Values.Where(f => f.Estado == "activo").ToList();

        if (aprobada > 0 && distribucion.Count == 0)
        {
            if (peticion.AlmacenamientoId is null)
            {
                return Resultado<OrdenDetalleResponse>.Invalido(new Dictionary<string, string[]>
                {
                    ["distribucion"] = ["Indica la distribucion por formato y almacen, o al menos el almacenamientoId."]
                });
            }

            if (activos.Count != 1)
            {
                return Resultado<OrdenDetalleResponse>.Conflicto("requiere_distribucion",
                    "El producto tiene varios formatos activos; indica la distribucion por formato.");
            }

            var formato = activos[0];
            if (aprobada % formato.UnidadesPorPaquete != 0)
            {
                return Resultado<OrdenDetalleResponse>.Conflicto("requiere_distribucion",
                    $"Las {aprobada} unidades no son multiplo de {formato.UnidadesPorPaquete} " +
                    $"({formato.Nombre}); indica la distribucion manualmente.");
            }

            distribucion = new List<DistribucionRequest>
            {
                new(formato.FormatoId, peticion.AlmacenamientoId, aprobada / formato.UnidadesPorPaquete)
            };
        }

        var unidadesDistribuidas = 0;
        var almacenesUsados = new HashSet<int>();

        for (var i = 0; i < distribucion.Count; i++)
        {
            var item = distribucion[i];

            if (item.FormatoId is null || !formatos.TryGetValue(item.FormatoId.Value, out var formato))
            {
                validador.Agregar($"distribucion[{i}].formatoId", "No pertenece al producto.");
                continue;
            }

            if (formato.Estado != "activo")
            {
                validador.Agregar($"distribucion[{i}].formatoId", "El formato esta inactivo.");
            }

            if (item.AlmacenamientoId is null)
            {
                validador.Agregar($"distribucion[{i}].almacenamientoId", "Es obligatorio.");
                continue;
            }

            almacenesUsados.Add(item.AlmacenamientoId.Value);

            if (item.CantidadPaquetes is null or <= 0)
            {
                validador.Agregar($"distribucion[{i}].cantidadPaquetes", "Debe ser mayor que cero.");
                continue;
            }

            unidadesDistribuidas += item.CantidadPaquetes.Value * formato.UnidadesPorPaquete;
        }

        if (validador.HayErrores)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(validador.Errores);
        }

        if (unidadesDistribuidas != aprobada)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["distribucion"] =
                [
                    $"Las unidades distribuidas ({unidadesDistribuidas}) deben ser iguales a las aprobadas ({aprobada})."
                ]
            });
        }

        var estadosAlmacen = await db.Almacenamientos
            .Where(a => almacenesUsados.Contains(a.AlmacenamientoId))
            .ToDictionaryAsync(a => a.AlmacenamientoId, a => a.Estado, ct);

        foreach (var almacenId in almacenesUsados.Where(id => !estadosAlmacen.ContainsKey(id)))
        {
            validador.Agregar("distribucion", $"No existe el almacen {almacenId}.");
        }

        foreach (var almacenId in almacenesUsados.Where(id =>
                     estadosAlmacen.TryGetValue(id, out var estado) && estado != "activo"))
        {
            validador.Agregar("distribucion", $"El almacen {almacenId} esta inactivo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<OrdenDetalleResponse>.Invalido(validador.Errores);
        }

        var costoTotal = orden.Consumos
            .Sum(c => (c.CantidadConsumida ?? 0m) * (c.CostoUnitario ?? 0m));

        var ahora = Reloj.Ahora;

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        lote.FechaElaboracion = fechaElaboracion;
        lote.FechaVencimiento = peticion.FechaVencimiento;
        lote.CantidadAprobada = aprobada;
        lote.CantidadRechazada = obtenida - aprobada;
        lote.CostoUnitario = aprobada > 0 ? costoTotal / aprobada : null;
        lote.Estado = "disponible";

        await db.SaveChangesAsync(ct);

        db.PerdidasProduccion.AddRange(perdidas.Select(p => new PerdidaProduccion
        {
            LoteId = lote.LoteId,
            Motivo = p.Motivo!.Trim(),
            Cantidad = p.Cantidad!.Value
        }));

        await db.SaveChangesAsync(ct);

        foreach (var item in distribucion)
        {
            var formato = formatos[item.FormatoId!.Value];

            db.StocksLote.Add(new StockLote
            {
                LoteId = lote.LoteId,
                FormatoId = formato.FormatoId,
                AlmacenamientoId = item.AlmacenamientoId!.Value,
                CantidadFisica = item.CantidadPaquetes!.Value,
                CantidadReservada = 0,
                CantidadNoApta = 0,
                FechaUltimaActualizacion = ahora
            });

            db.MovimientosInventario.Add(new MovimientoInventario
            {
                Tipo = "produccion",
                FechaHora = ahora,
                LoteId = lote.LoteId,
                FormatoId = formato.FormatoId,
                AlmacenamientoDestinoId = item.AlmacenamientoId!.Value,
                Cantidad = item.CantidadPaquetes!.Value * formato.UnidadesPorPaquete,
                Motivo = "Ingreso de producto terminado",
                EmpleadoId = empleadoId,
                OperacionOrigen = "orden_produccion",
                OperacionOrigenId = ordenId
            });
        }

        orden.Estado = "finalizada";
        orden.FechaFinalizacion = ahora;

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "orden_produccion",
            orden.OrdenId.ToString(),
            "UPDATE",
            null,
            new
            {
                orden.OrdenId,
                lote.LoteId,
                lote.CodigoLote,
                Obtenida = obtenida,
                Aprobada = aprobada,
                Perdidas = perdidas.Select(p => new { p.Motivo, p.Cantidad }),
                CostoTotal = costoTotal,
                lote.CostoUnitario,
                Distribucion = distribucion.Select(d => new { d.FormatoId, d.AlmacenamientoId, d.CantidadPaquetes })
            },
            empleadoId,
            null,
            ct);

        var detalle = await CargarOrdenAsync(ordenId, ct);

        return Resultado<OrdenDetalleResponse>.Ok(ConstruirDetalle(detalle!));
    }

    // ---------- auxiliares ----------

    private Task<OrdenProduccion?> CargarOrdenAsync(int ordenId, CancellationToken ct)
        => db.OrdenesProduccion
            .AsNoTracking()
            .Include(o => o.Producto)
            .Include(o => o.Consumos).ThenInclude(c => c.Insumo)
            .Include(o => o.Lotes).ThenInclude(l => l.Perdidas)
            .FirstOrDefaultAsync(o => o.OrdenId == ordenId, ct);

    private async Task<List<LineaRecetaResponse>> LineasRecetaAsync(int productoId, CancellationToken ct)
        => await db.Recetas
            .AsNoTracking()
            .Where(r => r.ProductoId == productoId)
            .OrderBy(r => r.Insumo.Nombre)
            .Select(r => new LineaRecetaResponse(
                r.InsumoId,
                r.Insumo.Nombre,
                r.Insumo.UnidadMedida,
                r.CantidadPorUnidad,
                r.Insumo.CostoPromedio,
                r.CantidadPorUnidad * r.Insumo.CostoPromedio))
            .ToListAsync(ct);

    private async Task<decimal> CostoEstimadoAsync(int productoId, CancellationToken ct)
        => await db.Recetas
            .Where(r => r.ProductoId == productoId)
            .SumAsync(r => (decimal?)(r.CantidadPorUnidad * r.Insumo.CostoPromedio), ct) ?? 0m;

    private async Task<List<RequerimientoResponse>> CalcularRequerimientosAsync(
        int productoId,
        int cantidad,
        CancellationToken ct)
    {
        var receta = await db.Recetas
            .Where(r => r.ProductoId == productoId)
            .Select(r => new { r.InsumoId, r.Insumo.Nombre, r.Insumo.UnidadMedida, r.CantidadPorUnidad })
            .OrderBy(r => r.Nombre)
            .ToListAsync(ct);

        var ids = receta.Select(r => r.InsumoId).ToList();

        var disponibles = await db.InsumosAlmacenamiento
            .Where(s => ids.Contains(s.InsumoId))
            .GroupBy(s => s.InsumoId)
            .Select(g => new { InsumoId = g.Key, Cantidad = g.Sum(x => x.CantidadActual) })
            .ToDictionaryAsync(x => x.InsumoId, x => x.Cantidad, ct);

        return receta.Select(r =>
        {
            var requerido = r.CantidadPorUnidad * cantidad;
            var disponible = disponibles.GetValueOrDefault(r.InsumoId);
            return new RequerimientoResponse(
                r.InsumoId,
                r.Nombre,
                r.UnidadMedida,
                requerido,
                disponible,
                disponible >= requerido,
                Math.Max(0m, requerido - disponible));
        }).ToList();
    }

    private static OrdenDetalleResponse ConstruirDetalle(OrdenProduccion orden)
    {
        var consumos = orden.Consumos
            .OrderBy(c => c.Insumo.Nombre)
            .Select(c => new ConsumoOrdenResponse(
                c.InsumoId,
                c.Insumo.Nombre,
                c.Insumo.UnidadMedida,
                c.CantidadPrevista,
                c.CantidadConsumida ?? 0m,
                c.CostoUnitario,
                (c.CantidadConsumida ?? 0m) * (c.CostoUnitario ?? 0m)))
            .ToList();

        var lotes = orden.Lotes
            .Select(l => new LoteResumenResponse(
                l.LoteId,
                l.CodigoLote,
                l.FechaElaboracion,
                l.FechaVencimiento,
                l.CantidadAprobada,
                l.CantidadRechazada,
                l.CostoUnitario,
                l.Estado))
            .ToList();

        var perdidas = orden.Lotes
            .SelectMany(l => l.Perdidas)
            .Select(p => new PerdidaResponse(p.PerdidaId, p.Motivo, p.Cantidad))
            .ToList();

        var costoTotal = consumos.Sum(c => c.ImporteConsumido);
        var aprobadas = lotes.Sum(l => l.CantidadAprobada);

        return new OrdenDetalleResponse(
            orden.OrdenId,
            orden.ProductoId,
            orden.Producto.Nombre,
            orden.FechaCreacion,
            orden.FechaInicio,
            orden.FechaFinalizacion,
            orden.CantidadPlanificada,
            orden.Estado,
            orden.Observaciones,
            costoTotal,
            aprobadas > 0 ? costoTotal / aprobadas : null,
            aprobadas == 0 && costoTotal > 0,
            consumos,
            lotes,
            perdidas);
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
