namespace BajoCero.Api.Data.Entities;

/// <summary>Cuenta de acceso de un empleado (tabla cuenta_empleado).</summary>
public sealed class CuentaEmpleado
{
    public int CuentaEmpleadoId { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string ContrasenaHash { get; set; } = string.Empty;
    public string Estado { get; set; } = "activo";
    public DateTime FechaCreacion { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public string? PerfilFotoUrl { get; set; }
}

/// <summary>Cuenta de acceso de un cliente (tabla cuenta_cliente).</summary>
public sealed class CuentaCliente
{
    public int CuentaClienteId { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string? ContrasenaHash { get; set; }
    public string Estado { get; set; } = "pendiente_activacion";
    public bool VerificadoCorreo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public string? PerfilFotoUrl { get; set; }
}

/// <summary>Rol de seguridad (tabla rol).</summary>
public sealed class Rol
{
    public int RolId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Estado { get; set; } = "activo";

    public List<RolPermiso> Permisos { get; set; } = new();
    public List<AsignacionRol> Asignaciones { get; set; } = new();
}

/// <summary>Permiso atomico del sistema (tabla permiso).</summary>
public sealed class Permiso
{
    public int PermisoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public List<RolPermiso> Roles { get; set; } = new();
}

/// <summary>Asociacion rol - permiso (tabla rol_permiso).</summary>
public sealed class RolPermiso
{
    public int RolId { get; set; }
    public int PermisoId { get; set; }

    public Rol Rol { get; set; } = null!;
    public Permiso Permiso { get; set; } = null!;
}

/// <summary>Asignacion historica de un rol a un empleado (tabla asignacion_rol).</summary>
public sealed class AsignacionRol
{
    public int EmpleadoId { get; set; }
    public int RolId { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFin { get; set; }
    public int? AsignadoPorId { get; set; }

    public Empleado Empleado { get; set; } = null!;
    public Rol Rol { get; set; } = null!;
}

/// <summary>Bitacora de cambios (tabla auditoria).</summary>
public sealed class Auditoria
{
    public long AuditoriaId { get; set; }
    public DateTime FechaHora { get; set; }
    public int? EmpleadoId { get; set; }
    public int? ClienteId { get; set; }
    public string Entidad { get; set; } = string.Empty;
    public string RegistroId { get; set; } = string.Empty;
    public string Operacion { get; set; } = string.Empty;
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
}
