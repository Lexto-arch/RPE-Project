@echo off
REM ============================================================
REM  publicar_legacy.bat - Compila y empaqueta Restaurante POS
REM  para versiones antiguas de Windows (Windows 7 / Vista / 8)
REM ============================================================

setlocal

echo.
echo ===================================================
echo  Restaurante POS - Generador de instalador LEGADO
echo  (Compatibilidad: Windows Vista, Windows 7, 8, 10, 11)
echo ===================================================
echo.

REM 1) Compilar el proyecto en modo Release (Target: net48)
echo [1/3] Compilando aplicacion para .NET Framework 4.8 / Windows 7 / Vista...
echo.
dotnet build PosSystem.App\PosSystem.App.Legacy.csproj -c Release

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Fallo la compilacion de la version legada.
    pause
    exit /b 1
)
echo.
echo       Compilacion legada exitosa.
echo.

REM 2) Verificar ejecutable
set "EXE_PATH=PosSystem.App\bin\Release\net48\PosSystem.App.Legacy.exe"
if not exist "%EXE_PATH%" (
    echo [ERROR] No se encontro el ejecutable legado en:
    echo   %EXE_PATH%
    pause
    exit /b 1
)
echo [2/3] Ejecutable encontrado:
echo       %EXE_PATH%
echo.

REM 3) Compilar el instalador con Inno Setup
echo [3/3] Compilando instalador legado con Inno Setup...
set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
    set "ISCC=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
)
if not exist "%ISCC%" (
    set "ISCC=C:\Program Files\Inno Setup 6\ISCC.exe"
)
if not exist "%ISCC%" (
    echo.
    echo [AVISO] Inno Setup no esta instalado en las rutas por defecto.
    echo          Si tienes Inno Setup instalado, compila manualmente:
    echo          ISCC.exe installer\installer_legacy.iss
    echo.
    pause
    exit /b 0
)

"%ISCC%" installer\installer_legacy.iss

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Fallo la compilacion del instalador legado.
    pause
    exit /b 1
)

set "SETUP_OUTPUT=installer\output\CelyPOS-Setup-1.0.0-Legacy-Win7-Vista.exe"
set "DESKTOP_PATH=%USERPROFILE%\Desktop\CelyPOS-Setup-1.0.0-Legacy-Win7-Vista.exe"

if exist "%SETUP_OUTPUT%" (
    copy /Y "%SETUP_OUTPUT%" "%DESKTOP_PATH%" >nul
)

echo.
echo ===================================================
echo  LISTO - INSTALADOR LEGADO GENERADO
echo ===================================================
echo.
echo Instalador legado generado en:
echo   %SETUP_OUTPUT%
echo.
if exist "%DESKTOP_PATH%" (
    echo Se ha copiado una copia directamente a tu Escritorio:
    echo   %DESKTOP_PATH%
)
echo.
pause
