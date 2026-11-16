using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Productos;

/// <summary>
/// Casos de uso de productos (RF19, RF20) y formatos de empaque (RF102). Sin dependencias de HTTP.
/// </summary>
public sealed class ProductoServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<ProductoResumenResponse>>> ListarAsync(
        FiltroProductos filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);
        var hoy = Reloj.Hoy;

        var consulta = db.Productos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = filtro.Texto.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Nombre.ToLower().Contains(patron));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            var categoria = filtro.Categoria.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Categoria.ToLower() == categoria);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Estado == estado);
        }

        if (filtro.SoloDisponibles is true)
        {
            consulta = consulta.Where(p => db.StocksLote
                .Where(s => s.Formato.ProductoId == p.ProductoId
                            && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
                .Sum(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)) > 0);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderBy(p => p.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(p => new ProductoResumenResponse(
                p.ProductoId,
                p.Nombre,
                p.Categoria,
                p.Presentacion,
                p.UnidadVenta,
                p.Precio,
                p.ImagenUrl,
                p.Estado,
                p.SujetoVencimiento,
                p.EsRetornable,
                p.Formatos.Count(),
                db.StocksLote
                    .Where(s => s.Formato.ProductoId == p.ProductoId
                                && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
                    .Sum(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)) ?? 0,
                (db.StocksLote
                    .Where(s => s.Formato.ProductoId == p.ProductoId
                                && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
                    .Sum(s => (int?)(s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)) ?? 0) <= p.NivelMinimo))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<ProductoResumenResponse>>.Ok(
            new ResultadoPaginado<ProductoResumenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<List<string>>> ListarCategoriasAsync(CancellationToken ct)
    {
        var categorias = await db.Productos
            .AsNoTracking()
            .Select(p => p.Categoria)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(ct);

        return Resultado<List<string>>.Ok(categorias);
    }

    public async Task<Resultado<ProductoDetalleResponse>> ObtenerAsync(int productoId, CancellationToken ct)
    {
        var detalle = await ConstruirDetalleAsync(productoId, ct);

        return detalle is null
            ? Resultado<ProductoDetalleResponse>.NoEncontrado($"No existe el producto {productoId}.")
            : Resultado<ProductoDetalleResponse>.Ok(detalle);
    }

    public async Task<Resultado<List<FormatoResponse>>> ListarFormatosAsync(
        int productoId,
        CancellationToken ct)
    {
        if (!await db.Productos.AnyAsync(p => p.ProductoId == productoId, ct))
        {
            return Resultado<List<FormatoResponse>>.NoEncontrado($"No existe el producto {productoId}.");
        }

        var hoy = Reloj.Hoy;
        var disponibles = await DisponiblesPorFormatoAsync(productoId, hoy, ct);

        var precioBase = await db.Productos
            .Where(p => p.ProductoId == productoId)
            .Select(p => p.Precio)
            .FirstAsync(ct);

        var formatos = await db.FormatosPaquete
            .AsNoTracking()
            .Where(f => f.ProductoId == productoId)
            .OrderBy(f => f.Nombre)
            .ToListAsync(ct);

        return Resultado<List<FormatoResponse>>.Ok(formatos.Select(f => new FormatoResponse(
            f.FormatoId,
            f.ProductoId,
            f.Nombre,
            f.UnidadesPorPaquete,
            f.PesoPaquete,
            f.PrecioPaquete,
            f.PrecioPaquete ?? precioBase,
            f.Estado,
            disponibles.GetValueOrDefault(f.FormatoId))).ToList());
    }

    public async Task<Resultado<ProductoDetalleResponse>> CrearAsync(
        int empleadoId,
        CrearProductoRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 100);
        validador.Requerido("categoria", peticion.Categoria, 50);
        validador.Requerido("presentacion", peticion.Presentacion, 50);
        validador.Requerido("unidadVenta", peticion.UnidadVenta, 30);

        if (peticion.Precio is null or < 0)
        {
            validador.Agregar("precio", "Es obligatorio y no puede ser negativo.");
        }

        if (peticion.PesoUnitario is < 0)
        {
            validador.Agregar("pesoUnitario", "No puede ser negativo.");
        }

        if (peticion.NivelMinimo is < 0)
        {
            validador.Agregar("nivelMinimo", "No puede ser negativo.");
        }

        if (peticion.PlazoAlertaVencimiento is < 0)
        {
            validador.Agregar("plazoAlertaVencimiento", "No puede ser negativo.");
        }

        if (peticion.SujetoVencimiento is true && peticion.PlazoAlertaVencimiento is null)
        {
            validador.Agregar("plazoAlertaVencimiento",
                "Es obligatorio para productos sujetos a vencimiento.");
        }

        if (validador.HayErrores)
        {
            return Resultado<ProductoDetalleResponse>.Invalido(validador.Errores);
        }

        var producto = new Producto
        {
            Nombre = peticion.Nombre!.Trim(),
            Descripcion = Limpio(peticion.Descripcion),
            Categoria = peticion.Categoria!.Trim(),
            Presentacion = peticion.Presentacion!.Trim(),
            UnidadVenta = peticion.UnidadVenta!.Trim(),
            PesoUnitario = peticion.PesoUnitario ?? 0m,
            Precio = peticion.Precio!.Value,
            ImagenUrl = Limpio(peticion.ImagenUrl),
            NivelMinimo = peticion.NivelMinimo ?? 0,
            SujetoVencimiento = peticion.SujetoVencimiento ?? false,
            PlazoAlertaVencimiento = peticion.SujetoVencimiento is true ? peticion.PlazoAlertaVencimiento : null,
            EsRetornable = peticion.EsRetornable ?? false,
            Estado = "activo"
        };

        db.Productos.Add(producto);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "producto",
            producto.ProductoId.ToString(),
            "INSERT",
            null,
            new { producto.ProductoId, producto.Nombre, producto.Categoria, producto.Precio, producto.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<ProductoDetalleResponse>.Creado(
            (await ConstruirDetalleAsync(producto.ProductoId, ct))!,
            $"/api/productos/{producto.ProductoId}");
    }

    public async Task<Resultado<ProductoDetalleResponse>> ActualizarAsync(
        int empleadoId,
        int productoId,
        ActualizarProductoRequest peticion,
        CancellationToken ct)
    {
        var producto = await db.Productos.FirstOrDefaultAsync(p => p.ProductoId == productoId, ct);
        if (producto is null)
        {
            return Resultado<ProductoDetalleResponse>.NoEncontrado($"No existe el producto {productoId}.");
        }

        var validador = new Validador();

        var nombre = string.IsNullOrWhiteSpace(peticion.Nombre) ? producto.Nombre : peticion.Nombre.Trim();
        var categoria = string.IsNullOrWhiteSpace(peticion.Categoria) ? producto.Categoria : peticion.Categoria.Trim();
        var presentacion = string.IsNullOrWhiteSpace(peticion.Presentacion) ? producto.Presentacion : peticion.Presentacion.Trim();
        var unidad = string.IsNullOrWhiteSpace(peticion.UnidadVenta) ? producto.UnidadVenta : peticion.UnidadVenta.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado) ? producto.Estado : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("nombre", nombre, 100);
        validador.Requerido("categoria", categoria, 50);
        validador.Requerido("presentacion", presentacion, 50);
        validador.Requerido("unidadVenta", unidad, 30);
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (peticion.Precio is < 0)
        {
            validador.Agregar("precio", "No puede ser negativo.");
        }

        if (peticion.PesoUnitario is < 0)
        {
            validador.Agregar("pesoUnitario", "No puede ser negativo.");
        }

        if (peticion.NivelMinimo is < 0)
        {
            validador.Agregar("nivelMinimo", "No puede ser negativo.");
        }

        if (peticion.PlazoAlertaVencimiento is < 0)
        {
            validador.Agregar("plazoAlertaVencimiento", "No puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<ProductoDetalleResponse>.Invalido(validador.Errores);
        }

        var anterior = new
        {
            producto.Nombre,
            producto.Descripcion,
            producto.Categoria,
            producto.Presentacion,
            producto.UnidadVenta,
            producto.PesoUnitario,
            producto.Precio,
            producto.ImagenUrl,
            producto.NivelMinimo,
            producto.SujetoVencimiento,
            producto.PlazoAlertaVencimiento,
            producto.EsRetornable,
            producto.Estado
        };

        producto.Nombre = nombre;
        producto.Descripcion = Limpio(peticion.Descripcion) ?? producto.Descripcion;
        producto.Categoria = categoria;
        producto.Presentacion = presentacion;
        producto.UnidadVenta = unidad;
        producto.PesoUnitario = peticion.PesoUnitario ?? producto.PesoUnitario;
        producto.Precio = peticion.Precio ?? producto.Precio;
        producto.ImagenUrl = Limpio(peticion.ImagenUrl) ?? producto.ImagenUrl;
        producto.NivelMinimo = peticion.NivelMinimo ?? producto.NivelMinimo;
        producto.SujetoVencimiento = peticion.SujetoVencimiento ?? producto.SujetoVencimiento;
        producto.PlazoAlertaVencimiento = peticion.PlazoAlertaVencimiento ?? producto.PlazoAlertaVencimiento;
        producto.EsRetornable = peticion.EsRetornable ?? producto.EsRetornable;
        producto.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "producto",
            producto.ProductoId.ToString(),
            "UPDATE",
            anterior,
            new
            {
                producto.Nombre,
                producto.Descripcion,
                producto.Categoria,
                producto.Presentacion,
                producto.UnidadVenta,
                producto.PesoUnitario,
                producto.Precio,
                producto.ImagenUrl,
                producto.NivelMinimo,
                producto.SujetoVencimiento,
                producto.PlazoAlertaVencimiento,
                producto.EsRetornable,
                producto.Estado
            },
            empleadoId,
            null,
            ct);

        return Resultado<ProductoDetalleResponse>.Ok((await ConstruirDetalleAsync(producto.ProductoId, ct))!);
    }

    public async Task<Resultado<FormatoResponse>> CrearFormatoAsync(
        int empleadoId,
        int productoId,
        CrearFormatoRequest peticion,
        CancellationToken ct)
    {
        if (!await db.Productos.AnyAsync(p => p.ProductoId == productoId, ct))
        {
            return Resultado<FormatoResponse>.NoEncontrado($"No existe el producto {productoId}.");
        }

        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 50);

        if (peticion.UnidadesPorPaquete is null or < 1)
        {
            validador.Agregar("unidadesPorPaquete", "Es obligatorio y debe ser mayor que cero.");
        }

        if (peticion.PesoPaquete is < 0)
        {
            validador.Agregar("pesoPaquete", "No puede ser negativo.");
        }

        if (peticion.PrecioPaquete is < 0)
        {
            validador.Agregar("precioPaquete", "No puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<FormatoResponse>.Invalido(validador.Errores);
        }

        var nombre = peticion.Nombre!.Trim();
        if (await db.FormatosPaquete.AnyAsync(f => f.ProductoId == productoId && f.Nombre == nombre, ct))
        {
            return Resultado<FormatoResponse>.Conflicto("formato_duplicado",
                $"El producto ya tiene un formato llamado '{nombre}'.");
        }

        var formato = new FormatoPaquete
        {
            ProductoId = productoId,
            Nombre = nombre,
            UnidadesPorPaquete = peticion.UnidadesPorPaquete!.Value,
            PesoPaquete = peticion.PesoPaquete,
            PrecioPaquete = peticion.PrecioPaquete,
            Estado = "activo"
        };

        db.FormatosPaquete.Add(formato);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "formato_paquete",
            formato.FormatoId.ToString(),
            "INSERT",
            null,
            new { formato.FormatoId, formato.ProductoId, formato.Nombre, formato.UnidadesPorPaquete, formato.PrecioPaquete, formato.Estado },
            empleadoId,
            null,
            ct);

        var precioBase = await db.Productos
            .Where(p => p.ProductoId == productoId)
            .Select(p => p.Precio)
            .FirstAsync(ct);

        return Resultado<FormatoResponse>.Creado(
            new FormatoResponse(
                formato.FormatoId,
                formato.ProductoId,
                formato.Nombre,
                formato.UnidadesPorPaquete,
                formato.PesoPaquete,
                formato.PrecioPaquete,
                formato.PrecioPaquete ?? precioBase,
                formato.Estado,
                0),
            $"/api/productos/{productoId}/formatos/{formato.FormatoId}");
    }

    public async Task<Resultado<FormatoResponse>> ActualizarFormatoAsync(
        int empleadoId,
        int productoId,
        int formatoId,
        ActualizarFormatoRequest peticion,
        CancellationToken ct)
    {
        var formato = await db.FormatosPaquete
            .FirstOrDefaultAsync(f => f.FormatoId == formatoId && f.ProductoId == productoId, ct);

        if (formato is null)
        {
            return Resultado<FormatoResponse>.NoEncontrado(
                $"No existe el formato {formatoId} para el producto {productoId}.");
        }

        var validador = new Validador();

        var nombre = string.IsNullOrWhiteSpace(peticion.Nombre) ? formato.Nombre : peticion.Nombre.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado) ? formato.Estado : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("nombre", nombre, 50);
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (peticion.UnidadesPorPaquete is < 1)
        {
            validador.Agregar("unidadesPorPaquete", "Debe ser mayor que cero.");
        }

        if (peticion.PesoPaquete is < 0)
        {
            validador.Agregar("pesoPaquete", "No puede ser negativo.");
        }

        if (peticion.PrecioPaquete is < 0)
        {
            validador.Agregar("precioPaquete", "No puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<FormatoResponse>.Invalido(validador.Errores);
        }

        if (!string.Equals(nombre, formato.Nombre, StringComparison.Ordinal)
            && await db.FormatosPaquete.AnyAsync(f => f.ProductoId == productoId && f.Nombre == nombre, ct))
        {
            return Resultado<FormatoResponse>.Conflicto("formato_duplicado",
                $"El producto ya tiene un formato llamado '{nombre}'.");
        }

        var anterior = new { formato.Nombre, formato.UnidadesPorPaquete, formato.PesoPaquete, formato.PrecioPaquete, formato.Estado };

        formato.Nombre = nombre;
        formato.UnidadesPorPaquete = peticion.UnidadesPorPaquete ?? formato.UnidadesPorPaquete;
        formato.PesoPaquete = peticion.PesoPaquete ?? formato.PesoPaquete;
        formato.PrecioPaquete = peticion.PrecioPaquete ?? formato.PrecioPaquete;
        formato.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "formato_paquete",
            formato.FormatoId.ToString(),
            "UPDATE",
            anterior,
            new { formato.Nombre, formato.UnidadesPorPaquete, formato.PesoPaquete, formato.PrecioPaquete, formato.Estado },
            empleadoId,
            null,
            ct);

        var hoy = Reloj.Hoy;
        var disponibles = await DisponiblesPorFormatoAsync(productoId, hoy, ct);

        var precioBase = await db.Productos
            .Where(p => p.ProductoId == productoId)
            .Select(p => p.Precio)
            .FirstAsync(ct);

        return Resultado<FormatoResponse>.Ok(new FormatoResponse(
            formato.FormatoId,
            formato.ProductoId,
            formato.Nombre,
            formato.UnidadesPorPaquete,
            formato.PesoPaquete,
            formato.PrecioPaquete,
            formato.PrecioPaquete ?? precioBase,
            formato.Estado,
            disponibles.GetValueOrDefault(formato.FormatoId)));
    }

    // ---------- auxiliares ----------

    private async Task<Dictionary<int, int>> DisponiblesPorFormatoAsync(
        int productoId,
        DateOnly hoy,
        CancellationToken ct)
    {
        var filas = await db.StocksLote
            .AsNoTracking()
            .Where(s => s.Formato.ProductoId == productoId
                        && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= hoy))
            .GroupBy(s => s.FormatoId)
            .Select(g => new
            {
                FormatoId = g.Key,
                Disponible = g.Sum(s => s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta)
            })
            .ToListAsync(ct);

        return filas.ToDictionary(f => f.FormatoId, f => f.Disponible);
    }

    private async Task<ProductoDetalleResponse?> ConstruirDetalleAsync(int productoId, CancellationToken ct)
    {
        var hoy = Reloj.Hoy;

        var producto = await db.Productos
            .AsNoTracking()
            .Where(p => p.ProductoId == productoId)
            .Select(p => new ProductoDetalleResponse(
                p.ProductoId,
                p.Nombre,
                p.Descripcion,
                p.Categoria,
                p.Presentacion,
                p.UnidadVenta,
                p.PesoUnitario,
                p.Precio,
                p.ImagenUrl,
                p.NivelMinimo,
                p.SujetoVencimiento,
                p.PlazoAlertaVencimiento,
                p.EsRetornable,
                p.Estado,
                0,
                false,
                new List<FormatoResponse>()))
            .FirstOrDefaultAsync(ct);

        if (producto is null)
        {
            return null;
        }

        var disponibles = await DisponiblesPorFormatoAsync(productoId, hoy, ct);

        var formatos = await db.FormatosPaquete
            .AsNoTracking()
            .Where(f => f.ProductoId == productoId)
            .OrderBy(f => f.Nombre)
            .Select(f => new FormatoResponse(
                f.FormatoId,
                f.ProductoId,
                f.Nombre,
                f.UnidadesPorPaquete,
                f.PesoPaquete,
                f.PrecioPaquete,
                f.PrecioPaquete ?? producto.Precio,
                f.Estado,
                disponibles.GetValueOrDefault(f.FormatoId)))
            .ToListAsync(ct);

        var total = formatos.Sum(f => f.Disponible);

        return producto with
        {
            Formatos = formatos,
            Disponible = total,
            BajoMinimo = total <= producto.NivelMinimo
        };
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
