#define Product "AutoArchiveNext"
#define Program Product + ".exe"
#define ProjectUrl "https://github.com/BugLordI/EldenRingAutoArchive"
#ifndef PublishDir
  #define PublishDir AddBackslash(SourcePath) + "bin\Release\net8.0-windows\win-x64\publish"
#endif
#define ProductVersion GetVersionNumbersString(AddBackslash(PublishDir) + Program)

[Setup]
AppId={{7C5C700D-56BC-4904-87C8-A19FD9C1DCE5}
AppName=AutoArchive Next
AppVersion={#ProductVersion}
VersionInfoVersion={#ProductVersion}
AppPublisher=BugLordI
AppPublisherURL={#ProjectUrl}
AppSupportURL={#ProjectUrl}/issues
AppUpdatesURL={#ProjectUrl}/releases
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#Product}
DefaultGroupName=AutoArchive Next
UninstallDisplayIcon={app}\{#Program}
SetupIconFile={#AddBackslash(SourcePath)}AutoArchiveNext.ico
WizardStyle=modern
AllowNoIcons=yes
OutputDir={#AddBackslash(SourcePath)}bin\Release
OutputBaseFilename={#Product}-{#ProductVersion}-setup
Compression=lzma2
SolidCompression=yes

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\{#Program}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\e_sqlite3.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\GamesSaveDirectory.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\web\*"; DestDir: "{app}\web"; Flags: ignoreversion recursesubdirs
Source: "{#PublishDir}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Icons]
Name: "{group}\AutoArchive Next"; Filename: "{app}\{#Program}"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallProgram,AutoArchive Next}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\AutoArchive Next"; Filename: "{app}\{#Program}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#Program}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,AutoArchive Next}"; Flags: nowait postinstall skipifsilent shellexec
