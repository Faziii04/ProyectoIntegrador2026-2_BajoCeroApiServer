using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Ventas;

/// <summary>Casos de uso de credito y saldos por cliente (RF36, RF37). Sin dependencias de HTTP.</summary>
public sealed class CreditoServicio(BajoCeroDbContext db, AuditoriaService auditoria)
{
    public async Task<Resultado<CreditoResponse>> ObtenerAsync(int clienteId, CancellationToken ct)
    {
        if (!await db.Clientes.AnyAsync(c => c.ClienteId == clienteId, ct))
        {
            return Resultado<CreditoResponse>.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var hoy = Reloj.Hoy;

        var credito = await db.CreditosCliente
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId
                        && c.Estado == "activo"
                        && c.FechaInicio <= hoy
                        && (c.FechaFin == null || c.FechaFin > hoy))
            .OrderByDescending(c => c.FechaInicio)
            .FirstOrDefaultAsync(ct);

        return Resultado<CreditoResponse>.Ok(credito is null
            ? new CreditoResponse(null, clienteId, "sin_credito", null, null, null, null, null, null)
            : new CreditoResponse(
                credito.CreditoId,
                credito.ClienteId,
                credito.Estado,
                credito.Limite,
                credito.PlazoDias,
                credito.Condiciones,
                credito.FechaInicio,
                credito.FechaFin,
                credito.EmpleadoAutorizaId));
    }

    public async Task<Resultado<CreditoResponse>> ActualizarAsync(
        int empleadoId,
        int clienteId,
        ActualizarCreditoRequest peticion,
        CancellationToken ct)
    {
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ClienteId == clienteId, ct);
        if (cliente is null)
        {
            return Resultado<CreditoResponse>.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var validador = new Validador();

        var estado = string.IsNullOrWhiteSpace(peticion.Estado)
            ? "activo"
            : peticion.Estado.Trim().ToLowerInvariant();

        validador.EnConjunto("estado", estado, "activo", "suspendido", "inactivo");

        if (peticion.Limite is < 0)
        {
            validador.Agregar("limite", "No puede ser negativo.");
        }

        if (peticion.PlazoDias is < 0)
        {
            validador.Agregar("plazoDias", "No puede ser negativo.");
        }

        if (estado == "activo" && peticion.Limite is null)
        {
            validador.Agregar("limite", "Es obligatorio cuando el credito queda habilitado.");
        }

        if (validador.HayErrores)
        {
            return Resultado<CreditoResponse>.Invalido(validador.Errores);
        }

        var hoy = Reloj.Hoy;

        var vigente = await db.CreditosCliente
            .Where(c => c.ClienteId == clienteId
                        && c.Estado == "activo"
                        && c.FechaInicio <= hoy
                        && (c.FechaFin == null || c.FechaFin > hoy))
            .OrderByDescending(c => c.FechaInicio)
            .FirstOrDefaultAsync(ct);

        var anterior = vigente is null
            ? null
            : new { vigente.Estado, vigente.Limite, vigente.PlazoDias, vigente.FechaInicio };

        // Se cierra la vigencia anterior en lugar de modificarla: el historial se conserva.
        if (vigente is not null)
        {
            vigente.FechaFin = hoy;
        }

        var nuevo = new CreditoCliente
        {
            ClienteId = clienteId,
            Estado = estado,
            Limite = peticion.Limite,
            PlazoDias = peticion.PlazoDias,
            Condiciones = Limpio(peticion.Condiciones),
            EmpleadoAutorizaId = empleadoId,
            FechaInicio = hoy,
            FechaFin = null
        };

        db.CreditosCliente.Add(nuevo);
        await db.SaveChangesAsync(ct);

        await auditoria.RegistrarAsync(
            "credito_cliente",
            nuevo.CreditoId.ToString(),
            "INSERT",
            anterior,
            new { nuevo.CreditoId, nuevo.ClienteId, nuevo.Estado, nuevo.Limite, nuevo.PlazoDias, nuevo.FechaInicio },
            empleadoId,
            null,
            ct);

        return Resultado<CreditoResponse>.Ok(new CreditoResponse(
            nuevo.CreditoId,
            nuevo.ClienteId,
            nuevo.Estado,
            nuevo.Limite,
            nuevo.PlazoDias,
            nuevo.Condiciones,
            nuevo.FechaInicio,
            nuevo.FechaFin,
            nuevo.EmpleadoAutorizaId));
    }

    /// <summary>RF37 - deuda total, ventas adeudadas y pendientes de pedidos no entregados.</summary>
    public async Task<Resultado<SaldosClienteResponse>> SaldosAsync(int clienteId, CancellationToken ct)
    {
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.ClienteId == clienteId, ct);
        if (cliente is null)
        {
            return Resultado<SaldosClienteResponse>.NoEncontrado($"No existe el cliente {clienteId}.");
        }

        var ventas = await db.Ventas
            .AsNoTracking()
            .Where(v => v.ClienteId == clienteId && v.Estado != "cancelada")
            .Select(v => new
            {
                v.VentaId,
                v.Fecha,
                v.Total,
                v.Estado,
                v.EstadoPago,
                v.FechaVencimientoPago,
                Pagado = v.Pagos.Where(p => p.Estado == "confirmado").Sum(p => (decimal?)p.Importe) ?? 0m
            })
            .ToListAsync(ct);

        var ventaIds = ventas.Select(v => v.VentaId).ToList();

        var pagoIds = await db.Pagos
            .Where(p => ventaIds.Contains(p.VentaId))
            .Select(p => p.PagoId)
            .ToListAsync(ct);

        var reembolsado = await db.Reembolsos
            .Where(r => r.Estado == "confirmado" && pagoIds.Contains(r.PagoId))
            .SumAsync(r => (decimal?)r.Importe, ct) ?? 0m;

        var detalle = ventas
            .Select(v => new SaldoVentaResponse(
                v.VentaId,
                v.Fecha,
                v.Total,
                v.Pagado,
                v.Total - v.Pagado,
                v.FechaVencimientoPago,
                v.Estado,
                v.EstadoPago))
            .Where(v => v.Saldo > 0)
            .OrderBy(v => v.Fecha)
            .ToList();

        var deudaConfirmadas = detalle.Where(v => v.Estado == "confirmada").Sum(v => v.Saldo);
        var pendientePedidos = detalle.Where(v => v.Estado == "pendiente").Sum(v => v.Saldo);

        var hoy = Reloj.Hoy;

        var credito = await db.CreditosCliente
            .AsNoTracking()
            .Where(c => c.ClienteId == clienteId
                        && c.Estado == "activo"
                        && c.FechaInicio <= hoy
                        && (c.FechaFin == null || c.FechaFin > hoy))
            .OrderByDescending(c => c.FechaInicio)
            .FirstOrDefaultAsync(ct);

        return Resultado<SaldosClienteResponse>.Ok(new SaldosClienteResponse(
            cliente.ClienteId,
            cliente.RazonSocial,
            credito is not null,
            credito?.Limite,
            deudaConfirmadas + pendientePedidos - reembolsado,
            deudaConfirmadas,
            pendientePedidos,
            detalle));
    }

    private static string? Limpio(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
