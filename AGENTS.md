# AGENTS.md — Dare World Radio (Linux)

## Namena projekta
- **Dare World Radio (Linux)** je nativna desktop internet radio aplikacija za 64-bitni Linux (`x86_64`).
- Projekat obuhvata: reprodukciju radio stanica, centralni offline SQLite katalog (85.002 stanice), omiljene, istoriju, nezavisno snimanje, 10-pojasni ekvilajzer, svih 30 kartica podešavanja, 27 jezika, ažuriranje preko GitHub Releases, punu pristupačnost za Orca / AT-SPI2 i pakovanje (`.deb`, `.rpm`, `.AppImage`, Portable `.tar.gz`, `PKGBUILD`, Flatpak).

## Vlasnik i granice odgovornosti
- **Autor i vlasnik:** Darko Tadić (GitHub: `daretadija-code`).
- Svi repozitorijumi/projekti ostaju u vlasništvu naloga `daretadija-code`; ne prebacivati na druge naloge.
- Ne menjati licencu, copyright i NOTICE zaglavlja bez izričitog odobrenja.
- Ne objavljivati tajne (lozinke, API ključeve, tokene).

## Tehnologije (postojeći projekat — ne menjati bez odobrenja)
- **Jezik:** C# (`.NET 10`, `net10.0`).
- **UI:** Nativni GTK 4 (`GirCore.Gtk-4.0`) + AT-SPI2 (`gtk_accessible_announce`).
- **Audio:** `LibVLCSharp` + sistemski `libvlc5` / `vlc-libs` (PipeWire / PulseAudio / ALSA).
- **Podaci:** `Microsoft.Data.Sqlite` (SQLite/FTS5), XDG direktorijumi (`~/.config`, `~/.local/share`, `~/.cache`), JSON lokalizacije i manifesti.
- **Testovi:** xUnit (`DareWorldRadio.Linux.Tests`) + `Tests/verify_atspi.py` (AT-SPI2 / Xvfb).
- **Pakovanje:** `Installer/build-deb.sh` (`.deb`), `Installer/build-rpm.sh` (`.rpm`), `AppImage/build-appimage.sh` (`.AppImage`), `Portable/build-portable.sh` (`.tar.gz`), `Installer/PKGBUILD` (Arch), `Installer/org.daresoftware.DareWorldRadioLinux.yml` (Flatpak).
- **CI:** GitHub Actions (`.github/workflows/linux-build-and-release.yml` na `ubuntu-24.04`).

## Struktura repozitorijuma (ključni delovi)
- `Source/DareWorldRadio.Linux.sln` — glavno rešenje.
- `Source/DareWorldRadio.Core/` — modeli i poslovna logika (`Models/`, `Services/`).
- `Source/DareWorldRadio.Linux/` — GTK 4 aplikacija (`UI/`, `UI/Dialogs/`, `UI/Tabs/`, `Services/`).
- `Source/DareWorldRadio.Linux.Tests/` — xUnit testovi.
- `Database/` — centralni katalog (`catalog.db.gz`, `catalog-manifest.json`, `version-history.json`, `curated_stations.json`).
- `Localization/` — 27 JSON lokalizacija.
- `Installer/`, `AppImage/`, `Portable/` — pakovanje, `.desktop`, AppStream `metainfo.xml`, licence.
- `version.json`, `CHANGELOG.md`, `Documentation/RELEASE_NOTES_*.md` — verzionisanje i beleške.

## Arhitektonska pravila i usklađenost sa Windows i Android repozitorijumima
- Poslovnu logiku držati u `DareWorldRadio.Core/Services`; GTK 4 UI sloju prepustiti prikaz, događaje i pristupačnost.
- Održavati punu paritetnost sa `dare-world-radio` (Windows) i `dare-world-radio-android` (Android) za katalog, `version-history.json`, 27 lokalizacija, 30 kartica podešavanja, navigaciju kroz omiljene i automatsko preskakanje neispravnih streamova.
- Ne mešati direktno kod iz Windows/Android repozitorijuma van odgovarajućih sinhronizovanih slojeva.

## Pristupačnost (obavezno)
- Očuvati punu pristupačnost za **Orca** čitač ekrana i **AT-SPI2** (GTK 4).
- Sve nove kontrole moraju imati jasan AT-SPI2 naziv/ulogu/stanje, tastaturnu navigaciju bez miša i zaštitu od sukoba sa Orca prečicama (`Insert`, `CapsLock`, `Alt+Super+S`).

## Verzije i release
- Centralni izvor verzije: `version.json` (usklađen sa `DareWorldRadio.Core.csproj`, `DareWorldRadio.Linux.csproj`, `LicenseContentProvider.AppVersion`, `metainfo.xml`, `PKGBUILD`, `Database/version-history.json` i Windows/Android repozitorijumima).
- CI workflow čita verziju iz `version.json`, pokreće `dotnet test`, Xvfb/AT-SPI2 verifikaciju i gradi `.deb`, `.rpm`, `.AppImage`, Portable `.tar.gz`, `SHA256SUMS.txt` i `update-manifest.json`.

## Testiranje (pre objave)
- Pokrenuti dostupne automatske testove: `dotnet test Source/DareWorldRadio.Linux.Tests/DareWorldRadio.Linux.Tests.csproj -c Release`.
- Ako se radi na Windows hostu gde nativni GTK 4 / LibVLC Linux runtime i `dpkg-deb`/`rpmbuild`/`appimagetool` nisu lokalno pokrenuti, to jasno navesti u izveštaju i osloniti se na verifikaciju u Linux CI (`ubuntu-24.04`) ili na realnom Linux sistemu.

## GitHub/objavljivanje
- Repo: `https://github.com/daretadija-code/dare-world-radio-linux` (branch `main`).
- **Stabilno izdanje aplikacije (GitHub Release)** se objavljuje tek nakon izričite potvrde vlasnika, uz izveštaj: šta urađeno, izmenjeni fajlovi, testovi, verzija, rizici, ograničenja i plan objave.
