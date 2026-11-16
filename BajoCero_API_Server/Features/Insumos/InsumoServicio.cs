using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Insumos;

/// <summary>Casos de uso de insumos (RF08, RF09). Sin dependencias de HTTP.</summary>
public sealed class InsumoServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<InsumoResumenResponse>>> ListarAsync(
        FiltroInsumos filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.Insumos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = filtro.Texto.Trim().ToLowerInvariant();
            consulta = consulta.Where(i => i.Nombre.ToLower().Contains(patron));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(i => i.Estado == estado);
        }

        if (filtro.BajoMinimo is true)
        {
            consulta = consulta.Where(i =>
                (i.Existencias.Sum(e => (decimal?)e.CantidadActual) ?? 0m) <= i.NivelMinimo);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderBy(i => i.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(i => new InsumoResumenResponse(
                i.InsumoId,
                i.Nombre,
                i.UnidadMedida,
                i.NivelMinimo,
                i.CostoPromedio,
                i.Estado,
                i.Existencias.Sum(e => (decimal?)e.CantidadActual) ?? 0m,
                (i.Existencias.Sum(e => (decimal?)e.CantidadActual) ?? 0m) <= i.NivelMinimo))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<InsumoResumenResponse>>.Ok(
            new ResultadoPaginado<InsumoResumenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<InsumoDetalleResponse>> ObtenerAsync(int insumoId, CancellationToken ct)
    {
        var insumo = await CargarAsync(insumoId, ct);

        return insumo is null
            ? Resultado<InsumoDetalleResponse>.NoEncontrado($"No existe el insumo {insumoId}.")
            : Resultado<InsumoDetalleResponse>.Ok(ConstruirDetalle(insumo));
    }

    public async Task<Resultado<InsumoDetalleResponse>> CrearAsync(
        int empleadoId,
        CrearInsumoRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 100);
        validador.Requerido("unidadMedida", peticion.UnidadMedida, 20);

        if (peticion.NivelMinimo is < 0)
        {
            validador.Agregar("nivelMinimo", "No puede ser negativo.");
        }

        var almacenes = (peticion.AlmacenamientoIds ?? new List<int>()).Distinct().ToList();

        if (almacenes.Count > 0)
        {
            var existentes = await db.Almacenamientos
                .Where(a => almacenes.Contains(a.AlmacenamientoId))
                .Select(a => a.AlmacenamientoId)
                .ToListAsync(ct);

            var faltantes = almacenes.Except(existentes).ToList();
            if (faltantes.Count > 0)
            {
                validador.Agregar("almacenamientoIds",
                    $"Almacenes inexistentes: {string.Join(", ", faltantes)}.");
            }
        }

        if (validador.HayErrores)
        {
            return Resultado<InsumoDetalleResponse>.Invalido(validador.Errores);
        }

        var insumo = new Insumo
        {
            Nombre = peticion.Nombre!.Trim(),
            Descripcion = Limpio(peticion.Descripcion),
            ImagenUrl = Limpio(peticion.ImagenUrl),
            UnidadMedida = peticion.UnidadMedida!.Trim(),
            NivelMinimo = peticion.NivelMinimo ?? 0m,
            CostoPromedio = 0m,
            Estado = "activo"
        };

        db.Insumos.Add(insumo);
        await db.SaveChangesAsync(ct);

        // La ubicacion inicial se registra con cantidad cero: las existencias solo
        // cambian por recepciones, consumos o ajustes (RF08/RF09).
        if (almacenes.Count > 0)
        {
            db.InsumosAlmacenamiento.AddRange(almacenes.Select(almacenId => new InsumoAlmacenamiento
            {
                InsumoId = insumo.InsumoId,
                AlmacenamientoId = almacenId,
                CantidadActual = 0m,
                FechaUltimaActualizacion = Reloj.Ahora
            }));
            await db.SaveChangesAsync(ct);
        }

        await auditoria.RegistrarAsync(
            "insumo",
            insumo.InsumoId.ToString(),
            "INSERT",
            null,
            new { insumo.InsumoId, insumo.Nombre, insumo.UnidadMedida, insumo.NivelMinimo, insumo.Estado, almacenes },
            empleadoId,
            null,
            ct);

        var creado = await CargarAsync(insumo.InsumoId, ct);

        return Resultado<InsumoDetalleResponse>.Creado(
            ConstruirDetalle(creado!),
            $"/api/insumos/{insumo.InsumoId}");
    }

    public async Task<Resultado<InsumoDetalleResponse>> ActualizarAsync(
        int empleadoId,
        int insumoId,
        ActualizarInsumoRequest peticion,
        CancellationToken ct)
    {
        var insumo = await db.Insumos.FirstOrDefaultAsync(i => i.InsumoId == insumoId, ct);
        if (insumo is null)
        {
            return Resultado<InsumoDetalleResponse>.NoEncontrado($"No existe el insumo {insumoId}.");
        }

        var validador = new Validador();

        var nombre = string.IsNullOrWhiteSpace(peticion.Nombre) ? insumo.Nombre : peticion.Nombre.Trim();
        var unidad = string.IsNullOrWhiteSpace(peticion.UnidadMedida)
            ? insumo.UnidadMedida
            : peticion.UnidadMedida.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? insumo.Estado
            : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("nombre", nombre, 100);
        validador.Requerido("unidadMedida", unidad, 20);
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (peticion.NivelMinimo is < 0)
        {
            validador.Agregar("nivelMinimo", "No puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<InsumoDetalleResponse>.Invalido(validador.Errores);
        }

        var anterior = new { insumo.Nombre, insumo.Descripcion, insumo.ImagenUrl, insumo.UnidadMedida, insumo.NivelMinimo, insumo.Estado };

        insumo.Nombre = nombre;
        insumo.Descripcion = Limpio(peticion.Descripcion) ?? insumo.Descripcion;
        insumo.ImagenUrl = Limpio(peticion.ImagenUrl) ?? insumo.ImagenUrl;
        insumo.UnidadMedida = unidad;
        insumo.NivelMinimo = peticion.NivelMinimo ?? insumo.NivelMinimo;
        insumo.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "insumo",
            insumo.InsumoId.ToString(),
            "UPDATE",
            anterior,
            new { insumo.Nombre, insumo.Descripcion, insumo.ImagenUrl, insumo.UnidadMedida, insumo.NivelMinimo, insumo.Estado },
            empleadoId,
            null,
            ct);

        var actualizado = await CargarAsync(insumo.InsumoId, ct);

        return Resultado<InsumoDetalleResponse>.Ok(ConstruirDetalle(actualizado!));
    }

    private Task<Insumo?> CargarAsync(int insumoId, CancellationToken ct)
        => db.Insumos
            .AsNoTracking()
            .Include(i => i.Existencias)
            .ThenInclude(e => e.Almacenamiento)
            .FirstOrDefaultAsync(i => i.InsumoId == insumoId, ct);

    private static InsumoDetalleResponse ConstruirDetalle(Insumo insumo)
    {
        var existencias = insumo.Existencias
            .OrderBy(e => e.Almacenamiento.Nombre)
            .Select(e => new ExistenciaInsumoResponse(e.AlmacenamientoId, e.Almacenamiento.Nombre, e.CantidadActual))
            .ToList();

        var total = existencias.Sum(e => e.Cantidad);

        return new InsumoDetalleResponse(
            insumo.InsumoId,
            insumo.Nombre,
            insumo.Descripcion,
            insumo.ImagenUrl,
            insumo.UnidadMedida,
            insumo.NivelMinimo,
            insumo.CostoPromedio,
            insumo.Estado,
            total,
            total <= insumo.NivelMinimo,
            existencias);
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
