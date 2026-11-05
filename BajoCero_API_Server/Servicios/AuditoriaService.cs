using System.Text.Json;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Common;

namespace BajoCero.Api.Servicios;

/// <summary>Registra cambios en la tabla auditoria (valor anterior / valor nuevo en jsonb).</summary>
public sealed class AuditoriaService(BajoCeroDbContext db)
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);

    public async Task RegistrarAsync(
        string entidad,
        string registroId,
        string operacion,
        object? valorAnterior,
        object? valorNuevo,
        int? empleadoId,
        int? clienteId,
        CancellationToken ct = default)
    {
        db.Auditorias.Add(new Auditoria
        {
            FechaHora = Reloj.Ahora,
            EmpleadoId = empleadoId,
            ClienteId = clienteId,
            Entidad = entidad,
            RegistroId = registroId,
            Operacion = operacion,
            ValorAnterior = valorAnterior is null ? null : JsonSerializer.Serialize(valorAnterior, Opciones),
            ValorNuevo = valorNuevo is null ? null : JsonSerializer.Serialize(valorNuevo, Opciones)
        });

        await db.SaveChangesAsync(ct);
    }
}
