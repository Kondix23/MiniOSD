# Changelog

All notable changes to MiniOSD are documented in this file.

## [1.3.0] - 2026-12-23

### Added
- **Custom-branded MiniOSD offline installer & uninstaller (`SetupWindow` / `UninstallWindow`)**: Replaces the generic Inno Setup wizard with an original iOS-inspired WPF installer matching MiniOSD's Light/Dark/System theme. Shows live component status (`MiniOSD + .NET 10` bundled, `VC++` not needed, `Intel PresentMon 2.6.1` bundled, `PawnIO 2.2.0` auto-install or ready), desktop/Start Menu/autostart toggles, custom install folder picker, step-by-step progress checklist, and reboot notice (`3010`).
- **Friend-friendly release ZIP (`MiniOSD-1.3.0-win-x64.zip`)**: Bundles only `MiniOSD-Setup-1.3.0.exe` and `START.txt` quick-start instructions.
- **Light / Dark / System theme support**: Settings window (including Windows 11 DWM title bar), `ColorPickerWindow`, and System Tray context menu now follow the Windows app theme (`AppsUseLightTheme`) by default and update live when Windows switches themes.
- **Compact Sun / Moon segmented toggle** in the top-right header right next to the refresh interval badge (click Sun for Light, Moon for Dark, right-click the capsule to return to Windows System).
- Localized theme labels and tooltips across all 17 supported languages.

### Changed
- Single-binary offline installer builds directly from `MiniOSD.csproj` using `-p:EmbedInstallerPayload=true -p:EnableCompressionInSingleFile=true` (zero duplicated `.NET 10` runtime); updated `Installer/build_release.ps1` and `.github/workflows/build.yml` to drop the Inno Setup requirement.
- Converted UI theme brushes across `App.xaml`, `SettingsWindow.xaml`, and `ColorPickerWindow.xaml` to `DynamicResource` for instant flicker-free theme switching.
- Bumped version to `1.3.0` across `MiniOSD.csproj`, `Installer/MiniOSD.iss`, `Installer/build_release.ps1`, `Installer/CZYTAJ_TO.txt`, `Installer/START.txt`, and documentation (`AppVersion` in `InstallerService` now reads the assembly version dynamically).

## [1.2.0] - 2026-12-23

### Added
- **Offline all-in-one installer (`MiniOSD-Setup-1.2.0.exe`)**: Bundles `PawnIO_setup.exe` v2.2.0 directly inside the setup executable alongside self-contained `.NET 10` `MiniOSD.exe` and Intel `PresentMon.exe` v2.6.1. Works completely offline on a brand-new Windows 10/11 (64-bit) PC with zero extra downloads and zero VC++ Redistributable required.
- **Reproducible dependency verification script (`Installer/Get-Dependencies.ps1`)**: Fetches `PresentMon-2.6.1-x64.exe` and `PawnIO_setup.exe` v2.2.0 from official GitHub releases and verifies both SHA-256 checksums and Authenticode signatures (never overwrites a mismatched file).
- **Release checksums**: `build_release.ps1` now emits `dist/SHA256SUMS-1.2.0.txt` and asserts that personal `settings.json` and `PawnIO_setup.exe` are excluded from the portable ZIP.
- **Full open-source compliance & GitHub prep**: Added `THIRD-PARTY-NOTICES.md`, `licenses/` (`MPL-2.0`, `GPL-2.0`, `Apache-2.0`, `MIT`), `.gitignore`, `.gitattributes`, `CHANGELOG.md`, `CONTRIBUTING.md`, `SECURITY.md`, English & Polish READMEs, GitHub issue templates, GitHub Actions CI/release workflow, and a beginner-friendly Polish publication guide (`GITHUB_GUIDE_PL.md`).
- **Installer hardening**: Added `MinVersion=10.0`, `{sys}\schtasks.exe` during uninstall, `Check: not NeedRestart` on post-install launch, explicit `ExtractTemporaryFile` error handling, localized messages across all 13 built-in Inno Setup languages (fixed Slovak phrasing), installer-only packaging for `GPL-2.0.txt`, and UTF-8 BOM encoding for `MiniOSD.iss` and `CZYTAJ_TO.txt`.
- **Reliability & upgrade fixes**: Handled Windows Restart Manager `WM_QUERYENDSESSION`/`WM_ENDSESSION` (`ENDSESSION_CLOSEAPP`) on both overlay and settings windows so upgrades close MiniOSD cleanly even when minimized to tray; isolated per-device `hardware.Update()` exceptions, enforced `float.IsFinite`, matched physical RAM via `/ram`, and added `CPU Core #*` average temperature fallback in `HardwareMonitorService`; switched `StartupTaskService` to full `schtasks.exe` path, `/IT`, and asynchronous stdout/stderr reads with timeouts; trimmed UTF-8 BOM from PresentMon CSV headers.
- **iOS-inspired light two-column Settings UI & mint pulse icon**: First packaged release containing the refreshed light Settings layout, refined custom `ColorPickerWindow`, and 8-frame mint pulse `Assets/MiniOSD.ico` (including `20x20`).

### Changed
- Bumped version to `1.2.0` across `MiniOSD.csproj`, `Installer/MiniOSD.iss`, `Installer/build_release.ps1`, and `Installer/CZYTAJ_TO.txt`.
- Updated `MiniOSD.csproj` description and added `<DefaultItemExcludes>` for non-source directories (`publish`, `dist`, `Installer`, `licenses`, `.github`, `tests`).
- Updated `Installer/MiniOSD.iss` to stop downloading `PawnIO_setup.exe` at install time and instead extract the verified bundled installer offline.

## [1.1.0] - 2026-12-23
- Multilingual Inno Setup 6 installer with 13 built-in `.isl` languages and automatic PawnIO download/install (with exit code `3010` reboot handling).
- Expanded app localization to 17 languages with live switching.
- Added `PawnIO` detection and `Get PawnIO` button when CPU temperature is unavailable.

## [1.0.0] - 2026-12-23
- Initial release with transparent-first click-through overlay, drag-and-drop placement anywhere on screen, Intel PresentMon v2.6.1 FPS tracking, LibreHardwareMonitorLib 0.9.6 sensors (GPU, GPU Temp, GPU Hotspot, CPU, CPU Temp, RAM), custom WPF color picker, system tray icon, and Task Scheduler autostart.
