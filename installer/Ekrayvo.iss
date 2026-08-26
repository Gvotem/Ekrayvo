#define MyAppName "Ekrayvo"
#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts\installer"
#endif
#define MyAppPublisher "Gvotem"
#define MyAppURL "https://github.com/Gvotem/Ekrayvo"
#define MyAppExeName "Ekrayvo.exe"

[Setup]
AppId={{8BCA727C-0723-4F13-BFED-B4AF70B61653}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
AppCopyright=Copyright © 2026 Gvotem
DefaultDirName={localappdata}\Programs\Ekrayvo
DefaultGroupName=Ekrayvo
DisableProgramGroupPage=yes
UsePreviousAppDir=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir={#OutputDir}
OutputBaseFilename=Ekrayvo-Setup-{#MyAppVersion}
SetupIconFile=..\Assets\Ekrayvo-mint.ico
UninstallDisplayIcon={app}\Ekrayvo.exe
UninstallDisplayName=Ekrayvo
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern dynamic
WizardSizePercent=110
CloseApplications=yes
RestartApplications=no
AppMutex=Ekrayvo.SingleInstance
Uninstallable=yes
CreateUninstallRegKey=yes
SetupLogging=yes
LicenseFile=..\LICENSE
DirExistsWarning=no
AllowNoIcons=yes

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Ekrayvo"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\Ekrayvo"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Запустить Ekrayvo"; Flags: nowait postinstall skipifsilent

[Code]
var
  DeleteUserSettings: Boolean;

function InitializeUninstall(): Boolean;
begin
  DeleteUserSettings :=
    SuppressibleMsgBox(
      'Удалить также пользовательские настройки Ekrayvo?' + #13#10 + #13#10 +
      'Если выбрать «Нет», горячая клавиша, язык и другие настройки сохранятся для следующей установки.',
      mbConfirmation, MB_YESNO, IDNO) = IDYES;
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Ekrayvo');
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'DesktopAiLens');

    if DeleteUserSettings then
    begin
      DelTree(ExpandConstant('{userappdata}\Ekrayvo'), True, True, True);
      DelTree(ExpandConstant('{userappdata}\DesktopAiLens'), True, True, True);
    end;
  end;
end;
