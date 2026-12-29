#define Product "AutoArchivePlus"
#define Program Product + ".exe"
#define ProjectUrl "https://github.com/BugLordI/EldenRingAutoArchive"
#ifndef PublishDir
  #define PublishDir AddBackslash(SourcePath) + "bin\Release\net8.0-windows\win-x64\publish"
#endif
#define ProductVersion GetVersionNumbersString(AddBackslash(PublishDir) + Program)

[Setup]
; Keep the original AppId so upgrades reuse the existing installation directory.
AppId={{BC4F3AC8-1D35-4517-B792-34AC2F958B16}
AppName={#Product}
AppVersion={#ProductVersion}
VersionInfoVersion={#ProductVersion}
AppPublisher=BugLordI
AppPublisherURL={#ProjectUrl}
AppSupportURL={#ProjectUrl}/issues
AppUpdatesURL={#ProjectUrl}/releases
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DefaultDirName={autopf}\{#Product}
DefaultGroupName={#Product}
UninstallDisplayIcon={app}\{#Program}
SetupIconFile={#AddBackslash(SourcePath)}xinwang-ds3-ico.ico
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
Source: "{#PublishDir}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
; The app creates data.db on first run. Keep existing rules and settings across upgrades.
Source: "{#PublishDir}\AppConfig.json"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "{#PublishDir}\GamesSaveDirectory.json"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall

[Icons]
Name: "{group}\{#Product}"; Filename: "{app}\{#Program}"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallProgram,{#Product}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#Product}"; Filename: "{app}\{#Program}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#Program}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#Product}}"; Flags: nowait postinstall skipifsilent shellexec
