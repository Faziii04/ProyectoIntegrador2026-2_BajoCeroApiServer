namespace BajoCero.Api.Data.Entities;

/// <summary>Proveedor de insumos (tabla proveedor). RF06/RF07.</summary>
public sealed class Proveedor
{
    public int ProveedorId { get; set; }
    public string RazonSocial { get; set; } = string.Empty;
    public string Nit { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? NombreContacto { get; set; }
    public string? Correo { get; set; }
    public string Estado { get; set; } = "activo";
    public DateOnly? FechaRegistro { get; set; }

    public List<TelefonoProveedor> Telefonos { get; set; } = new();
}

/// <summary>Telefono de un proveedor (tabla telefono_proveedor).</summary>
public sealed class TelefonoProveedor
{
    public int ProveedorId { get; set; }
    public string Telefono { get; set; } = string.Empty;

    public Proveedor Proveedor { get; set; } = null!;
}

/// <summary>Almacen donde se guardan insumos y productos terminados (tabla almacenamiento). RF101.</summary>
public sealed class Almacenamiento
{
    public int AlmacenamientoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = "almacen";
    public string? Descripcion { get; set; }
    public string? DireccionReferencia { get; set; }
    public decimal? Capacidad { get; set; }
    public string Estado { get; set; } = "activo";

    public List<InsumoAlmacenamiento> ExistenciasInsumo { get; set; } = new();
}

/// <summary>Insumo consumido en produccion (tabla insumo). RF08/RF09.</summary>
public sealed class Insumo
{
    public int InsumoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    public string UnidadMedida { get; set; } = string.Empty;
    public decimal NivelMinimo { get; set; }
    public decimal CostoPromedio { get; set; }
    public string Estado { get; set; } = "activo";

    public List<InsumoAlmacenamiento> Existencias { get; set; } = new();
}

/// <summary>Existencias de un insumo en un almacen (tabla insumo_almacenamiento).</summary>
public sealed class InsumoAlmacenamiento
{
    public int InsumoId { get; set; }
    public int AlmacenamientoId { get; set; }
    public decimal CantidadActual { get; set; }
    public DateTime FechaUltimaActualizacion { get; set; }

    public Insumo Insumo { get; set; } = null!;
    public Almacenamiento Almacenamiento { get; set; } = null!;
}

/// <summary>Lote producido de un producto (tabla lote). RF13/RF17.</summary>
public sealed class Lote
{
    public int LoteId { get; set; }
    public int OrdenId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaElaboracion { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public int CantidadAprobada { get; set; }
    public int CantidadRechazada { get; set; }
    public decimal? CostoUnitario { get; set; }
    public string Estado { get; set; } = "disponible";

    public List<StockLote> Existencias { get; set; } = new();
    public List<PerdidaProduccion> Perdidas { get; set; } = new();
    public OrdenProduccion Orden { get; set; } = null!;
}

/// <summary>Existencias de un lote por formato y almacen (tabla stock_lote). RF103.</summary>
public sealed class StockLote
{
    public int LoteId { get; set; }
    public int FormatoId { get; set; }
    public int AlmacenamientoId { get; set; }
    public int CantidadFisica { get; set; }
    public int CantidadReservada { get; set; }
    public int CantidadNoApta { get; set; }
    public DateTime FechaUltimaActualizacion { get; set; }

    public Lote Lote { get; set; } = null!;
    public FormatoPaquete Formato { get; set; } = null!;
    public Almacenamiento Almacenamiento { get; set; } = null!;
}

/// <summary>Movimiento de inventario de insumos o productos (tabla movimiento_inventario). RF27.</summary>
public sealed class MovimientoInventario
{
    public long MovimientoId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public int? InsumoId { get; set; }
    public int? LoteId { get; set; }
    public int? FormatoId { get; set; }
    public int? AlmacenamientoOrigenId { get; set; }
    public int? AlmacenamientoDestinoId { get; set; }
    public decimal Cantidad { get; set; }
    public string? Motivo { get; set; }
    public int? EmpleadoId { get; set; }
    public string? OperacionOrigen { get; set; }
    public long? OperacionOrigenId { get; set; }
    public FormatoPaquete? Formato { get; set; }
    public Insumo? Insumo { get; set; }
    public Almacenamiento? AlmacenamientoOrigen { get; set; }
    public Almacenamiento? AlmacenamientoDestino { get; set; }
    public Empleado? Empleado { get; set; }
}

/// <summary>Ajuste confirmado sobre una existencia (tabla ajuste_inventario). RF23.</summary>
public sealed class AjusteInventario
{
    public int AjusteId { get; set; }
    public long MovimientoId { get; set; }
    public decimal CantidadAnterior { get; set; }
    public decimal CantidadResultante { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public int EmpleadoId { get; set; }
    public DateTime FechaHora { get; set; }

    public MovimientoInventario Movimiento { get; set; } = null!;
}

/// <summary>Compra/pedido de insumos a un proveedor (tabla pedido_insumo). RF10.</summary>
public sealed class PedidoInsumo
{
    public int PedidoId { get; set; }
    public int ProveedorId { get; set; }
    public int EmpleadoId { get; set; }
    public DateOnly FechaPedido { get; set; }
    public string Estado { get; set; } = "pendiente";
    public DateOnly? FechaRecepcionEsperada { get; set; }
    public string? Observaciones { get; set; }

    public Proveedor Proveedor { get; set; } = null!;
    public List<DetallePedido> Detalles { get; set; } = new();
    public List<RecepcionPedido> Recepciones { get; set; } = new();
}

/// <summary>Linea de una compra de insumos (tabla detalle_pedido). RF10.</summary>
public sealed class DetallePedido
{
    public int PedidoId { get; set; }
    public int InsumoId { get; set; }
    public decimal CantidadSolicitada { get; set; }
    public decimal CostoUnitario { get; set; }

    public PedidoInsumo Pedido { get; set; } = null!;
    public Insumo Insumo { get; set; } = null!;
}

/// <summary>Recepcion total o parcial de una compra (tabla recepcion_pedido). RF11.</summary>
public sealed class RecepcionPedido
{
    public int RecepcionId { get; set; }
    public int PedidoId { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaRecepcion { get; set; }
    public string? Observaciones { get; set; }

    public PedidoInsumo Pedido { get; set; } = null!;
    public List<DetalleRecepcion> Detalles { get; set; } = new();
}

/// <summary>Linea recibida de una compra (tabla detalle_recepcion). RF11.</summary>
public sealed class DetalleRecepcion
{
    public int RecepcionId { get; set; }
    public int InsumoId { get; set; }
    public int AlmacenamientoId { get; set; }
    public decimal CantidadRecibida { get; set; }

    public RecepcionPedido Recepcion { get; set; } = null!;
    public Insumo Insumo { get; set; } = null!;
    public Almacenamiento Almacenamiento { get; set; } = null!;
}

/// <summary>Insumo y cantidad necesarios por unidad de producto (tabla receta_producto). RF12.</summary>
public sealed class RecetaProducto
{
    public int ProductoId { get; set; }
    public int InsumoId { get; set; }
    public decimal CantidadPorUnidad { get; set; }

    public Producto Producto { get; set; } = null!;
    public Insumo Insumo { get; set; } = null!;
}

/// <summary>Orden de produccion de un producto (tabla orden_produccion). RF13.</summary>
public sealed class OrdenProduccion
{
    public int OrdenId { get; set; }
    public int ProductoId { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFinalizacion { get; set; }
    public int CantidadPlanificada { get; set; }
    public string Estado { get; set; } = "planificada";
    public string? Observaciones { get; set; }

    public Producto Producto { get; set; } = null!;
    public List<ConsumoInsumo> Consumos { get; set; } = new();
    public List<Lote> Lotes { get; set; } = new();
}

/// <summary>Insumo previsto y consumido en una orden (tabla consumo_insumo). RF15/RF18.</summary>
public sealed class ConsumoInsumo
{
    public int OrdenId { get; set; }
    public int InsumoId { get; set; }
    public decimal CantidadPrevista { get; set; }
    public decimal? CantidadConsumida { get; set; }
    public decimal? CostoUnitario { get; set; }

    public OrdenProduccion Orden { get; set; } = null!;
    public Insumo Insumo { get; set; } = null!;
}

/// <summary>Perdida registrada en un lote (tabla perdida_produccion). RF16.</summary>
public sealed class PerdidaProduccion
{
    public int PerdidaId { get; set; }
    public int LoteId { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public int Cantidad { get; set; }

    public Lote Lote { get; set; } = null!;
}

/// <summary>Alerta administrativa (tabla alerta). RF14/RF21/RF22/RF24/RF25.</summary>
public sealed class Alerta
{
    public long AlertaId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string ReferenciaTabla { get; set; } = string.Empty;
    public long ReferenciaId { get; set; }
    public DateTime FechaGeneracion { get; set; }
    public string Estado { get; set; } = "activa";
    public int? EmpleadoAtiendeId { get; set; }
    public DateTime? FechaAtencion { get; set; }
    public string? Observacion { get; set; }
}

/// <summary>Comprobante (imagen) de un pago QR (tabla comprobante_pago). RF34.</summary>
public sealed class ComprobantePago
{
    public int ComprobantePagoId { get; set; }
    public int PagoId { get; set; }
    public string ImagenUrl { get; set; } = string.Empty;
    public DateTime FechaAdjunto { get; set; }
    public int? EmpleadoId { get; set; }
    public int? ClienteId { get; set; }

    public Pago Pago { get; set; } = null!;
}

/// <summary>Autorizacion de credito de un cliente (tabla credito_cliente). RF36.</summary>
public sealed class CreditoCliente
{
    public int CreditoId { get; set; }
    public int ClienteId { get; set; }
    public string Estado { get; set; } = "activo";
    public decimal? Limite { get; set; }
    public int? PlazoDias { get; set; }
    public string? Condiciones { get; set; }
    public int EmpleadoAutorizaId { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFin { get; set; }
}

/// <summary>Promocion aplicada a una venta (tabla venta_promocion). RF44.</summary>
public sealed class VentaPromocion
{
    public int VentaId { get; set; }
    public int PromocionId { get; set; }
    public decimal DescuentoAplicado { get; set; }
    public string? CondicionesAplicadas { get; set; }
    public Venta Venta { get; set; } = null!;
    public Promocion Promocion { get; set; } = null!;
}

/// <summary>Promocion comercial (tabla promocion). RF42/RF43.</summary>
public sealed class Promocion
{
    public int PromocionId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string TipoDescuento { get; set; } = string.Empty;
    public decimal ValorDescuento { get; set; }
    public string? Condiciones { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public bool Combinable { get; set; }
    public string Estado { get; set; } = "activa";

    public List<PromocionProducto> Productos { get; set; } = new();
}

/// <summary>Producto incluido en una promocion (tabla promocion_producto).</summary>
public sealed class PromocionProducto
{
    public int PromocionId { get; set; }
    public int ProductoId { get; set; }

    public Promocion Promocion { get; set; } = null!;
    public Producto Producto { get; set; } = null!;
}

/// <summary>Reembolso de un pago confirmado por pedido cancelado (tabla reembolso). RF37/RF38.</summary>
public sealed class Reembolso
{
    public int ReembolsoId { get; set; }
    public int PagoId { get; set; }
    public int PedidoClienteId { get; set; }
    public decimal Importe { get; set; }
    public string Medio { get; set; } = string.Empty;
    public string Estado { get; set; } = "pendiente";
    public DateTime Fecha { get; set; }
    public int EmpleadoId { get; set; }
}

/// <summary>Tipo de activo retornable, botellon o dispenser (tabla tipo_activo). RF105.</summary>
public sealed class TipoActivo
{
    public int TipoActivoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal ValorReposicion { get; set; }
    public string Estado { get; set; } = "activo";
}

/// <summary>Prestamo de activos retornables a un cliente (tabla prestamo_activo). RF39.</summary>
public sealed class PrestamoActivo
{
    public int PrestamoId { get; set; }
    public int ClienteId { get; set; }
    public int TipoActivoId { get; set; }
    public int Cantidad { get; set; }
    public DateOnly FechaEntrega { get; set; }
    public DateOnly? PlazoDevolucion { get; set; }
    public int? EntregaId { get; set; }
    public int EmpleadoId { get; set; }
    public string Estado { get; set; } = "vigente";

    public Cliente Cliente { get; set; } = null!;
    public TipoActivo TipoActivo { get; set; } = null!;
    public List<DevolucionActivo> Devoluciones { get; set; } = new();
    public List<CargoReposicion> Cargos { get; set; } = new();
}

/// <summary>Devolucion de activos prestados (tabla devolucion_activo). RF40.</summary>
public sealed class DevolucionActivo
{
    public int DevolucionId { get; set; }
    public int PrestamoId { get; set; }
    public int Cantidad { get; set; }
    public DateTime Fecha { get; set; }
    public string EstadoActivo { get; set; } = "bueno";
    public int EmpleadoId { get; set; }
    public int? EntregaId { get; set; }

    public PrestamoActivo Prestamo { get; set; } = null!;
}

/// <summary>Cargo por activos no devueltos (tabla cargo_reposicion). RF41.</summary>
public sealed class CargoReposicion
{
    public int CargoId { get; set; }
    public int PrestamoId { get; set; }
    public int Cantidad { get; set; }
    public decimal Importe { get; set; }
    public DateOnly Fecha { get; set; }
    public string Estado { get; set; } = "pendiente";
    public int EmpleadoConfirmaId { get; set; }

    public PrestamoActivo Prestamo { get; set; } = null!;
    public List<PagoCargo> Pagos { get; set; } = new();
}

/// <summary>Cobro de un cargo de reposicion (tabla pago_cargo). RF41.</summary>
public sealed class PagoCargo
{
    public int PagoCargoId { get; set; }
    public int CargoId { get; set; }
    public decimal Importe { get; set; }
    public DateTime Fecha { get; set; }
    public string Medio { get; set; } = string.Empty;
    public int EmpleadoId { get; set; }

    public CargoReposicion Cargo { get; set; } = null!;
}

/// <summary>Direccion de entrega guardada de un cliente (tabla direccion_cliente). RF29.</summary>
public sealed class DireccionCliente
{
    public int DireccionId { get; set; }
    public int ClienteId { get; set; }
    public string? Alias { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string? Referencias { get; set; }
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public string ContactoRecepcion { get; set; } = string.Empty;
    public string TelefonoRecepcion { get; set; } = string.Empty;
    public int? ZonaId { get; set; }
    public string Estado { get; set; } = "activa";

    public Cliente Cliente { get; set; } = null!;
}

