using BajoCero.Api.Common;
using BajoCero.Api.Data;
using BajoCero.Api.Features.Auth;
using BajoCero.Api.Features.Clientes;
using BajoCero.Api.Features.Empleados;
using BajoCero.Api.Features.Historial;
using BajoCero.Api.Features.Roles;
using BajoCero.Api.Features.Setup;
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

await app.SembrarSeguridadAsync();

app.Run();
