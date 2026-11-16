using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Proveedores;

/// <summary>Casos de uso de proveedores (RF06, RF07). Sin dependencias de HTTP.</summary>
public sealed class ProveedorServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ResultadoPaginado<ProveedorResponse>>> ListarAsync(
        FiltroProveedores filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.Proveedores.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = filtro.Texto.Trim().ToLowerInvariant();
            consulta = consulta.Where(p =>
                p.RazonSocial.ToLower().Contains(patron)
                || p.Nit.ToLower().Contains(patron)
                || (p.NombreContacto != null && p.NombreContacto.ToLower().Contains(patron)));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Estado == estado);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderBy(p => p.RazonSocial)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(p => new ProveedorResponse(
                p.ProveedorId,
                p.RazonSocial,
                p.Nit,
                p.Direccion,
                p.NombreContacto,
                p.Correo,
                p.Estado,
                p.FechaRegistro,
                p.Telefonos.OrderBy(t => t.Telefono).Select(t => t.Telefono).ToList()))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<ProveedorResponse>>.Ok(
            new ResultadoPaginado<ProveedorResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<ProveedorResponse>> ObtenerAsync(int proveedorId, CancellationToken ct)
    {
        var proveedor = await db.Proveedores
            .AsNoTracking()
            .Where(p => p.ProveedorId == proveedorId)
            .Select(p => new ProveedorResponse(
                p.ProveedorId,
                p.RazonSocial,
                p.Nit,
                p.Direccion,
                p.NombreContacto,
                p.Correo,
                p.Estado,
                p.FechaRegistro,
                p.Telefonos.OrderBy(t => t.Telefono).Select(t => t.Telefono).ToList()))
            .FirstOrDefaultAsync(ct);

        return proveedor is null
            ? Resultado<ProveedorResponse>.NoEncontrado($"No existe el proveedor {proveedorId}.")
            : Resultado<ProveedorResponse>.Ok(proveedor);
    }

    public async Task<Resultado<ProveedorResponse>> CrearAsync(
        int empleadoId,
        CrearProveedorRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("razonSocial", peticion.RazonSocial, 150);
        validador.Identificacion("nit", peticion.Nit, 30);
        validador.Requerido("direccion", peticion.Direccion, 255);
        validador.Requerido("nombreContacto", peticion.NombreContacto, 100);
        validador.Correo("correo", peticion.Correo);

        var telefonos = NormalizarTelefonos(peticion.Telefonos, validador);

        if (validador.HayErrores)
        {
            return Resultado<ProveedorResponse>.Invalido(validador.Errores);
        }

        var nit = peticion.Nit!.Trim();
        if (await db.Proveedores.AnyAsync(p => p.Nit == nit, ct))
        {
            return Resultado<ProveedorResponse>.Conflicto("proveedor_duplicado",
                $"Ya existe un proveedor con el NIT '{nit}'.");
        }

        var proveedor = new Proveedor
        {
            RazonSocial = peticion.RazonSocial!.Trim(),
            Nit = nit,
            Direccion = Limpio(peticion.Direccion),
            NombreContacto = Limpio(peticion.NombreContacto),
            Correo = Limpio(peticion.Correo),
            Estado = "activo",
            FechaRegistro = Reloj.Hoy
        };

        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync(ct);

        if (telefonos.Count > 0)
        {
            db.TelefonosProveedor.AddRange(telefonos.Select(t => new TelefonoProveedor
            {
                ProveedorId = proveedor.ProveedorId,
                Telefono = t
            }));
            await db.SaveChangesAsync(ct);
        }

        await auditoria.RegistrarAsync(
            "proveedor",
            proveedor.ProveedorId.ToString(),
            "INSERT",
            null,
            new { proveedor.ProveedorId, proveedor.RazonSocial, proveedor.Nit, proveedor.Estado, telefonos },
            empleadoId,
            null,
            ct);

        return Resultado<ProveedorResponse>.Creado(
            new ProveedorResponse(
                proveedor.ProveedorId,
                proveedor.RazonSocial,
                proveedor.Nit,
                proveedor.Direccion,
                proveedor.NombreContacto,
                proveedor.Correo,
                proveedor.Estado,
                proveedor.FechaRegistro,
                telefonos),
            $"/api/proveedores/{proveedor.ProveedorId}");
    }

    public async Task<Resultado<ProveedorResponse>> ActualizarAsync(
        int empleadoId,
        int proveedorId,
        ActualizarProveedorRequest peticion,
        CancellationToken ct)
    {
        var proveedor = await db.Proveedores
            .Include(p => p.Telefonos)
            .FirstOrDefaultAsync(p => p.ProveedorId == proveedorId, ct);

        if (proveedor is null)
        {
            return Resultado<ProveedorResponse>.NoEncontrado($"No existe el proveedor {proveedorId}.");
        }

        var validador = new Validador();

        var razonSocial = string.IsNullOrWhiteSpace(peticion.RazonSocial)
            ? proveedor.RazonSocial
            : peticion.RazonSocial.Trim();
        var nit = string.IsNullOrWhiteSpace(peticion.Nit) ? proveedor.Nit : peticion.Nit.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? proveedor.Estado
            : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("razonSocial", razonSocial, 150);
        validador.Identificacion("nit", nit, 30);
        validador.Correo("correo", peticion.Correo);
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        var telefonos = peticion.Telefonos is null
            ? proveedor.Telefonos.Select(t => t.Telefono).OrderBy(t => t).ToList()
            : NormalizarTelefonos(peticion.Telefonos, validador);

        if (validador.HayErrores)
        {
            return Resultado<ProveedorResponse>.Invalido(validador.Errores);
        }

        if (nit != proveedor.Nit && await db.Proveedores.AnyAsync(p => p.Nit == nit, ct))
        {
            return Resultado<ProveedorResponse>.Conflicto("proveedor_duplicado",
                $"Ya existe un proveedor con el NIT '{nit}'.");
        }

        var anterior = new
        {
            proveedor.RazonSocial,
            proveedor.Nit,
            proveedor.Direccion,
            proveedor.NombreContacto,
            proveedor.Correo,
            proveedor.Estado,
            telefonos = proveedor.Telefonos.Select(t => t.Telefono).OrderBy(t => t).ToArray()
        };

        proveedor.RazonSocial = razonSocial;
        proveedor.Nit = nit;
        proveedor.Direccion = Limpio(peticion.Direccion) ?? proveedor.Direccion;
        proveedor.NombreContacto = Limpio(peticion.NombreContacto) ?? proveedor.NombreContacto;
        proveedor.Correo = Limpio(peticion.Correo) ?? proveedor.Correo;
        proveedor.Estado = estado;

        if (peticion.Telefonos is not null)
        {
            db.TelefonosProveedor.RemoveRange(proveedor.Telefonos);
            db.TelefonosProveedor.AddRange(telefonos.Select(t => new TelefonoProveedor
            {
                ProveedorId = proveedor.ProveedorId,
                Telefono = t
            }));
        }

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "proveedor",
            proveedor.ProveedorId.ToString(),
            "UPDATE",
            anterior,
            new
            {
                proveedor.RazonSocial,
                proveedor.Nit,
                proveedor.Direccion,
                proveedor.NombreContacto,
                proveedor.Correo,
                proveedor.Estado,
                telefonos
            },
            empleadoId,
            null,
            ct);

        return Resultado<ProveedorResponse>.Ok(new ProveedorResponse(
            proveedor.ProveedorId,
            proveedor.RazonSocial,
            proveedor.Nit,
            proveedor.Direccion,
            proveedor.NombreContacto,
            proveedor.Correo,
            proveedor.Estado,
            proveedor.FechaRegistro,
            telefonos));
    }

    private static List<string> NormalizarTelefonos(List<string>? telefonos, Validador validador)
    {
        if (telefonos is null)
        {
            return new List<string>();
        }

        var limpios = new List<string>();

        for (var i = 0; i < telefonos.Count; i++)
        {
            var telefono = telefonos[i]?.Trim();
            if (string.IsNullOrWhiteSpace(telefono))
            {
                continue;
            }

            validador.Telefono($"telefonos[{i}]", telefono);

            if (!limpios.Contains(telefono, StringComparer.Ordinal))
            {
                limpios.Add(telefono);
            }
        }

        return limpios;
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
