; YA-HISTO - installatore Windows (Inno Setup 6). Richiesta di IC8TEM del 16/11/2026 15:55 ("mi devi fare l'installatore per ya-histo");
; scelte approvate alle 16:00: cartella C:\YA-HISTO modificabile (niente Programmi, niente AppData: impostazioni restano in
; C:\YA-HISTO\data come con lo zip, cosi' l'aggiornamento automatico continua a funzionare), collegamenti nel menu Start e sul desktop.
; Compilato da .github/workflows/build.yml: iscc /DVer=1.0.5 /DArch=x64 /DSrc=<cartella dello zip> /DOut=<uscita> ya-histo.iss
#ifndef YVer
  #define YVer "0.0.0"
#endif
#ifndef YArch
  #define YArch "x64"
#endif
#ifndef YNome
  #define YNome "windows-" + YArch
#endif

[Setup]
AppId={{8C2D5A71-4B9E-4F3A-A6D2-7E1F0B3C9D14}
AppName=YA-HISTO
AppVersion={#YVer}
AppVerName=YA-HISTO {#YVer}
AppPublisher=Costantino Cerrotta IC8TEM
AppPublisherURL=https://github.com/ic8tem/YA-HISTO
AppSupportURL=https://github.com/ic8tem/YA-HISTO/wiki
AppUpdatesURL=https://github.com/ic8tem/YA-HISTO/releases
DefaultDirName={sd}\YA-HISTO
DefaultGroupName=YA-HISTO
DisableProgramGroupPage=yes
LicenseFile={#YSrc}\LICENSE
SetupIconFile={#YIcona}
UninstallDisplayIcon={app}\YA-HISTO.exe
OutputDir={#YOut}
OutputBaseFilename=YA-HISTO-{#YVer}-{#YNome}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; niente diritti di amministratore: la cartella resta dell'utente e scrivibile
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
UsePreviousAppDir=yes
#if YArch == "x64"
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#elif YArch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#endif
#ifdef YWin7
MinVersion=6.1sp1
#else
MinVersion=10.0
#endif

[Languages]
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktop"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; i file di lavoro dell'utente (data\config.ini, registri) non vengono toccati: si installano solo i file del pacchetto
Source: "{#YSrc}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\YA-HISTO"; Filename: "{app}\YA-HISTO.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\YA-HISTO"; Filename: "{app}\YA-HISTO.exe"; WorkingDir: "{app}"; Tasks: desktop

[Run]
Filename: "{app}\YA-HISTO.exe"; Description: "{cm:LaunchProgram,YA-HISTO}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; si tolgono solo i file temporanei; impostazioni dell'utente in data\ restano (l'utente li cancella se vuole)
Type: filesandordirs; Name: "{app}\data\tmp"
