# Manual Administrativo, Seguridad y Auditoría — RPE

---

## 1. Arquitectura de Seguridad y Autenticación

El sistema implementa los más altos estándares de seguridad corporativa:

* **Almacenamiento de Credenciales:** Las contraseñas se almacenan empleando el estándar criptográfico **PBKDF2 (Rfc2898)** con 100,000 iteraciones, algoritmo SHA-256 y un **Salt aleatorio de 16 bytes** por usuario. Nunca se guardan contraseñas en texto plano.
* **Control de Intentos Fallidos:** Bloqueo temporal automático ante intentos reiterados de inicio de sesión fallidos.
* **Cambio Obligatorio de Contraseña:** Capacidad para forzar el cambio de clave en el primer inicio de sesión o tras un reseteo administrativo.

---

## 2. Matriz de Permisos Granulares y Roles

El sistema no se basa únicamente en roles rígidos; utiliza una **matriz de permisos granulares** (`ventas.ver`, `ventas.crear`, `ventas.anular`, `inventario.ver`, `inventario.ajustar`, `empleados.editar`, etc.):

* **Superadministrador:** Acceso irrestricto a todos los módulos y configuraciones críticas.
* **Administrador:** Gestión operativa completa sin acceso a configuraciones técnicas sensibles.
* **Recursos Humanos:** Gestión de personal, expedientes, asistencia, horarios, vacaciones y permisos.
* **Supervisor:** Consulta y autorización de operaciones de personal e inventario.
* **Vendedor / POS:** Realización de ventas, consulta de productos y clientes.
* **Encargado de Inventario:** Entradas, salidas, ajustes de existencias y conteos físicos.
* **Roles Personalizados:** Los administradores pueden crear nuevos roles y asignar permisos individuales mediante el módulo **Seguridad > Roles y Permisos Granulares**.

---

## 3. Bitácora de Auditoría (Trazabilidad Total)

Cada acción crítica realizada en el sistema se registra automáticamente en la tabla `Auditorias` con los siguientes datos:
* Fecha y Hora exacta.
* Usuario autenticado.
* Dirección IP del equipo cliente.
* Módulo y Tabla afectada.
* Registro ID.
* Acción realizada (`CREÓ`, `MODIFICÓ`, `ELIMINÓ`, `ANULÓ`, `AJUSTE`).
* Descripción detallada y valores anteriores/nuevos en formato estructurado.

---

## 4. Configuración Empresarial y Sucursales

* **Datos de la Empresa:** Razón social, NIT, teléfono, correo, dirección comercial, símbolo de moneda (`$`, `USD`), tasa de IVA (`13%`) y prefijos/correlativos de facturación.
* **Sucursales:** Creación y gestión de sucursales independientes (ej. Santa Tecla, San Salvador, Santa Ana, San Miguel) con inventarios, cajas y usuarios asignados.
