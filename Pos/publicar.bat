@echo off
REM Posicionarse siempre en la carpeta del .bat
cd /d "%~dp0"

echo.
echo ============================================
echo  American USA - Compilar y actualizar
echo ============================================
echo.

REM ---- Compilar ----
echo Compilando... (puede tardar 1-3 minutos)
echo.

dotnet publish "PosSystem.App\PosSystem.App.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:PublishReadyToRun=true

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Fallo la compilacion.
    pause
    exit /b 1
)

echo.
echo Compilacion exitosa.
echo.

REM ---- Ruta del ejecutable generado ----
set "EXE_SRC=PosSystem.App\bin\Release\net10.0-windows\win-x64\publish\PosSystem.App.exe"

if not exist "%EXE_SRC%" (
    echo [ERROR] No se encontro: %EXE_SRC%
    pause
    exit /b 1
)

REM ---- Copiar a rutas donde pueda estar instalada la app ----
set "UPDATED=0"

set "DEST1=C:\Program Files\American USA\PosSystem.App.exe"
set "DEST2=C:\Program Files (x86)\American USA\PosSystem.App.exe"
set "DEST3=%LocalAppData%\Programs\American USA\PosSystem.App.exe"
set "DEST4=%UserProfile%\Desktop\AmericanUSA\PosSystem.App.exe"
set "DEST5=%UserProfile%\Desktop\Desktop\AmericanUSA\PosSystem.App.exe"

for %%D in ("%DEST1%" "%DEST2%" "%DEST3%" "%DEST4%" "%DEST5%") do (
    if exist "%%~D" (
        echo Actualizando: %%~D
        copy /Y "%EXE_SRC%" "%%~D" >nul
        if %ERRORLEVEL% EQU 0 (
            echo [OK] Actualizado.
            set "UPDATED=1"
        ) else (
            echo [AVISO] No se pudo copiar. Intenta ejecutar como Administrador.
        )
    )
)

REM ---- Si no se encontro ninguna instalacion, copiar al escritorio ----
if "%UPDATED%"=="0" (
    echo No se encontro la app instalada en rutas estandar.
    echo Copiando el ejecutable actualizado al Escritorio...
    copy /Y "%EXE_SRC%" "%UserProfile%\Desktop\AmericanUSA.exe" >nul
    if %ERRORLEVEL% EQU 0 (
        echo.
        echo [OK] Archivo copiado al Escritorio: AmericanUSA.exe
        echo      Usa ese archivo para ejecutar la aplicacion.
    ) else (
        echo [ERROR] No se pudo copiar al escritorio.
        echo El .exe esta aqui: %CD%\%EXE_SRC%
    )
)

echo.
echo ============================================
echo  LISTO - Cierra la app y vuelve a abrirla
echo ============================================
echo.
pause
