// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Text;
using System.Text.Json;
using DareWorldRadio.Linux.Services;
using DareWorldRadio.Linux.UI.Dialogs;
using DareWorldRadio.Models;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.UI.Tabs;

/// <summary>
/// Builds Tabs 16..30 of Dare World Radio Linux 4.6.5 Settings:
/// 16. Import & Export, 17. Menu Layout & Style, 18. Alarm & Timer, 19. Notifications,
/// 20. Community & About, 21. Favorites & Collections, 22. Audio Devices & Sound,
/// 23. Personalization, 24. Network & Connection Quality, 25. Audio Output & Volume Control,
/// 26. Background Operation & Power, 27. Storage, Cache & Space,
/// 28. Cross-Device Data Transfer, 29. Privacy & Permissions, 30. Diagnostics & Reporting.
/// </summary>
public sealed class SettingsTabs16To30
{
    private readonly Gtk.Window _owner;
    private readonly AppServices _services;
    private readonly AppSettings _draft;
    private readonly Gtk.Label _statusLabel;
    private readonly Action _saveAction;

    public SettingsTabs16To30(Gtk.Window owner, AppServices services, AppSettings draft, Gtk.Label statusLabel, Action saveAction)
    {
        _owner = owner;
        _services = services;
        _draft = draft;
        _statusLabel = statusLabel;
        _saveAction = saveAction;
    }

    public Gtk.Widget BuildTab(int tabIndex) => tabIndex switch
    {
        16 => BuildTab16ImportExport(),
        17 => BuildTab17MenuLayout(),
        18 => BuildTab18AlarmTimer(),
        19 => BuildTab19Notifications(),
        20 => BuildTab20CommunityAbout(),
        21 => BuildTab21FavoritesCollections(),
        22 => BuildTab22AudioDevicesSound(),
        23 => BuildTab23Personalization(),
        24 => BuildTab24NetworkQuality(),
        25 => BuildTab25AudioOutputRouting(),
        26 => BuildTab26BackgroundPower(),
        27 => BuildTab27StorageCache(),
        28 => BuildTab28DataTransfer(),
        29 => BuildTab29PrivacyPermissions(),
        30 => BuildTab30DiagnosticsReporting(),
        _ => GtkBuilders.CreateVBox(8, 12)
    };

    // 16. IMPORT & EXPORT
    private Gtk.Widget BuildTab16ImportExport()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"16. {loc["Settings_Cat_ImportExport"]}"));

        var statusLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);
        var row = GtkBuilders.CreateHBox(8);
        row.Append(GtkBuilders.CreateButton("Export Favorites (JSON)", async () =>
        {
            var path = Path.Combine(_services.Paths.DataDirectory, $"dare_favorites_{DateTime.Now:yyyyMMdd_HHmm}.json");
            var favs = await _services.Database.GetFavoritesAsync();
            var cats = await _services.Database.GetFavoriteCategoriesAsync();
            File.WriteAllText(path, FavoritesTransferService.ExportToJson(cats, favs), Encoding.UTF8);
            GtkBuilders.RunOnMainThread(() => { statusLbl.SetText($"Exported favorites to {path}"); SetStatus(statusLbl.GetText()); });
        }, cssClass: "dwr-primary-btn"));

        row.Append(GtkBuilders.CreateButton("Export Settings Backup", () =>
        {
            var path = Path.Combine(_services.Paths.DataDirectory, $"dare_settings_backup_{DateTime.Now:yyyyMMdd_HHmm}.json");
            File.WriteAllText(path, JsonSerializer.Serialize(_draft, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
            statusLbl.SetText($"Settings backup saved to {path}");
            SetStatus(statusLbl.GetText());
        }));
        row.Append(GtkBuilders.CreateButton("Cloud Sync", () => AppDialogs.ShowCloudSyncDialog(_owner, _services)));
        box.Append(row);
        box.Append(statusLbl);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Ie_SkipDup"], _draft.ImportSkipDuplicates, v => _draft.ImportSkipDuplicates = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Ie_ExportCats"], _draft.ExportIncludeCategories, v => _draft.ExportIncludeCategories = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Ie_ExportMeta"], _draft.ExportIncludeExtendedMetadata, v => _draft.ExportIncludeExtendedMetadata = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Ie_BackupBefore"], _draft.BackupBeforeSettingsImport, v => _draft.BackupBeforeSettingsImport = v));
        box.Append(v464);

        return box;
    }

    // 17. MENU LAYOUT & STYLE
    private Gtk.Widget BuildTab17MenuLayout()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"17. {loc["Settings_Cat_MenuLayout"]}"));

        var layouts = Enum.GetNames<MenuLayoutMode>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["MenuLayout_Title"], layouts, (int)_draft.MenuLayoutMode, idx => _draft.MenuLayoutMode = (MenuLayoutMode)idx));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Menu_NavCounts"], _draft.ShowNavItemCounts, v => _draft.ShowNavItemCounts = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Menu_StatusBar"], _draft.ShowBottomStatusBar, v => _draft.ShowBottomStatusBar = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Menu_HomeCards"], _draft.ShowHomeQuickCards, v => _draft.ShowHomeQuickCards = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Menu_SyncBtn"], _draft.ShowSyncButtonInToolbar, v => _draft.ShowSyncButtonInToolbar = v));
        box.Append(v464);

        return box;
    }

    // 18. ALARM & TIMER
    private Gtk.Widget BuildTab18AlarmTimer()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"18. {loc["Settings_Cat_AlarmTimer"]}"));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_DefaultSleepTimer"], 5, 240, 5, _draft.DefaultSleepTimerMinutes, " min", v => _draft.DefaultSleepTimerMinutes = (int)Math.Round(v)));

        var actions = Enum.GetNames<TimerEndAction>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_SleepEndAction"], actions, (int)_draft.SleepTimerEndAction, idx => _draft.SleepTimerEndAction = (TimerEndAction)idx));
        box.Append(GtkBuilders.CreateDropDownRow("Scheduled Recording End Action", actions, (int)_draft.ScheduledRecordingEndAction, idx => _draft.ScheduledRecordingEndAction = (TimerEndAction)idx));
        box.Append(GtkBuilders.CreateCheck(loc["Set_FadeOutSleep"], _draft.FadeOutBeforeSleepTimer, v => _draft.FadeOutBeforeSleepTimer = v));

        box.Append(GtkBuilders.CreateButton(loc["Shortcut_OpenScheduledRecordings"], () =>
            AppDialogs.ShowScheduledRecordingsDialog(_owner, _services, _services.Player.CurrentStation), cssClass: "dwr-primary-btn"));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Timer_AnnounceRem"], _draft.AnnounceSleepTimerRemaining, v => _draft.AnnounceSleepTimerRemaining = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Timer_StopRec"], _draft.StopRecordingOnSleepTimer, v => _draft.StopRecordingOnSleepTimer = v));
        box.Append(v464);

        return box;
    }

    // 19. NOTIFICATIONS
    private Gtk.Widget BuildTab19Notifications()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"19. {loc["Settings_Cat_Notifications"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_TrayNotifications"], _draft.TrayNotificationsEnabled, v => _draft.TrayNotificationsEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_SongInTrayTooltip"], _draft.ShowSongInTrayTooltip, v => _draft.ShowSongInTrayTooltip = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_NotifyStreamError"], _draft.NotifyOnStreamError, v => _draft.NotifyOnStreamError = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AccessibleNotifications"], _draft.AccessibleNotificationsEnabled, v => _draft.AccessibleNotificationsEnabled = v));

        box.Append(GtkBuilders.CreateButton("Test Linux Desktop & Orca Notification", () =>
        {
            _services.Notifications.Notify("Dare World Radio Linux 4.6.5", "Freedesktop desktop & Orca notification test succeeded.");
            SetStatus("Test notification sent.");
        }, cssClass: "dwr-primary-btn"));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Notif_CloudSync"], _draft.NotifyOnCloudSyncComplete, v => _draft.NotifyOnCloudSyncComplete = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Notif_SchedRec"], _draft.NotifyOnScheduledRecording, v => _draft.NotifyOnScheduledRecording = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Notif_CatUpd"], _draft.NotifyOnCatalogUpdate, v => _draft.NotifyOnCatalogUpdate = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Notif_Silent"], _draft.SilentNotificationsMode, v => _draft.SilentNotificationsMode = v));
        box.Append(v464);

        return box;
    }

    // 20. COMMUNITY & ABOUT
    private Gtk.Widget BuildTab20CommunityAbout()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"20. {loc["Settings_Cat_CommunityAbout"]}"));

        box.Append(GtkBuilders.CreateLabel(
            $"Dare World Radio Linux {LicenseContentProvider.AppVersion}\n" +
            $"Author: Darko Tadić (Dare Software)\n" +
            $"License: GNU GPL-3.0-only\n" +
            $"Linux Repo: https://github.com/daretadija-code/dare-world-radio-linux\n" +
            $"Email: {LicenseContentProvider.AuthorEmail} | Telegram: {LicenseContentProvider.AuthorTelegramUrl}",
            wrap: true));

        var row = GtkBuilders.CreateHBox(8);
        row.Append(GtkBuilders.CreateButton("Linux GitHub", () => LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialRepoUrl, _services.Log), cssClass: "dwr-primary-btn"));
        row.Append(GtkBuilders.CreateButton("Windows GitHub", () => LicenseContentProvider.TryOpenExternalUri("https://github.com/daretadija-code/dare-world-radio", _services.Log)));
        row.Append(GtkBuilders.CreateButton("Android GitHub", () => LicenseContentProvider.TryOpenExternalUri("https://github.com/daretadija-code/dare-world-radio-android", _services.Log)));
        row.Append(GtkBuilders.CreateButton("Telegram", () => LicenseContentProvider.TryOpenExternalUri(LicenseContentProvider.AuthorTelegramUrl, _services.Log)));
        row.Append(GtkBuilders.CreateButton(loc["Nav_License"], () =>
            AppDialogs.ShowMessage(_owner, _services, loc["Nav_License"], LicenseContentProvider.GetLicenseText(loc.CurrentLanguageCode))));
        box.Append(row);

        return box;
    }

    // 21. FAVORITES & COLLECTIONS
    private Gtk.Widget BuildTab21FavoritesCollections()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"21. {loc["Settings_Cat_FavoritesCollections"]}"));

        var sortModes = Enum.GetNames<FavoriteSortMode>();
        box.Append(GtkBuilders.CreateDropDownRow("Favorites Sort Order", sortModes, (int)_draft.FavoriteSortMode, idx => _draft.FavoriteSortMode = (FavoriteSortMode)idx));
        box.Append(GtkBuilders.CreateCheck(loc["Set_ConfirmRemoveFav"], _draft.ConfirmBeforeRemoveFavorite, v => _draft.ConfirmBeforeRemoveFavorite = v));

        string newCollectionName = string.Empty;
        box.Append(GtkBuilders.CreateEntryRow("New Collection Name", newCollectionName, v => newCollectionName = v, "e.g. Balkan Folk, Jazz, News"));
        box.Append(GtkBuilders.CreateButton("Create Collection", async () =>
        {
            if (string.IsNullOrWhiteSpace(newCollectionName)) return;
            await _services.Database.AddFavoriteCategoryAsync(newCollectionName.Trim());
            GtkBuilders.RunOnMainThread(() => SetStatus($"Created favorite collection: {newCollectionName.Trim()}"));
        }, cssClass: "dwr-primary-btn"));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Fav_AutoSyncChange"], _draft.AutoSyncFavoritesOnChange, v => _draft.AutoSyncFavoritesOnChange = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Fav_AutoSyncStart"], _draft.AutoSyncFavoritesOnStartup, v => _draft.AutoSyncFavoritesOnStartup = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Fav_KeepDeleted30"], _draft.KeepDeletedFavorites30Days, v => _draft.KeepDeletedFavorites30Days = v));
        box.Append(v464);

        return box;
    }

    // 22. AUDIO DEVICES & SOUND (PIPEWIRE / PULSEAUDIO / ALSA)
    private Gtk.Widget BuildTab22AudioDevicesSound()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"22. {loc["Settings_Cat_AudioDevices"]}"));

        var devices = _services.Player.GetAvailableAudioOutputDevices();
        var devLabels = devices.Select(d => d.DisplayName).ToArray();
        var selDevIdx = Math.Max(0, devices.ToList().FindIndex(d => d.DeviceId.Equals(_draft.SelectedAudioDeviceId, StringComparison.OrdinalIgnoreCase)));
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_AudioOutputDevice"], devLabels, selDevIdx, idx =>
        {
            _draft.SelectedAudioDeviceId = devices[idx].DeviceId;
            _services.Player.SetAudioOutputDevice(_draft.SelectedAudioDeviceId);
        }));

        box.Append(GtkBuilders.CreateSliderRow(loc["Eq_Balance"], -100, 100, 5, _draft.StereoBalance, "%", v =>
        {
            _draft.StereoBalance = (int)Math.Round(v);
            _draft.Equalizer.Balance = _draft.StereoBalance;
            _services.EqualizerEngine.ApplyPerAppLinuxBalance(_draft.StereoBalance);
        }));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Aud_FollowDefault"], _draft.FollowSystemDefaultAudioDevice, v => _draft.FollowSystemDefaultAudioDevice = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Aud_Ducking"], _draft.AudioDuckingEnabled, v => _draft.AudioDuckingEnabled = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Aud_SoftLimiter"], _draft.HighVolumeSoftLimiter, v => _draft.HighVolumeSoftLimiter = v));
        box.Append(v464);

        return box;
    }

    // 23. PERSONALIZATION
    private Gtk.Widget BuildTab23Personalization()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"23. {loc["Settings_Cat_Personalization"]}"));

        string[] screens = ["Home", "Balkan", "AllStations", "Favorites", "Countries", "Popular", "RecentlyPlayed"];
        var scIdx = Math.Max(0, Array.IndexOf(screens, _draft.StartupScreen));
        box.Append(GtkBuilders.CreateDropDownRow("Startup Screen", screens, scIdx, idx => _draft.StartupScreen = screens[idx]));
        box.Append(GtkBuilders.CreateCheck("Remember Last Settings Tab", _draft.RememberLastSettingsTab, v => _draft.RememberLastSettingsTab = v));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Pers_ShowRecent"], _draft.ShowRecentOnHome, v => _draft.ShowRecentOnHome = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Pers_ShowFavorites"], _draft.ShowFavoritesOnHome, v => _draft.ShowFavoritesOnHome = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Pers_ShowNetworks"], _draft.ShowRadioNetworksOnHome, v => _draft.ShowRadioNetworksOnHome = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Pers_ShowStats"], _draft.ShowCatalogStatsOnHome, v => _draft.ShowCatalogStatsOnHome = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Pers_ConfirmClearHist"], _draft.ConfirmBeforeClearHistory, v => _draft.ConfirmBeforeClearHistory = v));
        box.Append(v464);

        return box;
    }

    // 24. NETWORK & CONNECTION QUALITY
    private Gtk.Widget BuildTab24NetworkQuality()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"24. {loc["Settings_Cat_NetworkQuality"]}"));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_StreamConnectTimeout"], 5, 30, 1, _draft.StreamConnectTimeoutSeconds, " s", v => _draft.StreamConnectTimeoutSeconds = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateSliderRow("Reconnect Delay (seconds)", 1, 30, 1, _draft.ReconnectDelaySeconds, " s", v => _draft.ReconnectDelaySeconds = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoReconnect"], _draft.AutoReconnect, v => _draft.AutoReconnect = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoFallback"], _draft.AutoFallbackStream, v => _draft.AutoFallbackStream = v));

        var netLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);
        box.Append(GtkBuilders.CreateButton("Run Network Connectivity Test", async () =>
        {
            netLbl.SetText("Testing GitHub HTTPS connectivity...");
            try
            {
                using var hc = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                using var resp = await hc.GetAsync("https://api.github.com/zen");
                var msg = $"HTTPS OK (HTTP {(int)resp.StatusCode})";
                GtkBuilders.RunOnMainThread(() => { netLbl.SetText(msg); SetStatus(msg); });
            }
            catch (Exception ex)
            {
                GtkBuilders.RunOnMainThread(() => { netLbl.SetText($"Offline / error: {ex.Message}"); SetStatus(netLbl.GetText()); });
            }
        }, cssClass: "dwr-primary-btn"));
        box.Append(netLbl);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Net_LowBandwidth"], _draft.LowBandwidthMode, v => _draft.LowBandwidthMode = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Net_AutoRedirect"], _draft.AutoResolvePlaylistRedirects, v => _draft.AutoResolvePlaylistRedirects = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Net_TrackData"], _draft.TrackSessionDataUsage, v => _draft.TrackSessionDataUsage = v));
        box.Append(v464);

        return box;
    }

    // 25. AUDIO OUTPUT & VOLUME CONTROL
    private Gtk.Widget BuildTab25AudioOutputRouting()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"25. {loc["Settings_Cat_AudioOutputRouting"]}"));
        box.Append(GtkBuilders.CreateLabel("Calibrated 4.6.5 clip-free perceptual volume curve (default 70%).", muted: true));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_DefaultVolume"], 0, 100, 5, _draft.DefaultVolume, "%", v => _draft.DefaultVolume = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateSliderRow("Volume Step (%)", 1, 20, 1, _draft.VolumeStepPercent, "%", v => _draft.VolumeStepPercent = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Out_SafeStartupCap"], _draft.SafeStartupVolumeCapEnabled, v => _draft.SafeStartupVolumeCapEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Out_SmoothMute"], _draft.SmoothMuteFadeEnabled, v => _draft.SmoothMuteFadeEnabled = v));

        box.Append(GtkBuilders.CreateButton("Reset Default Volume to 70% (4.6.5 Standard)", () =>
        {
            _draft.DefaultVolume = 70;
            _services.Player.SetVolume(70);
            SetStatus("Volume set to 70% (calibrated clip-free 4.6.5 default).");
        }));

        return box;
    }

    // 26. BACKGROUND OPERATION & POWER
    private Gtk.Widget BuildTab26BackgroundPower()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"26. {loc["Settings_Cat_BackgroundPower"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_StartWithLinux"], _draft.StartWithWindows, v => _draft.StartWithWindows = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_StartMinimized"], _draft.StartMinimized, v => _draft.StartMinimized = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoConnect"], _draft.AutoConnectLastStation, v => _draft.AutoConnectLastStation = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Bg_PreventSleepRec"], _draft.PreventSleepWhileRecording, v => _draft.PreventSleepWhileRecording = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Bg_AutoResumeWake"], _draft.AutoResumeAfterWake, v => _draft.AutoResumeAfterWake = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Bg_LowCpu"], _draft.LowCpuBackgroundMode, v => _draft.LowCpuBackgroundMode = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Bg_PauseBattery"], _draft.PauseOnLowBattery, v => _draft.PauseOnLowBattery = v));
        box.Append(GtkBuilders.CreateLabel($"Linux XDG Autostart path: {_services.Paths.AutostartDesktopFilePath}", muted: true));

        return box;
    }

    // 27. STORAGE, CACHE & SPACE
    private Gtk.Widget BuildTab27StorageCache()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"27. {loc["Settings_Cat_StorageCache"]}"));

        var summaryLbl = GtkBuilders.CreateLabel(BuildStorageBreakdown(), wrap: true);
        box.Append(summaryLbl);

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.Append(GtkBuilders.CreateButton("Refresh Storage Summary", () => summaryLbl.SetText(BuildStorageBreakdown()), cssClass: "dwr-primary-btn"));
        btnRow.Append(GtkBuilders.CreateButton("Open XDG Data Folder", () => LicenseContentProvider.TryOpenExternalUri(_services.Paths.DataDirectory, _services.Log)));
        btnRow.Append(GtkBuilders.CreateButton("Clean Temporary Cache", () =>
        {
            try
            {
                if (Directory.Exists(_services.Paths.UpdatesDirectory))
                {
                    foreach (var f in Directory.GetFiles(_services.Paths.UpdatesDirectory, "*.part")) File.Delete(f);
                }
                summaryLbl.SetText(BuildStorageBreakdown());
                SetStatus("Temporary cache cleaned safely.");
            }
            catch (Exception ex) { SetStatus(ex.Message); }
        }));
        box.Append(btnRow);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Store_AutoCleanTemp"], _draft.AutoCleanTempFiles, v => _draft.AutoCleanTempFiles = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Store_CacheFavicons"], _draft.CacheStationFavicons, v => _draft.CacheStationFavicons = v));
        v464.Append(GtkBuilders.CreateSliderRow("Log Retention (days)", 1, 90, 1, _draft.LogRetentionDays, " d", v => _draft.LogRetentionDays = (int)Math.Round(v)));
        box.Append(v464);

        return box;
    }

    // 28. CROSS-DEVICE DATA TRANSFER
    private Gtk.Widget BuildTab28DataTransfer()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"28. {loc["Settings_Cat_DataTransfer"]}"));
        box.Append(GtkBuilders.CreateLabel("Sync favorites and custom stations seamlessly between Dare World Radio Linux, Windows, and Android.", wrap: true));

        box.Append(GtkBuilders.CreateCheck(loc["Set464_Sync_IncludeCats"], _draft.SyncIncludeCategoriesAndCustom, v => _draft.SyncIncludeCategoriesAndCustom = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Sync_Deletions"], _draft.SyncDeletionsAcrossDevices, v => _draft.SyncDeletionsAcrossDevices = v));

        var row = GtkBuilders.CreateHBox(8);
        row.Append(GtkBuilders.CreateButton("Open Cloud Sync Dialog", () => AppDialogs.ShowCloudSyncDialog(_owner, _services), cssClass: "dwr-primary-btn"));
        row.Append(GtkBuilders.CreateButton("Export Universal Favorites File", async () =>
        {
            var path = Path.Combine(_services.Paths.DataDirectory, $"dare_universal_favorites_{DateTime.Now:yyyyMMdd}.json");
            var favs = await _services.Database.GetFavoritesAsync();
            var cats = await _services.Database.GetFavoriteCategoriesAsync();
            File.WriteAllText(path, FavoritesTransferService.ExportToJson(cats, favs), Encoding.UTF8);
            GtkBuilders.RunOnMainThread(() => SetStatus($"Exported to {path}"));
        }));
        box.Append(row);

        return box;
    }

    // 29. PRIVACY & PERMISSIONS
    private Gtk.Widget BuildTab29PrivacyPermissions()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"29. {loc["Settings_Cat_PrivacyPermissions"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_SaveHistory"], _draft.SaveListeningHistory, v => _draft.SaveListeningHistory = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_ConfirmRemoveFav"], _draft.ConfirmBeforeRemoveFavorite, v => _draft.ConfirmBeforeRemoveFavorite = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Perm_ConfirmLinks"], _draft.ConfirmBeforeExternalLinks, v => _draft.ConfirmBeforeExternalLinks = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Perm_StrictTokens"], _draft.StrictEncryptedTokenStorage, v => _draft.StrictEncryptedTokenStorage = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Perm_RestrictDiag"], _draft.RestrictDiagnosticMetadata, v => _draft.RestrictDiagnosticMetadata = v));
        box.Append(GtkBuilders.CreateLabel("Linux Security: settings.json and encrypted tokens use AES-256-GCM + POSIX 0600 owner-only permissions.", muted: true));

        box.Append(GtkBuilders.CreateButton("Sign Out Cloud Sync & Wipe Local Token", () =>
        {
            _services.CloudSync.SignOut();
            SetStatus("Cloud sync token wiped.");
        }, cssClass: "dwr-danger-btn"));

        return box;
    }

    // 30. DIAGNOSTICS & REPORTING
    private Gtk.Widget BuildTab30DiagnosticsReporting()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"30. {loc["Settings_Cat_DiagnosticsReporting"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set464_Diag_Verbose"], _draft.VerboseDiagnosticLogging, v => _draft.VerboseDiagnosticLogging = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set464_Diag_IncludeSync"], _draft.IncludeSyncStatusInDiagnostics, v => _draft.IncludeSyncStatusInDiagnostics = v));

        var diagView = Gtk.TextView.New();
        diagView.SetEditable(false);
        diagView.SetWrapMode(Gtk.WrapMode.Word);
        diagView.SetSizeRequest(-1, 200);
        GtkAccessibility.SetAccessibleName(diagView, loc["Settings_Cat_DiagnosticsReporting"]);
        diagView.GetBuffer().SetText(BuildDiagnosticReport(), -1);

        var row = GtkBuilders.CreateHBox(8);
        row.Append(GtkBuilders.CreateButton("Run Full Linux Self-Check", () =>
        {
            var report = BuildDiagnosticReport();
            diagView.GetBuffer().SetText(report, -1);
            SetStatus("Linux self-check complete.");
        }, cssClass: "dwr-primary-btn"));
        row.Append(GtkBuilders.CreateButton("Copy Diagnostic Report", () =>
        {
            GtkBuilders.CopyToClipboard(_owner, BuildDiagnosticReport());
            SetStatus("Diagnostic report copied to clipboard.");
        }));
        row.Append(GtkBuilders.CreateButton("Open Logs Folder", () =>
            LicenseContentProvider.TryOpenExternalUri(_services.Paths.LogsDirectory, _services.Log)));
        box.Append(row);
        box.Append(GtkBuilders.WrapInScroll(diagView));

        return box;
    }

    private string BuildStorageBreakdown()
    {
        long dbBytes = File.Exists(_services.Paths.DatabaseFilePath) ? new FileInfo(_services.Paths.DatabaseFilePath).Length : 0;
        return $"XDG Config: {_services.Paths.ConfigDirectory}\n" +
               $"XDG Data: {_services.Paths.DataDirectory}\n" +
               $"XDG Cache: {_services.Paths.CacheDirectory}\n" +
               $"Recordings: {_services.Recorder.GetEffectiveRecordingsDirectory()}\n" +
               $"SQLite Database Size: {dbBytes / (1024.0 * 1024.0):0.00} MB";
    }

    private string BuildDiagnosticReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Dare World Radio Linux {LicenseContentProvider.AppVersion}");
        sb.AppendLine($"OS: {Environment.OSVersion} | 64-bit: {Environment.Is64BitOperatingSystem} | .NET: {Environment.Version}");
        sb.AppendLine($"UI Toolkit: GTK 4 (GirCore.Gtk-4.0) — Native AT-SPI2 / Orca Accessibility");
        sb.AppendLine($"Language: {_services.Localization.CurrentLanguageCode} (27 supported)");
        sb.AppendLine($"Settings Tabs: {SettingsTabRegistry.ExpectedTabCount} active");
        sb.AppendLine($"Config Path: {_services.Paths.SettingsFilePath}");
        sb.AppendLine($"Database Path: {_services.Paths.DatabaseFilePath} (exists: {File.Exists(_services.Paths.DatabaseFilePath)})");
        sb.AppendLine($"Logs Path: {_services.Paths.LogsDirectory}");
        sb.AppendLine($"LibVLC Dir: {_services.Paths.LibVlcDirectory ?? "system default"}");
        return sb.ToString();
    }

    private void SetStatus(string text)
    {
        _statusLabel.SetText(text);
        GtkAccessibility.AnnounceToOrca(_owner, _statusLabel, text, assertive: false);
    }
}
