; Windows setup, compiled by eng/Release.cs with Inno Setup 6 (ADR-0025). Defined there: Version (0.6.6-beta.1),
; VersionNumber (for comparison, 0.6.6.1) and AppDirectory (publish output)

[Setup]
; never change the AppId: an installed version is found by it and updated in place
AppId={{FC4F6A2B-321D-4AA4-AA16-C9A65E8796B3}
AppName=NinePins
AppVersion={#Version}
AppPublisher=klaus0x7c4
AppPublisherURL=https://github.com/klaus0x7c4/ninepins
VersionInfoVersion={#VersionNumber}
; for the current account, without administrator rights: %LocalAppData%\Programs\NinePins
PrivilegesRequired=lowest
DefaultDirName={autopf}\NinePins
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
ShowLanguageDialog=auto
WizardStyle=modern
SetupIconFile=..\src\NinePins.Desktop\Assets\ninepins.ico
UninstallDisplayIcon={app}\NinePins.Desktop.exe
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[CustomMessages]
en.NewerVersionInstalled=A newer version of NinePins is already installed on this PC.%n%nThe older version may not be able to open your existing match reports.%n%nInstall the older version anyway?
de.NewerVersionInstalled=Auf diesem PC ist bereits eine neuere Version von NinePins installiert.%n%nDie ältere Version kann die vorhandenen Spielberichte möglicherweise nicht öffnen.%n%nDie ältere Version trotzdem installieren?
en.CloseBeforeUninstall=NinePins is still running. Please close it first.
de.CloseBeforeUninstall=NinePins ist noch geöffnet. Bitte zuerst beenden.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
; ignoreversion: all betas of a version have the same file version, the old files would be kept
Source: "{#AppDirectory}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\NinePins"; Filename: "{app}\NinePins.Desktop.exe"
Name: "{autodesktop}\NinePins"; Filename: "{app}\NinePins.Desktop.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\NinePins.Desktop.exe"; Description: "{cm:LaunchProgram,NinePins}"; Flags: nowait postinstall skipifsilent

[Code]
const
  VersionNumberKey = 'VersionNumber';

function InitializeSetup: Boolean;
var
  Installed, Current: Int64;
begin
  Result := True;
  if StrToVersion(GetPreviousData(VersionNumberKey, ''), Installed)
    and StrToVersion('{#VersionNumber}', Current)
    and (ComparePackedVersion(Installed, Current) > 0) then
    Result := SuppressibleMsgBox(CustomMessage('NewerVersionInstalled'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES;
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, VersionNumberKey, '{#VersionNumber}');
end;

// Windows does not allow writing to the file of a running program
function IsRunning: Boolean;
var
  ProgramFile: String;
begin
  ProgramFile := ExpandConstant('{app}\NinePins.Desktop.exe');
  Result := False;
  if FileExists(ProgramFile) then
    try
      TFileStream.Create(ProgramFile, fmOpenReadWrite).Free;
    except
      Result := True;
    end;
end;

// unlike the setup, the uninstaller does not close the program; it would remove files the program still needs
function InitializeUninstall: Boolean;
begin
  Result := True;
  while Result and IsRunning do
    Result := SuppressibleMsgBox(CustomMessage('CloseBeforeUninstall'), mbError, MB_RETRYCANCEL, IDCANCEL) = IDRETRY;
end;
