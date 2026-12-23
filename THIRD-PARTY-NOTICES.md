# Third-Party Notices

MiniOSD incorporates or distributes the following third-party open-source components. Full license texts are located in the [`licenses/`](licenses/) directory.

## Bundled in Application (`MiniOSD.exe` and `PresentMon.exe`)

| Component | Version | License | Source / Project |
| :--- | :--- | :--- | :--- |
| **MiniOSD** | 1.3.0 | MIT | [LICENSE](LICENSE) (packaged as `licenses/MiniOSD-LICENSE.txt`) |
| **Intel PresentMon** (`PresentMon.exe`) | 2.6.1 | MIT | <https://github.com/GameTechDev/PresentMon> (`licenses/PresentMon-MIT.txt`) |
| **LibreHardwareMonitorLib** | 0.9.6 | MPL-2.0 | <https://github.com/LibreHardwareMonitor/LibreHardwareMonitor> (`licenses/MPL-2.0.txt`) |
| **BlackSharp.Core** | 1.0.7 | MPL-2.0 | <https://github.com/Blacktempel/BlackSharp> (`licenses/MPL-2.0.txt`) |
| **DiskInfoToolkit** | 1.1.2 | MPL-2.0 | <https://github.com/Blacktempel/DiskInfoToolkit> (`licenses/MPL-2.0.txt`) |
| **RAMSPDToolkit-NDD** | 1.4.2 | MPL-2.0 | <https://github.com/Blacktempel/RAMSPDToolkit> (`licenses/MPL-2.0.txt`) |
| **HidSharp** | 2.6.4 | Apache-2.0 | <https://software.seekye.com/hidsharp> (`licenses/HidSharp-Apache-2.0.txt`) |
| **Microsoft .NET 10 Runtime** (self-contained) | 10.0.x | MIT | <https://github.com/dotnet/runtime> (`licenses/DotNet-MIT.txt`) |
| **System.IO.FileSystem.AccessControl** | 5.0.0 | MIT | <https://github.com/dotnet/runtime> (`licenses/DotNet-MIT.txt`) |
| **System.IO.Ports** | 10.0.3 | MIT | <https://github.com/dotnet/dotnet> (`licenses/DotNet-MIT.txt`) |
| **System.Management** | 10.0.2 | MIT | <https://github.com/dotnet/dotnet> (`licenses/DotNet-MIT.txt`) |
| **Mono.Posix.NETStandard** (transitive NuGet dependency) | 1.0.0 | MIT | <https://github.com/mono/mono> (`licenses/DotNet-MIT.txt`) |

### MPL-2.0 Notice
The MPL-2.0 licensed NuGet packages listed above are used **unmodified** directly from NuGet.org. Their source code is available at their respective upstream repositories linked in the table above.

### Intel PresentMon Integrity
`PresentMon.exe` is distributed unmodified as released by Intel Corporation:
- File: `PresentMon-2.6.1-x64.exe` (renamed to `PresentMon.exe`)
- SHA-256: `809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A`
- Authenticode Signer: `CN=Intel Corporation`

---

## Bundled in Offline Installer Only (`MiniOSD-Setup-1.3.0.exe`)

| Component | Version | License | Source / Project |
| :--- | :--- | :--- | :--- |
| **PawnIO Setup** (`PawnIO_setup.exe`) | 2.2.0 | GPL-2.0 (with linking/module exception) | <https://github.com/namazso/PawnIO>, <https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0>, <https://pawnio.eu/> (`licenses/GPL-2.0.txt`, installer only) |

### Aggregation Notice (GPL-2.0)
`PawnIO_setup.exe` is embedded inside the custom MiniOSD offline installer (`MiniOSD-Setup-1.3.0.exe`) strictly as an **unmodified, separate, signed installer executable** extracted to `%TEMP%` and executed only to install the PawnIO system driver when not already present. It is **not** linked into MiniOSD application code, and neither `PawnIO_setup.exe` nor `licenses/GPL-2.0.txt` is included in the portable ZIP archive.

- File: `PawnIO_setup.exe` (v2.2.0)
- SHA-256: `1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`
- Authenticode Signer: `E=admin@namazso.eu, CN=namazso.eu, O=namazso, L=Debrecen, C=HU`
- Release Tag: <https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0>
- Source Code: <https://github.com/namazso/PawnIO>
- Official Website: <https://pawnio.eu/>

---

## Build Tooling (Not Redistributed)
- **Microsoft.NET.ILLink.Tasks** (10.0.16) — build-time SDK tooling
- **Inno Setup 6** (optional legacy script `Installer/MiniOSD.iss`) — <https://jrsoftware.org/isinfo.php>
