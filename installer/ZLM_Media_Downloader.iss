; ZLM Media Downloader installer (Inno Setup 6).
; Build:  installer\build.ps1 (test build, output in a scratch folder)  or  installer\build.ps1 -Final (artifacts\)
;         By hand: ISCC.exe installer\ZLM_Media_Downloader.iss   (after: dotnet publish ... -o artifacts\publish\win-x64)
; The app is self-contained (.NET runtime included). Engines (yt-dlp, FFmpeg, Deno) are not bundled:
; the app downloads them from their official releases on first use.

#define AppName "ZLM Media Downloader"
; AppVersion and Publish can be overridden: ISCC /DAppVersion=1.0.1 /DPublish=... (used for the upgrade test)
#ifndef AppVersion
  #define AppVersion "1.1.12"
#endif
#define AppExe "ZLMMediaDownloader.exe"
; the app's single-instance mutex (App.xaml.cs)
#define AppMutexName "Local\ZLM.MediaDownloader.Single"
#ifndef Publish
  #define Publish "..\artifacts\publish\win-x64"
#endif
; OutDir can be overridden too (/DOutDir=<folder>); test builds use a scratch folder, never artifacts\.
#ifndef OutDir
  #define OutDir "..\artifacts"
#endif
#define OutName "ZLM-Media-Downloader-" + AppVersion + "-setup"
; An installer is never overwritten: ISCC deletes an existing output file when compiling starts (even with /O-),
; so the preprocessor refuses first. Raise the version or build into another folder.
#define OutFile (Pos(":", OutDir) > 0 || Copy(OutDir, 1, 2) == "\\" ? OutDir : AddBackslash(SourcePath) + OutDir) + "\" + OutName + ".exe"
#if FileExists(OutFile)
  #error The installer already exists and is never overwritten. Raise AppVersion or use /DOutDir=<another folder>.
#endif

[Setup]
; Fixed for every release: upgrades and uninstall find the installed copy by this id
AppId={{8F3C2A71-5D4E-4B9A-9C61-2E7A0D4B6F13}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=ZLM Software
AppCopyright=© 2026 ZLM Software. MIT License.
VersionInfoVersion={#AppVersion}.0
VersionInfoCompany=ZLM Software
VersionInfoDescription={#AppName} Setup
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Per-user by default (no admin needed); the user may choose an all-users install
; tells Windows at the end that icons changed (the taskbar); the shortcuts have an icon file of their own
ChangesAssociations=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
LicenseFile=..\LICENSE
SetupIconFile=..\assets\brand\zlm.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
OutputDir={#OutDir}
OutputBaseFilename={#OutName}
Compression=lzma2/ultra64
SolidCompression=yes
; The app's single-instance mutex. InitializeSetup closes the app before this is checked; only if that fails (or on
; uninstall) does Setup ask the user to close it.
AppMutex={#AppMutexName}
CloseApplications=yes
; asked by AskLanguage at the first installation only; an update uses the language chosen then (UsePreviousLanguage)
ShowLanguageDialog=no
SetupLogging=yes

[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[LangOptions]
; the ZLM interface font (OFL 1.1), loaded for this process only (LoadFont): nothing is added to Windows' fonts
DialogFontName=Alexandria
WelcomeFontName=Alexandria

[CustomMessages]
arabic.AppWorking=يوجد تنزيل أو تحويل قيد التنفيذ في ZLM Media Downloader، ولن يوقفه المثبت.%n%nعند انتهائه يتابع المثبت بنفسه: يغلق التطبيق ويثبّت الإصدار الجديد ويعيد فتحه.
english.AppWorking=A download or conversion is running in ZLM Media Downloader. Setup does not stop it.%n%nWhen it finishes, Setup continues by itself: it closes the app, installs and opens it again.
arabic.OldWindows=Windows على هذا الجهاز تنقصه تحديثات
arabic.OldWindowsNote=يحتاجها ZLM Media Downloader، ولن يفتح التطبيق على الأرجح قبل تثبيتها.%n%nثبّت كل التحديثات المتاحة من Windows Update، ثم شغّل المثبت مرة أخرى.
arabic.OpenUpdates=فتح Windows Update
arabic.InstallAnyway=التثبيت على أي حال
english.OldWindows=Windows on this PC is missing updates
english.OldWindowsNote=ZLM Media Downloader needs them, and will probably not open until they are installed.%n%nInstall all available updates from Windows Update, then run Setup again.
english.OpenUpdates=Open Windows Update
english.InstallAnyway=Install anyway
arabic.DataQuestion=ماذا تريد أن تفعل ببيانات التطبيق؟
arabic.KeepData=الاحتفاظ بالإعدادات والمحركات (موصى به)
arabic.KeepDataNote=تُستخدم مرة أخرى إن أعدت تثبيت التطبيق.
arabic.RemoveData=إزالة كل شيء
arabic.RemoveDataNote=تُحذف الإعدادات والمحركات المنزّلة وعمليات تسجيل الدخول والسجلات والملفات المؤقتة نهائيًا.
arabic.MediaKept=الفيديوهات والملفات الصوتية التي نزّلتها لا تُحذف أبدًا.
arabic.UninstallButton=إزالة
arabic.ConfirmRemove=هل تريد حذف كل بيانات ZLM Media Downloader نهائيًا؟%n%n%1%n%nستُحذف الإعدادات والمحركات وعمليات تسجيل الدخول والسجلات والملفات المؤقتة، ولا يمكن استعادتها. تبقى الفيديوهات والملفات الصوتية التي نزّلتها.
english.DataQuestion=What should happen to the app's data?
english.KeepData=Keep my settings and engines (recommended)
english.KeepDataNote=They are used again if you reinstall the app.
english.RemoveData=Remove everything
english.RemoveDataNote=Settings, downloaded engines, sign-ins, logs and temporary files are deleted for good.
english.MediaKept=The videos and audio files you downloaded are never deleted.
english.UninstallButton=Uninstall
english.ConfirmRemove=Delete all of ZLM Media Downloader's data for good?%n%n%1%n%nSettings, engines, sign-ins, logs and temporary files are deleted and cannot be restored. The videos and audio files you downloaded are kept.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; first, so that Setup can take it out for its own window without unpacking the rest
Source: "..\src\ZLM.MediaDownloader.App\Fonts\Alexandria-wght.ttf"; DestDir: "{app}"; DestName: "zlm-ui.ttf"; Flags: ignoreversion
Source: "..\assets\brand\zlm.ico"; DestDir: "{app}"; DestName: "zlm-pocket.ico"; Flags: ignoreversion
; includes legal\ (Terms, Privacy, Disclaimer, Third-party licences, Credits; en + ar), copied there by the app build (ZLM-LEGAL-1)
Source: "{#Publish}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; the ZLM logo shown by the uninstaller's data choice
Source: "..\assets\brand\zlm-256.png"; DestDir: "{app}"; DestName: "zlm.png"; Flags: ignoreversion

[InstallDelete]
; files of 1.0 that 1.1 no longer uses (download history database, notification-area icon); nothing else is touched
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

[Icons]
; Windows keeps the icon it once read from a path, also after an update: a new icon needs a new file name here and in [Files]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\zlm-pocket.ico"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\zlm-pocket.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent; Check: not Upgrading
; an update, silent or by hand: open the app again, once (after a silent one as it was)
Filename: "{app}\{#AppExe}"; Parameters: "{code:RelaunchArgs}"; Flags: nowait runasoriginaluser; Check: ShouldRelaunch

[Code]
var
  Relaunch: Boolean;   // open the app again at the end: it was open (silent), or is being updated by hand
  Upgrade: Boolean;    // started by hand over an installed copy: no pages, Setup does it all by itself
  RemoveAll: Boolean;  // the uninstaller's "Remove everything" choice

function AddFontResourceEx(Name: String; Flags: DWORD; Reserved: DWORD): Integer; external 'AddFontResourceExW@gdi32.dll stdcall';
function RemoveFontResourceEx(Name: String; Flags: DWORD; Reserved: DWORD): Boolean; external 'RemoveFontResourceExW@gdi32.dll stdcall';

// For this process only (FR_PRIVATE). Without it Windows shows its own font: never a reason to stop.
procedure LoadFont(const FileName: String);
begin
  if AddFontResourceEx(FileName, $10, 0) = 0 then Log('ZLM: the interface font could not be loaded');
end;

function HasParam(const Name: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Name) = 0 then Result := True;
end;

function OpenEvent(Access: DWORD; Inherit: BOOL; Name: String): THandle; external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(Event: THandle): BOOL; external 'SetEvent@kernel32.dll stdcall';
function WaitForSingleObject(Handle: THandle; Milliseconds: DWORD): DWORD; external 'WaitForSingleObject@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): BOOL; external 'CloseHandle@kernel32.dll stdcall';
function EnumWindows(Callback: LongWord; Param: LongInt): BOOL; external 'EnumWindows@user32.dll stdcall';
function GetWindowThreadProcessId(Wnd: HWND; var Pid: DWORD): DWORD; external 'GetWindowThreadProcessId@user32.dll stdcall';
function SendMessageTimeout(Wnd: HWND; Msg: UINT; WParam, LParam: LongInt; Flags, Timeout: UINT; var Answer: DWORD): LongInt; external 'SendMessageTimeoutW@user32.dll stdcall';

function SetTimer(Wnd: HWND; Id, Milliseconds: UINT; Callback: LongWord): UINT; external 'SetTimer@user32.dll stdcall';
function KillTimer(Wnd: HWND; Id: UINT): BOOL; external 'KillTimer@user32.dll stdcall';
function FindWindowEx(Parent, After: HWND; ClassName, Title: String): HWND; external 'FindWindowExW@user32.dll stdcall';
function GetCurrentProcessId(): DWORD; external 'GetCurrentProcessId@kernel32.dll stdcall';

var
  OldPid: DWORD;       // a running copy from before 1.1.7's "Quit" event, 0 when there is none
  Stage: UINT;         // the message EndWindow sends

// 1 = set, 0 = not set, -1 = there is no such event (an older copy is running)
function EventState(const Name: String; Signal: Boolean): Integer;
var
  H: THandle;
begin
  Result := -1;
  H := OpenEvent($100002, False, 'Local\ZLM.MediaDownloader.' + Name); // SYNCHRONIZE or EVENT_MODIFY_STATE
  if H = 0 then Exit;
  if Signal then SetEvent(H);
  if WaitForSingleObject(H, 0) = 0 then Result := 1 else Result := 0;
  CloseHandle(H);
end;

// Copies without the events: an engine started by the app is still running. When Windows does not say, nothing is closed.
function OldCopyWorking(): Boolean;
var
  Wmi, Found, App: Variant;
begin
  Result := True;
  OldPid := 0;
  try
    Wmi := CreateOleObject('WbemScripting.SWbemLocator');
    Wmi := Wmi.ConnectServer('.', 'root\CIMV2');
    Found := Wmi.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = "{#AppExe}"');
    if Found.Count <> 1 then Exit;
    App := Found.ItemIndex(0);
    OldPid := App.ProcessId;
    Found := Wmi.ExecQuery(Format('SELECT ProcessId FROM Win32_Process WHERE ParentProcessId = %d AND (Name = "yt-dlp.exe" OR Name = "ffmpeg.exe" OR Name = "ffprobe.exe")', [OldPid]));
    Result := Found.Count > 0;
  except
    Log('ZLM: the running app could not be examined: ' + GetExceptionMessage);
  end;
end;

function AppWorking(): Boolean;
var
  State: Integer;
begin
  State := EventState('Working', False);
  if State < 0 then Result := OldCopyWorking() else Result := State = 1;
end;

function EndWindow(Wnd: HWND; Param: LongInt): BOOL;
var
  Pid, Answer: DWORD;
begin
  GetWindowThreadProcessId(Wnd, Pid);
  if Pid = OldPid then SendMessageTimeout(Wnd, Stage, Ord(Stage = $16), 1, 2, 5000, Answer); // 1 = ENDSESSION_CLOSEAPP, 2 = SMTO_ABORTIFHUNG
  Result := True;
end;

// The app's own "Quit", or for older copies the messages Windows' Restart Manager sends: the app closes itself and keeps its data.
procedure AskAppToClose();
var
  Callback: LongWord;
begin
  if EventState('Quit', True) >= 0 then Exit;
  if OldPid = 0 then Exit;
  Callback := CreateCallback(@EndWindow);
  Stage := $11; // WM_QUERYENDSESSION
  EnumWindows(Callback, 0);
  Stage := $16; // WM_ENDSESSION
  EnumWindows(Callback, 0);
end;

// While the message below is open: presses its Retry once the app has finished its work.
procedure WorkTimer(Wnd: HWND; Msg, Id: UINT; Time: DWORD);
var
  Box: HWND;
  Pid: DWORD;
begin
  if AppWorking() then Exit;
  Box := FindWindowEx(0, 0, '#32770', SetupMessage(msgSetupAppTitle));
  while Box <> 0 do
  begin
    GetWindowThreadProcessId(Box, Pid);
    if Pid = GetCurrentProcessId() then PostMessage(Box, $111, IDRETRY, 0); // WM_COMMAND
    Box := FindWindowEx(0, Box, '#32770', SetupMessage(msgSetupAppTitle));
  end;
end;

function WaitMessage(): Boolean;
var
  Timer: UINT;
begin
  Timer := SetTimer(0, 0, 1000, CreateCallback(@WorkTimer));
  Result := MsgBox(CustomMessage('AppWorking'), mbInformation, MB_RETRYCANCEL) = IDRETRY;
  KillTimer(0, Timer);
end;

// Closes the running app, never during a download or a conversion. False: the user cancelled, or a silent Setup waited an hour.
function CloseApp(): Boolean;
var
  Working, Asked, Waited: Integer;
begin
  Result := True;
  Working := 0;
  Asked := 0;
  Waited := 0;
  while CheckForMutexes('{#AppMutexName}') and (Asked < 60) do
  begin
    if AppWorking() then
    begin
      Working := Working + 1;
      Asked := 0;
      if Working = 1 then Log('ZLM: the app is working, Setup waits');
      if WizardSilent then Result := Waited < 7200
      else if Working > 6 then // three seconds: longer than an engine that only reads its version
      begin
        Result := WaitMessage();
        Working := 0;
      end;
      if not Result then Exit;
    end
    else
    begin
      Working := 0;
      if Asked mod 20 = 0 then AskAppToClose();
      Asked := Asked + 1;
    end;
    Sleep(500);
    Waited := Waited + 1;
  end;
  Log(Format('ZLM: app closed=%d after %d ms', [Ord(not CheckForMutexes('{#AppMutexName}')), Waited * 500]));
end;

// Inno's own Exec refuses to start Setup itself. /LANG keeps the second Setup from asking again.
function ShellExecute(Wnd: HWND; Verb, FileName, Params, Dir: String; Show: Integer): THandle; external 'ShellExecuteW@shell32.dll stdcall';

// First installation by hand: the language, once. The other one needs Setup to start again with it. False: this Setup ends.
function AskLanguage(): Boolean;
var
  Wanted, Params: String;
  I: Integer;
begin
  Result := True;
  if WizardSilent or Upgrade or (ExpandConstant('{param:LANG|}') <> '') then Exit;
  case TaskDialogMsgBox('Choose the language'#13#10'اختر اللغة', '', mbConfirmation, MB_YESNOCANCEL, ['English', 'العربية'], 0) of
    IDYES: Wanted := 'english';
    IDNO: Wanted := 'arabic';
  else
    Result := False;
  end;
  if not Result or (Wanted = ActiveLanguage) then Exit;
  if IsAdminInstallMode then Params := '/ALLUSERS' else Params := '/CURRENTUSER';
  for I := 1 to ParamCount do // what the user passed, without what Setup's loader added
    if (Pos('/SL5=', ParamStr(I)) <> 1) and (Pos('/SPAWNWND=', ParamStr(I)) <> 1) and (Pos('/NOTIFYWND=', ParamStr(I)) <> 1) then
      Params := Params + ' ' + AddQuotes(ParamStr(I));
  Result := ShellExecute(0, 'open', ExpandConstant('{srcexe}'), '/LANG=' + Wanted + ' ' + Params, '', SW_SHOWNORMAL) <= 32; // not started: go on in this language
end;

function NtQuerySystemInformation(InfoClass: DWORD; var Info: DWORD; Length: DWORD; var Returned: DWORD): LongInt; external 'NtQuerySystemInformation@ntdll.dll stdcall';

// Windows 10 without its later updates turns the processor's stack protection (CET) on for programs, but lacks what .NET needs
// to work with it: .NET then ends the app at its start (0x80131506) without a word on the screen. The updates bring it; the
// protection stays on. False: the user goes to Windows Update, and this Setup ends.
function WindowsReady(): Boolean;
var
  KernelBase: AnsiString;
  Flags, Returned: DWORD;
begin
  Result := True;
  // 221 = SystemShadowStackInformation: 1 the processor has it, 2 programs may use it; an error on a Windows that does not know it
  if WizardSilent or (NtQuerySystemInformation(221, Flags, 4, Returned) <> 0) or (Flags and 3 <> 3) then Exit;
  // what .NET looks for (QueueUserAPC2), by its name in the 64-bit file: Setup itself is a 32-bit program
  if not LoadStringFromFile(ExpandConstant('{sys}\kernelbase.dll'), KernelBase) or (Pos('QueueUserAPC2', KernelBase) > 0) then Exit;
  Log('ZLM: Windows lacks the updates .NET needs with CET');
  Result := TaskDialogMsgBox(CustomMessage('OldWindows'), CustomMessage('OldWindowsNote'), mbInformation, MB_YESNO, [CustomMessage('OpenUpdates'), CustomMessage('InstallAnyway')], 0) = IDNO;
  if not Result then ShellExecute(0, 'open', 'ms-settings:windowsupdate', '', '', SW_SHOWNORMAL);
end;

// The app's updater starts Setup with /SILENT /ZLMSTATE=window|tray and then closes itself. 1.1.5 and older pass only
// /RESTARTAPPLICATIONS (they were open with their window), and may be gone before Setup can see them.
function InitializeSetup(): Boolean;
begin
  Upgrade := not WizardSilent and RegKeyExists(HKA, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{8F3C2A71-5D4E-4B9A-9C61-2E7A0D4B6F13}_is1');
  Relaunch := WizardSilent and (CheckForMutexes('{#AppMutexName}') or (ExpandConstant('{param:ZLMSTATE|}') <> '') or HasParam('/RESTARTAPPLICATIONS'));
  Result := AskLanguage();
  if not Result then Exit;
  ExtractTemporaryFile('zlm-ui.ttf');
  LoadFont(ExpandConstant('{tmp}\zlm-ui.ttf'));
  Result := WindowsReady() and CloseApp();
  Relaunch := Relaunch or Upgrade;
  Log(Format('ZLM: upgrade by hand=%d, relaunch=%d', [Ord(Upgrade), Ord(Relaunch)]));
end;

function Upgrading(): Boolean;
begin
  Result := Upgrade;
end;

// folder, language and tasks stay as they were chosen at the first installation
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := Upgrade;
end;

// Inno Setup always shows the last page before installing when all others are skipped: its Install button is pressed here
procedure CurPageChanged(CurPageID: Integer);
begin
  if Upgrade and (CurPageID = wpReady) then PostMessage(WizardForm.NextButton.Parent.Handle, $111, 0, WizardForm.NextButton.Handle); // WM_COMMAND, BN_CLICKED
end;

function ShouldRelaunch(): Boolean;
begin
  Result := Relaunch and not CheckForMutexes('{#AppMutexName}');
end;

function RelaunchArgs(Param: String): String;
begin
  if CompareText(ExpandConstant('{param:ZLMSTATE|}'), 'tray') = 0 then Result := '--tray' else Result := '';
end;

function DataFolder(): String;
begin
  Result := ExpandConstant('{localappdata}\ZLM Media Downloader');
end;

function IsReparsePoint(const Path: String): Boolean;
var
  F: TFindRec;
begin
  Result := False;
  if FindFirst(Path, F) then
  begin
    Result := (F.Attributes and $400) <> 0; // FILE_ATTRIBUTE_REPARSE_POINT
    FindClose(F);
  end;
end;

// Only what the app itself writes there (Engines\AppPaths.cs, Core\CacheManager.cs). Anything else in the folder, and
// every downloaded file, stays. DelTree removes a link inside without entering it; a linked data folder is left alone.
procedure RemoveAppData();
var
  Data: String;
begin
  Data := DataFolder();
  if not DirExists(Data) or IsReparsePoint(Data) then Exit;
  DelTree(Data + '\engines', True, True, True);
  DelTree(Data + '\signin', True, True, True); // the sign-ins made inside the app
  DelTree(Data + '\logs', True, True, True);
  DelTree(Data + '\cache', True, True, True);
  DelTree(Data + '\temp', True, True, True);
  DeleteFile(Data + '\settings.json');
  DeleteFile(Data + '\settings.json.tmp');
  DeleteFile(Data + '\settings.json.bak');
  DelTree(Data + '\zlm.db*', False, True, False);
  DelTree(Data + '\*.dmp', False, True, False);
  RemoveDir(Data); // only when nothing else is left in it
  Log('ZLM: app data removed from ' + Data);
end;

function NewText(Form: TSetupForm; const Caption: String; Left, Top, Width: Integer; Size: Integer; Bold: Boolean; Color: TColor): TNewStaticText;
begin
  Result := TNewStaticText.Create(Form);
  Result.Parent := Form;
  Result.AutoSize := False;
  Result.WordWrap := True;
  Result.Left := Left;
  Result.Top := Top;
  Result.Width := Width;
  Result.Caption := Caption;
  Result.Font.Size := Size;
  if Bold then Result.Font.Style := [fsBold];
  Result.Font.Color := Color;
  Result.AdjustHeight;
end;

// Keep (the default) or remove everything; removing asks once more. False: the user cancelled the uninstall.
function AskData(): Boolean;
var
  Form: TSetupForm;
  Logo: TBitmapImage;
  Keep, Remove: TNewRadioButton;
  Ok, Cancel: TNewButton;
  Teal, Muted: TColor;
  W: Integer;
begin
  Result := True;
  Teal := StrToColor('#0A6873');
  Muted := StrToColor('#59626C');
  Form := CreateCustomForm(ScaleX(480), ScaleY(300), False, True);
  try
    Form.Caption := SetupMessage(msgUninstallAppTitle);
    W := Form.ClientWidth - ScaleX(40);
    if FileExists(ExpandConstant('{app}\zlm.png')) then
    begin
      Logo := TBitmapImage.Create(Form);
      Logo.Parent := Form;
      Logo.SetBounds(ScaleX(20), ScaleY(20), ScaleX(40), ScaleY(40));
      Logo.Stretch := True;
      Logo.PngImage.LoadFromFile(ExpandConstant('{app}\zlm.png'));
    end;
    NewText(Form, '{#AppName}', ScaleX(72), ScaleY(20), W - ScaleX(52), 12, True, Teal);
    NewText(Form, CustomMessage('DataQuestion'), ScaleX(72), ScaleY(44), W - ScaleX(52), 10, False, clWindowText);

    Keep := TNewRadioButton.Create(Form);
    Keep.Parent := Form;
    Keep.SetBounds(ScaleX(20), ScaleY(84), W, ScaleY(20));
    Keep.Caption := CustomMessage('KeepData');
    Keep.Font.Style := [fsBold];
    Keep.Checked := True;
    NewText(Form, CustomMessage('KeepDataNote'), ScaleX(38), ScaleY(106), W - ScaleX(18), 9, False, Muted);

    Remove := TNewRadioButton.Create(Form);
    Remove.Parent := Form;
    Remove.SetBounds(ScaleX(20), ScaleY(140), W, ScaleY(20));
    Remove.Caption := CustomMessage('RemoveData');
    Remove.Font.Style := [fsBold];
    NewText(Form, CustomMessage('RemoveDataNote'), ScaleX(38), ScaleY(162), W - ScaleX(18), 9, False, Muted).Top;
    NewText(Form, CustomMessage('MediaKept'), ScaleX(20), ScaleY(210), W, 9, True, Teal);

    Ok := TNewButton.Create(Form);
    Ok.Parent := Form;
    Ok.Caption := CustomMessage('UninstallButton');
    Ok.ModalResult := mrOk;
    Ok.Default := True;
    Cancel := TNewButton.Create(Form);
    Cancel.Parent := Form;
    Cancel.Caption := SetupMessage(msgButtonCancel);
    Cancel.ModalResult := mrCancel;
    Cancel.Cancel := True;
    Ok.Width := Form.CalculateButtonWidth([Ok.Caption, Cancel.Caption]);
    Cancel.Width := Ok.Width;
    Ok.Height := ScaleY(25);
    Cancel.Height := Ok.Height;
    Cancel.Left := Form.ClientWidth - ScaleX(20) - Cancel.Width;
    Ok.Left := Cancel.Left - ScaleX(8) - Ok.Width;
    Ok.Top := Form.ClientHeight - ScaleY(20) - Ok.Height;
    Cancel.Top := Ok.Top;
    Form.ActiveControl := Ok;
    Form.FlipAndCenterIfNeeded(False, nil, False);

    while True do
    begin
      if Form.ShowModal() <> mrOk then begin Result := False; Exit; end;
      RemoveAll := Remove.Checked;
      if not RemoveAll then Exit;
      if MsgBox(FmtMessage(CustomMessage('ConfirmRemove'), [DataFolder()]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then Exit;
    end;
  finally
    Form.Free();
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // a silent uninstall keeps the data; the choice is asked after Windows' "Are you sure" and before anything is removed
  if (CurUninstallStep = usAppMutexCheck) and not UninstallSilent and DirExists(DataFolder()) then
  begin
    LoadFont(ExpandConstant('{app}\zlm-ui.ttf'));
    try
      if not AskData() then Abort;
    finally
      RemoveFontResourceEx(ExpandConstant('{app}\zlm-ui.ttf'), $10, 0); // or the file could not be deleted
    end;
    Log(Format('ZLM: remove all data = %d', [Ord(RemoveAll)]));
  end;
  // "Start with Windows" (Core\WindowsStart.cs) goes with the app, whatever happens to its data
  if CurUninstallStep = usPostUninstall then
  begin
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run', '{#AppName}');
  end;
  if (CurUninstallStep = usPostUninstall) and RemoveAll then RemoveAppData();
end;
