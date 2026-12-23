# Security Policy

## Why MiniOSD Requests Administrator Rights
MiniOSD runs with `requireAdministrator` (`app.manifest`) for two specific reasons:
1. Reading CPU temperatures and GPU Hotspot sensors via `LibreHardwareMonitorLib` / `PawnIO` (on Windows 10/11).
2. Capturing FPS metrics via Intel `PresentMon.exe` using Windows Event Tracing (ETW).

MiniOSD does **not** inject DLLs into games, does **not** hook DirectX/Vulkan/OpenGL rendering pipelines, and sends **no telemetry** or analytics over the network.

## External Signed Binaries & Integrity
Official releases verify SHA-256 hashes and Authenticode signatures before packaging:
- **`PresentMon.exe` (v2.6.1)** — signed by `Intel Corporation` (`SHA-256: 809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A`).
- **`PawnIO_setup.exe` (v2.2.0, installer only)** — signed by `namazso.eu` (`SHA-256: 1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`).

Check `SHA256SUMS-<version>.txt` attached to each GitHub Release to verify your download:
```powershell
Get-FileHash .\MiniOSD-Setup-1.3.0.exe -Algorithm SHA256
```

## Windows SmartScreen Warnings
Because MiniOSD is a free, open-source project without a paid code-signing certificate, Windows SmartScreen may display *"Windows protected your PC"* on first run. Always download MiniOSD only from the official GitHub Releases page and verify the checksum above before running.

## Reporting a Vulnerability
Please do **not** open a public GitHub issue for security vulnerabilities.
Use GitHub's **Security -> Report a vulnerability** (Private Vulnerability Reporting) feature on the repository once enabled by the maintainer.
