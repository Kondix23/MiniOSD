<div align="center">

# MiniOSD

**Just install and play — a lightweight, transparent FPS & temperature overlay for Windows 10/11.**

*No MSI Afterburner. No RivaTuner (RTSS). No complex setup. Drag it anywhere on screen — not just four corners.*

[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=flat-square&logo=windows)](#requirements)
[![.NET](https://img.shields.io/badge/.NET-10%20(self--contained)-512BD4?style=flat-square&logo=dotnet)](#all-in-one-offline-installer)
[![Theme](https://img.shields.io/badge/Theme-Light%20%2F%20Dark%20%2F%20System-10B99D?style=flat-square)](#features)
[![Languages](https://img.shields.io/badge/Languages-17-22C55E?style=flat-square)](#features)
[![License](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](LICENSE)

**English** | **[Polski (README.pl.md)](README.pl.md)**

</div>

---

## Screenshots

<p align="center">
  <img src="docs/overlay-preview.png" alt="MiniOSD transparent and translucent overlay preview" width="720" />
</p>

<table>
  <tr>
    <td align="center"><strong>Dark Theme (follows Windows)</strong></td>
    <td align="center"><strong>Light Theme (Sun / Moon toggle)</strong></td>
  </tr>
  <tr>
    <td><img src="docs/settings-dark.png" alt="MiniOSD Settings window in Dark theme" width="460" /></td>
    <td><img src="docs/settings-light.png" alt="MiniOSD Settings window in Light theme" width="460" /></td>
  </tr>
</table>

<p align="center">
  <strong>Custom-Branded Offline Installer</strong><br />
  <img src="docs/installer-dark.png" alt="MiniOSD custom offline installer" width="520" />
</p>

---

## Why MiniOSD?

Every gamer knows the struggle of helping friends set up MSI Afterburner + RivaTuner Statistics Server just to see FPS and CPU/GPU temperatures — digging through dozens of checkboxes, fighting hidden OSD toggles, and getting stuck with **only four screen corners**.

**MiniOSD** solves that in one click:
1. Run `MiniOSD-Setup-1.3.0.exe`.
2. Everything you need is **already inside the custom MiniOSD installer** (works even completely offline on a brand-new PC).
3. Click **Unlock position**, drag the overlay **anywhere** on your monitor, and play!

| | MiniOSD | MSI Afterburner + RTSS |
| :--- | :--- | :--- |
| Separate tools to install & link | **None (1 installer)** | 2 separate apps + manual setup |
| Screen positioning | **Anywhere (free drag-and-drop)** | Mainly corners / manual pixel offsets |
| Default look | **Transparent-first with subtle shadow** | Needs manual layout tweaking |
| Color customization | **Built-in modern color picker per metric** | Nested settings menus |
| Languages | **17 languages, live switching** | Partial |
| DLL injection into games | **No (Intel PresentMon ETW)** | Yes (RTSS hooks rendering) |

---

## Features

- **Custom-branded offline installer**: Built specifically for MiniOSD in the same iOS-inspired Light/Dark UI — no generic Windows wizard. Bundles self-contained `.NET 10`, Intel `PresentMon.exe` v2.6.1, and `PawnIO_setup.exe` v2.2.0 (for CPU temperatures on Windows 10/11). No extra downloads and no VC++ Redistributable required.
- **Transparent-first, click-through overlay**: Always on top, hidden from Alt+Tab and taskbar (`WS_EX_TOOLWINDOW`), completely click-through (`WS_EX_TRANSPARENT`) so it never blocks mouse clicks in games.
- **Put it anywhere on screen**: Unlock move mode from Settings or the system tray, drag anywhere (even multi-monitor / high-DPI), and lock with right-click, `Esc`, or `Enter`.
- **7 independently toggled & drag-reorderable metrics**:
  - **FPS** via **Intel PresentMon v2.6.1** (ETW capture, zero DLL injection)
  - **GPU Usage (%)**
  - **GPU Temperature (°C)**
  - **GPU Hotspot (°C)**
  - **CPU Usage (%)**
  - **CPU Temperature (°C)** (via `LibreHardwareMonitorLib` + `PawnIO`)
  - **RAM Usage** (`Used GB`, `%`, `Used GB + %`, `Used / Total`, `Full`)
- **Modern two-column Settings UI with Light / Dark / System theme**: Clean iOS-inspired grouped controls that automatically match your Windows app theme, with a compact Sun/Moon toggle in the header and a custom WPF color picker (SV square, Hue bar, presets, HEX input, live preview) for every metric and the overlay background.
- **Customizable appearance & polling**: Font size (`9–26 pt`), background opacity (`0%–100%`, default `0%`), optional border, drop shadow, and refresh interval (`100 ms – 2000 ms`).
- **17 languages (live switching + auto-detect)**: English, Polski, Español, Italiano, Deutsch, Français, 日本語, 简体中文, Čeština, Slovenčina, Magyar, Latviešu, Lietuvių, Eesti, Suomi, Svenska, Norsk (Bokmål).
- **Tray icon & Windows autostart**: Starts minimized with `--minimized` and registers a Task Scheduler logon entry with highest privileges (`schtasks /rl highest`).
- **Portable settings**: Saves configuration to `settings.json` right beside `MiniOSD.exe`.

---

## All-in-One Offline Installer

Download the latest release from **Releases** on the right side of this GitHub repository:

- **`MiniOSD-Setup-1.3.0.exe`** *(Recommended — custom offline installer for a brand-new PC)*
  - Includes **`.NET 10 Desktop Runtime`** (embedded inside the executable — no separate install)
  - Includes **Intel `PresentMon.exe` v2.6.1** (Intel-signed, OS DLLs only — no VC++ Redistributable needed)
  - Includes **`PawnIO_setup.exe` v2.2.0** (namazso-signed, installed silently if missing so CPU temperatures work on Windows 10 1903+ / 11; may ask for a reboot when PawnIO returns exit code `3010`)
  - Installer UI supports English and Polish (auto-detected); the MiniOSD app itself supports all **17 languages**.
- **`MiniOSD-1.3.0-win-x64.zip`** *(Friend-friendly ZIP containing `MiniOSD-Setup-1.3.0.exe` + `START.txt` quick-start guide)*
- **`MiniOSD-1.3.0-win-x64-portable.zip`** *(No installer, extract anywhere)*
  - Contains `MiniOSD.exe`, `PresentMon.exe`, docs, and license notices.
  - Does **not** bundle `PawnIO_setup.exe` — if CPU temperature shows `N/A`, click **Get PawnIO** in Settings or install it from [pawnio.eu](https://pawnio.eu/).
- **`SHA256SUMS-1.3.0.txt`** — Checksums to verify integrity.

> **Uninstall note:** Uninstalling MiniOSD removes the app and its Windows Task Scheduler autostart entry, but leaves **PawnIO** installed because it is a shared driver used by other hardware tools (FanControl, LibreHardwareMonitor, etc.). You can uninstall PawnIO anytime from **Windows Settings → Apps → Installed apps**.

---

## Requirements

- **OS:** Windows 10 (64-bit, 1903+ recommended for PawnIO) or Windows 11 (64-bit); ARM64 emulation is untested
- **Privileges:** Administrator (`requireAdministrator` — needed for CPU/GPU Hotspot sensors and Intel PresentMon ETW FPS capture)
- **Other runtimes:** None required when using `MiniOSD-Setup-1.3.0.exe`

---

## Windows SmartScreen Notice

MiniOSD is free, open-source software without a paid code-signing certificate. On first run, Windows SmartScreen may show *"Windows protected your PC"*.

If you downloaded it from the official GitHub Releases page (and verified `SHA256SUMS-1.3.0.txt`), click **More info → Run anyway**.

---

## Building From Source

Prerequisites: **Windows 10/11** and **[.NET 10 SDK](https://dotnet.microsoft.com/download)** (no Inno Setup required — the custom installer is built directly from `MiniOSD.csproj`).

```powershell
# 1. Restore and build (Debug & Release)
dotnet restore
dotnet restore -r win-x64
dotnet build --no-restore -c Debug
dotnet build --no-restore -c Release

# 2. Download & verify signed PresentMon 2.6.1 and PawnIO 2.2.0 (SHA-256 + Authenticode)
powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\Get-Dependencies.ps1

# 3. Build offline installer, portable ZIP, and SHA256SUMS in dist\
powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\build_release.ps1
```

Framework-dependent local publish:
```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

---

## Privacy, Safety & Licensing

- **No telemetry**, no accounts, no background updater.
- **No DLL injection** into games.
- **Open Source**: MiniOSD is licensed under the **[MIT License](LICENSE)**.
- Third-party components (Intel PresentMon, LibreHardwareMonitorLib, HidSharp, .NET 10, PawnIO) are documented in **[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)** with full texts in [`licenses/`](licenses/).
  - Note: `PawnIO_setup.exe` (GPL-2.0) is bundled in `MiniOSD-Setup-1.3.0.exe` solely as an unmodified, separate, signed installer executable (aggregation, not linked into `MiniOSD.exe`).

See also: [CHANGELOG.md](CHANGELOG.md) · [CONTRIBUTING.md](CONTRIBUTING.md) · [SECURITY.md](SECURITY.md) · [Polish README](README.pl.md)
