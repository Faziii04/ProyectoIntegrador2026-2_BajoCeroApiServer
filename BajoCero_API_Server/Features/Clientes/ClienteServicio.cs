using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BajoCero.Api.Features.Clientes;

/// <summary>Casos de uso de registro y consulta de clientes (RF28). Sin dependencias de HTTP.</summary>
public sealed class ClienteServicio(BajoCeroDbContext db, GeneradorHash generador, AuditoriaService auditoria)
{
    public Task<Resultado<ClienteResponse>> AutorregistroAsync(
        RegistroClienteRequest peticion,
        CancellationToken ct)
        => RegistrarAsync(peticion, autoregistro: true, empleadoId: null, ct);

    public Task<Resultado<ClienteResponse>> RegistroInternoAsync(
        int empleadoId,
        RegistroClienteRequest peticion,
        CancellationToken ct)
        => RegistrarAsync(peticion, autoregistro: false, empleadoId, ct);

    public async Task<Resultado<ResultadoPaginado<ClienteResumenResponse>>> ListarAsync(
        FiltroClientes filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);
        var consulta = db.Clientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = $"%{filtro.Texto.Trim()}%";
            consulta = consulta.Where(c =>
                EF.Functions.ILike(c.RazonSocial, patron)
                || (c.Ci != null && EF.Functions.ILike(c.Ci, patron))
                || (c.Nit != null && EF.Functions.ILike(c.Nit, patron))
                || (c.Correo != null && EF.Functions.ILike(c.Correo, patron)));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim();
            consulta = consulta.Where(c => c.Estado == estado);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Tipo))
        {
            var tipo = filtro.Tipo.Trim();
            consulta = consulta.Where(c => c.Tipo == tipo);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(c => c.FechaRegistro)
            .ThenBy(c => c.ClienteId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(c => new ClienteResumenResponse(
                c.ClienteId,
                c.Tipo,
                c.RazonSocial,
                c.Ci,
                c.Nit,
                c.Telefono,
                c.Correo,
                c.Estado,
                c.FechaRegistro,
                c.Cuenta == null ? null : c.Cuenta.NombreUsuario))
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<ClienteResumenResponse>>.Ok(
            new ResultadoPaginado<ClienteResumenResponse>(items, new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<ClienteResponse>> ObtenerAsync(int clienteId, CancellationToken ct)
    {
        var cliente = await db.Clientes
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId)
            .Select(c => new ClienteResponse(
                c.ClienteId,
                c.CuentaClienteId,
                c.Tipo,
                c.RazonSocial,
                c.Ci,
                c.Nit,
                c.Telefono,
                c.Correo,
                c.PreferidoCanal,
                c.Estado,
                c.FechaRegistro,
                c.Cuenta == null ? null : c.Cuenta.NombreUsuario,
                c.Cuenta == null ? null : c.Cuenta.Estado,
                c.Cuenta != null && c.Cuenta.VerificadoCorreo))
            .FirstOrDefaultAsync(ct);

        return cliente is null
            ? Resultado<ClienteResponse>.NoEncontrado($"No existe el cliente {clienteId}.")
            : Resultado<ClienteResponse>.Ok(cliente);
    }

    private async Task<Resultado<ClienteResponse>> RegistrarAsync(
        RegistroClienteRequest peticion,
        bool autoregistro,
        int? empleadoId,
        CancellationToken ct)
    {
        var tipo = peticion.Tipo?.Trim().ToLowerInvariant();
        var validador = new Validador();
        validador.EnConjunto("tipo", tipo, "particular", "empresa");
        validador.Usuario("nombreUsuario", peticion.NombreUsuario);
        validador.Contrasena("contrasena", peticion.Contrasena);
        validador.Requerido("razonSocial", peticion.RazonSocial, 150);
        validador.Correo("correo", peticion.Correo);
        validador.Telefono("telefono", peticion.Telefono);

        var esParticular = tipo == "particular";
        if (esParticular)
        {
            validador.Identificacion("ci", peticion.Ci);
        }
        else if (tipo == "empresa")
        {
            validador.Identificacion("nit", peticion.Nit);
        }

        if (validador.HayErrores)
        {
            return Resultado<ClienteResponse>.Invalido(validador.Errores);
        }

        var usuario = peticion.NombreUsuario!.Trim();
        var existeUsuario = await db.CuentasEmpleado.AnyAsync(c => c.NombreUsuario == usuario, ct)
            || await db.CuentasCliente.AnyAsync(c => c.NombreUsuario == usuario, ct);

        if (existeUsuario)
        {
            return Resultado<ClienteResponse>.Conflicto("usuario_duplicado",
                $"Ya existe una cuenta con el identificador '{usuario}'.");
        }

        var ci = esParticular ? peticion.Ci!.Trim().ToUpperInvariant() : null;
        var nit = !esParticular ? peticion.Nit!.Trim() : null;

        if (ci is not null && await db.Clientes.AnyAsync(c => c.Ci == ci, ct))
        {
            return Resultado<ClienteResponse>.Conflicto("identificacion_duplicada",
                $"Ya existe un cliente con la CI '{ci}'.");
        }

        if (nit is not null && await db.Clientes.AnyAsync(c => c.Nit == nit, ct))
        {
            return Resultado<ClienteResponse>.Conflicto("identificacion_duplicada",
                $"Ya existe un cliente con el NIT '{nit}'.");
        }

        var cuenta = new CuentaCliente
        {
            NombreUsuario = usuario,
            ContrasenaHash = generador.Hashear(peticion.Contrasena!),
            Estado = "activo",
            VerificadoCorreo = true,
            FechaCreacion = Reloj.Ahora
        };

        var cliente = new Cliente
        {
            Cuenta = cuenta,
            Tipo = tipo!,
            RazonSocial = peticion.RazonSocial!.Trim(),
            Ci = ci,
            Nit = nit,
            Telefono = string.IsNullOrWhiteSpace(peticion.Telefono) ? null : peticion.Telefono.Trim(),
            Correo = string.IsNullOrWhiteSpace(peticion.Correo) ? null : peticion.Correo.Trim().ToLowerInvariant(),
            PreferidoCanal = string.IsNullOrWhiteSpace(peticion.PreferidoCanal)
                ? "correo"
                : peticion.PreferidoCanal.Trim().ToLowerInvariant(),
            Estado = "activo",
            FechaRegistro = Reloj.Hoy
        };

        db.Clientes.Add(cliente);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg
                                           && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return ConflictoUnicidad(pg.ConstraintName);
        }

        await auditoria.RegistrarAsync(
            "cliente",
            cliente.ClienteId.ToString(),
            "INSERT",
            null,
            new
            {
                cliente.ClienteId,
                cliente.Tipo,
                cliente.RazonSocial,
                cliente.Ci,
                cliente.Nit,
                cliente.Telefono,
                cliente.Correo,
                cliente.PreferidoCanal,
                estado = cliente.Estado,
                cliente.FechaRegistro,
                cuenta.NombreUsuario,
                estadoCuenta = cuenta.Estado,
                origen = autoregistro ? "autorregistro_web" : "registro_interno"
            },
            autoregistro ? null : empleadoId,
            autoregistro ? cliente.ClienteId : null,
            ct);

        return Resultado<ClienteResponse>.Creado(
            ConstruirRespuesta(cliente, cuenta),
            $"/api/clientes/{cliente.ClienteId}");
    }

    private static ClienteResponse ConstruirRespuesta(Cliente cliente, CuentaCliente? cuenta) => new(
        cliente.ClienteId,
        cliente.CuentaClienteId,
        cliente.Tipo,
        cliente.RazonSocial,
        cliente.Ci,
        cliente.Nit,
        cliente.Telefono,
        cliente.Correo,
        cliente.PreferidoCanal,
        cliente.Estado,
        cliente.FechaRegistro,
        cuenta?.NombreUsuario,
        cuenta?.Estado,
        cuenta?.VerificadoCorreo ?? false);

    private static Resultado<ClienteResponse> ConflictoUnicidad(string? restriccion) => restriccion switch
    {
        "cliente_ci_key" => Resultado<ClienteResponse>.Conflicto(
            "identificacion_duplicada", "Ya existe un cliente con esa CI."),
        "cliente_nit_key" => Resultado<ClienteResponse>.Conflicto(
            "identificacion_duplicada", "Ya existe un cliente con ese NIT."),
        "cuenta_cliente_nombre_usuario_key" => Resultado<ClienteResponse>.Conflicto(
            "usuario_duplicado", "Ese identificador de acceso ya esta en uso."),
        _ => Resultado<ClienteResponse>.Conflicto(
            "restriccion_violada", $"Se violo una restriccion de unicidad ({restriccion}).")
    };
}
