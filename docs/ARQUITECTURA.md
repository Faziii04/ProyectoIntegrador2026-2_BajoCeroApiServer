# BajoCero API — guía del código

Documento de referencia para quien mantenga este proyecto. Explica **cómo está organizado
el código, qué patrones se usan, cómo añadir o migrar un módulo y qué queda pendiente**.

Complementa a [`README.md`](../README.md) (puesta en marcha y despliegue) y a
[`API.md`](API.md) (referencia de endpoints).

---

## 1. Qué es

API REST en **ASP.NET Core (.NET 10)** con EF Core sobre **PostgreSQL** (esquema `BajoCero`).
No renderiza vistas: solo sirve JSON. Un cliente web independiente la consume.

Cubre los 47 requisitos funcionales del Sprint 2 (RF05–RF27, RF29, RF31–RF44, RF74,
RF77–RF79, RF91–RF96) más los módulos de almacenes, formatos y existencias por lote.

---

## 2. Cómo ejecutar

```bash
dotnet restore
dotnet run --project BajoCero_API_Server            # http://localhost:5130
```

- OpenAPI: `/openapi/v1.json`
- Salud: `GET /api/salud`

> **Si `dotnet run` falla con "An Application Control policy has blocked this file"**,
> lanza el DLL directamente:
> `dotnet bin/Debug/net10.0/BajoCero_API_Server.dll --urls http://127.0.0.1:5130`
> (desde la carpeta `BajoCero_API_Server`).

---

## 3. Estructura

```
BajoCero_API_Server/
├── Common/           Result<T>, ProblemDetails, validación, paginación, reloj, errores
├── Data/
│   ├── BajoCeroDbContext.cs      mapeo EF (tablas en snake_case)
│   └── Entities/                 entidades por área
├── Features/         un paquete por módulo funcional
│   ├── Ventas/       Contratos.cs · VentaServicio.cs · VentaEndpoints.cs · CreditoEndpoints.cs
│   ├── Produccion/   ProduccionEndpoints.cs
│   └── …             Clientes, Compras, Inventario, Activos, Promociones, Reportes, …
├── Seguridad/        hashing, actor por headers, catálogo de permisos
├── Servicios/        auditoría y siembra de seguridad
└── db/01_schema.sql  DDL del esquema
```

---

## 4. Arquitectura por capas (el patrón)

Los módulos grandes se dividen en **tres archivos con una responsabilidad cada uno**:

| Archivo | Responsabilidad | Prohibido |
|---|---|---|
| `Contratos.cs` | Records de request/response | lógica, EF, `IResult` |
| `<Modulo>Servicio.cs` | Casos de uso y reglas de negocio | HTTP, `IResult`, `ActorActual` |
| `<Modulo>Endpoints.cs` | Autorizar → delegar → responder | consultas, reglas, transacciones |

### 4.1 El tipo `Resultado<T>`

Los servicios **no devuelven `IResult`** (eso los ataría a HTTP). Devuelven `Resultado<T>`
— el patrón *Result* — definido en [`Common/Resultado.cs`](../BajoCero_API_Server/Common/Resultado.cs):

```csharp
public sealed record Resultado<T>(
    EstadoResultado Estado, T? Valor = default, string? Codigo = null, string? Detalle = null,
    IDictionary<string, string[]>? Errores = null,
    IDictionary<string, object?>? Extra = null, string? Ubicacion = null);
```

Constructores: `Ok`, `Creado`, `NoEncontrado`, `Conflicto`, `Invalido`, `Prohibido`, `NoAutorizado`.
Estados: `Ok, Creado, NoEncontrado, Conflicto, Validacion, Prohibido, NoAutorizado`.

El endpoint lo traduce con `ARespuesta()`:

```csharp
return (await servicio.CrearAsync(actor.Id, peticion, ct)).ARespuesta();
```

Beneficio: la lógica se puede probar sin levantar HTTP, y el contrato de errores
(`ProblemDetails` + `code`) queda en un único lugar.

### 4.2 Flujo de una petición

```
HTTP → Endpoint (ExigirEmpleado → permiso) → Servicio (valida, consulta, audita)
     → Resultado<T> → ARespuesta() → ProblemDetails / JSON
```

El **empleadoId** se pasa como parámetro al servicio; el servicio no conoce
`ActorActual`, que es un concepto HTTP.

### 4.3 Ejemplo mínimo

```csharp
// Endpoints
private static async Task<IResult> ObtenerAsync(int ventaId, ActorActual actor,
    VentaServicio servicio, CancellationToken ct)
{
    if (actor.ExigirEmpleado(Permisos.VentasLeer) is { } denegado) return denegado;
    return (await servicio.ObtenerAsync(ventaId, ct)).ARespuesta();
}

// Servicio
public async Task<Resultado<VentaDetalleResponse>> ObtenerAsync(int ventaId, CancellationToken ct)
{
    var detalle = await ConstruirDetalleAsync(ventaId, ct);
    return detalle is null
        ? Resultado<VentaDetalleResponse>.NoEncontrado($"No existe la venta {ventaId}.")
        : Resultado<VentaDetalleResponse>.Ok(detalle);
}
```

---

## 5. Convenciones y patrones

### Autenticación (temporal, sin JWT)

Cada petición envía `X-Empleado-Id` o `X-Cliente-Id`. `ActorActualMiddleware` valida en
cada request que la cuenta siga activa y carga roles/permisos vigentes. **Migrar a JWT
solo requiere reemplazar `ActorActualMiddleware`.**

### Permisos

`Permisos` (en `Seguridad/Permisos.cs`) es el catálogo de **55 códigos**. Cada endpoint
declara el suyo:

```csharp
if (actor.ExigirEmpleado(Permisos.VentasCrear) is { } denegado) return denegado;
```

`SeguridadSeeder` inserta los permisos que falten y los asigna a los roles base
(`administrador` recibe todos, `gerente` y `vendedor` subconjuntos operativos).
Es **idempotente**: nunca borra ni pisa cambios hechos por usuarios.

### Validación

`Validador` acumula errores por campo y se devuelve como `ValidationProblem`
(`code: datos_invalidos`). No lanza excepciones.

### Errores

Todos los errores son **ProblemDetails (RFC 9457)** con un `code` estable
(`pago_insuficiente`, `existencias_insuficientes`, `venta_ya_confirmada`, …).
Los helpers viven en `Common/ApiResults.cs`.

### Auditoría

Toda mutación llama a `AuditoriaService.RegistrarAsync(entidad, id, INSERT|UPDATE,
anterior, nuevo, empleadoId, clienteId, ct)`. Guarda JSON antes/después en `jsonb`.

### Fechas

Usar **siempre** `Reloj.Hoy` (fecha de negocio) y `Reloj.Ahora` (UTC).
No usar `DateTime.Now` directamente: rompe la coherencia y los tests.

### Paginación

`PaginacionHelper.Normalizar(pagina, tamano)` → `ResultadoPaginado<T>` con metadatos.
Tamaño por defecto 20, máximo 100.

### Transacciones

Operaciones que tocan varias tablas o afectan existencias usan
`await using var transaccion = await db.Database.BeginTransactionAsync(ct);`
con `CommitAsync` / `RollbackAsync` explícitos.

### Consultas EF

- Ordenar y filtrar **sobre la entidad**, y proyectar al final:
  `OrderBy(...).Skip(...).Take(...).Select(...)`. Ordenar sobre un record proyectado
  con subconsultas no se traduce y lanza `InvalidOperationException`.
- Sumas de colecciones vacías: castear a nullable (`Sum(x => (decimal?)x.Importe) ?? 0m`).
- Cargar navegaciones con `Include` **antes** de acceder a ellas.

---

## 6. Estado de la refactorización

Se midió el código antes de empezar: los cuatro archivos más grandes mezclaban routing,
validación, EF y reglas.

| Archivo | Antes | Después |
|---|---|---|
| `Features/Ventas/VentaEndpoints.cs` | 954 | **154** |
| `Features/Ventas/VentaServicio.cs` | — | 791 |
| `Features/Ventas/Contratos.cs` | — | 101 |
| `Common/Resultado.cs` | — | 60 |

**Ventas es el módulo de referencia**: ya usa las tres capas y `Resultado<T>`.

### Estado final: todos los módulos migrados

Todos los endpoints de `Features/` siguen ya el patrón de tres capas. Ningún archivo
`*Endpoints.cs` supera las ~180 líneas; la lógica vive en su `<Modulo>Servicio.cs`.

| Archivo `*Endpoints.cs` | Antes | Ahora |
|---|---|---|
| `Produccion` | 997 | **148** |
| `Ventas` | 954 | **154** |
| `Inventario` | 855 | **146** |
| `Productos` | 720 | **133** |
| `Empleados` | 714 | **155** |
| `Activos` | 692 | **178** |
| `Compras` | 578 | **89** |
| `Promociones` | 458 | **103** |
| `Roles` | 324 | **97** |
| `Clientes` | 354 | **78** |
| `Alertas` | 330 | **58** |
| `Reportes` | 337 | **61** |
| `Insumos` | 315 | **74** |
| `Proveedores` | 314 | **73** |
| `Almacenes` | 250 | **74** |
| `Credito` | 256 | **58** |
| `Setup` | 234 | **25** |
| `Auth` | 231 | **39** |
| `ClienteActualizacion` | 368 | **72** |
| `Busqueda` | 128 | **47** |
| `Auditoria` | 128 | **47** |
| `Historial` | 166 | **140** (ya delegaba en `HistorialClienteService`) |

Servicios registrados en `Program.cs`: `VentaServicio`, `ProduccionServicio`,
`CompraServicio`, `InventarioServicio`, `ActivoServicio`, `ProductoServicio`,
`PromocionServicio`, `InsumoServicio`, `ProveedorServicio`, `AlmacenServicio`,
`AuditoriaServicio`, `AlertaServicio`, `ReporteServicio`,
`ClienteActualizacionServicio`, `CreditoServicio`, `BusquedaServicio`, `SetupServicio`,
`AuthServicio`, `ClienteServicio`, `RolServicio`, `EmpleadoServicio`.

### Sigue pendiente (fuera del alcance de este refactor)

`Data/BajoCeroDbContext.cs` (~747 líneas, más las configuraciones añadidas) sigue siendo
un archivo grande. Puede partirse en clases `IEntityTypeConfiguration<T>` dentro de
`Data/Configurations/`, una por entidad.

`Data/BajoCeroDbContext.cs` (~747 líneas) también puede partirse en
`IEntityTypeConfiguration<T>` por entidad dentro de `Data/Configurations/`.

### Receta para migrar un módulo

1. Crear `<Modulo>/Contratos.cs` y mover ahí **todos** los `record` (mismo namespace:
   no hace falta tocar los `using`).
2. Crear `<Modulo>Servicio.cs` con constructor `(BajoCeroDbContext db, AuditoriaService auditoria)`.
3. Mover cada cuerpo de endpoint al servicio, cambiando `actor.Id` por un parámetro
   `int empleadoId` y `IResult` por `Resultado<T>`.
4. Dejar el endpoint en 3 líneas (permiso → servicio → `ARespuesta()`).
5. Registrar el servicio en `Program.cs`: `builder.Services.AddScoped<XServicio>();`
6. `dotnet build` y probar los mismos casos que ya funcionaban (incluidos los de error).

---

## 7. Cómo añadir un endpoint nuevo

1. **Permiso** (si es nuevo): añadir constante + descripción en `Permisos.Catalogo`
   y asignarlo en `RolesBase.PermisosPorRol`. El seeder lo crea al arrancar.
2. **Contrato** en `Contratos.cs` (record con campos nullable; la validación va aparte).
3. **Servicio**: método que devuelve `Resultado<T>`; validar con `Validador`, consultar,
   mutar en transacción si aplica, auditar.
4. **Endpoint**: `MapGroup`, `WithTags`, `WithSummary`, autorización, `ARespuesta()`.
5. Registrar el grupo en `Program.cs` con `app.MapXEndpoints();`.

---

## 8. Invariantes de negocio (no romper)

- Toda venta tiene cliente; cada pedido genera **como máximo una** venta (`venta.pedido_cliente_id` único).
- Una venta se confirma si está pagada al 100 % **o** si el cliente tiene crédito vigente
  que cubre el saldo. Las ventas de pedido exigen además entrega/retiro.
- **Los saldos no se almacenan**: `saldo = total − pagos confirmados − reembolsos confirmados`.
  Por eso un pago QR pendiente o rechazado **no** reduce la deuda.
- Al confirmar una venta se registra **una única** salida de inventario.
- `stock_lote` cuenta paquetes; disponible = `fisica − reservada − no_apta`.
- Lotes vencidos no se venden; con reservas, se bloquea la entrega y se genera alerta.
- Ajustes no pueden dejar existencias negativas ni bajar del reservado.
- El costo de producción usa el costo promedio ponderado **vigente al consumir**
  (guardado en `consumo_insumo.costo_unitario`), y el costo unitario del lote
  se reparte entre las unidades aprobadas. Si no hay aprobadas, no se calcula costo unitario.
- Recepciones parciales no pueden exceder lo pendiente (evita doble conteo).
- Roles con vigencia: `fecha_fin` es **exclusiva**; no se borran filas, se cierran.
- El rol `administrador` no puede perder permisos ni desactivarse.

---

## 9. Seguridad — pendientes conocidos

1. **La contraseña de la base RDS está en `appsettings.json` y versionada en Git.**
   Rotarla y moverla a user-secrets / variables de entorno. Purgar del historial.
2. No hay autenticación real: cualquiera con un `X-Empleado-Id` válido actúa como ese empleado.
3. CORS abierto a cualquier origen; ajustar antes de producción.

---

## 10. Deuda técnica y próximos pasos

- Migrar los módulos listados en §6 al patrón de tres capas.
- Partir `BajoCeroDbContext` en configuraciones por entidad.
- Añadir proyecto de tests (`xUnit`) — hoy la verificación es manual contra la BD.
- `QuerySplittingBehavior.SplitQuery` para las consultas con varios `Include` de colecciones
  (EF avisa con `MultipleCollectionIncludeWarning`).
- RF39 no guarda el valor de reposición **histórico** por préstamo: `prestamo_activo` no
  tiene columna; solo se conserva en `cargo_reposicion.importe`.
- `pago.medio` es `varchar(10)`: `"transferencia"` no cabe; usar `efectivo, qr, tarjeta, credito, otro`.
- RF95 (confirmación de operaciones sensibles) es comportamiento de UI: el backend ya
  exige la llamada explícita, pero el diálogo lo implementa el frontend.

---

## 11. Mapa rápido RF → código

| RF | Archivo |
|---|---|
| RF06/07 | `Features/Proveedores/ProveedorEndpoints.cs` |
| RF08/09 | `Features/Insumos/InsumoEndpoints.cs` |
| RF10/11 | `Features/Compras/CompraEndpoints.cs` |
| RF12–RF18 | `Features/Produccion/ProduccionEndpoints.cs` |
| RF19/20, RF102 | `Features/Productos/ProductoEndpoints.cs` |
| RF21–RF27, RF103/104 | `Features/Inventario/InventarioEndpoints.cs` |
| RF29 | `Features/Clientes/ClienteActualizacionEndpoints.cs` |
| RF31–RF37, RF74, RF92 | `Features/Ventas/*` |
| RF39–RF41, RF105 | `Features/Activos/ActivoEndpoints.cs` |
| RF42–RF44 | `Features/Promociones/PromocionEndpoints.cs` |
| RF77–RF79 | `Features/Reportes/ReporteEndpoints.cs` |
| RF91 | `Features/Alertas/AlertaEndpoints.cs` |
| RF93 | `Features/Busqueda/BusquedaEndpoints.cs` |
| RF96 | `Features/Auditoria/AuditoriaEndpoints.cs` |
| RF01–RF04, RF28, RF30 | `Features/{Empleados,Roles,Auth,Clientes,Historial}` (Sprint 1) |
