# Dare World Radio Linux 4.6.5

**Autor / Author:** Darko Tadić — Dare Software  
**Verzija / Version:** `4.6.5`  
**Licenca / License:** GNU General Public License v3.0 only (`GPL-3.0-only`)  
**Repozitorijum / Repository:** https://github.com/daretadija-code/dare-world-radio-linux  

Kompletna, stabilna, potpuno pristupačna (Orca / AT-SPI2) Linux desktop aplikacija za slušanje i snimanje internet radio-stanica iz celog sveta, potpuno usklađena sa Windows i Android izdanjem **4.6.5**.

---

## Ključne funkcionalnosti / Key Features

- **Kompletan offline katalog (85.002 radio-stanice):** Ugrađena SQLite baza (`Database/catalog.db.gz`, 244 države, 3.972 grada) bez obavezne zavisnosti od Radio Browser API-ja.
- **Balkan / Ex-YU kategorija:** Srbija, Hrvatska, Bosna i Hercegovina, Crna Gora, Severna Makedonija, Slovenija, gradovi i dijasporske stanice.
- **Audio plejer (LibVLC + PipeWire / PulseAudio / ALSA):** Kalibrisana 4.6.5 perceptivna kriva jačine zvuka (podrazumevano 70% bez krčanja i izobličenja), 10-pojasni ISO ekvilajzer sa 18 preseta, normalizacija zvuka, Mono/Stereo, stereo balans, ICY metapodaci (pesma/izvođač), automatsko ponovno povezivanje i rezervni stream-ovi.
- **Nezavisno snimanje radio-programa:** Odvojena LibVLC instanca tako da snimanje nikada ne oštećuje reprodukciju. Podrška za MP3 (64/128/192/320 kbps), AAC (`.m4a`), OGG, WAV, FLAC, Opus, razdvajanje po pesmama, vremenske segmente, zakazana snimanja i automatske M3U plejliste.
- **Svih 30 funkcionalnih kartica podešavanja:** Tačan redosled, nazivi i opcije usklađene sa Windows i Android verzijom 4.6.5, prilagođene Linux sistemu (XDG Autostart, PipeWire/PulseAudio izlazi, AES-256-GCM + `0600` zaštita tokena).
- **Svih 27 jezika:** Podrazumevani jezik je engleski (`en`), uključujući srpsku latinicu (`sr-Latn`), srpsku ćirilicu (`sr-Cyrl`), arapski (RTL) i sve jezike iz Windows i Android izdanja.
- **Funkcija „Šta je novo“:** Prikazuje trenutnu verziju i kompletnu istoriju izmena iz `Database/version-history.json`, sa filterima `Sve / Linux / Windows / Android / Zajedničko`, dostupno iz glavnog menija i podešavanja (kartica 13).
- **Automatsko ažuriranje preko GitHub Releases:** Provera najnovijih Linux izdanja uz strogu SHA-256 proveru. Ažuriranje **nikada** ne prepisuje korisničku bazu, omiljene stanice, snimke ni podešavanja.
- **Orca čitač ekrana i potpuna AT-SPI2 pristupačnost:** Nativni GTK 4 (`GirCore.Gtk-4.0`) widget-i sa punim AT-SPI2 stablom, `gtk_accessible_announce` podrškom, potpunim upravljanjem tastaturom bez miša i ugrađenom zaštitom od sukoba sa Orca prečicama (`Insert`, `CapsLock`, `Alt+Super+S`).
- **Zasebno praćenje statistike preuzimanja:** Kartica 14 u podešavanjima i priloženi vodič prate preuzimanja zasebno za Linux (`.deb`, `.AppImage`, `.tar.gz`), Windows (`Setup EXE`, `Portable ZIP`, `Update ZIP`) i Android (`APK`).

---

## Instalacija / Installation (64-bit Linux x86_64)

### 1. Debian / Ubuntu / Linux Mint / Pop!_OS (`.deb` paket)

Preuzmite `Dare-World-Radio-Linux-4.6.5-amd64.deb` sa [GitHub Releases](https://github.com/daretadija-code/dare-world-radio-linux/releases/latest) i pokrenite:

```bash
sudo apt update
sudo apt install ./Dare-World-Radio-Linux-4.6.5-amd64.deb
```

Zavisnosti koje `apt` automatski instalira: `libgtk-4-1`, `libvlc5`, `vlc-plugin-base`, `at-spi2-core`, `xdg-utils`.  
Preporučeni paketi: `orca`, `libnotify-bin`, `pulseaudio-utils` ili `pipewire-pulse`.

### 2. AppImage (sve 64-bitne Linux distribucije)

```bash
chmod +x Dare-World-Radio-Linux-4.6.5-x86_64.AppImage
./Dare-World-Radio-Linux-4.6.5-x86_64.AppImage
```

### 3. Prenosiva verzija / Portable (`.tar.gz`)

```bash
tar -xzf Dare-World-Radio-Linux-4.6.5-Portable-linux-x64.tar.gz
cd Dare-World-Radio-Linux-4.6.5-Portable-linux-x64
./run-portable.sh
```

Prenosiva verzija čuva sva podešavanja, bazu i snimke u podfascikli `Data/` zahvaljujući fajlu `portable.flag`.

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

Sve prečice je moguće izmeniti u **Podešavanja → 10. Tastaturne prečice**, uz automatsku proveru duplikata i zaštitu Orca kombinacija (`Insert`, `CapsLock`, `Alt+Super+S`).

---

## Razvoj i izgradnja iz izvornog koda / Building from Source

Potreban je `.NET 10 SDK` i na Linux-u biblioteke `libgtk-4-1` i `libvlc5`:

```bash
dotnet restore Source/DareWorldRadio.Linux.sln
dotnet build Source/DareWorldRadio.Linux.sln -c Release
dotnet test Source/DareWorldRadio.Linux.Tests/DareWorldRadio.Linux.Tests.csproj -c Release
```

Izrada paketa na Linux-u:
```bash
dotnet publish Source/DareWorldRadio.Linux/DareWorldRadio.Linux.csproj -c Release -r linux-x64 --self-contained true -o Release/publish-linux-x64
./Installer/build-deb.sh 4.6.5
./Portable/build-portable.sh 4.6.5
./AppImage/build-appimage.sh 4.6.5
```

---

## Povezana dokumentacija

- [Orca pristupačnost i analiza GTK 4 vs Avalonia](Documentation/Orca_Accessibility_and_Framework_Analysis.md)
- [Vodič za praćenje statistike preuzimanja](Documentation/Download_Statistics_Guide.md)
- [Beleške uz izdanje 4.6.5](Documentation/RELEASE_NOTES_4.6.5.md)
- [Izveštaj o preuzimanjima](Release/Download_Statistics_Report.md)

## Povezani zvanični repozitorijumi

- **Linux:** https://github.com/daretadija-code/dare-world-radio-linux
- **Windows:** https://github.com/daretadija-code/dare-world-radio
- **Android:** https://github.com/daretadija-code/dare-world-radio-android
