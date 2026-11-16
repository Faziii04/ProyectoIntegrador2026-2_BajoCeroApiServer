using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Clientes;

/// <summary>Casos de uso de actualizacion de clientes y direcciones (RF29).</summary>
public sealed class ClienteActualizacionServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<ClienteActualizadoResponse>> ActualizarAsync(
        int empleadoId,
        int clienteId,
        ActualizarClienteRequest peticion,
        CancellationToken ct)
    {
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ClienteId == clienteId, ct);
        if (cliente is null)
        {
            return Resultado<ClienteActualizadoResponse>.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var validador = new Validador();

        var razonSocial = string.IsNullOrWhiteSpace(peticion.RazonSocial)
            ? cliente.RazonSocial
            : peticion.RazonSocial.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? cliente.Estado
            : peticion.Estado.Trim().ToLowerInvariant();
        var canal = string.IsNullOrWhiteSpace(peticion.PreferidoCanal)
            ? cliente.PreferidoCanal
            : peticion.PreferidoCanal.Trim().ToLowerInvariant();

        validador.Requerido("razonSocial", razonSocial, 150);
        validador.EnConjunto("estado", estado, "activo", "inactivo");
        validador.EnConjunto("preferidoCanal", canal, "correo", "whatsapp");
        validador.Correo("correo", peticion.Correo);
        validador.Telefono("telefono", peticion.Telefono);

        var ci = string.IsNullOrWhiteSpace(peticion.Ci) ? cliente.Ci : peticion.Ci.Trim();
        var nit = string.IsNullOrWhiteSpace(peticion.Nit) ? cliente.Nit : peticion.Nit.Trim();

        if (cliente.Tipo == "particular")
        {
            validador.Identificacion("ci", ci, 30);
        }
        else
        {
            validador.Identificacion("nit", nit, 30);
        }

        if (validador.HayErrores)
        {
            return Resultado<ClienteActualizadoResponse>.Invalido(validador.Errores);
        }

        if (ci is not null && ci != cliente.Ci && await db.Clientes.AnyAsync(c => c.Ci == ci, ct))
        {
            return Resultado<ClienteActualizadoResponse>.Conflicto("identificacion_duplicada",
                $"Ya existe un cliente con la CI '{ci}'.");
        }

        if (nit is not null && nit != cliente.Nit && await db.Clientes.AnyAsync(c => c.Nit == nit, ct))
        {
            return Resultado<ClienteActualizadoResponse>.Conflicto("identificacion_duplicada",
                $"Ya existe un cliente con el NIT '{nit}'.");
        }

        var anterior = new
        {
            cliente.RazonSocial,
            cliente.Ci,
            cliente.Nit,
            cliente.Telefono,
            cliente.Correo,
            cliente.PreferidoCanal,
            cliente.Estado
        };

        cliente.RazonSocial = razonSocial;
        cliente.Ci = ci;
        cliente.Nit = nit;
        cliente.Telefono = Limpio(peticion.Telefono) ?? cliente.Telefono;
        cliente.Correo = Limpio(peticion.Correo) ?? cliente.Correo;
        cliente.PreferidoCanal = canal;
        cliente.Estado = estado;

        await db.SaveChangesAsync(ct);

        // Los pedidos y facturas guardan copia de sus propios datos: nada historico cambia aqui.
        await auditoria.RegistrarAsync(
            "cliente",
            cliente.ClienteId.ToString(),
            "UPDATE",
            anterior,
            new
            {
                cliente.RazonSocial,
                cliente.Ci,
                cliente.Nit,
                cliente.Telefono,
                cliente.Correo,
                cliente.PreferidoCanal,
                cliente.Estado
            },
            empleadoId,
            null,
            ct);

        return Resultado<ClienteActualizadoResponse>.Ok(new ClienteActualizadoResponse(
            cliente.ClienteId,
            cliente.Tipo,
            cliente.RazonSocial,
            cliente.Ci,
            cliente.Nit,
            cliente.Telefono,
            cliente.Correo,
            cliente.PreferidoCanal,
            cliente.Estado,
            cliente.FechaRegistro));
    }

    public async Task<Resultado<List<DireccionResponse>>> ListarDireccionesAsync(
        int clienteId,
        CancellationToken ct)
    {
        if (!await db.Clientes.AnyAsync(c => c.ClienteId == clienteId, ct))
        {
            return Resultado<List<DireccionResponse>>.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var direcciones = await db.DireccionesCliente
            .AsNoTracking()
            .Where(d => d.ClienteId == clienteId)
            .OrderBy(d => d.Alias)
            .Select(d => new DireccionResponse(
                d.DireccionId,
                d.ClienteId,
                d.Alias,
                d.Direccion,
                d.Referencias,
                d.Latitud,
                d.Longitud,
                d.ContactoRecepcion,
                d.TelefonoRecepcion,
                d.ZonaId,
                d.Estado))
            .ToListAsync(ct);

        return Resultado<List<DireccionResponse>>.Ok(direcciones);
    }

    public async Task<Resultado<DireccionResponse>> CrearDireccionAsync(
        int empleadoId,
        int clienteId,
        DireccionRequest peticion,
        CancellationToken ct)
    {
        if (!await db.Clientes.AnyAsync(c => c.ClienteId == clienteId, ct))
        {
            return Resultado<DireccionResponse>.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var validador = ValidarDireccion(peticion);

        if (validador.HayErrores)
        {
            return Resultado<DireccionResponse>.Invalido(validador.Errores);
        }

        var direccion = new DireccionCliente
        {
            ClienteId = clienteId,
            Alias = Limpio(peticion.Alias),
            Direccion = peticion.Direccion!.Trim(),
            Referencias = Limpio(peticion.Referencias),
            Latitud = peticion.Latitud!.Value,
            Longitud = peticion.Longitud!.Value,
            ContactoRecepcion = peticion.ContactoRecepcion!.Trim(),
            TelefonoRecepcion = peticion.TelefonoRecepcion!.Trim(),
            ZonaId = peticion.ZonaId,
            Estado = "activa"
        };

        db.DireccionesCliente.Add(direccion);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "direccion_cliente",
            direccion.DireccionId.ToString(),
            "INSERT",
            null,
            new { direccion.DireccionId, direccion.ClienteId, direccion.Alias, direccion.Direccion },
            empleadoId,
            null,
            ct);

        return Resultado<DireccionResponse>.Creado(
            ARrespuesta(direccion),
            $"/api/clientes/{clienteId}/direcciones/{direccion.DireccionId}");
    }

    public async Task<Resultado<DireccionResponse>> ActualizarDireccionAsync(
        int empleadoId,
        int clienteId,
        int direccionId,
        DireccionRequest peticion,
        CancellationToken ct)
    {
        var direccion = await db.DireccionesCliente
            .FirstOrDefaultAsync(d => d.DireccionId == direccionId && d.ClienteId == clienteId, ct);

        if (direccion is null)
        {
            return Resultado<DireccionResponse>.NoEncontrado(
                $"No existe la direccion {direccionId} para el cliente {clienteId}.");
        }

        var validador = new Validador();

        var texto = string.IsNullOrWhiteSpace(peticion.Direccion) ? direccion.Direccion : peticion.Direccion.Trim();
        var contacto = string.IsNullOrWhiteSpace(peticion.ContactoRecepcion)
            ? direccion.ContactoRecepcion
            : peticion.ContactoRecepcion.Trim();
        var telefono = string.IsNullOrWhiteSpace(peticion.TelefonoRecepcion)
            ? direccion.TelefonoRecepcion
            : peticion.TelefonoRecepcion.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? direccion.Estado
            : peticion.Estado.Trim().ToLowerInvariant();

        var latitud = peticion.Latitud ?? direccion.Latitud;
        var longitud = peticion.Longitud ?? direccion.Longitud;

        validador.Requerido("direccion", texto, 255);
        validador.Requerido("contactoRecepcion", contacto, 100);
        validador.Requerido("telefonoRecepcion", telefono, 30);
        validador.Telefono("telefonoRecepcion", telefono);
        validador.EnConjunto("estado", estado, "activa", "inactiva");

        if (latitud < -90 || latitud > 90)
        {
            validador.Agregar("latitud", "Debe estar entre -90 y 90.");
        }

        if (longitud < -180 || longitud > 180)
        {
            validador.Agregar("longitud", "Debe estar entre -180 y 180.");
        }

        if (validador.HayErrores)
        {
            return Resultado<DireccionResponse>.Invalido(validador.Errores);
        }

        var anterior = new
        {
            direccion.Alias,
            direccion.Direccion,
            direccion.Referencias,
            direccion.Latitud,
            direccion.Longitud,
            direccion.ContactoRecepcion,
            direccion.TelefonoRecepcion,
            direccion.Estado
        };

        direccion.Alias = Limpio(peticion.Alias) ?? direccion.Alias;
        direccion.Direccion = texto;
        direccion.Referencias = Limpio(peticion.Referencias) ?? direccion.Referencias;
        direccion.Latitud = latitud;
        direccion.Longitud = longitud;
        direccion.ContactoRecepcion = contacto;
        direccion.TelefonoRecepcion = telefono;
        direccion.ZonaId = peticion.ZonaId ?? direccion.ZonaId;
        direccion.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "direccion_cliente",
            direccion.DireccionId.ToString(),
            "UPDATE",
            anterior,
            new
            {
                direccion.Alias,
                direccion.Direccion,
                direccion.Latitud,
                direccion.Longitud,
                direccion.ContactoRecepcion,
                direccion.TelefonoRecepcion,
                direccion.Estado
            },
            empleadoId,
            null,
            ct);

        return Resultado<DireccionResponse>.Ok(ARrespuesta(direccion));
    }

    private static Validador ValidarDireccion(DireccionRequest peticion)
    {
        var validador = new Validador();

        validador.Requerido("direccion", peticion.Direccion, 255);
        validador.Requerido("contactoRecepcion", peticion.ContactoRecepcion, 100);
        validador.Requerido("telefonoRecepcion", peticion.TelefonoRecepcion, 30);
        validador.Telefono("telefonoRecepcion", peticion.TelefonoRecepcion);

        if (peticion.Latitud is null)
        {
            validador.Agregar("latitud", "Es obligatoria.");
        }
        else if (peticion.Latitud is < -90 or > 90)
        {
            validador.Agregar("latitud", "Debe estar entre -90 y 90.");
        }

        if (peticion.Longitud is null)
        {
            validador.Agregar("longitud", "Es obligatoria.");
        }
        else if (peticion.Longitud is < -180 or > 180)
        {
            validador.Agregar("longitud", "Debe estar entre -180 y 180.");
        }

        return validador;
    }

    private static DireccionResponse ARrespuesta(DireccionCliente direccion)
        => new(
            direccion.DireccionId,
            direccion.ClienteId,
            direccion.Alias,
            direccion.Direccion,
            direccion.Referencias,
            direccion.Latitud,
            direccion.Longitud,
            direccion.ContactoRecepcion,
            direccion.TelefonoRecepcion,
            direccion.ZonaId,
            direccion.Estado);

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
