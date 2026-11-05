namespace BajoCero.Api.Data.Entities;

/// <summary>Pedido realizado por un cliente (tabla pedido_cliente).</summary>
public sealed class PedidoCliente
{
    public int PedidoClienteId { get; set; }
    public int ClienteId { get; set; }
    public DateTime FechaPedido { get; set; }
    public string Modalidad { get; set; } = string.Empty;
    public int? DireccionId { get; set; }
    public string? DestinoDireccion { get; set; }
    public decimal? DestinoLatitud { get; set; }
    public decimal? DestinoLongitud { get; set; }
    public int? TarifaId { get; set; }
    public decimal CostoEnvio { get; set; }
    public string Estado { get; set; } = "confirmado";
    public string? MotivoCancelacion { get; set; }
    public int? EmpleadoCancelaId { get; set; }
    public DateTime? FechaCancelacion { get; set; }
    public string? Observaciones { get; set; }

    public Cliente Cliente { get; set; } = null!;
    public Venta? Venta { get; set; }
    public List<DetallePedidoCliente> Detalles { get; set; } = new();
    public List<HistorialEstadoPedido> HistorialEstados { get; set; } = new();
}

/// <summary>Linea de un pedido de cliente (tabla detalle_pedido_cliente).</summary>
public sealed class DetallePedidoCliente
{
    public int PedidoClienteId { get; set; }
    public int FormatoId { get; set; }
    public int CantidadPaquetes { get; set; }
    public int UnidadesEquivalentes { get; set; }
    public decimal PrecioUnitarioPactado { get; set; }

    public PedidoCliente Pedido { get; set; } = null!;
    public FormatoPaquete Formato { get; set; } = null!;
}

/// <summary>Historial de estados de un pedido (tabla historial_estado_pedido).</summary>
public sealed class HistorialEstadoPedido
{
    public long HistorialId { get; set; }
    public int PedidoClienteId { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public int? EmpleadoId { get; set; }
    public int? ClienteId { get; set; }

    public PedidoCliente Pedido { get; set; } = null!;
}
