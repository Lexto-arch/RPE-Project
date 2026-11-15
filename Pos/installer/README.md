# Restaurante POS - Generador de Instalador

Este script automatiza todo el proceso: compila la app como ejecutable
autocontenido (no requiere .NET instalado) y genera un instalador
profesional con icono, acceso directo en escritorio y menu inicio.

## Como usarlo

1. Instala el **SDK de .NET 10** desde
   https://dotnet.microsoft.com/download/dotnet/10.0
2. Instala **Inno Setup 6** desde
   https://jrsoftware.org/isdl.php
3. Doble clic en `publicar.bat` en la raiz del proyecto.

## Salida

- **Ejecutable autocontenido** (sin instalador):
  `PosSystem.App\bin\Release\net10.0-windows\win-x64\publish\PosSystem.App.exe`
  Este .exe se puede copiar a cualquier Windows 10/11 y funciona sin
  instalar nada (incluye el runtime de .NET dentro).

- **Instalador profesional**:
  `installer\output\RestaurantePOS-Setup-1.0.0.exe`
  Instala la app en Archivos de Programa, crea acceso directo en
  escritorio, menu inicio y deja un desinstalador.

## Requisitos en la PC destino

- Windows 10 o superior (x64)
- **Nada mas**. No necesita .NET, no necesita runtime, no necesita
  internet.

## Estructura

```
Pos_System/
├── PosSystem.App/             # Proyecto principal
├── PosSystem.Tests/           # Tests (no se incluyen en el instalador)
├── installer/
│   ├── restaurante.ico        # Icono de la aplicacion
│   ├── installer.iss          # Script Inno Setup
│   ├── README.md              # Este archivo
│   └── output/                # Aqui se genera el instalador
└── publicar.bat               # Script principal (doble clic)
```
