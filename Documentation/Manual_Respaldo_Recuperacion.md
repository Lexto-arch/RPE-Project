# Manual de Respaldo y Recuperación — RPE

---

## 1. Generación de Copias de Seguridad (Backup)

El sistema RPE cuenta con un módulo integrado de copias de seguridad accesible desde:
**Menú Principal > Configuración > Copias de Seguridad (Backup)**.

### Proceso de Generación
1. Ingrese con credenciales de **Superadministrador** o con el permiso `configuracion.ver`.
2. Haga clic en el botón **"💾 Crear Copia de Seguridad (.bak)"**.
3. El sistema generará una copia consistente de la base de datos `rpe.db` en la carpeta `Respaldos` del directorio de datos de la aplicación con la estampa de tiempo:
   ```text
   RPE_Backup_YYYYMMDD_HHMMSS.bak
   ```
4. La operación quedará asentada en la bitácora de auditoría.

---

## 2. Restauración de Base de Datos

En caso de contingencia, migración de servidor o recuperación ante desastres:

1. Detenga la ejecución de la aplicación `RPE.Escritorio`.
2. Ubique el archivo de respaldo deseado (ej. `RPE_Backup_20260923_143000.bak`).
3. Reemplace el archivo `rpe.db` en la ruta de datos activa con una copia del archivo `.bak` renombrado a `rpe.db`.
4. Inicie la aplicación. El sistema validará la estructura y continuará operando normalmente.
