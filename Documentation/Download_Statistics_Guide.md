# Vodič za praćenje statistike preuzimanja (Linux, Windows i Android zasebno)

Dare World Radio koristi isključivo zvaničnu **GitHub Releases statistiku** po pojedinačnom fajlu (asset-u), bez dodatnih servera za praćenje korisnika i bez narušavanja privatnosti.

> **Važna napomena o tačnosti:** GitHub broji **preuzimanja datoteka (`download_count`)**, a **ne broj jedinstvenih korisnika**. Jedna osoba može preuzeti fajl više puta (npr. na više računara ili pri ponovnoj instalaciji), pa ove brojeve uvek treba tumačiti kao broj preuzimanja instalacionih paketa, a ne broj jedinstvenih ljudi.

---

## 1. Zasebni repozitorijumi i prepoznatljiva imena paketa

Statistike Linux, Windows i Android verzije se **nikada ne mešaju** jer svaka platforma ima svoj repozitorijum i jasno imenovane fajlove:

| Platforma | GitHub Repozitorijum | Paketi koji se broje |
|---|---|---|
| **Linux** | `daretadija-code/dare-world-radio-linux` | `Dare-World-Radio-Linux-4.6.5-amd64.deb`, `Dare-World-Radio-Linux-4.6.5-x86_64.AppImage`, `Dare-World-Radio-Linux-4.6.5-Portable-linux-x64.tar.gz` |
| **Windows** | `daretadija-code/dare-world-radio` | `Dare.World.Radio.*.Setup.exe`, `Dare.World.Radio.*.Portable.zip`, `Dare.World.Radio.*.Update.zip` |
| **Android** | `daretadija-code/dare-world-radio-android` | `Dare-World-Radio-*-Android.apk` |

Pomoćni fajlovi (`update-manifest.json`, `SHA256SUMS.txt`, `catalog.db.gz`) **isključeni su** iz zbira preuzimanja aplikacije kako automatske provere ažuriranja ne bi veštački uvećavale statistiku.

---

## 2. Provera statistike u samoj aplikaciji

Otvorite **Podešavanja → 14. Statistika preuzimanja i ažuriranja**:
- Prikazuje zasebne zbirove za **Linux** (DEB, AppImage, Portable tar.gz), **Windows** (Setup EXE, Portable ZIP, Update ZIP) i **Android** (APK).
- Omogućava kopiranje izveštaja u privremenu memoriju i izvoz u CSV format.

---

## 3. Brza provera preko GitHub API-ja (bez dodatnog servera)

### Linux preuzimanja (`dare-world-radio-linux`)
```bash
curl -s https://api.github.com/repos/daretadija-code/dare-world-radio-linux/releases | \
  jq -r '.[] | .tag_name as $t | .assets[] | select(.name | test("\\.(deb|AppImage|tar\\.gz)$")) | "\($t)\t\(.name)\t\(.download_count)"'
```

### Windows preuzimanja (`dare-world-radio`)
```bash
curl -s "https://api.github.com/repos/daretadija-code/dare-world-radio/releases?per_page=100" | \
  jq -r '.[] | .tag_name as $t | .assets[] | select(.name | test("\\.(exe|zip)$")) | "\($t)\t\(.name)\t\(.download_count)"'
```

### Android preuzimanja (`dare-world-radio-android`)
```bash
curl -s "https://api.github.com/repos/daretadija-code/dare-world-radio-android/releases?per_page=100" | \
  jq -r '.[] | .tag_name as $t | .assets[] | select(.name | test("\\.apk$")) | "\($t)\t\(.name)\t\(.download_count)"'
```

### Pomoću GitHub CLI (`gh`)
```bash
gh api repos/daretadija-code/dare-world-radio-linux/releases --paginate --jq '.[] | {tag: .tag_name, assets: [.assets[] | {name, downloads: .download_count}]}'
```
