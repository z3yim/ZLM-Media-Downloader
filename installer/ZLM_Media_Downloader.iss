; ZLM Media Downloader installer (Inno Setup 6).
; Build:  installer\build.ps1 (test build, output in a scratch folder)  or  installer\build.ps1 -Final (artifacts\)
;         By hand: ISCC.exe installer\ZLM_Media_Downloader.iss   (after: dotnet publish ... -o artifacts\publish\win-x64)
; The app is self-contained (.NET runtime included). Engines (yt-dlp, FFmpeg, Deno) are not bundled:
; the app downloads them from their official releases on first use.

#define AppName "ZLM Media Downloader"
; AppVersion and Publish can be overridden: ISCC /DAppVersion=1.0.1 /DPublish=... (used for the upgrade test)
#ifndef AppVersion
  #define AppVersion "1.1.3"
#endif
#define AppExe "ZLMMediaDownloader.exe"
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
AppMutex=Local\ZLM.MediaDownloader.Single
CloseApplications=yes
SetupLogging=yes

[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
arabic.DeleteData=هل تريد حذف إعدادات ZLM Media Downloader والمحركات التي نزّلها؟%n%nالمجلد: %1%n%nلن تُحذف الملفات التي نزّلتها. اختر «لا» للاحتفاظ بها إن كنت ستعيد التثبيت.
english.DeleteData=Also delete ZLM Media Downloader's settings and downloaded engines?%n%nFolder: %1%n%nThe media files you downloaded are not deleted. Choose No to keep them for a reinstall.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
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
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
// Optional removal of the app's own data folder only. Default answer is No (keep data).
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  Data := ExpandConstant('{localappdata}\ZLM Media Downloader');
  if UninstallSilent or not DirExists(Data) then Exit;
  if MsgBox(FmtMessage(CustomMessage('DeleteData'), [Data]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    DelTree(Data, True, True, True);
end;
