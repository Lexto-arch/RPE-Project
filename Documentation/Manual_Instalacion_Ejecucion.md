# Manual de Instalación y Ejecución — Sistema RPE

**Proyecto:** Sistema Integral de Gestión Empresarial RPE  
**Empresa:** Grupo Nova Empresarial, S.A. de C.V.  
**Tecnología:** .NET 10 / C# Windows Forms (RPE.Escritorio) + Entity Framework Core SQLite

---

## 1. Requisitos del Sistema

* **Sistema Operativo:** Windows 10 / 11 o Windows Server 2019 / 2022.
* **Entorno de Ejecución:** .NET 10 SDK o Runtime de Escritorio (.NET Desktop Runtime 10.x).
* **Espacio en Disco:** Mínimo 500 MB libres para la aplicación y base de datos local SQLite.
* **Memoria RAM:** Mínimo 4 GB (Recomendado 8 GB).

---

## 2. Compilación del Proyecto

Abra una consola de PowerShell o Terminal en la raíz del proyecto y ejecute:

```bash
dotnet build Backend/RPE.slnx
```

---

## 3. Ejecución de la Aplicación de Escritorio (Windows Forms)

Para iniciar la aplicación de Windows Forms directamente:

```bash
dotnet run --project Backend/src/RPE.Escritorio/RPE.Escritorio.csproj
```

La aplicación inicializará y migrará automáticamente la base de datos relacional SQLite (`rpe.db`) y cargará la siembra de datos inicial (roles, permisos, usuario administrador, catálogos base).

---

## 4. Credenciales de Acceso por Defecto

* **Usuario:** `admin` (o `admin@gruponova.sv`)
* **Contraseña inicial:** `Admin123*`
* **Rol:** Superadministrador (Acceso Total)

---

## 5. Ejecución de Pruebas Automatizadas

Para validar la integridad de la lógica de negocio y pruebas unitarias:

```bash
dotnet test Tests/RPE.Tests/RPE.Tests.csproj
```
