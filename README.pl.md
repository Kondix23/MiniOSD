<div align="center">

# MiniOSD

**Po prostu zainstaluj i graj — lekka, przezroczysta nakładka FPS i temperatur dla Windows 10/11.**

*Bez MSI Afterburner. Bez RivaTuner (RTSS). Bez skomplikowanej konfiguracji. Ustawiasz w dowolnym miejscu na ekranie — nie tylko w czterech rogach.*

[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=flat-square&logo=windows)](#wymagania)
[![.NET](https://img.shields.io/badge/.NET-10%20(self--contained)-512BD4?style=flat-square&logo=dotnet)](#wszystko-w-jednym-instalatorze-offline)
[![Motyw](https://img.shields.io/badge/Motyw-Jasny%20%2F%20Ciemny%20%2F%20System-10B99D?style=flat-square)](#funkcje)
[![Languages](https://img.shields.io/badge/J%C4%99zyki-17-22C55E?style=flat-square)](#funkcje)
[![License](https://img.shields.io/badge/Licencja-MIT-blue?style=flat-square)](LICENSE)

**[English (README.md)](README.md)** | **Polski**

</div>

---

## Zrzuty ekranu

<p align="center">
  <img src="docs/overlay-preview.png" alt="Podgląd przezroczystej i półprzezroczystej nakładki MiniOSD" width="720" />
</p>

<table>
  <tr>
    <td align="center"><strong>Motyw ciemny (domyślnie jak Windows)</strong></td>
    <td align="center"><strong>Motyw jasny (przełącznik słońce / księżyc)</strong></td>
  </tr>
  <tr>
    <td><img src="docs/settings-dark.png" alt="Okno ustawień MiniOSD — motyw ciemny" width="460" /></td>
    <td><img src="docs/settings-light.png" alt="Okno ustawień MiniOSD — motyw jasny" width="460" /></td>
  </tr>
</table>

<p align="center">
  <strong>Dedykowany instalator offline</strong><br />
  <img src="docs/installer-dark.png" alt="Dedykowany instalator offline MiniOSD" width="520" />
</p>

---

## Dlaczego powstało MiniOSD?

Każdy gracz zna ten scenariusz: znajomi chcą tylko widzieć FPS i temperatury podczas gry, a kończy się na instalacji MSI Afterburner + RivaTuner Statistics Server, klikaniu po dziesiątkach zakładek i walce z opcjami OSD — a na końcu i tak dane lądują tylko **w jednym z czterech rogów ekranu**.

**MiniOSD** rozwiązuje to jednym kliknięciem:
1. Uruchamiasz `MiniOSD-Setup-1.3.0.exe`.
2. Wszystkie wymagane składniki są **już w środku dedykowanego instalatora MiniOSD** (działa nawet całkowicie offline na świeżym komputerze).
3. Klikasz **Odblokuj pozycję**, przeciągasz nakładkę **w dowolne miejsce ekranu** i grasz!

| | MiniOSD | MSI Afterburner + RTSS |
| :--- | :--- | :--- |
| Osobne programy do łączenia | **Brak (1 instalator)** | 2 osobne programy + ręczna konfiguracja |
| Ustawienie na ekranie | **Dowolne miejsce (przeciągnij i upuść)** | Głównie rogi ekranu / ręczne współrzędne |
| Domyślny wygląd | **Przezroczysta z subtelnym cieniem** | Wymaga ręcznego ustawiania |
| Kolory | **Nowoczesny selektor kolorów dla każdej metryki** | Ukryte podmenu |
| Języki | **17 języków, zmiana na żywo** | Częściowe |
| Wstrzykiwanie DLL do gier | **Nie (Intel PresentMon ETW)** | Tak (RTSS podpina się pod renderowanie) |

---

## Funkcje

- **Dedykowany instalator offline**: Stworzony specjalnie dla MiniOSD w spójnym jasnym/ciemnym stylu iOS — bez generycznego kreatora Windows. Zawiera samodzielne środowisko `.NET 10`, Intel `PresentMon.exe` v2.6.1 oraz `PawnIO_setup.exe` v2.2.0 (do temperatur CPU na Windows 10/11). Zero dodatkowego pobierania i zero VC++ Redistributable.
- **Przezroczysta nakładka click-through**: Zawsze na wierzchu, ukryta z Alt+Tab i paska zadań (`WS_EX_TOOLWINDOW`), przepuszcza kliknięcia (`WS_EX_TRANSPARENT`), więc nie przeszkadza w grze.
- **Dowolna pozycja na ekranie**: Odblokuj przesuwanie w ustawieniach lub z zasobnika, przeciągnij w dowolne miejsce (obsługa wielu monitorów i DPI), a następnie zablokuj PPM, `Esc` lub `Enter`.
- **7 metryk z niezależnym włączaniem i zmianą kolejności (drag-and-drop)**:
  - **FPS** przez **Intel PresentMon v2.6.1** (ETW, bez wstrzykiwania DLL)
  - **Użycie GPU (%)**
  - **Temperatura GPU (°C)**
  - **Temperatura GPU Hotspot (°C)**
  - **Użycie CPU (%)**
  - **Temperatura CPU (°C)** (`LibreHardwareMonitorLib` + `PawnIO`)
  - **Użycie RAM** (`Użyte GB`, `%`, `Użyte GB + %`, `Użyte / Całość`, `Pełny`)
- **Nowoczesne okno ustawień w dwóch kolumnach z motywem jasnym, ciemnym i systemowym**: Grupowane elementy inspirowane stylem iOS, które domyślnie dopasowują się do motywu Windows, z ikonką słońca/księżyca w nagłówku oraz dedykowanym selektorem kolorów WPF (kwadrat SV, pasek Hue, gotowe próbki, kod HEX, podgląd na żywo) dla każdej metryki i tła.
- **Wygląd i odświeżanie**: Rozmiar czcionki (`9–26 pt`), krycie tła (`0%–100%`, domyślnie `0%`), opcjonalna ramka, cień pod tekstem, czas odświeżania (`100 ms – 2000 ms`).
- **17 języków (zmiana na żywo + auto-wykrywanie)**: Polski, English, Español, Italiano, Deutsch, Français, 日本語, 简体中文, Čeština, Slovenčina, Magyar, Latviešu, Lietuvių, Eesti, Suomi, Svenska, Norsk (Bokmål).
- **Ikona w zasobniku (tray) i autostart**: Obsługa parametru `--minimized` oraz wpisu w Harmonogramie zadań (`schtasks /rl highest`).
- **Prosty zapis ustawień**: Plik `settings.json` obok `MiniOSD.exe`.

---

## Wszystko w jednym instalatorze (offline)

Pobierz najnowszą wersję z zakładki **Releases** po prawej stronie repozytorium:

- **`MiniOSD-Setup-1.3.0.exe`** *(Zalecane — dedykowany instalator offline na nowy komputer)*
  - **`.NET 10 Desktop Runtime`**: wbudowane w plik wykonywalny (nie wymaga instalacji).
  - **Intel `PresentMon.exe` v2.6.1**: podpisany przez Intel, korzysta wyłącznie z bibliotek Windows (bez VC++ Redistributable).
  - **`PawnIO_setup.exe` v2.2.0**: podpisany przez namazso, instalowany automatycznie w tle, jeśli go brakuje (może poprosić o restart komputera przy kodzie `3010`).
  - Okno instalatora wykrywa język polski lub angielski; sama aplikacja MiniOSD obsługuje wszystkie **17 języków**.
- **`MiniOSD-1.3.0-win-x64.zip`** *(Wygodny ZIP do wysłania znajomym: `MiniOSD-Setup-1.3.0.exe` + instrukcja `START.txt`)*
- **`MiniOSD-1.3.0-win-x64-portable.zip`** *(Bez instalatora, do wypakowania w dowolne miejsce)*
  - Zawiera `MiniOSD.exe`, `PresentMon.exe`, instrukcję i licencje.
  - Nie zawiera `PawnIO_setup.exe` — jeśli temperatura CPU pokaże `N/A`, kliknij **Pobierz PawnIO** w ustawieniach lub pobierz go ze strony [pawnio.eu](https://pawnio.eu/).
- **`SHA256SUMS-1.3.0.txt`** — Sumy kontrolne do weryfikacji plików.

> **Uwaga przy odinstalowaniu:** Odinstalowanie MiniOSD usuwa aplikację i zadanie autostartu w Harmonogramie zadań, ale pozostawia sterownik **PawnIO**, ponieważ jest to wspólny sterownik systemowy używany także przez inne narzędzia (np. FanControl, LibreHardwareMonitor). Można go usunąć osobno w **Ustawienia Windows → Aplikacje → Zainstalowane aplikacje**.

---

## Wymagania

- **System:** Windows 10 (64-bit, zalecane 1903+ dla PawnIO) lub Windows 11 (64-bit); emulacja ARM64 nie była testowana
- **Uprawnienia:** Administrator (`requireAdministrator` — potrzebne do odczytu temperatur CPU/GPU Hotspot oraz pomiaru FPS przez Intel PresentMon ETW)
- **Dodatkowe pakiety:** Brak przy użyciu `MiniOSD-Setup-1.3.0.exe`

---

## Uwaga — Windows SmartScreen

MiniOSD jest darmowym programem open-source i nie posiada płatnego certyfikatu podpisywania kodu. Przy pierwszym uruchomieniu system Windows może wyświetlić komunikat *„System Windows ochronił ten komputer”*.

Jeśli pobrałeś plik z oficjalnej zakładki Releases (i możesz sprawdzić jego sumę SHA-256 w pliku `SHA256SUMS-1.3.0.txt`), kliknij **Więcej informacji → Uruchom mimo to**.

---

## Budowanie ze źródeł

Wymagania: **Windows 10/11** oraz **[.NET 10 SDK](https://dotnet.microsoft.com/download)** (Inno Setup nie jest wymagane — dedykowany instalator buduje się bezpośrednio z `MiniOSD.csproj`).

```powershell
# 1. Przywrócenie pakietów i kompilacja (Debug i Release)
dotnet restore
dotnet restore -r win-x64
dotnet build --no-restore -c Debug
dotnet build --no-restore -c Release

# 2. Pobranie i weryfikacja podpisanych PresentMon 2.6.1 oraz PawnIO 2.2.0 (SHA-256 + podpis)
powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\Get-Dependencies.ps1

# 3. Budowa instalatora offline, paczki portable ZIP i pliku SHA256SUMS w dist\
powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\build_release.ps1
```

Publikacja lokalna (framework-dependent):
```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

---

## Prywatność, bezpieczeństwo i licencje

- **Brak telemetrii**, kont i automatycznych aktualizacji w tle.
- **Brak wstrzykiwania DLL** do gier.
- **Open Source**: MiniOSD jest udostępniany na licencji **[MIT](LICENSE)**.
- Komponenty zewnętrzne (Intel PresentMon, LibreHardwareMonitorLib, HidSharp, .NET 10, PawnIO) są opisane w pliku **[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)** wraz z pełnymi tekstami licencji w folderze [`licenses/`](licenses/).
  - `PawnIO_setup.exe` (GPL-2.0) jest dołączony do instalatora `MiniOSD-Setup-1.3.0.exe` wyłącznie jako niezmodyfikowany, osobny, podpisany instalator (agregacja — nie jest linkowany z `MiniOSD.exe`).

Zobacz też: [CHANGELOG.md](CHANGELOG.md) · [CONTRIBUTING.md](CONTRIBUTING.md) · [SECURITY.md](SECURITY.md) · [English README](README.md) · [Poradnik publikacji na GitHub](GITHUB_GUIDE_PL.md)
