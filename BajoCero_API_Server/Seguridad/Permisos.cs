namespace BajoCero.Api.Seguridad;

/// <summary>Catalogo de permisos del sistema (RF02, RF05).</summary>
public static class Permisos
{
    // Usuarios y control de acceso
    public const string EmpleadosCrear = "empleados.crear";
    public const string EmpleadosLeer = "empleados.leer";
    public const string EmpleadosActualizar = "empleados.actualizar";
    public const string EmpleadosDesactivar = "empleados.desactivar";
    public const string RolesLeer = "roles.leer";
    public const string RolesCrear = "roles.crear";
    public const string RolesActualizar = "roles.actualizar";
    public const string RolesAsignar = "roles.asignar";

    // Clientes
    public const string ClientesCrear = "clientes.crear";
    public const string ClientesLeer = "clientes.leer";
    public const string ClientesActualizar = "clientes.actualizar";
    public const string ClientesHistorialLeer = "clientes.historial.leer";

    // Proveedores
    public const string ProveedoresLeer = "proveedores.leer";
    public const string ProveedoresCrear = "proveedores.crear";
    public const string ProveedoresActualizar = "proveedores.actualizar";

    // Almacenes e insumos
    public const string AlmacenesLeer = "almacenes.leer";
    public const string AlmacenesCrear = "almacenes.crear";
    public const string AlmacenesActualizar = "almacenes.actualizar";
    public const string InsumosLeer = "insumos.leer";
    public const string InsumosCrear = "insumos.crear";
    public const string InsumosActualizar = "insumos.actualizar";

    // Productos y formatos
    public const string ProductosLeer = "productos.leer";
    public const string ProductosCrear = "productos.crear";
    public const string ProductosActualizar = "productos.actualizar";
    public const string FormatosLeer = "formatos.leer";
    public const string FormatosCrear = "formatos.crear";
    public const string FormatosActualizar = "formatos.actualizar";

    // Compras
    public const string ComprasLeer = "compras.leer";
    public const string ComprasCrear = "compras.crear";
    public const string ComprasRecibir = "compras.recibir";

    // Produccion
    public const string ProduccionLeer = "produccion.leer";
    public const string ProduccionCrear = "produccion.crear";
    public const string ProduccionEjecutar = "produccion.ejecutar";

    // Inventario
    public const string InventarioLeer = "inventario.leer";
    public const string InventarioAjustar = "inventario.ajustar";
    public const string InventarioConvertir = "inventario.convertir";

    // Ventas y cobros
    public const string VentasLeer = "ventas.leer";
    public const string VentasCrear = "ventas.crear";
    public const string VentasConfirmar = "ventas.confirmar";
    public const string PagosLeer = "pagos.leer";
    public const string PagosCrear = "pagos.crear";
    public const string PagosRevisar = "pagos.revisar";
    public const string CreditoLeer = "credito.leer";
    public const string CreditoActualizar = "credito.actualizar";

    // Promociones
    public const string PromocionesLeer = "promociones.leer";
    public const string PromocionesCrear = "promociones.crear";
    public const string PromocionesActualizar = "promociones.actualizar";

    // Activos retornables
    public const string ActivosLeer = "activos.leer";
    public const string ActivosPrestar = "activos.prestar";
    public const string ActivosDevolver = "activos.devolver";
    public const string ActivosReponer = "activos.reponer";

    // Reportes, alertas y auditoria
    public const string ReportesLeer = "reportes.leer";
    public const string AlertasLeer = "alertas.leer";
    public const string AlertasAtender = "alertas.atender";
    public const string AuditoriaLeer = "auditoria.leer";
    public const string PedidosGestionar = "pedidos.gestionar";
    public const string LogisticaLeer = "logistica.leer";
    public const string LogisticaGestionar = "logistica.gestionar";
    public const string RepartoEjecutar = "reparto.ejecutar";
    public const string NotificacionesGestionar = "notificaciones.gestionar";
    public const string PanelLeer = "panel.leer";

    public static readonly IReadOnlyDictionary<string, string> Catalogo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [EmpleadosCrear] = "Registrar empleados y sus cuentas de acceso.",
        [EmpleadosLeer] = "Consultar empleados y sus roles.",
        [EmpleadosActualizar] = "Actualizar los datos de un empleado.",
        [EmpleadosDesactivar] = "Desactivar y reactivar cuentas de empleados.",
        [RolesLeer] = "Consultar roles y permisos.",
        [RolesCrear] = "Crear roles y asignarles permisos.",
        [RolesActualizar] = "Actualizar roles y sus permisos.",
        [RolesAsignar] = "Asignar o retirar roles a empleados.",

        [ClientesCrear] = "Registrar clientes de forma interna.",
        [ClientesLeer] = "Consultar el directorio de clientes.",
        [ClientesActualizar] = "Actualizar los datos y direcciones de un cliente.",
        [ClientesHistorialLeer] = "Consultar el historial de compras y pedidos de cualquier cliente.",

        [ProveedoresLeer] = "Consultar proveedores.",
        [ProveedoresCrear] = "Registrar proveedores.",
        [ProveedoresActualizar] = "Actualizar la informacion y el estado de los proveedores.",

        [AlmacenesLeer] = "Consultar los almacenes de la empresa.",
        [AlmacenesCrear] = "Registrar almacenes.",
        [AlmacenesActualizar] = "Actualizar la informacion y el estado de los almacenes.",
        [InsumosLeer] = "Consultar insumos y sus existencias por almacen.",
        [InsumosCrear] = "Registrar insumos.",
        [InsumosActualizar] = "Actualizar la informacion y el estado de los insumos.",

        [ProductosLeer] = "Consultar productos del catalogo.",
        [ProductosCrear] = "Registrar productos.",
        [ProductosActualizar] = "Actualizar la informacion, el precio y el estado de los productos.",
        [FormatosLeer] = "Consultar los formatos de empaque de los productos.",
        [FormatosCrear] = "Registrar formatos de empaque.",
        [FormatosActualizar] = "Actualizar los formatos de empaque.",

        [ComprasLeer] = "Consultar pedidos de insumos a proveedores.",
        [ComprasCrear] = "Registrar pedidos de insumos a proveedores.",
        [ComprasRecibir] = "Registrar recepciones totales o parciales de una compra.",

        [ProduccionLeer] = "Consultar ordenes de produccion, recetas y costos.",
        [ProduccionCrear] = "Definir recetas y registrar ordenes de produccion.",
        [ProduccionEjecutar] = "Iniciar ordenes, registrar consumos, resultados y finalizar la produccion.",

        [InventarioLeer] = "Consultar existencias, movimientos y lotes.",
        [InventarioAjustar] = "Registrar ajustes de inventario confirmados.",
        [InventarioConvertir] = "Registrar conversiones de formato de empaque dentro de un lote.",

        [VentasLeer] = "Consultar ventas y sus detalles.",
        [VentasCrear] = "Registrar ventas directas en el local.",
        [VentasConfirmar] = "Confirmar ventas y registrar la salida de existencias.",
        [PagosLeer] = "Consultar los pagos de una venta.",
        [PagosCrear] = "Registrar pagos totales o parciales de una venta.",
        [PagosRevisar] = "Confirmar o rechazar pagos QR pendientes de revision.",
        [CreditoLeer] = "Consultar el credito y los saldos de los clientes.",
        [CreditoActualizar] = "Habilitar o suspender el credito de un cliente.",

        [PromocionesLeer] = "Consultar promociones.",
        [PromocionesCrear] = "Registrar promociones.",
        [PromocionesActualizar] = "Actualizar promociones y sus reglas.",

        [ActivosLeer] = "Consultar prestamos y devoluciones de activos retornables.",
        [ActivosPrestar] = "Registrar la entrega en prestamo de botellones y dispensers.",
        [ActivosDevolver] = "Registrar la devolucion de activos prestados.",
        [ActivosReponer] = "Registrar cargos de reposicion por activos no devueltos.",

        [ReportesLeer] = "Generar y consultar reportes del sistema.",
        [AlertasLeer] = "Consultar las alertas administrativas.",
        [AlertasAtender] = "Registrar la atencion de una alerta.",
        [AuditoriaLeer] = "Consultar el registro de auditoria.",
        [PedidosGestionar] = "Gestionar pedidos, reservas, cancelaciones y reembolsos.",
        [LogisticaLeer] = "Consultar zonas, tarifas, vehiculos y repartidores.",
        [LogisticaGestionar] = "Gestionar cobertura, tarifas, vehiculos y repartidores.",
        [RepartoEjecutar] = "Planificar y ejecutar recorridos y entregas.",
        [NotificacionesGestionar] = "Consultar y reintentar notificaciones y comprobantes.",
        [PanelLeer] = "Consultar indicadores operativos."
    };
}

/// <summary>Roles base que se siembran al iniciar la aplicacion.</summary>
public static class RolesBase
{
    public const string Administrador = "administrador";
    public const string Gerente = "gerente";
    public const string Vendedor = "vendedor";
    public const string Repartidor = "repartidor";

    public static readonly IReadOnlyDictionary<string, string> Descripciones = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [Administrador] = "Acceso total al sistema.",
        [Gerente] = "Operacion interna: compras, produccion, inventario, ventas y reportes.",
        [Vendedor] = "Ventas en el local, cobros y consulta de productos y clientes.",
        [Repartidor] = "Consulta su recorrido y registra el resultado de las entregas asignadas."
    };

    public static readonly IReadOnlyDictionary<string, string[]> PermisosPorRol = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        // El administrador siempre recibe el catalogo completo.
        [Administrador] = Permisos.Catalogo.Keys.ToArray(),

        [Gerente] =
        [
            Permisos.EmpleadosLeer,
            Permisos.EmpleadosActualizar,
            Permisos.RolesLeer,
            Permisos.RolesAsignar,
            Permisos.ClientesCrear,
            Permisos.ClientesLeer,
            Permisos.ClientesActualizar,
            Permisos.ClientesHistorialLeer,
            Permisos.ProveedoresLeer,
            Permisos.ProveedoresCrear,
            Permisos.ProveedoresActualizar,
            Permisos.AlmacenesLeer,
            Permisos.AlmacenesCrear,
            Permisos.AlmacenesActualizar,
            Permisos.InsumosLeer,
            Permisos.InsumosCrear,
            Permisos.InsumosActualizar,
            Permisos.ProductosLeer,
            Permisos.ProductosCrear,
            Permisos.ProductosActualizar,
            Permisos.FormatosLeer,
            Permisos.FormatosCrear,
            Permisos.FormatosActualizar,
            Permisos.ComprasLeer,
            Permisos.ComprasCrear,
            Permisos.ComprasRecibir,
            Permisos.ProduccionLeer,
            Permisos.ProduccionCrear,
            Permisos.ProduccionEjecutar,
            Permisos.InventarioLeer,
            Permisos.InventarioAjustar,
            Permisos.InventarioConvertir,
            Permisos.VentasLeer,
            Permisos.VentasCrear,
            Permisos.VentasConfirmar,
            Permisos.PagosLeer,
            Permisos.PagosCrear,
            Permisos.PagosRevisar,
            Permisos.CreditoLeer,
            Permisos.CreditoActualizar,
            Permisos.PromocionesLeer,
            Permisos.PromocionesCrear,
            Permisos.PromocionesActualizar,
            Permisos.ActivosLeer,
            Permisos.ActivosPrestar,
            Permisos.ActivosDevolver,
            Permisos.ActivosReponer,
            Permisos.ReportesLeer,
            Permisos.AlertasLeer,
            Permisos.AlertasAtender,
            Permisos.AuditoriaLeer,
            Permisos.PedidosGestionar, Permisos.LogisticaLeer, Permisos.LogisticaGestionar,
            Permisos.RepartoEjecutar, Permisos.NotificacionesGestionar, Permisos.PanelLeer
        ],

        [Vendedor] =
        [
            Permisos.ClientesCrear,
            Permisos.ClientesLeer,
            Permisos.ClientesActualizar,
            Permisos.ClientesHistorialLeer,
            Permisos.ProductosLeer,
            Permisos.FormatosLeer,
            Permisos.InventarioLeer,
            Permisos.VentasLeer,
            Permisos.VentasCrear,
            Permisos.VentasConfirmar,
            Permisos.PagosLeer,
            Permisos.PagosCrear,
            Permisos.PromocionesLeer,
            Permisos.ActivosLeer,
            Permisos.ActivosPrestar,
            Permisos.ActivosDevolver,
            Permisos.AlertasLeer
        ],

        [Repartidor] =
        [
            Permisos.RepartoEjecutar,
            Permisos.ProductosLeer,
            Permisos.VentasLeer,
            Permisos.PagosCrear
        ]
    };

    public static bool EsAdministrador(string? nombreRol)
        => string.Equals(nombreRol, Administrador, StringComparison.OrdinalIgnoreCase);
}
