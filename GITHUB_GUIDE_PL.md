# Jak opublikować MiniOSD na GitHubie — poradnik krok po kroku (dla początkujących)

Nigdy wcześniej nie wrzucałeś projektu na GitHuba? Bez obaw — wszystko w tym folderze jest już przygotowane. Poniżej masz prostą instrukcję bez trudnego żargonu.

---

## 1. Co jest już gotowe w tym folderze?

W folderze `d:\moj program fps GEMINI` przygotowano:
- **Kod źródłowy** MiniOSD w wersji **1.3.0** (z nowym jasnym/ciemnym/systemowym oknem ustawień, selektorem kolorów, ikoną `Assets\MiniOSD.ico` oraz dedykowanym instalatorem offline).
- **Gotowe pliki do pobrania dla graczy** w folderze `dist\`:
  - `MiniOSD-Setup-1.3.0.exe` — **główny dedykowany instalator offline** (zawiera w środku `.NET 10`, `PresentMon.exe` 2.6.1 oraz `PawnIO_setup.exe` 2.2.0 — na całkowicie nowym komputerze wystarczy kliknąć **Zainstaluj MiniOSD**!).
  - `MiniOSD-1.3.0-win-x64.zip` — wygodna paczka dla znajomych (`MiniOSD-Setup-1.3.0.exe` + `START.txt`).
  - `MiniOSD-1.3.0-win-x64-portable.zip` — wersja bez instalacji (do wypakowania).
  - `SHA256SUMS-1.3.0.txt` — sumy kontrolne do sprawdzenia integralności plików.
- **Pliki wymagane / standardowe na GitHubie**:
  - `README.md` (angielski — strona główna projektu) i `README.pl.md` (polski)
  - `LICENSE` (MIT) + `THIRD-PARTY-NOTICES.md` + folder `licenses\` (pełne licencje wszystkich składników: `MPL-2.0`, `GPL-2.0`, `Apache-2.0`, `MIT`)
  - `.gitignore` (automatycznie ukrywa `publish\settings.json`, `bin\`, `obj\`, `dist\`, `Installer\deps\`!)
  - `.gitattributes`, `CHANGELOG.md`, `CONTRIBUTING.md`, `SECURITY.md`
  - Szablony zgłoszeń błędów i propozycji (`.github\ISSUE_TEMPLATE\`)
  - Automatyczny build GitHub Actions (`.github\workflows\build.yml`)

### WAŻNE — czego NIE wolno wrzucać na GitHuba?
- `publish\settings.json` (to Twoje prywatne ustawienia!)
- folderów `bin\`, `obj\`, `dist\`, `publish\`, `Installer\deps\`
- starych plików `1.0.0`, `1.1.0` i `1.2.0` z folderu `dist\`

Jeśli użyjesz **GitHub Desktop** (zalecane poniżej), plik `.gitignore` sam zablokuje te foldery i pliki!

---

## 2. Założenie konta na GitHubie

1. Wejdź na **https://github.com** i załóż darmowe konto (**Sign up**), jeśli jeszcze go nie masz.
2. Nie musisz jeszcze ręcznie tworzyć pustego repozytorium na stronie — **GitHub Desktop** w następnym kroku zrobi to za Ciebie automatycznie i bez konfliktów!

---

## 3. Wgranie kodu źródłowego (najprościej: GitHub Desktop)

Na tym komputerze nie ma jeszcze zainstalowanego programu Git ani GitHub Desktop. Najłatwiej zrobić to przez **GitHub Desktop** (bez pisania komend):

1. Pobierz i zainstaluj **GitHub Desktop**: https://desktop.github.com/
2. Zaloguj się w nim na swoje konto GitHub.
3. Kliknij **File → Add local repository...**
4. Wskaż folder: `d:\moj program fps GEMINI`
5. Pojawi się komunikat, że folder nie jest jeszcze repozytorium Git — kliknij link **create a repository**.
   - **Name:** `MiniOSD`
   - **Description:** `Simple, transparent FPS & temperature overlay for Windows 10/11 — no MSI Afterburner or RTSS required.`
   - **Local Path:** sprawdź, czy wskazuje dokładnie na `d:\moj program fps GEMINI` (nie twórz podfolderu `MiniOSD` wewnątrz!).
   - Odznacz „Git Ignore” (bo `.gitignore` już istnieje) i „License” (bo `LICENSE` już istnieje).
   - Kliknij **Create repository**.
6. W lewym panelu **Changes** zobaczysz listę plików. Upewnij się, że **NIE MA** na niej `settings.json`, `publish/`, `dist/`, `bin/`, `obj/`, `Installer/deps/`, `.agents/` ani `GEMINI.md`.
7. W polu **Summary** wpisz np.: `MiniOSD v1.2.0 initial release`
8. Kliknij **Commit to main**.
9. Kliknij przycisk **Publish repository** na górze:
   - Upewnij się, że nazwa to `MiniOSD`.
   - Odznacz **Keep this code private**, aby każdy gracz mógł pobierać.
   - Kliknij **Publish repository** — GitHub Desktop sam utworzy publiczne repozytorium na Twoim koncie i wyśle kod!

> **Wskazówka (alternatywa przez stronę WWW):** Nie zaleca się wrzucania przez przeglądarkę (ma limit plików i łatwo przypadkiem wrzucić `settings.json`). GitHub Desktop robi to czysto i bezpiecznie w 2 minuty.

---

## 4. Publikacja instalatora **v1.2.0** w zakładce Releases (dla kolegów i graczy)

Kod źródłowy to jedno, a gotowy plik `MiniOSD-Setup-1.2.0.exe` wrzuca się do zakładki **Releases**:

1. Otwórz swoje repozytorium na stronie `github.com/<TwojNick>/MiniOSD`.
2. Po prawej stronie znajdź sekcję **Releases** i kliknij **Create a new release** (lub **Draft a new release**).
3. Kliknij **Choose a tag**, wpisz dokładnie **`v1.2.0`** i kliknij **Create new tag: v1.2.0 on publish**.
4. W polu **Release title** wpisz:
   `MiniOSD 1.2.0 — All-in-One Offline Installer`
5. W polu opisu możesz wkleić poniższy gotowy tekst:

```markdown
### MiniOSD 1.2.0 — Just install and play!

No MSI Afterburner. No RivaTuner (RTSS). Drag your FPS & temperature overlay **anywhere** on screen — not just four corners.

#### Downloads
- **`MiniOSD-Setup-1.2.0.exe`** *(Recommended — works completely offline on a brand-new PC)*
  - Bundles self-contained **.NET 10** `MiniOSD.exe` (no extra runtime or VC++ Redistributable needed)
  - Bundles **Intel PresentMon 2.6.1** (Intel-signed, zero DLL injection)
  - Bundles **PawnIO 2.2.0** (namazso-signed, installed silently for CPU temperatures on Windows 10/11; may ask for a reboot)
- **`MiniOSD-1.2.0-win-x64-portable.zip`** *(No installer; does not bundle `PawnIO_setup.exe`)*
- **`SHA256SUMS-1.2.0.txt`** *(SHA-256 checksums for verification)*

#### Notes
- **Windows SmartScreen:** MiniOSD is free & open-source without a paid code-signing certificate. If Windows shows *"Windows protected your PC"*, click **More info → Run anyway**.
- **Admin rights (UAC):** Required for CPU/GPU Hotspot sensors and Intel PresentMon ETW FPS capture.
- **17 languages** inside the app (13 languages in the setup wizard).
```

6. Przeciągnij do pola **Attach binaries by dropping them here or selecting them** **TYLKO te 3 pliki** z folderu `d:\moj program fps GEMINI\dist\`:
   - `MiniOSD-Setup-1.2.0.exe`
   - `MiniOSD-1.2.0-win-x64-portable.zip`
   - `SHA256SUMS-1.2.0.txt`
   *(NIE wrzucaj starych plików `1.0.0` ani `1.1.0`!)*
7. Zaznacz **Set as the latest release**.
8. Kliknij zielony przycisk **Publish release**.

Gotowe! Od teraz wysyłasz kolegom jeden link:
`https://github.com/<TwojNick>/MiniOSD/releases/latest`

---

## 5. (Opcjonalnie) Zrzuty ekranu w README

Jeśli chcesz, żeby strona projektu wyglądała jeszcze lepiej:
1. Zrób zrzut ekranu okna ustawień oraz nakładki na ekranie (`Win + Shift + S`).
2. Zapisz je np. w `docs\settings.png` i `docs\overlay.png`.
3. Wrzuć je przez GitHub Desktop (Commit + Push).
4. W `README.md` i `README.pl.md` możesz dodać:
   ```markdown
   ![MiniOSD Settings](docs/settings.png)
   ![MiniOSD Overlay](docs/overlay.png)
   ```

---

## 6. Jak wysyłać kolejne wersje w przyszłości (np. 1.3.0)?

1. Zmień numer wersji w `MiniOSD.csproj`, `Installer\MiniOSD.iss`, `Installer\build_release.ps1` i `Installer\CZYTAJ_TO.txt`.
2. Dopisz zmiany do `CHANGELOG.md`.
3. Uruchom w PowerShell: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Installer\build_release.ps1`
4. W GitHub Desktop zatwierdź zmiany (**Commit**) i kliknij **Push origin**.
5. W zakładce **Releases** utwórz nowy release z tagiem `v1.3.0` i wrzuć 3 nowe pliki z `dist\`.
   *(Bonus: jeśli w GitHub Desktop klikniesz **History → prawy przycisk na commit → Create Tag... → `v1.3.0`** i wypchniesz tag, plik `.github\workflows\build.yml` sam zbuduje instalator, ZIP i sumy kontrolne na serwerach GitHuba i automatycznie utworzy Release!)*

---

## 7. Uwaga o bezpieczeństwie w zakładce repozytorium

Po opublikowaniu wejdź w **Settings → Advanced Security / Code security** (lub **Security**) na GitHubie i włącz **Private vulnerability reporting**, żeby działała opcja zgłaszania luk opisana w `SECURITY.md`.
