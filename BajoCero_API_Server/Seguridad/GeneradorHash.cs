using System.Security.Cryptography;

namespace BajoCero.Api.Seguridad;

/// <summary>
/// Hash de contrasenas con PBKDF2-SHA256 (210.000 iteraciones, sal aleatoria de 128 bits).
/// Formato autodescriptivo: pbkdf2-sha256$iteraciones$salBase64$hashBase64.
/// </summary>
public sealed class GeneradorHash
{
    private const string Algoritmo = "pbkdf2-sha256";
    private const int Iteraciones = 210_000;
    private const int TamanoSal = 16;
    private const int TamanoHash = 32;

    public string Hashear(string contrasena)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contrasena);

        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);

        return string.Join('$', Algoritmo, Iteraciones, Convert.ToBase64String(sal), Convert.ToBase64String(hash));
    }

    public bool Verificar(string contrasena, string? almacenado)
    {
        if (string.IsNullOrWhiteSpace(contrasena) || string.IsNullOrWhiteSpace(almacenado))
        {
            return false;
        }

        var partes = almacenado.Split('$');
        if (partes.Length != 4 || !string.Equals(partes[0], Algoritmo, StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(partes[1], out var iteraciones) || iteraciones <= 0)
        {
            return false;
        }

        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);
            var calculado = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);

            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
