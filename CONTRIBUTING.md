# Contributing to MiniOSD

Thank you for helping make PC performance monitoring simpler for gamers!

## Prerequisites
- Windows 10 or Windows 11 (64-bit)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Building Locally
```powershell
dotnet restore
dotnet restore -r win-x64
dotnet build --no-restore -c Debug
dotnet build --no-restore -c Release
```

To fetch verified external binaries (`PresentMon.exe` v2.6.1 and `PawnIO_setup.exe` v2.2.0):
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\Get-Dependencies.ps1
```

To build the full offline installer, portable ZIP, and checksums in `dist\`:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\build_release.ps1
```

## Project Conventions
- **Never commit personal files or large binaries**: `settings.json`, `publish/`, `dist/`, and `Installer/deps/` are ignored via `.gitignore`.
- **UI & UX invariants**: Keep the overlay compact and transparent-first (`OverlayBackgroundOpacity = 0.0`), keep `Padding` and `BorderThickness` constant when toggling opacity/border/move mode, and use the custom WPF `ColorPickerWindow`.
- **Localization**: All UI text is defined as `required` properties in `Models/LocalizationStrings.cs` so the compiler enforces completeness across all **17 languages** (`en`, `pl`, `es`, `it`, `de`, `fr`, `ja`, `zh-Hans`, `cs`, `sk`, `hu`, `lv`, `lt`, `et`, `fi`, `sv`, `nb`). Avoid hardcoded user-facing strings in `Views/` or `Services/`.
- **Zero warnings**: Verify both `Debug` and `Release` builds succeed with zero errors and zero warnings before opening a pull request.

## Pull Requests
1. Fork the repository and create a branch for your change.
2. Keep pull requests focused and concise.
3. Describe what you changed, how you tested it, and note any hardware-specific behavior (NVIDIA / AMD / Intel GPU, Intel / AMD CPU, multi-monitor DPI).
