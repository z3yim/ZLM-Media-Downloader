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
; light or dark like Windows; everything on top of these colours is painted by glass.iss
WizardStyle=modern dynamic windows11 hidebevels
WizardSizePercent=125,125
WizardBackColor=#e5eff1
WizardBackColorDynamicDark=#12191d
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
; the app's text sizes (14 pixels, Arabic one more), and what the font measures there, so that ScaleX(1) is one pixel at 100%
DialogFontSize=10
DialogFontBaseScaleWidth=8
DialogFontBaseScaleHeight=22
arabic.DialogFontSize=11
arabic.DialogFontBaseScaleWidth=10
arabic.DialogFontBaseScaleHeight=25

[Messages]
; the window before the first page has little room and Windows' own font: short words
english.PrivilegesRequiredOverrideTitle=Setup
english.PrivilegesRequiredOverrideInstruction=Who is it for?
english.PrivilegesRequiredOverrideText2=Installing for all users needs administrator rights.
english.PrivilegesRequiredOverrideCurrentUserRecommended=Only for &me
english.PrivilegesRequiredOverrideAllUsers=For &all users
english.ButtonBack=&Back
english.ButtonNext=&Next
english.WizardLicense=License
english.LicenseLabel=ZLM Media Downloader is free and open source.
english.LicenseLabel3=Read the license. You need to accept it to continue.
english.LicenseAccepted=I &accept the license
english.LicenseNotAccepted=I &do not accept it
english.WizardSelectDir=Where to install
english.SelectDirDesc=The suggested folder suits most people.
english.SelectDirLabel3=[name] will be installed in this folder.
english.SelectDirBrowseLabel=To use another folder, press Browse.
english.BrowseDialogTitle=Choose a folder
english.BrowseDialogLabel=Choose a folder, then press OK.
english.WizardSelectTasks=Shortcuts
english.SelectTasksDesc=The app always gets a place in the Start menu.
english.SelectTasksLabel2=Choose what else you would like.
english.WizardReady=Ready to install
english.ReadyLabel1=Everything is set to install [name].
english.ReadyLabel2a=Press Install, or Back to change something.
english.ReadyLabel2b=Press Install to start.
english.WizardPreparing=Getting ready
english.PreparingDesc=Checking what is needed to install [name].
english.ApplicationsFound=These apps are using files that Setup has to replace.
english.ApplicationsFound2=These apps are using files that Setup has to replace. It can close them now and open them again when it is done.
english.CloseApplications=&Close them for me (recommended)
english.DontCloseApplications=&Do not close them
english.InstallingLabel=This takes less than a minute on most PCs.
english.FinishedHeadingLabel=[name] is installed
english.FinishedLabel=You will find it in the Start menu. Paste a link, and it does the rest.
english.FinishedLabelNoIcons=Paste a link, and it does the rest.
english.ClickFinish=
english.SetupAborted=[name] was not installed.%n%nFix the problem shown before, then run Setup again.
english.ExitSetupMessage=The app is not installed yet. You can run Setup again at any time.%n%nLeave Setup now?
english.ConfirmUninstall=Uninstall %1 from this PC?
english.UninstallStatusLabel=Please wait while %1 is removed.
english.WizardUninstalling=Uninstalling
english.UninstalledAll=%1 has been uninstalled.
english.UninstalledMost=%1 has been uninstalled.%n%nSome of its files could not be removed. You can delete them by hand.
arabic.SetupAppTitle=المثبّت
arabic.PrivilegesRequiredOverrideTitle=المثبّت
arabic.PrivilegesRequiredOverrideInstruction=لمن تريد تثبيته؟
arabic.PrivilegesRequiredOverrideText2=يتطلب التثبيت لجميع المستخدمين صلاحيات المسؤول.
arabic.PrivilegesRequiredOverrideCurrentUserRecommended=ل&ي فقط
arabic.PrivilegesRequiredOverrideAllUsers=ل&جميع المستخدمين
arabic.ButtonBack=ال&سابق
arabic.ButtonNext=ال&تالي
arabic.ButtonOK=&موافق
arabic.ButtonCancel=إل&غاء
; the bold font as Windows draws it here loses vowel marks and the dots of a last ya: titles and headings do without them
arabic.WizardLicense=الترخيص
arabic.LicenseLabel=ZLM Media Downloader مجاني ومفتوح المصدر.
arabic.LicenseLabel3=اقرأ الترخيص. يلزم قبوله للمتابعة.
arabic.LicenseAccepted=أ&وافق على الترخيص
arabic.LicenseNotAccepted=&لا أوافق
arabic.WizardSelectDir=مكان التثبيت
arabic.SelectDirDesc=المجلد المقترح مناسب لمعظم المستخدمين.
arabic.SelectDirLabel3=سيُثبَّت [name] في هذا المجلد.
arabic.SelectDirBrowseLabel=لاختيار مجلد آخر، اضغط استعراض.
arabic.DiskSpaceGBLabel=يلزم توفر [gb] GB على الأقل من المساحة.
arabic.DiskSpaceMBLabel=يلزم توفر [mb] MB على الأقل من المساحة.
arabic.DiskSpaceWarning=يحتاج التثبيت إلى %1 KB على الأقل، والمتاح على القرص المختار %2 KB فقط.%n%nهل تريد المتابعة على أي حال؟
arabic.DirExists=المجلد:%n%n%1%n%nموجود مسبقًا. هل تريد التثبيت فيه؟
arabic.BrowseDialogTitle=اختيار مجلد
arabic.BrowseDialogLabel=اختر مجلدًا، ثم اضغط موافق.
arabic.WizardSelectTasks=الاختصارات
arabic.SelectTasksDesc=يُضاف التطبيق إلى قائمة ابدأ دائمًا.
arabic.SelectTasksLabel2=اختر ما تريد إضافته.
arabic.WizardReady=جاهز للتثبيت
arabic.ReadyLabel1=كل شيء جاهز لتثبيت [name].
arabic.ReadyLabel2a=اضغط تثبيت، أو السابق لتغيير شيء.
arabic.ReadyLabel2b=اضغط تثبيت للبدء.
arabic.ReadyMemoDir=مجلد التثبيت:
arabic.ReadyMemoTasks=إضافات:
arabic.WizardPreparing=التحضير للتثبيت
arabic.PreparingDesc=يجري التحضير لتثبيت [name].
arabic.ApplicationsFound=تستخدم هذه التطبيقات ملفات يحتاج المثبّت إلى استبدالها.
arabic.ApplicationsFound2=تستخدم هذه التطبيقات ملفات يحتاج المثبّت إلى استبدالها. يمكنه إغلاقها الآن وإعادة فتحها عند الانتهاء.
arabic.CloseApplications=أ&غلقها تلقائيًا (موصى به)
arabic.DontCloseApplications=&لا تغلقها
arabic.CannotContinue=لا يمكن متابعة التثبيت. اضغط إلغاء للخروج.
arabic.WizardInstalling=قيد التثبيت
arabic.InstallingLabel=يستغرق ذلك أقل من دقيقة على معظم الأجهزة.
arabic.StatusClosingApplications=جارٍ إغلاق التطبيقات...
arabic.StatusCreateDirs=جارٍ إنشاء المجلدات...
arabic.StatusExtractFiles=جارٍ نسخ الملفات...
arabic.StatusCreateIcons=جارٍ إنشاء الاختصارات...
arabic.StatusSavingUninstall=جارٍ حفظ معلومات إزالة التثبيت...
arabic.StatusRunProgram=جارٍ إنهاء التثبيت...
arabic.StatusRollback=جارٍ التراجع عن التغييرات...
arabic.FinishedHeadingLabel=تم تثبيت [name]
arabic.FinishedLabel=ستجده في قائمة ابدأ. الصق رابطًا، ويتولى التطبيق الباقي.
arabic.FinishedLabelNoIcons=الصق رابطًا، ويتولى التطبيق الباقي.
arabic.ClickFinish=
arabic.SetupAborted=لم يُثبَّت [name].%n%nعالج المشكلة التي ظهرت، ثم شغّل المثبّت مرة أخرى.
arabic.ExitSetupTitle=الخروج من المثبّت
arabic.ExitSetupMessage=لم يُثبَّت التطبيق بعد. يمكنك تشغيل المثبّت مرة أخرى في أي وقت.%n%nهل تريد الخروج الآن؟
arabic.ConfirmUninstall=هل تريد إزالة %1 من هذا الجهاز؟
arabic.UninstallStatusLabel=يرجى الانتظار حتى تكتمل إزالة %1.
arabic.WizardUninstalling=قيد إزالة التثبيت
arabic.StatusUninstalling=جارٍ إزالة %1...
arabic.UninstalledAll=تمت إزالة %1.
arabic.UninstalledMost=تمت إزالة %1.%n%nتعذر حذف بعض ملفاته، ويمكنك حذفها يدويًا.

[CustomMessages]
arabic.AppWorking=يوجد تنزيل أو تحويل قيد التنفيذ
arabic.AppWorkingNote=لن يوقفه المثبّت. عند انتهائه يتابع المثبّت بنفسه: يغلق التطبيق ويثبّت الإصدار الجديد ويعيد فتحه.
arabic.TryAgain=إعادة المحاولة
english.AppWorking=A download or conversion is running
english.AppWorkingNote=Setup does not stop it. When it finishes, Setup continues by itself: it closes the app, installs and opens it again.
english.TryAgain=Try again
arabic.Leave=هل تريد الخروج من المثبت؟
arabic.LeaveNote=لم يُثبَّت التطبيق بعد. يمكنك تشغيل المثبّت مرة أخرى في أي وقت.
arabic.LeaveButton=خروج
arabic.StayButton=متابعة التثبيت
english.Leave=Leave Setup?
english.LeaveNote=The app is not installed yet. You can run Setup again at any time.
english.LeaveButton=Leave
english.StayButton=Keep installing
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
arabic.ConfirmRemove=هل تريد حذف كل بيانات التطبيق بلا رجعة؟
arabic.RemoveButton=حذف الكل
arabic.ConfirmRemoveNote=%1%n%nستُحذف الإعدادات والمحركات وعمليات تسجيل الدخول والسجلات والملفات المؤقتة، ولا يمكن استعادتها. تبقى الفيديوهات والملفات الصوتية التي نزّلتها.
english.DataQuestion=What should happen to the app's data?
english.KeepData=Keep my settings and engines (recommended)
english.KeepDataNote=They are used again if you reinstall the app.
english.RemoveData=Remove everything
english.RemoveDataNote=Settings, downloaded engines, sign-ins, logs and temporary files are deleted for good.
english.MediaKept=The videos and audio files you downloaded are never deleted.
english.UninstallButton=Uninstall
english.ConfirmRemove=Delete all of the app's data for good?
english.RemoveButton=Delete all
english.ConfirmRemoveNote=%1%n%nSettings, engines, sign-ins, logs and temporary files are deleted and cannot be restored. The videos and audio files you downloaded are kept.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; first, so that Setup can take them out for its own windows without unpacking the rest; Uninstall uses the installed ones
Source: "..\src\ZLM.MediaDownloader.App\Fonts\Alexandria-wght.ttf"; DestDir: "{app}"; DestName: "zlm-ui.ttf"; Flags: ignoreversion
Source: "..\assets\brand\zlm-256.png"; DestDir: "{app}"; DestName: "zlm.png"; Flags: ignoreversion
Source: "..\assets\brand\zlm.ico"; DestDir: "{app}"; DestName: "zlm-pocket.ico"; Flags: ignoreversion
; includes legal\ (Terms, Privacy, Disclaimer, Third-party licences, Credits; en + ar), copied there by the app build (ZLM-LEGAL-1)
Source: "{#Publish}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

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

#include "glass.iss"

function OpenEvent(Access: DWORD; Inherit: BOOL; Name: String): THandle; external 'OpenEventW@kernel32.dll stdcall';
function SetEvent(Event: THandle): BOOL; external 'SetEvent@kernel32.dll stdcall';
function WaitForSingleObject(Handle: THandle; Milliseconds: DWORD): DWORD; external 'WaitForSingleObject@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): BOOL; external 'CloseHandle@kernel32.dll stdcall';
function EnumWindows(Callback: LongWord; Param: LongInt): BOOL; external 'EnumWindows@user32.dll stdcall';
function GetWindowThreadProcessId(Wnd: HWND; var Pid: DWORD): DWORD; external 'GetWindowThreadProcessId@user32.dll stdcall';
function SendMessageTimeout(Wnd: HWND; Msg: UINT; WParam, LParam: LongInt; Flags, Timeout: UINT; var Answer: DWORD): LongInt; external 'SendMessageTimeoutW@user32.dll stdcall';

function SetTimer(Wnd: HWND; Id, Milliseconds: UINT; Callback: LongWord): UINT; external 'SetTimer@user32.dll stdcall';
function KillTimer(Wnd: HWND; Id: UINT): BOOL; external 'KillTimer@user32.dll stdcall';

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

// While the window below is open: presses its first button once the app has finished its work.
procedure WorkTimer(Wnd: HWND; Msg, Id: UINT; Time: DWORD);
begin
  if (AskRetry <> 0) and not AppWorking() then PostMessage(AskRetry, $F5, 0, 0); // BM_CLICK
end;

function WaitMessage(): Boolean;
var
  Timer: UINT;
begin
  Timer := SetTimer(0, 0, 1000, CreateCallback(@WorkTimer));
  Result := Ask(CustomMessage('AppWorking'), CustomMessage('AppWorkingNote'), CustomMessage('TryAgain'), SetupMessage(msgButtonCancel), 1, False, True) = 1;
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
  if ActiveLanguage = 'arabic' then I := 2 else I := 1;
  case Ask('Choose your language'#13#10'اختر لغتك', '', 'English', 'العربية', I, False, False) of
    1: Wanted := 'english';
    2: Wanted := 'arabic';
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
  Result := Ask(CustomMessage('OldWindows'), CustomMessage('OldWindowsNote'), CustomMessage('OpenUpdates'), CustomMessage('InstallAnyway'), 1, False, False) = 2;
  if not Result then ShellExecute(0, 'open', 'ms-settings:windowsupdate', '', '', SW_SHOWNORMAL);
end;

// The app's updater starts Setup with /SILENT /ZLMSTATE=window|tray and then closes itself. 1.1.5 and older pass only
// /RESTARTAPPLICATIONS (they were open with their window), and may be gone before Setup can see them.
function InitializeSetup(): Boolean;
begin
  Upgrade := not WizardSilent and RegKeyExists(HKA, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{8F3C2A71-5D4E-4B9A-9C61-2E7A0D4B6F13}_is1');
  Relaunch := WizardSilent and (CheckForMutexes('{#AppMutexName}') or (ExpandConstant('{param:ZLMSTATE|}') <> '') or HasParam('/RESTARTAPPLICATIONS'));
  ExtractTemporaryFile('zlm-ui.ttf');
  ExtractTemporaryFile('zlm.png');
  LoadFont(ExpandConstant('{tmp}\zlm-ui.ttf'));
  StartGlass(ExpandConstant('{tmp}\zlm.png'));
  Result := AskLanguage();
  if not Result then Exit;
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

// Keep (the default) or remove everything; removing asks once more. False: the user cancelled the uninstall.
function AskData(): Boolean;
var
  Form: TSetupForm;
  Note: TNewStaticText;
  Keep, Remove: TNewRadioButton;
  Ok, Cancel: TNewButton;
  W, Wide, H, Y: Integer;
begin
  Result := True;
  W := ScaleX(520);
  Wide := W - ScaleX(72);
  H := TextHeight(CustomMessage('KeepDataNote'), 'Alexandria', 10, Wide - ScaleX(34)) + TextHeight(CustomMessage('RemoveDataNote'), 'Alexandria', 10, Wide - ScaleX(34)) + TextHeight(CustomMessage('MediaKept'), 'Alexandria', 10, Wide);
  Form := NewForm(W, H + ScaleY(276));
  try
    Form.Caption := SetupMessage(msgUninstallAppTitle);
    NewText(Form, '{#AppName}', gFace, ScaleX(84), ScaleY(18), W - ScaleX(104), 13, gAccent);
    NewText(Form, CustomMessage('DataQuestion'), 'Alexandria', ScaleX(84), ScaleY(44), W - ScaleX(104), 10, gText);

    Keep := TNewRadioButton.Create(Form);
    Keep.Parent := Form;
    Keep.SetBounds(ScaleX(36), ScaleY(96), Wide, ScaleY(30));
    Keep.Caption := CustomMessage('KeepData');
    Keep.Font.Name := gFace;
    Keep.Checked := True;
    Note := NewText(Form, CustomMessage('KeepDataNote'), 'Alexandria', ScaleX(70), ScaleY(126), Wide - ScaleX(34), 10, gMuted);

    Remove := TNewRadioButton.Create(Form);
    Remove.Parent := Form;
    Remove.SetBounds(ScaleX(36), Note.Top + Note.Height + ScaleY(10), Wide, ScaleY(30));
    Remove.Caption := CustomMessage('RemoveData');
    Remove.Font.Name := gFace;
    Note := NewText(Form, CustomMessage('RemoveDataNote'), 'Alexandria', ScaleX(70), Remove.Top + ScaleY(30), Wide - ScaleX(34), 10, gMuted);
    Y := Note.Top + Note.Height + ScaleY(12);
    Note := NewText(Form, CustomMessage('MediaKept'), 'Alexandria', ScaleX(36), Y, Wide, 10, gAccent);
    Y := Note.Top + Note.Height + ScaleY(12);

    Cancel := NewKey(Form, SetupMessage(msgButtonCancel), W - ScaleX(20), Form.ClientHeight - ScaleY(54), gQuiet, mrCancel);
    Cancel.Cancel := True;
    Ok := NewKey(Form, CustomMessage('UninstallButton'), Cancel.Left - ScaleX(8), Cancel.Top, gKey, mrOk);
    Ok.Default := True;
    Form.ActiveControl := Ok;
    Form.FlipAndCenterIfNeeded(False, nil, False);
    DressForm(Form, ScaleY(84), Y);
    Dress(Keep, gRadio);
    Dress(Remove, gRadio);

    while True do
    begin
      if Form.ShowModal() <> mrOk then begin Result := False; Exit; end;
      RemoveAll := Remove.Checked;
      if not RemoveAll then Exit;
      if Ask(CustomMessage('ConfirmRemove'), FmtMessage(CustomMessage('ConfirmRemoveNote'), [DataFolder()]), CustomMessage('RemoveButton'), SetupMessage(msgButtonCancel), 2, True, True) = 1 then Exit;
    end;
  finally
    Form.Free();
  end;
end;

// The font and the icon from copies: a file in use could not be deleted
function InitializeUninstall(): Boolean;
begin
  Result := True;
  if CopyFile(ExpandConstant('{app}\zlm-ui.ttf'), ExpandConstant('{tmp}\zlm-ui.ttf'), False) then LoadFont(ExpandConstant('{tmp}\zlm-ui.ttf'));
  CopyFile(ExpandConstant('{app}\zlm.png'), ExpandConstant('{tmp}\zlm.png'), False);
  StartGlass(ExpandConstant('{tmp}\zlm.png'));
end;

procedure DeinitializeUninstall();
begin
  EndGlass;
  RemoveFontResourceEx(ExpandConstant('{tmp}\zlm-ui.ttf'), $10, 0); // or {tmp} would stay behind
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // a silent uninstall keeps the data; the choice is asked after Windows' "Are you sure" and before anything is removed
  if (CurUninstallStep = usAppMutexCheck) and not UninstallSilent and DirExists(DataFolder()) then
  begin
    if not AskData() then Abort;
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
