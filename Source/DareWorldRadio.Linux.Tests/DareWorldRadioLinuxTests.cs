// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Globalization;
using System.Text;
using DareWorldRadio.Linux.UI;
using DareWorldRadio.Models;
using DareWorldRadio.Services;
using Xunit;

namespace DareWorldRadio.Linux.Tests;

public sealed class DareWorldRadioLinuxTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 10 && dir is not null; i++)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "Localization")) &&
                Directory.Exists(Path.Combine(dir.FullName, "Database")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate Linux repository root.");
    }

    [Fact]
    public void IdentityAndVersion_Match466Requirements()
    {
        Assert.Equal("4.7.1", LicenseContentProvider.AppVersion);
        Assert.Equal("2026-12-31", LicenseContentProvider.ReleaseDateIso);
        var enLicense = LicenseContentProvider.GetLicenseText("en");
        Assert.Contains("Darko Tadić", enLicense);
        Assert.Contains("GPL-3.0-only", enLicense);
    }

    [Fact]
    public void All30SettingsTabs_ExistInExactOrder_AndAreLocalizedInAll27Languages()
    {
        Assert.Equal(30, SettingsTabRegistry.ExpectedTabCount);
        Assert.Equal(30, SettingsTabRegistry.AllTabs.Count);

        for (var i = 0; i < 30; i++)
        {
            Assert.Equal(i + 1, SettingsTabRegistry.AllTabs[i].Index);
            Assert.False(string.IsNullOrWhiteSpace(SettingsTabRegistry.AllTabs[i].Id));
        }

        Assert.Equal(30, SettingsTabRegistry.AllTabs.Select(t => t.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var root = FindRepoRoot();
        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_tabs_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir);
            var log = new LogService(paths);
            var loc = new LocalizationService(paths, log, Path.Combine(root, "Localization"));

            Assert.Equal("en", loc.CurrentLanguageCode);

            foreach (var lang in LocalizationService.SupportedLanguages)
            {
                loc.SetLanguage(lang.Code);
                foreach (var tab in SettingsTabRegistry.AllTabs)
                {
                    var title = SettingsTabRegistry.GetLocalizedTitle(tab, loc);
                    Assert.False(string.IsNullOrWhiteSpace(title), $"Empty title for tab {tab.Id} in {lang.Code}");
                    Assert.NotEqual(tab.LocalizationKey, title);
                }
            }
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void Localization_SupportsAll27Languages_AndDetectsLinuxLocales()
    {
        var root = FindRepoRoot();
        Assert.Equal(27, LocalizationService.SupportedLanguages.Count);

        var locDir = Path.Combine(root, "Localization");
        foreach (var lang in LocalizationService.SupportedLanguages)
        {
            var file = Path.Combine(locDir, $"{lang.Code}.json");
            Assert.True(File.Exists(file), $"Missing localization file: {file}");
        }

        Assert.True(LocalizationService.IsRightToLeftLanguage("ar"));
        Assert.False(LocalizationService.IsRightToLeftLanguage("en"));
        Assert.Equal("sr-Cyrl", LocalizationService.DetectSystemLanguageCode(CultureInfo.GetCultureInfo("sr-Cyrl-RS")));
        Assert.Equal("sr-Latn", LocalizationService.DetectSystemLanguageCode(CultureInfo.GetCultureInfo("sr-Latn-RS")));
        Assert.Equal("de", LocalizationService.DetectSystemLanguageCode(CultureInfo.GetCultureInfo("de-DE")));
        Assert.Equal("en", LocalizationService.DetectSystemLanguageCode(CultureInfo.GetCultureInfo("en-US")));
    }

    [Fact]
    public async Task OfflineCatalog_DecompressesGzip_AndContainsWorldwideAndBalkanSerbiaStations()
    {
        var root = FindRepoRoot();
        var gzPath = Path.Combine(root, "Database", "catalog.db.gz");
        Assert.True(File.Exists(gzPath), "Bundled catalog.db.gz must exist");

        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_cat_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir, gzPath);
            var log = new LogService(paths);
            var db = new DatabaseService(paths, log);
            await db.InitializeAsync();

            var stats = await db.GetStatsAsync();
            Assert.True(stats.TotalStations >= 80_000, $"Expected 80,000+ stations, got {stats.TotalStations}");
            Assert.True(stats.TotalCountries >= 200, $"Expected 200+ countries, got {stats.TotalCountries}");

            // Verify Balkan / Serbia stations exist offline without Radio Browser API
            var serbia = await db.QueryStationsAsync(new StationQuery
            {
                CountryCode = "RS",
                OnlyWorking = false,
                PageSize = 50
            });
            Assert.True(serbia.TotalCount >= 100, $"Expected 100+ Serbian stations, got {serbia.TotalCount}");

            // Verify favorites and history work cleanly on the offline SQLite DB
            var first = serbia.Items[0];
            await db.AddFavoriteAsync(first);
            var favs = await db.GetFavoritesAsync();
            Assert.Contains(favs, f => f.StationUuid == first.StationUuid);

            await db.RecordListeningHistoryAsync(first);
            var hist = await db.GetHistoryAsync(20);
            Assert.Contains(hist, h => h.StationUuid == first.StationUuid);
        }
        finally
        {
            if (Directory.Exists(tmpDir))
            {
                try { Directory.Delete(tmpDir, true); } catch { }
            }
        }
    }

    [Fact]
    public void WhatsNew_ContainsUnified466Entry_AndFiltersByAllThreePlatforms()
    {
        var root = FindRepoRoot();
        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_wn_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir);
            var log = new LogService(paths);
            var loc = new LocalizationService(paths, log, Path.Combine(root, "Localization"));

            var vh = new VersionHistoryService(log);
            Assert.NotNull(vh.LatestRelease);
            Assert.Equal("4.7.1", vh.LatestRelease!.Version);
            Assert.Contains("windows", vh.LatestRelease.Platforms, StringComparer.OrdinalIgnoreCase);
            Assert.Contains("android", vh.LatestRelease.Platforms, StringComparer.OrdinalIgnoreCase);
            Assert.Contains("linux", vh.LatestRelease.Platforms, StringComparer.OrdinalIgnoreCase);
            Assert.True(vh.Releases.Count >= 55, "Complete release history must be present");

            var linuxListEn = vh.BuildDisplayList(loc, VersionPlatformFilter.Linux);
            Assert.True(linuxListEn.Count >= 4);
            Assert.Equal("4.7.1", linuxListEn[0].Version);

            var allCopy = vh.FormatAllVersionsForCopy(loc, VersionPlatformFilter.All);
            Assert.Contains("4.7.0", allCopy);
            Assert.Contains("4.6.5", allCopy);

            loc.SetLanguage("sr-Latn");
            var linuxListSr = vh.BuildDisplayList(loc, VersionPlatformFilter.Linux);
            Assert.Contains("Linux", linuxListSr[0].CopyableText);

            loc.SetLanguage("sr-Cyrl");
            var linuxListCyrl = vh.BuildDisplayList(loc, VersionPlatformFilter.Linux);
            Assert.NotEmpty(linuxListCyrl);
            Assert.False(string.IsNullOrWhiteSpace(linuxListCyrl[0].FormattedDetails));
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void Shortcuts_HaveNoDuplicates_AndBlockOrcaConflicts()
    {
        var defaults = AppSettings.CreateDefaultShortcuts();
        Assert.NotEmpty(defaults);

        var conflicts = ShortcutService.FindConflicts(defaults);
        Assert.Empty(conflicts);

        foreach (var (action, gesture) in defaults)
        {
            Assert.False(ShortcutService.ConflictsWithOrca(gesture),
                $"Default shortcut '{action}' ({gesture}) must not conflict with Orca.");
        }

        Assert.True(ShortcutService.ConflictsWithOrca("Insert+T"));
        Assert.True(ShortcutService.ConflictsWithOrca("CapsLock+Space"));
        Assert.True(ShortcutService.ConflictsWithOrca("Alt+Super+S"));
        Assert.Equal("<Control><Shift>r", ShortcutService.ToGtkAccelerator("Ctrl+Shift+R"));
    }

    [Fact]
    public void AudioAndVolume_Calibrated465Curve_AndLinuxPulseAlsaOptions()
    {
        var settings = new AppSettings();
        Assert.Equal(70, settings.DefaultVolume);

        var opts = RadioPlayerService.BuildLibVlcInitOptions();
        Assert.Contains("--aout=pulse,alsa", opts);
        Assert.DoesNotContain("--aout=mmdevice", opts);

        Assert.Equal(0, RadioPlayerService.MapUiVolumeToLibVlcVolume(0));
        Assert.Equal(100, RadioPlayerService.MapUiVolumeToLibVlcVolume(100, VolumeBoostLevel.Off));
        Assert.InRange(RadioPlayerService.MapUiVolumeToLibVlcVolume(70), 70, 95);

        var iso = AudioEqualizerEngine.MapUiBandsToLibVlcIsoBands([6, 5, 3, 1, 0, 0, 1, 2, 3, 4]);
        Assert.Equal(10, iso.Length);
    }

    [Fact]
    public void LinuxSecurity_SecretStore_EncryptsAndDetectsTampering()
    {
        var secret = Encoding.UTF8.GetBytes("ghp_example_token_for_unit_test_only");
        var encrypted = LinuxSecretStore.ProtectBytes(secret, "unit-test");
        Assert.NotEqual(secret, encrypted);

        var decrypted = LinuxSecretStore.UnprotectBytes(encrypted, "unit-test");
        Assert.Equal(secret, decrypted);

        // Tamper one byte -> must fail authentication tag verification
        encrypted[^1] ^= 0xFF;
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() =>
            LinuxSecretStore.UnprotectBytes(encrypted, "unit-test"));
    }

    [Fact]
    public void SettingsAndAutostart_PersistAtomically_AndBuildValidDesktopEntry()
    {
        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_set_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir);
            var log = new LogService(paths);
            var svc = new SettingsService(paths, log);

            var cfg = svc.Current;
            cfg.LanguageCode = "sr-Latn";
            cfg.DefaultVolume = 75;
            cfg.HighContrastMode = true;
            svc.Save(cfg);

            var svc2 = new SettingsService(paths, log);
            Assert.Equal("sr-Latn", svc2.Current.LanguageCode);
            Assert.Equal(75, svc2.Current.DefaultVolume);
            Assert.True(svc2.Current.HighContrastMode);

            var desktop = SettingsService.BuildAutostartDesktopEntry("/usr/bin/dare-world-radio-linux", startMinimized: true);
            Assert.Contains("[Desktop Entry]", desktop);
            Assert.Contains("Exec=/usr/bin/dare-world-radio-linux --minimized", desktop);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void Updater_TargetsOfficialLinuxRepo_AndExposesAllThreePlatformReleaseUrls()
    {
        Assert.True(UpdateService.IsTrustedOfficialDownloadUrl(
            "https://github.com/daretadija-code/dare-world-radio-linux/releases/download/v4.6.7/Dare-World-Radio-Linux-4.6.7-amd64.deb"));
        Assert.False(UpdateService.IsTrustedOfficialDownloadUrl(
            "http://example.com/fake.deb"));
        Assert.False(UpdateService.IsTrustedOfficialDownloadUrl(
            "https://github.com/daretadija-code/dare-world-radio/releases/download/v4.6.7/Dare.World.Radio.4.6.7.Setup.exe"));

        Assert.Equal("https://github.com/daretadija-code/dare-world-radio/releases/latest", UpdateService.OfficialWindowsLatestReleasePageUrl);
        Assert.Equal("https://github.com/daretadija-code/dare-world-radio-android/releases/latest", UpdateService.OfficialAndroidLatestReleasePageUrl);
        Assert.Equal("https://github.com/daretadija-code/dare-world-radio-linux/releases/latest", UpdateService.OfficialLatestReleasePageUrl);

        Assert.True(UpdateService.IsNewerVersion("4.6.8", "4.6.7"));
        Assert.False(UpdateService.IsNewerVersion("4.6.7", "4.6.7"));
        Assert.False(UpdateService.IsNewerVersion("4.6.5", "4.6.7"));
    }

    [Fact]
    public void DownloadStats_TracksLinuxWindowsAndroidSeparately_AndExcludesAuxiliaryFiles()
    {
        Assert.Equal(ReleaseAssetKind.LinuxDeb, GitHubDownloadStatsService.ClassifyAsset("Dare-World-Radio-Linux-4.6.7-amd64.deb", "Linux"));
        Assert.Equal(ReleaseAssetKind.LinuxAppImage, GitHubDownloadStatsService.ClassifyAsset("Dare-World-Radio-Linux-4.6.7-x86_64.AppImage", "Linux"));
        Assert.Equal(ReleaseAssetKind.LinuxPortableTarGz, GitHubDownloadStatsService.ClassifyAsset("Dare-World-Radio-Linux-4.6.7-Portable-linux-x64.tar.gz", "Linux"));
        Assert.Equal(ReleaseAssetKind.SetupExe, GitHubDownloadStatsService.ClassifyAsset("Dare.World.Radio.4.6.7.Setup.exe", "Windows"));
        Assert.Equal(ReleaseAssetKind.AndroidApk, GitHubDownloadStatsService.ClassifyAsset("Dare-World-Radio-4.6.7-Android.apk", "Android"));
        Assert.Equal(ReleaseAssetKind.Auxiliary, GitHubDownloadStatsService.ClassifyAsset("SHA256SUMS.txt", "Linux"));
        Assert.Equal(ReleaseAssetKind.Auxiliary, GitHubDownloadStatsService.ClassifyAsset("update-manifest.json", "Linux"));

        var snap = GitHubDownloadStatsService.BuildSnapshot(
            linuxReleases:
            [
                new ReleaseDownloadInfo { Version = "4.6.7", Platform = "Linux", PublishedAtUtc = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc), LinuxDebDownloads = 12, LinuxAppImageDownloads = 5, LinuxPortableDownloads = 3, TotalPackageDownloads = 20 },
                new ReleaseDownloadInfo { Version = "4.6.5", Platform = "Linux", PublishedAtUtc = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc), LinuxDebDownloads = 4, TotalPackageDownloads = 4 }
            ],
            windowsReleases: [new ReleaseDownloadInfo { Version = "4.6.7", Platform = "Windows", PublishedAtUtc = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc), SetupDownloads = 100, PortableDownloads = 40, TotalPackageDownloads = 140 }],
            androidReleases: [new ReleaseDownloadInfo { Version = "4.6.7", Platform = "Android", PublishedAtUtc = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc), ApkDownloads = 80, TotalPackageDownloads = 80 }]);

        Assert.Equal(24, snap.TotalLinuxDownloads);
        Assert.Equal(20, snap.LinuxUpdateReleasesDownloads);
        Assert.Equal("4.6.7", snap.LatestLinuxVersion);
        Assert.Equal(140, snap.TotalWindowsDownloads);
        Assert.Equal(80, snap.TotalAndroidDownloads);
        Assert.Equal(244, snap.TotalCombinedDownloads);

        var row466 = Assert.Single(snap.VersionComparisons, r => r.Version == "4.6.7");
        Assert.Equal(140, row466.WindowsDownloads);
        Assert.Equal(80, row466.AndroidDownloads);
        Assert.Equal(20, row466.LinuxDownloads);
        Assert.Equal(240, row466.CombinedDownloads);

        var text = GitHubDownloadStatsService.FormatPlainTextSummary(snap);
        Assert.Contains("not unique users", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Linux DEB", text);
        Assert.Contains("Windows Setup EXE", text);
        Assert.Contains("Android APK", text);
    }

    [Fact]
    public void ThemeCss_GeneratesAccessibleHighContrastAndFocusRules()
    {
        var s = new AppSettings { HighContrastMode = true, EnhancedFocusIndicator = true, FontSize = 18 };
        var css = GtkAccessibility.BuildThemeCss(s);
        Assert.Contains("#000000", css);
        Assert.Contains("outline: 3px solid", css);
        Assert.Contains("font-size: 18px", css);
    }

    [Fact]
    public void CopyStreamUrl_467_ResolvesExactUrls_HasContextMenuAndShortcut_AndIsLocalizedInAll27Languages()
    {
        var root = FindRepoRoot();

        // 1. Exact stream URL resolution with fallbacks and validation
        var stResolved = new RadioStation
        {
            StationUuid = "st-1",
            Name = "Radio Beograd 1",
            Url = "http://primary.example.rs/rb1.pls",
            UrlResolved = "  https://stream.rts.rs/rb1.mp3  "
        };
        Assert.Equal("https://stream.rts.rs/rb1.mp3", StationShareService.TryResolveCopyableStreamUrl(stResolved));

        var stPrimary = new RadioStation
        {
            StationUuid = "st-2",
            Name = "Naxi Radio",
            Url = "https://naxi128.streaming.rs:9152/;"
        };
        Assert.Equal("https://naxi128.streaming.rs:9152/;", StationShareService.TryResolveCopyableStreamUrl(stPrimary));

        var stBackup = new RadioStation
        {
            StationUuid = "st-3",
            Name = "Backup FM",
            Url = "",
            UrlResolved = "",
            BackupUrl1 = "https://backup1.example.com/live.aac"
        };
        Assert.Equal("https://backup1.example.com/live.aac", StationShareService.TryResolveCopyableStreamUrl(stBackup));

        var stInvalid = new RadioStation { StationUuid = "st-bad", Name = "Bad", Url = "ftp://bad.example.com" };
        Assert.Null(StationShareService.TryResolveCopyableStreamUrl(stInvalid));

        var stRecording = new RadioStation { StationUuid = "recording-1", Name = "Rec", Url = "https://example.com/r.mp3" };
        Assert.Null(StationShareService.TryResolveCopyableStreamUrl(stRecording));

        // 2. Shortcut Ctrl+Shift+C resolves cleanly and does not conflict with Orca
        var defaults = AppSettings.CreateDefaultShortcuts();
        Assert.Equal("Ctrl+Shift+C", defaults[ShortcutActionNames.CopyStreamUrl]);
        var svc = new ShortcutService();
        svc.LoadFromMap(defaults);
        Assert.Equal(ShortcutActionNames.CopyStreamUrl, svc.FindAction(ShortcutModifiers.Control | ShortcutModifiers.Shift, "C"));

        // 3. MainWindow wires accessible GTK 4 station context menu (Menu / Shift+F10 / right-click) & app.copy-stream-url
        var mainWinCs = File.ReadAllText(Path.Combine(root, "Source", "DareWorldRadio.Linux", "UI", "MainWindow.cs"));
        Assert.Contains("AttachStationContextMenu", mainWinCs);
        Assert.Contains("app.copy-stream-url", mainWinCs);
        Assert.Contains("F10", mainWinCs);
        Assert.Contains("\"Menu\"", mainWinCs);

        // 4. All 27 locales have unified Copy URL labels & messages
        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_467_copy_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir);
            var log = new LogService(paths);
            var loc = new LocalizationService(paths, log, Path.Combine(root, "Localization"));

            foreach (var lang in LocalizationService.SupportedLanguages)
            {
                loc.SetLanguage(lang.Code);
                Assert.False(string.IsNullOrWhiteSpace(loc["Btn_CopyUrl"]));
                Assert.False(string.IsNullOrWhiteSpace(loc["Msg_StreamUrlCopied"]));
                Assert.False(string.IsNullOrWhiteSpace(loc["Msg_StreamUrlCopiedGeneric"]));
                Assert.False(string.IsNullOrWhiteSpace(loc["Msg_StreamUrlUnavailable"]));
                Assert.Contains("4.7.1", loc["App_Version"]);
            }

            loc.SetLanguage("sr-Latn");
            Assert.Equal("Kopiraj URL adresu", loc["Btn_CopyUrl"]);

            loc.SetLanguage("sr-Cyrl");
            Assert.Equal("Копирај URL адресу", loc["Btn_CopyUrl"]);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void Version470_WhatsNewPerSectionCopy_IsAlignedWithWindowsAndAndroid()
    {
        var root = FindRepoRoot();
        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_470_wn_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir);
            var log = new LogService(paths);
            var loc = new LocalizationService(paths, log, Path.Combine(root, "Localization"));
            loc.SetLanguage("sr-Latn");

            var vh = new VersionHistoryService(log);
            var list = vh.BuildDisplayList(loc, VersionPlatformFilter.All);
            Assert.NotEmpty(list);
            var v470 = Assert.Single(list, i => i.Version == "4.7.0");
            Assert.NotEmpty(v470.Sections);

            // Bucketing parity: improved maps to changed (matching Windows & Android)
            Assert.Equal("added", VersionHistoryService.NormalizeToFourSectionBucket("added"));
            Assert.Equal("fixed", VersionHistoryService.NormalizeToFourSectionBucket("fixed"));
            Assert.Equal("changed", VersionHistoryService.NormalizeToFourSectionBucket("improved"));
            Assert.Equal("changed", VersionHistoryService.NormalizeToFourSectionBucket("changed"));
            Assert.Equal("changed", VersionHistoryService.NormalizeToFourSectionBucket("optimizations"));
            Assert.Equal("removed", VersionHistoryService.NormalizeToFourSectionBucket("removed"));

            var addedSec = Assert.Single(v470.Sections, s => s.SectionKey == "added");
            Assert.Equal("Šta je novo", addedSec.Heading);
            Assert.Equal("Kopiraj", addedSec.CopyButtonText);
            Assert.Contains("4.7.0", addedSec.CopyButtonAccessibleName);
            Assert.Contains("Dare World Radio 4.7.0", addedSec.CopyText);
            Assert.Equal(v470.CopyAddedSectionText, addedSec.CopyText);

            var v230 = Assert.Single(list, i => i.Version == "2.3.0");
            Assert.True(v230.HasRemovedSection);
            var removedSec = Assert.Single(v230.Sections, s => s.SectionKey == "removed");
            Assert.Equal("Šta je uklonjeno", removedSec.Heading);
            Assert.Equal("Kopiraj", removedSec.CopyButtonText);

            // Verify all 27 locales have 4.7.0 keys and current App_Version 4.7.1
            foreach (var lang in LocalizationService.SupportedLanguages)
            {
                loc.SetLanguage(lang.Code);
                Assert.False(string.IsNullOrWhiteSpace(loc["WhatsNew_Btn_Copy"]));
                Assert.False(string.IsNullOrWhiteSpace(loc["WhatsNew_Btn_CopySectionRemoved"]));
                Assert.False(string.IsNullOrWhiteSpace(loc["WhatsNew_Msg_SectionCopied"]));
                Assert.Equal("4.7.1", loc["App_Version"]);
            }

            // Verify Tab 13 and AppDialogs wire PopulateWhatsNewDetailsBox
            var tabsCs = File.ReadAllText(Path.Combine(root, "Source", "DareWorldRadio.Linux", "UI", "Tabs", "SettingsTabs1To15.cs"));
            var dialogsCs = File.ReadAllText(Path.Combine(root, "Source", "DareWorldRadio.Linux", "UI", "Dialogs", "AppDialogs.cs"));
            Assert.Contains("PopulateWhatsNewDetailsBox", tabsCs);
            Assert.Contains("PopulateWhatsNewDetailsBox", dialogsCs);
            Assert.Contains("CopyButtonAccessibleName", dialogsCs);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void Version471_SingleFavoriteAndAutoSkip_WorkIdenticallyToWindowsAndAndroid()
    {
        static RadioStation Mk(string uuid, string name, string url) => new()
        {
            StationUuid = uuid,
            Name = name,
            Url = url,
            UrlResolved = url,
            Country = "Bosnia and Herzegovina",
            LastCheckOk = true
        };

        var avaz = Mk("fav-avaz", "AVAZ Radio", "https://stream.avaz.ba/live");
        var cat1 = Mk("cat-1", "Radio Beograd 1", "https://stream.rts.rs/rb1");
        var cat2 = Mk("cat-2", "BN Radio", "https://stream.radiobn.net/live");
        var catalog = new List<RadioStation> { avaz, cat1, cat2 };

        // Single favorite Next transitions to catalog instead of staying stuck on AVAZ Radio
        var step1 = PlaybackQueueNavigator.ResolveAdjacentStation(
            step: +1, currentStation: avaz, selectedStation: avaz,
            isPlayingFavoritesQueue: true, isInFavoritesSection: true,
            allFavorites: [avaz], activePlaybackQueue: [avaz],
            sectionList: [avaz], catalogFallback: catalog);
        Assert.Equal("cat-1", step1.TargetStation?.StationUuid);
        Assert.True(step1.SwitchedFromSingleFavoriteToCatalog);
        Assert.False(step1.IsFavoritesQueue);

        // Second Next stays in catalog and advances to cat-2
        var step2 = PlaybackQueueNavigator.ResolveAdjacentStation(
            step: +1, currentStation: step1.TargetStation, selectedStation: step1.TargetStation,
            isPlayingFavoritesQueue: step1.IsFavoritesQueue, isInFavoritesSection: true,
            allFavorites: [avaz], activePlaybackQueue: step1.UpdatedQueue,
            sectionList: [avaz], catalogFallback: catalog);
        Assert.Equal("cat-2", step2.TargetStation?.StationUuid);

        // AutoSkipCoordinator: offline, non-skippable error, catalog fallback, loop limit, reset
        var coord = new AutoSkipCoordinator(maxConsecutiveSkips: 2);
        Assert.Equal(AutoSkipDecision.Disabled, coord.TryBeginAutoSkip(false, true, "Err_StreamUnavailable", avaz));
        Assert.Equal(AutoSkipDecision.Offline, coord.TryBeginAutoSkip(true, false, "Err_StreamUnavailable", avaz));
        Assert.Equal(AutoSkipDecision.NonSkippableError, coord.TryBeginAutoSkip(true, true, "Err_NoInternet", avaz));
        Assert.Equal(AutoSkipDecision.Proceed, coord.TryBeginAutoSkip(true, true, "Err_ConnectionTimeout", avaz));

        var pick = coord.SelectNextCandidate(avaz, isPlayingFavoritesQueue: true, preferredQueue: [avaz], catalogFallback: catalog);
        Assert.Equal("cat-1", pick.TargetStation?.StationUuid);
        Assert.True(pick.UsedCatalogFallback);
        coord.EndSkipAttempt();

        Assert.Equal(AutoSkipDecision.Proceed, coord.TryBeginAutoSkip(true, true, "Err_StreamUnavailable", cat1));
        coord.EndSkipAttempt();
        Assert.Equal(AutoSkipDecision.LimitReached, coord.TryBeginAutoSkip(true, true, "Err_StreamUnavailable", cat2));
    }

    [Fact]
    public void Version471_LinuxPackagingAndCrossRepoAlignmentAreComplete()
    {
        var root = FindRepoRoot();
        Assert.Equal("4.7.1", LicenseContentProvider.AppVersion);

        // Verify precise packaging scripts & distro recipes exist
        Assert.True(File.Exists(Path.Combine(root, "Installer", "build-deb.sh")));
        Assert.True(File.Exists(Path.Combine(root, "Installer", "build-rpm.sh")));
        Assert.True(File.Exists(Path.Combine(root, "AppImage", "build-appimage.sh")));
        Assert.True(File.Exists(Path.Combine(root, "Portable", "build-portable.sh")));
        Assert.True(File.Exists(Path.Combine(root, "Installer", "PKGBUILD")));
        Assert.True(File.Exists(Path.Combine(root, "Installer", "org.daresoftware.DareWorldRadioLinux.yml")));
        Assert.True(File.Exists(Path.Combine(root, "AGENTS.md")));

        // Verify RPM asset classification and trusted URL validation
        Assert.Equal(
            ReleaseAssetKind.LinuxRpm,
            GitHubDownloadStatsService.ClassifyAsset("Dare-World-Radio-Linux-4.7.1-1.x86_64.rpm", "Linux"));
        Assert.True(UpdateService.IsTrustedOfficialDownloadUrl(
            "https://github.com/daretadija-code/dare-world-radio-linux/releases/download/v4.7.1/Dare-World-Radio-Linux-4.7.1-1.x86_64.rpm"));

        // Verify all 27 locales include the new 4.7.1 navigation & auto-skip keys
        var tmpDir = Path.Combine(Path.GetTempPath(), $"dwr_test_471_loc_{Guid.NewGuid():N}");
        try
        {
            var paths = new AppPaths(tmpDir);
            var log = new LogService(paths);
            var loc = new LocalizationService(paths, log, Path.Combine(root, "Localization"));
            foreach (var lang in LocalizationService.SupportedLanguages)
            {
                loc.SetLanguage(lang.Code);
                Assert.True(loc.HasKey("Msg_SingleFavoriteSwitchedToCatalog"), $"Missing key in {lang.Code}");
                Assert.True(loc.HasKey("Msg_AutoSkippingBrokenStation"), $"Missing key in {lang.Code}");
                Assert.True(loc.HasKey("Msg_AutoSkipStoppedLimit"), $"Missing key in {lang.Code}");
                Assert.True(loc.HasKey("Msg_AutoSkipNoWorkingStation"), $"Missing key in {lang.Code}");
            }
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }
}
