using System.Net.Http.Json;
using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Notificaciones;

public sealed class NotificacionServicio(BajoCeroDbContext db, IHttpClientFactory clients, IConfiguration configuration)
{
    public async Task<Resultado<List<object>>> ListarAsync(string? estado, CancellationToken ct)
    {
        var q = db.NotificacionesCliente.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(estado)) q = q.Where(n => n.Resultado == estado.Trim().ToLowerInvariant());
        var rows = await q.OrderByDescending(n => n.FechaHora).Take(250).Select(n => new { n.NotificacionId, n.ClienteId, n.PedidoClienteId, n.Tipo, n.FechaHora, n.Resultado, n.Intentos }).ToListAsync(ct);
        var receipts = await db.EnviosComprobante.AsNoTracking().Where(e => string.IsNullOrWhiteSpace(estado) || e.Resultado == estado.Trim().ToLowerInvariant())
            .OrderByDescending(e => e.FechaHora).Take(250).Select(e => new { e.EnvioId, e.ComprobanteId, e.Canal, e.Destino, e.FechaHora, e.Resultado, e.Intentos }).ToListAsync(ct);
        return Resultado<List<object>>.Ok(rows.Select(x => (object)new { tipoRegistro = "notificacion", x.NotificacionId, x.ClienteId, x.PedidoClienteId, x.Tipo, x.FechaHora, x.Resultado, x.Intentos })
            .Concat(receipts.Select(x => (object)new { tipoRegistro = "comprobante", envioId = x.EnvioId, x.ComprobanteId, x.Canal, x.Destino, x.FechaHora, x.Resultado, x.Intentos })).ToList());
    }

    public async Task<Resultado<object>> ReintentarNotificacionAsync(long id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(configuration["Notifications:WebhookUrl"])) return Resultado<object>.NoDisponible("notificaciones_sin_configurar", "Configura Notifications:WebhookUrl para enviar mensajes.");
        var row = await db.NotificacionesCliente.FirstOrDefaultAsync(n => n.NotificacionId == id, ct);
        if (row is null) return Resultado<object>.NoEncontrado($"No existe la notificación {id}.");
        if (row.Resultado == "enviado") return Resultado<object>.Conflicto("notificacion_ya_enviada", "La notificación ya fue entregada al proveedor configurado.");
        row.Resultado = "pendiente"; await db.SaveChangesAsync(ct);
        await ProcesarNotificacionAsync(row, ct);
        return Resultado<object>.Ok(new { row.NotificacionId, row.Resultado, row.Intentos });
    }

    public async Task<Resultado<object>> ReintentarComprobanteAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(configuration["Notifications:WebhookUrl"])) return Resultado<object>.NoDisponible("notificaciones_sin_configurar", "Configura Notifications:WebhookUrl para enviar comprobantes.");
        var row = await db.EnviosComprobante.FirstOrDefaultAsync(n => n.EnvioId == id, ct);
        if (row is null) return Resultado<object>.NoEncontrado($"No existe el registro de envío {id}.");
        if (row.Resultado == "enviado") return Resultado<object>.Conflicto("comprobante_ya_enviado", "El comprobante ya fue entregado al proveedor configurado.");
        row.Resultado = "pendiente"; await db.SaveChangesAsync(ct);
        await ProcesarComprobanteAsync(row, ct);
        return Resultado<object>.Ok(new { row.EnvioId, row.Resultado, row.Intentos });
    }

    public async Task<int> ProcesarPendientesAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(configuration["Notifications:WebhookUrl"])) return 0;
        var notifications = await db.NotificacionesCliente.Where(n => n.Resultado == "pendiente").OrderBy(n => n.FechaHora).Take(20).ToListAsync(ct);
        var receipts = await db.EnviosComprobante.Where(n => n.Resultado == "pendiente").OrderBy(n => n.FechaHora).Take(Math.Max(0, 20 - notifications.Count)).ToListAsync(ct);
        foreach (var row in notifications) await ProcesarNotificacionAsync(row, ct);
        foreach (var row in receipts) await ProcesarComprobanteAsync(row, ct);
        return notifications.Count + receipts.Count;
    }

    private async Task ProcesarNotificacionAsync(NotificacionCliente row, CancellationToken ct)
    {
        var client = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.ClienteId == row.ClienteId, ct);
        if (client is null) { row.Resultado = "fallido"; row.Intentos++; await db.SaveChangesAsync(ct); return; }
        var (channel, destination) = Destination(client.PreferidoCanal, client.Correo, client.Telefono);
        if (destination is null) { row.Resultado = "fallido"; row.Intentos++; await db.SaveChangesAsync(ct); return; }
        var order = row.PedidoClienteId is null ? null : await db.PedidosCliente.AsNoTracking().FirstOrDefaultAsync(p => p.PedidoClienteId == row.PedidoClienteId, ct);
        var message = new { tipo = row.Tipo, canal = channel, destino = destination, cliente = client.RazonSocial,
            pedidoId = row.PedidoClienteId, estadoPedido = order?.Estado, direccion = order?.DestinoDireccion, enviadoEn = Reloj.Ahora };
        row.Intentos++;
        row.Resultado = await PostAsync(message, ct) ? "enviado" : "fallido";
        await db.SaveChangesAsync(ct);
    }

    private async Task ProcesarComprobanteAsync(EnvioComprobante row, CancellationToken ct)
    {
        var invoice = await db.Facturas.AsNoTracking().Include(f => f.Venta).ThenInclude(v => v.Cliente)
            .FirstOrDefaultAsync(f => f.ComprobanteId == row.ComprobanteId, ct);
        if (invoice is null) { row.Resultado = "fallido"; row.Intentos++; await db.SaveChangesAsync(ct); return; }
        var lines = await db.DetallesVenta.AsNoTracking().Where(d => d.VentaId == invoice.VentaId)
            .Select(d => new { producto = d.Formato.Producto.Nombre, formato = d.Formato.Nombre, d.CantidadPaquetes, d.PrecioUnitarioCobrado, d.DescuentoLinea }).ToListAsync(ct);
        var payload = new { tipo = "comprobante_venta", canal = row.Canal, destino = row.Destino, cliente = invoice.Venta.Cliente.RazonSocial,
            comprobante = new { invoice.Numero, invoice.FechaEmision, invoice.Total, invoice.EstadoPago, productos = lines } };
        row.Intentos++;
        row.Resultado = await PostAsync(payload, ct) ? "enviado" : "fallido";
        await db.SaveChangesAsync(ct);
    }

    private async Task<bool> PostAsync(object payload, CancellationToken ct)
    {
        var url = configuration["Notifications:WebhookUrl"];
        if (string.IsNullOrWhiteSpace(url)) return false;
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
        var apiKey = configuration["Notifications:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey)) request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + apiKey);
        try { using var response = await clients.CreateClient("notifications").SendAsync(request, ct); return response.IsSuccessStatusCode; }
        catch (HttpRequestException) { return false; }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return false; }
    }

    private static (string Channel, string? Destination) Destination(string preferred, string? email, string? phone)
        => preferred.Equals("whatsapp", StringComparison.OrdinalIgnoreCase)
            ? ("whatsapp", string.IsNullOrWhiteSpace(phone) ? null : phone)
            : ("correo", string.IsNullOrWhiteSpace(email) ? null : email);
}

public sealed class NotificacionWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<NotificacionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(configuration["Notifications:WebhookUrl"])) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificacionServicio>().ProcesarPendientesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Fallo al procesar la cola de notificaciones."); }
        }
    }
}
