namespace BajoCero.Api.Data.Entities;

/// <summary>Empleado de la empresa (tabla empleado).</summary>
public sealed class Empleado
{
    public int EmpleadoId { get; set; }
    public int CuentaEmpleadoId { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Ci { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string Estado { get; set; } = "activo";
    public DateOnly IngresoFecha { get; set; }
    public string? PerfilFotoUrl { get; set; }

    public CuentaEmpleado Cuenta { get; set; } = null!;
    public List<AsignacionRol> Asignaciones { get; set; } = new();
}

/// <summary>Cliente particular o empresa (tabla cliente).</summary>
public sealed class Cliente
{
    public int ClienteId { get; set; }
    public int? CuentaClienteId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string RazonSocial { get; set; } = string.Empty;
    public string? Ci { get; set; }
    public string? Nit { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public string PreferidoCanal { get; set; } = "correo";
    public string Estado { get; set; } = "activo";
    public DateOnly FechaRegistro { get; set; }

    public CuentaCliente? Cuenta { get; set; }
    public List<Venta> Ventas { get; set; } = new();
    public List<PedidoCliente> Pedidos { get; set; } = new();
}
