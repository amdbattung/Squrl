; SEE THE DOCUMENTATION FOR DETAILS ON CREATING INNO SETUP SCRIPT FILES!

#define MyAppName "Squrl"
#ifndef MyAppVersion
  #define MyAppVersion "0.0.0-dev"
#endif
#define MyAppExeName "squrl.exe"
#define OutputFileName "squrl"

#ifndef OutputDir
  #define OutputDir "..\artifacts"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\windows"
#endif

[Setup]
; NOTE: The value of AppId uniquely identifies this application. Do not use the same AppId value in installers for other applications.
; (To generate a new GUID, click Tools | Generate GUID inside the IDE.)
AppId={{683FD8B1-94BF-49AD-98B8-1B3FDDEF9834}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir={#OutputDir}
OutputBaseFilename={#OutputFileName}-{#MyAppVersion}-win-x64
SolidCompression=yes
WizardStyle=modern dynamic
CloseApplications=yes
RestartApplications=no

[Dirs]
Name: "{commonappdata}\{#MyAppName}"
Name: "{commonappdata}\{#MyAppName}\backups"
Name: "{commonappdata}\{#MyAppName}\logs"
Name: "{commonappdata}\{#MyAppName}\images"

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

Source: "{#SourceDir}\*"; \
  DestDir: "{app}"; \
  Excludes: "*.pdb,*.xml,appsettings.*.json,*.db"; \
  Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Code]
function IsProcessRunning(const ImageName: String): Boolean;
var
  ResultCode: Integer;
  TempFile: String;
  OutputText: String;
begin
  Result := False;
  TempFile := ExpandConstant('{tmp}\squrl-process-check.txt');

  DeleteFile(TempFile);

  Exec(
    ExpandConstant('{cmd}'),
    '/C tasklist /FI "IMAGENAME eq ' + ImageName + '" /NH > "' + TempFile + '"',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode
  );

  if FileExists(TempFile) then
  begin
    if LoadStringFromFile(TempFile, OutputText) then
      Result := Pos(ImageName, OutputText) > 0;

    DeleteFile(TempFile);
  end;
end;

function KillProcess(const ImageName: String): Boolean;
var
  ResultCode: Integer;
begin
  Result := Exec(
    ExpandConstant('{sys}\taskkill.exe'),
    '/F /T /IM "' + ImageName + '"',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode
  );

  Result := Result and (ResultCode = 0);
end;

function StopSqurl: Boolean;
begin
  Result := True;

  KillProcess('squrl-server.exe');
  KillProcess('squrl.exe');
  KillProcess('squrl-server.exe');

  Result :=
    not IsProcessRunning('squrl-server.exe') and
    not IsProcessRunning('squrl.exe');
end;

function ConfirmAndStopSqurl(const ActionText: String): Boolean;
begin
  Result := True;

  if not (IsProcessRunning('squrl.exe') or IsProcessRunning('squrl-server.exe')) then
    Exit;

  if MsgBox(
    'Squrl is currently running.' + #13#10 + #13#10 +
    'Both Squrl and its background server may need to be closed before ' +
    ActionText + '.' + #13#10 + #13#10 +
    'Do you want to close Squrl and continue?',
    mbConfirmation,
    MB_YESNO
  ) <> IDYES then
  begin
    Result := False;
    Exit;
  end;

  if not StopSqurl then
  begin
    MsgBox(
      'Unable to close all Squrl processes.' + #13#10 + #13#10 +
      'Please close Squrl manually and try again.',
      mbError,
      MB_OK
    );

    Result := False;
  end;
end;

function InitializeSetup(): Boolean;
begin
  Result := ConfirmAndStopSqurl('installing or upgrading Squrl');
end;

function InitializeUninstall(): Boolean;
begin
  Result := ConfirmAndStopSqurl('uninstalling Squrl');
end;

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; \
  ValueType: string; ValueName: "Squrl"; Flags: uninsdeletevalue

[Run]
Filename: "netsh"; \
  Parameters: "advfirewall firewall add rule name=""squrl"" dir=in action=allow protocol=TCP localport=33600"; \
  Flags: runhidden waituntilterminated

Filename: "{app}\{#MyAppExeName}"; \
  Description: "Launch Squrl"; \
  Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "netsh"; \
  Parameters: "advfirewall firewall delete rule name=""squrl"""; \
  RunOnceId: "DeleteSqurlFirewallRule"; \
  Flags: runhidden waituntilterminated