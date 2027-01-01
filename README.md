# Dare World Radio Linux 4.7.1

**Autor / Author:** Darko Tadić — Dare Software  
**Verzija / Version:** `4.7.1`  
**Licenca / License:** GNU General Public License v3.0 only (`GPL-3.0-only`)  
**Repozitorijum / Repository:** https://github.com/daretadija-code/dare-world-radio-linux  

Kompletna, stabilna, potpuno pristupačna (Orca / AT-SPI2) Linux desktop aplikacija za slušanje i snimanje internet radio-stanica iz celog sveta, potpuno usklađena sa Windows i Android izdanjem **4.7.1**.

---

## Šta je novo u 4.7.1 / Highlights in 4.7.1

- **Ispravka navigacije „Sledeća“ / „Prethodna“ u omiljenim stanicama:** Puna podrška za red omiljenih stanica bez ograničenja i bez zaglavljivanja kada je dodata samo jedna omiljena stanica (npr. AVAZ Radio) — aplikacija automatski prelazi na drugu stanicu iz glavnog kataloga uz jasnu govornu najavu za Orca čitač ekrana.
- **Pouzdano automatsko preskakanje neispravnih radio-streamova (`AutoSkipBrokenStation`):** Potpuna detekcija nedostupnih servera, mrežnih grešaka, neispravnih URL adresa, prekoračenja vremena povezivanja i neočekivanih prekida LibVLC reprodukcije, sa zaštitom od beskonačnih petlji, proverom internet veze i automatskim prelaskom na sledeću ispravnu stanicu.
- **Precizniji Linux paketi za sve glavne distribucije:**
  - `.deb` (Debian 12/13, Ubuntu 22.04/24.04/26.04, Linux Mint, Pop!_OS) sa preciznim `Depends`/`Recommends`/`Suggests`, `md5sums` i `copyright` metapodacima.
  - `.rpm` (Fedora, RHEL, Rocky Linux, AlmaLinux, openSUSE) sa nativnim `rpmbuild` paketom i automatskom detekcijom u `UpdateService`.
  - `.AppImage` (univerzalni 64-bitni paket sa ugrađenim AppStream `metainfo.xml`).
  - Portable `.tar.gz` sa `run-portable.sh`, `install-desktop-entry.sh`, `uninstall-desktop-entry.sh` i `README-PORTABLE.txt`.
  - Arch Linux `Installer/PKGBUILD` i Flatpak manifest `Installer/org.daresoftware.DareWorldRadioLinux.yml`.

---

## Ključne funkcionalnosti / Key Features

- **Kompletan offline katalog (85.002 radio-stanice):** Ugrađena SQLite baza (`Database/catalog.db.gz`, 244 države, 3.972 grada) bez obavezne zavisnosti od Radio Browser API-ja.
- **Balkan / Ex-YU kategorija:** Srbija, Hrvatska, Bosna i Hercegovina, Crna Gora, Severna Makedonija, Slovenija, gradovi i dijasporske stanice.
- **Audio plejer (LibVLC + PipeWire / PulseAudio / ALSA):** Kalibrisana perceptivna kriva jačine zvuka (podrazumevano 70% bez krčanja i izobličenja), 10-pojasni ISO ekvilajzer sa 18 preseta, normalizacija zvuka, Mono/Stereo, stereo balans, ICY metapodaci (pesma/izvođač), automatsko ponovno povezivanje, rezervni stream-ovi i automatsko preskakanje neispravnih stanica.
- **Nezavisno snimanje radio-programa:** Odvojena LibVLC instanca tako da snimanje nikada ne oštećuje reprodukciju. Podrška za MP3 (64/128/192/320 kbps), AAC (`.m4a`), OGG, WAV, FLAC, Opus, razdvajanje po pesmama, vremenske segmente, zakazana snimanja i automatske M3U plejliste.
- **Svih 30 funkcionalnih kartica podešavanja:** Tačan redosled, nazivi i opcije usklađene sa Windows i Android verzijom 4.7.1, prilagođene Linux sistemu (XDG Autostart, PipeWire/PulseAudio izlazi, AES-256-GCM + `0600` zaštita tokena).
- **Svih 27 jezika:** Podrazumevani jezik je engleski (`en`), uključujući srpsku latinicu (`sr-Latn`), srpsku ćirilicu (`sr-Cyrl`), arapski (RTL) i sve jezike iz Windows i Android izdanja.
- **Funkcija „Šta je novo“:** Prikazuje trenutnu verziju i kompletnu istoriju izmena iz `Database/version-history.json`, sa filterima `Sve / Linux / Windows / Android / Zajedničko` i kopiranjem po stavkama.
- **Automatsko ažuriranje preko GitHub Releases:** Provera najnovijih Linux izdanja uz strogu SHA-256 proveru i automatsko prepoznavanje formata (`.deb`, `.rpm`, `.AppImage`, Portable `.tar.gz`). Ažuriranje **nikada** ne prepisuje korisničku bazu, omiljene stanice, snimke ni podešavanja.
- **Orca čitač ekrana i potpuna AT-SPI2 pristupačnost:** Nativni GTK 4 (`GirCore.Gtk-4.0`) widget-i sa punim AT-SPI2 stablom, `gtk_accessible_announce` podrškom, potpunim upravljanjem tastaturom bez miša i ugrađenom zaštitom od sukoba sa Orca prečicama (`Insert`, `CapsLock`, `Alt+Super+S`).
- **Zasebno praćenje statistike preuzimanja:** Kartica 14 u podešavanjima prati preuzimanja zasebno za Linux (`.deb`, `.rpm`, `.AppImage`, `.tar.gz`), Windows (`Setup EXE`, `Portable ZIP`, `Update ZIP`) i Android (`APK`).

---

## Instalacija / Installation (64-bit Linux x86_64)

### 1. Debian / Ubuntu / Linux Mint / Pop!_OS (`.deb` paket)

```bash
sudo apt update
sudo apt install ./Dare-World-Radio-Linux-4.7.1-amd64.deb
```

Zavisnosti koje `apt` automatski instalira: `libgtk-4-1`, `libvlc5`, `vlc-plugin-base`, `at-spi2-core`, `xdg-utils`, `zlib1g`, `libicu*`, `libssl3*`.  
Preporučeni paketi: `orca`, `libnotify-bin`, `pipewire-pulse` ili `pulseaudio-utils`, `vlc-plugin-access-extra`.

### 2. Fedora / RHEL / Rocky / AlmaLinux / openSUSE (`.rpm` paket)

```bash
# Fedora / RHEL / Rocky / AlmaLinux
sudo dnf install ./Dare-World-Radio-Linux-4.7.1-1.x86_64.rpm

# openSUSE
sudo zypper install ./Dare-World-Radio-Linux-4.7.1-1.x86_64.rpm
```

### 3. Univerzalni AppImage (sve 64-bitne Linux distribucije)

```bash
chmod +x Dare-World-Radio-Linux-4.7.1-x86_64.AppImage
./Dare-World-Radio-Linux-4.7.1-x86_64.AppImage
```

### 4. Prenosiva verzija / Portable (`.tar.gz`)

```bash
tar -xzf Dare-World-Radio-Linux-4.7.1-Portable-linux-x64.tar.gz
cd Dare-World-Radio-Linux-4.7.1-Portable-linux-x64
./run-portable.sh
# Opciono: ./install-desktop-entry.sh za prečicu u meniju aplikacija
```

Prenosiva verzija čuva sva podešavanja, bazu i snimke u podfascikli `Data/` zahvaljujući fajlu `portable.flag`.

### 5. Arch Linux / Manjaro / EndeavourOS (`PKGBUILD`) i Flatpak

- Arch recept: `Installer/PKGBUILD` (`makepkg -si`)
- Flatpak manifest: `Installer/org.daresoftware.DareWorldRadioLinux.yml`

---

## XDG lokacije podataka (Standardna Linux instalacija)

- **Podešavanja:** `~/.config/dare-world-radio/settings.json` (dozvole `0600`)
- **Baza i omiljene stanice:** `~/.local/share/dare-world-radio/Database/dare_world_radio.db`
- **Keš, logovi i ažuriranja:** `~/.cache/dare-world-radio/`
- **Snimci (podrazumevano):** `~/Music/DareWorldRadio/`
- **Autostart:** `~/.config/autostart/dare-world-radio-linux.desktop`

---

## Tastaturne prečice (bezbedne za Orca)

| Akcija | Prečica |
|---|---|
| Fokus na pretragu | `Ctrl+F` |
| Pokreni / Pauziraj reprodukciju | `F2` ili `Ctrl+P` |
| Zaustavi reprodukciju | `Ctrl+S` |
| Sledeća / Prethodna stanica | `Ctrl+Right` / `Ctrl+Left` |
| Jačina zvuka + / - | `Ctrl+Up` / `Ctrl+Down` |
| Utišaj (Mute) | `Ctrl+M` |
| Dodaj / ukloni iz omiljenih | `Ctrl+D` |
| Pokreni / zaustavi snimanje | `Ctrl+Shift+R` ili `F3` |
| Snimi jednu pesmu | `F4` |
| Balkan / Ex-YU kategorija | `Alt+X` |
| Nasumična stanica | `Ctrl+L` |
| Objavi trenutno pušteno (Orca) | `F11` |
| Objavi kvalitet toka i snimanje (Orca) | `Shift+F11` |
| Podešavanja (svih 30 kartica) | `Ctrl+Shift+P` |
| Provera ažuriranja | `Ctrl+U` |

---

## Razvoj i izgradnja iz izvornog koda / Building from Source

Potreban je `.NET 10 SDK` i na Linux-u biblioteke `libgtk-4-1` (`gtk4`) i `libvlc5` (`vlc-libs`):

```bash
dotnet restore Source/DareWorldRadio.Linux.sln
dotnet build Source/DareWorldRadio.Linux.sln -c Release
dotnet test Source/DareWorldRadio.Linux.Tests/DareWorldRadio.Linux.Tests.csproj -c Release
```

Izrada paketa na Linux-u:
```bash
dotnet publish Source/DareWorldRadio.Linux/DareWorldRadio.Linux.csproj -c Release -r linux-x64 --self-contained true -o Release/publish-linux-x64
./Installer/build-deb.sh 4.7.1
./Installer/build-rpm.sh 4.7.1
./Portable/build-portable.sh 4.7.1
./AppImage/build-appimage.sh 4.7.1
```

---

## Povezani zvanični repozitorijumi

- **Linux:** https://github.com/daretadija-code/dare-world-radio-linux
- **Windows:** https://github.com/daretadija-code/dare-world-radio
- **Android:** https://github.com/daretadija-code/dare-world-radio-android
