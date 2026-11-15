@echo off
setlocal EnableExtensions EnableDelayedExpansion
title RPE - Compilar y generar ejecutable

set "PROYECTO=Backend\src\RPE.Escritorio\RPE.Escritorio.csproj"
set "NOMBRE=RPE"
set "CONFIG=Release"
set "RID=win-x64"
set "SALIDA=%~dp0build\publish"

echo.
echo ==========================================================
echo   RPE - Compilador de ejecutable
echo ==========================================================
echo.

pushd "%~dp0"

call :ResolverEscritorio
call :Validar

echo [1/4] Limpiando compilaciones anteriores...
if exist "%SALIDA%" rmdir /S /Q "%SALIDA%" >nul 2>&1
dotnet clean "%PROYECTO%" -c %CONFIG% -v quiet -nologo
if errorlevel 1 goto :fallo
echo       OK
echo.

echo [2/4] Restaurando paquetes NuGet...
dotnet restore "%PROYECTO%" -v minimal -nologo
if errorlevel 1 goto :fallo
echo       OK
echo.

echo [3/4] Publicando (%CONFIG% / %RID%, archivo unico)...
dotnet publish "%PROYECTO%" -c %CONFIG% -r %RID% --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true ^
  -p:PublishTrimmed=false ^
  -p:DebugType=none ^
  -o "%SALIDA%" ^
  -v minimal -nologo
if errorlevel 1 goto :fallo
echo       OK
echo.

if not exist "%SALIDA%\" goto :sinExe
set "ORIGEN="
for %%F in ("%SALIDA%\*.exe") do if not defined ORIGEN set "ORIGEN=%%~fF"
if not defined ORIGEN goto :sinExe

echo [4/4] Copiando ejecutable al Escritorio...
copy /Y "%ORIGEN%" "%ESCRITORIO%\%NOMBRE%.exe" >nul
if errorlevel 1 goto :fallo
echo       OK
echo.

echo ==========================================================
echo   LISTO
echo   Ejecutable: %ESCRITORIO%\%NOMBRE%.exe
echo   Base de datos: %%LOCALAPPDATA%%\RPE\rpe.db
echo ==========================================================
echo.
popd
pause
exit /b 0

:Validar
where dotnet >nul 2>&1
if errorlevel 1 (
  echo [ERROR] No se encontro 'dotnet' en el PATH.
  echo         Instala el SDK .NET 10: https://dotnet.microsoft.com/download
  goto :fallo
)

if not exist "%PROYECTO%" (
  echo [ERROR] No existe el proyecto: %PROYECTO%
  echo         Coloca este .bat en la carpeta raiz del repositorio RPE.
  goto :fallo
)

powershell -NoProfile -Command "if (Get-Process -Name %NOMBRE% -ErrorAction SilentlyContinue) { exit 1 } else { exit 0 }"
if errorlevel 1 (
  if /I "%~1"=="/forcer" (
    echo [AVISO] Cerrando %NOMBRE%.exe en ejecucion...
    taskkill /F /IM %NOMBRE%.exe >nul 2>&1
    timeout /t 2 /nobreak >nul
  ) else (
    echo [ERROR] %NOMBRE%.exe esta en ejecucion y bloquea la copia al Escritorio.
    echo         Cierra la aplicacion y ejecuta este .bat de nuevo.
    echo         Para cerrarla automaticamente:  CompilarEjecutable.bat /forcer
    goto :fallo
  )
)
goto :eof

:ResolverEscritorio
set "ESCRITORIO="
if exist "%USERPROFILE%\Desktop\" set "ESCRITORIO=%USERPROFILE%\Desktop"
if not defined ESCRITORIO if defined OneDrive if exist "%OneDrive%\Desktop\" set "ESCRITORIO=%OneDrive%\Desktop"
if not defined ESCRITORIO if defined OneDriveConsumer if exist "%OneDriveConsumer%\Desktop\" set "ESCRITORIO=%OneDriveConsumer%\Desktop"
if not defined ESCRITORIO if defined OneDriveCommercial if exist "%OneDriveCommercial%\Desktop\" set "ESCRITORIO=%OneDriveCommercial%\Desktop"
if not defined ESCRITORIO set "ESCRITORIO=%USERPROFILE%\Desktop"
if not exist "%ESCRITORIO%" mkdir "%ESCRITORIO%" >nul 2>&1
echo       Escritorio: %ESCRITORIO%
goto :eof

:sinExe
echo [ERROR] La publicacion no genero ningun .exe en:
echo         %SALIDA%
goto :fallo

:fallo
echo.
echo ==========================================================
echo   COMPILACION FALLIDA - revisa el log de arriba
echo ==========================================================
echo.
popd
pause
exit /b 1
