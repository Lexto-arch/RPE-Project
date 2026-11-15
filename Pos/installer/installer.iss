; ============================================================
; Script Inno Setup - American USA POS
; Genera un instalador profesional con icono y acceso directo
; ============================================================

#define MyAppName "American USA"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "American USA"
#define MyAppURL "https://americanusa.local"
#define MyAppExeName "PosSystem.App.exe"

[Setup]
; Identificador único de la aplicación (no repetir en otros installers)
AppId={{8F3A2B1C-4D5E-4F6A-9B8C-1D2E3F4A5B6C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
; Carpeta donde se compila el instalador
OutputDir=..\installer\output
; Nombre del instalador
OutputBaseFilename=AmericanUSA-Setup-{#MyAppVersion}
; Icono del instalador (ventana de instalación)
SetupIconFile=restaurante.ico
; Compresión máxima
Compression=lzma2/ultra64
SolidCompression=yes
; Privilegios: pide "Sí" al UAC para instalarse en Archivos de Programa
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
; Versión mínima de Windows
MinVersion=10.0
; Carpeta de instalación por defecto
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
; Estilo visual moderno
WizardStyle=modern
; Permite al usuario elegir instalar para "Todos" o "Solo yo"
DisableDirPage=no
DisableProgramGroupPage=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
spanish.BeveledLabel=American USA v{#MyAppVersion}
spanish.SetupWindowTitle=Instalador de {#MyAppName}

[CustomMessages]
spanish.CreateDesktopIcon=Crear acceso directo en el &Escritorio
spanish.LaunchAfterInstall=Iniciar {#MyAppName} al finalizar

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "Accesos directos:"; Flags: checkablealone
Name: "launchafter"; Description: "{cm:LaunchAfterInstall}"; GroupDescription: "Opciones:"; Flags: checkablealone

[Files]
; El ejecutable autocontenido (incluye runtime de .NET, no necesita instalación)
Source: "..\PosSystem.App\bin\Release\net10.0-windows\win-x64\publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
; NOTA: si el publish deja otros archivos (e.g. .pdb, .deps.json), añadirlos aquí.
; Para un single-file real solo se copia el .exe; los nativos se extraen a %TEMP%.

[Icons]
; Acceso directo en el menú inicio
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; IconIndex: 0
; Acceso directo en el escritorio (tarea "desktopicon")
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; IconIndex: 0; Tasks: desktopicon
; Acceso directo de desinstalación
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"; IconFilename: "{app}\{#MyAppExeName}"; IconIndex: 0

[Run]
; Opción de lanzar al finalizar (tarea "launchafter")
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchAfterInstall}"; Flags: nowait postinstall skipifsilent; Tasks: launchafter

[UninstallDelete]
; Limpia la base de datos y configuración al desinstalar (opcional, comentado)
;Type: filesandordirs; Name: "{app}\restaurante.db"

[Code]
// Mensaje de bienvenida personalizado
function InitializeSetup(): Boolean;
begin
  Result := True;
end;
