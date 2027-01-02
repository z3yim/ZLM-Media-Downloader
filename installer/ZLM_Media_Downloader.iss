; ZLM Media Downloader. The window, the work, the way back and the removal are the unified setup of ZLM apps (Inno Setup 7, native x64);
; this file holds only what is this app's own. installer\build.ps1 prepares the stage folder and passes ZlmStage, ZlmSystem and ZlmOut.
; Fixed for every release: the app_id, folder, EXE and shortcut names in zlm-setup.json (an update finds the installed copy by them).
; Engines (yt-dlp, FFmpeg, Deno) are not in the setup: the app downloads them from their official releases on first use.
#include AddBackslash(ZlmStage) + "zlm-app.iss"
#define OutName "ZLM-Media-Downloader-" + ZlmVersion + "-setup"
; ISCC deletes an existing output file when it starts, so the compile stops first: an installer is never overwritten.
#if FileExists(AddBackslash(ZlmOut) + OutName + ".exe")
  #error The installer already exists and is never overwritten. Raise the version or use another folder.
#endif

[Code]
{ Before the template's own events: the template asks the app to close by closing its window, and this app then stays next to the clock. Its
  own events (App.xaml.cs, since 1.1.7) say whether it is working and ask it to end; a download or a conversion is never stopped. }
var
  MdReopen: Boolean;          { a silent update: the app is opened again at the end, as it was }

function MdOpenEvent(Access: DWORD; Inherit: BOOL; Name: String): NativeInt; external 'OpenEventW@kernel32.dll stdcall';
function MdSetEvent(Event: NativeInt): BOOL; external 'SetEvent@kernel32.dll stdcall';
function MdWait(Event: NativeInt; Ms: DWORD): DWORD; external 'WaitForSingleObject@kernel32.dll stdcall';
function MdClose(Event: NativeInt): BOOL; external 'CloseHandle@kernel32.dll stdcall';
function MdSetTimer(H: HWND; Id: UINT_PTR; Ms: UINT; F: NativeInt): UINT_PTR; external 'SetTimer@user32.dll stdcall';
{ Inno's own Exec and ShellExec refuse to start the setup itself }
function MdShell(H: HWND; Verb, FileName, Params, Dir: String; Show: Integer): NativeInt; external 'ShellExecuteW@shell32.dll stdcall';
function MdWindows(InfoClass: DWORD; var Info: DWORD; Length: DWORD; var Returned: DWORD): LongInt; external 'NtQuerySystemInformation@ntdll.dll stdcall';

function MdRuns: Boolean;
begin
  Result := CheckForMutexes('Local\ZLM.MediaDownloader.Single');
end;

{ 1: set, 0: not set, -1: there is no such event (the app is closed, or older than 1.1.7) }
function MdEvent(const Name: String; const Signal: Boolean): Integer;
var H: NativeInt;
begin
  Result := -1; H := MdOpenEvent($100002, False, 'Local\ZLM.MediaDownloader.' + Name); if H = 0 then Exit;          { SYNCHRONIZE and EVENT_MODIFY_STATE }
  if Signal then MdSetEvent(H); if MdWait(H, 0) = 0 then Result := 1 else Result := 0; MdClose(H);
end;

procedure MdTick(H: HWND; Msg: UINT; Id: UINT_PTR; Time: DWORD); forward;

{ Silent: waits for the app's work, an hour at most, and asks it to end. False: it is still working. }
function MdFree: Boolean;
var Waited, Asked: Integer;
begin
  Waited := 0; Asked := 0;
  while MdRuns and (Waited < 7200) and (Asked < 40) do begin          { 20 seconds: the app gives its engines 5 to end }
    if MdEvent('Working', False) = 1 then Asked := 0 else begin if Asked mod 20 = 0 then if MdEvent('Quit', True) < 0 then Break; Asked := Asked + 1; end;
    Sleep(500); Waited := Waited + 1;
  end;
  Result := not MdRuns or (MdEvent('Working', False) <> 1); Log('The app: waited ' + IntToStr(Waited div 2) + ' s, free ' + IntToStr(Ord(Result)));
end;

function MdSay(const Ar, En: String): String;
begin
  if GetUILanguage and $3FF = 1 then Result := Ar else Result := En;
end;

{ Windows 10 without its later updates turns the processor's stack protection (CET) on for programs, but lacks what .NET needs to work with
  it: .NET then ends the app at its start (0x80131506) without a word. The updates bring it; the protection stays on. }
function MdWindowsReady: Boolean;
var Kernel: AnsiString; Flags, Returned: DWORD; Code: Integer;
begin
  Result := True; if (MdWindows(221, Flags, 4, Returned) <> 0) or (Flags and 3 <> 3) then Exit;          { SystemShadowStackInformation: 1 the processor has it, 2 programs may use it }
  if not LoadStringFromFile(ExpandConstant('{sys}\kernelbase.dll'), Kernel) or (Pos('QueueUserAPC2', Kernel) > 0) then Exit;          { what .NET looks for }
  Log('Windows lacks the updates .NET needs with CET');
  Code := TaskDialogMsgBox(MdSay('Windows على هذا الجهاز تنقصه تحديثات', 'Windows on this PC is missing updates'),
    MdSay('يحتاجها {#ZlmName}، ولن يفتح التطبيق على الأرجح قبل تثبيتها. ثبّت كل التحديثات المتاحة من Windows Update، ثم شغّل المثبت مرة أخرى.', '{#ZlmName} needs them, and will probably not open until they are installed. Install all available updates from Windows Update, then run Setup again.'),
    mbError, MB_YESNOCANCEL, [MdSay('فتح Windows Update', 'Open Windows Update'), MdSay('التثبيت على أي حال', 'Install anyway')], 0);
  Result := Code = IDNO; if Code = IDYES then ShellExec('open', 'ms-settings:windowsupdate', '', '', SW_SHOWNORMAL, ewNoWait, Code);
end;

<event('InitializeSetup')>
function MdBegin: Boolean;
var I: Integer;
begin
  Result := True;
  if not WizardSilent then begin if not MdWindowsReady then Abort; MdSetTimer(0, 0, 1000, CreateCallback(@MdTick)); Exit; end;
  if ExpandConstant('{param:OWNUI|0}') = '1' then Exit;          { our own window asked already }
  { The updater of 1.1.6 and later passes /ZLMSTATE=window|tray, older ones only /RESTARTAPPLICATIONS; the app may be gone before Setup can see it. }
  MdReopen := MdRuns or (ExpandConstant('{param:ZLMSTATE|}') <> '');
  for I := 1 to ParamCount do if CompareText(ParamStr(I), '/RESTARTAPPLICATIONS') = 0 then MdReopen := True;
  if ExpandConstant('{param:RELAUNCH|0}') = '1' then MdReopen := False;          { the template does it }
  if not MdFree then Abort;
end;

<event('InitializeUninstall')>
function MdBeginRemoval: Boolean;
begin
  Result := True;
  if not UninstallSilent then MdSetTimer(0, 0, 1000, CreateCallback(@MdTick)) else if ExpandConstant('{param:OWNUI|0}') <> '1' then if not MdFree then Abort;
end;

[Setup]
; the template begins with comments, which are no comments inside [Code]
#include AddBackslash(ZlmSystem) + "inno\zlm_setup.iss"

[Setup]
OutputDir={#ZlmOut}
OutputBaseFilename={#OutName}
SetupIconFile=..\assets\brand\zlm.ico
Compression=lzma2/ultra64
SolidCompression=yes
; tells Windows at the end that icons changed (the taskbar); the shortcuts have an icon file of their own
ChangesAssociations=yes

[InstallDelete]
; files of earlier versions that are no longer used (1.0: download history and notification area; 1.1.12: its own setup's font and picture)
Type: files; Name: "{app}\zlm-ui.ttf"
Type: files; Name: "{app}\zlm.png"
Type: files; Name: "{app}\Microsoft.Data.Sqlite.dll"
Type: files; Name: "{app}\Microsoft.VisualBasic.Forms.dll"
Type: files; Name: "{app}\SQLitePCLRaw.batteries_v2.dll"
Type: files; Name: "{app}\SQLitePCLRaw.core.dll"
Type: files; Name: "{app}\SQLitePCLRaw.provider.e_sqlite3.dll"
Type: files; Name: "{app}\System.Design.dll"
Type: files; Name: "{app}\System.Drawing.Design.dll"
Type: files; Name: "{app}\System.Windows.Forms.Design.Editors.dll"
Type: files; Name: "{app}\System.Windows.Forms.Design.dll"
Type: files; Name: "{app}\System.Windows.Forms.Primitives.dll"
Type: files; Name: "{app}\System.Windows.Forms.dll"
Type: files; Name: "{app}\WindowsFormsIntegration.dll"
Type: files; Name: "{app}\ZLM.MediaDownloader.Data.dll"
Type: files; Name: "{app}\e_sqlite3.dll"

[Files]
Source: "{#ZlmFiles}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: ZlmChanged
Source: "..\assets\brand\zlm.ico"; DestDir: "{app}"; DestName: "zlm-pocket.ico"; Flags: ignoreversion

[Icons]
; Windows keeps the icon it once read from a path, also after an update: a new icon needs a new file name here and in [Files]
Name: "{autoprograms}\{#ZlmName}"; Filename: "{app}\{#ZlmExe}"; IconFilename: "{app}\zlm-pocket.ico"
Name: "{autodesktop}\{#ZlmName}"; Filename: "{app}\{#ZlmExe}"; IconFilename: "{app}\zlm-pocket.ico"; Check: ZlmDesktop

[Code]
procedure MdTick(H: HWND; Msg: UINT; Id: UINT_PTR; Time: DWORD);          { the person agreed in our window that the app closes }
begin
  if ZlmShown then if ZlmGet('waiting') = '1' then if MdEvent('Working', False) = 0 then MdEvent('Quit', True);
end;

{ "Start with Windows" is kept in the registry only (Core\WindowsStart.cs), and the uninstaller of 1.1.12 deletes it. When a copy for all users moves
  to this account, both values are read before its removal and written afterwards, for the copy that is there then. }
const
  MdRunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  MdOffKey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run';
var
  MdStart: String; MdOff: AnsiString;

<event('CurStepChanged')>
procedure MdKeepStart(CurStep: TSetupStep);
begin
  if (CurStep <> ssInstall) or (ZlmOther <> 'user') then Exit;
  if RegQueryStringValue(HKCU, MdRunKey, '{#ZlmName}', MdStart) and (Pos(Lowercase(ZlmOtherDir + '\'), Lowercase(MdStart)) = 0) then MdStart := '';          { not of that copy }
  if MdStart <> '' then RegQueryBinaryValue(HKCU, MdOffKey, '{#ZlmName}', MdOff);
end;

<event('DeinitializeSetup')>
procedure MdPutStart;
var Dir: String;
begin
  if MdStart = '' then Exit;
  if ZlmDone then Dir := ZlmDir else Dir := ZlmOtherDir;
  if not FileExists(Dir + '\{#ZlmExe}') then Exit;
  RegWriteStringValue(HKCU, MdRunKey, '{#ZlmName}', '"' + Dir + '\{#ZlmExe}" --startup');
  if MdOff <> '' then RegWriteBinaryValue(HKCU, MdOffKey, '{#ZlmName}', MdOff); Log('Start with Windows is kept: ' + Dir);
end;

{ After the template's own end, whatever that was: the new version, or the one that worked before, is open again as it was. }
<event('DeinitializeSetup')>
procedure MdEnd;
var Exe, Args: String; Code: Integer;
begin
  if not MdReopen or MdRuns then Exit;
  { 1.1.12 could be installed for all users, and a silent setup does not move such a copy: the person, who asked for the update in the app, gets the window }
  if (ZlmOther = 'user') and not ZlmBegun then begin Log('The window of the setup opens for the move: ' + IntToStr(MdShell(0, 'open', ExpandConstant('{srcexe}'), '', '', SW_SHOWNORMAL))); Exit; end;
  Exe := ZlmDir + '\{#ZlmExe}'; if CompareText(ExpandConstant('{param:ZLMSTATE|}'), 'tray') = 0 then Args := '--tray' else Args := '';
  if FileExists(Exe) then ExecAsOriginalUser(Exe, Args, ZlmDir, SW_SHOW, ewNoWait, Code); Log('The app is open again: ' + IntToStr(Code));
end;

<event('CurUninstallStepChanged')>
procedure MdRemoval(CurUninstallStep: TUninstallStep);
var D: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  { "Start with Windows" (Core\WindowsStart.cs) goes with the app, whatever happens to its data }
  RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#ZlmName}');
  RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run', '{#ZlmName}');
  if not ZlmGetWipe then Exit;
  { the template took the folders that the app itself writes; the single files go here, and anything else in the folder stays }
  D := ExpandConstant('{localappdata}\ZLM Media Downloader'); DeleteFile(D + '\settings.json'); DeleteFile(D + '\settings.json.tmp'); DeleteFile(D + '\settings.json.bak');
  DelTree(D + '\zlm.db*', False, True, False); DelTree(D + '\*.dmp', False, True, False); RemoveDir(D);
end;
