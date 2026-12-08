; Inno Setup script. Built by .github/workflows/windows.yml
[Setup]
AppName=NEXUS LINK
AppVersion=0.1.0
AppPublisher=NEXUS LINK
DefaultDirName={autopf}\NEXUS LINK
DefaultGroupName=NEXUS LINK
OutputBaseFilename=NexusLink-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
UninstallDisplayIcon={app}\NexusLink.exe

[Files]
Source: "..\publish\NexusLink.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\NEXUS LINK"; Filename: "{app}\NexusLink.exe"
Name: "{autodesktop}\NEXUS LINK"; Filename: "{app}\NexusLink.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
; Allow inbound connections from the phone (private networks only).
Filename: "netsh"; Parameters: "advfirewall firewall add rule name=""NEXUS LINK"" dir=in action=allow protocol=TCP localport=47800 profile=private program=""{app}\NexusLink.exe"""; Flags: runhidden
Filename: "{app}\NexusLink.exe"; Description: "Launch NEXUS LINK"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "netsh"; Parameters: "advfirewall firewall delete rule name=""NEXUS LINK"""; Flags: runhidden
