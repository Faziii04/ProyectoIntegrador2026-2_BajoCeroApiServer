using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Activos;

/// <summary>
/// Casos de uso de activos retornables (RF39, RF40, RF41, RF105). Sin dependencias de HTTP.
/// </summary>
public sealed class ActivoServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    private static readonly string[] MediosValidos = ["efectivo", "qr", "tarjeta", "otro"];

    // ---------- RF105: tipos de activo ----------

    public async Task<Resultado<List<TipoActivoResponse>>> ListarTiposAsync(CancellationToken ct)
    {
        var tipos = await db.TiposActivo
            .AsNoTracking()
            .OrderBy(t => t.Nombre)
            .Select(t => new TipoActivoResponse(t.TipoActivoId, t.Nombre, t.ValorReposicion, t.Estado))
            .ToListAsync(ct);

        return Resultado<List<TipoActivoResponse>>.Ok(tipos);
    }

    public async Task<Resultado<TipoActivoResponse>> CrearTipoAsync(
        int empleadoId,
        TipoActivoRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();
        validador.Requerido("nombre", peticion.Nombre, 50);

        if (peticion.ValorReposicion is null or < 0)
        {
            validador.Agregar("valorReposicion", "Es obligatorio y no puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<TipoActivoResponse>.Invalido(validador.Errores);
        }

        var nombre = peticion.Nombre!.Trim();
        if (await db.TiposActivo.AnyAsync(t => t.Nombre.ToLower() == nombre.ToLower(), ct))
        {
            return Resultado<TipoActivoResponse>.Conflicto("tipo_duplicado",
                $"Ya existe el tipo de activo '{nombre}'.");
        }

        var tipo = new TipoActivo
        {
            Nombre = nombre,
            ValorReposicion = peticion.ValorReposicion!.Value,
            Estado = "activo"
        };

        db.TiposActivo.Add(tipo);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "tipo_activo",
            tipo.TipoActivoId.ToString(),
            "INSERT",
            null,
            new { tipo.TipoActivoId, tipo.Nombre, tipo.ValorReposicion, tipo.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<TipoActivoResponse>.Creado(
            new TipoActivoResponse(tipo.TipoActivoId, tipo.Nombre, tipo.ValorReposicion, tipo.Estado),
            $"/api/activos/tipos/{tipo.TipoActivoId}");
    }

    public async Task<Resultado<TipoActivoResponse>> ActualizarTipoAsync(
        int empleadoId,
        int tipoActivoId,
        TipoActivoRequest peticion,
        CancellationToken ct)
    {
        var tipo = await db.TiposActivo.FirstOrDefaultAsync(t => t.TipoActivoId == tipoActivoId, ct);
        if (tipo is null)
        {
            return Resultado<TipoActivoResponse>.NoEncontrado($"No existe el tipo de activo {tipoActivoId}.");
        }

        var validador = new Validador();

        var nombre = string.IsNullOrWhiteSpace(peticion.Nombre) ? tipo.Nombre : peticion.Nombre.Trim();
        var estado = string.IsNullOrWhiteSpace(peticion.Estado) ? tipo.Estado : peticion.Estado.Trim().ToLowerInvariant();

        validador.Requerido("nombre", nombre, 50);
        validador.EnConjunto("estado", estado, "activo", "inactivo");

        if (peticion.ValorReposicion is < 0)
        {
            validador.Agregar("valorReposicion", "No puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<TipoActivoResponse>.Invalido(validador.Errores);
        }

        var anterior = new { tipo.Nombre, tipo.ValorReposicion, tipo.Estado };

        tipo.Nombre = nombre;
        tipo.ValorReposicion = peticion.ValorReposicion ?? tipo.ValorReposicion;
        tipo.Estado = estado;

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "tipo_activo",
            tipo.TipoActivoId.ToString(),
            "UPDATE",
            anterior,
            new { tipo.Nombre, tipo.ValorReposicion, tipo.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<TipoActivoResponse>.Ok(
            new TipoActivoResponse(tipo.TipoActivoId, tipo.Nombre, tipo.ValorReposicion, tipo.Estado));
    }

    // ---------- RF39: prestamos ----------

    public async Task<Resultado<ResultadoPaginado<PrestamoResponse>>> ListarPrestamosAsync(
        FiltroPrestamos filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);
        var hoy = Reloj.Hoy;

        var consulta = db.PrestamosActivo.AsNoTracking();

        if (filtro.ClienteId is not null)
        {
            consulta = consulta.Where(p => p.ClienteId == filtro.ClienteId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(p => p.Estado == estado);
        }

        if (filtro.Vencidos is true)
        {
            consulta = consulta.Where(p =>
                p.PlazoDevolucion != null && p.PlazoDevolucion < hoy && p.Estado == "vigente");
        }

        var total = await consulta.CountAsync(ct);

        var filas = await consulta
            .OrderByDescending(p => p.FechaEntrega)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Include(p => p.Cliente)
            .Include(p => p.TipoActivo)
            .Include(p => p.Devoluciones)
            .Include(p => p.Cargos).ThenInclude(c => c.Pagos)
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<PrestamoResponse>>.Ok(
            new ResultadoPaginado<PrestamoResponse>(
                filas.Select(p => ConstruirPrestamo(p, hoy)).ToList(),
                new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<PrestamoDetalleResponse>> ObtenerPrestamoAsync(
        int prestamoId,
        CancellationToken ct)
    {
        var prestamo = await CargarPrestamoAsync(prestamoId, ct);

        if (prestamo is null)
        {
            return Resultado<PrestamoDetalleResponse>.NoEncontrado($"No existe el prestamo {prestamoId}.");
        }

        var hoy = Reloj.Hoy;

        return Resultado<PrestamoDetalleResponse>.Ok(new PrestamoDetalleResponse(
            ConstruirPrestamo(prestamo, hoy),
            prestamo.Devoluciones
                .OrderBy(d => d.Fecha)
                .Select(d => new DevolucionResponse(d.DevolucionId, d.Cantidad, d.Fecha, d.EstadoActivo, d.EmpleadoId))
                .ToList(),
            prestamo.Cargos
                .OrderBy(c => c.Fecha)
                .Select(ConstruirCargo)
                .ToList()));
    }

    public async Task<Resultado<PrestamoResponse>> CrearPrestamoAsync(
        int empleadoId,
        CrearPrestamoRequest peticion,
        CancellationToken ct)
    {
        var validador = new Validador();

        if (peticion.ClienteId is null)
        {
            validador.Agregar("clienteId", "Es obligatorio.");
        }

        if (peticion.TipoActivoId is null)
        {
            validador.Agregar("tipoActivoId", "Es obligatorio.");
        }

        if (peticion.Cantidad is null or <= 0)
        {
            validador.Agregar("cantidad", "Es obligatoria y debe ser mayor que cero.");
        }

        if (validador.HayErrores)
        {
            return Resultado<PrestamoResponse>.Invalido(validador.Errores);
        }

        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ClienteId == peticion.ClienteId, ct);
        if (cliente is null)
        {
            return Resultado<PrestamoResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["clienteId"] = [$"No existe el cliente {peticion.ClienteId}."]
            });
        }

        var tipo = await db.TiposActivo.FirstOrDefaultAsync(t => t.TipoActivoId == peticion.TipoActivoId, ct);
        if (tipo is null)
        {
            return Resultado<PrestamoResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["tipoActivoId"] = [$"No existe el tipo de activo {peticion.TipoActivoId}."]
            });
        }

        if (tipo.Estado != "activo")
        {
            return Resultado<PrestamoResponse>.Conflicto("tipo_inactivo",
                $"El tipo de activo '{tipo.Nombre}' esta inactivo.");
        }

        var hoy = Reloj.Hoy;
        var fechaEntrega = peticion.FechaEntrega ?? hoy;

        if (peticion.PlazoDevolucion is not null && peticion.PlazoDevolucion < fechaEntrega)
        {
            return Resultado<PrestamoResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["plazoDevolucion"] = ["No puede ser anterior a la fecha de entrega."]
            });
        }

        var prestamo = new PrestamoActivo
        {
            ClienteId = cliente.ClienteId,
            TipoActivoId = tipo.TipoActivoId,
            Cantidad = peticion.Cantidad!.Value,
            FechaEntrega = fechaEntrega,
            PlazoDevolucion = peticion.PlazoDevolucion,
            EmpleadoId = empleadoId,
            Estado = "vigente"
        };

        db.PrestamosActivo.Add(prestamo);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "prestamo_activo",
            prestamo.PrestamoId.ToString(),
            "INSERT",
            null,
            new
            {
                prestamo.PrestamoId,
                prestamo.ClienteId,
                prestamo.TipoActivoId,
                prestamo.Cantidad,
                valorReposicionVigente = tipo.ValorReposicion,
                prestamo.PlazoDevolucion
            },
            empleadoId,
            null,
            ct);

        var creado = await CargarPrestamoAsync(prestamo.PrestamoId, ct);

        return Resultado<PrestamoResponse>.Creado(
            ConstruirPrestamo(creado!, hoy),
            $"/api/activos/prestamos/{prestamo.PrestamoId}");
    }

    // ---------- RF40: devoluciones ----------

    public async Task<Resultado<List<DevolucionResponse>>> ListarDevolucionesAsync(
        int prestamoId,
        CancellationToken ct)
    {
        if (!await db.PrestamosActivo.AnyAsync(p => p.PrestamoId == prestamoId, ct))
        {
            return Resultado<List<DevolucionResponse>>.NoEncontrado($"No existe el prestamo {prestamoId}.");
        }

        var devoluciones = await db.DevolucionesActivo
            .AsNoTracking()
            .Where(d => d.PrestamoId == prestamoId)
            .OrderBy(d => d.Fecha)
            .Select(d => new DevolucionResponse(d.DevolucionId, d.Cantidad, d.Fecha, d.EstadoActivo, d.EmpleadoId))
            .ToListAsync(ct);

        return Resultado<List<DevolucionResponse>>.Ok(devoluciones);
    }

    public async Task<Resultado<DevolucionResponse>> RegistrarDevolucionAsync(
        int empleadoId,
        int prestamoId,
        RegistrarDevolucionRequest peticion,
        CancellationToken ct)
    {
        var prestamo = await db.PrestamosActivo
            .Include(p => p.Devoluciones)
            .Include(p => p.Cargos)
            .FirstOrDefaultAsync(p => p.PrestamoId == prestamoId, ct);

        if (prestamo is null)
        {
            return Resultado<DevolucionResponse>.NoEncontrado($"No existe el prestamo {prestamoId}.");
        }

        var validador = new Validador();

        if (peticion.Cantidad is null or <= 0)
        {
            validador.Agregar("cantidad", "Es obligatoria y debe ser mayor que cero.");
        }

        var estadoActivo = string.IsNullOrWhiteSpace(peticion.EstadoActivo)
            ? "bueno"
            : peticion.EstadoActivo.Trim().ToLowerInvariant();

        validador.EnConjunto("estadoActivo", estadoActivo, "bueno", "dañado", "incompleto");

        if (validador.HayErrores)
        {
            return Resultado<DevolucionResponse>.Invalido(validador.Errores);
        }

        var pendiente = CalcularPendiente(prestamo);

        if (peticion.Cantidad!.Value > pendiente)
        {
            return Resultado<DevolucionResponse>.Conflicto("devolucion_excesiva",
                $"El prestamo tiene solo {pendiente} unidades pendientes de devolucion.",
                new Dictionary<string, object?> { ["pendiente"] = pendiente });
        }

        if (peticion.EntregaId is not null && !await db.Entregas.AnyAsync(e => e.EntregaId == peticion.EntregaId
                && db.PedidosCliente.Any(p => p.PedidoClienteId == e.PedidoClienteId && p.ClienteId == prestamo.ClienteId), ct))
        {
            return Resultado<DevolucionResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["entregaId"] = ["La entrega indicada no corresponde al pedido asociado al préstamo."]
            });
        }

        var devolucion = new DevolucionActivo
        {
            PrestamoId = prestamo.PrestamoId,
            Cantidad = peticion.Cantidad.Value,
            Fecha = Reloj.Ahora,
            EstadoActivo = estadoActivo,
            EmpleadoId = empleadoId,
            EntregaId = peticion.EntregaId
        };

        db.DevolucionesActivo.Add(devolucion);
        prestamo.Devoluciones.Add(devolucion);
        prestamo.Estado = CalcularPendiente(prestamo) > 0 ? "vigente" : "completo";

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "devolucion_activo",
            devolucion.DevolucionId.ToString(),
            "INSERT",
            null,
            new { devolucion.DevolucionId, devolucion.PrestamoId, devolucion.Cantidad, devolucion.EstadoActivo },
            empleadoId,
            null,
            ct);

        return Resultado<DevolucionResponse>.Creado(
            new DevolucionResponse(
                devolucion.DevolucionId,
                devolucion.Cantidad,
                devolucion.Fecha,
                devolucion.EstadoActivo,
                devolucion.EmpleadoId),
            $"/api/activos/prestamos/{prestamoId}/devoluciones/{devolucion.DevolucionId}");
    }

    // ---------- RF41: reposiciones ----------

    public async Task<Resultado<CargoResponse>> RegistrarReposicionAsync(
        int empleadoId,
        int prestamoId,
        RegistrarReposicionRequest peticion,
        CancellationToken ct)
    {
        var prestamo = await db.PrestamosActivo
            .Include(p => p.Cliente)
            .Include(p => p.TipoActivo)
            .Include(p => p.Devoluciones)
            .Include(p => p.Cargos)
            .FirstOrDefaultAsync(p => p.PrestamoId == prestamoId, ct);

        if (prestamo is null)
        {
            return Resultado<CargoResponse>.NoEncontrado($"No existe el prestamo {prestamoId}.");
        }

        var validador = new Validador();

        if (peticion.Cantidad is null or <= 0)
        {
            validador.Agregar("cantidad", "Es obligatoria y debe ser mayor que cero.");
        }

        if (peticion.ImporteUnitario is < 0)
        {
            validador.Agregar("importeUnitario", "No puede ser negativo.");
        }

        if (validador.HayErrores)
        {
            return Resultado<CargoResponse>.Invalido(validador.Errores);
        }

        // Pendiente = cantidad - devuelto - ya cargado: evita cargos duplicados.
        var pendiente = CalcularPendiente(prestamo);

        if (peticion.Cantidad!.Value > pendiente)
        {
            return Resultado<CargoResponse>.Conflicto("cargo_excesivo",
                $"Solo hay {pendiente} unidades sin devolver ni cargar.",
                new Dictionary<string, object?> { ["pendiente"] = pendiente });
        }

        var valorUnitario = peticion.ImporteUnitario ?? prestamo.TipoActivo.ValorReposicion;

        var cargo = new CargoReposicion
        {
            PrestamoId = prestamo.PrestamoId,
            Cantidad = peticion.Cantidad.Value,
            Importe = peticion.Cantidad.Value * valorUnitario,
            Fecha = Reloj.Hoy,
            Estado = "pendiente",
            EmpleadoConfirmaId = empleadoId
        };

        db.CargosReposicion.Add(cargo);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "cargo_reposicion",
            cargo.CargoId.ToString(),
            "INSERT",
            null,
            new { cargo.CargoId, cargo.PrestamoId, cargo.Cantidad, cargo.Importe, valorUnitario },
            empleadoId,
            null,
            ct);

        return Resultado<CargoResponse>.Creado(
            new CargoResponse(
                cargo.CargoId,
                cargo.PrestamoId,
                prestamo.ClienteId,
                prestamo.Cliente.RazonSocial,
                cargo.Cantidad,
                cargo.Importe,
                0m,
                cargo.Importe,
                cargo.Fecha,
                cargo.Estado),
            $"/api/activos/cargos/{cargo.CargoId}");
    }

    public async Task<Resultado<ResultadoPaginado<CargoResponse>>> ListarCargosAsync(
        FiltroCargos filtro,
        CancellationToken ct)
    {
        var (pagina, tamano) = PaginacionHelper.Normalizar(filtro.Pagina, filtro.Tamano);

        var consulta = db.CargosReposicion.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var estado = filtro.Estado.Trim().ToLowerInvariant();
            consulta = consulta.Where(c => c.Estado == estado);
        }

        if (filtro.ClienteId is not null)
        {
            consulta = consulta.Where(c => c.Prestamo.ClienteId == filtro.ClienteId.Value);
        }

        var total = await consulta.CountAsync(ct);

        var filas = await consulta
            .OrderByDescending(c => c.Fecha)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Include(c => c.Prestamo).ThenInclude(p => p.Cliente)
            .Include(c => c.Pagos)
            .ToListAsync(ct);

        return Resultado<ResultadoPaginado<CargoResponse>>.Ok(
            new ResultadoPaginado<CargoResponse>(
                filas.Select(ConstruirCargo).ToList(),
                new Paginacion(pagina, tamano, total)));
    }

    public async Task<Resultado<CargoResponse>> CobrarCargoAsync(
        int empleadoId,
        int cargoId,
        CobrarCargoRequest peticion,
        CancellationToken ct)
    {
        var cargo = await db.CargosReposicion
            .Include(c => c.Pagos)
            .Include(c => c.Prestamo).ThenInclude(p => p.Cliente)
            .FirstOrDefaultAsync(c => c.CargoId == cargoId, ct);

        if (cargo is null)
        {
            return Resultado<CargoResponse>.NoEncontrado($"No existe el cargo {cargoId}.");
        }

        var validador = new Validador();

        if (peticion.Importe is null or <= 0)
        {
            validador.Agregar("importe", "Es obligatorio y debe ser mayor que cero.");
        }

        var medio = (peticion.Medio ?? "efectivo").Trim().ToLowerInvariant();
        if (!MediosValidos.Contains(medio))
        {
            validador.Agregar("medio", $"Valor invalido. Permitidos: {string.Join(", ", MediosValidos)}.");
        }

        if (validador.HayErrores)
        {
            return Resultado<CargoResponse>.Invalido(validador.Errores);
        }

        var cobrado = cargo.Pagos.Sum(p => p.Importe);
        var saldo = cargo.Importe - cobrado;

        if (peticion.Importe!.Value > saldo)
        {
            return Resultado<CargoResponse>.Conflicto("cobro_excesivo",
                $"El saldo del cargo es {saldo:0.00}.",
                new Dictionary<string, object?> { ["saldo"] = saldo });
        }

        var pago = new PagoCargo
        {
            CargoId = cargo.CargoId,
            Importe = peticion.Importe.Value,
            Fecha = Reloj.Ahora,
            Medio = medio,
            EmpleadoId = empleadoId
        };

        db.PagosCargo.Add(pago);

        if (cobrado + pago.Importe >= cargo.Importe)
        {
            cargo.Estado = "pagado";
        }

        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "pago_cargo",
            pago.PagoCargoId.ToString(),
            "INSERT",
            null,
            new { pago.PagoCargoId, pago.CargoId, pago.Importe, pago.Medio, cargo.Estado },
            empleadoId,
            null,
            ct);

        return Resultado<CargoResponse>.Creado(
            new CargoResponse(
                cargo.CargoId,
                cargo.PrestamoId,
                cargo.Prestamo.ClienteId,
                cargo.Prestamo.Cliente.RazonSocial,
                cargo.Cantidad,
                cargo.Importe,
                cobrado + pago.Importe,
                cargo.Importe - cobrado - pago.Importe,
                cargo.Fecha,
                cargo.Estado),
            $"/api/activos/cargos/{cargoId}/pagos/{pago.PagoCargoId}");
    }

    // ---------- auxiliares ----------

    private Task<PrestamoActivo?> CargarPrestamoAsync(int prestamoId, CancellationToken ct)
        => db.PrestamosActivo
            .AsNoTracking()
            .Include(p => p.Cliente)
            .Include(p => p.TipoActivo)
            .Include(p => p.Devoluciones)
            .Include(p => p.Cargos).ThenInclude(c => c.Pagos)
            .FirstOrDefaultAsync(p => p.PrestamoId == prestamoId, ct);

    private static int CalcularPendiente(PrestamoActivo prestamo)
    {
        var devuelto = prestamo.Devoluciones.Sum(d => d.Cantidad);
        var cargado = prestamo.Cargos.Sum(c => c.Cantidad);
        return prestamo.Cantidad - devuelto - cargado;
    }

    private static PrestamoResponse ConstruirPrestamo(PrestamoActivo prestamo, DateOnly hoy)
    {
        var devuelto = prestamo.Devoluciones.Sum(d => d.Cantidad);
        var cargado = prestamo.Cargos.Sum(c => c.Cantidad);
        var pendiente = prestamo.Cantidad - devuelto - cargado;

        var totalCargado = prestamo.Cargos.Sum(c => c.Importe);
        var totalCobrado = prestamo.Cargos.SelectMany(c => c.Pagos).Sum(p => p.Importe);

        var vencido = prestamo.PlazoDevolucion is not null
                      && prestamo.PlazoDevolucion < hoy
                      && pendiente > 0;

        return new PrestamoResponse(
            prestamo.PrestamoId,
            prestamo.ClienteId,
            prestamo.Cliente.RazonSocial,
            prestamo.TipoActivoId,
            prestamo.TipoActivo.Nombre,
            prestamo.Cantidad,
            devuelto,
            cargado,
            pendiente,
            prestamo.TipoActivo.ValorReposicion,
            prestamo.FechaEntrega,
            prestamo.PlazoDevolucion,
            vencido,
            pendiente == 0 ? "completo" : prestamo.Estado,
            totalCargado,
            totalCobrado);
    }

    private static CargoResponse ConstruirCargo(CargoReposicion cargo)
    {
        var cobrado = cargo.Pagos.Sum(p => p.Importe);

        return new CargoResponse(
            cargo.CargoId,
            cargo.PrestamoId,
            cargo.Prestamo.ClienteId,
            cargo.Prestamo.Cliente.RazonSocial,
            cargo.Cantidad,
            cargo.Importe,
            cobrado,
            cargo.Importe - cobrado,
            cargo.Fecha,
            cargo.Estado);
    }
}
