-- ============================================================================
-- BajoCero - Esquema de base de datos (generado desde el catalogo de origen).
-- Tablas, columnas, identidades, restricciones e indices.
-- ============================================================================

CREATE SCHEMA IF NOT EXISTS "BajoCero";

CREATE TABLE "BajoCero"."ajuste_inventario"
(
    "ajuste_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "movimiento_id" bigint NOT NULL,
    "cantidad_anterior" numeric(12,4) NOT NULL,
    "cantidad_resultante" numeric(12,4) NOT NULL,
    "motivo" text NOT NULL,
    "empleado_id" integer NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "ajuste_inventario_pkey" PRIMARY KEY (ajuste_id)
);
ALTER TABLE "BajoCero"."ajuste_inventario" ADD CONSTRAINT "ajuste_inventario_id_movimiento_key" UNIQUE (movimiento_id);

CREATE TABLE "BajoCero"."alerta"
(
    "alerta_id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "tipo" character varying(20) NOT NULL,
    "referencia_tabla" character varying(50) NOT NULL,
    "referencia_id" bigint NOT NULL,
    "fecha_generacion" timestamp with time zone DEFAULT now() NOT NULL,
    "estado" character varying(10) DEFAULT 'activa'::character varying NOT NULL,
    "empleado_atiende_id" integer,
    "fecha_atencion" timestamp with time zone,
    "observacion" text,
    CONSTRAINT "alerta_pkey" PRIMARY KEY (alerta_id)
);

CREATE TABLE "BajoCero"."almacenamiento"
(
    "almacenamiento_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(100) NOT NULL,
    "tipo" character varying(20) NOT NULL,
    "descripcion" text,
    "direccion_referencia" character varying(255),
    "capacidad" numeric(12,2),
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "almacenamiento_pkey" PRIMARY KEY (almacenamiento_id)
);
ALTER TABLE "BajoCero"."almacenamiento" ADD CONSTRAINT "almacenamiento_tipo_no_vehiculo" CHECK (((tipo)::text <> 'vehiculo'::text));

CREATE TABLE "BajoCero"."asignacion_rol"
(
    "empleado_id" integer NOT NULL,
    "rol_id" integer NOT NULL,
    "fecha_inicio" date DEFAULT CURRENT_DATE NOT NULL,
    "fecha_fin" date,
    "asignado_por_id" integer,
    CONSTRAINT "asignacion_rol_pkey" PRIMARY KEY (empleado_id, rol_id, fecha_inicio)
);

CREATE TABLE "BajoCero"."asignacion_vehiculo"
(
    "asignacion_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "vehiculo_id" integer NOT NULL,
    "repartidor_id" integer NOT NULL,
    "fecha_inicio" timestamp with time zone NOT NULL,
    "fecha_fin" timestamp with time zone,
    CONSTRAINT "asignacion_vehiculo_pkey" PRIMARY KEY (asignacion_id)
);

CREATE TABLE "BajoCero"."auditoria"
(
    "auditoria_id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "empleado_id" integer,
    "cliente_id" integer,
    "entidad" character varying(50) NOT NULL,
    "registro_id" character varying(50) NOT NULL,
    "operacion" character varying(10) NOT NULL,
    "valor_anterior" jsonb,
    "valor_nuevo" jsonb,
    CONSTRAINT "auditoria_pkey" PRIMARY KEY (auditoria_id)
);
ALTER TABLE "BajoCero"."auditoria" ADD CONSTRAINT "auditoria_actor_check" CHECK (((empleado_id IS NULL) OR (cliente_id IS NULL)));

CREATE TABLE "BajoCero"."carga_recorrido"
(
    "recorrido_id" integer NOT NULL,
    "lote_id" integer NOT NULL,
    "formato_id" integer NOT NULL,
    "cantidad_cargada" integer NOT NULL,
    "cantidad_entregada" integer DEFAULT 0 NOT NULL,
    "cantidad_retornada" integer DEFAULT 0 NOT NULL,
    "cantidad_perdida" integer DEFAULT 0 NOT NULL,
    "justificacion" text,
    CONSTRAINT "carga_recorrido_pkey" PRIMARY KEY (recorrido_id, lote_id, formato_id)
);

CREATE TABLE "BajoCero"."cargo_reposicion"
(
    "cargo_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "prestamo_id" integer NOT NULL,
    "cantidad" integer NOT NULL,
    "importe" numeric(10,2) NOT NULL,
    "fecha" date DEFAULT CURRENT_DATE NOT NULL,
    "estado" character varying(10) DEFAULT 'pendiente'::character varying NOT NULL,
    "empleado_confirma_id" integer NOT NULL,
    CONSTRAINT "cargo_reposicion_pkey" PRIMARY KEY (cargo_id)
);

CREATE TABLE "BajoCero"."cliente"
(
    "cliente_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cuenta_cliente_id" integer,
    "tipo" character varying(12) NOT NULL,
    "razon_social" character varying(150) NOT NULL,
    "ci" character varying(30),
    "nit" character varying(30),
    "telefono" character varying(30),
    "correo" character varying(120),
    "preferido_canal" character varying(10) DEFAULT 'correo'::character varying NOT NULL,
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    "fecha_registro" date DEFAULT CURRENT_DATE NOT NULL,
    CONSTRAINT "cliente_pkey" PRIMARY KEY (cliente_id)
);
ALTER TABLE "BajoCero"."cliente" ADD CONSTRAINT "cliente_ci_key" UNIQUE (ci);
ALTER TABLE "BajoCero"."cliente" ADD CONSTRAINT "cliente_id_cuenta_cliente_key" UNIQUE (cuenta_cliente_id);
ALTER TABLE "BajoCero"."cliente" ADD CONSTRAINT "cliente_nit_key" UNIQUE (nit);
ALTER TABLE "BajoCero"."cliente" ADD CONSTRAINT "cliente_tipo_identificacion_check" CHECK (((((tipo)::text = 'particular'::text) AND (ci IS NOT NULL)) OR (((tipo)::text = 'empresa'::text) AND (nit IS NOT NULL))));

CREATE TABLE "BajoCero"."comprobante_pago"
(
    "comprobante_pago_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "pago_id" integer NOT NULL,
    "imagen_url" character varying(255) NOT NULL,
    "fecha_adjunto" timestamp with time zone DEFAULT now() NOT NULL,
    "empleado_id" integer,
    "cliente_id" integer,
    CONSTRAINT "comprobante_pago_pkey" PRIMARY KEY (comprobante_pago_id)
);
ALTER TABLE "BajoCero"."comprobante_pago" ADD CONSTRAINT "comprobante_pago_actor_check" CHECK (((empleado_id IS NULL) OR (cliente_id IS NULL)));

CREATE TABLE "BajoCero"."consumo_insumo"
(
    "orden_id" integer NOT NULL,
    "insumo_id" integer NOT NULL,
    "cantidad_prevista" numeric(12,4) NOT NULL,
    "cantidad_consumida" numeric(12,4),
    "costo_unitario" numeric(12,4),
    CONSTRAINT "consumo_insumo_pkey" PRIMARY KEY (orden_id, insumo_id)
);

CREATE TABLE "BajoCero"."credito_cliente"
(
    "credito_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cliente_id" integer NOT NULL,
    "estado" character varying(12) NOT NULL,
    "limite" numeric(12,2),
    "plazo_dias" integer,
    "condiciones" text,
    "empleado_autoriza_id" integer NOT NULL,
    "fecha_inicio" date DEFAULT CURRENT_DATE NOT NULL,
    "fecha_fin" date,
    CONSTRAINT "credito_cliente_pkey" PRIMARY KEY (credito_id)
);

CREATE TABLE "BajoCero"."cuenta_cliente"
(
    "cuenta_cliente_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre_usuario" character varying(60) NOT NULL,
    "contrasena_hash" character varying(255),
    "estado" character varying(20) DEFAULT 'pendiente_activacion'::character varying NOT NULL,
    "verificado_correo" boolean DEFAULT false NOT NULL,
    "fecha_creacion" timestamp with time zone DEFAULT now() NOT NULL,
    "ultimo_acceso" timestamp with time zone,
    "perfil_foto_url" character varying(255),
    CONSTRAINT "cuenta_cliente_pkey" PRIMARY KEY (cuenta_cliente_id)
);
ALTER TABLE "BajoCero"."cuenta_cliente" ADD CONSTRAINT "cuenta_cliente_nombre_usuario_key" UNIQUE (nombre_usuario);
ALTER TABLE "BajoCero"."cuenta_cliente" ADD CONSTRAINT "cuenta_cliente_estado_check" CHECK (((estado)::text = ANY ((ARRAY['pendiente_activacion'::character varying, 'activo'::character varying, 'inactivo'::character varying, 'bloqueado'::character varying])::text[])));

CREATE TABLE "BajoCero"."cuenta_empleado"
(
    "cuenta_empleado_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre_usuario" character varying(60) NOT NULL,
    "contrasena_hash" character varying(255) NOT NULL,
    "estado" character varying(15) DEFAULT 'activo'::character varying NOT NULL,
    "fecha_creacion" timestamp with time zone DEFAULT now() NOT NULL,
    "ultimo_acceso" timestamp with time zone,
    "perfil_foto_url" character varying(255),
    CONSTRAINT "cuenta_empleado_pkey" PRIMARY KEY (cuenta_empleado_id)
);
ALTER TABLE "BajoCero"."cuenta_empleado" ADD CONSTRAINT "cuenta_empleado_nombre_usuario_key" UNIQUE (nombre_usuario);

CREATE TABLE "BajoCero"."detalle_pedido"
(
    "pedido_id" integer NOT NULL,
    "insumo_id" integer NOT NULL,
    "cantidad_solicitada" numeric(12,4) NOT NULL,
    "costo_unitario" numeric(12,4) NOT NULL,
    CONSTRAINT "detalle_pedido_pkey" PRIMARY KEY (pedido_id, insumo_id)
);

CREATE TABLE "BajoCero"."detalle_pedido_cliente"
(
    "pedido_cliente_id" integer NOT NULL,
    "formato_id" integer NOT NULL,
    "cantidad_paquetes" integer NOT NULL,
    "unidades_equivalentes" integer NOT NULL,
    "precio_unitario_pactado" numeric(10,2) NOT NULL,
    CONSTRAINT "detalle_pedido_cliente_pkey" PRIMARY KEY (pedido_cliente_id, formato_id)
);

CREATE TABLE "BajoCero"."detalle_recepcion"
(
    "recepcion_id" integer NOT NULL,
    "insumo_id" integer NOT NULL,
    "almacenamiento_id" integer NOT NULL,
    "cantidad_recibida" numeric(12,4) NOT NULL,
    CONSTRAINT "detalle_recepcion_pkey" PRIMARY KEY (recepcion_id, insumo_id)
);

CREATE TABLE "BajoCero"."detalle_venta"
(
    "venta_id" integer NOT NULL,
    "lote_id" integer NOT NULL,
    "formato_id" integer NOT NULL,
    "cantidad_paquetes" integer NOT NULL,
    "unidades_equivalentes" integer NOT NULL,
    "precio_unitario_cobrado" numeric(10,2) NOT NULL,
    "descuento_linea" numeric(10,2) DEFAULT 0 NOT NULL,
    CONSTRAINT "detalle_venta_pkey" PRIMARY KEY (venta_id, lote_id, formato_id)
);

CREATE TABLE "BajoCero"."devolucion_activo"
(
    "devolucion_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "prestamo_id" integer NOT NULL,
    "cantidad" integer NOT NULL,
    "fecha" timestamp with time zone DEFAULT now() NOT NULL,
    "estado_activo" character varying(15) NOT NULL,
    "empleado_id" integer NOT NULL,
    "entrega_id" integer,
    CONSTRAINT "devolucion_activo_pkey" PRIMARY KEY (devolucion_id)
);

CREATE TABLE "BajoCero"."direccion_cliente"
(
    "direccion_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cliente_id" integer NOT NULL,
    "alias" character varying(50),
    "direccion" character varying(255) NOT NULL,
    "referencias" text,
    "latitud" numeric(9,6) NOT NULL,
    "longitud" numeric(9,6) NOT NULL,
    "contacto_recepcion" character varying(100) NOT NULL,
    "telefono_recepcion" character varying(30) NOT NULL,
    "zona_id" integer,
    "estado" character varying(10) DEFAULT 'activa'::character varying NOT NULL,
    CONSTRAINT "direccion_cliente_pkey" PRIMARY KEY (direccion_id)
);

CREATE TABLE "BajoCero"."empleado"
(
    "empleado_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cuenta_empleado_id" integer NOT NULL,
    "nombres" character varying(100) NOT NULL,
    "apellidos" character varying(100) NOT NULL,
    "ci" character varying(30) NOT NULL,
    "telefono" character varying(30),
    "correo" character varying(120),
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    "ingreso_fecha" date DEFAULT CURRENT_DATE NOT NULL,
    "perfil_foto_url" character varying(255),
    CONSTRAINT "empleado_pkey" PRIMARY KEY (empleado_id)
);
ALTER TABLE "BajoCero"."empleado" ADD CONSTRAINT "empleado_ci_key" UNIQUE (ci);
ALTER TABLE "BajoCero"."empleado" ADD CONSTRAINT "empleado_id_cuenta_empleado_key" UNIQUE (cuenta_empleado_id);

CREATE TABLE "BajoCero"."entrega"
(
    "entrega_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "pedido_cliente_id" integer NOT NULL,
    "recorrido_id" integer,
    "orden_parada" integer,
    "estado" character varying(15) DEFAULT 'pendiente'::character varying NOT NULL,
    "fecha_hora_estado" timestamp with time zone DEFAULT now() NOT NULL,
    "incidencias" text,
    CONSTRAINT "entrega_pkey" PRIMARY KEY (entrega_id)
);

CREATE TABLE "BajoCero"."envio_comprobante"
(
    "envio_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "comprobante_id" integer NOT NULL,
    "canal" character varying(10) NOT NULL,
    "destino" character varying(120) NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "resultado" character varying(10) NOT NULL,
    "intentos" integer DEFAULT 1 NOT NULL,
    CONSTRAINT "envio_comprobante_pkey" PRIMARY KEY (envio_id)
);

CREATE TABLE "BajoCero"."factura"
(
    "comprobante_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "venta_id" integer NOT NULL,
    "numero" character varying(30) NOT NULL,
    "fecha_emision" timestamp with time zone DEFAULT now() NOT NULL,
    "total" numeric(12,2) NOT NULL,
    "estado_pago" character varying(10) NOT NULL,
    CONSTRAINT "factura_pkey" PRIMARY KEY (comprobante_id)
);
ALTER TABLE "BajoCero"."factura" ADD CONSTRAINT "factura_id_venta_key" UNIQUE (venta_id);
ALTER TABLE "BajoCero"."factura" ADD CONSTRAINT "factura_numero_key" UNIQUE (numero);

CREATE TABLE "BajoCero"."formato_paquete"
(
    "formato_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "producto_id" integer NOT NULL,
    "nombre" character varying(50) NOT NULL,
    "unidades_por_paquete" integer NOT NULL,
    "peso_paquete" numeric(10,3),
    "precio_paquete" numeric(10,2),
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "formato_paquete_pkey" PRIMARY KEY (formato_id)
);
ALTER TABLE "BajoCero"."formato_paquete" ADD CONSTRAINT "formato_paquete_id_producto_nombre_key" UNIQUE (producto_id, nombre);

CREATE TABLE "BajoCero"."historial_estado_entrega"
(
    "historial_entrega_id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "entrega_id" integer NOT NULL,
    "estado_anterior" character varying(15),
    "estado_nuevo" character varying(15) NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "empleado_id" integer,
    "observacion" text,
    CONSTRAINT "historial_estado_entrega_pkey" PRIMARY KEY (historial_entrega_id)
);

CREATE TABLE "BajoCero"."historial_estado_pedido"
(
    "historial_id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "pedido_cliente_id" integer NOT NULL,
    "estado_anterior" character varying(20),
    "estado_nuevo" character varying(20) NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "empleado_id" integer,
    "cliente_id" integer,
    CONSTRAINT "historial_estado_pedido_pkey" PRIMARY KEY (historial_id)
);
ALTER TABLE "BajoCero"."historial_estado_pedido" ADD CONSTRAINT "historial_estado_pedido_actor_check" CHECK (((empleado_id IS NULL) OR (cliente_id IS NULL)));

CREATE TABLE "BajoCero"."insumo"
(
    "insumo_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(100) NOT NULL,
    "descripcion" text,
    "imagen_url" character varying(255),
    "unidad_medida" character varying(20) NOT NULL,
    "nivel_minimo" numeric(12,4) DEFAULT 0 NOT NULL,
    "costo_promedio" numeric(12,4) DEFAULT 0 NOT NULL,
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "insumo_pkey" PRIMARY KEY (insumo_id)
);

CREATE TABLE "BajoCero"."insumo_almacenamiento"
(
    "insumo_id" integer NOT NULL,
    "almacenamiento_id" integer NOT NULL,
    "cantidad_actual" numeric(12,4) DEFAULT 0 NOT NULL,
    "fecha_ultima_actualizacion" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "insumo_almacenamiento_pkey" PRIMARY KEY (insumo_id, almacenamiento_id)
);

CREATE TABLE "BajoCero"."intento_entrega"
(
    "entrega_id" integer NOT NULL,
    "numero_intento" integer NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "resultado" character varying(10) NOT NULL,
    "motivo_fallo" text,
    "repartidor_id" integer NOT NULL,
    CONSTRAINT "intento_entrega_pkey" PRIMARY KEY (entrega_id, numero_intento)
);

CREATE TABLE "BajoCero"."lote"
(
    "lote_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "orden_id" integer NOT NULL,
    "codigo_lote" character varying(30) NOT NULL,
    "fecha_elaboracion" date NOT NULL,
    "fecha_vencimiento" date,
    "cantidad_aprobada" integer DEFAULT 0 NOT NULL,
    "cantidad_rechazada" integer DEFAULT 0 NOT NULL,
    "costo_unitario" numeric(12,4),
    "estado" character varying(15) DEFAULT 'disponible'::character varying NOT NULL,
    CONSTRAINT "lote_pkey" PRIMARY KEY (lote_id)
);
ALTER TABLE "BajoCero"."lote" ADD CONSTRAINT "lote_codigo_lote_key" UNIQUE (codigo_lote);

CREATE TABLE "BajoCero"."movimiento_inventario"
(
    "movimiento_id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "tipo" character varying(15) NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "insumo_id" integer,
    "lote_id" integer,
    "formato_id" integer,
    "almacenamiento_origen_id" integer,
    "almacenamiento_destino_id" integer,
    "cantidad" numeric(12,4) NOT NULL,
    "motivo" text,
    "empleado_id" integer,
    "operacion_origen" character varying(40),
    "operacion_origen_id" bigint,
    CONSTRAINT "movimiento_inventario_pkey" PRIMARY KEY (movimiento_id)
);

CREATE TABLE "BajoCero"."notificacion_cliente"
(
    "notificacion_id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cliente_id" integer NOT NULL,
    "pedido_cliente_id" integer,
    "tipo" character varying(30) NOT NULL,
    "fecha_hora" timestamp with time zone DEFAULT now() NOT NULL,
    "resultado" character varying(10) NOT NULL,
    "intentos" integer DEFAULT 1 NOT NULL,
    CONSTRAINT "notificacion_cliente_pkey" PRIMARY KEY (notificacion_id)
);

CREATE TABLE "BajoCero"."orden_produccion"
(
    "orden_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "producto_id" integer NOT NULL,
    "empleado_id" integer NOT NULL,
    "fecha_creacion" timestamp with time zone DEFAULT now() NOT NULL,
    "fecha_inicio" timestamp with time zone,
    "fecha_finalizacion" timestamp with time zone,
    "cantidad_planificada" integer NOT NULL,
    "estado" character varying(20) DEFAULT 'planificada'::character varying NOT NULL,
    "observaciones" text,
    CONSTRAINT "orden_produccion_pkey" PRIMARY KEY (orden_id)
);

CREATE TABLE "BajoCero"."pago"
(
    "pago_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "venta_id" integer NOT NULL,
    "fecha" timestamp with time zone DEFAULT now() NOT NULL,
    "importe" numeric(12,2) NOT NULL,
    "medio" character varying(10) NOT NULL,
    "estado" character varying(20) DEFAULT 'confirmado'::character varying NOT NULL,
    "empleado_id" integer NOT NULL,
    "motivo_rechazo" text,
    "empleado_revisor_id" integer,
    "fecha_revision" timestamp with time zone,
    CONSTRAINT "pago_pkey" PRIMARY KEY (pago_id)
);

CREATE TABLE "BajoCero"."pago_cargo"
(
    "pago_cargo_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cargo_id" integer NOT NULL,
    "importe" numeric(10,2) NOT NULL,
    "fecha" timestamp with time zone DEFAULT now() NOT NULL,
    "medio" character varying(10) NOT NULL,
    "empleado_id" integer NOT NULL,
    CONSTRAINT "pago_cargo_pkey" PRIMARY KEY (pago_cargo_id)
);

CREATE TABLE "BajoCero"."pedido_cliente"
(
    "pedido_cliente_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cliente_id" integer NOT NULL,
    "fecha_pedido" timestamp with time zone DEFAULT now() NOT NULL,
    "modalidad" character varying(10) NOT NULL,
    "direccion_id" integer,
    "destino_direccion" text,
    "destino_latitud" numeric(10,7),
    "destino_longitud" numeric(10,7),
    "tarifa_id" integer,
    "costo_envio" numeric(10,2) DEFAULT 0 NOT NULL,
    "estado" character varying(20) DEFAULT 'confirmado'::character varying NOT NULL,
    "motivo_cancelacion" text,
    "empleado_cancela_id" integer,
    "fecha_cancelacion" timestamp with time zone,
    "observaciones" text,
    CONSTRAINT "pedido_cliente_pkey" PRIMARY KEY (pedido_cliente_id)
);
ALTER TABLE "BajoCero"."pedido_cliente" ADD CONSTRAINT "pedido_cliente_destino_check" CHECK (((((modalidad)::text = 'domicilio'::text) AND (destino_direccion IS NOT NULL) AND (destino_latitud IS NOT NULL) AND (destino_longitud IS NOT NULL)) OR (((modalidad)::text <> 'domicilio'::text) AND (destino_direccion IS NULL) AND (destino_latitud IS NULL) AND (destino_longitud IS NULL))));

CREATE TABLE "BajoCero"."pedido_insumo"
(
    "pedido_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "proveedor_id" integer NOT NULL,
    "empleado_id" integer NOT NULL,
    "fecha_pedido" date DEFAULT CURRENT_DATE NOT NULL,
    "estado" character varying(20) DEFAULT 'pendiente'::character varying NOT NULL,
    "fecha_recepcion_esperada" date,
    "observaciones" text,
    CONSTRAINT "pedido_insumo_pkey" PRIMARY KEY (pedido_id)
);

CREATE TABLE "BajoCero"."perdida_produccion"
(
    "perdida_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "lote_id" integer NOT NULL,
    "motivo" character varying(255) NOT NULL,
    "cantidad" integer NOT NULL,
    CONSTRAINT "perdida_produccion_pkey" PRIMARY KEY (perdida_id)
);

CREATE TABLE "BajoCero"."permiso"
(
    "permiso_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "codigo" character varying(80) NOT NULL,
    "descripcion" text,
    CONSTRAINT "permiso_pkey" PRIMARY KEY (permiso_id)
);
ALTER TABLE "BajoCero"."permiso" ADD CONSTRAINT "permiso_codigo_key" UNIQUE (codigo);

CREATE TABLE "BajoCero"."prestamo_activo"
(
    "prestamo_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cliente_id" integer NOT NULL,
    "tipo_activo_id" integer NOT NULL,
    "cantidad" integer NOT NULL,
    "fecha_entrega" date DEFAULT CURRENT_DATE NOT NULL,
    "plazo_devolucion" date,
    "entrega_id" integer,
    "empleado_id" integer NOT NULL,
    "estado" character varying(15) DEFAULT 'vigente'::character varying NOT NULL,
    CONSTRAINT "prestamo_activo_pkey" PRIMARY KEY (prestamo_id)
);

CREATE TABLE "BajoCero"."producto"
(
    "producto_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(100) NOT NULL,
    "descripcion" text,
    "categoria" character varying(50) NOT NULL,
    "presentacion" character varying(50) NOT NULL,
    "unidad_venta" character varying(30) NOT NULL,
    "peso_unitario" numeric(10,3) NOT NULL,
    "precio" numeric(10,2) NOT NULL,
    "imagen_url" character varying(255),
    "nivel_minimo" integer DEFAULT 0 NOT NULL,
    "sujeto_vencimiento" boolean DEFAULT false NOT NULL,
    "plazo_alerta_vencimiento" integer,
    "es_retornable" boolean DEFAULT false NOT NULL,
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "producto_pkey" PRIMARY KEY (producto_id)
);

CREATE TABLE "BajoCero"."promocion"
(
    "promocion_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(100) NOT NULL,
    "descripcion" text,
    "tipo_descuento" character varying(15) NOT NULL,
    "valor_descuento" numeric(10,2) NOT NULL,
    "condiciones" text,
    "fecha_inicio" date NOT NULL,
    "fecha_fin" date NOT NULL,
    "combinable" boolean DEFAULT false NOT NULL,
    "estado" character varying(10) DEFAULT 'activa'::character varying NOT NULL,
    CONSTRAINT "promocion_pkey" PRIMARY KEY (promocion_id)
);

CREATE TABLE "BajoCero"."promocion_producto"
(
    "promocion_id" integer NOT NULL,
    "producto_id" integer NOT NULL,
    CONSTRAINT "promocion_producto_pkey" PRIMARY KEY (promocion_id, producto_id)
);

CREATE TABLE "BajoCero"."proveedor"
(
    "proveedor_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "razon_social" character varying(150) NOT NULL,
    "nit" character varying(30) NOT NULL,
    "direccion" character varying(255),
    "nombre_contacto" character varying(100),
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    "correo" character varying(120),
    "fecha_registro" date DEFAULT CURRENT_DATE,
    CONSTRAINT "proveedor_pkey" PRIMARY KEY (proveedor_id)
);
ALTER TABLE "BajoCero"."proveedor" ADD CONSTRAINT "proveedor_nit_key" UNIQUE (nit);

CREATE TABLE "BajoCero"."recepcion_pedido"
(
    "recepcion_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "pedido_id" integer NOT NULL,
    "empleado_id" integer NOT NULL,
    "fecha_recepcion" timestamp with time zone DEFAULT now() NOT NULL,
    "observaciones" text,
    CONSTRAINT "recepcion_pedido_pkey" PRIMARY KEY (recepcion_id)
);

CREATE TABLE "BajoCero"."receta_producto"
(
    "producto_id" integer NOT NULL,
    "insumo_id" integer NOT NULL,
    "cantidad_por_unidad" numeric(10,4) NOT NULL,
    CONSTRAINT "receta_producto_pkey" PRIMARY KEY (producto_id, insumo_id)
);

CREATE TABLE "BajoCero"."recorrido"
(
    "recorrido_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "asignacion_id" integer NOT NULL,
    "fecha" date DEFAULT CURRENT_DATE NOT NULL,
    "punto_salida" character varying(255) NOT NULL,
    "distancia_estimada" numeric(10,2),
    "estado" character varying(12) DEFAULT 'planificado'::character varying NOT NULL,
    "fecha_cierre" timestamp with time zone,
    "empleado_cierre_id" integer,
    CONSTRAINT "recorrido_pkey" PRIMARY KEY (recorrido_id)
);

CREATE TABLE "BajoCero"."reembolso"
(
    "reembolso_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "pago_id" integer NOT NULL,
    "pedido_cliente_id" integer NOT NULL,
    "importe" numeric(12,2) NOT NULL,
    "medio" character varying(10) NOT NULL,
    "estado" character varying(12) DEFAULT 'pendiente'::character varying NOT NULL,
    "fecha" timestamp with time zone DEFAULT now() NOT NULL,
    "empleado_id" integer NOT NULL,
    CONSTRAINT "reembolso_pkey" PRIMARY KEY (reembolso_id)
);

CREATE TABLE "BajoCero"."repartidor"
(
    "repartidor_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "empleado_id" integer NOT NULL,
    "licencia" character varying(30),
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "repartidor_pkey" PRIMARY KEY (repartidor_id)
);
ALTER TABLE "BajoCero"."repartidor" ADD CONSTRAINT "repartidor_id_empleado_key" UNIQUE (empleado_id);

CREATE TABLE "BajoCero"."reserva_stock"
(
    "pedido_cliente_id" integer NOT NULL,
    "lote_id" integer NOT NULL,
    "formato_id" integer NOT NULL,
    "almacenamiento_id" integer NOT NULL,
    "cantidad_paquetes" integer NOT NULL,
    "estado" character varying(12) DEFAULT 'activa'::character varying NOT NULL,
    "fecha_reserva" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "reserva_stock_pkey" PRIMARY KEY (pedido_cliente_id, lote_id, formato_id, almacenamiento_id)
);

CREATE TABLE "BajoCero"."resolucion_entrega_fallida"
(
    "resolucion_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "entrega_id" integer NOT NULL,
    "numero_intento" integer NOT NULL,
    "decision" character varying(12) NOT NULL,
    "fecha" timestamp with time zone DEFAULT now() NOT NULL,
    "empleado_id" integer NOT NULL,
    CONSTRAINT "resolucion_entrega_fallida_pkey" PRIMARY KEY (resolucion_id)
);

CREATE TABLE "BajoCero"."rol"
(
    "rol_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(60) NOT NULL,
    "descripcion" text,
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "rol_pkey" PRIMARY KEY (rol_id)
);
ALTER TABLE "BajoCero"."rol" ADD CONSTRAINT "rol_nombre_key" UNIQUE (nombre);

CREATE TABLE "BajoCero"."rol_permiso"
(
    "rol_id" integer NOT NULL,
    "permiso_id" integer NOT NULL,
    CONSTRAINT "rol_permiso_pkey" PRIMARY KEY (rol_id, permiso_id)
);

CREATE TABLE "BajoCero"."stock_lote"
(
    "lote_id" integer NOT NULL,
    "formato_id" integer NOT NULL,
    "almacenamiento_id" integer NOT NULL,
    "cantidad_fisica" integer DEFAULT 0 NOT NULL,
    "cantidad_reservada" integer DEFAULT 0 NOT NULL,
    "cantidad_no_apta" integer DEFAULT 0 NOT NULL,
    "fecha_ultima_actualizacion" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "stock_lote_pkey" PRIMARY KEY (lote_id, formato_id, almacenamiento_id)
);

CREATE TABLE "BajoCero"."tarifa_envio"
(
    "tarifa_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "zona_id" integer NOT NULL,
    "costo" numeric(10,2) NOT NULL,
    "fecha_inicio" date DEFAULT CURRENT_DATE NOT NULL,
    "fecha_fin" date,
    "estado" character varying(10) DEFAULT 'activa'::character varying NOT NULL,
    CONSTRAINT "tarifa_envio_pkey" PRIMARY KEY (tarifa_id)
);

CREATE TABLE "BajoCero"."telefono_proveedor"
(
    "proveedor_id" integer NOT NULL,
    "telefono" character varying(30) NOT NULL,
    CONSTRAINT "telefono_proveedor_pkey" PRIMARY KEY (proveedor_id, telefono)
);

CREATE TABLE "BajoCero"."tipo_activo"
(
    "tipo_activo_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(50) NOT NULL,
    "valor_reposicion" numeric(10,2) NOT NULL,
    "estado" character varying(10) DEFAULT 'activo'::character varying NOT NULL,
    CONSTRAINT "tipo_activo_pkey" PRIMARY KEY (tipo_activo_id)
);
ALTER TABLE "BajoCero"."tipo_activo" ADD CONSTRAINT "tipo_activo_nombre_key" UNIQUE (nombre);

CREATE TABLE "BajoCero"."vehiculo"
(
    "vehiculo_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "placa" character varying(15) NOT NULL,
    "marca" character varying(50) NOT NULL,
    "modelo" character varying(50) NOT NULL,
    "capacidad_carga" numeric(10,2) NOT NULL,
    "estado_operativo" character varying(15) DEFAULT 'operativo'::character varying NOT NULL,
    "vencimiento_soat" date NOT NULL,
    CONSTRAINT "vehiculo_pkey" PRIMARY KEY (vehiculo_id)
);
ALTER TABLE "BajoCero"."vehiculo" ADD CONSTRAINT "vehiculo_placa_key" UNIQUE (placa);

CREATE TABLE "BajoCero"."venta"
(
    "venta_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "cliente_id" integer NOT NULL,
    "pedido_cliente_id" integer,
    "tipo" character varying(10) NOT NULL,
    "fecha" timestamp with time zone DEFAULT now() NOT NULL,
    "subtotal" numeric(12,2) DEFAULT 0 NOT NULL,
    "descuento_total" numeric(12,2) DEFAULT 0 NOT NULL,
    "costo_envio" numeric(10,2) DEFAULT 0 NOT NULL,
    "total" numeric(12,2) DEFAULT 0 NOT NULL,
    "estado" character varying(12) DEFAULT 'pendiente'::character varying NOT NULL,
    "estado_pago" character varying(10) DEFAULT 'pendiente'::character varying NOT NULL,
    "empleado_id" integer,
    "fecha_vencimiento_pago" date,
    CONSTRAINT "venta_pkey" PRIMARY KEY (venta_id)
);
ALTER TABLE "BajoCero"."venta" ADD CONSTRAINT "venta_id_pedido_cliente_key" UNIQUE (pedido_cliente_id);

CREATE TABLE "BajoCero"."venta_promocion"
(
    "venta_id" integer NOT NULL,
    "promocion_id" integer NOT NULL,
    "descuento_aplicado" numeric(10,2) NOT NULL,
    "condiciones_aplicadas" text,
    CONSTRAINT "venta_promocion_pkey" PRIMARY KEY (venta_id, promocion_id)
);

CREATE TABLE "BajoCero"."zona_cobertura"
(
    "zona_id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "nombre" character varying(100) NOT NULL,
    "descripcion" text,
    "limites" text NOT NULL,
    "estado" character varying(10) DEFAULT 'activa'::character varying NOT NULL,
    CONSTRAINT "zona_cobertura_pkey" PRIMARY KEY (zona_id)
);
ALTER TABLE "BajoCero"."zona_cobertura" ADD CONSTRAINT "zona_cobertura_nombre_key" UNIQUE (nombre);

CREATE TABLE "BajoCero"."zona_repartidor"
(
    "zona_id" integer NOT NULL,
    "repartidor_id" integer NOT NULL,
    "fecha_inicio" date DEFAULT CURRENT_DATE NOT NULL,
    "fecha_fin" date,
    CONSTRAINT "zona_repartidor_pkey" PRIMARY KEY (zona_id, repartidor_id, fecha_inicio)
);

-- Claves foraneas (al final, tras crear todas las tablas)
ALTER TABLE "BajoCero"."ajuste_inventario" ADD CONSTRAINT "ajuste_inventario_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."ajuste_inventario" ADD CONSTRAINT "ajuste_inventario_id_movimiento_fkey" FOREIGN KEY (movimiento_id) REFERENCES "BajoCero".movimiento_inventario(movimiento_id);
ALTER TABLE "BajoCero"."alerta" ADD CONSTRAINT "alerta_id_empleado_atiende_fkey" FOREIGN KEY (empleado_atiende_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."asignacion_rol" ADD CONSTRAINT "asignacion_rol_id_asignado_por_fkey" FOREIGN KEY (asignado_por_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."asignacion_rol" ADD CONSTRAINT "asignacion_rol_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."asignacion_rol" ADD CONSTRAINT "asignacion_rol_id_rol_fkey" FOREIGN KEY (rol_id) REFERENCES "BajoCero".rol(rol_id);
ALTER TABLE "BajoCero"."asignacion_vehiculo" ADD CONSTRAINT "asignacion_vehiculo_id_repartidor_fkey" FOREIGN KEY (repartidor_id) REFERENCES "BajoCero".repartidor(repartidor_id);
ALTER TABLE "BajoCero"."asignacion_vehiculo" ADD CONSTRAINT "asignacion_vehiculo_id_vehiculo_fkey" FOREIGN KEY (vehiculo_id) REFERENCES "BajoCero".vehiculo(vehiculo_id);
ALTER TABLE "BajoCero"."auditoria" ADD CONSTRAINT "auditoria_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."auditoria" ADD CONSTRAINT "auditoria_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."carga_recorrido" ADD CONSTRAINT "carga_recorrido_id_formato_fkey" FOREIGN KEY (formato_id) REFERENCES "BajoCero".formato_paquete(formato_id);
ALTER TABLE "BajoCero"."carga_recorrido" ADD CONSTRAINT "carga_recorrido_id_lote_fkey" FOREIGN KEY (lote_id) REFERENCES "BajoCero".lote(lote_id);
ALTER TABLE "BajoCero"."carga_recorrido" ADD CONSTRAINT "carga_recorrido_id_recorrido_fkey" FOREIGN KEY (recorrido_id) REFERENCES "BajoCero".recorrido(recorrido_id);
ALTER TABLE "BajoCero"."cargo_reposicion" ADD CONSTRAINT "cargo_reposicion_id_empleado_confirma_fkey" FOREIGN KEY (empleado_confirma_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."cargo_reposicion" ADD CONSTRAINT "cargo_reposicion_id_prestamo_fkey" FOREIGN KEY (prestamo_id) REFERENCES "BajoCero".prestamo_activo(prestamo_id);
ALTER TABLE "BajoCero"."cliente" ADD CONSTRAINT "cliente_id_cuenta_cliente_fkey" FOREIGN KEY (cuenta_cliente_id) REFERENCES "BajoCero".cuenta_cliente(cuenta_cliente_id);
ALTER TABLE "BajoCero"."comprobante_pago" ADD CONSTRAINT "comprobante_pago_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."comprobante_pago" ADD CONSTRAINT "comprobante_pago_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."comprobante_pago" ADD CONSTRAINT "comprobante_pago_id_pago_fkey" FOREIGN KEY (pago_id) REFERENCES "BajoCero".pago(pago_id);
ALTER TABLE "BajoCero"."consumo_insumo" ADD CONSTRAINT "consumo_insumo_id_insumo_fkey" FOREIGN KEY (insumo_id) REFERENCES "BajoCero".insumo(insumo_id);
ALTER TABLE "BajoCero"."consumo_insumo" ADD CONSTRAINT "consumo_insumo_id_orden_fkey" FOREIGN KEY (orden_id) REFERENCES "BajoCero".orden_produccion(orden_id);
ALTER TABLE "BajoCero"."credito_cliente" ADD CONSTRAINT "credito_cliente_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."credito_cliente" ADD CONSTRAINT "credito_cliente_id_empleado_autoriza_fkey" FOREIGN KEY (empleado_autoriza_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."detalle_pedido" ADD CONSTRAINT "detalle_pedido_id_insumo_fkey" FOREIGN KEY (insumo_id) REFERENCES "BajoCero".insumo(insumo_id);
ALTER TABLE "BajoCero"."detalle_pedido" ADD CONSTRAINT "detalle_pedido_id_pedido_fkey" FOREIGN KEY (pedido_id) REFERENCES "BajoCero".pedido_insumo(pedido_id);
ALTER TABLE "BajoCero"."detalle_pedido_cliente" ADD CONSTRAINT "detalle_pedido_cliente_id_formato_fkey" FOREIGN KEY (formato_id) REFERENCES "BajoCero".formato_paquete(formato_id);
ALTER TABLE "BajoCero"."detalle_pedido_cliente" ADD CONSTRAINT "detalle_pedido_cliente_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."detalle_recepcion" ADD CONSTRAINT "detalle_recepcion_id_almacenamiento_fkey" FOREIGN KEY (almacenamiento_id) REFERENCES "BajoCero".almacenamiento(almacenamiento_id);
ALTER TABLE "BajoCero"."detalle_recepcion" ADD CONSTRAINT "detalle_recepcion_id_insumo_fkey" FOREIGN KEY (insumo_id) REFERENCES "BajoCero".insumo(insumo_id);
ALTER TABLE "BajoCero"."detalle_recepcion" ADD CONSTRAINT "detalle_recepcion_id_recepcion_fkey" FOREIGN KEY (recepcion_id) REFERENCES "BajoCero".recepcion_pedido(recepcion_id);
ALTER TABLE "BajoCero"."detalle_venta" ADD CONSTRAINT "detalle_venta_id_formato_fkey" FOREIGN KEY (formato_id) REFERENCES "BajoCero".formato_paquete(formato_id);
ALTER TABLE "BajoCero"."detalle_venta" ADD CONSTRAINT "detalle_venta_id_lote_fkey" FOREIGN KEY (lote_id) REFERENCES "BajoCero".lote(lote_id);
ALTER TABLE "BajoCero"."detalle_venta" ADD CONSTRAINT "detalle_venta_id_venta_fkey" FOREIGN KEY (venta_id) REFERENCES "BajoCero".venta(venta_id);
ALTER TABLE "BajoCero"."devolucion_activo" ADD CONSTRAINT "devolucion_activo_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."devolucion_activo" ADD CONSTRAINT "devolucion_activo_id_entrega_fkey" FOREIGN KEY (entrega_id) REFERENCES "BajoCero".entrega(entrega_id);
ALTER TABLE "BajoCero"."devolucion_activo" ADD CONSTRAINT "devolucion_activo_id_prestamo_fkey" FOREIGN KEY (prestamo_id) REFERENCES "BajoCero".prestamo_activo(prestamo_id);
ALTER TABLE "BajoCero"."direccion_cliente" ADD CONSTRAINT "direccion_cliente_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."direccion_cliente" ADD CONSTRAINT "direccion_cliente_id_zona_fkey" FOREIGN KEY (zona_id) REFERENCES "BajoCero".zona_cobertura(zona_id);
ALTER TABLE "BajoCero"."empleado" ADD CONSTRAINT "empleado_id_cuenta_empleado_fkey" FOREIGN KEY (cuenta_empleado_id) REFERENCES "BajoCero".cuenta_empleado(cuenta_empleado_id);
ALTER TABLE "BajoCero"."entrega" ADD CONSTRAINT "entrega_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."entrega" ADD CONSTRAINT "entrega_id_recorrido_fkey" FOREIGN KEY (recorrido_id) REFERENCES "BajoCero".recorrido(recorrido_id);
ALTER TABLE "BajoCero"."envio_comprobante" ADD CONSTRAINT "envio_comprobante_id_comprobante_fkey" FOREIGN KEY (comprobante_id) REFERENCES "BajoCero".factura(comprobante_id);
ALTER TABLE "BajoCero"."factura" ADD CONSTRAINT "factura_id_venta_fkey" FOREIGN KEY (venta_id) REFERENCES "BajoCero".venta(venta_id);
ALTER TABLE "BajoCero"."formato_paquete" ADD CONSTRAINT "formato_paquete_id_producto_fkey" FOREIGN KEY (producto_id) REFERENCES "BajoCero".producto(producto_id);
ALTER TABLE "BajoCero"."historial_estado_entrega" ADD CONSTRAINT "historial_estado_entrega_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."historial_estado_entrega" ADD CONSTRAINT "historial_estado_entrega_id_entrega_fkey" FOREIGN KEY (entrega_id) REFERENCES "BajoCero".entrega(entrega_id);
ALTER TABLE "BajoCero"."historial_estado_pedido" ADD CONSTRAINT "historial_estado_pedido_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."historial_estado_pedido" ADD CONSTRAINT "historial_estado_pedido_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."historial_estado_pedido" ADD CONSTRAINT "historial_estado_pedido_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."insumo_almacenamiento" ADD CONSTRAINT "insumo_almacenamiento_id_almacenamiento_fkey" FOREIGN KEY (almacenamiento_id) REFERENCES "BajoCero".almacenamiento(almacenamiento_id);
ALTER TABLE "BajoCero"."insumo_almacenamiento" ADD CONSTRAINT "insumo_almacenamiento_id_insumo_fkey" FOREIGN KEY (insumo_id) REFERENCES "BajoCero".insumo(insumo_id);
ALTER TABLE "BajoCero"."intento_entrega" ADD CONSTRAINT "intento_entrega_id_entrega_fkey" FOREIGN KEY (entrega_id) REFERENCES "BajoCero".entrega(entrega_id);
ALTER TABLE "BajoCero"."intento_entrega" ADD CONSTRAINT "intento_entrega_id_repartidor_fkey" FOREIGN KEY (repartidor_id) REFERENCES "BajoCero".repartidor(repartidor_id);
ALTER TABLE "BajoCero"."lote" ADD CONSTRAINT "lote_id_orden_fkey" FOREIGN KEY (orden_id) REFERENCES "BajoCero".orden_produccion(orden_id);
ALTER TABLE "BajoCero"."movimiento_inventario" ADD CONSTRAINT "movimiento_inventario_id_almacenamiento_destino_fkey" FOREIGN KEY (almacenamiento_destino_id) REFERENCES "BajoCero".almacenamiento(almacenamiento_id);
ALTER TABLE "BajoCero"."movimiento_inventario" ADD CONSTRAINT "movimiento_inventario_id_almacenamiento_origen_fkey" FOREIGN KEY (almacenamiento_origen_id) REFERENCES "BajoCero".almacenamiento(almacenamiento_id);
ALTER TABLE "BajoCero"."movimiento_inventario" ADD CONSTRAINT "movimiento_inventario_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."movimiento_inventario" ADD CONSTRAINT "movimiento_inventario_id_formato_fkey" FOREIGN KEY (formato_id) REFERENCES "BajoCero".formato_paquete(formato_id);
ALTER TABLE "BajoCero"."movimiento_inventario" ADD CONSTRAINT "movimiento_inventario_id_insumo_fkey" FOREIGN KEY (insumo_id) REFERENCES "BajoCero".insumo(insumo_id);
ALTER TABLE "BajoCero"."movimiento_inventario" ADD CONSTRAINT "movimiento_inventario_id_lote_fkey" FOREIGN KEY (lote_id) REFERENCES "BajoCero".lote(lote_id);
ALTER TABLE "BajoCero"."notificacion_cliente" ADD CONSTRAINT "notificacion_cliente_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."notificacion_cliente" ADD CONSTRAINT "notificacion_cliente_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."orden_produccion" ADD CONSTRAINT "orden_produccion_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."orden_produccion" ADD CONSTRAINT "orden_produccion_id_producto_fkey" FOREIGN KEY (producto_id) REFERENCES "BajoCero".producto(producto_id);
ALTER TABLE "BajoCero"."pago" ADD CONSTRAINT "pago_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."pago" ADD CONSTRAINT "pago_id_empleado_revisor_fkey" FOREIGN KEY (empleado_revisor_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."pago" ADD CONSTRAINT "pago_id_venta_fkey" FOREIGN KEY (venta_id) REFERENCES "BajoCero".venta(venta_id);
ALTER TABLE "BajoCero"."pago_cargo" ADD CONSTRAINT "pago_cargo_id_cargo_fkey" FOREIGN KEY (cargo_id) REFERENCES "BajoCero".cargo_reposicion(cargo_id);
ALTER TABLE "BajoCero"."pago_cargo" ADD CONSTRAINT "pago_cargo_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."pedido_cliente" ADD CONSTRAINT "pedido_cliente_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."pedido_cliente" ADD CONSTRAINT "pedido_cliente_id_direccion_fkey" FOREIGN KEY (direccion_id) REFERENCES "BajoCero".direccion_cliente(direccion_id);
ALTER TABLE "BajoCero"."pedido_cliente" ADD CONSTRAINT "pedido_cliente_id_empleado_cancela_fkey" FOREIGN KEY (empleado_cancela_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."pedido_cliente" ADD CONSTRAINT "pedido_cliente_id_tarifa_fkey" FOREIGN KEY (tarifa_id) REFERENCES "BajoCero".tarifa_envio(tarifa_id);
ALTER TABLE "BajoCero"."pedido_insumo" ADD CONSTRAINT "pedido_insumo_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."pedido_insumo" ADD CONSTRAINT "pedido_insumo_id_proveedor_fkey" FOREIGN KEY (proveedor_id) REFERENCES "BajoCero".proveedor(proveedor_id);
ALTER TABLE "BajoCero"."perdida_produccion" ADD CONSTRAINT "perdida_produccion_id_lote_fkey" FOREIGN KEY (lote_id) REFERENCES "BajoCero".lote(lote_id);
ALTER TABLE "BajoCero"."prestamo_activo" ADD CONSTRAINT "prestamo_activo_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."prestamo_activo" ADD CONSTRAINT "prestamo_activo_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."prestamo_activo" ADD CONSTRAINT "prestamo_activo_id_entrega_fkey" FOREIGN KEY (entrega_id) REFERENCES "BajoCero".entrega(entrega_id);
ALTER TABLE "BajoCero"."prestamo_activo" ADD CONSTRAINT "prestamo_activo_id_tipo_activo_fkey" FOREIGN KEY (tipo_activo_id) REFERENCES "BajoCero".tipo_activo(tipo_activo_id);
ALTER TABLE "BajoCero"."promocion_producto" ADD CONSTRAINT "promocion_producto_id_producto_fkey" FOREIGN KEY (producto_id) REFERENCES "BajoCero".producto(producto_id);
ALTER TABLE "BajoCero"."promocion_producto" ADD CONSTRAINT "promocion_producto_id_promocion_fkey" FOREIGN KEY (promocion_id) REFERENCES "BajoCero".promocion(promocion_id);
ALTER TABLE "BajoCero"."recepcion_pedido" ADD CONSTRAINT "recepcion_pedido_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."recepcion_pedido" ADD CONSTRAINT "recepcion_pedido_id_pedido_fkey" FOREIGN KEY (pedido_id) REFERENCES "BajoCero".pedido_insumo(pedido_id);
ALTER TABLE "BajoCero"."receta_producto" ADD CONSTRAINT "receta_producto_id_insumo_fkey" FOREIGN KEY (insumo_id) REFERENCES "BajoCero".insumo(insumo_id);
ALTER TABLE "BajoCero"."receta_producto" ADD CONSTRAINT "receta_producto_id_producto_fkey" FOREIGN KEY (producto_id) REFERENCES "BajoCero".producto(producto_id);
ALTER TABLE "BajoCero"."recorrido" ADD CONSTRAINT "recorrido_id_asignacion_fkey" FOREIGN KEY (asignacion_id) REFERENCES "BajoCero".asignacion_vehiculo(asignacion_id);
ALTER TABLE "BajoCero"."recorrido" ADD CONSTRAINT "recorrido_id_empleado_cierre_fkey" FOREIGN KEY (empleado_cierre_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."reembolso" ADD CONSTRAINT "reembolso_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."reembolso" ADD CONSTRAINT "reembolso_id_pago_fkey" FOREIGN KEY (pago_id) REFERENCES "BajoCero".pago(pago_id);
ALTER TABLE "BajoCero"."reembolso" ADD CONSTRAINT "reembolso_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."repartidor" ADD CONSTRAINT "repartidor_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."reserva_stock" ADD CONSTRAINT "reserva_stock_id_lote_id_formato_id_almacenamiento_fkey" FOREIGN KEY (lote_id, formato_id, almacenamiento_id) REFERENCES "BajoCero".stock_lote(lote_id, formato_id, almacenamiento_id);
ALTER TABLE "BajoCero"."reserva_stock" ADD CONSTRAINT "reserva_stock_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."resolucion_entrega_fallida" ADD CONSTRAINT "resolucion_entrega_fallida_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."resolucion_entrega_fallida" ADD CONSTRAINT "resolucion_entrega_fallida_id_entrega_numero_intento_fkey" FOREIGN KEY (entrega_id, numero_intento) REFERENCES "BajoCero".intento_entrega(entrega_id, numero_intento);
ALTER TABLE "BajoCero"."rol_permiso" ADD CONSTRAINT "rol_permiso_id_permiso_fkey" FOREIGN KEY (permiso_id) REFERENCES "BajoCero".permiso(permiso_id);
ALTER TABLE "BajoCero"."rol_permiso" ADD CONSTRAINT "rol_permiso_id_rol_fkey" FOREIGN KEY (rol_id) REFERENCES "BajoCero".rol(rol_id);
ALTER TABLE "BajoCero"."stock_lote" ADD CONSTRAINT "stock_lote_id_almacenamiento_fkey" FOREIGN KEY (almacenamiento_id) REFERENCES "BajoCero".almacenamiento(almacenamiento_id);
ALTER TABLE "BajoCero"."stock_lote" ADD CONSTRAINT "stock_lote_id_formato_fkey" FOREIGN KEY (formato_id) REFERENCES "BajoCero".formato_paquete(formato_id);
ALTER TABLE "BajoCero"."stock_lote" ADD CONSTRAINT "stock_lote_id_lote_fkey" FOREIGN KEY (lote_id) REFERENCES "BajoCero".lote(lote_id);
ALTER TABLE "BajoCero"."tarifa_envio" ADD CONSTRAINT "tarifa_envio_id_zona_fkey" FOREIGN KEY (zona_id) REFERENCES "BajoCero".zona_cobertura(zona_id);
ALTER TABLE "BajoCero"."telefono_proveedor" ADD CONSTRAINT "telefono_proveedor_id_proveedor_fkey" FOREIGN KEY (proveedor_id) REFERENCES "BajoCero".proveedor(proveedor_id);
ALTER TABLE "BajoCero"."venta" ADD CONSTRAINT "venta_id_cliente_fkey" FOREIGN KEY (cliente_id) REFERENCES "BajoCero".cliente(cliente_id);
ALTER TABLE "BajoCero"."venta" ADD CONSTRAINT "venta_id_empleado_fkey" FOREIGN KEY (empleado_id) REFERENCES "BajoCero".empleado(empleado_id);
ALTER TABLE "BajoCero"."venta" ADD CONSTRAINT "venta_id_pedido_cliente_fkey" FOREIGN KEY (pedido_cliente_id) REFERENCES "BajoCero".pedido_cliente(pedido_cliente_id);
ALTER TABLE "BajoCero"."venta_promocion" ADD CONSTRAINT "venta_promocion_id_promocion_fkey" FOREIGN KEY (promocion_id) REFERENCES "BajoCero".promocion(promocion_id);
ALTER TABLE "BajoCero"."venta_promocion" ADD CONSTRAINT "venta_promocion_id_venta_fkey" FOREIGN KEY (venta_id) REFERENCES "BajoCero".venta(venta_id);
ALTER TABLE "BajoCero"."zona_repartidor" ADD CONSTRAINT "zona_repartidor_id_repartidor_fkey" FOREIGN KEY (repartidor_id) REFERENCES "BajoCero".repartidor(repartidor_id);
ALTER TABLE "BajoCero"."zona_repartidor" ADD CONSTRAINT "zona_repartidor_id_zona_fkey" FOREIGN KEY (zona_id) REFERENCES "BajoCero".zona_cobertura(zona_id);

