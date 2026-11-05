namespace BajoCero.Api.Common;

/// <summary>Reloj unico del sistema para fechas de negocio y marcas de tiempo.</summary>
public static class Reloj
{
    /// <summary>Fecha de negocio (vigencia de roles, fecha de registro, etc.).</summary>
    public static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Now);

    /// <summary>Marca de tiempo en UTC (columnas timestamp with time zone).</summary>
    public static DateTime Ahora => DateTime.UtcNow;
}
