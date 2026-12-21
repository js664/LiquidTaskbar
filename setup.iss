[Setup]
AppId=js664.LiquidTaskbar
AppName=Liquid Taskbar
AppVersion=0.3.0
VersionInfoVersion=0.3.0.0
AppPublisher=js664
AppPublisherURL=https://github.com/js664/LiquidTaskbar
AppSupportURL=https://github.com/js664/LiquidTaskbar/issues
DefaultDirName={localappdata}\Programs\LiquidTaskbar
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible and not arm64
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
AppMutex=Local\LiquidTaskbar-v1
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\LiquidTaskbar.exe
SetupIconFile=app.ico
WizardStyle=modern
LicenseFile=LICENSE
CloseApplications=no
InfoBeforeFile=INSTALL.txt
OutputDir=out
OutputBaseFilename=LiquidTaskbar-Setup-x64
Compression=lzma2
SolidCompression=yes
[Tasks]
Name: "startup"; Description: "Start Liquid Taskbar when I sign in"; Flags: unchecked
[Files]
Source: "LiquidTaskbar.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "GlassHost.dll"; DestDir: "{app}"; Flags: ignoreversion; Check: InstallBackdrop
Source: "Frost.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "Glisse-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Liquid Taskbar"; Filename: "{app}\LiquidTaskbar.exe"
Name: "{userstartup}\Liquid Taskbar"; Filename: "{app}\LiquidTaskbar.exe"; Tasks: startup
[Run]
Filename: "{app}\LiquidTaskbar.exe"; Description: "Launch Liquid Taskbar"; Flags: nowait postinstall skipifsilent
[UninstallDelete]
Type: files; Name: "{userstartup}\Liquid Taskbar.lnk"

[Code]
// Explorer may still have the exact same helper loaded from a prior release.
function InstallBackdrop: Boolean;
var
  Target: String;
begin
  Target := ExpandConstant('{app}\GlassHost.dll');
  Result := True;
  if FileExists(Target) then
    Result := CompareText(GetSHA256OfFile(Target), '{#GetSHA256OfFile("GlassHost.dll")}') <> 0;
end;
