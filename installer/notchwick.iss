; Notchwick kurulum dosyası. Doğrudan değil, build.ps1 ile derlenir (sürümü ve yayın klasörünü o verir).
#ifndef AppVersion
  #error AppVersion verilmedi: installer\build.ps1 kullanın
#endif

#define AppName "Notchwick"
#define AppExe "Notchwick.exe"
#define AppUrl "https://github.com/OguzhanYDogan/Notchwick"

[Setup]
; Bu kimlik hiç değişmemeli: güncelleme ve kaldırma eski kurulumu bununla bulur.
AppId={{7B0E5C52-6E0B-4C0E-9C39-3F6B1F5D2A41}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Oğuzhan Yusuf Doğan
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#AppVersion}
; Yalnızca bu kullanıcı için, yönetici izni istemeden
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
; Çalışan kopyayı aşağıdaki kod kapatır
CloseApplications=no
SetupIconFile=..\src\Notchwick\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir={#OutputDir}
OutputBaseFilename=Notchwick-Setup-{#AppVersion}

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
tr.CannotClose=Notchwick kapatılamadı. Tepsi simgesine sağ tıklayıp Çıkış'ı seçin, sonra yeniden deneyin.
en.CannotClose=Notchwick could not be closed. Right-click its tray icon, choose Çıkış (Exit), then try again.
tr.DeleteData=Ayarlar, pano geçmişi ve takvim etkinlikleri de silinsin mi?%n%nBu işlem geri alınamaz.
en.DeleteData=Also delete your settings, clipboard history and calendar events?%n%nThis cannot be undone.

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}\licenses"; DestName: "Notchwick-LICENSE.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

{ Closes a running copy the way its own Çıkış does, so the Windows settings it changed are put back. }
function QuitApp(): Boolean;
var
  Exe: String;
  ExitCode: Integer;
begin
  Exe := ExpandConstant('{app}\{#AppExe}');
  Result := not FileExists(Exe)
    or (Exec(Exe, '--quit', '', SW_HIDE, ewWaitUntilTerminated, ExitCode) and (ExitCode = 0));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if QuitApp() then Result := '' else Result := CustomMessage('CannotClose');
end;

function InitializeUninstall(): Boolean;
begin
  Result := QuitApp();
  if not Result then SuppressibleMsgBox(CustomMessage('CannotClose'), mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Command, Data: String;
begin
  if Step <> usPostUninstall then Exit;

  { "Windows ile başlat" is written by the app itself; leave an entry of another copy alone. }
  if RegQueryStringValue(HKCU, RunKey, '{#AppName}', Command)
    and (Pos(Lowercase(ExpandConstant('{app}\{#AppExe}')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, RunKey, '{#AppName}');

  Data := ExpandConstant('{userappdata}\{#AppName}');
  if DirExists(Data) and (SuppressibleMsgBox(CustomMessage('DeleteData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
