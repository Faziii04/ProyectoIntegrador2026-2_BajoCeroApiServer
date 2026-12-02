using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Features.Activos;
using BajoCero.Api.Features.Almacenes;
using BajoCero.Api.Features.Alertas;
using BajoCero.Api.Features.Auditoria;
using BajoCero.Api.Features.Auth;
using BajoCero.Api.Features.Busqueda;
using BajoCero.Api.Features.Clientes;
using BajoCero.Api.Features.Compras;
using BajoCero.Api.Features.Empleados;
using BajoCero.Api.Features.Historial;
using BajoCero.Api.Features.Insumos;
using BajoCero.Api.Features.Inventario;
using BajoCero.Api.Features.Productos;
using BajoCero.Api.Features.Produccion;
using BajoCero.Api.Features.Promociones;
using BajoCero.Api.Features.Pedidos;
using BajoCero.Api.Features.Reparto;
using BajoCero.Api.Features.Notificaciones;
using BajoCero.Api.Features.Proveedores;
using BajoCero.Api.Features.Reportes;
using BajoCero.Api.Features.Roles;
using BajoCero.Api.Features.Setup;
using BajoCero.Api.Features.Ventas;
using BajoCero.Api.Seguridad;
using BajoCero.Api.Servicios;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);





var cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexion 'DefaultConnection' en appsettings.json.");

builder.Services.AddDbContext<BajoCeroDbContext>(opciones =>
    opciones.UseNpgsql(cadenaConexion));

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddScoped<ActorActual>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<HistorialClienteService>();
builder.Services.AddScoped<VentaServicio>();
builder.Services.AddScoped<ProduccionServicio>();
builder.Services.AddScoped<CompraServicio>();
builder.Services.AddScoped<InventarioServicio>();
builder.Services.AddScoped<ActivoServicio>();
builder.Services.AddScoped<ProductoServicio>();
builder.Services.AddScoped<PromocionServicio>();
builder.Services.AddScoped<InsumoServicio>();
builder.Services.AddScoped<ProveedorServicio>();
builder.Services.AddScoped<AlmacenServicio>();
builder.Services.AddScoped<AuditoriaServicio>();
builder.Services.AddScoped<AlertaServicio>();
builder.Services.AddScoped<ReporteServicio>();
builder.Services.AddScoped<ReporteExtendidoServicio>();
builder.Services.AddScoped<ClienteActualizacionServicio>();
builder.Services.AddScoped<CreditoServicio>();
builder.Services.AddScoped<BusquedaServicio>();
builder.Services.AddScoped<SetupServicio>();
builder.Services.AddScoped<AuthServicio>();
builder.Services.AddScoped<ClienteServicio>();
builder.Services.AddScoped<RolServicio>();
builder.Services.AddScoped<EmpleadoServicio>();
builder.Services.AddScoped<PedidoServicio>();
builder.Services.AddScoped<RepartoServicio>();
builder.Services.AddScoped<NotificacionServicio>();
builder.Services.AddHttpClient("notifications", client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHostedService<NotificacionWorker>();
builder.Services.AddScoped<SeguridadSeeder>();
builder.Services.AddSingleton<GeneradorHash>();

builder.Services.AddExceptionHandler<ManejadorErroresGlobal>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddCors(opciones => opciones.AddDefaultPolicy(politica =>
    politica.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();


app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseMiddleware<ActorActualMiddleware>();

app.MapOpenApi();

app.MapGet("/api/salud", async (BajoCeroDbContext db, CancellationToken ct) =>
{
    try
    {
        var conexion = db.Database.GetDbConnection();
        if (conexion.State != System.Data.ConnectionState.Open)
        {
            await conexion.OpenAsync(ct);
        }

        await using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT version()";
        var version = (string?)await comando.ExecuteScalarAsync(ct) ?? "desconocida";

        return Results.Ok(new
        {
            estado = "ok",
            baseDatos = conexion.Database,
            esquema = "BajoCero",
            servidor = version
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            estado = "error",
            baseDatos = "no disponible",
            detalle = ex.GetBaseException().Message
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.WithTags("Sistema")
.WithSummary("Estado del servicio y de la base de datos");

app.MapAuthEndpoints();
app.MapClienteEndpoints();
app.MapHistorialEndpoints();
app.MapEmpleadoEndpoints();
app.MapRolEndpoints();
app.MapSetupEndpoints();
app.MapProveedorEndpoints();
app.MapAlmacenEndpoints();
app.MapInsumoEndpoints();
app.MapProductoEndpoints();
app.MapCompraEndpoints();
app.MapProduccionEndpoints();
app.MapInventarioEndpoints();
app.MapAlertaEndpoints();
app.MapVentaEndpoints();
app.MapCreditoEndpoints();
app.MapActivoEndpoints();
app.MapPromocionEndpoints();
app.MapClienteActualizacionEndpoints();
app.MapReporteEndpoints();
app.MapBusquedaEndpoints();
app.MapAuditoriaEndpoints();
app.MapPedidoEndpoints();
app.MapRepartoEndpoints();
app.MapReporteExtendidoEndpoints();
app.MapNotificacionEndpoints();

await app.SembrarSeguridadAsync();

app.Run();
