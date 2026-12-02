using BajoCero.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Data;

/// <summary>
/// Contexto EF Core mapeado explicitamente al esquema "BajoCero" existente en PostgreSQL.
/// No se usan migraciones: la base de datos ya existe (ver BajoCeroBackend/db/01_schema.sql).
/// </summary>
public sealed class BajoCeroDbContext(DbContextOptions<BajoCeroDbContext> options) : DbContext(options)
{
    public DbSet<CuentaEmpleado> CuentasEmpleado => Set<CuentaEmpleado>();
    public DbSet<CuentaCliente> CuentasCliente => Set<CuentaCliente>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<AsignacionRol> AsignacionesRol => Set<AsignacionRol>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<FormatoPaquete> FormatosPaquete => Set<FormatoPaquete>();
    public DbSet<Factura> Facturas => Set<Factura>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<PedidoCliente> PedidosCliente => Set<PedidoCliente>();
    public DbSet<DetallePedidoCliente> DetallesPedidoCliente => Set<DetallePedidoCliente>();
    public DbSet<HistorialEstadoPedido> HistorialEstadosPedido => Set<HistorialEstadoPedido>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<TelefonoProveedor> TelefonosProveedor => Set<TelefonoProveedor>();
    public DbSet<Almacenamiento> Almacenamientos => Set<Almacenamiento>();
    public DbSet<Insumo> Insumos => Set<Insumo>();
    public DbSet<InsumoAlmacenamiento> InsumosAlmacenamiento => Set<InsumoAlmacenamiento>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<StockLote> StocksLote => Set<StockLote>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<AjusteInventario> AjustesInventario => Set<AjusteInventario>();
    public DbSet<PedidoInsumo> PedidosInsumo => Set<PedidoInsumo>();
    public DbSet<DetallePedido> DetallesPedido => Set<DetallePedido>();
    public DbSet<RecepcionPedido> RecepcionesPedido => Set<RecepcionPedido>();
    public DbSet<DetalleRecepcion> DetallesRecepcion => Set<DetalleRecepcion>();
    public DbSet<RecetaProducto> Recetas => Set<RecetaProducto>();
    public DbSet<OrdenProduccion> OrdenesProduccion => Set<OrdenProduccion>();
    public DbSet<ConsumoInsumo> ConsumosInsumo => Set<ConsumoInsumo>();
    public DbSet<PerdidaProduccion> PerdidasProduccion => Set<PerdidaProduccion>();
    public DbSet<Alerta> Alertas => Set<Alerta>();
    public DbSet<ComprobantePago> ComprobantesPago => Set<ComprobantePago>();
    public DbSet<CreditoCliente> CreditosCliente => Set<CreditoCliente>();
    public DbSet<VentaPromocion> VentasPromocion => Set<VentaPromocion>();
    public DbSet<Promocion> Promociones => Set<Promocion>();
    public DbSet<PromocionProducto> PromocionesProducto => Set<PromocionProducto>();
    public DbSet<Reembolso> Reembolsos => Set<Reembolso>();
    public DbSet<TipoActivo> TiposActivo => Set<TipoActivo>();
    public DbSet<PrestamoActivo> PrestamosActivo => Set<PrestamoActivo>();
    public DbSet<DevolucionActivo> DevolucionesActivo => Set<DevolucionActivo>();
    public DbSet<CargoReposicion> CargosReposicion => Set<CargoReposicion>();
    public DbSet<PagoCargo> PagosCargo => Set<PagoCargo>();
    public DbSet<DireccionCliente> DireccionesCliente => Set<DireccionCliente>();
    public DbSet<ZonaCobertura> ZonasCobertura => Set<ZonaCobertura>();
    public DbSet<TarifaEnvio> TarifasEnvio => Set<TarifaEnvio>();
    public DbSet<Vehiculo> Vehiculos => Set<Vehiculo>();
    public DbSet<Repartidor> Repartidores => Set<Repartidor>();
    public DbSet<AsignacionVehiculo> AsignacionesVehiculo => Set<AsignacionVehiculo>();
    public DbSet<Recorrido> Recorridos => Set<Recorrido>();
    public DbSet<Entrega> Entregas => Set<Entrega>();
    public DbSet<HistorialEstadoEntrega> HistorialEstadosEntrega => Set<HistorialEstadoEntrega>();
    public DbSet<IntentoEntrega> IntentosEntrega => Set<IntentoEntrega>();
    public DbSet<ResolucionEntregaFallida> ResolucionesEntregaFallida => Set<ResolucionEntregaFallida>();
    public DbSet<ReservaStock> ReservasStock => Set<ReservaStock>();
    public DbSet<CargaRecorrido> CargasRecorrido => Set<CargaRecorrido>();
    public DbSet<NotificacionCliente> NotificacionesCliente => Set<NotificacionCliente>();
    public DbSet<EnvioComprobante> EnviosComprobante => Set<EnvioComprobante>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasDefaultSchema("BajoCero");
        base.OnModelCreating(modelo);

        ConfigurarSeguridad(modelo);
        ConfigurarPersonas(modelo);
        ConfigurarVentas(modelo);
        ConfigurarPedidos(modelo);
        ConfigurarCatalogo(modelo);
        ConfigurarCompras(modelo);
        ConfigurarProduccion(modelo);
        ConfigurarVentasComerciales(modelo);
        ConfigurarActivos(modelo);
        ConfigurarWebYReparto(modelo);
    }

    private static void ConfigurarWebYReparto(ModelBuilder modelo)
    {
        modelo.Entity<ZonaCobertura>(e =>
        {
            e.ToTable("zona_cobertura"); e.HasKey(x => x.ZonaId);
            e.Property(x => x.ZonaId).HasColumnName("zona_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.Property(x => x.Limites).HasColumnName("limites").IsRequired();
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
        });
        modelo.Entity<TarifaEnvio>(e =>
        {
            e.ToTable("tarifa_envio"); e.HasKey(x => x.TarifaId);
            e.Property(x => x.TarifaId).HasColumnName("tarifa_id");
            e.Property(x => x.ZonaId).HasColumnName("zona_id");
            e.Property(x => x.Costo).HasColumnName("costo").HasPrecision(10, 2);
            e.Property(x => x.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaFin).HasColumnName("fecha_fin");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
        });
        modelo.Entity<Vehiculo>(e =>
        {
            e.ToTable("vehiculo"); e.HasKey(x => x.VehiculoId);
            e.Property(x => x.VehiculoId).HasColumnName("vehiculo_id");
            e.Property(x => x.Placa).HasColumnName("placa").HasMaxLength(15).IsRequired();
            e.Property(x => x.Marca).HasColumnName("marca").HasMaxLength(50).IsRequired();
            e.Property(x => x.Modelo).HasColumnName("modelo").HasMaxLength(50).IsRequired();
            e.Property(x => x.CapacidadCarga).HasColumnName("capacidad_carga").HasPrecision(10, 2);
            e.Property(x => x.EstadoOperativo).HasColumnName("estado_operativo").HasMaxLength(15).IsRequired();
            e.Property(x => x.VencimientoSoat).HasColumnName("vencimiento_soat");
            e.HasIndex(x => x.Placa).IsUnique();
        });
        modelo.Entity<Repartidor>(e =>
        {
            e.ToTable("repartidor"); e.HasKey(x => x.RepartidorId);
            e.Property(x => x.RepartidorId).HasColumnName("repartidor_id");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.Licencia).HasColumnName("licencia").HasMaxLength(30);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.EmpleadoId).IsUnique();
            e.HasOne(x => x.Empleado).WithMany().HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelo.Entity<AsignacionVehiculo>(e =>
        {
            e.ToTable("asignacion_vehiculo"); e.HasKey(x => x.AsignacionId);
            e.Property(x => x.AsignacionId).HasColumnName("asignacion_id");
            e.Property(x => x.VehiculoId).HasColumnName("vehiculo_id");
            e.Property(x => x.RepartidorId).HasColumnName("repartidor_id");
            e.Property(x => x.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaFin).HasColumnName("fecha_fin");
            e.HasOne(x => x.Vehiculo).WithMany().HasForeignKey(x => x.VehiculoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Repartidor).WithMany().HasForeignKey(x => x.RepartidorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelo.Entity<Recorrido>(e =>
        {
            e.ToTable("recorrido"); e.HasKey(x => x.RecorridoId);
            e.Property(x => x.RecorridoId).HasColumnName("recorrido_id");
            e.Property(x => x.AsignacionId).HasColumnName("asignacion_id");
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.PuntoSalida).HasColumnName("punto_salida").HasMaxLength(255).IsRequired();
            e.Property(x => x.DistanciaEstimada).HasColumnName("distancia_estimada").HasPrecision(10, 2);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(12).IsRequired();
            e.Property(x => x.FechaCierre).HasColumnName("fecha_cierre");
            e.Property(x => x.EmpleadoCierreId).HasColumnName("empleado_cierre_id");
            e.HasOne(x => x.Asignacion).WithMany().HasForeignKey(x => x.AsignacionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelo.Entity<Entrega>(e =>
        {
            e.ToTable("entrega"); e.HasKey(x => x.EntregaId);
            e.Property(x => x.EntregaId).HasColumnName("entrega_id");
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.RecorridoId).HasColumnName("recorrido_id");
            e.Property(x => x.OrdenParada).HasColumnName("orden_parada");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(15).IsRequired();
            e.Property(x => x.FechaHoraEstado).HasColumnName("fecha_hora_estado");
            e.Property(x => x.Incidencias).HasColumnName("incidencias");
            e.HasIndex(x => x.PedidoClienteId).IsUnique();
        });
        modelo.Entity<HistorialEstadoEntrega>(e =>
        {
            e.ToTable("historial_estado_entrega"); e.HasKey(x => x.HistorialEntregaId);
            e.Property(x => x.HistorialEntregaId).HasColumnName("historial_entrega_id");
            e.Property(x => x.EntregaId).HasColumnName("entrega_id");
            e.Property(x => x.EstadoAnterior).HasColumnName("estado_anterior").HasMaxLength(15);
            e.Property(x => x.EstadoNuevo).HasColumnName("estado_nuevo").HasMaxLength(15).IsRequired();
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.Observacion).HasColumnName("observacion");
        });
        modelo.Entity<IntentoEntrega>(e =>
        {
            e.ToTable("intento_entrega"); e.HasKey(x => new { x.EntregaId, x.NumeroIntento });
            e.Property(x => x.EntregaId).HasColumnName("entrega_id");
            e.Property(x => x.NumeroIntento).HasColumnName("numero_intento");
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.Resultado).HasColumnName("resultado").HasMaxLength(10).IsRequired();
            e.Property(x => x.MotivoFallo).HasColumnName("motivo_fallo");
            e.Property(x => x.RepartidorId).HasColumnName("repartidor_id");
        });
        modelo.Entity<ResolucionEntregaFallida>(e =>
        {
            e.ToTable("resolucion_entrega_fallida"); e.HasKey(x => x.ResolucionId);
            e.Property(x => x.ResolucionId).HasColumnName("resolucion_id");
            e.Property(x => x.EntregaId).HasColumnName("entrega_id");
            e.Property(x => x.NumeroIntento).HasColumnName("numero_intento");
            e.Property(x => x.Decision).HasColumnName("decision").HasMaxLength(12).IsRequired();
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        });
        modelo.Entity<ReservaStock>(e =>
        {
            e.ToTable("reserva_stock"); e.HasKey(x => new { x.PedidoClienteId, x.LoteId, x.FormatoId, x.AlmacenamientoId });
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.AlmacenamientoId).HasColumnName("almacenamiento_id");
            e.Property(x => x.CantidadPaquetes).HasColumnName("cantidad_paquetes");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(12).IsRequired();
            e.Property(x => x.FechaReserva).HasColumnName("fecha_reserva");
        });
        modelo.Entity<CargaRecorrido>(e =>
        {
            e.ToTable("carga_recorrido"); e.HasKey(x => new { x.RecorridoId, x.LoteId, x.FormatoId });
            e.Property(x => x.RecorridoId).HasColumnName("recorrido_id");
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.CantidadCargada).HasColumnName("cantidad_cargada");
            e.Property(x => x.CantidadEntregada).HasColumnName("cantidad_entregada");
            e.Property(x => x.CantidadRetornada).HasColumnName("cantidad_retornada");
            e.Property(x => x.CantidadPerdida).HasColumnName("cantidad_perdida");
            e.Property(x => x.Justificacion).HasColumnName("justificacion");
        });
        modelo.Entity<NotificacionCliente>(e =>
        {
            e.ToTable("notificacion_cliente"); e.HasKey(x => x.NotificacionId);
            e.Property(x => x.NotificacionId).HasColumnName("notificacion_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(30).IsRequired();
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.Resultado).HasColumnName("resultado").HasMaxLength(10).IsRequired();
            e.Property(x => x.Intentos).HasColumnName("intentos");
        });
        modelo.Entity<EnvioComprobante>(e =>
        {
            e.ToTable("envio_comprobante"); e.HasKey(x => x.EnvioId);
            e.Property(x => x.EnvioId).HasColumnName("envio_id");
            e.Property(x => x.ComprobanteId).HasColumnName("comprobante_id");
            e.Property(x => x.Canal).HasColumnName("canal").HasMaxLength(10).IsRequired();
            e.Property(x => x.Destino).HasColumnName("destino").HasMaxLength(120).IsRequired();
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.Resultado).HasColumnName("resultado").HasMaxLength(10).IsRequired();
            e.Property(x => x.Intentos).HasColumnName("intentos");
        });
    }

    private static void ConfigurarSeguridad(ModelBuilder modelo)
    {
        modelo.Entity<CuentaEmpleado>(e =>
        {
            e.ToTable("cuenta_empleado");
            e.HasKey(x => x.CuentaEmpleadoId);
            e.Property(x => x.CuentaEmpleadoId).HasColumnName("cuenta_empleado_id");
            e.Property(x => x.NombreUsuario).HasColumnName("nombre_usuario").HasMaxLength(60).IsRequired();
            e.Property(x => x.ContrasenaHash).HasColumnName("contrasena_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(15).IsRequired();
            e.Property(x => x.FechaCreacion).HasColumnName("fecha_creacion");
            e.Property(x => x.UltimoAcceso).HasColumnName("ultimo_acceso");
            e.Property(x => x.PerfilFotoUrl).HasColumnName("perfil_foto_url").HasMaxLength(255);
            e.HasIndex(x => x.NombreUsuario).IsUnique();
        });

        modelo.Entity<CuentaCliente>(e =>
        {
            e.ToTable("cuenta_cliente");
            e.HasKey(x => x.CuentaClienteId);
            e.Property(x => x.CuentaClienteId).HasColumnName("cuenta_cliente_id");
            e.Property(x => x.NombreUsuario).HasColumnName("nombre_usuario").HasMaxLength(60).IsRequired();
            e.Property(x => x.ContrasenaHash).HasColumnName("contrasena_hash").HasMaxLength(255);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            e.Property(x => x.VerificadoCorreo).HasColumnName("verificado_correo");
            e.Property(x => x.FechaCreacion).HasColumnName("fecha_creacion");
            e.Property(x => x.UltimoAcceso).HasColumnName("ultimo_acceso");
            e.Property(x => x.PerfilFotoUrl).HasColumnName("perfil_foto_url").HasMaxLength(255);
            e.HasIndex(x => x.NombreUsuario).IsUnique();
        });

        modelo.Entity<Rol>(e =>
        {
            e.ToTable("rol");
            e.HasKey(x => x.RolId);
            e.Property(x => x.RolId).HasColumnName("rol_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(60).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        modelo.Entity<Permiso>(e =>
        {
            e.ToTable("permiso");
            e.HasKey(x => x.PermisoId);
            e.Property(x => x.PermisoId).HasColumnName("permiso_id");
            e.Property(x => x.Codigo).HasColumnName("codigo").HasMaxLength(80).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelo.Entity<RolPermiso>(e =>
        {
            e.ToTable("rol_permiso");
            e.HasKey(x => new { x.RolId, x.PermisoId });
            e.Property(x => x.RolId).HasColumnName("rol_id");
            e.Property(x => x.PermisoId).HasColumnName("permiso_id");
            e.HasOne(x => x.Rol).WithMany(x => x.Permisos).HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Permiso).WithMany(x => x.Roles).HasForeignKey(x => x.PermisoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<AsignacionRol>(e =>
        {
            e.ToTable("asignacion_rol");
            e.HasKey(x => new { x.EmpleadoId, x.RolId, x.FechaInicio });
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.RolId).HasColumnName("rol_id");
            e.Property(x => x.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaFin).HasColumnName("fecha_fin");
            e.Property(x => x.AsignadoPorId).HasColumnName("asignado_por_id");
            e.HasOne(x => x.Empleado).WithMany(x => x.Asignaciones).HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Rol).WithMany(x => x.Asignaciones).HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Auditoria>(e =>
        {
            e.ToTable("auditoria");
            e.HasKey(x => x.AuditoriaId);
            e.Property(x => x.AuditoriaId).HasColumnName("auditoria_id");
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.Entidad).HasColumnName("entidad").HasMaxLength(50).IsRequired();
            e.Property(x => x.RegistroId).HasColumnName("registro_id").HasMaxLength(50).IsRequired();
            e.Property(x => x.Operacion).HasColumnName("operacion").HasMaxLength(10).IsRequired();
            e.Property(x => x.ValorAnterior).HasColumnName("valor_anterior").HasColumnType("jsonb");
            e.Property(x => x.ValorNuevo).HasColumnName("valor_nuevo").HasColumnType("jsonb");
        });
    }

    private static void ConfigurarPersonas(ModelBuilder modelo)
    {
        modelo.Entity<Empleado>(e =>
        {
            e.ToTable("empleado");
            e.HasKey(x => x.EmpleadoId);
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.CuentaEmpleadoId).HasColumnName("cuenta_empleado_id");
            e.Property(x => x.Nombres).HasColumnName("nombres").HasMaxLength(100).IsRequired();
            e.Property(x => x.Apellidos).HasColumnName("apellidos").HasMaxLength(100).IsRequired();
            e.Property(x => x.Ci).HasColumnName("ci").HasMaxLength(30).IsRequired();
            e.Property(x => x.Telefono).HasColumnName("telefono").HasMaxLength(30);
            e.Property(x => x.Correo).HasColumnName("correo").HasMaxLength(120);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.Property(x => x.IngresoFecha).HasColumnName("ingreso_fecha");
            e.Property(x => x.PerfilFotoUrl).HasColumnName("perfil_foto_url").HasMaxLength(255);
            e.HasIndex(x => x.Ci).IsUnique();
            e.HasIndex(x => x.CuentaEmpleadoId).IsUnique();
            e.HasOne(x => x.Cuenta).WithOne().HasForeignKey<Empleado>(x => x.CuentaEmpleadoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Cliente>(e =>
        {
            e.ToTable("cliente");
            e.HasKey(x => x.ClienteId);
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.CuentaClienteId).HasColumnName("cuenta_cliente_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(12).IsRequired();
            e.Property(x => x.RazonSocial).HasColumnName("razon_social").HasMaxLength(150).IsRequired();
            e.Property(x => x.Ci).HasColumnName("ci").HasMaxLength(30);
            e.Property(x => x.Nit).HasColumnName("nit").HasMaxLength(30);
            e.Property(x => x.Telefono).HasColumnName("telefono").HasMaxLength(30);
            e.Property(x => x.Correo).HasColumnName("correo").HasMaxLength(120);
            e.Property(x => x.PreferidoCanal).HasColumnName("preferido_canal").HasMaxLength(10).IsRequired();
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.Property(x => x.FechaRegistro).HasColumnName("fecha_registro");
            e.HasIndex(x => x.Ci).IsUnique();
            e.HasIndex(x => x.Nit).IsUnique();
            e.HasIndex(x => x.CuentaClienteId).IsUnique();
            e.HasOne(x => x.Cuenta).WithOne().HasForeignKey<Cliente>(x => x.CuentaClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Ventas).WithOne(x => x.Cliente).HasForeignKey(x => x.ClienteId);
            e.HasMany(x => x.Pedidos).WithOne(x => x.Cliente).HasForeignKey(x => x.ClienteId);
        });
    }

    private static void ConfigurarVentas(ModelBuilder modelo)
    {
        modelo.Entity<Venta>(e =>
        {
            e.ToTable("venta");
            e.HasKey(x => x.VentaId);
            e.Property(x => x.VentaId).HasColumnName("venta_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(10).IsRequired();
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.Subtotal).HasColumnName("subtotal").HasPrecision(12, 2);
            e.Property(x => x.DescuentoTotal).HasColumnName("descuento_total").HasPrecision(12, 2);
            e.Property(x => x.CostoEnvio).HasColumnName("costo_envio").HasPrecision(10, 2);
            e.Property(x => x.Total).HasColumnName("total").HasPrecision(12, 2);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(12).IsRequired();
            e.Property(x => x.EstadoPago).HasColumnName("estado_pago").HasMaxLength(10).IsRequired();
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.FechaVencimientoPago).HasColumnName("fecha_vencimiento_pago");
            e.HasOne(x => x.Factura).WithOne(x => x.Venta).HasForeignKey<Factura>(x => x.VentaId);
            e.HasOne(x => x.Pedido).WithOne(x => x.Venta).HasForeignKey<Venta>(x => x.PedidoClienteId);
            e.HasMany(x => x.Detalles).WithOne(x => x.Venta).HasForeignKey(x => x.VentaId);
            e.HasMany(x => x.Pagos).WithOne(x => x.Venta).HasForeignKey(x => x.VentaId);
        });

        modelo.Entity<DetalleVenta>(e =>
        {
            e.ToTable("detalle_venta");
            e.HasKey(x => new { x.VentaId, x.LoteId, x.FormatoId });
            e.Property(x => x.VentaId).HasColumnName("venta_id");
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.CantidadPaquetes).HasColumnName("cantidad_paquetes");
            e.Property(x => x.UnidadesEquivalentes).HasColumnName("unidades_equivalentes");
            e.Property(x => x.PrecioUnitarioCobrado).HasColumnName("precio_unitario_cobrado").HasPrecision(10, 2);
            e.Property(x => x.DescuentoLinea).HasColumnName("descuento_linea").HasPrecision(10, 2);
            e.HasOne(x => x.Formato).WithMany().HasForeignKey(x => x.FormatoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Producto>(e =>
        {
            e.ToTable("producto");
            e.HasKey(x => x.ProductoId);
            e.Property(x => x.ProductoId).HasColumnName("producto_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.Property(x => x.Categoria).HasColumnName("categoria").HasMaxLength(50).IsRequired();
            e.Property(x => x.Presentacion).HasColumnName("presentacion").HasMaxLength(50).IsRequired();
            e.Property(x => x.UnidadVenta).HasColumnName("unidad_venta").HasMaxLength(30).IsRequired();
            e.Property(x => x.PesoUnitario).HasColumnName("peso_unitario").HasPrecision(10, 3);
            e.Property(x => x.Precio).HasColumnName("precio").HasPrecision(10, 2);
            e.Property(x => x.ImagenUrl).HasColumnName("imagen_url").HasMaxLength(255);
            e.Property(x => x.NivelMinimo).HasColumnName("nivel_minimo");
            e.Property(x => x.SujetoVencimiento).HasColumnName("sujeto_vencimiento");
            e.Property(x => x.PlazoAlertaVencimiento).HasColumnName("plazo_alerta_vencimiento");
            e.Property(x => x.EsRetornable).HasColumnName("es_retornable");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
        });

        modelo.Entity<FormatoPaquete>(e =>
        {
            e.ToTable("formato_paquete");
            e.HasKey(x => x.FormatoId);
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.ProductoId).HasColumnName("producto_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(50).IsRequired();
            e.Property(x => x.UnidadesPorPaquete).HasColumnName("unidades_por_paquete");
            e.Property(x => x.PesoPaquete).HasColumnName("peso_paquete").HasPrecision(10, 3);
            e.Property(x => x.PrecioPaquete).HasColumnName("precio_paquete").HasPrecision(10, 2);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.HasOne(x => x.Producto).WithMany(x => x.Formatos).HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Factura>(e =>
        {
            e.ToTable("factura");
            e.HasKey(x => x.ComprobanteId);
            e.Property(x => x.ComprobanteId).HasColumnName("comprobante_id");
            e.Property(x => x.VentaId).HasColumnName("venta_id");
            e.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(30).IsRequired();
            e.Property(x => x.FechaEmision).HasColumnName("fecha_emision");
            e.Property(x => x.Total).HasColumnName("total").HasPrecision(12, 2);
            e.Property(x => x.EstadoPago).HasColumnName("estado_pago").HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.VentaId).IsUnique();
            e.HasIndex(x => x.Numero).IsUnique();
        });

        modelo.Entity<Pago>(e =>
        {
            e.ToTable("pago");
            e.HasKey(x => x.PagoId);
            e.Property(x => x.PagoId).HasColumnName("pago_id");
            e.Property(x => x.VentaId).HasColumnName("venta_id");
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.Importe).HasColumnName("importe").HasPrecision(12, 2);
            e.Property(x => x.Medio).HasColumnName("medio").HasMaxLength(10).IsRequired();
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.MotivoRechazo).HasColumnName("motivo_rechazo");
            e.Property(x => x.EmpleadoRevisorId).HasColumnName("empleado_revisor_id");
            e.Property(x => x.FechaRevision).HasColumnName("fecha_revision");
        });
    }

    private static void ConfigurarPedidos(ModelBuilder modelo)
    {
        modelo.Entity<PedidoCliente>(e =>
        {
            e.ToTable("pedido_cliente");
            e.HasKey(x => x.PedidoClienteId);
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.FechaPedido).HasColumnName("fecha_pedido");
            e.Property(x => x.Modalidad).HasColumnName("modalidad").HasMaxLength(10).IsRequired();
            e.Property(x => x.DireccionId).HasColumnName("direccion_id");
            e.Property(x => x.DestinoDireccion).HasColumnName("destino_direccion");
            e.Property(x => x.DestinoLatitud).HasColumnName("destino_latitud").HasPrecision(10, 7);
            e.Property(x => x.DestinoLongitud).HasColumnName("destino_longitud").HasPrecision(10, 7);
            e.Property(x => x.TarifaId).HasColumnName("tarifa_id");
            e.Property(x => x.CostoEnvio).HasColumnName("costo_envio").HasPrecision(10, 2);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            e.Property(x => x.MotivoCancelacion).HasColumnName("motivo_cancelacion");
            e.Property(x => x.EmpleadoCancelaId).HasColumnName("empleado_cancela_id");
            e.Property(x => x.FechaCancelacion).HasColumnName("fecha_cancelacion");
            e.Property(x => x.Observaciones).HasColumnName("observaciones");
            e.HasMany(x => x.Detalles).WithOne(x => x.Pedido).HasForeignKey(x => x.PedidoClienteId);
            e.HasMany(x => x.HistorialEstados).WithOne(x => x.Pedido).HasForeignKey(x => x.PedidoClienteId);
        });

        modelo.Entity<DetallePedidoCliente>(e =>
        {
            e.ToTable("detalle_pedido_cliente");
            e.HasKey(x => new { x.PedidoClienteId, x.FormatoId });
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.CantidadPaquetes).HasColumnName("cantidad_paquetes");
            e.Property(x => x.UnidadesEquivalentes).HasColumnName("unidades_equivalentes");
            e.Property(x => x.PrecioUnitarioPactado).HasColumnName("precio_unitario_pactado").HasPrecision(10, 2);
            e.HasOne(x => x.Formato).WithMany().HasForeignKey(x => x.FormatoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<HistorialEstadoPedido>(e =>
        {
            e.ToTable("historial_estado_pedido");
            e.HasKey(x => x.HistorialId);
            e.Property(x => x.HistorialId).HasColumnName("historial_id");
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.EstadoAnterior).HasColumnName("estado_anterior").HasMaxLength(20);
            e.Property(x => x.EstadoNuevo).HasColumnName("estado_nuevo").HasMaxLength(20).IsRequired();
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
        });
    }

    private static void ConfigurarCatalogo(ModelBuilder modelo)
    {
        modelo.Entity<Proveedor>(e =>
        {
            e.ToTable("proveedor");
            e.HasKey(x => x.ProveedorId);
            e.Property(x => x.ProveedorId).HasColumnName("proveedor_id");
            e.Property(x => x.RazonSocial).HasColumnName("razon_social").HasMaxLength(150).IsRequired();
            e.Property(x => x.Nit).HasColumnName("nit").HasMaxLength(30).IsRequired();
            e.Property(x => x.Direccion).HasColumnName("direccion").HasMaxLength(255);
            e.Property(x => x.NombreContacto).HasColumnName("nombre_contacto").HasMaxLength(100);
            e.Property(x => x.Correo).HasColumnName("correo").HasMaxLength(120);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.Property(x => x.FechaRegistro).HasColumnName("fecha_registro");
            e.HasIndex(x => x.Nit).IsUnique();
            e.HasMany(x => x.Telefonos).WithOne(x => x.Proveedor).HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<TelefonoProveedor>(e =>
        {
            e.ToTable("telefono_proveedor");
            e.HasKey(x => new { x.ProveedorId, x.Telefono });
            e.Property(x => x.ProveedorId).HasColumnName("proveedor_id");
            e.Property(x => x.Telefono).HasColumnName("telefono").HasMaxLength(30);
        });

        modelo.Entity<Almacenamiento>(e =>
        {
            e.ToTable("almacenamiento");
            e.HasKey(x => x.AlmacenamientoId);
            e.Property(x => x.AlmacenamientoId).HasColumnName("almacenamiento_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.Property(x => x.DireccionReferencia).HasColumnName("direccion_referencia").HasMaxLength(255);
            e.Property(x => x.Capacidad).HasColumnName("capacidad").HasPrecision(12, 2);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
        });

        modelo.Entity<Insumo>(e =>
        {
            e.ToTable("insumo");
            e.HasKey(x => x.InsumoId);
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.Property(x => x.ImagenUrl).HasColumnName("imagen_url").HasMaxLength(255);
            e.Property(x => x.UnidadMedida).HasColumnName("unidad_medida").HasMaxLength(20).IsRequired();
            e.Property(x => x.NivelMinimo).HasColumnName("nivel_minimo").HasPrecision(12, 4);
            e.Property(x => x.CostoPromedio).HasColumnName("costo_promedio").HasPrecision(12, 4);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.HasMany(x => x.Existencias).WithOne(x => x.Insumo).HasForeignKey(x => x.InsumoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<InsumoAlmacenamiento>(e =>
        {
            e.ToTable("insumo_almacenamiento");
            e.HasKey(x => new { x.InsumoId, x.AlmacenamientoId });
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.AlmacenamientoId).HasColumnName("almacenamiento_id");
            e.Property(x => x.CantidadActual).HasColumnName("cantidad_actual").HasPrecision(12, 4);
            e.Property(x => x.FechaUltimaActualizacion).HasColumnName("fecha_ultima_actualizacion");
            e.HasOne(x => x.Almacenamiento).WithMany(x => x.ExistenciasInsumo).HasForeignKey(x => x.AlmacenamientoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Lote>(e =>
        {
            e.ToTable("lote");
            e.HasKey(x => x.LoteId);
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.OrdenId).HasColumnName("orden_id");
            e.Property(x => x.CodigoLote).HasColumnName("codigo_lote").HasMaxLength(30).IsRequired();
            e.Property(x => x.FechaElaboracion).HasColumnName("fecha_elaboracion");
            e.Property(x => x.FechaVencimiento).HasColumnName("fecha_vencimiento");
            e.Property(x => x.CantidadAprobada).HasColumnName("cantidad_aprobada");
            e.Property(x => x.CantidadRechazada).HasColumnName("cantidad_rechazada");
            e.Property(x => x.CostoUnitario).HasColumnName("costo_unitario").HasPrecision(12, 4);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(15).IsRequired();
            e.HasIndex(x => x.CodigoLote).IsUnique();
            e.HasMany(x => x.Existencias).WithOne(x => x.Lote).HasForeignKey(x => x.LoteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<StockLote>(e =>
        {
            e.ToTable("stock_lote");
            e.HasKey(x => new { x.LoteId, x.FormatoId, x.AlmacenamientoId });
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.AlmacenamientoId).HasColumnName("almacenamiento_id");
            e.Property(x => x.CantidadFisica).HasColumnName("cantidad_fisica");
            e.Property(x => x.CantidadReservada).HasColumnName("cantidad_reservada");
            e.Property(x => x.CantidadNoApta).HasColumnName("cantidad_no_apta");
            e.Property(x => x.FechaUltimaActualizacion).HasColumnName("fecha_ultima_actualizacion");
            e.HasOne(x => x.Formato).WithMany().HasForeignKey(x => x.FormatoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Almacenamiento).WithMany().HasForeignKey(x => x.AlmacenamientoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<MovimientoInventario>(e =>
        {
            e.ToTable("movimiento_inventario");
            e.HasKey(x => x.MovimientoId);
            e.Property(x => x.MovimientoId).HasColumnName("movimiento_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(15).IsRequired();
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.FormatoId).HasColumnName("formato_id");
            e.Property(x => x.AlmacenamientoOrigenId).HasColumnName("almacenamiento_origen_id");
            e.Property(x => x.AlmacenamientoDestinoId).HasColumnName("almacenamiento_destino_id");
            e.Property(x => x.Cantidad).HasColumnName("cantidad").HasPrecision(12, 4);
            e.Property(x => x.Motivo).HasColumnName("motivo");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.OperacionOrigen).HasColumnName("operacion_origen").HasMaxLength(40);
            e.Property(x => x.OperacionOrigenId).HasColumnName("operacion_origen_id");
            e.HasOne(x => x.Formato).WithMany().HasForeignKey(x => x.FormatoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Insumo).WithMany().HasForeignKey(x => x.InsumoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AlmacenamientoOrigen).WithMany().HasForeignKey(x => x.AlmacenamientoOrigenId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AlmacenamientoDestino).WithMany().HasForeignKey(x => x.AlmacenamientoDestinoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Empleado).WithMany().HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<AjusteInventario>(e =>
        {
            e.ToTable("ajuste_inventario");
            e.HasKey(x => x.AjusteId);
            e.Property(x => x.AjusteId).HasColumnName("ajuste_id");
            e.Property(x => x.MovimientoId).HasColumnName("movimiento_id");
            e.Property(x => x.CantidadAnterior).HasColumnName("cantidad_anterior").HasPrecision(12, 4);
            e.Property(x => x.CantidadResultante).HasColumnName("cantidad_resultante").HasPrecision(12, 4);
            e.Property(x => x.Motivo).HasColumnName("motivo").IsRequired();
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora");
            e.HasIndex(x => x.MovimientoId).IsUnique();
            e.HasOne(x => x.Movimiento).WithMany().HasForeignKey(x => x.MovimientoId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarCompras(ModelBuilder modelo)
    {
        modelo.Entity<PedidoInsumo>(e =>
        {
            e.ToTable("pedido_insumo");
            e.HasKey(x => x.PedidoId);
            e.Property(x => x.PedidoId).HasColumnName("pedido_id");
            e.Property(x => x.ProveedorId).HasColumnName("proveedor_id");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.FechaPedido).HasColumnName("fecha_pedido");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            e.Property(x => x.FechaRecepcionEsperada).HasColumnName("fecha_recepcion_esperada");
            e.Property(x => x.Observaciones).HasColumnName("observaciones");
            e.HasOne(x => x.Proveedor).WithMany().HasForeignKey(x => x.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Detalles).WithOne(x => x.Pedido).HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Recepciones).WithOne(x => x.Pedido).HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<DetallePedido>(e =>
        {
            e.ToTable("detalle_pedido");
            e.HasKey(x => new { x.PedidoId, x.InsumoId });
            e.Property(x => x.PedidoId).HasColumnName("pedido_id");
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.CantidadSolicitada).HasColumnName("cantidad_solicitada").HasPrecision(12, 4);
            e.Property(x => x.CostoUnitario).HasColumnName("costo_unitario").HasPrecision(12, 4);
            e.HasOne(x => x.Insumo).WithMany().HasForeignKey(x => x.InsumoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<RecepcionPedido>(e =>
        {
            e.ToTable("recepcion_pedido");
            e.HasKey(x => x.RecepcionId);
            e.Property(x => x.RecepcionId).HasColumnName("recepcion_id");
            e.Property(x => x.PedidoId).HasColumnName("pedido_id");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.FechaRecepcion).HasColumnName("fecha_recepcion");
            e.Property(x => x.Observaciones).HasColumnName("observaciones");
            e.HasMany(x => x.Detalles).WithOne(x => x.Recepcion).HasForeignKey(x => x.RecepcionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<DetalleRecepcion>(e =>
        {
            e.ToTable("detalle_recepcion");
            e.HasKey(x => new { x.RecepcionId, x.InsumoId });
            e.Property(x => x.RecepcionId).HasColumnName("recepcion_id");
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.AlmacenamientoId).HasColumnName("almacenamiento_id");
            e.Property(x => x.CantidadRecibida).HasColumnName("cantidad_recibida").HasPrecision(12, 4);
            e.HasOne(x => x.Insumo).WithMany().HasForeignKey(x => x.InsumoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Almacenamiento).WithMany().HasForeignKey(x => x.AlmacenamientoId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarProduccion(ModelBuilder modelo)
    {
        modelo.Entity<RecetaProducto>(e =>
        {
            e.ToTable("receta_producto");
            e.HasKey(x => new { x.ProductoId, x.InsumoId });
            e.Property(x => x.ProductoId).HasColumnName("producto_id");
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.CantidadPorUnidad).HasColumnName("cantidad_por_unidad").HasPrecision(10, 4);
            e.HasOne(x => x.Insumo).WithMany().HasForeignKey(x => x.InsumoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<OrdenProduccion>(e =>
        {
            e.ToTable("orden_produccion");
            e.HasKey(x => x.OrdenId);
            e.Property(x => x.OrdenId).HasColumnName("orden_id");
            e.Property(x => x.ProductoId).HasColumnName("producto_id");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.FechaCreacion).HasColumnName("fecha_creacion");
            e.Property(x => x.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaFinalizacion).HasColumnName("fecha_finalizacion");
            e.Property(x => x.CantidadPlanificada).HasColumnName("cantidad_planificada");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            e.Property(x => x.Observaciones).HasColumnName("observaciones");
            e.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Consumos).WithOne(x => x.Orden).HasForeignKey(x => x.OrdenId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Lotes).WithOne(x => x.Orden).HasForeignKey(x => x.OrdenId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<ConsumoInsumo>(e =>
        {
            e.ToTable("consumo_insumo");
            e.HasKey(x => new { x.OrdenId, x.InsumoId });
            e.Property(x => x.OrdenId).HasColumnName("orden_id");
            e.Property(x => x.InsumoId).HasColumnName("insumo_id");
            e.Property(x => x.CantidadPrevista).HasColumnName("cantidad_prevista").HasPrecision(12, 4);
            e.Property(x => x.CantidadConsumida).HasColumnName("cantidad_consumida").HasPrecision(12, 4);
            e.Property(x => x.CostoUnitario).HasColumnName("costo_unitario").HasPrecision(12, 4);
            e.HasOne(x => x.Insumo).WithMany().HasForeignKey(x => x.InsumoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Lote>(e =>
        {
            e.HasOne(x => x.Orden).WithMany(x => x.Lotes).HasForeignKey(x => x.OrdenId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Perdidas).WithOne(x => x.Lote).HasForeignKey(x => x.LoteId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<PerdidaProduccion>(e =>
        {
            e.ToTable("perdida_produccion");
            e.HasKey(x => x.PerdidaId);
            e.Property(x => x.PerdidaId).HasColumnName("perdida_id");
            e.Property(x => x.LoteId).HasColumnName("lote_id");
            e.Property(x => x.Motivo).HasColumnName("motivo").HasMaxLength(255).IsRequired();
            e.Property(x => x.Cantidad).HasColumnName("cantidad");
        });

        modelo.Entity<Alerta>(e =>
        {
            e.ToTable("alerta");
            e.HasKey(x => x.AlertaId);
            e.Property(x => x.AlertaId).HasColumnName("alerta_id");
            e.Property(x => x.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();
            e.Property(x => x.ReferenciaTabla).HasColumnName("referencia_tabla").HasMaxLength(50).IsRequired();
            e.Property(x => x.ReferenciaId).HasColumnName("referencia_id");
            e.Property(x => x.FechaGeneracion).HasColumnName("fecha_generacion");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.Property(x => x.EmpleadoAtiendeId).HasColumnName("empleado_atiende_id");
            e.Property(x => x.FechaAtencion).HasColumnName("fecha_atencion");
            e.Property(x => x.Observacion).HasColumnName("observacion");
        });
    }

    private static void ConfigurarVentasComerciales(ModelBuilder modelo)
    {
        modelo.Entity<ComprobantePago>(e =>
        {
            e.ToTable("comprobante_pago");
            e.HasKey(x => x.ComprobantePagoId);
            e.Property(x => x.ComprobantePagoId).HasColumnName("comprobante_pago_id");
            e.Property(x => x.PagoId).HasColumnName("pago_id");
            e.Property(x => x.ImagenUrl).HasColumnName("imagen_url").HasMaxLength(255).IsRequired();
            e.Property(x => x.FechaAdjunto).HasColumnName("fecha_adjunto");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.HasOne(x => x.Pago).WithMany().HasForeignKey(x => x.PagoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<CreditoCliente>(e =>
        {
            e.ToTable("credito_cliente");
            e.HasKey(x => x.CreditoId);
            e.Property(x => x.CreditoId).HasColumnName("credito_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(12).IsRequired();
            e.Property(x => x.Limite).HasColumnName("limite").HasPrecision(12, 2);
            e.Property(x => x.PlazoDias).HasColumnName("plazo_dias");
            e.Property(x => x.Condiciones).HasColumnName("condiciones");
            e.Property(x => x.EmpleadoAutorizaId).HasColumnName("empleado_autoriza_id");
            e.Property(x => x.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaFin).HasColumnName("fecha_fin");
        });

        modelo.Entity<VentaPromocion>(e =>
        {
            e.ToTable("venta_promocion");
            e.HasKey(x => new { x.VentaId, x.PromocionId });
            e.Property(x => x.VentaId).HasColumnName("venta_id");
            e.Property(x => x.PromocionId).HasColumnName("promocion_id");
            e.Property(x => x.DescuentoAplicado).HasColumnName("descuento_aplicado").HasPrecision(10, 2);
            e.Property(x => x.CondicionesAplicadas).HasColumnName("condiciones_aplicadas");
            e.HasOne(x => x.Venta).WithMany().HasForeignKey(x => x.VentaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Promocion).WithMany().HasForeignKey(x => x.PromocionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Promocion>(e =>
        {
            e.ToTable("promocion");
            e.HasKey(x => x.PromocionId);
            e.Property(x => x.PromocionId).HasColumnName("promocion_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion");
            e.Property(x => x.TipoDescuento).HasColumnName("tipo_descuento").HasMaxLength(15).IsRequired();
            e.Property(x => x.ValorDescuento).HasColumnName("valor_descuento").HasPrecision(10, 2);
            e.Property(x => x.Condiciones).HasColumnName("condiciones");
            e.Property(x => x.FechaInicio).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaFin).HasColumnName("fecha_fin");
            e.Property(x => x.Combinable).HasColumnName("combinable");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
        });

        modelo.Entity<PromocionProducto>(e =>
        {
            e.ToTable("promocion_producto");
            e.HasKey(x => new { x.PromocionId, x.ProductoId });
            e.Property(x => x.PromocionId).HasColumnName("promocion_id");
            e.Property(x => x.ProductoId).HasColumnName("producto_id");
            e.HasOne(x => x.Promocion).WithMany(x => x.Productos).HasForeignKey(x => x.PromocionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelo.Entity<Reembolso>(e =>
        {
            e.ToTable("reembolso");
            e.HasKey(x => x.ReembolsoId);
            e.Property(x => x.ReembolsoId).HasColumnName("reembolso_id");
            e.Property(x => x.PagoId).HasColumnName("pago_id");
            e.Property(x => x.PedidoClienteId).HasColumnName("pedido_cliente_id");
            e.Property(x => x.Importe).HasColumnName("importe").HasPrecision(12, 2);
            e.Property(x => x.Medio).HasColumnName("medio").HasMaxLength(10).IsRequired();
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(12).IsRequired();
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        });
    }

    private static void ConfigurarActivos(ModelBuilder modelo)
    {
        modelo.Entity<TipoActivo>(e =>
        {
            e.ToTable("tipo_activo");
            e.HasKey(x => x.TipoActivoId);
            e.Property(x => x.TipoActivoId).HasColumnName("tipo_activo_id");
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(50).IsRequired();
            e.Property(x => x.ValorReposicion).HasColumnName("valor_reposicion").HasPrecision(10, 2);
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        modelo.Entity<PrestamoActivo>(e =>
        {
            e.ToTable("prestamo_activo");
            e.HasKey(x => x.PrestamoId);
            e.Property(x => x.PrestamoId).HasColumnName("prestamo_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.TipoActivoId).HasColumnName("tipo_activo_id");
            e.Property(x => x.Cantidad).HasColumnName("cantidad");
            e.Property(x => x.FechaEntrega).HasColumnName("fecha_entrega");
            e.Property(x => x.PlazoDevolucion).HasColumnName("plazo_devolucion");
            e.Property(x => x.EntregaId).HasColumnName("entrega_id");
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(15).IsRequired();
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TipoActivo).WithMany().HasForeignKey(x => x.TipoActivoId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Devoluciones).WithOne(x => x.Prestamo).HasForeignKey(x => x.PrestamoId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Cargos).WithOne(x => x.Prestamo).HasForeignKey(x => x.PrestamoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<DevolucionActivo>(e =>
        {
            e.ToTable("devolucion_activo");
            e.HasKey(x => x.DevolucionId);
            e.Property(x => x.DevolucionId).HasColumnName("devolucion_id");
            e.Property(x => x.PrestamoId).HasColumnName("prestamo_id");
            e.Property(x => x.Cantidad).HasColumnName("cantidad");
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.EstadoActivo).HasColumnName("estado_activo").HasMaxLength(15).IsRequired();
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
            e.Property(x => x.EntregaId).HasColumnName("entrega_id");
        });

        modelo.Entity<CargoReposicion>(e =>
        {
            e.ToTable("cargo_reposicion");
            e.HasKey(x => x.CargoId);
            e.Property(x => x.CargoId).HasColumnName("cargo_id");
            e.Property(x => x.PrestamoId).HasColumnName("prestamo_id");
            e.Property(x => x.Cantidad).HasColumnName("cantidad");
            e.Property(x => x.Importe).HasColumnName("importe").HasPrecision(10, 2);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.Property(x => x.EmpleadoConfirmaId).HasColumnName("empleado_confirma_id");
            e.HasMany(x => x.Pagos).WithOne(x => x.Cargo).HasForeignKey(x => x.CargoId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<PagoCargo>(e =>
        {
            e.ToTable("pago_cargo");
            e.HasKey(x => x.PagoCargoId);
            e.Property(x => x.PagoCargoId).HasColumnName("pago_cargo_id");
            e.Property(x => x.CargoId).HasColumnName("cargo_id");
            e.Property(x => x.Importe).HasColumnName("importe").HasPrecision(10, 2);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.Medio).HasColumnName("medio").HasMaxLength(10).IsRequired();
            e.Property(x => x.EmpleadoId).HasColumnName("empleado_id");
        });

        modelo.Entity<DireccionCliente>(e =>
        {
            e.ToTable("direccion_cliente");
            e.HasKey(x => x.DireccionId);
            e.Property(x => x.DireccionId).HasColumnName("direccion_id");
            e.Property(x => x.ClienteId).HasColumnName("cliente_id");
            e.Property(x => x.Alias).HasColumnName("alias").HasMaxLength(50);
            e.Property(x => x.Direccion).HasColumnName("direccion").HasMaxLength(255).IsRequired();
            e.Property(x => x.Referencias).HasColumnName("referencias");
            e.Property(x => x.Latitud).HasColumnName("latitud").HasPrecision(9, 6);
            e.Property(x => x.Longitud).HasColumnName("longitud").HasPrecision(9, 6);
            e.Property(x => x.ContactoRecepcion).HasColumnName("contacto_recepcion").HasMaxLength(100).IsRequired();
            e.Property(x => x.TelefonoRecepcion).HasColumnName("telefono_recepcion").HasMaxLength(30).IsRequired();
            e.Property(x => x.ZonaId).HasColumnName("zona_id");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(10).IsRequired();
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
