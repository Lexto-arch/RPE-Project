# Estructura y Diseño de la Base de Datos — RPE

La base de datos relacional del sistema **RPE** está modelada con Entity Framework Core sobre SQLite (totalmente portable y compatible con migración a SQL Server o PostgreSQL sin cambios en la capa de negocio).

---

## 1. Esquema Relacional de Tablas

### Seguridad y Control de Acceso
* `Usuarios`: Cuentas de usuario con hash de contraseña PBKDF2, salt, rol y sucursal.
* `Roles`: Catálogo de roles del sistema.
* `Permisos`: Catálogo de permisos individuales (ej. `ventas.crear`, `inventario.ajustar`).
* `RolesPermisos`: Relación muchos a muchos entre roles y permisos.
* `UsuariosPermisos`: Permisos excepcionales asignados directamente a un usuario.

### Recursos Humanos (RRHH)
* `Departamentos`: Estructura departamental de la organización.
* `Puestos`: Puestos de trabajo vinculados a departamentos con rangos salariales min/max.
* `Empleados`: Información personal, laboral, salarial y de contacto.
* `Horarios`: Plantillas de horarios semanales con horas de entrada y salida por día.
* `Asistencias`: Registro diario con marcajes de entrada, salida y cálculo de tardanzas/extras.
* `PinesEmpleados`: PIN cifrado para marcaje rápido en terminales.
* `SolicitudesVacaciones`: Solicitudes con fechas de inicio/fin, días solicitados y aprobación.
* `PermisosEmpleados`: Permisos laborales, ausencias e incapacidades justificadas.
* `ExpedienteEmpleados`: Archivos y documentos digitales adjuntos al expediente.
* `CambiosSalariales`: Historial inmutable de incrementos y cambios de sueldo.
* `CambiosPuesto`: Historial de traslados, promociones y cambios de departamento.

### Inventario y Catálogos
* `Categorias`: Agrupación de productos.
* `Marcas`: Fabricantes y marcas comerciales.
* `UnidadesMedida`: Unidades de despacho (u, kg, lt, caja).
* `Proveedores`: Datos fiscales, comerciales y de pago de proveedores.
* `Productos`: Catálogo maestro de productos con existencias, precios y límites de stock.
* `MovimientosInventario`: Historial inmutable de entradas, salidas, ajustes y devoluciones.
* `InventariosFisicos` y `DetallesInventarioFisico`: Registro de conteos físicos y conciliación.

### Ventas y Compras
* `Clientes`: Registro de clientes particulares y corporativos.
* `Ventas` y `DetallesVenta`: Facturación con cliente, caja, método de pago, ítems y totales.
* `Compras` y `DetallesCompra`: Adquisición de mercadería a proveedores con actualización automática de existencias.

### Cajas y Auditoría
* `Cajas` y `MovimientosCaja`: Control de turnos, aperturas, ingresos, egresos y cierres.
* `Auditorias`: Registro de auditoría de cada transacción crítica con IP y usuario.
* `LogErrores`: Registro interno de excepciones técnicas para diagnóstico.
* `Empresa` y `Sucursales`: Datos de la empresa, sucursales y configuración global.
