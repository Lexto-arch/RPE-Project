# RPE — Sistema Integral de Gestión Empresarial

**Empresa Contratante:** Grupo Nova Empresarial, S.A. de C.V.  
**Desarrollador:** Jostyn Alexander Henríquez Martínez  
**Lenguaje y Framework:** C# (.NET 10) / Windows Forms + Entity Framework Core  
**Base de Datos:** SQLite Relacional con migración automática y siembra de datos  
**Versión:** 1.0 Enterprise  

---

##  Módulos del Sistema

1. **Tablero / Dashboard:** Indicadores clave de rendimiento (KPIs), ventas y compras del día, alertas de stock bajo/crítico y solicitudes pendientes de RRHH.
2. **Recursos Humanos (RRHH):**
   * Gestión completa de Empleados.
   * Expediente Digital (historial salarial, de puestos, vacaciones, ausencias y documentos adjuntos).
   * Control de Asistencia diaria y cálculo de horas/tardanzas (con soporte PIN).
   * Gestión y Aprobación de Vacaciones y Permisos Laborales.
   * Departamentos, Puestos de Trabajo y Horarios.
3. **Inventario:**
   * Catálogo maestro de Productos con SKU y Códigos de Barras.
   * Categorías, Marcas, Unidades de Medida y Proveedores.
   * Existencias en tiempo real y valoración de inventario.
   * Movimientos (Kardex general) y Conteo Físico de inventario.
   * Ajuste de stock con auditoría.
4. **Compras:** Registro de órdenes y compras a proveedores con incremento automático de existencias.
5. **Ventas y POS:**
   * Terminal Punto de Venta (POS) optimizado para alta velocidad con atajos y lector de código de barras.
   * Clientes, historial de comprobantes y anulación controlada de ventas.
6. **Cajas:** Apertura de caja, fondo inicial, control de turnos, arqueo y cierre con cálculo de diferencias.
7. **Centro de Reportes:** Reportes detallados de Ventas, Inventario, RRHH y Cajas con exportación directa a Excel/CSV.
8. **Seguridad y Usuarios:** Gestión de usuarios, reseteo de claves y matriz de permisos granulares por rol.
9. **Configuración Empresarial:** Datos de la empresa, sucursales y copias de seguridad de la base de datos.
10. **Auditoría:** Registro completo de trazabilidad (quién, cuándo, qué, valores anteriores/nuevos e IP).

---

##  Instrucciones de Ejecución

1. **Compilar la solución:**
   ```bash
   dotnet build Backend/RPE.slnx
   ```

2. **Ejecutar la aplicación de escritorio:**
   ```bash
   dotnet run --project Backend/src/RPE.Escritorio/RPE.Escritorio.csproj
   ```

3. **Credenciales por defecto:**
   * **Usuario:** `admin`
   * **Contraseña:** `Admin123*`

4. **Ejecutar pruebas unitarias:**
   ```bash
   dotnet test Tests/RPE.Tests/RPE.Tests.csproj
   ```

---

## Documentación

Consulte la carpeta `Documentation/` para:
* [Manual de Instalación y Ejecución](file:///c:/Users/Usuario/Desktop/RPE/Documentation/Manual_Instalacion_Ejecucion.md)
* [Manual de Usuario y Módulos](file:///c:/Users/Usuario/Desktop/RPE/Documentation/Manual_Usuario_Modulos.md)
* [Manual Administrativo y Seguridad](file:///c:/Users/Usuario/Desktop/RPE/Documentation/Manual_Administrativo_Seguridad.md)
* [Estructura y Diseño de Base de Datos](file:///c:/Users/Usuario/Desktop/RPE/Documentation/Estructura_Base_Datos.md)
* [Manual de Respaldo y Recuperación](file:///c:/Users/Usuario/Desktop/RPE/Documentation/Manual_Respaldo_Recuperacion.md)
