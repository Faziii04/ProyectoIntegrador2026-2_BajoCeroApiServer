# API BajoCero — referencia

Base: `http://localhost:5130`

- Todas las respuestas son JSON.
- Los errores usan [ProblemDetails (RFC 9457)](https://www.rfc-editor.org/rfc/rfc9457) e incluyen un campo `code` estable.
- Las fechas de negocio se serializan como `YYYY-MM-DD` y las marcas de tiempo en UTC (`ISO 8601`).

## Identificación del actor

Aún no hay tokens ni cookies. Los endpoints que necesitan saber quién llama usan:

```
X-Empleado-Id: 1
X-Cliente-Id: 1
```

El actor se valida contra la base en cada petición (cuenta activa + roles vigentes).
Si la cuenta se desactiva, cualquier petición posterior con ese header responde
`403 cuenta_inactiva` (RF03).

---

## RF04 — Inicio de sesión

### `POST /api/auth/login`

Verifica credenciales y que la cuenta esté activa. No emite tokens.

```json
{ "usuario": "admin", "contrasena": "Admin2026!", "tipo": "empleado" }
```

`tipo` es opcional (`empleado` | `cliente`); si se omite se buscan ambos.

Respuesta `200`:

```json
{
  "tipo": "empleado",
  "cuentaId": 1,
  "usuario": "admin",
  "nombre": "Ana Quispe",
  "estado": "activo",
  "ultimoAcceso": "2026-11-05T16:16:26.674765Z",
  "roles": ["administrador"],
  "permisos": ["clientes.crear", "clientes.historial.leer", "clientes.leer"],
  "empleado": { "empleadoId": 1, "nombres": "Ana", "apellidos": "Quispe", "ci": "12345678" },
  "cliente": null
}
```

| Código | HTTP | Cuándo |
| --- | --- | --- |
| `credenciales_invalidas` | 401 | Usuario inexistente o contraseña incorrecta |
| `cuenta_inactiva` | 403 | La cuenta o el empleado/cliente no están activos |
| `usuario_ambiguo` | 409 | El identificador existe como cliente y empleado: enviar `tipo` |

### `GET /api/auth/contexto`

Devuelve el actor resuelto desde los headers (útil para depurar el cliente web).

---

## RF28 — Registro de clientes

Campos comunes: `tipo` (`particular` | `empresa`), `nombreUsuario`, `contrasena`,
`razonSocial`, `ci` (particular), `nit` (empresa), `telefono`, `correo`,
`preferidoCanal`.

### `POST /api/clientes/autorregistro` (público)

Crea `cuenta_cliente` + `cliente` en una sola operación. La cuenta queda activa
(demo sin envío de correos: `verificado_correo = true`).

```json
{
  "tipo": "particular",
  "nombreUsuario": "cliente.demo",
  "contrasena": "Cliente2026!",
  "razonSocial": "Maria Lopez",
  "ci": "55556666",
  "correo": "maria@correo.bo",
  "telefono": "72222222"
}
```

`201` con el cliente creado y `Location: /api/clientes/{id}`.

### `POST /api/clientes` (empleado con `clientes.crear`)

Mismo cuerpo; queda auditado con el empleado que lo registró.

| Código | HTTP | Cuándo |
| --- | --- | --- |
| `usuario_duplicado` | 409 | El identificador ya existe en `cuenta_cliente` o `cuenta_empleado` |
| `identificacion_duplicada` | 409 | Ya existe un cliente con esa CI o NIT |
| `datos_invalidos` | 400 | Falta CI/NIT según el tipo, correo o contraseña inválidos |

### `GET /api/clientes` (`clientes.leer`)

Query: `texto`, `estado`, `tipo`, `pagina`, `tamano`. Respuesta paginada.

### `GET /api/clientes/{id}`

Permitido al propio cliente (`X-Cliente-Id` igual al id) o a un empleado con
`clientes.leer`.

---

## RF01 — Registro de empleados

### `POST /api/empleados` (`empleados.crear`)

```json
{
  "nombreUsuario": "vendedor1",
  "contrasena": "Vende2026!",
  "nombres": "Luis",
  "apellidos": "Mamani",
  "ci": "87654321",
  "telefono": "71111111",
  "correo": "luis@bajocero.bo",
  "ingresoFecha": "2026-11-05",
  "roles": [{ "rolId": 3, "fechaFin": null }]
}
```

- `roles` es obligatorio (al menos uno) y solo acepta roles existentes y activos.
- Crea cuenta + empleado + asignaciones en una transacción.
- `201` con el empleado y el historial de roles.

### `GET /api/empleados` (`empleados.leer`)

Query: `texto`, `estado`, `rolId`, `pagina`, `tamano`.

### `GET /api/empleados/{id}`

Empleado con todos sus roles (vigentes e históricos). Permite consultar el propio.

---

## RF02 — Roles y permisos

### `GET /api/roles` (`roles.leer`)

Lista con `cantidadPermisos` y `empleadosVigentes`.

### `GET /api/roles/{id}` (`roles.leer`)

Incluye los códigos de permiso del rol.

### `POST /api/roles` (`roles.crear`)

```json
{ "nombre": "supervisor", "descripcion": "Supervisa clientes", "permisos": ["clientes.leer"] }
```

El nombre se normaliza a minúsculas y es único.

### `PUT /api/roles/{id}` (`roles.actualizar`)

```json
{ "descripcion": "Supervisión de clientes", "estado": "activo" }
```

### `PUT /api/roles/{id}/permisos` (`roles.actualizar`)

Reemplaza el conjunto de permisos por los códigos indicados.

El rol `administrador` está protegido: no se puede desactivar ni dejar sin permisos
(`409 rol_protegido`), para no bloquear el sistema.

### `GET /api/permisos` (`roles.leer`)

Catálogo de permisos.

### `POST /api/empleados/{id}/roles` (`roles.asignar`)

```json
{ "rolId": 2, "fechaInicio": "2026-11-05", "fechaFin": "2026-12-31" }
```

- `fechaInicio` por defecto es hoy.
- `fechaFin` es **exclusiva**: el rol deja de estar vigente ese día.
- Si se solapa con otra asignación vigente del mismo rol: `409 asignacion_solapada`.
- Si ya existe una asignación del mismo rol y misma fecha de inicio cerrada, se
  reabre (no se puede insertar dos veces por la PK compuesta) y el cambio queda
  auditado.

### `PUT /api/empleados/{id}/roles/{rolId}` (`roles.asignar`)

Cierra la vigencia actual sin borrar la fila:

```json
{ "fechaFin": "2026-11-05" }
```

`fechaFin` por defecto es hoy, por lo que la revocación es inmediata.

### `GET /api/empleados/{id}/roles`

Historial completo con `vigente` calculado (fechas + estado del empleado).

---

## RF03 — Desactivación de cuentas

### `POST /api/empleados/{id}/desactivar` (`empleados.desactivar`)

```json
{ "motivo": "Fin de contrato" }
```

- Pone `empleado.estado = inactivo` y `cuenta_empleado.estado = inactivo`.
- Cierra las asignaciones de rol vigentes (`fecha_fin = hoy`).
- Los registros históricos se conservan; solo cambia el estado.
- El acceso se corta de inmediato: el middleware vuelve a validar el estado en cada
  petición (`403 cuenta_inactiva`).

### `POST /api/empleados/{id}/reactivar`

Reactiva la cuenta. Los roles **no** se restauran automáticamente: deben asignarse
de nuevo con vigencia.

| Código | HTTP | Cuándo |
| --- | --- | --- |
| `operacion_no_permitida` | 409 | El empleado intenta desactivarse a sí mismo |
| `ultimo_administrador` | 409 | Dejaría el sistema sin administradores activos |
| `cuenta_ya_inactiva` / `cuenta_ya_activa` | 409 | Estado ya aplicado |

---

## RF30 — Historial del cliente

### `GET /api/clientes/yo/historial` (`X-Cliente-Id`)

Resumen + últimas 10 compras y 10 pedidos:

```json
{
  "cliente": { "clienteId": 1, "tipo": "particular", "razonSocial": "Maria Lopez" },
  "resumen": {
    "totalCompras": 2,
    "importeTotal": 460.00,
    "saldoPendiente": 280.00,
    "totalPedidos": 2,
    "pedidosCancelados": 1,
    "ultimaCompra": "2026-11-02T16:20:43Z"
  },
  "compras": [ { "ventaId": 2, "productos": [ ... ], "pagos": [ ... ], "factura": null } ],
  "pedidos": [ { "pedidoClienteId": 1, "historial": [ { "estadoNuevo": "confirmado" } ] } ]
}
```

### `GET /api/clientes/yo/historial/compras`

Query: `desde`, `hasta`, `estado`, `pagina`, `tamano`. Cada compra incluye fecha,
productos (formato, presentación, cantidades, precio, importe), factura y pagos.

### `GET /api/clientes/yo/historial/pedidos`

Query: `desde`, `hasta`, `estado`, `pagina`, `tamano`. Cada pedido incluye modalidad,
estado, productos, venta/factura asociada e historial de estados.

### Versiones para empleados

```
GET /api/clientes/{clienteId}/historial
GET /api/clientes/{clienteId}/historial/compras
GET /api/clientes/{clienteId}/historial/pedidos
```

Requieren `clientes.historial.leer`. Un cliente solo puede consultar su propio
historial (`403 acceso_restringido` en caso contrario).

---

## Sistema

### `GET /api/salud`

Estado del servicio y de la base de datos. Devuelve `503` si la base no responde.

### `GET /api/setup/estado`

Indica si ya existe un administrador activo y cuántos roles/permisos hay.

### `POST /api/setup/administrador`

Crea el primer administrador. Requiere `Setup:BootstrapToken` y solo funciona si no
hay un administrador activo.

---

## Códigos de error

| `code` | HTTP | Significado |
| --- | --- | --- |
| `datos_invalidos` | 400 | Falló la validación de campos |
| `solicitud_invalida` | 400 | JSON o parámetro de query mal formado |
| `credenciales_invalidas` | 401 | Usuario/contraseña incorrectos |
| `requiere_empleado` / `requiere_cliente` | 401/403 | Falta el header o el tipo de actor no corresponde |
| `actor_no_valido` | 401 | El id del header no existe |
| `cuenta_inactiva` | 403 | Cuenta desactivada |
| `permiso_insuficiente` | 403 | El rol no incluye el permiso |
| `acceso_restringido` | 403 | Intento de ver datos de otro cliente |
| `no_encontrado` | 404 | El recurso no existe |
| `usuario_duplicado` | 409 | Identificador de acceso repetido |
| `identificacion_duplicada` | 409 | CI/NIT repetido |
| `asignacion_solapada` | 409 | Rol ya vigente en ese rango |
| `rol_protegido` / `ultimo_administrador` | 409 | Reglas de seguridad del sistema |
| `error_interno` | 500 | Error no controlado |

---

## Notas de diseño

- **Sin tokens (por ahora).** El login valida credenciales y devuelve el perfil. El
  cliente web conserva `tipo` + `id` y los envía en los headers. Sustituir esto por
  JWT implica cambiar solo `ActorActualMiddleware`.
- **Vigencia de roles.** `fecha_fin` es exclusiva; `fecha_inicio` es inclusiva.
  `vigente = empleado activo && fecha_inicio <= hoy && (fecha_fin == null || fecha_fin > hoy)`.
- **Historial.** No existe borrado lógico de ventas/pedidos: el historial se arma
  desde `venta`, `detalle_venta`, `factura`, `pago`, `pedido_cliente`,
  `detalle_pedido_cliente` y `historial_estado_pedido`.
- **Auditoría.** Los cambios de clientes, empleados, roles, permisos y asignaciones
  escriben en `auditoria` con `valor_anterior` y `valor_nuevo` (`jsonb`).

---

## Pedidos web, reparto y operación

All employee endpoints below require `X-Empleado-Id` and the permission named in
the endpoint summary. Customer order endpoints require `X-Cliente-Id` and enforce
ownership. Order creation records a destination address and coordinates snapshot;
the schema does not store a separate receiver name/phone snapshot.

### Catalog and orders (RF47–RF56)

| Method and path | Purpose |
| --- | --- |
| `GET /api/pedidos/catalogo?texto=&categoria=&disponibles=` | Public active catalog, stock availability and promotions |
| `POST /api/pedidos/cotizar` | Check stock, delivery coverage, tariff and requested promotions before ordering |
| `POST /api/pedidos` | Create a customer draft (`X-Cliente-Id`) |
| `GET /api/pedidos/{id}` | Customer’s own order or employee with `ventas.leer` |
| `GET /api/pedidos/{id}/seguimiento` | Customer’s own order history and delivery tracking |
| `POST /api/pedidos/{id}/confirmar` | Confirm, reserve FEFO stock and create the pending sale |
| `POST /api/pedidos/{id}/estado` | Employee advances preparation/pickup status (`pedidos.gestionar`) |
| `POST /api/pedidos/{id}/cancelar` | Cancel before dispatch, release reservations and prepare refunds |
| `POST /api/pedidos/{id}/retiro` | Record store pickup and complete the existing sale |
| `GET /api/reembolsos?pedidoId=&estado=` | List refunds (`reportes.leer`) |
| `POST /api/reembolsos` | Create a refund request (`pedidos.gestionar`) |
| `POST /api/reembolsos/{id}/revision` | Approve/reject refund (`pedidos.gestionar`) |

Order request example (line items use package format IDs):

```json
{
  "modalidad": "domicilio",
  "direccionId": 12,
  "lineas": [{ "formatoId": 3, "cantidadPaquetes": 2 }],
  "observaciones": "Portón azul"
}
```

### Coverage, fleet and route execution (RF57–RF73)

`/api/logistica` manages coverage zones (`/zonas`), tariffs (`/tarifas`), vehicles,
drivers (`/repartidores`) and vehicle-driver assignments. Read operations require
`logistica.leer`; create/update/close operations require `logistica.gestionar`.
Route operations use `reparto.ejecutar`. When assigning orders, omit
`optimizarOrden` (or set it to `true`) for the nearest-neighbour proposal; set it
to `false` to persist the dispatcher’s supplied `pedidoIds` order as an adjustment:

```json
{ "pedidoIds": [8, 4, 10], "optimizarOrden": false }
```

```text
POST /api/logistica/recorridos
POST /api/logistica/recorridos/{id}/pedidos
GET  /api/logistica/recorridos/{id}
POST /api/logistica/recorridos/{id}/carga
POST /api/logistica/recorridos/{id}/cierre
GET  /api/reparto/entregas/mias
POST /api/reparto/entregas/{id}/estado
POST /api/reparto/entregas/{id}/confirmar
POST /api/reparto/entregas/{id}/fallida
POST /api/reparto/entregas/{id}/resolver
```

The driver execution identity is currently the employee in `X-Empleado-Id`; it
must have a matching active `repartidor` record. Vehicle loading transfers the
reserved quantities into that vehicle’s inventory location. Route closure
reconciles delivered, returned and missing quantities.

### Reports and dashboard (RF80–RF90)

All report routes require `reportes.leer`; `/api/panel` requires `panel.leer`.

```text
GET /api/reportes/reparto?desde=&hasta=
GET /api/reportes/cobranza?hasta=
GET /api/reportes/activos?clienteId=
GET /api/reportes/promociones?desde=&hasta=
GET /api/reportes/vencimientos?dias=
GET /api/reportes/movimientos?desde=&hasta=&productoId=&insumoId=
GET /api/reportes/compras?desde=&hasta=&proveedorId=
GET /api/reportes/mas-vendidos?desde=&hasta=&ordenarPor=&limite=
GET /api/reportes/cancelaciones?desde=&hasta=
GET /api/reportes/{reporte}/exportar?desde=&hasta=&clienteId=&dias=&productoId=&insumoId=&proveedorId=&ordenarPor=&limite=
GET /api/panel
```

Report exports are `.xlsx` and accept the same report-specific filters shown
above. The top-sellers `ordenarPor` value accepts units or amount. The expiry report defaults to each product’s configured alert window;
`dias` overrides the window for a one-off query.

### Notifications and digital receipts (RF74–RF76)

The worker sends queued messages every 20 seconds when `Notifications:WebhookUrl`
is configured. It POSTs JSON payloads to that webhook; set optional
`Notifications:ApiKey` to send `Authorization: Bearer <key>`. The receiving
provider must return a successful 2xx response. With no webhook configured,
records remain queued. Employee administration requires `notificaciones.gestionar`:

```text
GET  /api/notificaciones?estado=pendiente
POST /api/notificaciones/{id}/reintentar
POST /api/notificaciones/comprobantes/{envioId}/reintentar
```

---
