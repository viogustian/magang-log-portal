; =====================================================================
; Inno Setup 7 Script — MagangLog Portal
; Pengembang Utama: Vio Gustian Nur Alamsyah
; Deskripsi: Installer klien terpadu untuk MagangLog Portal Desktop
; =====================================================================

#define MyAppName "MagangLog Portal"
#define MyAppVersion "2.0.0"
#define MyAppPublisher "Vio Gustian Nur Alamsyah"
#define MyAppURL "https://github.com/viogustian/magang-log-portal"
#define MyAppExeName "MagangLog.Desktop.exe"

[Setup]
; Identifikasi Unik Aplikasi (GUID)
AppId={{E72F198C-D8A3-4C10-859A-1F5BC68E0F21}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}

; Direktori & Izin Instalasi
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=dist\installer
OutputBaseFilename=MagangLogPortal_Setup_v{#MyAppVersion}
SetupIconFile=favicon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}

; Arsitektur Sistem 64-bit
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Mode Hak Akses (Mendukung instalasi per-user tanpa hak administrator)
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

; Kompresi Maksimal
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkablealone
Name: "startupicon"; Description: "Jalankan otomatis saat Windows startup (Opsional)"; GroupDescription: "Otomasi:"; Flags: unchecked

[Files]
; 1. Biner Aplikasi Desktop .NET 8 (Self-Contained WinForms)
Source: "publish\desktop-bundle\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; 2. Biner Backend Python Mandiri (PyInstaller: FastAPI, Uvicorn, Playwright, CLI)
Source: "publish\backend-dist\magang-log\*"; DestDir: "{app}\backend"; Flags: ignoreversion recursesubdirs createallsubdirs

; 3. Prompt, Skrip Penjadwalan & Konfigurasi Bawaan (tanpa kredensial/config lokal)
Source: "prompts\*"; DestDir: "{app}\prompts"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "scripts\*"; DestDir: "{app}\scripts"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "examples\*"; DestDir: "{app}\examples"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "config\config.example.yaml"; DestDir: "{app}\config"; Flags: ignoreversion
Source: "config\holidays.yaml"; DestDir: "{app}\config"; Flags: ignoreversion
Source: "config\presets.yaml"; DestDir: "{app}\config"; Flags: ignoreversion
Source: "pyproject.toml"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion

[Dirs]
; Direktori konfigurasi, data lokal & log audit (Diberikan izin write untuk pengguna saat ini)
Name: "{app}\config"; Permissions: users-modify
Name: "{app}\data"; Permissions: users-modify
Name: "{app}\data\auth"; Permissions: users-modify
Name: "{app}\logs"; Permissions: users-modify

[Icons]
; Shortcut di Start Menu
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"

; Shortcut di Desktop
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

; Shortcut di Startup Windows
Name: "{userstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: startupicon

[Run]
; Opsi menjalankan aplikasi setelah instalasi selesai
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Pembersihan berkas temporer saat uninstall
Type: filesandordirs; Name: "{app}\logs"
Type: files; Name: "{app}\data\*.log"

[Code]
const
  AgyExeName = 'agy.exe';
  AgyInstallCommand = 'irm https://antigravity.google/cli/install.ps1 | iex';
  AgyRelativePath = 'agy\bin\agy.exe';

function ExpandEnvironmentStringsW(
  lpSrc: String;
  lpDst: String;
  nSize: Cardinal): Cardinal;
  external 'ExpandEnvironmentStringsW@kernel32.dll stdcall';

function ExpandEnvString(const Input: String): String;
var
  Needed: Cardinal;
  Buffer: String;
begin
  Result := Input;
  if Input = '' then
    Exit;

  Needed := ExpandEnvironmentStringsW(Input, '', 0);
  if Needed = 0 then
    Exit;

  SetLength(Buffer, Needed);
  if ExpandEnvironmentStringsW(Input, Buffer, Needed) > 0 then
    Result := Copy(Buffer, 1, Needed - 1);
end;

function FindAgyInPathValue(const RawPath: String): String;
var
  Remaining: String;
  SepPos: Integer;
  Segment: String;
  Candidate: String;
begin
  Result := '';
  if RawPath = '' then
    Exit;

  Remaining := ExpandEnvString(RawPath);
  while Remaining <> '' do
  begin
    SepPos := Pos(';', Remaining);
    if SepPos > 0 then
    begin
      Segment := Trim(Copy(Remaining, 1, SepPos - 1));
      Delete(Remaining, 1, SepPos);
    end
    else
    begin
      Segment := Trim(Remaining);
      Remaining := '';
    end;

    if (Length(Segment) >= 2) and (Segment[1] = '"') and (Segment[Length(Segment)] = '"') then
      Segment := Copy(Segment, 2, Length(Segment) - 2);

    if Segment <> '' then
    begin
      Candidate := AddBackslash(Segment) + AgyExeName;
      if FileExists(Candidate) then
      begin
        Result := Candidate;
        Exit;
      end;
    end;
  end;
end;

function FindAgyExecutable(): String;
var
  Candidate: String;
  UserPath: String;
  SystemPath: String;
begin
  Result := '';

  { 1. Periksa lokasi standar instalasi per-user: %LOCALAPPDATA%\agy\bin\agy.exe }
  Candidate := AddBackslash(ExpandConstant('{localappdata}')) + AgyRelativePath;
  if FileExists(Candidate) then
  begin
    Result := Candidate;
    Exit;
  end;

  { 2. Periksa PATH proses saat ini }
  Candidate := FindAgyInPathValue(GetEnv('PATH'));
  if Candidate <> '' then
  begin
    Result := Candidate;
    Exit;
  end;

  { 3. Periksa PATH pengguna dari registry (termasuk REG_EXPAND_SZ) }
  UserPath := '';
  if RegQueryStringValue(HKCU, 'Environment', 'Path', UserPath) then
  begin
    Candidate := FindAgyInPathValue(UserPath);
    if Candidate <> '' then
    begin
      Result := Candidate;
      Exit;
    end;
  end;

  { 4. Periksa PATH sistem dari registry (termasuk REG_EXPAND_SZ) }
  SystemPath := '';
  if RegQueryStringValue(
    HKLM,
    'SYSTEM\CurrentControlSet\Control\Session Manager\Environment',
    'Path',
    SystemPath) then
  begin
    Candidate := FindAgyInPathValue(SystemPath);
    if Candidate <> '' then
    begin
      Result := Candidate;
      Exit;
    end;
  end;
end;

function IsAgyInstalled(): Boolean;
begin
  Result := (FindAgyExecutable() <> '');
end;

function InstallAgyWithPowerShell(var ExitCode: Integer): Boolean;
var
  PowerShellExe: String;
  PowerShellArgs: String;
begin
  ExitCode := -1;
  PowerShellExe := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
  if not FileExists(PowerShellExe) then
    PowerShellExe := 'powershell.exe';

  PowerShellArgs :=
    '-NoProfile -ExecutionPolicy Bypass -Command "' + AgyInstallCommand + '"';
  Result := ExecAsOriginalUser(
    PowerShellExe,
    PowerShellArgs,
    '',
    SW_SHOWNORMAL,
    ewWaitUntilTerminated,
    ExitCode);
end;

function ManualAgyGuidance(): String;
begin
  Result :=
    'Instalasi dibatalkan karena Antigravity CLI (agy) wajib terpasang ' +
    'sebelum MagangLog Portal dapat digunakan.' + #13#10 + #13#10 +
    'Untuk memasang secara manual, buka PowerShell lalu jalankan:' + #13#10 +
    '  ' + AgyInstallCommand + #13#10 + #13#10 +
    'Setelah agy terpasang, jalankan kembali installer ini. ' +
    'Login akun Google dilakukan di dalam Setup Wizard setelah instalasi selesai.';
end;

function InitializeSetup(): Boolean;
var
  AgyPath: String;
  Choice: Integer;
  ExitCode: Integer;
  ExecOk: Boolean;
begin
  AgyPath := FindAgyExecutable();
  if AgyPath <> '' then
  begin
    Log('Antigravity CLI ditemukan di: ' + AgyPath);
    Result := True;
    Exit;
  end;

  { Mode silent (/SILENT atau /VERYSILENT): jangan tampilkan popup interaktif }
  if WizardSilent() then
  begin
    Log('Antigravity CLI (agy) tidak ditemukan pada mode silent. Instalasi dibatalkan.');
    Result := False;
    Exit;
  end;

  { Mode interaktif: tawarkan instalasi otomatis melalui skrip PowerShell resmi }
  Choice := SuppressibleMsgBox(
    'Antigravity CLI (agy) belum terpasang di komputer ini.' + #13#10 + #13#10 +
    'MagangLog Portal memerlukan agy untuk menyusun draf logbook harian. ' +
    'Login akun dilakukan nanti di dalam Setup Wizard, bukan di installer ini.' + #13#10 + #13#10 +
    'Apakah Anda ingin memasang Antigravity CLI secara otomatis sekarang ' +
    'menggunakan skrip resmi PowerShell (tanpa hak administrator)?' + #13#10 + #13#10 +
    'Perintah yang akan dijalankan:' + #13#10 +
    '  ' + AgyInstallCommand,
    mbConfirmation,
    MB_YESNO,
    IDNO);

  if Choice <> IDYES then
  begin
    SuppressibleMsgBox(ManualAgyGuidance(), mbError, MB_OK, IDOK);
    Result := False;
    Exit;
  end;

  ExecOk := InstallAgyWithPowerShell(ExitCode);
  if (not ExecOk) or (ExitCode <> 0) or (not IsAgyInstalled()) then
  begin
    SuppressibleMsgBox(
      'Pemasangan otomatis Antigravity CLI (agy) gagal atau belum terdeteksi ' +
      '(kode keluar: ' + IntToStr(ExitCode) + '). ' +
      'Pastikan komputer terhubung ke internet.' + #13#10 + #13#10 +
      ManualAgyGuidance(),
      mbError,
      MB_OK,
      IDOK);
    Result := False;
    Exit;
  end;

  Log('Antigravity CLI berhasil dipasang di: ' + FindAgyExecutable());
  Result := True;
end;

