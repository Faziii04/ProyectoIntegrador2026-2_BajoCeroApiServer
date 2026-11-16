# Bajo Cero: full project scope

University project. Proposed integrated information system for Bajo Cero, a company in Sucre, Bolivia that produces and sells purified water and ice.
Requirement texts are in Spanish, the rest of the document in English.

**Status of this document:** consolidates the 96 approved requirements, the rewordings and the 11 new requirements we agreed on, the nonfunctional requirements, the data model decisions and the sprint plan.

---

## 1. Summary

| Item | Value |
|---|---|
| Functional requirements | 107 (96 approved + 11 new, RF97 to RF107) |
| Nonfunctional requirements | 10 |
| Tables in the data model | 62 |
| Sprint 1 (done) | 6 requirements: RF01 to RF04, RF28, RF30 |
| Sprint 2 | 47 approved + 10 new requirements |
| Sprint 3 | 43 approved + 1 new requirement |

**Numbering.** The new requirements are numbered RF97 to RF107 and placed inside their area, so every RF number from the sprint plan and the Jira tasks stays valid. Renumber only at the very end.

## 2. Objective

Centralize the company's information in one system covering suppliers, supplies, production, products, inventory, customers, sales, payments, online orders, deliveries, vehicles, drivers and reports. It includes a customer website, a mobile app for drivers, notifications and audit records.

## 3. Scope

### 3.1 In scope

| Module | Requirements |
|---|---|
| Accounts, roles and permissions | RF01 to RF05, RF97 to RF100, RF107 |
| Suppliers, purchases and supplies | RF06 to RF11 |
| Production and costs | RF12 to RF18 |
| Products, almacenes, pack formats and inventory | RF19 to RF27, RF101 to RF104 |
| Customers | RF28 to RF30 |
| Sales, payments, credit, loaned assets | RF31 to RF41, RF105 |
| Promotions | RF42 to RF44 |
| Website, orders and reservations | RF45 to RF56 |
| Delivery zones and shipping costs | RF57 to RF59 |
| Vehicles and drivers | RF60 to RF63, RF106 |
| Route planning and delivery | RF64 to RF73 |
| Facturas and notifications | RF74 to RF76 |
| Reports | RF77 to RF89 |
| Dashboard, alerts and interface | RF90 to RF95 |
| Audit | RF96 |

### 3.2 Out of scope

- Human resources beyond user accounts: training, motivation, performance evaluation.
- Vehicle maintenance, fuel and repair records.
- Sale refunds and returns of sold products (set aside for now). Refunds for cancelled orders are in scope (RF38).
- Individual tracking of each physical pack. Traceability is by lot and pack format.
- Legal electronic invoicing with the tax authority. The **factura** here is the system's digital document.
- Several users logging in for one company client. Each client has one account.
- Naming a specific route-optimization provider in the requirements.
- Nonfunctional categories removed by decision: usability, compatibility, maintainability and scalability.

### 3.3 Actors

| Actor | Description |
|---|---|
| Employees | Identified by CI, with roles and permissions. Includes administrative staff, warehouse, production, sales and drivers. The exact roles are still to be defined |
| Clients | Individuals (identified by CI) and companies (system-generated id). Every client has a razón social and NIT |
| External services | Route optimization, email and WhatsApp sending |

---

## 4. Functional requirements

Each line ends with its sprint: **S1** done, **S2**, **S3**. Requirements marked *(reworded)* differ from the approved text. Those marked *(new)* were added by us.

### Usuarios y control de acceso

**RF01. Registro de empleados:** El sistema registra las cuentas de los empleados, identificados por su cédula de identidad (CI), con sus datos personales, de contacto y fecha de ingreso, y les asigna los roles indicados por un usuario autorizado. *S1, reworded: adjust what was built*

**RF02. Gestión de roles y permisos:** El sistema registra y actualiza los roles, sus permisos y las asignaciones de roles a los empleados, conservando el historial y las fechas de vigencia de las asignaciones. *S1, reworded: adjust what was built*

**RF03. Desactivación de cuentas:** El sistema desactiva las cuentas de empleados cuando un usuario autorizado lo solicita, impide nuevos accesos e invalida sus sesiones activas, conservando los registros históricos. *S1*

**RF04. Inicio de sesión:** El sistema verifica las credenciales de clientes y empleados y autoriza el inicio de sesión únicamente cuando son válidas y la cuenta está activa. *S1*

**RF05. Verificación de permisos:** El sistema presenta a cada empleado únicamente las funciones correspondientes a los roles vigentes que posee, verifica sus permisos antes de ejecutar una operación restringida y rechaza la operación cuando no cuenta con autorización. *S2, reworded*

**RF97. Actualización de empleados:** El sistema actualiza los datos personales, de contacto y el estado de los empleados cuando un usuario autorizado registra cambios, conservando sus registros históricos. *S2, new*

**RF98. Activación de cuentas de clientes:** El sistema activa la cuenta de un cliente registrado internamente cuando el cliente confirma su correo electrónico y establece su contraseña desde el sitio web, y rechaza el inicio de sesión mientras la cuenta esté pendiente de activación. *S2, new*

**RF99. Desactivación de cuentas de clientes:** El sistema desactiva la cuenta de un cliente a solicitud del propio cliente o de un usuario autorizado, impide nuevos accesos y conserva su historial de pedidos y ventas. *S2, new*

**RF100. Fotos de perfil:** El sistema registra y presenta la foto de perfil de cada cuenta de empleado y de cliente mediante el enlace a la imagen. *S2, new*

**RF107. Contraseña:** El sistema cambia la contraseña de una cuenta cuando su titular la modifica, y restablece el acceso cuando el titular lo solicita mediante su correo electrónico verificado. *S2, new, pending decision*

### Proveedores, compras e insumos

**RF06. Registro de proveedores:** El sistema registra proveedores con su razón social, identificación, dirección, teléfonos y datos de contacto. *S2*

**RF07. Actualización de proveedores:** El sistema actualiza la información y el estado de los proveedores cuando un empleado autorizado registra cambios, conservando las compras asociadas. *S2*

**RF08. Registro de insumos:** El sistema registra insumos con su nombre, descripción, unidad de medida, imagen y nivel mínimo de existencias, y controla sus existencias por almacén. *S2, reworded*

**RF09. Actualización de insumos:** El sistema actualiza la información y el estado de los insumos sin modificar directamente sus existencias ni sus movimientos históricos. *S2*

**RF10. Registro de compras:** El sistema registra las compras de insumos, indicando el proveedor, la fecha, los insumos solicitados, las cantidades y los costos unitarios y totales. *S2*

**RF11. Recepción de compras:** El sistema registra las recepciones totales o parciales de una compra, indicando el almacén de destino de cada insumo recibido, incrementa las existencias por las cantidades recibidas y actualiza las cantidades pendientes, evitando contabilizar una misma recepción más de una vez. *S2, reworded*

### Producción y costos

**RF12. Definición de insumos por producto:** El sistema registra los insumos y las cantidades necesarias para fabricar una unidad de cada producto y calcula los insumos requeridos para una orden de producción. *S2*

**RF13. Registro de órdenes de producción:** El sistema registra las órdenes de producción, indicando el producto, la cantidad planificada, la fecha de creación y el estado inicial, y conserva las cantidades de insumos previstas para su elaboración. *S2, reworded*

**RF14. Validación del inicio de producción:** El sistema verifica las existencias de los insumos requeridos antes de iniciar una orden de producción, impide su inicio cuando alguno es insuficiente y genera una alerta con el insumo y la cantidad faltante. *S2*

**RF15. Registro del consumo de insumos:** El sistema registra los insumos utilizados en una orden de producción y los descuenta del almacén de origen indicado, impidiendo consumos superiores a las existencias disponibles. *S2, reworded*

**RF16. Registro de resultados de producción:** El sistema registra, por cada lote de una orden de producción, las cantidades obtenidas, aprobadas y rechazadas o perdidas, con una o más pérdidas indicando su motivo y cantidad, y registra la fecha de finalización de la orden. *S2, reworded*

**RF17. Ingreso de productos terminados:** El sistema registra uno o más lotes por cada orden de producción, cada uno con un código único y su fecha de elaboración, y exige la fecha de vencimiento para los productos sujetos a este control. Cuando un empleado autorizado confirma la finalización de la orden, ingresa al inventario las unidades aprobadas de cada lote, distribuidas por formato de empaque y almacén, evitando contabilizar el mismo ingreso más de una vez. *S2, reworded*

**RF18. Cálculo de costos y ganancia bruta:** El sistema calcula el costo de producción de una orden con las cantidades consumidas y el costo promedio ponderado vigente de cada insumo al registrar su consumo, y asigna a todos sus lotes el mismo costo unitario, resultante de dividir ese costo entre las unidades aprobadas de la orden. Calcula la ganancia bruta de los productos vendidos a partir de su importe neto y el costo unitario histórico de su lote. Cuando la orden no tiene unidades aprobadas, presenta el costo consumido como pérdida de producción sin calcular un costo unitario. *S2, reworded*

### Productos e inventario

**RF19. Registro de productos:** El sistema registra productos con su nombre, descripción, categoría, presentación, unidad de venta, peso unitario, precio unitario, imagen y nivel mínimo de existencias. Identifica los productos sujetos a vencimiento y los asociados a envases retornables. *S2, reworded*

**RF20. Actualización de productos:** El sistema actualiza la información, el precio y el estado de los productos sin modificar directamente sus existencias ni los precios registrados en ventas anteriores. *S2*

**RF101. Gestión de almacenes:** El sistema registra y actualiza los almacenes donde se guardan los insumos y los productos terminados, indicando su nombre, tipo y estado. *S2, new*

**RF102. Formatos de empaque:** El sistema registra y actualiza los formatos de empaque de cada producto, indicando su nombre, las unidades que contiene, su peso y su precio cuando difieren de los valores por unidad, y su estado. *S2, new*

**RF103. Existencias por lote y formato:** El sistema controla las existencias de los productos terminados por lote, formato de empaque y almacén, diferenciando las cantidades físicas, reservadas y no aptas para la venta. *S2, new*

**RF104. Conversión de formatos:** El sistema registra la conversión de paquetes de un formato a otro dentro de un mismo lote cuando un empleado autorizado abre paquetes, descontando los paquetes abiertos y aumentando las unidades del formato menor. *S2, new, optional*

**RF21. Alertas de productos con existencias mínimas:** El sistema genera una alerta administrativa cuando las unidades disponibles para la venta de un producto terminado, sumadas entre todos sus lotes, formatos y almacenes, son iguales o inferiores al mínimo establecido. *S2, reworded*

**RF22. Alertas de insumos con existencias mínimas:** El sistema genera una alerta administrativa cuando las existencias disponibles de un insumo, sumadas entre todos los almacenes, son iguales o inferiores al mínimo establecido. *S2, reworded*

**RF23. Ajustes de inventario:** El sistema registra los ajustes confirmados por un empleado autorizado sobre las existencias de un insumo en un almacén o de un lote por formato y almacén, actualiza las existencias y conserva la cantidad anterior, la cantidad resultante, el motivo, la fecha y el responsable. Rechaza ajustes que generen existencias negativas o afecten unidades reservadas sin resolver previamente las reservas. *S2, reworded*

**RF24. Alertas de vencimiento:** El sistema genera alertas de lotes próximos a vencer según sus fechas de vencimiento y el plazo de anticipación configurado para cada producto. *S2*

**RF25. Exclusión de lotes vencidos:** El sistema excluye de nuevas reservas y ventas los productos de lotes cuya fecha de vencimiento sea anterior a la fecha actual y los marca como no aptos para la venta. Cuando un lote vencido tiene reservas, bloquea su entrega y genera una alerta para resolverlas. *S2, reworded*

**RF26. Selección de lotes:** El sistema selecciona para las reservas y salidas los lotes disponibles con la fecha de vencimiento más próxima y excluye los vencidos. Para productos sin vencimiento, prioriza los lotes con fecha de elaboración más antigua. Cuando un lote no cubre la cantidad solicitada, completa la cantidad con el siguiente lote según el mismo criterio. *S2, reworded*

**RF27. Registro de movimientos de inventario:** El sistema registra cada movimiento de insumos y productos terminados, indicando su tipo (recepción, consumo, producción, venta, pérdida, ajuste, traslado entre almacenes o conversión de formato), cantidad, fecha, lote y formato cuando corresponda, almacén de origen o destino, motivo, responsable y operación asociada. *S2, reworded*

### Clientes

**RF28. Registro de clientes:** El sistema registra clientes particulares y empresas mediante registro interno o autorregistro web. Identifica a los particulares por su CI y asigna a las empresas un identificador generado por el sistema, solicita la razón social y el NIT de todos los clientes, e impide registrar dos clientes con la misma CI o dos cuentas con el mismo nombre de usuario. Cuando el registro es interno, la cuenta queda pendiente de activación. *S1, reworded: adjust what was built*

**RF29. Actualización de clientes:** El sistema actualiza los datos del cliente, sus datos de facturación y sus direcciones de entrega guardadas cuando el cliente modifica su propia cuenta o interviene un empleado autorizado, sin alterar los datos ya registrados en pedidos y facturas anteriores. *S2, reworded*

**RF30. Historial del cliente:** El sistema presenta el historial de compras y pedidos de cada cliente, incluyendo fechas, productos, importes, pagos y estados. El cliente consulta únicamente su propia información. *S1*

### Ventas, pagos, créditos y activos retornables

**RF31. Registro de ventas:** El sistema registra ventas directas, que requieren un cliente registrado, y crea una venta pendiente por cada pedido confirmado, conservando el cliente, los productos con su lote y formato de empaque, las cantidades, los precios, los descuentos, el costo de envío y el importe total. Impide crear más de una venta para el mismo pedido. *S2, reworded*

**RF32. Confirmación de ventas y salida de existencias:** El sistema confirma una venta directa cuando está pagada en su totalidad con pagos confirmados o cuando el cliente tiene un crédito vigente que cubre el saldo pendiente. Para ventas provenientes de pedidos, exige además la entrega o el retiro de los productos. Al confirmar la venta, registra una única salida de inventario y consume la reserva correspondiente cuando exista. *S2, reworded*

**RF33. Registro de pagos:** El sistema registra pagos totales o parciales asociados a una venta, incluso cuando está pendiente, indicando el importe, la fecha, el medio, el estado y el responsable. Determina el estado de pago utilizando los pagos confirmados y los reembolsos asociados. *S2*

**RF34. Registro de comprobantes QR:** El sistema adjunta la imagen del comprobante que presenta el cliente o un empleado autorizado para un pago QR asociado a una venta, y mantiene el pago pendiente de revisión hasta su confirmación o rechazo. *S2, reworded*

**RF35. Revisión de pagos QR:** El sistema registra la confirmación o el rechazo de pagos QR realizada por un empleado autorizado, junto con la fecha, el responsable y el motivo del rechazo. Los pagos pendientes o rechazados no reducen el saldo adeudado. *S2*

**RF36. Autorización de crédito:** El sistema registra la habilitación o suspensión del crédito de cada cliente, sus condiciones de pago y el responsable de la autorización. Rechaza la confirmación de ventas con deuda cuando el cliente no tiene crédito vigente o incumple las condiciones autorizadas. *S2*

**RF37. Actualización de saldos:** El sistema actualiza el saldo de cada venta y la deuda total del cliente cuando se confirman ventas, pagos o reembolsos. Diferencia los importes pendientes de pedidos aún no entregados de las deudas correspondientes a ventas confirmadas. *S2*

**RF38. Reembolsos por cancelación:** El sistema registra los reembolsos de pedidos cancelados con pagos confirmados, vinculándolos con los pagos originales e indicando importe, medio, estado, fecha y responsable. Impide reembolsar un importe superior al pago confirmado disponible. *S3*

**RF39. Entrega de activos prestados:** El sistema registra los botellones retornables y dispensers entregados en préstamo a cada cliente, ya sea al confirmarse una entrega o en el local, indicando el tipo de activo, la cantidad, la fecha, el valor unitario de reposición vigente en ese momento, que se conserva sin cambios, y el plazo de devolución cuando corresponda. *S2, reworded*

**RF40. Devolución de activos prestados:** El sistema registra las devoluciones de botellones y dispensers, actualiza las cantidades pendientes del cliente e indica el estado de los activos recibidos. Rechaza devoluciones superiores al saldo pendiente sin una regularización autorizada. *S2*

**RF41. Reposición de activos no devueltos:** El sistema identifica préstamos vencidos y registra las pérdidas o faltas de devolución confirmadas por un empleado autorizado. Genera los cargos de reposición y registra sus cobros, conservando el vínculo con el préstamo e impidiendo cargos duplicados por las mismas unidades. *S2*

**RF105. Tipos de activos prestables:** El sistema registra y actualiza los tipos de activos que se prestan a los clientes, como botellones y dispensers, con su valor de reposición vigente y su estado. *S2, new*

### Promociones

**RF42. Gestión de promociones:** El sistema registra y actualiza promociones con su nombre, descripción, productos incluidos, descuento, condiciones de aplicación, período de vigencia y reglas de combinación. *S2*

**RF43. Aplicación de promociones:** El sistema verifica la vigencia y las condiciones de las promociones antes de confirmar una venta o pedido, calcula los descuentos correspondientes y rechaza combinaciones no autorizadas o descuentos que produzcan importes negativos. *S2*

**RF44. Historial de promociones aplicadas:** El sistema conserva las promociones, las condiciones y los descuentos aplicados a cada venta, aunque posteriormente se modifique la promoción. *S2*

### Sitio web, pedidos y reservas

**RF45. Catálogo web:** El sistema presenta los productos habilitados para su comercialización con sus descripciones, presentaciones, imágenes, formatos de empaque con sus precios, disponibilidad y promociones vigentes. *S3, reworded*

**RF46. Búsqueda de productos:** El sistema busca y filtra los productos del catálogo según el nombre, la categoría y la disponibilidad seleccionados por el usuario. *S3*

**RF47. Registro de pedidos web:** El sistema registra los pedidos realizados por los clientes desde el sitio web, incluyendo los productos en sus formatos de empaque, las cantidades, la fecha y la modalidad de entrega a domicilio o retiro en el local. *S3, reworded*

**RF48. Datos de entrega:** El sistema registra en cada pedido a domicilio la dirección, la ubicación geográfica, las referencias, el barrio y el contacto de recepción, tomándolos de una dirección guardada del cliente o ingresados en ese momento, y verifica que los datos obligatorios estén completos. Estos datos permanecen sin cambios aunque el cliente edite después sus direcciones guardadas. *S3, reworded*

**RF49. Resumen del pedido:** El sistema presenta al cliente, antes de confirmar el pedido, los productos, las cantidades, los precios unitarios, los descuentos, el costo de envío, el importe total y la modalidad de entrega. *S3*

**RF50. Validación del pedido:** El sistema verifica las existencias disponibles de cada formato solicitado, la información obligatoria y la cobertura de entrega antes de confirmar un pedido. Cuando alguna condición no se cumple, informa la causa e impide su confirmación. *S3, reworded*

**RF51. Reserva de existencias:** El sistema reserva las unidades necesarias, por lote y formato de empaque, al confirmar un pedido e impide asignarlas a otras operaciones. *S3, reworded*

**RF52. Liberación de reservas:** El sistema libera las reservas de un pedido cancelado y habilita nuevamente las unidades que permanecen físicamente disponibles y aptas para la venta, sin registrar devoluciones de productos que no hayan salido del inventario. *S3*

**RF53. Cancelación de pedidos:** El sistema cancela un pedido a solicitud del cliente o de un empleado autorizado antes de su despacho o retiro, registra el motivo y quién lo canceló, cancela la venta pendiente y libera sus reservas. Cuando existen pagos confirmados, registra el importe pendiente de reembolso. *S3, reworded*

**RF54. Estados de los pedidos:** El sistema actualiza los pedidos durante su confirmación y preparación y, según la modalidad, su despacho y entrega o disponibilidad para retiro y retiro realizado. Registra las cancelaciones y el historial de cambios, e impide transiciones incompatibles con el estado actual. *S3*

**RF55. Retiro en el local:** El sistema registra el retiro de un pedido cuando un empleado autorizado confirma la entrega al cliente, indicando la fecha, la hora y el responsable, y verifica que la venta cumpla la condición de pago o crédito definida al confirmar ventas. *S3, reworded*

**RF56. Vinculación entre pedido y venta:** El sistema vincula el pedido con su venta pendiente, sus pagos anticipados y sus movimientos de inventario. Al registrar la entrega o el retiro, completa la venta existente sin crear otra operación de venta. *S3*

### Zonas de cobertura y costos de envío

**RF57. Gestión de zonas de cobertura:** El sistema registra y actualiza las zonas de entrega, identificadas por barrio o sector, y su estado activo o inactivo. *S3, reworded*

**RF58. Gestión de tarifas:** El sistema registra y actualiza las tarifas de envío por zona y conserva los costos aplicados a los pedidos ya confirmados. *S3*

**RF59. Validación de cobertura y cálculo de envío:** El sistema determina si la dirección de entrega pertenece a una zona de cobertura activa, según el barrio seleccionado, y aplica su tarifa antes de confirmar el pedido. Cuando el barrio no pertenece a una zona activa, bloquea la entrega a domicilio e informa sobre la alternativa de retiro en el local. *S3, reworded*

### Vehículos y repartidores

**RF60. Registro de vehículos:** El sistema registra los vehículos con su placa, marca, modelo, capacidad de carga, estado operativo y fecha de vencimiento del Seguro Obligatorio de Accidentes de Tránsito (SOAT). *S3*

**RF61. Actualización de vehículos:** El sistema actualiza la información y el estado operativo de los vehículos y determina su disponibilidad considerando las asignaciones vigentes, el estado operativo y la vigencia del SOAT. *S3*

**RF62. Gestión de repartidores:** El sistema registra y actualiza los datos de identificación, contacto, licencia de conducir y estado de los repartidores, los vincula con sus cuentas de empleado y conserva su historial operativo. *S3, reworded*

**RF63. Asignación de vehículos:** El sistema asigna vehículos disponibles a repartidores activos, registra el inicio y la finalización de cada asignación e impide asignaciones simultáneas del mismo vehículo a diferentes repartidores o de varios vehículos al mismo repartidor. *S3*

**RF106. Zonas de operación de los repartidores:** El sistema registra y actualiza las zonas de cobertura en las que opera cada repartidor. *S3, new*

### Planificación de rutas y ejecución del reparto

**RF64. Asignación de pedidos a reparto:** El sistema asigna pedidos pendientes a vehículos y repartidores disponibles que operan en la zona de entrega, considerando las reservas y la capacidad de carga. Calcula el peso de los productos según el formato de empaque e impide superar la capacidad del vehículo. *S3, reworded*

**RF65. Propuesta de rutas:** El sistema envía a un servicio externo de optimización de rutas los destinos de las entregas asignadas a un recorrido y el punto de salida, y registra el orden de paradas obtenido. Un repartidor puede tener más de un recorrido por día. *S3, reworded*

**RF66. Consulta móvil de entregas:** El sistema presenta al repartidor su vehículo, recorrido, orden de paradas y entregas asignadas, incluyendo los datos del cliente, contacto, dirección, productos, cantidades y saldo pendiente. *S3*

**RF67. Actualización del estado de entrega:** El sistema registra los cambios de una entrega a en camino o en atención realizados por el repartidor, junto con la fecha y hora, y verifica que correspondan a su recorrido y a una transición válida. Conserva el historial de estados de cada entrega. *S3, reworded*

**RF68. Confirmación de entrega:** El sistema registra la entrega exitosa confirmada por el repartidor, incluyendo productos, cantidades, fecha, hora e incidencias y, cuando corresponda, cobros, préstamos de activos y devoluciones de envases. Verifica la condición de pago o crédito antes de completar la venta asociada. *S3, reworded*

**RF69. Registro de entregas fallidas:** El sistema registra cada intento fallido con su fecha, hora, motivo y repartidor responsable, mantiene el pedido sin entregar y notifica al personal administrativo. *S3*

**RF70. Confirmación de carga y despacho:** El sistema registra los productos, lotes y formatos cargados en cada vehículo y su relación con el recorrido y los pedidos. Verifica su correspondencia con las reservas y su aptitud para la venta, y conserva las existencias y las reservas del almacén sin modificarlas hasta la entrega o resolución del pedido. *S3, reworded*

**RF71. Cierre del recorrido:** El sistema registra los productos entregados, retornados al almacén y perdidos o faltantes con justificación. Verifica que la carga inicial coincida con la suma de esas cantidades, registra como pérdida de inventario las cantidades perdidas o faltantes e impide cerrar el recorrido mientras existan diferencias sin resolver. *S3, reworded*

**RF72. Resolución de entregas fallidas:** El sistema registra la decisión de un empleado autorizado de reprogramar una entrega fallida, devolverla a los pedidos pendientes de reparto o cancelar el pedido. Conserva los intentos anteriores y actualiza las reservas, los retornos y los reembolsos correspondientes. *S3*

**RF73. Seguimiento del pedido:** El sistema actualiza el seguimiento disponible para el cliente cuando cambia el estado del pedido o de la entrega, incluyendo intentos fallidos y reprogramaciones, sin mostrar información interna ni datos de otros clientes. *S3*

### Facturas y notificaciones

**RF74. Generación de facturas:** El sistema genera una factura digital única al confirmar una venta, con su identificador, fecha, razón social y NIT del cliente, productos, cantidades, precios, descuentos, costo de envío, importe total y estado de pago. *S2, reworded*

**RF75. Envío de facturas:** El sistema envía la factura al correo electrónico o al número de WhatsApp del cliente, según el canal elegido al confirmar la venta, que se propone a partir del canal preferido del cliente. Registra si el envío fue exitoso o fallido e identifica los envíos fallidos para su reintento manual. *S3, reworded*

**RF76. Notificaciones al cliente:** El sistema notifica al cliente sobre la confirmación, cancelación y cambios de etapa de su pedido, así como sobre entregas fallidas y reprogramaciones, por el canal preferido del cliente, y conserva el resultado del envío. *S3, reworded*

### Reportes

**RF77. Reportes de ventas:** El sistema genera reportes de ventas confirmadas por período, producto y cliente, incluyendo cantidades, importes brutos, descuentos, importes netos, medios de pago y estados de cobro. *S2*

**RF78. Reportes de producción y costos:** El sistema genera reportes por período con cantidades planificadas, obtenidas, aprobadas y perdidas, motivos de pérdida, lotes y costos totales y unitarios. Presenta el costo consumido de las órdenes sin unidades aprobadas como pérdida de producción y la ganancia bruta de los productos vendidos utilizando sus costos históricos. *S2, reworded*

**RF79. Reportes de inventario:** El sistema presenta las existencias por insumo, producto, almacén, lote y formato de empaque, diferenciando cantidades físicas, reservadas, disponibles y no aptas para la venta. *S2, reworded*

**RF80. Reportes de reparto:** El sistema genera reportes de entregas realizadas, pendientes y fallidas con sus recorridos, repartidores, vehículos, incidencias y resultados del cierre de carga. *S3*

**RF81. Reportes de cuentas por cobrar:** El sistema genera reportes de deuda por cliente con ventas adeudadas, pagos confirmados, vencimientos y cargos de reposición. Presenta por separado los importes pendientes de pedidos aún no entregados. *S3*

**RF82. Reportes de activos prestados:** El sistema genera reportes por cliente de botellones y dispensers entregados, devueltos, pendientes, vencidos y sujetos a reposición. *S3*

**RF83. Reportes de promociones:** El sistema genera reportes del uso de promociones por período, incluyendo las ventas asociadas y los descuentos aplicados. *S3*

**RF84. Reportes de vencimientos:** El sistema genera reportes de lotes próximos a vencer y vencidos, indicando productos, fechas, almacenes y cantidades, según los plazos de alerta configurados. *S3, reworded: "ubicaciones" became "almacenes"*

**RF85. Reportes de movimientos de inventario:** El sistema genera reportes por producto o insumo y período con el tipo de movimiento, cantidad, lote, formato, almacén de origen, almacén de destino, motivo, operación asociada y responsable. *S3, reworded*

**RF86. Reportes de compras:** El sistema genera reportes por proveedor y período, diferenciando cantidades solicitadas, recibidas y pendientes, junto con sus costos. *S3*

**RF87. Reportes de productos más vendidos:** El sistema genera reportes de productos más vendidos por período y los ordena según las unidades comercializadas o el importe neto de ventas confirmadas seleccionado por el usuario. *S3*

**RF88. Reportes de cancelaciones y reembolsos:** El sistema genera reportes de pedidos cancelados con su fecha, motivo, responsable e importes pagados, reembolsados y pendientes de devolución. *S3*

**RF89. Exportación de reportes:** El sistema exporta los reportes en formato PDF o Excel respetando los filtros seleccionados y los permisos del usuario. *S3*

### Panel de control, alertas e interacción

**RF90. Panel de indicadores:** El sistema presenta las ventas confirmadas del día, los pedidos pendientes, las entregas en curso, las cuentas por cobrar, los reembolsos pendientes y las alertas activas, según los permisos del usuario. *S3*

**RF91. Gestión de alertas:** El sistema presenta alertas de existencias mínimas, vencimientos, entregas fallidas e incidencias de carga. Registra su atención con fecha, responsable y observación, y mantiene identificadas las condiciones pendientes de resolución. *S2*

**RF92. Registro de ventas en el local:** El sistema presenta una pantalla de venta con selección de productos, formatos y cantidades, identificación obligatoria del cliente, aplicación de promociones, registro de pagos y confirmación conforme a las condiciones de pago o crédito. *S2, reworded*

**RF93. Búsqueda de registros:** El sistema busca clientes, ventas, pedidos y productos mediante los criterios ingresados, como nombre, razón social, CI, NIT, teléfono, código, fecha o estado, respetando los permisos del usuario. *S2, reworded*

**RF94. Validación de formularios:** El sistema identifica campos obligatorios incompletos y valores inválidos, informa qué debe corregirse e impide registrar la operación hasta que los datos cumplan las validaciones. *S2*

**RF95. Confirmación de operaciones sensibles:** El sistema solicita confirmación antes de cancelar pedidos, confirmar ajustes de inventario, aprobar reembolsos o desactivar cuentas, mostrando la operación y sus consecuencias. *S2*

### Auditoría

**RF96. Registro de auditoría:** El sistema registra las acciones relevantes sobre inventario, pedidos, precios, pagos, créditos, reembolsos, promociones, préstamos y permisos, indicando fecha, hora, responsable (empleado o cliente), operación y valores anteriores y nuevos cuando corresponda. Restringe la consulta a usuarios autorizados e impide modificar o eliminar estos registros mediante las funciones del sistema. *S2, reworded*

---

## 5. Nonfunctional requirements

The numeric targets are proposals, not verified company data.

### Seguridad

**RNF01:** El sistema almacena las contraseñas de los usuarios cifradas mediante un algoritmo de hash con sal, sin conservarlas en texto plano.

**RNF02:** El sistema protege con cifrado HTTPS/TLS todas las comunicaciones entre el sitio web, la aplicación móvil y el servidor.

### Rendimiento

**RNF03:** El sistema presenta el catálogo del sitio web en un máximo de 3 segundos para el 95% de las solicitudes en condiciones normales de carga.

**RNF04:** El sistema responde las búsquedas y el registro de ventas en el local en un máximo de 2 segundos para el 95% de las operaciones.

**RNF05:** El sistema genera reportes de hasta 12 meses de datos en un máximo de 30 segundos.

**RNF06:** El sistema soporta al menos 50 usuarios internos y 200 clientes conectados simultáneamente sin degradar los tiempos de respuesta definidos.

**RNF07:** El sistema calcula la propuesta de ruta para un recorrido de hasta 30 entregas en un máximo de 60 segundos.

### Disponibilidad y confiabilidad

**RNF08:** El sistema mantiene una disponibilidad mensual mínima del 99% para el sitio web y la aplicación móvil.

**RNF09:** El sistema realiza copias de seguridad automáticas diarias de la base de datos y las conserva durante al menos 30 días.

**RNF10:** El sistema restaura la información con una pérdida máxima de 24 horas de datos y un tiempo de recuperación máximo de 4 horas.

---

## 6. Data model (62 tables)

| Area | Tables |
|---|---|
| Access (8) | Empleado, CuentaEmpleado, Rol, Permiso, RolPermiso, AsignacionRol, Cliente, CuentaCliente |
| Suppliers and purchases (6) | Proveedor, TelefonoProveedor, PedidoInsumo, DetallePedido, RecepcionPedido, DetalleRecepcion |
| Supplies and storage (3) | Almacenamiento, Insumo, InsumoAlmacenamiento |
| Products and formats (3) | Producto, FormatoPaquete, StockLote |
| Production (5) | RecetaProducto, OrdenProduccion, ConsumoInsumo, Lote, PerdidaProduccion |
| Inventory movements (2) | MovimientoInventario, AjusteInventario |
| Client addresses and credit (2) | DireccionCliente, CreditoCliente |
| Zones and tariffs (3) | ZonaCobertura, TarifaEnvio, ZonaRepartidor |
| Promotions (2) | Promocion, PromocionProducto |
| Orders and reservations (4) | PedidoCliente, DetallePedidoCliente, ReservaStock, HistorialEstadoPedido |
| Sales and payments (7) | Venta, DetalleVenta, VentaPromocion, Pago, ComprobantePago, Reembolso, Factura |
| Loaned assets (5) | TipoActivo, PrestamoActivo, DevolucionActivo, CargoReposicion, PagoCargo |
| Vehicles and delivery (9) | Vehiculo, Repartidor, AsignacionVehiculo, Recorrido, Entrega, HistorialEstadoEntrega, IntentoEntrega, ResolucionEntregaFallida, CargaRecorrido |
| Alerts, notifications, audit (3) | Alerta, NotificacionCliente, Auditoria |

### Design decisions

- **Identifiers:** employees by CI. Clients by `cliente_id`, which is the CI for individuals and a generated id for companies. There is no `Persona` table.
- **Accounts:** separate for employees and clients. Client accounts created internally stay pending until the client activates them on the website.
- **Almacenes only:** storage locations are almacenes. Vehicles are not.
- **Stock by lot, format and almacén:** counted in packs, not per physical box.
- **Several lots per production order,** all with the same unit cost.
- **Copies, not history:** orders keep their own delivery address and coordinates, loans keep their replacement value, facturas keep the billing name and NIT.
- **Every sale has a client.**
- **Receipts:** the **factura** records only whether it was sent. The channel used is not stored. The client's `preferido_canal` (default "correo") is the default for facturas and status messages.
- **QR proof:** `ComprobantePago` keeps an image link of the payment proof.
- **Pictures:** `perfil_foto_url` on both accounts, `imagen_url` on products and supplies.
- **Zones:** by neighbourhood. Drivers operate in specific zones.
- **Routes:** one driver per route, a driver can have several routes per day, and the stop order comes from an external optimization service.
- **Statuses:** `CHECK` constraints, to be changed to lookup tables if needed.

---

## 7. Delivery plan

### Sprint 1 (done)
RF01 to RF04, RF28, RF30. Adjust RF01, RF02 and RF28 to their reworded versions.

### Sprint 2: internal operations (19 tasks)

| # | Task | Requirements |
|---|---|---|
| 1 | Implementar permisos, búsqueda, validación de formularios y confirmaciones | RF05, RF93, RF94, RF95 |
| 2 | Implementar auditoría y panel de alertas | RF96, RF91 |
| 3 | Completar gestión de cuentas de empleados y clientes | RF97, RF98, RF99, RF100, RF107 |
| 4 | Completar módulo de proveedores | RF06, RF07 |
| 5 | Implementar almacenes, formatos de empaque y existencias por lote | RF101, RF102, RF103, RF104 |
| 6 | Completar módulo de insumos | RF08, RF09 |
| 7 | Completar compras y recepción de insumos | RF10, RF11 |
| 8 | Completar administración de productos | RF19, RF20 |
| 9 | Implementar recetas y órdenes de producción | RF12, RF13, RF14 |
| 10 | Implementar producción, ingreso de lotes y costos | RF15, RF16, RF17, RF18 |
| 11 | Implementar control de inventario y lotes | RF23, RF26, RF27 |
| 12 | Implementar alertas de existencias y vencimientos | RF21, RF22, RF24, RF25 |
| 13 | Completar actualización de clientes | RF29 |
| 14 | Completar módulo de ventas en el local | RF31, RF32, RF92, RF74 |
| 15 | Implementar pagos y comprobantes QR | RF33, RF34, RF35 |
| 16 | Implementar crédito y saldos de clientes | RF36, RF37 |
| 17 | Completar módulo de promociones | RF42, RF43, RF44 |
| 18 | Implementar préstamo y devolución de activos | RF39, RF40, RF41, RF105 |
| 19 | Implementar reportes de ventas, producción e inventario | RF77, RF78, RF79 |

### Sprint 3: website, orders, delivery and reporting (17 tasks)

| # | Task | Requirements |
|---|---|---|
| 1 | Implementar catálogo web con búsqueda | RF45, RF46 |
| 2 | Implementar pedidos en línea | RF47, RF48, RF49, RF50 |
| 3 | Implementar reserva y liberación de existencias | RF51, RF52 |
| 4 | Implementar cancelación de pedidos y reembolsos | RF53, RF38 |
| 5 | Implementar estados del pedido, retiro en local y vínculo con la venta | RF54, RF55, RF56 |
| 6 | Completar zonas de cobertura y tarifas de envío | RF57, RF58, RF59 |
| 7 | Completar módulo de vehículos | RF60, RF61 |
| 8 | Completar repartidores, zonas de operación y asignación de vehículos | RF62, RF63, RF106 |
| 9 | Añadir asignación de pedidos y optimización de rutas | RF64, RF65 |
| 10 | Desarrollar aplicación móvil del repartidor | RF66, RF67, RF68 |
| 11 | Implementar manejo de entregas fallidas | RF69, RF72 |
| 12 | Implementar carga, despacho y cierre del recorrido | RF70, RF71 |
| 13 | Implementar seguimiento del pedido, envío de facturas y notificaciones | RF73, RF75, RF76 |
| 14 | Implementar reportes de inventario y compras | RF84, RF85, RF86 |
| 15 | Implementar reportes comerciales y de cobranza | RF81, RF83, RF87, RF88 |
| 16 | Implementar reportes de reparto y activos prestados | RF80, RF82 |
| 17 | Implementar exportación de reportes y panel de indicadores | RF89, RF90 |

**Extra tasks (not requirements):**
- Sprint 2: base tables and database setup, retested SQL script.
- Sprint 3: early spikes on the external route service and on WhatsApp and email sending.

**If time runs out:** cut RF90, RF89, RF87 and RF88 first. RF104 and RF107 are optional in sprint 2.

---

## 8. Assumptions and items still open

### To confirm with Bajo Cero
- Whether these features really exist: QR payments, customer credit, dispensers with replacement charges, weighted-average costing, SOAT tracking.
- The roles and what each one can do.
- Days of expiry notice by product, accepted payment methods, cancellation after dispatch, refunds, whether promotions combine, and whether failed deliveries reschedule automatically.
- Whether the lots of one production run really differ in dates.
- The list of neighbourhood zones and which drivers cover them.
- Whether packs are ever opened to sell loose units (RF104).

### Design questions
- **RF32:** is "paid in full with confirmed payments, or valid credit covering the balance" the right rule for confirming a sale?
- **RF98:** does activation require confirming the email, or only setting a password?
- **RF107:** include password change and recovery?
- **Walk-in customers:** every sale needs a client. How does the counter register someone with no record? A generic "consumidor final" client would be an exception to the identifier rule.
- **Vehicle stock:** stock stays in the almacén while a vehicle is out, so the physical count is overstated until the route closes.
- **Loans:** a returnable product is only flagged, with no link to its asset type, so the employee picks the type when recording a loan.
- **Delivery address copy:** kept on the order. Say so if it should also live on each delivery.
- **Companies:** one account per company.

### Technical work remaining
1. Rewrite the SQL script (English word order, two accounts, `Factura`, `HistorialEstadoEntrega`, `ZonaRepartidor`, copied destination columns) and retest it in PostgreSQL.
2. Triggers the database can't express alone: a format belongs to the lot's product, refunds can't exceed the payment, returns can't exceed the loan, stock updates with each movement, and a driver's zone must match the order's zone.
3. Update the Chen ERD and its relationship list.
4. Re-check requirements against tables once the wording is final.
5. Renumber the final list if wanted.
