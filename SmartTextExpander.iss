#define MyAppName "Smart Text Expander"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "Mohannad Emad Al-Kubaisi"
#define SourceDir "artifacts\publish\win-x64"

[Setup]
AppId={{6F4B8D21-9C73-4A52-B8E1-2D7F5A903641}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\SmartTextExpander
DefaultGroupName=Smart Text Expander
DisableProgramGroupPage=yes
OutputDir=artifacts\installer
OutputBaseFilename=SmartTextExpander-Setup
SetupIconFile=Assets\SmartTextExpander.ico
UninstallDisplayIcon={app}\SmartTextExpander.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Smart Text Expander"; Filename: "{app}\SmartTextExpander.exe"
Name: "{autodesktop}\Smart Text Expander"; Filename: "{app}\SmartTextExpander.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\SmartTextExpander.exe"; Description: "Launch Smart Text Expander"; Flags: postinstall nowait skipifsilent
