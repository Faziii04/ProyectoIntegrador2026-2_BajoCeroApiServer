using System.Text.RegularExpressions;

namespace BajoCero.Api.Common;

/// <summary>Validador sencillo de peticiones: acumula errores por campo.</summary>
public sealed partial class Validador
{
    private readonly Dictionary<string, List<string>> _errores = new(StringComparer.OrdinalIgnoreCase);

    public bool HayErrores => _errores.Count > 0;

    public IDictionary<string, string[]> Errores
        => _errores.ToDictionary(par => par.Key, par => par.Value.ToArray(), StringComparer.OrdinalIgnoreCase);

    public void Agregar(string campo, string mensaje)
    {
        if (!_errores.TryGetValue(campo, out var mensajes))
        {
            mensajes = new List<string>();
            _errores[campo] = mensajes;
        }

        mensajes.Add(mensaje);
    }

    public void Requerido(string campo, string? valor, int maximo = 255)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            Agregar(campo, "Es obligatorio.");
            return;
        }

        if (valor.Trim().Length > maximo)
        {
            Agregar(campo, $"No puede superar {maximo} caracteres.");
        }
    }

    public void EnConjunto(string campo, string? valor, params string[] permitidos)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            Agregar(campo, "Es obligatorio.");
            return;
        }

        if (!permitidos.Contains(valor.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            Agregar(campo, $"Valor invalido. Permitidos: {string.Join(", ", permitidos)}.");
        }
    }

    public void Usuario(string campo, string? valor)
    {
        Requerido(campo, valor, 60);
        if (string.IsNullOrWhiteSpace(valor))
        {
            return;
        }

        var limpio = valor.Trim();
        if (limpio.Length < 3)
        {
            Agregar(campo, "Debe tener al menos 3 caracteres.");
        }
        else if (!UsuarioValido().IsMatch(limpio))
        {
            Agregar(campo, "Solo se permiten letras, numeros, punto, guion y guion bajo.");
        }
    }

    public void Contrasena(string campo, string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            Agregar(campo, "Es obligatoria.");
            return;
        }

        if (valor.Length < 8)
        {
            Agregar(campo, "Debe tener al menos 8 caracteres.");
        }
        else if (valor.Length > 128)
        {
            Agregar(campo, "No puede superar 128 caracteres.");
        }
        else if (!valor.Any(char.IsLetter) || !valor.Any(char.IsDigit))
        {
            Agregar(campo, "Debe combinar al menos una letra y un numero.");
        }
    }

    public void Correo(string campo, string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return;
        }

        if (valor.Trim().Length > 120)
        {
            Agregar(campo, "No puede superar 120 caracteres.");
        }
        else if (!CorreoValido().IsMatch(valor.Trim()))
        {
            Agregar(campo, "El formato del correo no es valido.");
        }
    }

    public void Telefono(string campo, string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return;
        }

        if (!TelefonoValido().IsMatch(valor.Trim()))
        {
            Agregar(campo, "El telefono solo admite numeros, espacios, +, -, parentesis (6 a 30 caracteres).");
        }
    }

    public void Identificacion(string campo, string? valor, int maximo = 30)
    {
        Requerido(campo, valor, maximo);
        if (string.IsNullOrWhiteSpace(valor))
        {
            return;
        }

        if (!IdentificacionValida().IsMatch(valor.Trim()))
        {
            Agregar(campo, "Solo se permiten letras, numeros y guiones (3 a 30 caracteres).");
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,60}$")]
    private static partial Regex UsuarioValido();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$")]
    private static partial Regex CorreoValido();

    [GeneratedRegex(@"^[0-9+()\-\s]{6,30}$")]
    private static partial Regex TelefonoValido();

    [GeneratedRegex(@"^[A-Za-z0-9\-]{3,30}$")]
    private static partial Regex IdentificacionValida();
}
