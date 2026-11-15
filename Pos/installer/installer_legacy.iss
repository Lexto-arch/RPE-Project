; ============================================================
; Script Inno Setup - Restaurante POS (Versión Legada)
; Compatible con Windows Vista, Windows 7, Windows 8, 10 y 11
; ============================================================

#define MyAppName "Restaurante POS (Versión Legada)"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Restaurante"
#define MyAppURL "https://restaurante.local"
#define MyAppExeName "PosSystem.App.Legacy.exe"

[Setup]
AppId={{8F3A2B1C-4D5E-4F6A-9B8C-1D2E3F4A5B6D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
OutputDir=..\installer\output
OutputBaseFilename=CelyPOS-Setup-{#MyAppVersion}-Legacy-Win7-Vista
SetupIconFile=restaurante.ico
Compression=lzma2/ultra64
SolidCompression=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
; MinVersion=6.1 permite la instalacion en Windows 7 (6.1), Windows 8/10/11
MinVersion=6.1
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
WizardStyle=modern
DisableDirPage=no
DisableProgramGroupPage=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
spanish.BeveledLabel=Cely POS v{#MyAppVersion} (Win 7/Vista Compatible)
spanish.SetupWindowTitle=Instalador Legado de {#MyAppName}

[CustomMessages]
spanish.CreateDesktopIcon=Crear acceso directo en el &Escritorio
spanish.LaunchAfterInstall=Iniciar {#MyAppName} al finalizar

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "Accesos directos:"; Flags: checkablealone
Name: "launchafter"; Description: "{cm:LaunchAfterInstall}"; GroupDescription: "Opciones:"; Flags: checkablealone

[Files]
Source: "..\PosSystem.App\bin\Release\net48\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; IconIndex: 0
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; IconIndex: 0; Tasks: desktopicon
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"; IconFilename: "{app}\{#MyAppExeName}"; IconIndex: 0

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchAfterInstall}"; Flags: nowait postinstall skipifsilent; Tasks: launchafter

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
end;
