using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BajoCero.Api.Features.Clientes;

public sealed record RegistroClienteRequest(
    string? Tipo,
    string? NombreUsuario,
    string? Contrasena,
    string? RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string? PreferidoCanal);

public sealed record ClienteResponse(
    int ClienteId,
    int? CuentaClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string PreferidoCanal,
    string Estado,
    DateOnly FechaRegistro,
    string? NombreUsuario,
    string? EstadoCuenta,
    bool VerificadoCorreo);

public sealed record ClienteResumenResponse(
    int ClienteId,
    string Tipo,
    string RazonSocial,
    string? Ci,
    string? Nit,
    string? Telefono,
    string? Correo,
    string Estado,
    DateOnly FechaRegistro,
    string? NombreUsuario);

/// <summary>RF28 - Registro de clientes particulares y empresas.</summary>
public static class ClienteEndpoints
{
    public static IEndpointRouteBuilder MapClienteEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clientes").WithTags("Clientes (RF28)");

        grupo.MapPost("/autorregistro", AutorregistroAsync)
            .WithSummary("Autorregistro web de un cliente particular o empresa")
            .WithDescription(
                "Crea la cuenta de acceso y el cliente en una sola operacion. Impide identificadores de acceso duplicados " +
                "y valida la identificacion segun el tipo (CI para particular, NIT para empresa). " +
                "La cuenta queda activa de inmediato (demo sin verificacion por correo).");

        grupo.MapPost("", RegistroInternoAsync)
            .WithSummary("Registro interno de un cliente (permiso clientes.crear)");

        grupo.MapGet("", ListarAsync)
            .WithSummary("Lista clientes con busqueda y paginacion (permiso clientes.leer)");

        grupo.MapGet("/{clienteId:int}", ObtenerAsync)
            .WithSummary("Obtiene un cliente por id (permiso clientes.leer o el propio cliente)");

        return app;
    }

    private static async Task<IResult> AutorregistroAsync(
        RegistroClienteRequest peticion,
        BajoCeroDbContext db,
        GeneradorHash generador,
        AuditoriaService auditoria,
        CancellationToken ct)
        => await RegistrarAsync(peticion, autoregistro: true, actor: null, db, generador, auditoria, ct);

    private static async Task<IResult> RegistroInternoAsync(
        RegistroClienteRequest peticion,
        ActorActual actor,
        BajoCeroDbContext db,
        GeneradorHash generador,
        AuditoriaService auditoria,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesCrear) is { } denegado)
        {
            return denegado;
        }

        return await RegistrarAsync(peticion, autoregistro: false, actor, db, generador, auditoria, ct);
    }

    private static async Task<IResult> RegistrarAsync(
        RegistroClienteRequest peticion,
        bool autoregistro,
        ActorActual? actor,
        BajoCeroDbContext db,
        GeneradorHash generador,
        AuditoriaService auditoria,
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
            return ApiResults.Validacion(validador.Errores);
        }

        var usuario = peticion.NombreUsuario!.Trim();
        var existeUsuario = await db.CuentasEmpleado.AnyAsync(c => c.NombreUsuario == usuario, ct)
            || await db.CuentasCliente.AnyAsync(c => c.NombreUsuario == usuario, ct);

        if (existeUsuario)
        {
            return ApiResults.Conflicto("usuario_duplicado", $"Ya existe una cuenta con el identificador '{usuario}'.");
        }

        var ci = esParticular ? peticion.Ci!.Trim().ToUpperInvariant() : null;
        var nit = !esParticular ? peticion.Nit!.Trim() : null;

        if (ci is not null && await db.Clientes.AnyAsync(c => c.Ci == ci, ct))
        {
            return ApiResults.Conflicto("identificacion_duplicada", $"Ya existe un cliente con la CI '{ci}'.");
        }

        if (nit is not null && await db.Clientes.AnyAsync(c => c.Nit == nit, ct))
        {
            return ApiResults.Conflicto("identificacion_duplicada", $"Ya existe un cliente con el NIT '{nit}'.");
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
            autoregistro ? null : actor?.Id,
            autoregistro ? cliente.ClienteId : null,
            ct);

        return Results.Created($"/api/clientes/{cliente.ClienteId}", ConstruirRespuesta(cliente, cuenta));
    }

    private static async Task<IResult> ListarAsync(
        string? texto,
        string? estado,
        string? tipo,
        int? pagina,
        int? tamano,
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        if (actor.ExigirEmpleado(Permisos.ClientesLeer) is { } denegado)
        {
            return denegado;
        }

        var (paginaNormalizada, tamanoNormalizado) = PaginacionHelper.Normalizar(pagina, tamano);
        var consulta = db.Clientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim()}%";
            consulta = consulta.Where(c =>
                EF.Functions.ILike(c.RazonSocial, patron)
                || (c.Ci != null && EF.Functions.ILike(c.Ci, patron))
                || (c.Nit != null && EF.Functions.ILike(c.Nit, patron))
                || (c.Correo != null && EF.Functions.ILike(c.Correo, patron)));
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoFiltro = estado.Trim();
            consulta = consulta.Where(c => c.Estado == estadoFiltro);
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            var tipoFiltro = tipo.Trim();
            consulta = consulta.Where(c => c.Tipo == tipoFiltro);
        }

        var total = await consulta.CountAsync(ct);

        var items = await consulta
            .OrderByDescending(c => c.FechaRegistro)
            .ThenBy(c => c.ClienteId)
            .Skip((paginaNormalizada - 1) * tamanoNormalizado)
            .Take(tamanoNormalizado)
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

        return Results.Ok(new ResultadoPaginado<ClienteResumenResponse>(
            items,
            new Paginacion(paginaNormalizada, tamanoNormalizado, total)));
    }

    private static async Task<IResult> ObtenerAsync(
        int clienteId,
        ActorActual actor,
        BajoCeroDbContext db,
        CancellationToken ct)
    {
        var esPropio = actor.EsCliente && actor.Id == clienteId;

        if (!esPropio)
        {
            if (!actor.EsEmpleado)
            {
                return ApiResults.Prohibido("acceso_restringido", "Solo puedes consultar tu propia informacion.");
            }

            if (!actor.TienePermiso(Permisos.ClientesLeer))
            {
                return ApiResults.Prohibido("permiso_insuficiente", $"Falta el permiso '{Permisos.ClientesLeer}'.");
            }
        }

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
            ? ApiResults.NoEncontrado($"No existe el cliente {clienteId}.")
            : Results.Ok(cliente);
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

    private static IResult ConflictoUnicidad(string? restriccion) => restriccion switch
    {
        "cliente_ci_key" => ApiResults.Conflicto("identificacion_duplicada", "Ya existe un cliente con esa CI."),
        "cliente_nit_key" => ApiResults.Conflicto("identificacion_duplicada", "Ya existe un cliente con ese NIT."),
        "cuenta_cliente_nombre_usuario_key" => ApiResults.Conflicto("usuario_duplicado", "Ese identificador de acceso ya esta en uso."),
        _ => ApiResults.Conflicto("restriccion_violada", $"Se violo una restriccion de unicidad ({restriccion}).")
    };
}
