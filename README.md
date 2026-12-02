# BajoCero API Server

API REST en ASP.NET Core (.NET 10) sobre PostgreSQL, esquema `BajoCero`.
Cubre autenticación y control de acceso, operación interna (compras, producción,
inventario, ventas, pagos, promociones y activos retornables), además de pedidos
web, reservas, logística, reparto, notificaciones y reportes operativos.

> Este proyecto es **solo el servidor de API**: no renderiza vistas ni sirve la web.
> Un cliente web independiente consume estos endpoints JSON.

## Requisitos

- .NET SDK 10.0
- PostgreSQL 15 o superior (probado contra PostgreSQL 18.3 en RDS)

## Configuración

`BajoCero_API_Server/appsettings.json`:

| Clave | Descripción |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | Cadena de conexión a PostgreSQL. La base debe contener el esquema `BajoCero`. |
| `Seed:EjecutarAlIniciar` | Si es `true`, al arrancar se siembran permisos y roles base que falten. |
| `Setup:BootstrapToken` | Token para crear el primer administrador con `POST /api/setup/administrador`. |
| `Notifications:WebhookUrl` | Webhook HTTP para despachar notificaciones y comprobantes pendientes. |
| `Notifications:ApiKey` | Opcional; se envía como bearer token al webhook configurado. |

La cadena de conexión actual apunta a la base `BajoCero` del servidor RDS del
proyecto. Si se recrea la base, el esquema completo está en
[`db/01_schema.sql`](db/01_schema.sql) (63 tablas, restricciones y claves foráneas).

## Puesta en marcha

```bash
cd BajoCeroBackend
dotnet restore
dotnet run --project BajoCero_API_Server
```

- API: <http://localhost:5130>
- OpenAPI: <http://localhost:5130/openapi/v1.json>
- Salud: `GET /api/salud`

### Crear el primer administrador

Con la base vacía no existe ningún empleado. Se crea el primero una sola vez:

```http
POST /api/setup/administrador
Content-Type: application/json

{
  "token": "bajocero-setup-2026",
  "nombreUsuario": "admin",
  "contrasena": "Admin2026!",
  "nombres": "Ana",
  "apellidos": "Quispe",
  "ci": "12345678",
  "correo": "admin@bajocero.bo",
  "telefono": "70000000"
}
```

Después del primer administrador, el endpoint responde `409 setup_ya_realizado`.

## Identificación del actor

Todavía no se usan tokens ni cookies. Cada petición que necesita saber *quién*
la hace envía uno de estos headers:

| Header | Uso |
| --- | --- |
| `X-Empleado-Id: <id>` | Empleado activo. Sus roles y permisos se leen de la base en cada petición. |
| `X-Cliente-Id: <id>` | Cliente activo. |

El middleware valida en **cada** petición que la cuenta siga activa: al desactivar
un empleado, su header deja de funcionar de inmediato (RF03). Cuando se implemente
autenticación real (JWT), este middleware es el único punto a reemplazar.

## Endpoints

Ver la referencia completa en [`docs/API.md`](docs/API.md) y ejemplos ejecutables
en [`BajoCero_API_Server.http`](BajoCero_API_Server/BajoCero_API_Server.http).

| Requisito | Endpoints |
| --- | --- |
| RF04 Inicio de sesión | `POST /api/auth/login`, `GET /api/auth/contexto` |
| RF28 Registro de clientes | `POST /api/clientes/autorregistro`, `POST /api/clientes`, `GET /api/clientes`, `GET /api/clientes/{id}` |
| RF01 Registro de empleados | `POST /api/empleados`, `GET /api/empleados`, `GET /api/empleados/{id}` |
| RF02 Roles y permisos | `GET/POST /api/roles`, `PUT /api/roles/{id}`, `PUT /api/roles/{id}/permisos`, `GET /api/permisos`, `POST/PUT /api/empleados/{id}/roles` |
| RF03 Desactivación de cuentas | `POST /api/empleados/{id}/desactivar`, `POST /api/empleados/{id}/reactivar` |
| RF30 Historial del cliente | `GET /api/clientes/yo/historial[/compras|/pedidos]`, `GET /api/clientes/{id}/historial[...]` |
| RF45–RF56 Catálogo y pedidos web | `/api/pedidos/catalogo`, `/cotizar`, `/api/pedidos`, seguimiento, estados, reservas, cancelación y retiro |
| RF57–RF73 Cobertura y reparto | `/api/logistica/*`, `/api/reparto/entregas/*` |
| RF75–RF76 Notificaciones y comprobantes | `/api/notificaciones/*` y cola vía `Notifications:WebhookUrl` |
| RF77–RF89 Reportes | `/api/reportes/*` (exportación Excel incluida) |
| RF90 Panel | `GET /api/panel` |

## Modelo de seguridad

- Contraseñas con **PBKDF2-SHA256** (210.000 iteraciones, sal de 128 bits), formato
  autodescriptivo `pbkdf2-sha256$iteraciones$sal$hash` en `contrasena_hash`.
- Permisos por código (`clientes.leer`, `roles.asignar`, ...) agrupados en roles.
- Las asignaciones de rol tienen **fechas de vigencia** y nunca se borran: cerrar
  una vigencia solo escribe `fecha_fin` (la fecha fin es **exclusiva**).
- Cada cambio de empleado, rol, permisos, asignación y cliente queda en
  `auditoria` con el valor anterior y el nuevo en `jsonb`.
- Se protegen dos invariantes: el rol `administrador` no puede perder permisos ni
  desactivarse, y no se puede desactivar al último administrador activo.

## Roles base

| Rol | Permisos |
| --- | --- |
| `administrador` | Todos los permisos registrados |
| `gerente` | `empleados.leer`, `empleados.actualizar`, `roles.leer`, `roles.asignar`, `clientes.leer`, `clientes.historial.leer` |
| `vendedor` | `clientes.crear`, `clientes.leer`, `clientes.historial.leer` |

## Despliegue en Render (Docker)

El repositorio incluye `BajoCeroBackend/Dockerfile` y un blueprint `render.yaml`.

1. En Render: **New → Blueprint** y selecciona el repositorio, o **New → Web Service → Docker** con:
   - **Root Directory:** `BajoCeroBackend`
   - **Dockerfile Path:** `./Dockerfile`
   - **Health Check Path:** `/api/salud`
2. Configura las variables de entorno (no subas secretos al repo):
   - `ConnectionStrings__DefaultConnection`: cadena completa a PostgreSQL (`SSL Mode=Require`).
   - `Setup__BootstrapToken`: token para crear el primer administrador.
   - `Seed__EjecutarAlIniciar`: `true` (siembra roles y permisos).
3. El contenedor escucha en `$PORT` (Render lo inyecta) y responde en `/api/salud`.

Recuerda que la instancia de RDS debe aceptar conexiones desde Render (acceso público o
grupo de seguridad correspondiente) y mantener SSL habilitado.

## Estructura

```
BajoCero_API_Server/
├── Common/         ProblemDetails, validación, paginación, reloj, error global
├── Data/           DbContext y entidades mapeadas al esquema BajoCero
├── Features/
│   ├── Auth/       RF04 login y contexto
│   ├── Clientes/   RF28 registro y consulta de clientes
│   ├── Empleados/  RF01/RF03 registro, desactivación y roles del empleado
│   ├── Roles/      RF02 roles y permisos
│   ├── Historial/  RF30 compras y pedidos
│   ├── Pedidos/    RF45–RF56 catálogo, pedidos, reservas y reembolsos
│   ├── Reparto/    RF57–RF73 cobertura, flota, recorridos y entregas
│   ├── Notificaciones/ RF75–RF76 cola de envíos y comprobantes
│   └── Setup/      configuración inicial (primer administrador)
├── Seguridad/      hashing, actor por headers, permisos base
├── Servicios/      auditoría y siembra de seguridad
└── db/             DDL del esquema
```
