using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Promociones;

/// <summary>
/// Casos de uso de promociones (RF42, RF43, RF44). Sin dependencias de HTTP.
/// </summary>
public sealed class PromocionServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    private static readonly string[] TiposDescuento = ["porcentaje", "monto", "precio_fijo"];

    public async Task<Resultado<ResultadoPaginado<PromocionResponse>>> ListarAsync(
        FiltroPromociones filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);
        var hoy = Reloj.Hoy;

        var consulta = db.Promociones.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Estado == estado);
        }

        if (filtro.Vigentes is true)
        {
            consulta = consulta.Where(p => p.Estado == "activa" && p.FechaInicio <= hoy && p.FechaFin >= hoy);
        }

        var total = await consulta.CountAsync(ct);

        var filas = await consulta
            .OrderByDescending(p => p.FechaInicio)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Include(p => p.Productos)
            .ToListAsync(ct);

        var items = filas.Select(p => ARespuesta(p, hoy)).ToList();

        return Resultado<ResultadoPaginado<PromocionResponse>>.Ok(
            new ResultadoPaginado<PromocionResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<PromocionResponse>> ObtenerAsync(int promocionId, CancellationToken ct)
    {
        var promocion = await db.Promociones
            .AsNoTracking()
            .Include(p => p.Productos)
            .FirstOrDefaultAsync(p => p.PromocionId == promocionId, ct);

        return promocion is null
            ? Resultado<PromocionResponse>.NoEncontrado($"No existe la promocion {promocionId}.")
            : Resultado<PromocionResponse>.Ok(ARespuesta(promocion, Reloj.Hoy));
    }

    /// <summary>RF43 - promociones vigentes aplicables a un producto.</summary>
    public async Task<Resultado<List<PromocionResponse>>> ListarAplicablesAsync(
        int productoId,
        CancellationToken ct)
    {
        var hoy = Reloj.Hoy;

        var promociones = await db.Promociones
            .AsNoTracking()
            .Where(p => p.Estado == "activa"
                        && p.FechaInicio <= hoy
                        && p.FechaFin >= hoy
                        && (p.Productos.Count == 0 || p.Productos.Any(pp => pp.ProductoId == productoId)))
            .OrderBy(p => p.Nombre)
            .Select(p => new PromocionResponse(
                p.PromocionId,
                p.Nombre,
                p.Descripcion,
                p.TipoDescuento,
                p.ValorDescuento,
                p.Condiciones,
                p.FechaInicio,
                p.FechaFin,
                p.Combinable,
                p.Estado,
                true,
                p.Productos.Select(pp => pp.ProductoId).ToList()))
            .ToListAsync(ct);

        return Resultado<List<PromocionResponse>>.Ok(promociones);
    }

    public async Task<Resultado<PromocionResponse>> CrearAsync(
        int empleadoId,
        CrearPromocionRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 100);
        validador.EnConjunto("tipoDescuento", peticion.TipoDescuento, TiposDescuento);

        if (peticion.ValorDescuento is null or < 0)
        {
            validador.Agregar("valorDescuento", "Es obligatorio y no puede ser negativo.");
        }

        var tipo = (peticion.TipoDescuento ?? string.Empty).Trim().ToLowerInvariant();

        if (tipo == "porcentaje" && peticion.ValorDescuento is > 100)
        {
            validador.Agregar("valorDescuento", "Un porcentaje no puede superar 100.");
        }

        if (peticion.FechaInicio is null)
        {
            validador.Agregar("fechaInicio", "Es obligatoria.");
        }

        if (peticion.FechaFin is null)
        {
            validador.Agregar("fechaFin", "Es obligatoria.");
        }

        if (peticion.FechaInicio is not null && peticion.FechaFin is not null
            && peticion.FechaFin < peticion.FechaInicio)
        {
            validador.Agregar("fechaFin", "Debe ser igual o posterior a la fecha de inicio.");
        }

        if (validador.HayErrores)
        {
            return Resultado<PromocionResponse>.Invalido(validador.Errores);
        }

        var productoIds = (peticion.ProductoIds ?? new List<int>()).Distinct().ToList();

        var invalido = await ValidarProductosAsync(productoIds, ct);
        if (invalido is not null)
        {
            return Resultado<PromocionResponse>.Invalido(invalido);
        }

        var promocion = new Promocion
        {
            Nombre = peticion.Nombre!.Trim(),
            Descripcion = Limpio(peticion.Descripcion),
            TipoDescuento = tipo,
            ValorDescuento = peticion.ValorDescuento!.Value,
            Condiciones = Limpio(peticion.Condiciones),
            FechaInicio = peticion.FechaInicio!.Value,
            FechaFin = peticion.FechaFin!.Value,
            Combinable = peticion.Combinable ?? false,
            Estado = "activa"
        };

        db.Promociones.Add(promocion);
        await db.SaveChangesAsync(ct);

        if (productoIds.Count > 0)
        {
            db.PromocionesProducto.AddRange(productoIds.Select(productoId => new PromocionProducto
            {
                PromocionId = promocion.PromocionId,
                ProductoId = productoId
            }));
            await db.SaveChangesAsync(ct);
        }

        await auditoria.RegistrarAsync(
            "promocion",
            promocion.PromocionId.ToString(),
            "INSERT",
            null,
            new
            {
                promocion.PromocionId,
                promocion.Nombre,
                promocion.TipoDescuento,
                promocion.ValorDescuento,
                promocion.FechaInicio,
                promocion.FechaFin,
                promocion.Combinable,
                productoIds
            },
            empleadoId,
            null,
            ct);

        return Resultado<PromocionResponse>.Creado(
            new PromocionResponse(
                promocion.PromocionId,
                promocion.Nombre,
                promocion.Descripcion,
                promocion.TipoDescuento,
                promocion.ValorDescuento,
                promocion.Condiciones,
                promocion.FechaInicio,
                promocion.FechaFin,
                promocion.Combinable,
                promocion.Estado,
                true,
                productoIds),
            $"/api/promociones/{promocion.PromocionId}");
    }

    public async Task<Resultado<PromocionResponse>> ActualizarAsync(
        int empleadoId,
        int promocionId,
        ActualizarPromocionRequest peticion,
        CancellationToken ct)
    {
        var promocion = await db.Promociones
            .Include(p => p.Productos)
            .FirstOrDefaultAsync(p => p.PromocionId == promocionId, ct);

        if (promocion is null)
        {
            return Resultado<PromocionResponse>.NoEncontrado($"No existe la promocion {promocionId}.");
        }

        var validador = new Validador();

        var nombre = string.IsNullOrWhiteSpace(peticion.Nombre) ? promocion.Nombre : peticion.Nombre.Trim();
        var tipo = string.IsNullOrWhiteSpace(peticion.TipoDescuento)
            ? promocion.TipoDescuento
            : peticion.TipoDescuento.Trim().ToLowerInvariant();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? promocion.Estado
            : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("nombre", nombre, 100);
        validador.EnConjunto("tipoDescuento", tipo, TiposDescuento);
        validador.EnConjunto("estado", estado, "activa", "inactiva");

        if (peticion.ValorDescuento is < 0)
        {
            validador.Agregar("valorDescuento", "No puede ser negativo.");
        }

        if (tipo == "porcentaje" && (peticion.ValorDescuento ?? promocion.ValorDescuento) > 100)
        {
            validador.Agregar("valorDescuento", "Un porcentaje no puede superar 100.");
        }

        var fechaInicio = peticion.FechaInicio ?? promocion.FechaInicio;
        var fechaFin = peticion.FechaFin ?? promocion.FechaFin;

        if (fechaFin < fechaInicio)
        {
            validador.Agregar("fechaFin", "Debe ser igual o posterior a la fecha de inicio.");
        }

        if (validador.HayErrores)
        {
            return Resultado<PromocionResponse>.Invalido(validador.Errores);
        }

        var productoIds = peticion.ProductoIds?.Distinct().ToList();

        if (productoIds is { Count: > 0 })
        {
            var invalido = await ValidarProductosAsync(productoIds, ct);
            if (invalido is not null)
            {
                return Resultado<PromocionResponse>.Invalido(invalido);
            }
        }

        var anterior = new
        {
            promocion.Nombre,
            promocion.TipoDescuento,
            promocion.ValorDescuento,
            promocion.FechaInicio,
            promocion.FechaFin,
            promocion.Combinable,
            promocion.Estado
        };

        promocion.Nombre = nombre;
        promocion.Descripcion = Limpio(peticion.Descripcion) ?? promocion.Descripcion;
        promocion.TipoDescuento = tipo;
        promocion.ValorDescuento = peticion.ValorDescuento ?? promocion.ValorDescuento;
        promocion.Condiciones = Limpio(peticion.Condiciones) ?? promocion.Condiciones;
        promocion.FechaInicio = fechaInicio;
        promocion.FechaFin = fechaFin;
        promocion.Combinable = peticion.Combinable ?? promocion.Combinable;
        promocion.Estado = estado;

        if (productoIds is not null)
        {
            db.PromocionesProducto.RemoveRange(promocion.Productos);
            db.PromocionesProducto.AddRange(productoIds.Select(productoId => new PromocionProducto
            {
                PromocionId = promocion.PromocionId,
                ProductoId = productoId
            }));
        }

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "promocion",
            promocion.PromocionId.ToString(),
            "UPDATE",
            anterior,
            new
            {
                promocion.Nombre,
                promocion.TipoDescuento,
                promocion.ValorDescuento,
                promocion.FechaInicio,
                promocion.FechaFin,
                promocion.Combinable,
                promocion.Estado
            },
            empleadoId,
            null,
            ct);

        return Resultado<PromocionResponse>.Ok(new PromocionResponse(
            promocion.PromocionId,
            promocion.Nombre,
            promocion.Descripcion,
            promocion.TipoDescuento,
            promocion.ValorDescuento,
            promocion.Condiciones,
            promocion.FechaInicio,
            promocion.FechaFin,
            promocion.Combinable,
            promocion.Estado,
            promocion.Estado == "activa" && promocion.FechaInicio <= Reloj.Hoy && promocion.FechaFin >= Reloj.Hoy,
            productoIds ?? promocion.Productos.Select(pp => pp.ProductoId).OrderBy(id => id).ToList()));
    }

    /// <summary>RF44 - condiciones y descuento tal como quedaron en la venta.</summary>
    public async Task<Resultado<List<PromocionAplicadaResponse>>> ListarAplicadasAsync(
        int ventaId,
        CancellationToken ct)
    {
        if (!await db.Ventas.AnyAsync(v => v.VentaId == ventaId, ct))
        {
            return Resultado<List<PromocionAplicadaResponse>>.NoEncontrado($"No existe la venta {ventaId}.");
        }

        var aplicadas = await db.VentasPromocion
            .AsNoTracking()
            .Where(vp => vp.VentaId == ventaId)
            .Join(
                db.Promociones.AsNoTracking(),
                vp => vp.PromocionId,
                p => p.PromocionId,
                (vp, p) => new PromocionAplicadaResponse(
                    vp.PromocionId,
                    p.Nombre,
                    vp.DescuentoAplicado,
                    vp.CondicionesAplicadas))
            .ToListAsync(ct);

        return Resultado<List<PromocionAplicadaResponse>>.Ok(aplicadas);
    }

    // ---------- auxiliares ----------

    private async Task<Dictionary<string, string[]>?> ValidarProductosAsync(
        List<int> productoIds,
        CancellationToken ct)
    {
        if (productoIds.Count == 0)
        {
            return null;
        }

        var existentes = await db.Productos
            .Where(p => productoIds.Contains(p.ProductoId))
            .Select(p => p.ProductoId)
            .ToListAsync(ct);

        var faltantes = productoIds.Except(existentes).ToList();

        return faltantes.Count == 0
            ? null
            : new Dictionary<string, string[]>
            {
                ["productoIds"] = [$"Productos inexistentes: {string.Join(", ", faltantes)}."]
            };
    }

    private static PromocionResponse ARespuesta(Promocion promocion, DateOnly hoy)
        => new(
            promocion.PromocionId,
            promocion.Nombre,
            promocion.Descripcion,
            promocion.TipoDescuento,
            promocion.ValorDescuento,
            promocion.Condiciones,
            promocion.FechaInicio,
            promocion.FechaFin,
            promocion.Combinable,
            promocion.Estado,
            promocion.Estado == "activa" && promocion.FechaInicio <= hoy && promocion.FechaFin >= hoy,
            promocion.Productos.Select(pp => pp.ProductoId).OrderBy(id => id).ToList());

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
