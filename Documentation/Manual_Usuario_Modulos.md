# Manual de Usuario y Guía de Módulos — RPE

El sistema **RPE (Recursos, Personal y Empresa)** para Grupo Nova Empresarial centraliza la operación integral del negocio a través de una interfaz de escritorio Windows Forms con arquitectura MDI moderna y responsiva.

---

## 1. Inicio de Sesión y Tablero Principal (Dashboard)

* **Inicio de Sesión:** Permite el ingreso seguro mediante usuario/correo y contraseña cifrada con PBKDF2 + Salt. Bloqueo tras intentos fallidos y soporte para cambio obligatorio de contraseña.
* **Tablero Principal (Dashboard):** Se abre automáticamente al ingresar. Muestra:
  * **Tarjetas KPI:** Ventas de Hoy ($), Compras de Hoy ($), Total Productos, Stock Bajo / Crítico, Empleados Activos, Cajas Abiertas.
  * **Alertas de Inventario:** Lista de productos con existencias por debajo del mínimo o agotados.
  * **Solicitudes Pendientes:** Vacaciones y permisos que requieren revisión y aprobación de RRHH.
  * **Ventas Recientes:** Resumen en tiempo real de los últimos comprobantes emitidos.

---

## 2. Módulo de Recursos Humanos (RRHH)

* **Empleados:**
  * Registro y gestión completa: DUI, Nombres, Apellidos, Salario, Departamento, Puesto, Estado (Activo, Inactivo, Suspendido, Vacaciones, Retirado).
  * Opciones de Cambio Salarial y Cambio de Puesto con registro histórico.
  * **Expediente Digital:** Visualización integral del historial salarial, historial de cargos, vacaciones tomadas, permisos solicitados y adjuntos digitales (contratos, certificaciones).
* **Control de Asistencia:**
  * Registro diario con cálculo automático de horas trabajadas, retrasos y horas extras.
  * Marcaje manual y marcaje rápido por código PIN.
* **Vacaciones:**
  * Registro de solicitudes de vacaciones por empleado y control de días disponibles.
  * Flujo de aprobación / rechazo por personal autorizado.
* **Permisos y Ausencias:**
  * Registro de motivos (médico, personal, emergencia, incapacidad).
  * Aprobación con trazabilidad en bitácora.
* **Catálogos de RRHH:** Departamentos, Puestos de Trabajo y Horarios laborales semanales.

---

## 3. Módulo de Inventario

* **Productos:** Registro con SKU, Código de Barras, Categoría, Marca, Unidad de Medida, Proveedor, Precios de Costo y Venta, Existencias y Alertas de Stock.
* **Catálogos de Inventario:** Categorías, Marcas, Unidades de Medida y Proveedores.
* **Existencias de Inventario:** Vista en tiempo real del stock disponible y valorización de inventario.
* **Movimientos (Kardex):** Bitácora histórica inmutable de cada Entrada, Salida, Ajuste o Devolución.
* **Inventario Físico:** Módulo de conteo físico y conciliación automática sistema vs conteo real.
* **Ajuste de Stock:** Registro de mermas, sobrantes y correcciones autorizadas con auditoría obligatoria.

---

## 4. Módulo de Compras

* Registro de compras a proveedores con detalle de productos, cantidades, precios unitarios, descuentos e impuestos.
* Recepción de mercadería con incremento automático en las existencias de inventario (Regla de Negocio).

---

## 5. Módulo de Ventas y Punto de Venta (POS)

* **Punto de Venta (POS):**
  * Búsqueda ágil y escaneo de código de barras.
  * Modificación de cantidades y aplicación de descuentos.
  * Selección de cliente (o Consumidor Final) y método de pago (Efectivo, Tarjeta, Transferencia).
  * Cálculo automático de cambio y emisión de comprobante.
  * Reducción automática de inventario e integración con caja activa.
* **Historial de Ventas:** Consulta y anulación controlada de ventas (genera movimiento inverso de inventario y registro de auditoría).
* **Clientes:** Administración de cartera de clientes, DUI/NIT, teléfono y dirección.

---

## 6. Módulo de Caja

* **Apertura de Caja:** Registro de usuario responsable, fecha/hora y fondo inicial.
* **Movimientos de Caja:** Entradas y salidas de efectivo justificadas.
* **Cierre de Caja:** Arqueo ciego/comparativo (efectivo esperado vs contado), cálculo y registro de diferencias. Cierre definitivo inmutable.

---

## 7. Módulo de Reportes

Centro unificado con filtros por rango de fechas, departamento, categoría y exportación instantánea a Excel (CSV con formato UTF-8):
* **Reportes de Ventas:** Por período, por producto, por categoría, por método de pago y por vendedor.
* **Reportes de Inventario:** Existencias valorizadas, stock bajo, agotados, kardex general y más vendidos.
* **Reportes de RRHH:** Asistencia diaria, tardanzas, ausencias, vacaciones y nómina mensual de salarios.
* **Reportes de Caja:** Historial de aperturas, ventas en efectivo, cierres y diferencias.
