using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Features.Ventas;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Reparto;

public sealed class RepartoServicio(BajoCeroDbContext db, AuditoriaService auditoria, VentaServicio ventas)
{
    public async Task<Resultado<List<object>>> ListarZonasAsync(CancellationToken ct)
    {
        var zones = await db.ZonasCobertura.AsNoTracking().OrderBy(z => z.Nombre).Select(z => new
        {
            z.ZonaId, z.Nombre, z.Descripcion, z.Limites, z.Estado,
            tarifas = db.TarifasEnvio.Where(t => t.ZonaId == z.ZonaId).OrderByDescending(t => t.FechaInicio)
                .Select(t => new { t.TarifaId, t.Costo, t.FechaInicio, t.FechaFin, t.Estado }).ToList()
        }).ToListAsync(ct);
        return Resultado<List<object>>.Ok(zones.Select(z => (object)z).ToList());
    }

    public async Task<Resultado<object>> CrearZonaAsync(int empleadoId, GuardarZonaRequest r, CancellationToken ct)
    {
        var validation = ValidarZona(r); if (validation is not null) return Resultado<object>.Invalido(validation);
        var zone = new ZonaCobertura { Nombre = r.Nombre!.Trim(), Descripcion = r.Descripcion?.Trim(), Limites = r.Limites!.Trim(), Estado = (r.Estado ?? "activa").Trim().ToLowerInvariant() };
        db.ZonasCobertura.Add(zone); await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("zona_cobertura", zone.ZonaId.ToString(), "INSERT", null, zone, empleadoId, null, ct);
        return Resultado<object>.Creado(new { zone.ZonaId, zone.Nombre, zone.Descripcion, zone.Limites, zone.Estado }, $"/api/logistica/zonas/{zone.ZonaId}");
    }

    public async Task<Resultado<object>> ActualizarZonaAsync(int empleadoId, int id, GuardarZonaRequest r, CancellationToken ct)
    {
        var validation = ValidarZona(r); if (validation is not null) return Resultado<object>.Invalido(validation);
        var zone = await db.ZonasCobertura.FirstOrDefaultAsync(z => z.ZonaId == id, ct);
        if (zone is null) return Resultado<object>.NoEncontrado($"No existe la zona {id}.");
        var old = new { zone.Nombre, zone.Descripcion, zone.Limites, zone.Estado };
        zone.Nombre = r.Nombre!.Trim(); zone.Descripcion = r.Descripcion?.Trim(); zone.Limites = r.Limites!.Trim(); zone.Estado = (r.Estado ?? zone.Estado).Trim().ToLowerInvariant();
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("zona_cobertura", id.ToString(), "UPDATE", old, zone, empleadoId, null, ct);
        return Resultado<object>.Ok(new { zone.ZonaId, zone.Nombre, zone.Descripcion, zone.Limites, zone.Estado });
    }

    public async Task<Resultado<object>> CrearTarifaAsync(int empleadoId, GuardarTarifaRequest r, CancellationToken ct)
    {
        var errors = ValidarTarifa(r); if (errors is not null) return Resultado<object>.Invalido(errors);
        if (!await db.ZonasCobertura.AnyAsync(z => z.ZonaId == r.ZonaId && z.Estado == "activa", ct)) return Resultado<object>.NoEncontrado("No existe una zona de cobertura activa.");
        var tarifa = new TarifaEnvio { ZonaId = r.ZonaId!.Value, Costo = r.Costo!.Value, FechaInicio = r.FechaInicio ?? Reloj.Hoy, FechaFin = r.FechaFin, Estado = r.Estado ?? "activa" };
        db.TarifasEnvio.Add(tarifa); await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("tarifa_envio", tarifa.TarifaId.ToString(), "INSERT", null, tarifa, empleadoId, null, ct);
        return Resultado<object>.Creado(new { tarifa.TarifaId, tarifa.ZonaId, tarifa.Costo, tarifa.FechaInicio, tarifa.FechaFin, tarifa.Estado }, $"/api/logistica/tarifas/{tarifa.TarifaId}");
    }

    public async Task<Resultado<object>> ActualizarTarifaAsync(int empleadoId, int id, GuardarTarifaRequest r, CancellationToken ct)
    {
        var errors = ValidarTarifa(r); if (errors is not null) return Resultado<object>.Invalido(errors);
        var tarifa = await db.TarifasEnvio.FirstOrDefaultAsync(t => t.TarifaId == id, ct);
        if (tarifa is null) return Resultado<object>.NoEncontrado($"No existe la tarifa {id}.");
        var old = new { tarifa.ZonaId, tarifa.Costo, tarifa.FechaInicio, tarifa.FechaFin, tarifa.Estado };
        tarifa.ZonaId = r.ZonaId!.Value; tarifa.Costo = r.Costo!.Value; tarifa.FechaInicio = r.FechaInicio ?? tarifa.FechaInicio; tarifa.FechaFin = r.FechaFin; tarifa.Estado = r.Estado ?? tarifa.Estado;
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("tarifa_envio", id.ToString(), "UPDATE", old, tarifa, empleadoId, null, ct);
        return Resultado<object>.Ok(new { tarifa.TarifaId, tarifa.ZonaId, tarifa.Costo, tarifa.FechaInicio, tarifa.FechaFin, tarifa.Estado });
    }

    public async Task<Resultado<List<object>>> ListarVehiculosAsync(CancellationToken ct)
    {
        var items = await db.Vehiculos.AsNoTracking().OrderBy(v => v.Placa).Select(v => new
        {
            v.VehiculoId, v.Placa, v.Marca, v.Modelo, v.CapacidadCarga, v.EstadoOperativo, v.VencimientoSoat,
            disponible = v.EstadoOperativo == "operativo" && v.VencimientoSoat >= Reloj.Hoy && !db.AsignacionesVehiculo.Any(a => a.VehiculoId == v.VehiculoId && a.FechaFin == null),
            repartidorActual = db.AsignacionesVehiculo.Where(a => a.VehiculoId == v.VehiculoId && a.FechaFin == null).Select(a => (int?)a.RepartidorId).FirstOrDefault()
        }).ToListAsync(ct);
        return Resultado<List<object>>.Ok(items.Select(i => (object)i).ToList());
    }

    public async Task<Resultado<object>> CrearVehiculoAsync(int empleadoId, GuardarVehiculoRequest r, CancellationToken ct)
    {
        var errors = ValidarVehiculo(r); if (errors is not null) return Resultado<object>.Invalido(errors);
        var plate = r.Placa!.Trim().ToUpperInvariant();
        if (await db.Vehiculos.AnyAsync(v => v.Placa == plate, ct)) return Resultado<object>.Conflicto("placa_duplicada", "La placa ya está registrada.");
        var v = new Vehiculo { Placa = plate, Marca = r.Marca!.Trim(), Modelo = r.Modelo!.Trim(), CapacidadCarga = r.CapacidadCarga!.Value, EstadoOperativo = r.EstadoOperativo ?? "operativo", VencimientoSoat = r.VencimientoSoat!.Value };
        db.Vehiculos.Add(v); await db.SaveChangesAsync(ct);
        db.Almacenamientos.Add(new Almacenamiento { Nombre = NombreAlmacenVehiculo(v.Placa), Tipo = "vehiculo", Descripcion = $"Existencias en tránsito del vehículo {v.Placa}.", Capacidad = v.CapacidadCarga, Estado = "activo" });
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("vehiculo", v.VehiculoId.ToString(), "INSERT", null, v, empleadoId, null, ct);
        return Resultado<object>.Creado(new { v.VehiculoId, v.Placa, v.Marca, v.Modelo, v.CapacidadCarga, v.EstadoOperativo, v.VencimientoSoat }, $"/api/logistica/vehiculos/{v.VehiculoId}");
    }

    public async Task<Resultado<object>> ActualizarVehiculoAsync(int empleadoId, int id, GuardarVehiculoRequest r, CancellationToken ct)
    {
        var errors = ValidarVehiculo(r); if (errors is not null) return Resultado<object>.Invalido(errors);
        var v = await db.Vehiculos.FirstOrDefaultAsync(x => x.VehiculoId == id, ct);
        if (v is null) return Resultado<object>.NoEncontrado($"No existe el vehículo {id}.");
        var plate = r.Placa!.Trim().ToUpperInvariant();
        if (await db.Vehiculos.AnyAsync(x => x.VehiculoId != id && x.Placa == plate, ct)) return Resultado<object>.Conflicto("placa_duplicada", "La placa ya está registrada.");
        var oldPlate = v.Placa; var old = new { v.Placa, v.Marca, v.Modelo, v.CapacidadCarga, v.EstadoOperativo, v.VencimientoSoat };
        v.Placa = plate; v.Marca = r.Marca!.Trim(); v.Modelo = r.Modelo!.Trim(); v.CapacidadCarga = r.CapacidadCarga!.Value; v.EstadoOperativo = r.EstadoOperativo ?? v.EstadoOperativo; v.VencimientoSoat = r.VencimientoSoat!.Value;
        var vehicleWarehouse = await db.Almacenamientos.FirstOrDefaultAsync(a => a.Nombre == NombreAlmacenVehiculo(oldPlate), ct);
        if (vehicleWarehouse is not null) { vehicleWarehouse.Nombre = NombreAlmacenVehiculo(plate); vehicleWarehouse.Capacidad = v.CapacidadCarga; vehicleWarehouse.Estado = v.EstadoOperativo == "operativo" ? "activo" : "inactivo"; }
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("vehiculo", id.ToString(), "UPDATE", old, v, empleadoId, null, ct);
        return Resultado<object>.Ok(new { v.VehiculoId, v.Placa, v.Marca, v.Modelo, v.CapacidadCarga, v.EstadoOperativo, v.VencimientoSoat });
    }

    public async Task<Resultado<List<object>>> ListarRepartidoresAsync(CancellationToken ct)
    {
        var items = await db.Repartidores.AsNoTracking().OrderBy(r => r.EmpleadoId).Select(r => new { r.RepartidorId, r.EmpleadoId, empleado = r.Empleado.Nombres + " " + r.Empleado.Apellidos, r.Licencia, r.Estado,
            asignacionActiva = db.AsignacionesVehiculo.Where(a => a.RepartidorId == r.RepartidorId && a.FechaFin == null).Select(a => (int?)a.AsignacionId).FirstOrDefault(),
            historialOperativo = db.AsignacionesVehiculo.Where(a => a.RepartidorId == r.RepartidorId).OrderByDescending(a => a.FechaInicio)
                .Select(a => new { a.AsignacionId, a.VehiculoId, placa = a.Vehiculo.Placa, a.FechaInicio, a.FechaFin }).ToList() }).ToListAsync(ct);
        return Resultado<List<object>>.Ok(items.Select(i => (object)i).ToList());
    }

    public async Task<Resultado<object>> CrearRepartidorAsync(int empleadoId, GuardarRepartidorRequest r, CancellationToken ct)
    {
        if (r.EmpleadoId is null || !await db.Empleados.AnyAsync(e => e.EmpleadoId == r.EmpleadoId && e.Estado == "activo", ct)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["empleadoId"] = ["Selecciona un empleado activo."] });
        if (await db.Repartidores.AnyAsync(x => x.EmpleadoId == r.EmpleadoId, ct)) return Resultado<object>.Conflicto("repartidor_duplicado", "El empleado ya está vinculado a un repartidor.");
        var d = new Repartidor { EmpleadoId = r.EmpleadoId.Value, Licencia = r.Licencia?.Trim(), Estado = r.Estado ?? "activo" };
        db.Repartidores.Add(d); await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("repartidor", d.RepartidorId.ToString(), "INSERT", null, d, empleadoId, null, ct);
        return Resultado<object>.Creado(new { d.RepartidorId, d.EmpleadoId, d.Licencia, d.Estado }, $"/api/logistica/repartidores/{d.RepartidorId}");
    }

    public async Task<Resultado<object>> ActualizarRepartidorAsync(int empleadoId, int id, GuardarRepartidorRequest r, CancellationToken ct)
    {
        var d = await db.Repartidores.FirstOrDefaultAsync(x => x.RepartidorId == id, ct);
        if (d is null) return Resultado<object>.NoEncontrado($"No existe el repartidor {id}.");
        if (r.EmpleadoId is null || !await db.Empleados.AnyAsync(e => e.EmpleadoId == r.EmpleadoId && e.Estado == "activo", ct)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["empleadoId"] = ["Selecciona un empleado activo."] });
        if (await db.Repartidores.AnyAsync(x => x.RepartidorId != id && x.EmpleadoId == r.EmpleadoId, ct)) return Resultado<object>.Conflicto("repartidor_duplicado", "El empleado ya está vinculado a otro repartidor.");
        var old = new { d.EmpleadoId, d.Licencia, d.Estado }; d.EmpleadoId = r.EmpleadoId.Value; d.Licencia = r.Licencia?.Trim(); d.Estado = r.Estado ?? d.Estado;
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("repartidor", id.ToString(), "UPDATE", old, d, empleadoId, null, ct);
        return Resultado<object>.Ok(new { d.RepartidorId, d.EmpleadoId, d.Licencia, d.Estado });
    }

    public async Task<Resultado<object>> AsignarVehiculoAsync(int empleadoId, AsignarVehiculoRequest r, CancellationToken ct)
    {
        if (r.VehiculoId is null || r.RepartidorId is null) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["asignacion"] = ["Vehículo y repartidor son obligatorios."] });
        var vehicle = await db.Vehiculos.FirstOrDefaultAsync(v => v.VehiculoId == r.VehiculoId, ct);
        var driver = await db.Repartidores.Include(x => x.Empleado).FirstOrDefaultAsync(d => d.RepartidorId == r.RepartidorId, ct);
        if (vehicle is null || driver is null) return Resultado<object>.NoEncontrado("No existe el vehículo o el repartidor.");
        if (vehicle.EstadoOperativo != "operativo" || vehicle.VencimientoSoat < Reloj.Hoy || driver.Estado != "activo" || driver.Empleado.Estado != "activo") return Resultado<object>.Conflicto("recurso_no_disponible", "El vehículo debe estar operativo y con SOAT vigente; el repartidor debe estar activo.");
        if (await db.AsignacionesVehiculo.AnyAsync(a => a.FechaFin == null && (a.VehiculoId == vehicle.VehiculoId || a.RepartidorId == driver.RepartidorId), ct)) return Resultado<object>.Conflicto("asignacion_simultanea", "El vehículo o el repartidor ya tiene una asignación vigente.");
        var a = new AsignacionVehiculo { VehiculoId = vehicle.VehiculoId, RepartidorId = driver.RepartidorId, FechaInicio = r.FechaInicio ?? Reloj.Ahora };
        db.AsignacionesVehiculo.Add(a); await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("asignacion_vehiculo", a.AsignacionId.ToString(), "INSERT", null, a, empleadoId, null, ct);
        return Resultado<object>.Creado(new { a.AsignacionId, a.VehiculoId, a.RepartidorId, a.FechaInicio, a.FechaFin }, $"/api/logistica/asignaciones/{a.AsignacionId}");
    }

    public async Task<Resultado<object>> CerrarAsignacionAsync(int empleadoId, int id, CancellationToken ct)
    {
        var a = await db.AsignacionesVehiculo.FirstOrDefaultAsync(x => x.AsignacionId == id, ct);
        if (a is null) return Resultado<object>.NoEncontrado($"No existe la asignación {id}.");
        if (a.FechaFin != null) return Resultado<object>.Conflicto("asignacion_cerrada", "La asignación ya finalizó.");
        if (await db.Recorridos.AnyAsync(r => r.AsignacionId == id && r.Estado == "en_curso", ct)) return Resultado<object>.Conflicto("recorrido_activo", "No se puede cerrar la asignación mientras haya un recorrido en curso.");
        a.FechaFin = Reloj.Ahora; await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("asignacion_vehiculo", id.ToString(), "UPDATE", new { fechaFin = (DateTime?)null }, new { a.FechaFin }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { a.AsignacionId, a.FechaFin });
    }

    public async Task<Resultado<object>> CrearRecorridoAsync(int empleadoId, CrearRecorridoRequest r, CancellationToken ct)
    {
        if (r.AsignacionId is null || string.IsNullOrWhiteSpace(r.PuntoSalida) || r.LatitudSalida is null or < -90 or > 90 || r.LongitudSalida is null or < -180 or > 180) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["recorrido"] = ["Asignación, punto de salida, latitud y longitud válidas son obligatorios."] });
        var asignacion = await db.AsignacionesVehiculo.Include(a => a.Repartidor).ThenInclude(d => d.Empleado).Include(a => a.Vehiculo).FirstOrDefaultAsync(a => a.AsignacionId == r.AsignacionId, ct);
        if (asignacion is null || asignacion.FechaFin != null || asignacion.Repartidor.Estado != "activo" || asignacion.Repartidor.Empleado.Estado != "activo" || asignacion.Vehiculo.EstadoOperativo != "operativo" || asignacion.Vehiculo.VencimientoSoat < Reloj.Hoy)
            return Resultado<object>.Conflicto("asignacion_no_disponible", "La asignación no está vigente o el vehículo/repartidor no está disponible.");
        var route = new Recorrido { AsignacionId = asignacion.AsignacionId, Fecha = r.Fecha ?? Reloj.Hoy,
            PuntoSalida = $"{r.PuntoSalida.Trim()} [{r.LatitudSalida.Value:0.######},{r.LongitudSalida.Value:0.######}]", Estado = "planificado" };
        db.Recorridos.Add(route); await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("recorrido", route.RecorridoId.ToString(), "INSERT", null, route, empleadoId, null, ct);
        return Resultado<object>.Creado(new { route.RecorridoId, route.AsignacionId, route.Fecha, route.PuntoSalida, route.Estado }, $"/api/logistica/recorridos/{route.RecorridoId}");
    }

    public async Task<Resultado<object>> AsignarPedidosAsync(int empleadoId, int id, AsignarPedidosRequest r, CancellationToken ct)
    {
        var ids = r.PedidoIds?.Distinct().ToList() ?? [];
        if (ids.Count == 0) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["pedidoIds"] = ["Incluye al menos un pedido."] });
        var route = await db.Recorridos.Include(x => x.Asignacion).ThenInclude(a => a.Vehiculo).FirstOrDefaultAsync(x => x.RecorridoId == id, ct);
        if (route is null || route.Estado != "planificado") return Resultado<object>.Conflicto("recorrido_no_planificable", "El recorrido no existe o ya fue despachado.");
        var deliveries = await db.Entregas.Where(e => ids.Contains(e.PedidoClienteId)).ToListAsync(ct);
        if (deliveries.Count != ids.Count || deliveries.Any(e => e.Estado != "pendiente" || e.RecorridoId != null)) return Resultado<object>.Conflicto("pedido_no_asignable", "Todos los pedidos deben tener entrega pendiente sin asignación vigente.");
        var all = await db.Entregas.Where(e => e.RecorridoId == id).Select(e => e.PedidoClienteId).ToListAsync(ct);
        all.AddRange(ids);
        var weights = await db.DetallesPedidoCliente.Where(d => all.Contains(d.PedidoClienteId)).Select(d => new { d.PedidoClienteId,
            Peso = d.CantidadPaquetes * (d.Formato.PesoPaquete ?? d.Formato.Producto.PesoUnitario * d.Formato.UnidadesPorPaquete) }).ToListAsync(ct);
        var totalWeight = weights.Sum(x => x.Peso);
        if (totalWeight > route.Asignacion.Vehiculo.CapacidadCarga) return Resultado<object>.Conflicto("capacidad_excedida", $"La carga estimada ({totalWeight:0.##}) excede la capacidad del vehículo ({route.Asignacion.Vehiculo.CapacidadCarga:0.##}).");
        var orders = await db.PedidosCliente.Where(p => ids.Contains(p.PedidoClienteId)).Select(p => new { p.PedidoClienteId, p.DestinoLatitud, p.DestinoLongitud }).ToListAsync(ct);
        var points = orders.Select(o => (o.PedidoClienteId, (double?)o.DestinoLongitud, (double?)o.DestinoLatitud)).ToList();
        var origin = OrigenRecorrido(route.PuntoSalida);
        // A supplied order can preserve a dispatcher-edited route; otherwise propose
        // nearest-neighbour order from the recorded departure point.
        var ordered = r.OptimizarOrden == false ? ids : OrdenarParadas(points, origin.Lon, origin.Lat);
        route.DistanciaEstimada = (decimal)DistanciaRuta(points, ordered, origin.Lon, origin.Lat);
        for (var i = 0; i < ordered.Count; i++) { var delivery = deliveries.Single(e => e.PedidoClienteId == ordered[i]); delivery.RecorridoId = id; delivery.OrdenParada = i + 1; }
        route.Estado = "planificado"; await db.SaveChangesAsync(ct);
        await auditoria.RegistrarAsync("recorrido", id.ToString(), "UPDATE", new { pedidos = Array.Empty<int>() }, new { pedidos = ordered, pesoEstimado = totalWeight }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { route.RecorridoId, route.Estado, pesoEstimado = totalWeight, capacidad = route.Asignacion.Vehiculo.CapacidadCarga, ordenParadas = ordered });
    }

    public async Task<Resultado<object>> ObtenerRecorridoAsync(int id, CancellationToken ct)
    {
        var route = await db.Recorridos.AsNoTracking().Include(r => r.Asignacion).ThenInclude(a => a.Vehiculo).Include(r => r.Asignacion).ThenInclude(a => a.Repartidor).ThenInclude(d => d.Empleado).FirstOrDefaultAsync(r => r.RecorridoId == id, ct);
        if (route is null) return Resultado<object>.NoEncontrado($"No existe el recorrido {id}.");
        var deliveries = await db.Entregas.AsNoTracking().Where(e => e.RecorridoId == id).OrderBy(e => e.OrdenParada).Select(e => new { e.EntregaId, e.PedidoClienteId, e.OrdenParada, e.Estado, e.Incidencias,
            pedido = db.PedidosCliente.Where(p => p.PedidoClienteId == e.PedidoClienteId).Select(p => new { p.ClienteId, cliente = p.Cliente.RazonSocial, p.DestinoDireccion, p.DestinoLatitud, p.DestinoLongitud, p.Modalidad }).FirstOrDefault() }).ToListAsync(ct);
        var loads = await db.CargasRecorrido.AsNoTracking().Where(c => c.RecorridoId == id).ToListAsync(ct);
        return Resultado<object>.Ok(new { route.RecorridoId, route.Fecha, route.PuntoSalida, route.DistanciaEstimada, route.Estado,
            vehiculo = new { route.Asignacion.VehiculoId, route.Asignacion.Vehiculo.Placa, route.Asignacion.Vehiculo.CapacidadCarga },
            repartidor = new { route.Asignacion.RepartidorId, nombre = route.Asignacion.Repartidor.Empleado.Nombres + " " + route.Asignacion.Repartidor.Empleado.Apellidos },
            entregas = deliveries, carga = loads });
    }

    public async Task<Resultado<object>> EntregasDelRepartidorAsync(int empleadoId, CancellationToken ct)
    {
        var driver = await db.Repartidores.FirstOrDefaultAsync(d => d.EmpleadoId == empleadoId && d.Estado == "activo", ct);
        if (driver is null) return Resultado<object>.Prohibido("no_es_repartidor", "El empleado no tiene un perfil activo de repartidor.");
        var result = await db.Entregas.AsNoTracking().Where(e => e.RecorridoId != null && db.Recorridos.Any(r => r.RecorridoId == e.RecorridoId && db.AsignacionesVehiculo.Any(a => a.AsignacionId == r.AsignacionId && a.RepartidorId == driver.RepartidorId)))
            .OrderBy(e => e.RecorridoId).ThenBy(e => e.OrdenParada).Select(e => new { e.EntregaId, e.RecorridoId, e.OrdenParada, e.Estado, e.PedidoClienteId,
                pedido = db.PedidosCliente.Where(p => p.PedidoClienteId == e.PedidoClienteId).Select(p => new { p.ClienteId, cliente = p.Cliente.RazonSocial, p.DestinoDireccion, p.DestinoLatitud, p.DestinoLongitud,
                    contactoRecepcion = db.DireccionesCliente.Where(d => d.DireccionId == p.DireccionId).Select(d => d.ContactoRecepcion).FirstOrDefault(),
                    telefonoRecepcion = db.DireccionesCliente.Where(d => d.DireccionId == p.DireccionId).Select(d => d.TelefonoRecepcion).FirstOrDefault(),
                    referencias = db.DireccionesCliente.Where(d => d.DireccionId == p.DireccionId).Select(d => d.Referencias).FirstOrDefault(),
                    p.Modalidad, lineas = p.Detalles.Select(d => new { producto = d.Formato.Producto.Nombre, formato = d.Formato.Nombre, d.CantidadPaquetes }), ventaId = p.Venta == null ? (int?)null : p.Venta.VentaId,
                    saldo = p.Venta == null ? 0m : p.Venta.Total - (p.Venta.Pagos.Where(pg => pg.Estado == "confirmado").Sum(pg => (decimal?)pg.Importe) ?? 0m)
                        + (db.Reembolsos.Where(r => r.Estado == "confirmado" && p.Venta.Pagos.Any(pg => pg.PagoId == r.PagoId)).Sum(r => (decimal?)r.Importe) ?? 0m) }).FirstOrDefault() }).ToListAsync(ct);
        return Resultado<object>.Ok(new { repartidorId = driver.RepartidorId, entregas = result });
    }

    public async Task<Resultado<object>> ActualizarEstadoEntregaAsync(int empleadoId, int id, EstadoEntregaRequest r, CancellationToken ct)
    {
        var authorized = await EntregaDelRepartidorAsync(empleadoId, id, ct);
        if (authorized is null) return Resultado<object>.Prohibido("entrega_no_asignada", "La entrega no pertenece a un recorrido de este repartidor.");
        var e = await db.Entregas.FirstOrDefaultAsync(x => x.EntregaId == id, ct);
        if (e is null) return Resultado<object>.NoEncontrado($"No existe la entrega {id}.");
        var next = r.Estado?.Trim().ToLowerInvariant();
        if (next is not ("en_camino" or "en_atencion") || !(e.Estado == "pendiente" && next == "en_camino" || e.Estado == "en_camino" && next == "en_atencion"))
            return Resultado<object>.Conflicto("transicion_invalida", "Transición de entrega no permitida.");
        await CambiarEstadoEntregaAsync(e, next!, empleadoId, r.Observacion, ct);
        return Resultado<object>.Ok(new { e.EntregaId, e.Estado, e.FechaHoraEstado });
    }

    public async Task<Resultado<object>> ConfirmarEntregaAsync(int empleadoId, int id, EstadoEntregaRequest r, CancellationToken ct)
    {
        if (await EntregaDelRepartidorAsync(empleadoId, id, ct) is null) return Resultado<object>.Prohibido("entrega_no_asignada", "La entrega no pertenece a un recorrido de este repartidor.");
        var e = await db.Entregas.FirstOrDefaultAsync(x => x.EntregaId == id, ct);
        if (e is null) return Resultado<object>.NoEncontrado($"No existe la entrega {id}.");
        if (e.Estado is not ("en_atencion" or "en_camino")) return Resultado<object>.Conflicto("transicion_invalida", "La entrega no está en curso.");
        if (e.RecorridoId is null || !await db.Recorridos.AnyAsync(x => x.RecorridoId == e.RecorridoId && x.Estado == "en_curso", ct)) return Resultado<object>.Conflicto("recorrido_no_despachado", "La entrega requiere un recorrido con carga confirmada y en curso.");
        var order = await db.PedidosCliente.FirstOrDefaultAsync(p => p.PedidoClienteId == e.PedidoClienteId, ct);
        var sale = await db.Ventas.FirstOrDefaultAsync(v => v.PedidoClienteId == e.PedidoClienteId, ct);
        if (order is null || sale is null) return Resultado<object>.Conflicto("pedido_sin_venta", "El pedido no tiene venta pendiente asociada.");
        var reservationSnapshot = await db.ReservasStock.Where(x => x.PedidoClienteId == order.PedidoClienteId && x.Estado == "activa").Select(x => new { x.LoteId, x.FormatoId, x.CantidadPaquetes }).ToListAsync(ct);
        var before = e.Estado; e.Estado = "entregada"; e.FechaHoraEstado = Reloj.Ahora; e.Incidencias = r.Observacion;
        db.HistorialEstadosEntrega.Add(new HistorialEstadoEntrega { EntregaId = id, EstadoAnterior = before, EstadoNuevo = e.Estado, FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId, Observacion = r.Observacion });
        var oldOrder = order.Estado; order.Estado = "entrega_confirmada";
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = order.PedidoClienteId, EstadoAnterior = oldOrder, EstadoNuevo = order.Estado, FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId });
        await db.SaveChangesAsync(ct);
        var confirmed = await ventas.ConfirmarAsync(empleadoId, sale.VentaId, new ConfirmarVentaRequest(true), ct);
        if (confirmed.Estado is not (EstadoResultado.Ok or EstadoResultado.Creado))
        {
            order.Estado = oldOrder; e.Estado = before; await db.SaveChangesAsync(ct);
            return Resultado<object>.Conflicto(confirmed.Codigo ?? "venta_no_confirmada", confirmed.Detalle ?? "No se pudo completar la venta.");
        }
        var deliveredState = order.Estado; order.Estado = "entregado";
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = order.PedidoClienteId, EstadoAnterior = deliveredState, EstadoNuevo = order.Estado, FechaHora = Reloj.Ahora, EmpleadoId = empleadoId });
        var cargas = await db.CargasRecorrido.Where(c => c.RecorridoId == e.RecorridoId).ToListAsync(ct);
        foreach (var reserve in reservationSnapshot)
        {
            var load = cargas.FirstOrDefault(c => c.LoteId == reserve.LoteId && c.FormatoId == reserve.FormatoId);
            if (load is not null) load.CantidadEntregada += reserve.CantidadPaquetes;
        }
        db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = order.ClienteId, PedidoClienteId = order.PedidoClienteId, Tipo = "pedido_entregado", FechaHora = Reloj.Ahora, Resultado = "pendiente", Intentos = 0 });
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("entrega", id.ToString(), "UPDATE", new { estado = before }, new { e.Estado, ventaId = sale.VentaId }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { e.EntregaId, e.Estado, ventaId = sale.VentaId, ventaConfirmada = true });
    }

    public async Task<Resultado<object>> RegistrarFalloAsync(int empleadoId, int id, IntentoEntregaRequest r, CancellationToken ct)
    {
        var driver = await db.Repartidores.FirstOrDefaultAsync(d => d.EmpleadoId == empleadoId && d.Estado == "activo", ct);
        var e = await db.Entregas.FirstOrDefaultAsync(x => x.EntregaId == id, ct);
        if (driver is null || e is null) return Resultado<object>.NoEncontrado("No existe el repartidor o la entrega.");
        if (e.RecorridoId is null || !await db.Recorridos.AnyAsync(x => x.RecorridoId == e.RecorridoId && db.AsignacionesVehiculo.Any(a => a.AsignacionId == x.AsignacionId && a.RepartidorId == driver.RepartidorId), ct)) return Resultado<object>.Prohibido("entrega_no_asignada", "La entrega no pertenece a este repartidor.");
        if (e.Estado is not ("en_camino" or "en_atencion") || string.IsNullOrWhiteSpace(r.Motivo)) return Resultado<object>.Conflicto("intento_invalido", "La entrega debe estar en curso e indicar el motivo del fallo.");
        var num = (await db.IntentosEntrega.Where(i => i.EntregaId == id).Select(i => (int?)i.NumeroIntento).MaxAsync(ct) ?? 0) + 1;
        db.IntentosEntrega.Add(new IntentoEntrega { EntregaId = id, NumeroIntento = num, FechaHora = Reloj.Ahora, Resultado = "fallido", MotivoFallo = r.Motivo.Trim(), RepartidorId = driver.RepartidorId });
        var before = e.Estado; e.Estado = "fallida"; e.FechaHoraEstado = Reloj.Ahora; e.Incidencias = r.Motivo.Trim();
        db.HistorialEstadosEntrega.Add(new HistorialEstadoEntrega { EntregaId = id, EstadoAnterior = before, EstadoNuevo = e.Estado, FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId, Observacion = r.Motivo.Trim() });
        var order = await db.PedidosCliente.FirstAsync(p => p.PedidoClienteId == e.PedidoClienteId, ct); var old = order.Estado; order.Estado = "entrega_fallida";
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = order.PedidoClienteId, EstadoAnterior = old, EstadoNuevo = order.Estado, FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId });
        db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = order.ClienteId, PedidoClienteId = order.PedidoClienteId, Tipo = "entrega_fallida", FechaHora = Reloj.Ahora, Resultado = "pendiente", Intentos = 0 });
        db.Alertas.Add(new Alerta { Tipo = "entrega_fallida", ReferenciaTabla = "entrega", ReferenciaId = id, FechaGeneracion = Reloj.Ahora, Estado = "activa" });
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("entrega", id.ToString(), "UPDATE", new { estado = before }, new { e.Estado, motivo = r.Motivo, numeroIntento = num }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { e.EntregaId, intento = num, e.Estado, e.Incidencias });
    }

    public async Task<Resultado<object>> ResolverFalloAsync(int empleadoId, int id, ResolverEntregaRequest r, CancellationToken ct)
    {
        var e = await db.Entregas.FirstOrDefaultAsync(x => x.EntregaId == id, ct);
        if (e is null) return Resultado<object>.NoEncontrado($"No existe la entrega {id}.");
        if (e.Estado != "fallida" || r.NumeroIntento is null || string.IsNullOrWhiteSpace(r.Decision)) return Resultado<object>.Conflicto("entrega_no_fallida", "Indica un intento de entrega fallido y una decisión.");
        if (e.RecorridoId is not null && await db.Recorridos.AnyAsync(x => x.RecorridoId == e.RecorridoId && x.Estado != "cerrado", ct)) return Resultado<object>.Conflicto("recorrido_abierto", "Cierra el recorrido y registra el retorno de la carga antes de resolver la entrega.");
        var attempt = await db.IntentosEntrega.FirstOrDefaultAsync(i => i.EntregaId == id && i.NumeroIntento == r.NumeroIntento && i.Resultado == "fallido", ct);
        if (attempt is null) return Resultado<object>.NoEncontrado("No existe ese intento fallido.");
        if (await db.ResolucionesEntregaFallida.AnyAsync(x => x.EntregaId == id && x.NumeroIntento == attempt.NumeroIntento, ct)) return Resultado<object>.Conflicto("intento_ya_resuelto", "Ese intento ya tiene una resolución.");
        var decision = r.Decision.Trim().ToLowerInvariant(); if (decision is not ("reprogramar" or "pendiente_reparto" or "cancelar")) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["decision"] = ["Usa reprogramar, pendiente_reparto o cancelar."] });
        db.ResolucionesEntregaFallida.Add(new ResolucionEntregaFallida { EntregaId = id, NumeroIntento = attempt.NumeroIntento, Decision = decision, Fecha = Reloj.Ahora, EmpleadoId = empleadoId });
        var order = await db.PedidosCliente.FirstAsync(p => p.PedidoClienteId == e.PedidoClienteId, ct); var old = order.Estado;
        if (decision == "cancelar")
        {
            order.Estado = "cancelado"; order.MotivoCancelacion = "Cancelado tras entrega fallida"; order.FechaCancelacion = Reloj.Ahora; order.EmpleadoCancelaId = empleadoId;
            var sale = await db.Ventas.Include(v => v.Pagos).FirstOrDefaultAsync(v => v.PedidoClienteId == order.PedidoClienteId, ct);
            if (sale is not null)
            {
                sale.Estado = "cancelada";
                foreach (var payment in sale.Pagos.Where(p => p.Estado == "confirmado"))
                {
                    var refunded = await db.Reembolsos.Where(x => x.PagoId == payment.PagoId && x.Estado != "rechazado").SumAsync(x => (decimal?)x.Importe, ct) ?? 0m;
                    var amount = payment.Importe - refunded;
                    if (amount > 0) db.Reembolsos.Add(new Reembolso { PagoId = payment.PagoId, PedidoClienteId = order.PedidoClienteId, Importe = amount, Medio = payment.Medio, Estado = "pendiente", Fecha = Reloj.Ahora, EmpleadoId = empleadoId });
                }
            }
        }
        else
        {
            var lines = await db.DetallesPedidoCliente.Where(d => d.PedidoClienteId == order.PedidoClienteId).ToListAsync(ct);
            foreach (var detail in lines)
            {
                var remaining = detail.CantidadPaquetes;
                var stocks = await db.StocksLote.Include(s => s.Lote).Where(s => s.FormatoId == detail.FormatoId && s.CantidadFisica - s.CantidadReservada - s.CantidadNoApta > 0
                    && s.Lote.Estado != "no_apto" && (s.Lote.FechaVencimiento == null || s.Lote.FechaVencimiento >= Reloj.Hoy))
                    .OrderBy(s => s.Lote.FechaVencimiento ?? DateOnly.MaxValue).ThenBy(s => s.Lote.FechaElaboracion).ToListAsync(ct);
                foreach (var stock in stocks)
                {
                    if (remaining == 0) break;
                    var take = Math.Min(remaining, stock.CantidadFisica - stock.CantidadReservada - stock.CantidadNoApta);
                    stock.CantidadReservada += take; stock.FechaUltimaActualizacion = Reloj.Ahora; remaining -= take;
                    db.ReservasStock.Add(new ReservaStock { PedidoClienteId = order.PedidoClienteId, LoteId = stock.LoteId, FormatoId = stock.FormatoId, AlmacenamientoId = stock.AlmacenamientoId, CantidadPaquetes = take, Estado = "activa", FechaReserva = Reloj.Ahora });
                }
                if (remaining > 0) return Resultado<object>.Conflicto("existencias_insuficientes", $"No se pudo volver a reservar el pedido; faltan {remaining} paquetes del formato {detail.FormatoId}.");
            }
            order.Estado = "pendiente_reparto"; e.Estado = "pendiente"; e.RecorridoId = null; e.OrdenParada = null; e.FechaHoraEstado = Reloj.Ahora;
            db.HistorialEstadosEntrega.Add(new HistorialEstadoEntrega { EntregaId = id, EstadoAnterior = "fallida", EstadoNuevo = "pendiente", FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId, Observacion = decision });
        }
        if (decision == "cancelar") { e.Estado = "cancelada"; e.RecorridoId = null; e.FechaHoraEstado = Reloj.Ahora; db.HistorialEstadosEntrega.Add(new HistorialEstadoEntrega { EntregaId = id, EstadoAnterior = "fallida", EstadoNuevo = e.Estado, FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId, Observacion = decision }); }
        db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = order.PedidoClienteId, EstadoAnterior = old, EstadoNuevo = order.Estado, FechaHora = Reloj.Ahora, EmpleadoId = empleadoId });
        db.NotificacionesCliente.Add(new NotificacionCliente { ClienteId = order.ClienteId, PedidoClienteId = order.PedidoClienteId, Tipo = decision == "cancelar" ? "pedido_cancelado" : "entrega_reprogramada", FechaHora = Reloj.Ahora, Resultado = "pendiente", Intentos = 0 });
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("entrega", id.ToString(), "UPDATE", new { decision = (string?)null }, new { decision, estadoPedido = order.Estado }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { e.EntregaId, decision, e.Estado, pedidoEstado = order.Estado });
    }

    public async Task<Resultado<object>> ConfirmarCargaAsync(int empleadoId, int id, ConfirmarCargaRequest r, CancellationToken ct)
    {
        var route = await db.Recorridos.Include(x => x.Asignacion).ThenInclude(a => a.Vehiculo).FirstOrDefaultAsync(x => x.RecorridoId == id, ct);
        if (route is null || route.Estado != "planificado") return Resultado<object>.Conflicto("recorrido_no_cargable", "El recorrido no está planificado.");
        var deliveryOrderIds = await db.Entregas.Where(e => e.RecorridoId == id).Select(e => e.PedidoClienteId).ToListAsync(ct);
        if (deliveryOrderIds.Count == 0) return Resultado<object>.Conflicto("recorrido_vacio", "Asigna pedidos antes de confirmar la carga.");
        var reqLines = r.Lineas ?? [];
        if (reqLines.Count == 0) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["Incluye la carga del vehículo."] });
        var keys = new HashSet<(int, int)>();
        if (reqLines.Any(l => l.LoteId is null || l.FormatoId is null || !keys.Add((l.LoteId.Value, l.FormatoId.Value))))
            return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["No repitas lote y formato, e incluye ambos identificadores."] });
        var vehicleWarehouse = await db.Almacenamientos.FirstOrDefaultAsync(a => a.Nombre == NombreAlmacenVehiculo(route.Asignacion.Vehiculo.Placa), ct);
        if (vehicleWarehouse is null) return Resultado<object>.Conflicto("almacen_vehiculo_faltante", "El vehículo no tiene un almacén de tránsito configurado.");
        var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var line in reqLines)
        {
            if (line.LoteId is null || line.FormatoId is null || line.Cantidad is null or <= 0) return await RollbackObject(tx, "lineas", "Lote, formato y cantidad positiva son obligatorios.");
            var reservations = await db.ReservasStock.Where(s => deliveryOrderIds.Contains(s.PedidoClienteId) && s.Estado == "activa" && s.LoteId == line.LoteId && s.FormatoId == line.FormatoId).OrderBy(s => s.AlmacenamientoId).ToListAsync(ct);
            var reserved = reservations.Sum(s => s.CantidadPaquetes);
            if (line.Cantidad != reserved) return await RollbackObject(tx, "cantidad", $"La carga debe coincidir con todas las unidades reservadas ({reserved}) para lote {line.LoteId}, formato {line.FormatoId}.");
            var lot = await db.Lotes.FirstOrDefaultAsync(l => l.LoteId == line.LoteId, ct);
            if (lot is null || lot.Estado == "no_apto" || lot.FechaVencimiento < Reloj.Hoy) return await RollbackObject(tx, "loteId", "El lote no existe, está vencido o no es apto.");
            var remaining = line.Cantidad.Value;
            foreach (var reservation in reservations)
            {
                if (remaining == 0) break;
                var take = Math.Min(remaining, reservation.CantidadPaquetes);
                var source = await db.StocksLote.FirstOrDefaultAsync(s => s.LoteId == reservation.LoteId && s.FormatoId == reservation.FormatoId && s.AlmacenamientoId == reservation.AlmacenamientoId, ct);
                if (source is null || source.CantidadFisica < take || source.CantidadReservada < take) return await RollbackObject(tx, "reserva_inconsistente", "La reserva de inventario no coincide con el stock físico.");
                var destination = await db.StocksLote.FirstOrDefaultAsync(s => s.LoteId == line.LoteId && s.FormatoId == line.FormatoId && s.AlmacenamientoId == vehicleWarehouse.AlmacenamientoId, ct);
                if (destination is null) { destination = new StockLote { LoteId = line.LoteId.Value, FormatoId = line.FormatoId.Value, AlmacenamientoId = vehicleWarehouse.AlmacenamientoId, FechaUltimaActualizacion = Reloj.Ahora }; db.StocksLote.Add(destination); }
                source.CantidadFisica -= take; source.CantidadReservada -= take; source.FechaUltimaActualizacion = Reloj.Ahora;
                destination.CantidadFisica += take; destination.CantidadReservada += take; destination.FechaUltimaActualizacion = Reloj.Ahora;
                reservation.CantidadPaquetes -= take;
                if (reservation.CantidadPaquetes == 0) db.ReservasStock.Remove(reservation);
                var targetReservation = await db.ReservasStock.FirstOrDefaultAsync(s => s.PedidoClienteId == reservation.PedidoClienteId && s.LoteId == reservation.LoteId && s.FormatoId == reservation.FormatoId && s.AlmacenamientoId == vehicleWarehouse.AlmacenamientoId, ct);
                if (targetReservation is null) db.ReservasStock.Add(new ReservaStock { PedidoClienteId = reservation.PedidoClienteId, LoteId = reservation.LoteId, FormatoId = reservation.FormatoId, AlmacenamientoId = vehicleWarehouse.AlmacenamientoId, CantidadPaquetes = take, Estado = "activa", FechaReserva = reservation.FechaReserva });
                else targetReservation.CantidadPaquetes += take;
                db.MovimientosInventario.Add(new MovimientoInventario { Tipo = "traslado", FechaHora = Reloj.Ahora, LoteId = line.LoteId, FormatoId = line.FormatoId,
                    AlmacenamientoOrigenId = source.AlmacenamientoId, AlmacenamientoDestinoId = vehicleWarehouse.AlmacenamientoId, Cantidad = take,
                    Motivo = $"Carga para recorrido {id}", EmpleadoId = empleadoId, OperacionOrigen = "recorrido", OperacionOrigenId = id });
                await db.SaveChangesAsync(ct);
                remaining -= take;
            }
            if (remaining > 0) return await RollbackObject(tx, "cantidad", "No se pudo mover toda la cantidad reservada al vehículo.");
            db.CargasRecorrido.Add(new CargaRecorrido { RecorridoId = id, LoteId = line.LoteId.Value, FormatoId = line.FormatoId.Value, CantidadCargada = line.Cantidad.Value });
        }
        route.Estado = "en_curso";
        var routeOrders = await db.PedidosCliente.Where(p => deliveryOrderIds.Contains(p.PedidoClienteId)).ToListAsync(ct);
        foreach (var order in routeOrders)
        {
            var old = order.Estado; order.Estado = "en_camino";
            db.HistorialEstadosPedido.Add(new HistorialEstadoPedido { PedidoClienteId = order.PedidoClienteId, EstadoAnterior = old, EstadoNuevo = order.Estado, FechaHora = Reloj.Ahora, EmpleadoId = empleadoId });
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        await auditoria.RegistrarAsync("recorrido", id.ToString(), "UPDATE", new { estado = "planificado" }, new { estado = route.Estado, lineas = reqLines }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { route.RecorridoId, route.Estado, carga = reqLines });
    }

    public async Task<Resultado<object>> CerrarRecorridoAsync(int empleadoId, int id, CerrarRecorridoRequest r, CancellationToken ct)
    {
        var route = await db.Recorridos.Include(x => x.Asignacion).ThenInclude(a => a.Vehiculo).FirstOrDefaultAsync(x => x.RecorridoId == id, ct);
        if (route is null) return Resultado<object>.NoEncontrado($"No existe el recorrido {id}.");
        if (route.Estado != "en_curso") return Resultado<object>.Conflicto("recorrido_no_cerrable", "El recorrido no está en curso.");
        var lines = r.Lineas ?? [];
        var loads = await db.CargasRecorrido.Where(c => c.RecorridoId == id).ToListAsync(ct);
        var vehicleWarehouse = await db.Almacenamientos.FirstOrDefaultAsync(a => a.Nombre == NombreAlmacenVehiculo(route.Asignacion.Vehiculo.Placa), ct);
        if (vehicleWarehouse is null) return Resultado<object>.Conflicto("almacen_vehiculo_faltante", "No existe el almacén temporal del vehículo.");
        var orderIds = await db.Entregas.Where(e => e.RecorridoId == id).Select(e => e.PedidoClienteId).ToListAsync(ct);
        foreach (var line in lines)
        {
            var load = loads.SingleOrDefault(c => c.LoteId == line.LoteId && c.FormatoId == line.FormatoId);
            if (load is null || line.Entregados is null or < 0 || line.Retornados is null or < 0 || line.Perdidos is null or < 0) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["lineas"] = ["Hay un lote/formato no cargado o cantidades inválidas."] });
            if (line.Entregados + line.Retornados + line.Perdidos != load.CantidadCargada) return Resultado<object>.Conflicto("diferencia_carga", $"Lote {line.LoteId}, formato {line.FormatoId}: la carga no coincide con entregas, retornos y pérdidas.");
            if (line.Perdidos > 0 && string.IsNullOrWhiteSpace(line.Justificacion)) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["justificacion"] = ["Justifica las unidades perdidas."] });
            if (line.Retornados > 0 && line.DestinoAlmacenamientoId is null) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["destinoAlmacenamientoId"] = ["Indica el almacén al que regresan las unidades."] });
            var activeReserves = await db.ReservasStock.Where(x => orderIds.Contains(x.PedidoClienteId) && x.Estado == "activa" && x.LoteId == line.LoteId && x.FormatoId == line.FormatoId && x.AlmacenamientoId == vehicleWarehouse.AlmacenamientoId).ToListAsync(ct);
            var reservedUnits = activeReserves.Sum(x => x.CantidadPaquetes);
            if (reservedUnits != line.Retornados + line.Perdidos) return Resultado<object>.Conflicto("diferencia_reserva", $"Las unidades pendientes de los pedidos ({reservedUnits}) deben coincidir con retornos y pérdidas.");
            var vehicleStock = await db.StocksLote.FirstOrDefaultAsync(s => s.LoteId == line.LoteId && s.FormatoId == line.FormatoId && s.AlmacenamientoId == vehicleWarehouse.AlmacenamientoId, ct);
            if (vehicleStock is null || vehicleStock.CantidadFisica < line.Retornados + line.Perdidos || vehicleStock.CantidadReservada < line.Retornados + line.Perdidos) return Resultado<object>.Conflicto("stock_vehiculo_inconsistente", "La existencia física del vehículo no coincide con el cierre.");
            Almacenamiento? target = null;
            if (line.Retornados > 0)
            {
                target = await db.Almacenamientos.FirstOrDefaultAsync(a => a.AlmacenamientoId == line.DestinoAlmacenamientoId && a.Tipo != "vehiculo" && a.Estado == "activo", ct);
                if (target is null) return Resultado<object>.Invalido(new Dictionary<string, string[]> { ["destinoAlmacenamientoId"] = ["Selecciona un almacén activo."] });
                var targetStock = await db.StocksLote.FirstOrDefaultAsync(s => s.LoteId == line.LoteId && s.FormatoId == line.FormatoId && s.AlmacenamientoId == target.AlmacenamientoId, ct);
                if (targetStock is null) { targetStock = new StockLote { LoteId = line.LoteId!.Value, FormatoId = line.FormatoId!.Value, AlmacenamientoId = target.AlmacenamientoId, FechaUltimaActualizacion = Reloj.Ahora }; db.StocksLote.Add(targetStock); }
                targetStock.CantidadFisica += line.Retornados.Value; targetStock.FechaUltimaActualizacion = Reloj.Ahora;
                db.MovimientosInventario.Add(new MovimientoInventario { Tipo = "traslado", FechaHora = Reloj.Ahora, LoteId = line.LoteId, FormatoId = line.FormatoId, AlmacenamientoOrigenId = vehicleWarehouse.AlmacenamientoId, AlmacenamientoDestinoId = target.AlmacenamientoId, Cantidad = line.Retornados.Value, Motivo = $"Retorno de recorrido {id}", EmpleadoId = empleadoId, OperacionOrigen = "recorrido", OperacionOrigenId = id });
            }
            vehicleStock.CantidadFisica -= line.Retornados.Value + line.Perdidos.Value; vehicleStock.CantidadReservada -= line.Retornados.Value + line.Perdidos.Value; vehicleStock.FechaUltimaActualizacion = Reloj.Ahora;
            foreach (var reserve in activeReserves) reserve.Estado = "liberada";
            if (line.Perdidos > 0)
            {
                db.MovimientosInventario.Add(new MovimientoInventario { Tipo = "perdida", FechaHora = Reloj.Ahora, LoteId = line.LoteId, FormatoId = line.FormatoId, AlmacenamientoOrigenId = vehicleWarehouse.AlmacenamientoId, Cantidad = line.Perdidos.Value, Motivo = line.Justificacion, EmpleadoId = empleadoId, OperacionOrigen = "recorrido", OperacionOrigenId = id });
                db.Alertas.Add(new Alerta { Tipo = "incidencia_carga", ReferenciaTabla = "recorrido", ReferenciaId = id, FechaGeneracion = Reloj.Ahora, Estado = "activa", Observacion = line.Justificacion });
            }
            load.CantidadEntregada = line.Entregados.Value; load.CantidadRetornada = line.Retornados.Value; load.CantidadPerdida = line.Perdidos.Value; load.Justificacion = line.Justificacion;
        }
        if (lines.Count != loads.Count) return Resultado<object>.Conflicto("diferencia_carga", "Debes resolver todas las líneas de carga antes de cerrar el recorrido.");
        if (await db.Entregas.AnyAsync(e => e.RecorridoId == id && new[] { "pendiente", "en_camino", "en_atencion" }.Contains(e.Estado), ct)) return Resultado<object>.Conflicto("entregas_pendientes", "Resuelve todas las entregas antes de cerrar el recorrido.");
        route.Estado = "cerrado"; route.FechaCierre = Reloj.Ahora; route.EmpleadoCierreId = empleadoId;
        await db.SaveChangesAsync(ct); await auditoria.RegistrarAsync("recorrido", id.ToString(), "UPDATE", new { estado = "en_curso" }, new { estado = route.Estado, lineas = lines }, empleadoId, null, ct);
        return Resultado<object>.Ok(new { route.RecorridoId, route.Estado, route.FechaCierre, lineas = lines });
    }

    private async Task CambiarEstadoEntregaAsync(Entrega e, string estado, int empleadoId, string? obs, CancellationToken ct)
    {
        var old = e.Estado; e.Estado = estado; e.FechaHoraEstado = Reloj.Ahora; e.Incidencias = obs;
        db.HistorialEstadosEntrega.Add(new HistorialEstadoEntrega { EntregaId = e.EntregaId, EstadoAnterior = old, EstadoNuevo = estado, FechaHora = e.FechaHoraEstado, EmpleadoId = empleadoId, Observacion = obs });
        await db.SaveChangesAsync(ct);
    }

    private async Task<object?> EntregaDelRepartidorAsync(int empleadoId, int entregaId, CancellationToken ct)
    {
        var driverId = await db.Repartidores.Where(d => d.EmpleadoId == empleadoId && d.Estado == "activo").Select(d => (int?)d.RepartidorId).FirstOrDefaultAsync(ct);
        if (driverId is null) return null;
        return await db.Entregas.Where(e => e.EntregaId == entregaId && e.RecorridoId != null && db.Recorridos.Any(r => r.RecorridoId == e.RecorridoId && db.AsignacionesVehiculo.Any(a => a.AsignacionId == r.AsignacionId && a.RepartidorId == driverId)))
            .Select(e => (object)new { e.EntregaId }).FirstOrDefaultAsync(ct);
    }

    private static List<int> OrdenarParadas(List<(int Pedido, double? Lon, double? Lat)> points, double lon, double lat)
    {
        var remaining = points.ToList(); var result = new List<int>();
        while (remaining.Count > 0)
        {
            var next = remaining.OrderBy(p => p.Lon is null || p.Lat is null ? double.MaxValue : Distancia(lon, lat, p.Lon.Value, p.Lat.Value)).First();
            result.Add(next.Pedido); remaining.Remove(next); if (next.Lon is not null && next.Lat is not null) { lon = next.Lon.Value; lat = next.Lat.Value; }
        }
        return result;
    }

    private static (double Lon, double Lat) OrigenRecorrido(string puntoSalida)
    {
        var match = System.Text.RegularExpressions.Regex.Match(puntoSalida, @"\[\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*\]\s*$");
        return match.Success && double.TryParse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out var lat)
            && double.TryParse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture, out var lon) ? (lon, lat) : (0d, 0d);
    }

    private static double DistanciaRuta(List<(int Pedido, double? Lon, double? Lat)> points, List<int> ordered, double lon, double lat)
    {
        var total = 0d;
        foreach (var id in ordered)
        {
            var p = points.First(x => x.Pedido == id); if (p.Lon is null || p.Lat is null) continue;
            total += Distancia(lon, lat, p.Lon.Value, p.Lat.Value); lon = p.Lon.Value; lat = p.Lat.Value;
        }
        return total;
    }

    private static double Distancia(double lon1, double lat1, double lon2, double lat2)
    {
        const double rad = Math.PI / 180d; var dLat = (lat2-lat1)*rad; var dLon=(lon2-lon1)*rad;
        var a=Math.Pow(Math.Sin(dLat/2),2)+Math.Cos(lat1*rad)*Math.Cos(lat2*rad)*Math.Pow(Math.Sin(dLon/2),2);
        return 6371d*2*Math.Atan2(Math.Sqrt(a),Math.Sqrt(1-a));
    }

    private static string NombreAlmacenVehiculo(string plate) => $"Vehiculo {plate}";

    private static IDictionary<string, string[]>? ValidarZona(GuardarZonaRequest r)
    {
        var v = new Validador(); v.Requerido("nombre", r.Nombre, 100); v.Requerido("limites", r.Limites);
        v.EnConjunto("estado", r.Estado ?? "activa", "activa", "inactiva");
        if (v.HayErrores) return v.Errores;
        if (!r.Limites!.TrimStart().StartsWith('{') && !r.Limites.TrimStart().StartsWith('[')) return new Dictionary<string, string[]> { ["limites"] = ["Envía coordenadas GeoJSON JSON de un polígono."] };
        return null;
    }
    private static IDictionary<string, string[]>? ValidarTarifa(GuardarTarifaRequest r)
    {
        var v = new Validador(); if (r.ZonaId is null or <= 0) v.Agregar("zonaId", "Es obligatorio."); if (r.Costo is null or < 0) v.Agregar("costo", "No puede ser negativo.");
        v.EnConjunto("estado", r.Estado ?? "activa", "activa", "inactiva"); if (r.FechaFin is not null && r.FechaInicio is not null && r.FechaFin < r.FechaInicio) v.Agregar("fechaFin", "No puede ser anterior a fechaInicio."); return v.HayErrores ? v.Errores : null;
    }
    private static IDictionary<string, string[]>? ValidarVehiculo(GuardarVehiculoRequest r)
    {
        var v = new Validador(); v.Requerido("placa", r.Placa, 15); v.Requerido("marca", r.Marca, 50); v.Requerido("modelo", r.Modelo, 50);
        if (r.CapacidadCarga is null or <= 0) v.Agregar("capacidadCarga", "Debe ser mayor que cero."); if (r.VencimientoSoat is null) v.Agregar("vencimientoSoat", "Es obligatorio.");
        v.EnConjunto("estadoOperativo", r.EstadoOperativo ?? "operativo", "operativo", "mantenimiento", "inactivo"); return v.HayErrores ? v.Errores : null;
    }
    private static async Task<Resultado<object>> RollbackObject(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx, string field, string message)
    {
        await tx.RollbackAsync(); return Resultado<object>.Invalido(new Dictionary<string, string[]> { [field] = [message] });
    }
}
