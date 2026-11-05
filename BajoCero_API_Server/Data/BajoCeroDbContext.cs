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

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasDefaultSchema("BajoCero");
        base.OnModelCreating(modelo);

        ConfigurarSeguridad(modelo);
        ConfigurarPersonas(modelo);
        ConfigurarVentas(modelo);
        ConfigurarPedidos(modelo);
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
}
