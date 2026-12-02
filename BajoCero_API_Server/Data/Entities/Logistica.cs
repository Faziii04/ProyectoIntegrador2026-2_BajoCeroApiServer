namespace BajoCero.Api.Data.Entities;

public sealed class ZonaCobertura
{
    public int ZonaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Limites { get; set; } = string.Empty;
    public string Estado { get; set; } = "activa";
}

public sealed class TarifaEnvio
{
    public int TarifaId { get; set; }
    public int ZonaId { get; set; }
    public decimal Costo { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFin { get; set; }
    public string Estado { get; set; } = "activa";
}

public sealed class Vehiculo
{
    public int VehiculoId { get; set; }
    public string Placa { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public decimal CapacidadCarga { get; set; }
    public string EstadoOperativo { get; set; } = "operativo";
    public DateOnly VencimientoSoat { get; set; }
}

public sealed class Repartidor
{
    public int RepartidorId { get; set; }
    public int EmpleadoId { get; set; }
    public string? Licencia { get; set; }
    public string Estado { get; set; } = "activo";
    public Empleado Empleado { get; set; } = null!;
}

public sealed class AsignacionVehiculo
{
    public int AsignacionId { get; set; }
    public int VehiculoId { get; set; }
    public int RepartidorId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public Vehiculo Vehiculo { get; set; } = null!;
    public Repartidor Repartidor { get; set; } = null!;
}

public sealed class Recorrido
{
    public int RecorridoId { get; set; }
    public int AsignacionId { get; set; }
    public DateOnly Fecha { get; set; }
    public string PuntoSalida { get; set; } = string.Empty;
    public decimal? DistanciaEstimada { get; set; }
    public string Estado { get; set; } = "planificado";
    public DateTime? FechaCierre { get; set; }
    public int? EmpleadoCierreId { get; set; }
    public AsignacionVehiculo Asignacion { get; set; } = null!;
}

public sealed class Entrega
{
    public int EntregaId { get; set; }
    public int PedidoClienteId { get; set; }
    public int? RecorridoId { get; set; }
    public int? OrdenParada { get; set; }
    public string Estado { get; set; } = "pendiente";
    public DateTime FechaHoraEstado { get; set; }
    public string? Incidencias { get; set; }
}

public sealed class HistorialEstadoEntrega
{
    public long HistorialEntregaId { get; set; }
    public int EntregaId { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public int? EmpleadoId { get; set; }
    public string? Observacion { get; set; }
}

public sealed class IntentoEntrega
{
    public int EntregaId { get; set; }
    public int NumeroIntento { get; set; }
    public DateTime FechaHora { get; set; }
    public string Resultado { get; set; } = string.Empty;
    public string? MotivoFallo { get; set; }
    public int RepartidorId { get; set; }
}

public sealed class ResolucionEntregaFallida
{
    public int ResolucionId { get; set; }
    public int EntregaId { get; set; }
    public int NumeroIntento { get; set; }
    public string Decision { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public int EmpleadoId { get; set; }
}

public sealed class ReservaStock
{
    public int PedidoClienteId { get; set; }
    public int LoteId { get; set; }
    public int FormatoId { get; set; }
    public int AlmacenamientoId { get; set; }
    public int CantidadPaquetes { get; set; }
    public string Estado { get; set; } = "activa";
    public DateTime FechaReserva { get; set; }
}

public sealed class CargaRecorrido
{
    public int RecorridoId { get; set; }
    public int LoteId { get; set; }
    public int FormatoId { get; set; }
    public int CantidadCargada { get; set; }
    public int CantidadEntregada { get; set; }
    public int CantidadRetornada { get; set; }
    public int CantidadPerdida { get; set; }
    public string? Justificacion { get; set; }
}

public sealed class NotificacionCliente
{
    public long NotificacionId { get; set; }
    public int ClienteId { get; set; }
    public int? PedidoClienteId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public string Resultado { get; set; } = string.Empty;
    public int Intentos { get; set; }
}

public sealed class EnvioComprobante
{
    public int EnvioId { get; set; }
    public int ComprobanteId { get; set; }
    public string Canal { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public string Resultado { get; set; } = string.Empty;
    public int Intentos { get; set; }
}
