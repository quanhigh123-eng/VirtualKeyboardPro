#define MyAppName "Virtual Keyboard Pro"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Virtual Keyboard Pro"
#define MyAppExeName "VirtualKeyboardPro.exe"

[Setup]
AppId={{B1E2C39A-7C5D-4E93-A3E4-3E4F4F8A6C21}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\VirtualKeyboardPro
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=installer-output
OutputBaseFilename=VirtualKeyboardPro-Setup-x64
SetupIconFile=
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a Desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Virtual Keyboard Pro"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\Virtual Keyboard Pro"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch Virtual Keyboard Pro"; Flags: postinstall nowait skipifsilent
