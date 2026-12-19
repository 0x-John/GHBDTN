[Setup]
AppId={{799DAFB5-4876-4BB2-ABBD-511C69146B23}
AppName=GHBDTN
AppVersion=1.0.0
VersionInfoVersion=1.0.0.0
VersionInfoProductVersion=1.0.0.0
AppPublisher=GHBDTN
DefaultDirName={localappdata}\Programs\GHBDTN
DefaultGroupName=GHBDTN
PrivilegesRequired=lowest
MinVersion=10.0
OutputDir=..
OutputBaseFilename=GHBDTN-1.0.0-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=app.ico
UninstallDisplayIcon={app}\GHBDTN.exe
CloseApplications=yes
RestartApplications=no
LicenseFile=..\LICENSE.txt
DisableProgramGroupPage=yes
UsePreviousTasks=yes
UsePreviousAppDir=yes
SetupLogging=yes

[Languages]
Name: russian; MessagesFile: compiler:Languages\Russian.isl
Name: english; MessagesFile: compiler:Default.isl

[Tasks]
Name: desktopicon; Description: "Создать значок на рабочем столе"; Flags: unchecked
Name: startup; Description: "Запускать GHBDTN при входе в Windows"; Flags: unchecked

[Files]
Source: "..\GHBDTN.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\GHBDTN.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\docs\guide-ru.txt"; DestDir: "{app}"; DestName: "README.txt"; Flags: ignoreversion
Source: "..\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\DICTIONARY-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\ENGLISH-DICTIONARY-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\RUSSIAN-DICTIONARY-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\GHBDTN"; Filename: "{app}\GHBDTN.exe"
Name: "{userdesktop}\GHBDTN"; Filename: "{app}\GHBDTN.exe"; Tasks: desktopicon

[InstallDelete]
Type: files; Name: "{app}\KeyFlow.exe"
Type: files; Name: "{app}\KeyFlow.exe.config"
Type: files; Name: "{userprograms}\KeyFlow.lnk"
Type: files; Name: "{userdesktop}\KeyFlow.lnk"
Type: files; Name: "{app}\LayoutFlow.exe"
Type: files; Name: "{app}\LayoutFlow.exe.config"
Type: files; Name: "{userprograms}\LayoutFlow.lnk"
Type: files; Name: "{userdesktop}\LayoutFlow.lnk"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "KeyFlow"; Flags: deletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "LayoutFlow"; Flags: deletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "GHBDTN"; Flags: deletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "GHBDTN"; ValueData: """{app}\GHBDTN.exe"" --tray"; Tasks: startup; Flags: uninsdeletevalue

[Run]
Filename: "{app}\GHBDTN.exe"; Description: "Запустить GHBDTN"; Flags: nowait postinstall skipifsilent

[Code]
function RuntimeReady: Boolean;
var Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
end;

function InitializeSetup: Boolean;
begin
  Result := RuntimeReady;
  if not Result then MsgBox('Для GHBDTN нужен Microsoft .NET Framework 4.8 или новее.', mbError, MB_OK);
end;

function HasStartup(const Name: String): Boolean;
var Value: String;
begin
  Result := RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', Name, Value) and (Value <> '');
end;

procedure InitializeWizard;
begin
  if not WizardSilent then begin
    if HasStartup('LayoutFlow') or HasStartup('KeyFlow') or HasStartup('GHBDTN') then
      WizardSelectTasks('startup')
    else
      WizardSelectTasks('!startup');
    if FileExists(ExpandConstant('{userdesktop}\LayoutFlow.lnk')) or
       FileExists(ExpandConstant('{userdesktop}\KeyFlow.lnk')) or
       FileExists(ExpandConstant('{userdesktop}\GHBDTN.lnk')) then WizardSelectTasks('desktopicon');
  end;
end;

procedure StopInstalled;
var Code, Count: Integer;
begin
  if FileExists(ExpandConstant('{app}\GHBDTN.exe')) then
    Exec(ExpandConstant('{app}\GHBDTN.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  if FileExists(ExpandConstant('{app}\KeyFlow.exe')) then
    Exec(ExpandConstant('{app}\KeyFlow.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  if FileExists(ExpandConstant('{app}\LayoutFlow.exe')) then
    Exec(ExpandConstant('{app}\LayoutFlow.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  for Count := 1 to 20 do begin
    if not CheckForMutexes('Local\LayoutFlow.RuEn.Personal.v1') then exit;
    Sleep(100);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopInstalled;
  if CheckForMutexes('Local\LayoutFlow.RuEn.Personal.v1') then
    Result := 'В меню прежней версии в трее выберите «Завершить работу» и повторите установку.'
  else Result := '';
end;

function InitializeUninstall: Boolean;
begin
  StopInstalled;
  Result := not CheckForMutexes('Local\LayoutFlow.RuEn.Personal.v1');
  if not Result then MsgBox('Завершите GHBDTN через меню в трее и повторите удаление.', mbError, MB_OK);
end;
