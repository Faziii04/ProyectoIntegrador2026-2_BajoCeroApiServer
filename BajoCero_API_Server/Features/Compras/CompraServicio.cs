using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Compras;

/// <summary>
/// Casos de uso de compras (RF10) y recepcion de insumos (RF11). Sin dependencias de HTTP.
/// </summary>
public sealed class CompraServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<CompraResumenResponse>>> ListarAsync(
        FiltroCompras filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.PedidosInsumo.AsNoTracking();

        if (filtro.ProveedorId is not null)
        {
            consulta = consulta.Where(p => p.ProveedorId == filtro.ProveedorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Estado == estado);
        }

        if (filtro.Desde is not null)
        {
            consulta = consulta.Where(p => p.FechaPedido >= filtro.Desde.Value);
        }

        if (filtro.Hasta is not null)
        {
            consulta = consulta.Where(p => p.FechaPedido <= filtro.Hasta.Value);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(p => p.FechaPedido)
            .ThenByDescending(p => p.PedidoId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(p => new CompraResumenResponse(
                p.PedidoId,
                p.ProveedorId,
                p.Proveedor.RazonSocial,
                p.FechaPedido,
                p.FechaRecepcionEsperada,
                p.Estado,
                p.Detalles.Count(),
                p.Detalles.Sum(d => (decimal?)(d.CantidadSolicitada * d.CostoUnitario)) ?? 0m))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<CompraResumenResponse>>.Ok(
            new ResultadoPaginado<CompraResumenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<CompraDetalleResponse>> ObtenerAsync(int pedidoId, CancellationToken ct)
    {
        var pedido = await db.PedidosInsumo
            .AsNoTracking()
            .Include(p => p.Proveedor)
            .Include(p => p.Detalles).ThenInclude(d => d.Insumo)
            .Include(p => p.Recepciones).ThenInclude(r => r.Detalles).ThenInclude(d => d.Insumo)
            .Include(p => p.Recepciones).ThenInclude(r => r.Detalles).ThenInclude(d => d.Almacenamiento)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId, ct);

        return pedido is null
            ? Resultado<CompraDetalleResponse>.NoEncontrado($"No existe la compra {pedidoId}.")
            : Resultado<CompraDetalleResponse>.Ok(ConstruirDetalle(pedido));
    }

    public async Task<Resultado<List<RecepcionResponse>>> ListarRecepcionesAsync(
        int pedidoId,
        CancellationToken ct)
    {
        if (!await db.PedidosInsumo.AnyAsync(p => p.PedidoId == pedidoId, ct))
        {
            return Resultado<List<RecepcionResponse>>.NoEncontrado($"No existe la compra {pedidoId}.");
        }

        var recepciones = await db.RecepcionesPedido
            .AsNoTracking()
            .Where(r => r.PedidoId == pedidoId)
            .OrderBy(r => r.FechaRecepcion)
            .Select(r => new RecepcionResponse(
                r.RecepcionId,
                r.FechaRecepcion,
                r.EmpleadoId,
                r.Observaciones,
                r.Detalles.Select(d => new LineaRecepcionResponse(
                    d.InsumoId,
                    d.Insumo.Nombre,
                    d.AlmacenamientoId,
                    d.Almacenamiento.Nombre,
                    d.CantidadRecibida)).ToList()))
            .ToListAsync(ct);

        return Resultado<List<RecepcionResponse>>.Ok(recepciones);
    }

    public async Task<Resultado<CompraResumenResponse>> CrearAsync(
        int empleadoId,
        CrearCompraRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.ProveedorId is null)
        {
            validador.Agregar("proveedorId", "Es obligatorio.");
        }

        var lineas = peticion.Lineas ?? new List<LineaCompraRequest>();
        if (lineas.Count == 0)
        {
            validador.Agregar("lineas", "Debe incluir al menos un insumo.");
        }

        var idsInsumo = new List<int>();
        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];

            if (linea.InsumoId is null)
            {
                validador.Agregar($"lineas[{i}].insumoId", "Es obligatorio.");
                continue;
            }

            if (idsInsumo.Contains(linea.InsumoId.Value))
            {
                validador.Agregar($"lineas[{i}].insumoId", "El insumo esta repetido en la compra.");
            }
            else
            {
                idsInsumo.Add(linea.InsumoId.Value);
            }

            if (linea.Cantidad is null or <= 0)
            {
                validador.Agregar($"lineas[{i}].cantidad", "Debe ser mayor que cero.");
            }

            if (linea.CostoUnitario is null or < 0)
            {
                validador.Agregar($"lineas[{i}].costoUnitario", "Es obligatorio y no puede ser negativo.");
            }
        }

        if (validador.HayErrores)
        {
            return Resultado<CompraResumenResponse>.Invalido(validador.Errores);
        }

        var proveedor = await db.Proveedores.FirstOrDefaultAsync(p => p.ProveedorId == peticion.ProveedorId, ct);
        if (proveedor is null)
        {
            return Resultado<CompraResumenResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["proveedorId"] = [$"No existe el proveedor {peticion.ProveedorId}."]
            });
        }

        if (proveedor.Estado != "activo")
        {
            return Resultado<CompraResumenResponse>.Conflicto("proveedor_inactivo",
                $"El proveedor '{proveedor.RazonSocial}' esta inactivo y no admite compras nuevas.");
        }

        var insumos = await db.Insumos
            .Where(i => idsInsumo.Contains(i.InsumoId))
            .Select(i => new { i.InsumoId, i.Nombre, i.Estado })
            .ToListAsync(ct);

        var faltantes = idsInsumo.Except(insumos.Select(i => i.InsumoId)).ToList();
        if (faltantes.Count > 0)
        {
            return Resultado<CompraResumenResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["lineas"] = [$"Insumos inexistentes: {string.Join(", ", faltantes)}."]
            });
        }

        var inactivos = insumos.Where(i => i.Estado != "activo").Select(i => i.Nombre).ToList();
        if (inactivos.Count > 0)
        {
            return Resultado<CompraResumenResponse>.Conflicto("insumo_inactivo",
                $"Insumos inactivos: {string.Join(", ", inactivos)}.");
        }

        var pedido = new PedidoInsumo
        {
            ProveedorId = proveedor.ProveedorId,
            EmpleadoId = empleadoId,
            FechaPedido = peticion.FechaPedido ?? Reloj.Hoy,
            FechaRecepcionEsperada = peticion.FechaRecepcionEsperada,
            Observaciones = Limpio(peticion.Observaciones),
            Estado = "pendiente"
        };

        db.PedidosInsumo.Add(pedido);
        await db.SaveChangesAsync(ct);

        db.DetallesPedido.AddRange(lineas.Select(linea => new DetallePedido
        {
            PedidoId = pedido.PedidoId,
            InsumoId = linea.InsumoId!.Value,
            CantidadSolicitada = linea.Cantidad!.Value,
            CostoUnitario = linea.CostoUnitario!.Value
        }));

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "pedido_insumo",
            pedido.PedidoId.ToString(),
            "INSERT",
            null,
            new
            {
                pedido.PedidoId,
                pedido.ProveedorId,
                pedido.FechaPedido,
                pedido.Estado,
                lineas = lineas.Select(l => new { l.InsumoId, l.Cantidad, l.CostoUnitario })
            },
            empleadoId,
            null,
            ct);

        return Resultado<CompraResumenResponse>.Creado(
            new CompraResumenResponse(
                pedido.PedidoId,
                pedido.ProveedorId,
                proveedor.RazonSocial,
                pedido.FechaPedido,
                pedido.FechaRecepcionEsperada,
                pedido.Estado,
                lineas.Count,
                lineas.Sum(l => l.Cantidad!.Value * l.CostoUnitario!.Value)),
            $"/api/compras/{pedido.PedidoId}");
    }

    public async Task<Resultado<RecepcionResponse>> RecibirAsync(
        int empleadoId,
        int pedidoId,
        RecibirCompraRequest peticion,
        CancellationToken ct)
    {
        var pedido = await db.PedidosInsumo
            .Include(p => p.Detalles)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId, ct);

        if (pedido is null)
        {
            return Resultado<RecepcionResponse>.NoEncontrado($"No existe la compra {pedidoId}.");
        }

        if (pedido.Estado == "completo")
        {
            return Resultado<RecepcionResponse>.Conflicto("compra_ya_completa",
                "La compra ya fue recibida en su totalidad.");
        }

        var validador = new Validador();
        var lineas = peticion.Lineas ?? new List<LineaRecepcionRequest>();

        if (lineas.Count == 0)
        {
            validador.Agregar("lineas", "Debe incluir al menos un insumo recibido.");
        }

        var recibidos = await db.DetallesRecepcion
            .Where(d => d.Recepcion.PedidoId == pedidoId)
            .GroupBy(d => d.InsumoId)
            .Select(g => new { InsumoId = g.Key, Cantidad = g.Sum(x => x.CantidadRecibida) })
            .ToDictionaryAsync(x => x.InsumoId, x => x.Cantidad, ct);

        var pendientes = pedido.Detalles.ToDictionary(
            d => d.InsumoId,
            d => new
            {
                d.CostoUnitario,
                Pendiente = d.CantidadSolicitada - recibidos.GetValueOrDefault(d.InsumoId)
            });

        var vistos = new HashSet<int>();
        var solicitadas = new Dictionary<int, decimal>();

        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];

            if (linea.InsumoId is null)
            {
                validador.Agregar($"lineas[{i}].insumoId", "Es obligatorio.");
                continue;
            }

            if (!pendientes.TryGetValue(linea.InsumoId.Value, out var pendiente))
            {
                validador.Agregar($"lineas[{i}].insumoId",
                    $"El insumo {linea.InsumoId} no pertenece a la compra.");
                continue;
            }

            if (!vistos.Add(linea.InsumoId.Value))
            {
                validador.Agregar($"lineas[{i}].insumoId", "El insumo esta repetido en la recepcion.");
            }

            if (linea.AlmacenamientoId is null)
            {
                validador.Agregar($"lineas[{i}].almacenamientoId", "Es obligatorio.");
            }

            if (linea.Cantidad is null or <= 0)
            {
                validador.Agregar($"lineas[{i}].cantidad", "Debe ser mayor que cero.");
                continue;
            }

            var acumulado = solicitadas.GetValueOrDefault(linea.InsumoId.Value) + linea.Cantidad.Value;
            solicitadas[linea.InsumoId.Value] = acumulado;

            if (acumulado > pendiente.Pendiente)
            {
                validador.Agregar($"lineas[{i}].cantidad",
                    $"Supera la cantidad pendiente ({pendiente.Pendiente:0.####}).");
            }
        }

        var idsAlmacen = lineas
            .Where(l => l.AlmacenamientoId is not null)
            .Select(l => l.AlmacenamientoId!.Value)
            .Distinct()
            .ToList();

        var almacenes = await db.Almacenamientos
            .Where(a => idsAlmacen.Contains(a.AlmacenamientoId))
            .ToDictionaryAsync(a => a.AlmacenamientoId, a => a.Estado, ct);

        foreach (var almacenId in idsAlmacen.Where(id => !almacenes.ContainsKey(id)))
        {
            validador.Agregar("lineas", $"No existe el almacen {almacenId}.");
        }

        foreach (var almacenId in idsAlmacen.Where(id =>
                     almacenes.TryGetValue(id, out var estado) && estado != "activo"))
        {
            validador.Agregar("lineas", $"El almacen {almacenId} esta inactivo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<RecepcionResponse>.Invalido(validador.Errores);
        }

        var ahora = Reloj.Ahora;

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        var recepcion = new RecepcionPedido
        {
            PedidoId = pedidoId,
            EmpleadoId = empleadoId,
            FechaRecepcion = ahora,
            Observaciones = Limpio(peticion.Observaciones)
        };

        db.RecepcionesPedido.Add(recepcion);
        await db.SaveChangesAsync(ct);

        var detalles = lineas.Select(linea => new DetalleRecepcion
        {
            RecepcionId = recepcion.RecepcionId,
            InsumoId = linea.InsumoId!.Value,
            AlmacenamientoId = linea.AlmacenamientoId!.Value,
            CantidadRecibida = linea.Cantidad!.Value
        }).ToList();

        db.DetallesRecepcion.AddRange(detalles);
        await db.SaveChangesAsync(ct);

        foreach (var detalle in detalles)
        {
            var stock = await db.InsumosAlmacenamiento.FirstOrDefaultAsync(
                s => s.InsumoId == detalle.InsumoId && s.AlmacenamientoId == detalle.AlmacenamientoId, ct);

            if (stock is null)
            {
                stock = new InsumoAlmacenamiento
                {
                    InsumoId = detalle.InsumoId,
                    AlmacenamientoId = detalle.AlmacenamientoId,
                    CantidadActual = 0m,
                    FechaUltimaActualizacion = ahora
                };
                db.InsumosAlmacenamiento.Add(stock);
            }

            stock.CantidadActual += detalle.CantidadRecibida;
            stock.FechaUltimaActualizacion = ahora;

            db.MovimientosInventario.Add(new MovimientoInventario
            {
                Tipo = "recepcion",
                FechaHora = ahora,
                InsumoId = detalle.InsumoId,
                AlmacenamientoDestinoId = detalle.AlmacenamientoId,
                Cantidad = detalle.CantidadRecibida,
                Motivo = "Recepcion de compra",
                EmpleadoId = empleadoId,
                OperacionOrigen = "recepcion_pedido",
                OperacionOrigenId = recepcion.RecepcionId
            });
        }

        await db.SaveChangesAsync(ct);

        // Costo promedio ponderado con lo recibido (base del costo de produccion, RF18).
        foreach (var detalle in detalles)
        {
            var costoLinea = pendientes[detalle.InsumoId].CostoUnitario;

            var existencias = await db.InsumosAlmacenamiento
                .Where(s => s.InsumoId == detalle.InsumoId)
                .ToListAsync(ct);

            var cantidadTotal = existencias.Sum(s => s.CantidadActual);
            var cantidadPrevia = cantidadTotal - detalle.CantidadRecibida;

            var insumo = await db.Insumos.FirstAsync(i => i.InsumoId == detalle.InsumoId, ct);

            insumo.CostoPromedio = cantidadTotal > 0
                ? ((cantidadPrevia * insumo.CostoPromedio) + (detalle.CantidadRecibida * costoLinea)) / cantidadTotal
                : costoLinea;
        }

        await db.SaveChangesAsync(ct);

        var recibidosFinal = await db.DetallesRecepcion
            .Where(d => d.Recepcion.PedidoId == pedidoId)
            .GroupBy(d => d.InsumoId)
            .Select(g => new { InsumoId = g.Key, Cantidad = g.Sum(x => x.CantidadRecibida) })
            .ToDictionaryAsync(x => x.InsumoId, x => x.Cantidad, ct);

        var completo = pedido.Detalles.All(d =>
            recibidosFinal.GetValueOrDefault(d.InsumoId) >= d.CantidadSolicitada);

        var algoRecibido = recibidosFinal.Values.Any(v => v > 0);

        var estadoAnterior = pedido.Estado;
        pedido.Estado = completo ? "completo" : algoRecibido ? "parcial" : "pendiente";

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        await auditoria.RegistrarAsync(
            "recepcion_pedido",
            recepcion.RecepcionId.ToString(),
            "INSERT",
            new { estadoCompras = estadoAnterior },
            new
            {
                recepcion.RecepcionId,
                recepcion.PedidoId,
                estadoCompras = pedido.Estado,
                lineas = detalles.Select(d => new { d.InsumoId, d.AlmacenamientoId, d.CantidadRecibida })
            },
            empleadoId,
            null,
            ct);

        var lineasRespuesta = await db.DetallesRecepcion
            .AsNoTracking()
            .Where(d => d.RecepcionId == recepcion.RecepcionId)
            .Select(d => new LineaRecepcionResponse(
                d.InsumoId,
                d.Insumo.Nombre,
                d.AlmacenamientoId,
                d.Almacenamiento.Nombre,
                d.CantidadRecibida))
            .ToListAsync(ct);

        return Resultado<RecepcionResponse>.Creado(
            new RecepcionResponse(
                recepcion.RecepcionId,
                recepcion.FechaRecepcion,
                recepcion.EmpleadoId,
                recepcion.Observaciones,
                lineasRespuesta),
            $"/api/compras/{pedidoId}/recepciones/{recepcion.RecepcionId}");
    }

    private static CompraDetalleResponse ConstruirDetalle(PedidoInsumo pedido)
    {
        var recibidos = pedido.Recepciones
            .SelectMany(r => r.Detalles)
            .GroupBy(d => d.InsumoId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.CantidadRecibida));

        var lineas = pedido.Detalles
            .OrderBy(d => d.Insumo.Nombre)
            .Select(d =>
            {
                var recibido = recibidos.GetValueOrDefault(d.InsumoId);
                return new LineaCompraResponse(
                    d.InsumoId,
                    d.Insumo.Nombre,
                    d.Insumo.UnidadMedida,
                    d.CantidadSolicitada,
                    recibido,
                    d.CantidadSolicitada - recibido,
                    d.CostoUnitario,
                    d.CantidadSolicitada * d.CostoUnitario);
            })
            .ToList();

        var recepciones = pedido.Recepciones
            .OrderBy(r => r.FechaRecepcion)
            .Select(r => new RecepcionResponse(
                r.RecepcionId,
                r.FechaRecepcion,
                r.EmpleadoId,
                r.Observaciones,
                r.Detalles.Select(d => new LineaRecepcionResponse(
                    d.InsumoId,
                    d.Insumo.Nombre,
                    d.AlmacenamientoId,
                    d.Almacenamiento.Nombre,
                    d.CantidadRecibida)).ToList()))
            .ToList();

        return new CompraDetalleResponse(
            pedido.PedidoId,
            pedido.ProveedorId,
            pedido.Proveedor.RazonSocial,
            pedido.FechaPedido,
            pedido.FechaRecepcionEsperada,
            pedido.Estado,
            pedido.Observaciones,
            lineas.Sum(l => l.Importe),
            lineas,
            recepciones);
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
