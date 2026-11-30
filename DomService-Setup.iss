#define MyAppName "ДомСервис"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Учебный проект"
#define MyAppExeName "ZhilkomService.exe"

[Setup]
AppId={{F2800D18-6372-4878-9A54-B4C233D4A51D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\DomService
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=output
OutputBaseFilename=DomService-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
Uninstallable=yes

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"; Flags: unchecked

[Files]
Source: "publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\ДомСервис"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\ДомСервис"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Запустить ДомСервис"; Flags: postinstall nowait skipifsilent