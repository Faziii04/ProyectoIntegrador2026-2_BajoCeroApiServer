using BajoCero.Api.Common;

namespace BajoCero.Api.Seguridad;

public enum TipoActor
{
    Ninguno = 0,
    Empleado = 1,
    Cliente = 2
}

/// <summary>
/// Identidad del solicitante resuelta por request a partir de los headers
/// X-Empleado-Id / X-Cliente-Id. Sustituye temporalmente a un esquema de tokens:
/// el estado de la cuenta se valida en cada peticion, por lo que desactivar
/// una cuenta corta el acceso de inmediato (RF03).
/// </summary>
public sealed class ActorActual
{
    public TipoActor Tipo { get; private set; } = TipoActor.Ninguno;
    public int Id { get; private set; }
    public string NombreUsuario { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string Estado { get; private set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; private set; } = Array.Empty<string>();
    public IReadOnlyList<string> Permisos { get; private set; } = Array.Empty<string>();

    public bool EsEmpleado => Tipo == TipoActor.Empleado;
    public bool EsCliente => Tipo == TipoActor.Cliente;

    public bool TienePermiso(string permiso)
        => Permisos.Contains(permiso, StringComparer.OrdinalIgnoreCase);

    public bool TieneRol(string rol)
        => Roles.Contains(rol, StringComparer.OrdinalIgnoreCase);

    /// <summary>Devuelve null si el actor es un empleado activo (y tiene el permiso, si se indica).</summary>
    public IResult? ExigirEmpleado(string? permiso = null)
    {
        if (!EsEmpleado)
        {
            return Tipo == TipoActor.Ninguno
                ? ApiResults.NoAutorizado("requiere_empleado",
                    "Debes enviar el header X-Empleado-Id con un empleado activo.")
                : ApiResults.Prohibido("requiere_empleado", "Este endpoint es exclusivo para empleados.");
        }

        if (permiso is not null && !TienePermiso(permiso))
        {
            return ApiResults.Prohibido("permiso_insuficiente",
                $"La cuenta no tiene el permiso '{permiso}'.");
        }

        return null;
    }

    /// <summary>Devuelve null si el actor es un cliente activo.</summary>
    public IResult? ExigirCliente()
    {
        if (!EsCliente)
        {
            return Tipo == TipoActor.Ninguno
                ? ApiResults.NoAutorizado("requiere_cliente",
                    "Debes enviar el header X-Cliente-Id con un cliente activo.")
                : ApiResults.Prohibido("requiere_cliente", "Este endpoint es exclusivo para clientes.");
        }

        return null;
    }

    internal void EstablecerEmpleado(int id, string nombreUsuario, string nombre, string estado,
        IReadOnlyList<string> roles, IReadOnlyList<string> permisos)
    {
        Tipo = TipoActor.Empleado;
        Id = id;
        NombreUsuario = nombreUsuario;
        Nombre = nombre;
        Estado = estado;
        Roles = roles;
        Permisos = permisos;
    }

    internal void EstablecerCliente(int id, string nombreUsuario, string nombre, string estado)
    {
        Tipo = TipoActor.Cliente;
        Id = id;
        NombreUsuario = nombreUsuario;
        Nombre = nombre;
        Estado = estado;
        Roles = Array.Empty<string>();
        Permisos = Array.Empty<string>();
    }
}
