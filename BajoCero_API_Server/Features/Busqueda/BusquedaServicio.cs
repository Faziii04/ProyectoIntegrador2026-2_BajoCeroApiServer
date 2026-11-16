using BajoCero.Api.Common;
using BajoCero.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BajoCero.Api.Features.Busqueda;

/// <summary>
/// Busqueda transversal de clientes, productos, ventas y pedidos (RF93).
/// El endpoint decide que tipos puede ver el usuario; el servicio solo busca.
/// </summary>
public sealed class BusquedaServicio(BajoCeroDbContext db)
{
    public static readonly string[] TiposValidos = ["clientes", "productos", "ventas", "pedidos"];

    public async Task<Resultado<BusquedaResponse>> BuscarAsync(
        IReadOnlyCollection<string> tiposPermitidos,
        string? texto,
        string? tipos,
        int? limite,
        CancellationToken ct)
    {
        var patron = texto?.Trim();

        if (string.IsNullOrWhiteSpace(patron) || patron.Length < 2)
        {
            return Resultado<BusquedaResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["texto"] = ["Indica al menos 2 caracteres."]
            });
        }

        var tope = limite is null or < 1 ? 10 : Math.Min(limite.Value, 50);

        var solicitados = string.IsNullOrWhiteSpace(tipos)
            ? tiposPermitidos.ToArray()
            : tipos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.ToLowerInvariant())
                .Distinct()
                .ToArray();

        var invalidos = solicitados.Except(TiposValidos).ToList();
        if (invalidos.Count > 0)
        {
            return Resultado<BusquedaResponse>.Invalido(new Dictionary<string, string[]>
            {
                ["tipos"] =
                [
                    $"Tipos invalidos: {string.Join(", ", invalidos)}. Permitidos: {string.Join(", ", TiposValidos)}."
                ]
            });
        }

        var noPermitidos = solicitados.Except(tiposPermitidos).ToList();
        if (noPermitidos.Count > 0)
        {
            return Resultado<BusquedaResponse>.Prohibido("permiso_insuficiente",
                $"No puedes buscar en: {string.Join(", ", noPermitidos)}.");
        }

        var patronMin = patron.ToLowerInvariant();
        var resultados = new List<ResultadoBusquedaResponse>();

        if (solicitados.Contains("clientes"))
        {
            resultados.AddRange(await db.Clientes
                .AsNoTracking()
                .Where(c => c.RazonSocial.ToLower().Contains(patronMin)
                            || (c.Ci != null && c.Ci.ToLower().Contains(patronMin))
                            || (c.Nit != null && c.Nit.ToLower().Contains(patronMin))
                            || (c.Telefono != null && c.Telefono.ToLower().Contains(patronMin)))
                .OrderBy(c => c.RazonSocial)
                .Take(tope)
                .Select(c => new ResultadoBusquedaResponse("cliente", c.ClienteId, c.RazonSocial, c.Ci ?? c.Nit))
                .ToListAsync(ct));
        }

        if (solicitados.Contains("productos"))
        {
            resultados.AddRange(await db.Productos
                .AsNoTracking()
                .Where(p => p.Nombre.ToLower().Contains(patronMin)
                            || p.Categoria.ToLower().Contains(patronMin))
                .OrderBy(p => p.Nombre)
                .Take(tope)
                .Select(p => new ResultadoBusquedaResponse("producto", p.ProductoId, p.Nombre, p.Categoria))
                .ToListAsync(ct));
        }

        if (solicitados.Contains("ventas"))
        {
            var ventaId = int.TryParse(patron, out var numero) ? numero : -1;

            resultados.AddRange(await db.Ventas
                .AsNoTracking()
                .Where(v => v.VentaId == ventaId || v.Cliente.RazonSocial.ToLower().Contains(patronMin))
                .OrderByDescending(v => v.Fecha)
                .Take(tope)
                .Select(v => new ResultadoBusquedaResponse(
                    "venta",
                    v.VentaId,
                    $"Venta {v.VentaId} - {v.Cliente.RazonSocial}",
                    $"{v.Estado} / {v.EstadoPago} / {v.Total}"))
                .ToListAsync(ct));
        }

        if (solicitados.Contains("pedidos"))
        {
            var pedidoId = int.TryParse(patron, out var numeroPedido) ? numeroPedido : -1;

            resultados.AddRange(await db.PedidosCliente
                .AsNoTracking()
                .Where(p => p.PedidoClienteId == pedidoId || p.Cliente.RazonSocial.ToLower().Contains(patronMin))
                .OrderByDescending(p => p.FechaPedido)
                .Take(tope)
                .Select(p => new ResultadoBusquedaResponse(
                    "pedido",
                    p.PedidoClienteId,
                    $"Pedido {p.PedidoClienteId} - {p.Cliente.RazonSocial}",
                    p.Estado))
                .ToListAsync(ct));
        }

        return Resultado<BusquedaResponse>.Ok(new BusquedaResponse(
            patron,
            solicitados,
            resultados.Count,
            resultados.Take(tope * 2).ToList()));
    }
}
