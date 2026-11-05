namespace BajoCero.Api.Seguridad;

/// <summary>Catalogo de permisos del sistema (RF02).</summary>
public static class Permisos
{
    public const string EmpleadosCrear = "empleados.crear";
    public const string EmpleadosLeer = "empleados.leer";
    public const string EmpleadosActualizar = "empleados.actualizar";
    public const string EmpleadosDesactivar = "empleados.desactivar";
    public const string RolesLeer = "roles.leer";
    public const string RolesCrear = "roles.crear";
    public const string RolesActualizar = "roles.actualizar";
    public const string RolesAsignar = "roles.asignar";
    public const string ClientesCrear = "clientes.crear";
    public const string ClientesLeer = "clientes.leer";
    public const string ClientesHistorialLeer = "clientes.historial.leer";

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
        [ClientesHistorialLeer] = "Consultar el historial de compras y pedidos de cualquier cliente."
    };
}

/// <summary>Roles base que se siembran al iniciar la aplicacion.</summary>
public static class RolesBase
{
    public const string Administrador = "administrador";
    public const string Gerente = "gerente";
    public const string Vendedor = "vendedor";

    public static readonly IReadOnlyDictionary<string, string> Descripciones = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [Administrador] = "Acceso total al sistema.",
        [Gerente] = "Gestion de empleados, roles y consulta de clientes.",
        [Vendedor] = "Registro de clientes y consulta de su historial."
    };

    public static readonly IReadOnlyDictionary<string, string[]> PermisosPorRol = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        [Administrador] =
        [
            Permisos.EmpleadosCrear,
            Permisos.EmpleadosLeer,
            Permisos.EmpleadosActualizar,
            Permisos.EmpleadosDesactivar,
            Permisos.RolesLeer,
            Permisos.RolesCrear,
            Permisos.RolesActualizar,
            Permisos.RolesAsignar,
            Permisos.ClientesCrear,
            Permisos.ClientesLeer,
            Permisos.ClientesHistorialLeer
        ],
        [Gerente] =
        [
            Permisos.EmpleadosLeer,
            Permisos.EmpleadosActualizar,
            Permisos.RolesLeer,
            Permisos.RolesAsignar,
            Permisos.ClientesLeer,
            Permisos.ClientesHistorialLeer
        ],
        [Vendedor] =
        [
            Permisos.ClientesCrear,
            Permisos.ClientesLeer,
            Permisos.ClientesHistorialLeer
        ]
    };

    public static bool EsAdministrador(string? nombreRol)
        => string.Equals(nombreRol, Administrador, StringComparison.OrdinalIgnoreCase);
}
