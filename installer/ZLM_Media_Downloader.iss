; ZLM Media Downloader installer (Inno Setup 6).
; Build:  installer\build.ps1 (test build, output in a scratch folder)  or  installer\build.ps1 -Final (artifacts\)
;         By hand: ISCC.exe installer\ZLM_Media_Downloader.iss   (after: dotnet publish ... -o artifacts\publish\win-x64)
; The app is self-contained (.NET runtime included). Engines (yt-dlp, FFmpeg, Deno) are not bundled:
; the app downloads them from their official releases on first use.

#define AppName "ZLM Media Downloader"
; AppVersion and Publish can be overridden: ISCC /DAppVersion=1.0.1 /DPublish=... (used for the upgrade test)
#ifndef AppVersion
  #define AppVersion "1.1.7"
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
; Same name as the app's single-instance mutex: setup and uninstall wait until the app is closed
AppMutex={#AppMutexName}
CloseApplications=yes
SetupLogging=yes

[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[LangOptions]
; the ZLM interface font (OFL 1.1), loaded for this process only (LoadFont): nothing is added to Windows' fonts
DialogFontName=Alexandria
WelcomeFontName=Alexandria

[CustomMessages]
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
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
; a silent update started by the app (it closes itself): open it again as it was, once
Filename: "{app}\{#AppExe}"; Parameters: "{code:RelaunchArgs}"; Flags: nowait runasoriginaluser; Check: ShouldRelaunch

[Code]
var
  Relaunch: Boolean;   // a silent update started while the app was open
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

// The app's updater starts Setup with /SILENT /ZLMSTATE=window|tray and then closes itself. 1.1.5 and older pass only
// /RESTARTAPPLICATIONS (they were open with their window), and may be gone before Setup can see them. Setup waits for the
// app to close, so it is never reported as running.
function InitializeSetup(): Boolean;
var
  I: Integer;
begin
  Relaunch := WizardSilent and (CheckForMutexes('{#AppMutexName}') or (ExpandConstant('{param:ZLMSTATE|}') <> '') or HasParam('/RESTARTAPPLICATIONS'));
  ExtractTemporaryFile('zlm-ui.ttf');
  LoadFont(ExpandConstant('{tmp}\zlm-ui.ttf'));
  I := 0;
  while WizardSilent and CheckForMutexes('{#AppMutexName}') and (I < 60) do
  begin
    Sleep(500);
    I := I + 1;
  end;
  Log(Format('ZLM: relaunch=%d, waited %d ms for the app to close', [Ord(Relaunch), I * 500]));
  Result := True;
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
  if (CurUninstallStep = usPostUninstall) and RemoveAll then RemoveAppData();
end;
