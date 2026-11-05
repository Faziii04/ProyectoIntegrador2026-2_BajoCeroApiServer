namespace BajoCero.Api.Data.Entities;

/// <summary>Venta registrada a un cliente (tabla venta).</summary>
public sealed class Venta
{
    public int VentaId { get; set; }
    public int ClienteId { get; set; }
    public int? PedidoClienteId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DescuentoTotal { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Total { get; set; }
    public string Estado { get; set; } = "pendiente";
    public string EstadoPago { get; set; } = "pendiente";
    public int? EmpleadoId { get; set; }
    public DateOnly? FechaVencimientoPago { get; set; }

    public Cliente Cliente { get; set; } = null!;
    public PedidoCliente? Pedido { get; set; }
    public Factura? Factura { get; set; }
    public List<DetalleVenta> Detalles { get; set; } = new();
    public List<Pago> Pagos { get; set; } = new();
}

/// <summary>Linea de una venta (tabla detalle_venta).</summary>
public sealed class DetalleVenta
{
    public int VentaId { get; set; }
    public int LoteId { get; set; }
    public int FormatoId { get; set; }
    public int CantidadPaquetes { get; set; }
    public int UnidadesEquivalentes { get; set; }
    public decimal PrecioUnitarioCobrado { get; set; }
    public decimal DescuentoLinea { get; set; }

    public Venta Venta { get; set; } = null!;
    public FormatoPaquete Formato { get; set; } = null!;
}

/// <summary>Producto del catalogo (tabla producto).</summary>
public sealed class Producto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Presentacion { get; set; } = string.Empty;
    public string UnidadVenta { get; set; } = string.Empty;
    public decimal PesoUnitario { get; set; }
    public decimal Precio { get; set; }
    public string? ImagenUrl { get; set; }
    public int NivelMinimo { get; set; }
    public bool SujetoVencimiento { get; set; }
    public int? PlazoAlertaVencimiento { get; set; }
    public bool EsRetornable { get; set; }
    public string Estado { get; set; } = "activo";

    public List<FormatoPaquete> Formatos { get; set; } = new();
}

/// <summary>Formato/paquete de venta de un producto (tabla formato_paquete).</summary>
public sealed class FormatoPaquete
{
    public int FormatoId { get; set; }
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int UnidadesPorPaquete { get; set; }
    public decimal? PesoPaquete { get; set; }
    public decimal? PrecioPaquete { get; set; }
    public string Estado { get; set; } = "activo";

    public Producto Producto { get; set; } = null!;
}

/// <summary>Comprobante/factura de una venta (tabla factura).</summary>
public sealed class Factura
{
    public int ComprobanteId { get; set; }
    public int VentaId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateTime FechaEmision { get; set; }
    public decimal Total { get; set; }
    public string EstadoPago { get; set; } = string.Empty;

    public Venta Venta { get; set; } = null!;
}

/// <summary>Pago asociado a una venta (tabla pago).</summary>
public sealed class Pago
{
    public int PagoId { get; set; }
    public int VentaId { get; set; }
    public DateTime Fecha { get; set; }
    public decimal Importe { get; set; }
    public string Medio { get; set; } = string.Empty;
    public string Estado { get; set; } = "confirmado";
    public int EmpleadoId { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? EmpleadoRevisorId { get; set; }
    public DateTime? FechaRevision { get; set; }

    public Venta Venta { get; set; } = null!;
}
