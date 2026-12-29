; Installateur Vigie — un exe par architecture.
; Compiler :
;   ISCC /DARCH=x64 /DPubDir=..\artifacts\publish\win-x64 /DAppVersion=0.1.0 /DAppVersionNumeric=0.1.0.0 installer\vigie.iss
;   ISCC /DARCH=arm64 /DPubDir=..\artifacts\publish\win-arm64 /DAppVersion=0.1.0 /DAppVersionNumeric=0.1.0.0 installer\vigie.iss
; Pré-version : /DAppVersion=0.1.0-alpha.1 /DAppVersionNumeric=0.1.0.0

#ifndef ARCH
  #define ARCH "x64"
#endif
#ifndef PubDir
  #if ARCH == "arm64"
    #define PubDir "..\artifacts\publish\win-arm64"
  #else
    #define PubDir "..\artifacts\publish\win-x64"
  #endif
#endif

#define MyAppName "Vigie"
#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#ifndef AppVersionNumeric
  #define AppVersionNumeric "0.1.0.0"
#endif
#define MyAppVersion AppVersion
#define MyAppPublisher "Dr L. Cruanes"
#define MyAppContact "laurent.cruanes@gmail.com"
#define MyAppURL "https://github.com/Kozavan974/vigie-cabinet"

[Setup]
AppId={{B4E8C1A2-7D93-4F10-A6B5-2C9E8D4F1A70}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
VersionInfoVersion={#AppVersionNumeric}
VersionInfoProductVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
AppContact={#MyAppContact}
DefaultDirName={autopf}\Vigie
DefaultGroupName=Vigie
DisableProgramGroupPage=yes
DisableWelcomePage=yes
DisableDirPage=yes
DisableReadyPage=yes
DisableFinishedPage=yes
PrivilegesRequired=admin
#if ARCH == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
OutputBaseFilename=Vigie-{#MyAppVersion}-win-arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=Vigie-{#MyAppVersion}-win-x64
#endif
OutputDir=..\artifacts\installateur
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
CloseApplicationsFilter=Vigie.App.exe,Vigie.Tray.exe,Vigie.Service.exe
RestartApplications=no
UninstallDisplayName=Vigie
UninstallDisplayIcon={app}\Vigie.App.exe,0
SetupIconFile=..\src\Vigie.App\vigie.ico
SetupLogging=no
MinVersion=10.0
UsedUserAreasWarning=no

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Files]
Source: "{#PubDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Vigie"; Filename: "{app}\Vigie.App.exe"; WorkingDir: "{app}"

[Code]
function Parametre(Nom: String): String;
begin
  Result := ExpandConstant('{param:' + Nom + '|}');
end;

function ArgumentsInstallation: String;
var
  Code: String;
begin
  Result := '--installer';
  if WizardSilent then
  begin
    Result := Result + ' /SILENT /ACCEPTE';
    Code := Parametre('CODE');
    if Code <> '' then
      Result := Result + ' /CODE=' + Code;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
  AppExe: String;
begin
  Result := '';
  NeedsRestart := False;
  AppExe := ExpandConstant('{app}\Vigie.App.exe');
  if FileExists(AppExe) then
    Exec(AppExe, '--preparer-fichiers', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  Mode: Integer;
begin
  if CurStep = ssPostInstall then
  begin
    if WizardSilent then
      Mode := SW_HIDE
    else
      Mode := SW_SHOWNORMAL;
    if not Exec(ExpandConstant('{app}\Vigie.App.exe'), ArgumentsInstallation, '', Mode, ewWaitUntilTerminated, ResultCode) then
      Abort;
    if ResultCode <> 0 then
      Abort;
  end;
end;

function InitializeUninstall(): Boolean;
var
  ResultCode: Integer;
  Params: String;
  Mode: Integer;
  AppExe: String;
begin
  Result := True;
  AppExe := ExpandConstant('{app}\Vigie.App.exe');
  if not FileExists(AppExe) then
  begin
    if not UninstallSilent then
      MsgBox('Vigie ne trouve plus le programme nécessaire pour se retirer. La désinstallation s''arrête. Votre maintenance peut vous aider.', mbError, MB_OK);
    Result := False;
    Exit;
  end;
  Params := '--desinstaller';
  if UninstallSilent then
  begin
    Params := Params + ' /SILENT';
    if Parametre('PROTECTION') <> '' then
      Params := Params + ' /PROTECTION=' + Parametre('PROTECTION');
  end;
  if UninstallSilent then
    Mode := SW_HIDE
  else
    Mode := SW_SHOWNORMAL;
  if not Exec(AppExe, Params, '', Mode, ewWaitUntilTerminated, ResultCode) then
  begin
    if not UninstallSilent then
      MsgBox('Vigie n''a pas pu lancer le retrait. Votre maintenance peut vous aider.', mbError, MB_OK);
    Result := False;
  end
  else if ResultCode = 1 then
  begin
    // Annulation volontaire : « Ne rien retirer » ou fermeture de la fenêtre.
    Result := False;
  end
  else if ResultCode <> 0 then
  begin
    if not UninstallSilent then
      MsgBox('Le retrait de Vigie ne s''est pas terminé (code ' + IntToStr(ResultCode) + '). Votre maintenance peut vous aider.', mbError, MB_OK);
    Result := False;
  end
  else if not UninstallSilent then
  begin
    // La fenêtre Vigie a déjà confirmé : terminer sans seconde fenêtre ni question.
    // ewNoWait : le désinstalleur parent est encore actif ; attendre le fils
    // bloquerait les deux processus. Avec ewNoWait, ResultCode est l'identifiant
    // du processus lancé, pas un code de sortie : seul l'échec de Exec compte.
    if not Exec(ExpandConstant('{uninstallexe}'), '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewNoWait, ResultCode) then
    begin
      MsgBox('Vigie n''a pas pu lancer la fin du retrait. Votre maintenance peut vous aider.', mbError, MB_OK);
    end;
    Result := False;
  end;
end;
