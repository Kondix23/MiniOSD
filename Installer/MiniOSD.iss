; MiniOSD All-in-One Offline Installer (Inno Setup 6) — v1.2.0 Multilingual
; Bundles self-contained MiniOSD.exe (.NET 10), Intel PresentMon 2.6.1, and PawnIO 2.2.0 offline.
#define MyAppName "MiniOSD"
#define MyAppVersion "1.3.0"
#define MyAppPublisher "MiniOSD Contributors (Open Source)"
#define MyAppExeName "MiniOSD.exe"

[Setup]
AppId={{8F5E3A21-4C9B-4D72-A16E-9B2C3D4E5F10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
OutputDir=..\dist
OutputBaseFilename=MiniOSD-Setup-{#MyAppVersion}
SetupIconFile=..\Assets\MiniOSD.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=auto
LanguageDetectionMethod=uilanguage
AppMutex=Local\MiniOSD_SingleInstance
CloseApplications=yes
InfoAfterFile=CZYTAJ_TO.txt
VersionInfoVersion={#MyAppVersion}.0
VersionInfoProductName={#MyAppName}
VersionInfoDescription=MiniOSD Performance Overlay Setup (Offline All-in-One)
VersionInfoCopyright=Copyright (c) 2026 MiniOSD Contributors (MIT)

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "czech"; MessagesFile: "compiler:Languages\Czech.isl"
Name: "slovak"; MessagesFile: "compiler:Languages\Slovak.isl"
Name: "hungarian"; MessagesFile: "compiler:Languages\Hungarian.isl"
Name: "finnish"; MessagesFile: "compiler:Languages\Finnish.isl"
Name: "swedish"; MessagesFile: "compiler:Languages\Swedish.isl"
Name: "norwegian"; MessagesFile: "compiler:Languages\Norwegian.isl"

[CustomMessages]
english.PawnIoGroup=Additional components:
english.PawnIoTask=Install bundled PawnIO driver (for CPU temperatures, offline)
english.PawnIoInstallStatus=Installing bundled PawnIO driver (CPU temperatures)...
english.PawnIoExtractFail=Could not extract the bundled PawnIO installer.%n%nMiniOSD will still work (FPS, GPU and RAM). You can install PawnIO later from https://pawnio.eu/.
english.PawnIoInstallFail=The PawnIO installer exited with code %1.%nMiniOSD will still install normally (FPS, GPU and RAM). If CPU temperature shows N/A, install PawnIO manually from https://pawnio.eu/.

polish.PawnIoGroup=Dodatkowe składniki:
polish.PawnIoTask=Zainstaluj dołączony sterownik PawnIO (do temperatur CPU, offline)
polish.PawnIoInstallStatus=Instalowanie dołączonego sterownika PawnIO (temperatury CPU)...
polish.PawnIoExtractFail=Nie udało się rozpakować dołączonego instalatora PawnIO.%n%nMiniOSD nadal będzie działać (FPS, GPU i RAM). PawnIO możesz zainstalować później z https://pawnio.eu/.
polish.PawnIoInstallFail=Instalator sterownika PawnIO zakończył się kodem %1.%nMiniOSD zainstaluje się normalnie (FPS, GPU i RAM). Jeśli temperatura CPU pokaże N/A, zainstaluj PawnIO ręcznie z https://pawnio.eu/.

spanish.PawnIoGroup=Componentes adicionales:
spanish.PawnIoTask=Instalar el controlador PawnIO incluido (para temperaturas de CPU, sin conexión)
spanish.PawnIoInstallStatus=Instalando el controlador PawnIO incluido (temperaturas de CPU)...
spanish.PawnIoExtractFail=No se pudo extraer el instalador de PawnIO incluido.%n%nMiniOSD seguirá funcionando (FPS, GPU y RAM). Puedes instalar PawnIO después desde https://pawnio.eu/.
spanish.PawnIoInstallFail=El instalador de PawnIO terminó con el código %1.%nMiniOSD se instalará normalmente (FPS, GPU y RAM). Si la temperatura de CPU muestra N/A, instálalo desde https://pawnio.eu/.

italian.PawnIoGroup=Componenti aggiuntivi:
italian.PawnIoTask=Installa il driver PawnIO incluso (per le temperature CPU, offline)
italian.PawnIoInstallStatus=Installazione del driver PawnIO incluso (temperature CPU)...
italian.PawnIoExtractFail=Impossibile estrarre il programma di installazione PawnIO incluso.%n%nMiniOSD funzionerà comunque (FPS, GPU e RAM). Puoi installare PawnIO in seguito da https://pawnio.eu/.
italian.PawnIoInstallFail=Il programma di installazione PawnIO è terminato con codice %1.%nMiniOSD verrà installato normalmente (FPS, GPU e RAM). Se la temperatura CPU mostra N/A, installalo da https://pawnio.eu/.

german.PawnIoGroup=Zusätzliche Komponenten:
german.PawnIoTask=Enthaltenen PawnIO-Treiber installieren (für CPU-Temperaturen, offline)
german.PawnIoInstallStatus=Enthaltener PawnIO-Treiber wird installiert (CPU-Temperaturen)...
german.PawnIoExtractFail=Der enthaltene PawnIO-Installer konnte nicht entpackt werden.%n%nMiniOSD funktioniert weiterhin (FPS, GPU und RAM). PawnIO kann später unter https://pawnio.eu/ geladen werden.
german.PawnIoInstallFail=Der PawnIO-Installer wurde mit Code %1 beendet.%nMiniOSD wird normal installiert (FPS, GPU und RAM). Falls die CPU-Temperatur N/A zeigt, installiere PawnIO manuell von https://pawnio.eu/.

french.PawnIoGroup=Composants supplémentaires :
french.PawnIoTask=Installer le pilote PawnIO inclus (pour les températures CPU, hors ligne)
french.PawnIoInstallStatus=Installation du pilote PawnIO inclus (températures CPU)...
french.PawnIoExtractFail=Impossible d'extraire l'installateur PawnIO inclus.%n%nMiniOSD fonctionnera tout de même (FPS, GPU et RAM). Vous pourrez installer PawnIO plus tard depuis https://pawnio.eu/.
french.PawnIoInstallFail=L'installateur PawnIO s'est terminé avec le code %1.%nMiniOSD s'installera normalement (FPS, GPU et RAM). Si la température CPU affiche N/A, installez PawnIO depuis https://pawnio.eu/.

japanese.PawnIoGroup=追加コンポーネント:
japanese.PawnIoTask=同梱の PawnIO ドライバーをインストールする (CPU 温度用・オフライン)
japanese.PawnIoInstallStatus=同梱の PawnIO ドライバーをインストール中 (CPU 温度)...
japanese.PawnIoExtractFail=同梱の PawnIO インストーラーを展開できませんでした。%n%nMiniOSD は通常通り動作します (FPS・GPU・RAM)。後で https://pawnio.eu/ からインストールできます。
japanese.PawnIoInstallFail=PawnIO インストーラーがコード %1 で終了しました。%nMiniOSD は通常通りインストールされます (FPS・GPU・RAM)。CPU 温度が N/A の場合は https://pawnio.eu/ から手動でインストールしてください。

czech.PawnIoGroup=Další součásti:
czech.PawnIoTask=Nainstalovat přibalený ovladač PawnIO (pro teploty CPU, offline)
czech.PawnIoInstallStatus=Instalace přibaleného ovladače PawnIO (teploty CPU)...
czech.PawnIoExtractFail=Nepodařilo se rozbalit přibalený instalátor PawnIO.%n%nMiniOSD bude i nadále fungovat (FPS, GPU a RAM). PawnIO můžete později stáhnout z https://pawnio.eu/.
czech.PawnIoInstallFail=Instalátor PawnIO skončil s kódem %1.%nMiniOSD se nainstaluje normálně (FPS, GPU a RAM). Pokud teplota CPU zobrazí N/A, nainstalujte jej ručně z https://pawnio.eu/.

slovak.PawnIoGroup=Ďalšie súčasti:
slovak.PawnIoTask=Nainštalovať pribalený ovládač PawnIO (pre teploty CPU, offline)
slovak.PawnIoInstallStatus=Inštalácia pribaleného ovládača PawnIO (teploty CPU)...
slovak.PawnIoExtractFail=Nepodarilo sa rozbaliť pribalený inštalátor PawnIO.%n%nMiniOSD bude naďalej fungovať (FPS, GPU a RAM). PawnIO môžete neskôr stiahnuť z https://pawnio.eu/.
slovak.PawnIoInstallFail=Inštalátor PawnIO skončil s kódom %1.%nMiniOSD sa nainštaluje normálne (FPS, GPU a RAM). Ak teplota CPU zobrazí N/A, nainštalujte ho ručne z https://pawnio.eu/.

hungarian.PawnIoGroup=További összetevők:
hungarian.PawnIoTask=A mellékelt PawnIO illesztő telepítése (CPU hőmérséklethez, offline)
hungarian.PawnIoInstallStatus=A mellékelt PawnIO illesztő telepítése (CPU hőmérséklet)...
hungarian.PawnIoExtractFail=Nem sikerült kicsomagolni a mellékelt PawnIO telepítőt.%n%nA MiniOSD ettől még működni fog (FPS, GPU és RAM). A PawnIO később a https://pawnio.eu/ oldalról tölthető le.
hungarian.PawnIoInstallFail=A PawnIO telepítő %1 kóddal lépett ki.%nA MiniOSD rendesen települ (FPS, GPU és RAM). Ha a CPU hőmérséklet N/A értéket mutat, telepítsd innen: https://pawnio.eu/.

finnish.PawnIoGroup=Lisäkomponentit:
finnish.PawnIoTask=Asenna mukana tuleva PawnIO-ajuri (CPU-lämpötiloille, offline)
finnish.PawnIoInstallStatus=Asennetaan mukana tulevaa PawnIO-ajuria (CPU-lämpötilat)...
finnish.PawnIoExtractFail=Mukana tulevaa PawnIO-asennusohjelmaa ei voitu purkaa.%n%nMiniOSD toimii silti (FPS, GPU ja RAM). Voit asentaa PawnIO:n myöhemmin osoitteesta https://pawnio.eu/.
finnish.PawnIoInstallFail=PawnIO-asennusohjelma päättyi koodiin %1.%nMiniOSD asennetaan normaalisti (FPS, GPU ja RAM). Jos CPU-lämpötila näyttää N/A, asenna PawnIO osoitteesta https://pawnio.eu/.

swedish.PawnIoGroup=Ytterligare komponenter:
swedish.PawnIoTask=Installera medföljande PawnIO-drivrutin (för CPU-temperaturer, offline)
swedish.PawnIoInstallStatus=Installerar medföljande PawnIO-drivrutin (CPU-temperaturer)...
swedish.PawnIoExtractFail=Det gick inte att packa upp det medföljande PawnIO-installationsprogrammet.%n%nMiniOSD fungerar ändå (FPS, GPU och RAM). Du kan installera PawnIO senare från https://pawnio.eu/.
swedish.PawnIoInstallFail=PawnIO-installationsprogrammet avslutades med kod %1.%nMiniOSD installeras normalt (FPS, GPU och RAM). Om CPU-temperaturen visar N/A, installera PawnIO från https://pawnio.eu/.

norwegian.PawnIoGroup=Ekstra komponenter:
norwegian.PawnIoTask=Installer medfølgende PawnIO-driver (for CPU-temperaturer, frakoblet)
norwegian.PawnIoInstallStatus=Installerer medfølgende PawnIO-driver (CPU-temperaturer)...
norwegian.PawnIoExtractFail=Kunne ikke pakke ut det medfølgende PawnIO-installasjonsprogrammet.%n%nMiniOSD vil fortsatt fungere (FPS, GPU og RAM). Du kan installere PawnIO senere fra https://pawnio.eu/.
norwegian.PawnIoInstallFail=PawnIO-installasjonsprogrammet avsluttet med kode %1.%nMiniOSD installeres normalt (FPS, GPU og RAM). Hvis CPU-temperaturen viser N/A, installer PawnIO fra https://pawnio.eu/.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "installpawnio"; Description: "{cm:PawnIoTask}"; GroupDescription: "{cm:PawnIoGroup}"; Check: not IsPawnIoInstalled

[Files]
Source: "..\dist\staging\MiniOSD.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\staging\PresentMon.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\staging\CZYTAJ_TO.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\staging\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\staging\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\licenses\GPL-2.0.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion
; Bundled offline driver installer — extracted to {tmp} only if PawnIO is not already installed.
Source: "deps\PawnIO_setup.exe"; DestDir: "{tmp}"; Flags: dontcopy

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent shellexec; Check: not NeedRestart

[UninstallRun]
Filename: "{sys}\schtasks.exe"; Parameters: "/delete /tn MiniOSD /f"; Flags: runhidden; RunOnceId: "DeleteMiniOSDTask"

[UninstallDelete]
Type: files; Name: "{app}\settings.json"
Type: files; Name: "{app}\settings.json.tmp"

[Code]
var
  PawnIoNeedsReboot: Boolean;

function IsPawnIoInstalled: Boolean;
begin
  Result :=
    RegKeyExists(HKLM, 'SYSTEM\CurrentControlSet\Services\PawnIO') or
    FileExists(ExpandConstant('{commonpf64}\PawnIO\PawnIOLib.dll'));
end;

function NeedRestart: Boolean;
begin
  Result := PawnIoNeedsReboot;
end;

procedure InitializeWizard;
begin
  PawnIoNeedsReboot := False;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  InstallerPath: string;
begin
  if (CurStep = ssPostInstall) and (not IsPawnIoInstalled) and WizardIsTaskSelected('installpawnio') then
  begin
    WizardForm.StatusLabel.Caption := CustomMessage('PawnIoInstallStatus');
    InstallerPath := ExpandConstant('{tmp}\PawnIO_setup.exe');
    try
      ExtractTemporaryFile('PawnIO_setup.exe');
    except
      SuppressibleMsgBox(CustomMessage('PawnIoExtractFail'), mbInformation, MB_OK, IDOK);
      Exit;
    end;

    try
      if not FileExists(InstallerPath) then
      begin
        SuppressibleMsgBox(CustomMessage('PawnIoExtractFail'), mbInformation, MB_OK, IDOK);
        Exit;
      end;

      if Exec(InstallerPath, '-install -silent', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
      begin
        if ResultCode = 3010 then
        begin
          PawnIoNeedsReboot := True;
        end
        else if ResultCode <> 0 then
        begin
          SuppressibleMsgBox(FmtMessage(CustomMessage('PawnIoInstallFail'), [IntToStr(ResultCode)]), mbInformation, MB_OK, IDOK);
        end;
      end
      else
      begin
        SuppressibleMsgBox(FmtMessage(CustomMessage('PawnIoInstallFail'), [IntToStr(ResultCode)]), mbInformation, MB_OK, IDOK);
      end;
    finally
      if FileExists(InstallerPath) then
        DeleteFile(InstallerPath);
    end;
  end;
end;
