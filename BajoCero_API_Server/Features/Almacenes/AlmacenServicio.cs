using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Almacenes;

/// <summary>Casos de uso de almacenes (RF101). Sin dependencias de HTTP.</summary>
public sealed class AlmacenServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<AlmacenResponse>>> ListarAsync(
        FiltroAlmacenes filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.Almacenamientos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = filtro.Texto.Trim().ToLowerInvariant();
            consulta = consulta.Where(a => a.Nombre.ToLower().Contains(patron));
        }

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

        var items = await consulta
            .OrderBy(a => a.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(a => new AlmacenResponse(
                a.AlmacenamientoId,
                a.Nombre,
                a.Tipo,
                a.Descripcion,
                a.DireccionReferencia,
                a.Capacidad,
                a.Estado))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<AlmacenResponse>>.Ok(
            new ResultadoPaginado<AlmacenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<AlmacenResponse>> ObtenerAsync(int almacenId, CancellationToken ct)
    {
        var almacen = await db.Almacenamientos
            .AsNoTracking()
            .Where(a => a.AlmacenamientoId == almacenId)
            .Select(a => new AlmacenResponse(
                a.AlmacenamientoId,
                a.Nombre,
                a.Tipo,
                a.Descripcion,
                a.DireccionReferencia,
                a.Capacidad,
                a.Estado))
            .FirstOrDefaultAsync(ct);

        return almacen is null
            ? Resultado<AlmacenResponse>.NoEncontrado($"No existe el almacen {almacenId}.")
            : Resultado<AlmacenResponse>.Ok(almacen);
    }

    public async Task<Resultado<AlmacenResponse>> CrearAsync(
        int empleadoId,
        CrearAlmacenRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 100);
        validador.Requerido("tipo", peticion.Tipo, 20);

        var tipo = (peticion.Tipo ?? string.Empty).Trim().ToLowerInvariant();
        if (tipo == "vehiculo")
        {
            validador.Agregar("tipo", "Un vehiculo no es un almacen; usa un tipo de almacen.");
        }

        if (peticion.Capacidad is < 0)
        {
            validador.Agregar("capacidad", "No puede ser negativa.");
        }

        if (validador.HayErrores)
        {
            return Resultado<AlmacenResponse>.Invalido(validador.Errores);
        }

        var nombre = peticion.Nombre!.Trim();
        if (await db.Almacenamientos.AnyAsync(a => a.Nombre.ToLower() == nombre.ToLower(), ct))
        {
            return Resultado<AlmacenResponse>.Conflicto("almacen_duplicado",
                $"Ya existe un almacen llamado '{nombre}'.");
        }

        var almacen = new Almacenamiento
        {
            Nombre = nombre,
            Tipo = tipo,
            Descripcion = Limpio(peticion.Descripcion),
            DireccionReferencia = Limpio(peticion.DireccionReferencia),
            Capacidad = peticion.Capacidad,
            Estado = "activo"
        };

        db.Almacenamientos.Add(almacen);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "almacenamiento",
            almacen.AlmacenamientoId.ToString(),
            "INSERT",
            null,
            new { almacen.AlmacenamientoId, almacen.Nombre, almacen.Tipo, almacen.Descripcion, almacen.DireccionReferencia, almacen.Capacidad, almacen.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<AlmacenResponse>.Creado(
            new AlmacenResponse(
                almacen.AlmacenamientoId,
                almacen.Nombre,
                almacen.Tipo,
                almacen.Descripcion,
                almacen.DireccionReferencia,
                almacen.Capacidad,
                almacen.Estado),
            $"/api/almacenes/{almacen.AlmacenamientoId}");
    }

    public async Task<Resultado<AlmacenResponse>> ActualizarAsync(
        int empleadoId,
        int almacenId,
        ActualizarAlmacenRequest peticion,
        CancellationToken ct)
    {
        var almacen = await db.Almacenamientos.FirstOrDefaultAsync(a => a.AlmacenamientoId == almacenId, ct);
        if (almacen is null)
        {
            return Resultado<AlmacenResponse>.NoEncontrado($"No existe el almacen {almacenId}.");
        }

        var validador = new Validador();

        var nombre = string.IsNullOrWhiteSpace(peticion.Nombre) ? almacen.Nombre : peticion.Nombre.Trim();
        var tipo = string.IsNullOrWhiteSpace(peticion.Tipo) ? almacen.Tipo : peticion.Tipo.Trim().ToLowerInvariant();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado) ? almacen.Estado : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("nombre", nombre, 100);
        validador.Requerido("tipo", tipo, 20);
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (tipo == "vehiculo")
        {
            validador.Agregar("tipo", "Un vehiculo no es un almacen; usa un tipo de almacen.");
        }

        if (peticion.Capacidad is < 0)
        {
            validador.Agregar("capacidad", "No puede ser negativa.");
        }

        if (validador.HayErrores)
        {
            return Resultado<AlmacenResponse>.Invalido(validador.Errores);
        }

        if (!string.Equals(nombre, almacen.Nombre, StringComparison.OrdinalIgnoreCase)
            && await db.Almacenamientos.AnyAsync(a => a.Nombre.ToLower() == nombre.ToLower(), ct))
        {
            return Resultado<AlmacenResponse>.Conflicto("almacen_duplicado",
                $"Ya existe un almacen llamado '{nombre}'.");
        }

        var anterior = new { almacen.Nombre, almacen.Tipo, almacen.Descripcion, almacen.DireccionReferencia, almacen.Capacidad, almacen.Estado };

        almacen.Nombre = nombre;
        almacen.Tipo = tipo;
        almacen.Descripcion = Limpio(peticion.Descripcion) ?? almacen.Descripcion;
        almacen.DireccionReferencia = Limpio(peticion.DireccionReferencia) ?? almacen.DireccionReferencia;
        almacen.Capacidad = peticion.Capacidad ?? almacen.Capacidad;
        almacen.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "almacenamiento",
            almacen.AlmacenamientoId.ToString(),
            "UPDATE",
            anterior,
            new { almacen.Nombre, almacen.Tipo, almacen.Descripcion, almacen.DireccionReferencia, almacen.Capacidad, almacen.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<AlmacenResponse>.Ok(new AlmacenResponse(
            almacen.AlmacenamientoId,
            almacen.Nombre,
            almacen.Tipo,
            almacen.Descripcion,
            almacen.DireccionReferencia,
            almacen.Capacidad,
            almacen.Estado));
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
