namespace MiniOSD.Services;

internal sealed class SetupStrings
{
    public required string WindowTitle { get; init; }
    public required string HeaderTitle { get; init; }
    public required string HeaderVersionFormat { get; init; }
    public required string IntroTagline { get; init; }

    public required string SectionComponents { get; init; }
    public required string CompApp { get; init; }
    public required string CompAppSub { get; init; }
    public required string CompVc { get; init; }
    public required string CompVcSub { get; init; }
    public required string CompPresentMon { get; init; }
    public required string CompPresentMonSub { get; init; }
    public required string CompPawnIo { get; init; }
    public required string CompPawnIoSubMissing { get; init; }
    public required string CompPawnIoSubInstalled { get; init; }
    public required string BadgeIncluded { get; init; }
    public required string BadgeNotNeeded { get; init; }
    public required string BadgeInstalled { get; init; }
    public required string BadgeWillInstall { get; init; }

    public required string SectionOptions { get; init; }
    public required string OptDesktopShortcut { get; init; }
    public required string OptStartMenuShortcut { get; init; }
    public required string OptAutostart { get; init; }
    public required string InstallFolderLabel { get; init; }
    public required string ButtonBrowse { get; init; }
    public required string ButtonCancel { get; init; }
    public required string ButtonInstall { get; init; }

    public required string InstallingTitle { get; init; }
    public required string InstallingSubtitle { get; init; }
    public required string StepClosingOld { get; init; }
    public required string StepCopyingApp { get; init; }
    public required string StepExtractingFiles { get; init; }
    public required string StepInstallingPawnIo { get; init; }
    public required string StepPawnIoSkipped { get; init; }
    public required string StepShortcuts { get; init; }
    public required string StepRegistering { get; init; }
    public required string StepAutostart { get; init; }

    public required string DoneTitle { get; init; }
    public required string DoneSubtitle { get; init; }
    public required string DoneRebootNotice { get; init; }
    public required string DonePawnIoWarnFormat { get; init; }
    public required string DoneLaunchToggle { get; init; }
    public required string ButtonFinish { get; init; }
    public required string ButtonLaunchNow { get; init; }
    public required string ButtonRestartLater { get; init; }
    public required string ErrorTitle { get; init; }
    public required string ErrorInstallFailedFormat { get; init; }
    public required string ErrorInvalidFolder { get; init; }
    public required string ErrorMissingPayload { get; init; }
    public required string ButtonBack { get; init; }

    public required string UninstallTitle { get; init; }
    public required string UninstallHeading { get; init; }
    public required string UninstallBody { get; init; }
    public required string UninstallRemoveSettings { get; init; }
    public required string UninstallPawnIoNote { get; init; }
    public required string ButtonUninstall { get; init; }
    public required string ButtonClose { get; init; }
    public required string UninstallDoneTitle { get; init; }
    public required string UninstallDoneBody { get; init; }
    public required string UninstallBusyProgress { get; init; }

    public static SetupStrings Current =>
        LocalizationService.Current.Code.Equals("pl", StringComparison.OrdinalIgnoreCase)
            ? Polish
            : English;

    private static readonly SetupStrings Polish = new()
    {
        WindowTitle = "Instalator MiniOSD",
        HeaderTitle = "Instalator MiniOSD",
        HeaderVersionFormat = "Wersja {0} • Instalacja offline (64-bit)",
        IntroTagline = "Prosta, przezroczysta nakładka FPS i temperatur dla graczy — bez MSI Afterburner i RTSS.",

        SectionComponents = "SKŁADNIKI WYMAGANE DO DZIAŁANIA",
        CompApp = "MiniOSD + .NET 10 Desktop Runtime",
        CompAppSub = "Wszystko wbudowane — działa na świeżym Windows",
        CompVc = "Visual C++ Redistributable",
        CompVcSub = "Niewymagane — brak zewnętrznych bibliotek",
        CompPresentMon = "Intel PresentMon 2.6.1 (FPS)",
        CompPresentMonSub = "Oficjalny plik Intel, bez wstrzykiwania DLL",
        CompPawnIo = "PawnIO 2.2.0 (temperatury CPU)",
        CompPawnIoSubMissing = "Brak w systemie — zostanie zainstalowany automatycznie",
        CompPawnIoSubInstalled = "Wykryto w systemie — zostanie pominięty",
        BadgeIncluded = "Wbudowane",
        BadgeNotNeeded = "Nie wymagane",
        BadgeInstalled = "Gotowe",
        BadgeWillInstall = "Auto-instalacja",

        SectionOptions = "OPCJE INSTALACJI",
        OptDesktopShortcut = "Utwórz skrót na pulpicie",
        OptStartMenuShortcut = "Dodaj do menu Start",
        OptAutostart = "Uruchamiaj razem z Windows",
        InstallFolderLabel = "Folder instalacji",
        ButtonBrowse = "Zmień...",
        ButtonCancel = "Anuluj",
        ButtonInstall = "Zainstaluj MiniOSD",

        InstallingTitle = "Instalowanie MiniOSD...",
        InstallingSubtitle = "Proszę chwilę poczekać — konfiguruję wszystkie składniki.",
        StepClosingOld = "Zamykanie poprzedniej instancji MiniOSD...",
        StepCopyingApp = "Kopiowanie aplikacji MiniOSD...",
        StepExtractingFiles = "Wypakowywanie Intel PresentMon i licencji...",
        StepInstallingPawnIo = "Instalowanie sterownika PawnIO (temperatury CPU)...",
        StepPawnIoSkipped = "Sterownik PawnIO jest już zainstalowany.",
        StepShortcuts = "Tworzenie skrótów...",
        StepRegistering = "Rejestrowanie w systemie Windows...",
        StepAutostart = "Konfigurowanie autostartu...",

        DoneTitle = "MiniOSD został zainstalowany!",
        DoneSubtitle = "Wszystkie składniki są gotowe — możesz od razu zacząć korzystać z nakładki.",
        DoneRebootNotice = "Sterownik PawnIO prosi o ponowne uruchomienie komputera, aby temperatura CPU zaczęła się odczytywać poprawnie.",
        DonePawnIoWarnFormat = "Uwaga: instalator PawnIO zwrócił kod {0}. FPS, GPU i RAM działają — jeśli temperatura CPU pokaże N/A, zainstaluj PawnIO z https://pawnio.eu/.",
        DoneLaunchToggle = "Uruchom MiniOSD po zamknięciu instalatora",
        ButtonFinish = "Zakończ",
        ButtonLaunchNow = "Uruchom MiniOSD",
        ButtonRestartLater = "Uruchomię później",
        ErrorTitle = "Błąd instalacji",
        ErrorInstallFailedFormat = "Nie udało się zakończyć instalacji:\n{0}",
        ErrorInvalidFolder = "Wybierz prawidłowy folder docelowy (np. C:\\Program Files\\MiniOSD).",
        ErrorMissingPayload = "Brakuje wbudowanego pliku instalacyjnego: {0}",
        ButtonBack = "Wstecz",

        UninstallTitle = "Odinstalowywanie MiniOSD",
        UninstallHeading = "Odinstalować MiniOSD?",
        UninstallBody = "Aplikacja, skróty, zadanie autostartu oraz wpis w systemie Windows zostaną usunięte.",
        UninstallRemoveSettings = "Usuń także zapisane ustawienia (settings.json)",
        UninstallPawnIoNote = "Sterownik PawnIO pozostanie w systemie (jest współdzielony z innymi programami — można go usunąć w Ustawienia → Aplikacje).",
        ButtonUninstall = "Odinstaluj",
        ButtonClose = "Zamknij",
        UninstallDoneTitle = "MiniOSD został usunięty",
        UninstallDoneBody = "Aplikacja została pomyślnie odinstalowana. Okno możesz już zamknąć.",
        UninstallBusyProgress = "Usuwanie plików i wpisów systemowych..."
    };

    private static readonly SetupStrings English = new()
    {
        WindowTitle = "MiniOSD Setup",
        HeaderTitle = "MiniOSD Setup",
        HeaderVersionFormat = "Version {0} • Offline installer (64-bit)",
        IntroTagline = "Simple, transparent FPS & temperature overlay for gamers — no MSI Afterburner or RTSS required.",

        SectionComponents = "REQUIRED COMPONENTS",
        CompApp = "MiniOSD + .NET 10 Desktop Runtime",
        CompAppSub = "Fully bundled — runs on a brand-new Windows PC",
        CompVc = "Visual C++ Redistributable",
        CompVcSub = "Not required — zero external runtimes needed",
        CompPresentMon = "Intel PresentMon 2.6.1 (FPS)",
        CompPresentMonSub = "Official Intel binary, zero DLL injection",
        CompPawnIo = "PawnIO 2.2.0 (CPU temperatures)",
        CompPawnIoSubMissing = "Missing on this PC — will be installed automatically",
        CompPawnIoSubInstalled = "Already installed — will be skipped",
        BadgeIncluded = "Bundled",
        BadgeNotNeeded = "Not needed",
        BadgeInstalled = "Ready",
        BadgeWillInstall = "Auto-install",

        SectionOptions = "INSTALL OPTIONS",
        OptDesktopShortcut = "Create Desktop shortcut",
        OptStartMenuShortcut = "Add to Start Menu",
        OptAutostart = "Run at Windows startup",
        InstallFolderLabel = "Install folder",
        ButtonBrowse = "Browse...",
        ButtonCancel = "Cancel",
        ButtonInstall = "Install MiniOSD",

        InstallingTitle = "Installing MiniOSD...",
        InstallingSubtitle = "Please wait while all components are set up.",
        StepClosingOld = "Closing previous MiniOSD instance...",
        StepCopyingApp = "Copying MiniOSD application...",
        StepExtractingFiles = "Extracting Intel PresentMon and licenses...",
        StepInstallingPawnIo = "Installing PawnIO driver (CPU temperatures)...",
        StepPawnIoSkipped = "PawnIO driver is already installed.",
        StepShortcuts = "Creating shortcuts...",
        StepRegistering = "Registering with Windows...",
        StepAutostart = "Configuring startup task...",

        DoneTitle = "MiniOSD is installed!",
        DoneSubtitle = "All required components are ready — enjoy your lightweight overlay.",
        DoneRebootNotice = "PawnIO requested a computer restart so CPU temperatures activate cleanly.",
        DonePawnIoWarnFormat = "Note: PawnIO setup exited with code {0}. FPS, GPU and RAM work — if CPU temp shows N/A, install PawnIO from https://pawnio.eu/.",
        DoneLaunchToggle = "Launch MiniOSD when closing setup",
        ButtonFinish = "Finish",
        ButtonLaunchNow = "Launch MiniOSD",
        ButtonRestartLater = "Restart later",
        ErrorTitle = "Installation error",
        ErrorInstallFailedFormat = "Could not finish installation:\n{0}",
        ErrorInvalidFolder = "Please select a valid target folder (e.g. C:\\Program Files\\MiniOSD).",
        ErrorMissingPayload = "Embedded installer payload is missing: {0}",
        ButtonBack = "Back",

        UninstallTitle = "Uninstall MiniOSD",
        UninstallHeading = "Uninstall MiniOSD?",
        UninstallBody = "The application, shortcuts, startup task, and Windows registry entry will be removed.",
        UninstallRemoveSettings = "Also remove saved settings (settings.json)",
        UninstallPawnIoNote = "The PawnIO driver will remain installed (it may be shared by other tools — remove it in Windows Settings → Apps if desired).",
        ButtonUninstall = "Uninstall",
        ButtonClose = "Close",
        UninstallDoneTitle = "MiniOSD has been removed",
        UninstallDoneBody = "The application was cleanly uninstalled. You can close this window.",
        UninstallBusyProgress = "Removing files and system entries..."
    };
}
