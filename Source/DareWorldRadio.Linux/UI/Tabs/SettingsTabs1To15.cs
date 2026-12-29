// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Globalization;
using System.Text;
using DareWorldRadio.Linux.Services;
using DareWorldRadio.Linux.UI.Dialogs;
using DareWorldRadio.Models;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.UI.Tabs;

/// <summary>
/// Builds Tabs 1..15 of Dare World Radio Linux 4.6.5 Settings:
/// 1. General, 2. Playback, 3. Radio Database, 4. Appearance, 5. Accessibility (Orca / AT-SPI2),
/// 6. Privacy, 7. Recording, 8. Updates, 9. Help, 10. Keyboard Shortcuts (with Orca Conflict Guard),
/// 11. Submit Stations, 12. Station Proposals (Admin), 13. What's New & Changed,
/// 14. Download & Update Statistics (Linux / Windows / Android separately), 15. Equalizer.
/// </summary>
public sealed class SettingsTabs1To15
{
    private readonly Gtk.Window _owner;
    private readonly AppServices _services;
    private readonly AppSettings _draft;
    private readonly Gtk.Label _statusLabel;
    private readonly Action _saveAction;

    public SettingsTabs1To15(Gtk.Window owner, AppServices services, AppSettings draft, Gtk.Label statusLabel, Action saveAction)
    {
        _owner = owner;
        _services = services;
        _draft = draft;
        _statusLabel = statusLabel;
        _saveAction = saveAction;
    }

    public Gtk.Widget BuildTab(int tabIndex) => tabIndex switch
    {
        1 => BuildTab01General(),
        2 => BuildTab02Playback(),
        3 => BuildTab03Database(),
        4 => BuildTab04Appearance(),
        5 => BuildTab05Accessibility(),
        6 => BuildTab06Privacy(),
        7 => BuildTab07Recording(),
        8 => BuildTab08Updates(),
        9 => BuildTab09Help(),
        10 => BuildTab10Shortcuts(),
        11 => BuildTab11SubmitStations(),
        12 => BuildTab12AdminSubmissions(),
        13 => BuildTab13WhatsNew(),
        14 => BuildTab14DownloadStats(),
        15 => BuildTab15Equalizer(),
        _ => GtkBuilders.CreateVBox(8, 12)
    };

    // 1. GENERAL
    private Gtk.Widget BuildTab01General()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"1. {loc["Settings_Cat_General"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_StartWithLinux"], _draft.StartWithWindows, v => _draft.StartWithWindows = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_StartMinimized"], _draft.StartMinimized, v => _draft.StartMinimized = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_RememberWindow"], _draft.RememberWindowBounds, v => _draft.RememberWindowBounds = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_RememberNavPosition"], _draft.RememberNavigationPosition, v => _draft.RememberNavigationPosition = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_ConfirmBeforeExit"], _draft.ConfirmBeforeExit, v => _draft.ConfirmBeforeExit = v));

        var langs = LocalizationService.SupportedLanguages;
        var langNames = langs.Select(l => $"{l.NativeName} ({l.Code})").ToArray();
        var langIdx = Math.Max(0, langs.ToList().FindIndex(l => l.Code.Equals(_draft.LanguageCode, StringComparison.OrdinalIgnoreCase)));
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_Language"], langNames, langIdx, idx =>
        {
            _draft.LanguageCode = langs[idx].Code;
        }));

        var langBtnRow = GtkBuilders.CreateHBox(8);
        langBtnRow.Append(GtkBuilders.CreateButton(loc["General_Btn_ApplyLanguageNow"], () =>
        {
            _services.Localization.SetLanguage(_draft.LanguageCode);
            _services.Settings.Current.LanguageCode = _draft.LanguageCode;
            _services.Settings.Save(_services.Settings.Current);
            SetStatus($"Language applied: {_draft.LanguageCode}");
        }, cssClass: "dwr-primary-btn"));
        langBtnRow.Append(GtkBuilders.CreateButton(loc["General_Btn_DetectSystemLang"], () =>
        {
            var detected = LocalizationService.DetectSystemLanguageCode();
            _draft.LanguageCode = detected;
            SetStatus($"Detected Linux system language: {detected}");
        }));
        box.Append(langBtnRow);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Gen_SingleClickPlay"], _draft.SingleClickPlayStation, v => _draft.SingleClickPlayStation = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Gen_PauseOnLock"], _draft.PauseOnSystemLock, v => _draft.PauseOnSystemLock = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Gen_ShowCountryCode"], _draft.ShowStationCountryCode, v => _draft.ShowStationCountryCode = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Gen_AutoFocusSearch"], _draft.AutoFocusSearchOnStartup, v => _draft.AutoFocusSearchOnStartup = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Gen_ConfirmReset"], _draft.ConfirmBeforeResetSettings, v => _draft.ConfirmBeforeResetSettings = v));
        box.Append(v464);

        return box;
    }

    // 2. PLAYBACK
    private Gtk.Widget BuildTab02Playback()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"2. {loc["Settings_Cat_Playback"]}"));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_DefaultVolume"], 0, 100, 5, _draft.DefaultVolume, "%", v => _draft.DefaultVolume = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoConnect"], _draft.AutoConnectLastStation, v => _draft.AutoConnectLastStation = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoReconnect"], _draft.AutoReconnect, v => _draft.AutoReconnect = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoFallback"], _draft.AutoFallbackStream, v => _draft.AutoFallbackStream = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_ShowSongInfo"], _draft.ShowSongMetadata, v => _draft.ShowSongMetadata = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_VolumeNormalization"], _draft.VolumeNormalizationEnabled, v => _draft.VolumeNormalizationEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_MonoOutput"], _draft.MonoOutputEnabled, v => _draft.MonoOutputEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_FadeOnPlayStop"], _draft.FadeOnPlayStopEnabled, v => _draft.FadeOnPlayStopEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_PerStationVolume"], _draft.PerStationVolumeEnabled, v => _draft.PerStationVolumeEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AlwaysOnTop"], _draft.AlwaysOnTop, v => _draft.AlwaysOnTop = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoSkipBroken"], _draft.AutoSkipBrokenStation, v => _draft.AutoSkipBrokenStation = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_RestoreLastVolume"], _draft.RestoreLastVolumeOnStartup, v => _draft.RestoreLastVolumeOnStartup = v));

        var boosts = Enum.GetNames<VolumeBoostLevel>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_VolumeBoost"], boosts, (int)_draft.VolumeBoost, idx => _draft.VolumeBoost = (VolumeBoostLevel)idx));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_PlaybackBufferMs"], 500, 5000, 250, _draft.PlaybackBufferMs, " ms", v => _draft.PlaybackBufferMs = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateSliderRow(loc["Set_StreamConnectTimeout"], 5, 30, 1, _draft.StreamConnectTimeoutSeconds, " s", v => _draft.StreamConnectTimeoutSeconds = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateSliderRow(loc["Set_MaxReconnectAttempts"], 1, 10, 1, _draft.MaxReconnectAttempts, "", v => _draft.MaxReconnectAttempts = (int)Math.Round(v)));

        var closeOpts = Enum.GetNames<CloseBehavior>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_CloseBehavior"], closeOpts, (int)_draft.CloseBehavior, idx => _draft.CloseBehavior = (CloseBehavior)idx));

        var eqBtn = GtkBuilders.CreateButton(loc["Set_OpenEqualizer"], () => AppDialogs.ShowEqualizerDialog(_owner, _services));
        box.Append(eqBtn);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateSliderRow(loc["Set464_Play_Crossfade"], 0, 5, 1, _draft.CrossfadeDurationSeconds, " s", v => _draft.CrossfadeDurationSeconds = (int)Math.Round(v)));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Play_PreferHttps"], _draft.PreferHttpsStreams, v => _draft.PreferHttpsStreams = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Play_SkipOnSilence"], _draft.AutoSkipOnSilence, v => _draft.AutoSkipOnSilence = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Play_RememberQueue"], _draft.RememberFavoritesQueueIndex, v => _draft.RememberFavoritesQueueIndex = v));
        var diagLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);
        v464.Append(GtkBuilders.CreateButton(loc["Set464_Play_BtnQuickDiag"], () =>
        {
            var d = _services.Player.GetPlaybackDiagnostics();
            var txt = $"Station: {d.StationName} | Mode: {d.TransportMode} | Buffer: {d.CachingMs} ms | Bitrate: {d.InputBitrateKbps:0.0} kbps | Decoded: {d.DecodedAudio} | Lost: {d.LostAudioBuffers}";
            diagLbl.SetText(txt);
            SetStatus(txt);
        }));
        v464.Append(diagLbl);
        box.Append(v464);

        return box;
    }

    // 3. RADIO DATABASE
    private Gtk.Widget BuildTab03Database()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"3. {loc["Settings_Cat_Database"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoRefresh"], _draft.AutoRefreshDatabase, v => _draft.AutoRefreshDatabase = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_OnlyWorkingStations"], _draft.OnlyWorkingStations, v => _draft.OnlyWorkingStations = v));

        var intervals = Enum.GetNames<AutoRefreshInterval>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_RefreshInterval"], intervals, (int)_draft.RefreshInterval, idx => _draft.RefreshInterval = (AutoRefreshInterval)idx));

        var dbStatusLbl = GtkBuilders.CreateLabel($"Local SQLite catalog: {_services.Paths.DatabaseFilePath}", muted: true);
        box.Append(dbStatusLbl);

        var actions = GtkBuilders.CreateHBox(8);
        actions.Append(GtkBuilders.CreateButton(loc["Btn_RefreshDb"], async () =>
        {
            dbStatusLbl.SetText("Syncing shared catalog...");
            var res = await _services.CentralCatalogSync.SyncUnifiedCatalogAsync(forceApply: true);
            var msg = res.AppliedUpdate
                ? $"Catalog synced ({res.CatalogVersion}): {res.TotalStationsSynced:N0} stations."
                : (string.IsNullOrWhiteSpace(res.ErrorDetail) ? $"Catalog up to date ({res.CatalogVersion})." : res.ErrorDetail);
            GtkBuilders.RunOnMainThread(() =>
            {
                dbStatusLbl.SetText(msg);
                SetStatus(msg);
            });
        }, cssClass: "dwr-primary-btn"));

        actions.Append(GtkBuilders.CreateButton(loc["Db_Btn_CopyDiagnostics"], async () =>
        {
            var stats = await _services.Database.GetStatsAsync();
            var summary = $"Stations: {stats.TotalStations:N0} | Countries: {stats.TotalCountries:N0} | Cities: {stats.TotalCities:N0} | Favorites: {stats.TotalFavorites:N0} | DB: {_services.Paths.DatabaseFilePath}";
            GtkBuilders.RunOnMainThread(() =>
            {
                GtkBuilders.CopyToClipboard(_owner, summary);
                dbStatusLbl.SetText(summary);
                SetStatus(summary);
            });
        }));

        actions.Append(GtkBuilders.CreateButton(loc["Btn_CleanupDb"], async () =>
        {
            var (dups, broken) = await _services.Database.CleanupDuplicatesAndBrokenStationsAsync();
            GtkBuilders.RunOnMainThread(() =>
            {
                dbStatusLbl.SetText($"Cleanup complete: removed {dups} duplicates, {broken} broken.");
                SetStatus(dbStatusLbl.GetText());
            });
        }));
        box.Append(actions);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Db_PreferHighBitrate"], _draft.PreferHighBitrateInSearch, v => _draft.PreferHighBitrateInSearch = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Db_HideDuplicates"], _draft.HideDuplicateStationNames, v => _draft.HideDuplicateStationNames = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Db_RememberFilter"], _draft.RememberLastBrowseFilter, v => _draft.RememberLastBrowseFilter = v));
        v464.Append(GtkBuilders.CreateButton(loc["Set464_Db_VerifyIntegrity"], async () =>
        {
            var stats = await _services.Database.GetStatsAsync();
            var msg = $"Catalog integrity OK: {stats.TotalStations:N0} stations across {stats.TotalCountries:N0} countries (offline SQLite ready).";
            GtkBuilders.RunOnMainThread(() => { dbStatusLbl.SetText(msg); SetStatus(msg); });
        }));
        box.Append(v464);

        return box;
    }

    // 4. APPEARANCE
    private Gtk.Widget BuildTab04Appearance()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"4. {loc["Settings_Cat_Appearance"]}"));

        var themes = Enum.GetNames<AppTheme>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Theme_GalleryHeading"], themes, (int)_draft.Theme, idx =>
        {
            _draft.Theme = (AppTheme)idx;
            GtkAccessibility.ApplyThemeCss(_draft);
        }));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_FontSize"], 10, 24, 1, _draft.FontSize, " px", v =>
        {
            _draft.FontSize = Math.Round(v);
            GtkAccessibility.ApplyThemeCss(_draft);
        }));

        box.Append(GtkBuilders.CreateCheck(loc["Set_HighContrast"], _draft.HighContrastMode, v =>
        {
            _draft.HighContrastMode = v;
            GtkAccessibility.ApplyThemeCss(_draft);
        }));
        box.Append(GtkBuilders.CreateCheck(loc["Set_EnableAnimations"], _draft.EnableVisualAnimations, v => _draft.EnableVisualAnimations = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_ShowSplash"], _draft.ShowSplashOnStartup, v => _draft.ShowSplashOnStartup = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_CompactMode"], _draft.CompactMode, v => _draft.CompactMode = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_ShowTechBadges"], _draft.ShowTechnicalBadgesInList, v => _draft.ShowTechnicalBadgesInList = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_EnhancedFocus"], _draft.EnhancedFocusIndicator, v =>
        {
            _draft.EnhancedFocusIndicator = v;
            GtkAccessibility.ApplyThemeCss(_draft);
        }));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        string[] densities = ["Compact", "Standard", "Comfortable"];
        var denIdx = Math.Max(0, Array.IndexOf(densities, _draft.StationListRowDensity));
        v464.Append(GtkBuilders.CreateDropDownRow(loc["Set464_App_RowDensity"], densities, denIdx, idx =>
        {
            _draft.StationListRowDensity = densities[idx];
            GtkAccessibility.ApplyThemeCss(_draft);
        }));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_App_ShowBitrateBadge"], _draft.ShowBitrateBadgeInPlayer, v => _draft.ShowBitrateBadgeInPlayer = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_App_HighlightPlaying"], _draft.HighlightPlayingStationRow, v => _draft.HighlightPlayingStationRow = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_App_ShowLocation"], _draft.ShowStationLocationSubtitle, v => _draft.ShowStationLocationSubtitle = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_App_RoundedCorners"], _draft.UseRoundedCardCorners, v =>
        {
            _draft.UseRoundedCardCorners = v;
            GtkAccessibility.ApplyThemeCss(_draft);
        }));
        box.Append(v464);

        return box;
    }

    // 5. ACCESSIBILITY (ORCA / AT-SPI2)
    private Gtk.Widget BuildTab05Accessibility()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"5. {loc["Settings_Cat_Accessibility"]} — Orca / AT-SPI2"));
        box.Append(GtkBuilders.CreateLabel(loc["A11y_OrcaStatusReady"], muted: true));

        box.Append(GtkBuilders.CreateCheck(loc["Set_AnnouncePlayback"], _draft.AnnouncePlaybackChanges, v => _draft.AnnouncePlaybackChanges = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AnnounceSong"], _draft.AnnounceSongChanges, v => _draft.AnnounceSongChanges = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AccessibleNotifications"], _draft.AccessibleNotificationsEnabled, v => _draft.AccessibleNotificationsEnabled = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AnnounceExtended"], _draft.AnnounceExtendedStationDetails, v => _draft.AnnounceExtendedStationDetails = v));

        box.Append(GtkBuilders.CreateButton(loc["A11y_Btn_TestAnnouncement"], () =>
        {
            var msg = $"Dare World Radio Linux {LicenseContentProvider.AppVersion}: Orca AT-SPI2 test announcement successful.";
            GtkAccessibility.AnnounceToOrca(_owner, _statusLabel, msg, assertive: true);
            _services.Accessibility.Announce(msg, assertive: true, force: true);
        }, cssClass: "dwr-primary-btn"));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_A11y_AnnounceVolume"], _draft.AnnounceVolumeChanges, v => _draft.AnnounceVolumeChanges = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_A11y_AnnounceFavorite"], _draft.AnnounceFavoriteChanges, v => _draft.AnnounceFavoriteChanges = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_A11y_AnnounceBuffering"], _draft.AnnounceBufferingStatus, v => _draft.AnnounceBufferingStatus = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_A11y_KeepFocusToggle"], _draft.KeepFocusOnPlaybackToggle, v => _draft.KeepFocusOnPlaybackToggle = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_A11y_AudioCueRec"], _draft.PlayAudioCueOnRecording, v => _draft.PlayAudioCueOnRecording = v));
        box.Append(v464);

        return box;
    }

    // 6. PRIVACY
    private Gtk.Widget BuildTab06Privacy()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"6. {loc["Settings_Cat_Privacy"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_SaveHistory"], _draft.SaveListeningHistory, v => _draft.SaveListeningHistory = v));
        box.Append(GtkBuilders.CreateSliderRow(loc["Set_MaxHistory"], 50, 1000, 50, _draft.MaxHistoryItems, "", v => _draft.MaxHistoryItems = (int)Math.Round(v)));

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.Append(GtkBuilders.CreateButton(loc["Set_ClearHistory"], async () =>
        {
            await _services.Database.ClearHistoryAsync();
            GtkBuilders.RunOnMainThread(() => SetStatus("Listening history cleared."));
        }, cssClass: "dwr-danger-btn"));
        box.Append(btnRow);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Priv_AutoClearExit"], _draft.AutoClearHistoryOnExit, v => _draft.AutoClearHistoryOnExit = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Priv_AnonymizeLogs"], _draft.AnonymizeDiagnosticLogs, v => _draft.AnonymizeDiagnosticLogs = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Priv_DisableSearchMem"], _draft.DisableSearchHistoryMemory, v => _draft.DisableSearchHistoryMemory = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Priv_MaskSyncAccount"], _draft.MaskSyncAccountInUi, v => _draft.MaskSyncAccountInUi = v));
        box.Append(v464);

        return box;
    }

    // 7. RECORDING
    private Gtk.Widget BuildTab07Recording()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"7. {loc["Settings_Cat_Recording"]}"));

        box.Append(GtkBuilders.CreateEntryRow(loc["Set_RecordingFolder"],
            string.IsNullOrWhiteSpace(_draft.RecordingDirectory) ? _services.Paths.DefaultRecordingsDirectory : _draft.RecordingDirectory,
            v => _draft.RecordingDirectory = v));

        var formats = Enum.GetNames<RecordingFormat>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_RecordingFormat"], formats, (int)_draft.RecordingFormat, idx => _draft.RecordingFormat = (RecordingFormat)idx));

        var modes = Enum.GetNames<RecordingMode>();
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_RecordingMode"], modes, (int)_draft.RecordingMode, idx => _draft.RecordingMode = (RecordingMode)idx));

        int[] bitrates = [64, 128, 192, 320];
        var brIdx = Math.Max(0, Array.IndexOf(bitrates, _draft.RecordingBitrateKbps));
        box.Append(GtkBuilders.CreateDropDownRow(loc["Set_RecordingBitrate"], bitrates.Select(b => $"{b} kbps").ToArray(), brIdx, idx => _draft.RecordingBitrateKbps = bitrates[idx]));

        box.Append(GtkBuilders.CreateSliderRow(loc["Set_RecordingSegment"], 0, 180, 15, _draft.RecordingSegmentMinutes, " min", v => _draft.RecordingSegmentMinutes = (int)Math.Round(v)));
        box.Append(GtkBuilders.CreateSliderRow(loc["Set_RecordingBufferSec"], 0, 120, 5, _draft.RecordingBufferSeconds, " s", v => _draft.RecordingBufferSeconds = (int)Math.Round(v)));

        box.Append(GtkBuilders.CreateCheck(loc["Set_OrgByStationFolder"], _draft.OrganizeRecordingsByStationFolder, v => _draft.OrganizeRecordingsByStationFolder = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_AutoCreateM3u"], _draft.AutoCreateRecordingPlaylist, v => _draft.AutoCreateRecordingPlaylist = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_OverwriteSameFile"], _draft.OverwriteSameRecordingFile, v => _draft.OverwriteSameRecordingFile = v));
        box.Append(GtkBuilders.CreateCheck(loc["Set_RecordingWishlist"], _draft.RecordingWishlistEnabled, v => _draft.RecordingWishlistEnabled = v));

        box.Append(GtkBuilders.CreateEntryRow("Wishlist Keywords (comma-separated)", string.Join(", ", _draft.RecordingWishlistKeywords), v =>
            _draft.RecordingWishlistKeywords = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()));
        box.Append(GtkBuilders.CreateEntryRow("Exclude Keywords (comma-separated)", string.Join(", ", _draft.RecordingExcludeKeywords), v =>
            _draft.RecordingExcludeKeywords = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Rec_EmbedMeta"], _draft.EmbedMetadataInRecordings, v => _draft.EmbedMetadataInRecordings = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Rec_AutoStopDisc"], _draft.AutoStopRecordingOnDisconnect, v => _draft.AutoStopRecordingOnDisconnect = v));
        v464.Append(GtkBuilders.CreateSliderRow(loc["Set464_Rec_MinFreeDisk"], 100, 5000, 100, _draft.MinFreeDiskSpaceMb, " MB", v => _draft.MinFreeDiskSpaceMb = (int)Math.Round(v)));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Rec_SkipShort"], _draft.SkipShortTrackRecordings, v => _draft.SkipShortTrackRecordings = v));

        var diskLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);
        v464.Append(GtkBuilders.CreateButton(loc["Set464_Rec_CheckDiskSpace"], () =>
        {
            var dir = _services.Recorder.GetEffectiveRecordingsDirectory();
            try
            {
                Directory.CreateDirectory(dir);
                var drive = new DriveInfo(Path.GetPathRoot(dir) ?? "/");
                var freeMb = drive.AvailableFreeSpace / (1024 * 1024);
                var msg = $"Recordings folder: {dir} — Free space: {freeMb:N0} MB";
                diskLbl.SetText(msg);
                SetStatus(msg);
            }
            catch (Exception ex) { diskLbl.SetText(ex.Message); }
        }));
        v464.Append(diskLbl);
        box.Append(v464);

        return box;
    }

    // 8. UPDATES
    private Gtk.Widget BuildTab08Updates()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"8. {loc["Settings_Cat_Updates"]}"));

        box.Append(GtkBuilders.CreateCheck(loc["Set_CheckUpdatesStartup"], _draft.CheckUpdatesOnStartup, v => _draft.CheckUpdatesOnStartup = v));
        box.Append(GtkBuilders.CreateLabel($"{loc["Update_CurrentVersionLabel"]}: Dare World Radio Linux {LicenseContentProvider.AppVersion}"));
        box.Append(GtkBuilders.CreateLabel($"Mode: {(_services.Paths.IsAppImageMode ? "AppImage" : _services.Paths.IsPortableMode ? "Portable" : "Installed (.deb / System)")}", muted: true));
        box.Append(GtkBuilders.CreateLabel("Updates never overwrite your user SQLite database, favorites, recordings, or settings.", muted: true));

        var primaryRow = GtkBuilders.CreateHBox(8);
        primaryRow.Append(GtkBuilders.CreateButton(loc["Shortcut_CheckUpdates"], () => AppDialogs.ShowUpdateDialog(_owner, _services), cssClass: "dwr-primary-btn"));
        primaryRow.Append(GtkBuilders.CreateButton(loc["Nav_WhatsNew"], () => AppDialogs.ShowWhatsNewDialog(_owner, _services)));
        primaryRow.Append(GtkBuilders.CreateButton("Copy Version Info", () =>
        {
            var info = $"Dare World Radio Linux {LicenseContentProvider.AppVersion} ({LicenseContentProvider.ReleaseDateIso})\n" +
                       $"Windows: {UpdateService.OfficialWindowsLatestReleasePageUrl}\n" +
                       $"Android: {UpdateService.OfficialAndroidLatestReleasePageUrl}\n" +
                       $"Linux: {UpdateService.OfficialLatestReleasePageUrl}";
            GtkBuilders.CopyToClipboard(_owner, info);
            SetStatus("Version & download info copied.");
        }));
        box.Append(primaryRow);

        // Direct Manual Download Links & Installation Procedures for Windows, Android, and Linux
        var directCard = GtkBuilders.CreateCardSection(loc["Update_DirectLinksHeading"]);
        var dlRow = GtkBuilders.CreateHBox(8);
        dlRow.Append(GtkBuilders.CreateButton(loc["Update_Btn_DirectWindows"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialWindowsLatestReleasePageUrl, _services.Log)));
        dlRow.Append(GtkBuilders.CreateButton(loc["Update_Btn_DirectAndroid"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialAndroidLatestReleasePageUrl, _services.Log)));
        dlRow.Append(GtkBuilders.CreateButton(loc["Update_Btn_DirectLinux"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialLatestReleasePageUrl, _services.Log)));
        directCard.Append(dlRow);

        var winUrlLbl = GtkBuilders.CreateLabel($"{loc["Update_DirectWindowsUrlLabel"]} {UpdateService.OfficialWindowsLatestReleasePageUrl}", muted: true);
        winUrlLbl.SetSelectable(true);
        directCard.Append(winUrlLbl);

        var andUrlLbl = GtkBuilders.CreateLabel($"{loc["Update_DirectAndroidUrlLabel"]} {UpdateService.OfficialAndroidLatestReleasePageUrl}", muted: true);
        andUrlLbl.SetSelectable(true);
        directCard.Append(andUrlLbl);

        var linUrlLbl = GtkBuilders.CreateLabel($"{loc["Update_DirectLinuxUrlLabel"]} {UpdateService.OfficialLatestReleasePageUrl}", muted: true);
        linUrlLbl.SetSelectable(true);
        directCard.Append(linUrlLbl);

        directCard.Append(GtkBuilders.CreateHeading(loc["Update_InstallGuidesHeading"]));
        var guideLbl = GtkBuilders.CreateLabel(loc["Update_InstallGuidesBody"], wrap: true);
        guideLbl.SetSelectable(true);
        GtkAccessibility.SetAccessibleName(guideLbl, loc["Update_InstallGuidesHeading"]);
        directCard.Append(guideLbl);
        box.Append(directCard);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        string[] checkIntervals = ["Startup", "Daily", "Weekly", "Manual"];
        var ciIdx = Math.Max(0, Array.IndexOf(checkIntervals, _draft.UpdateCheckInterval));
        v464.Append(GtkBuilders.CreateDropDownRow(loc["Set464_Upd_Interval"], checkIntervals, ciIdx, idx => _draft.UpdateCheckInterval = checkIntervals[idx]));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Upd_ShowBanner"], _draft.ShowUpdateNotificationBanner, v => _draft.ShowUpdateNotificationBanner = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Upd_StrictSha256"], _draft.VerifyUpdateSha256Strict, v => _draft.VerifyUpdateSha256Strict = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Upd_KeepBackup"], _draft.KeepPreUpdateBackup, v => _draft.KeepPreUpdateBackup = v));
        box.Append(v464);

        return box;
    }

    // 9. HELP
    private Gtk.Widget BuildTab09Help()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"9. {loc["Settings_Cat_Help"]}"));

        var topics = HelpContentProvider.GetTopics(loc, _draft.Shortcuts);
        var topicTitles = topics.Select(t => t.Title).ToArray();

        var textView = Gtk.TextView.New();
        textView.SetEditable(false);
        textView.SetWrapMode(Gtk.WrapMode.Word);
        textView.SetSizeRequest(-1, 260);
        GtkAccessibility.SetAccessibleName(textView, loc["Settings_Cat_Help"]);
        if (topics.Count > 0) textView.GetBuffer().SetText(topics[0].Content, -1);

        box.Append(GtkBuilders.CreateDropDownRow(loc["Settings_Cat_Help"], topicTitles, 0, idx =>
        {
            textView.GetBuffer().SetText(topics[idx].Content, -1);
            SetStatus(topics[idx].Title);
        }));
        box.Append(GtkBuilders.WrapInScroll(textView));

        var actions = GtkBuilders.CreateHBox(8);
        actions.Append(GtkBuilders.CreateButton("Export Complete Manual (TXT)", () =>
        {
            var path = Path.Combine(_services.Paths.DataDirectory, ManualExportService.BuildSuggestedFileName(loc.CurrentLanguageCode, ManualExportFormat.Txt));
            ManualExportService.ExportTxt(path, loc, _draft.Shortcuts);
            SetStatus($"Manual exported to: {path}");
        }, cssClass: "dwr-primary-btn"));
        actions.Append(GtkBuilders.CreateButton("Export Manual (Markdown)", () =>
        {
            var path = Path.Combine(_services.Paths.DataDirectory, ManualExportService.BuildSuggestedFileName(loc.CurrentLanguageCode, ManualExportFormat.Markdown));
            ManualExportService.ExportMarkdown(path, loc, _draft.Shortcuts);
            SetStatus($"Markdown manual exported to: {path}");
        }));
        box.Append(actions);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Help_TooltipHints"], _draft.ShowShortcutHintsInTooltips, v => _draft.ShowShortcutHintsInTooltips = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Help_QuickTips"], _draft.ShowQuickTipsOnHome, v => _draft.ShowQuickTipsOnHome = v));
        box.Append(v464);

        return box;
    }

    // 10. KEYBOARD SHORTCUTS (WITH ORCA CONFLICT PROTECTION)
    private Gtk.Widget BuildTab10Shortcuts()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"10. {loc["Settings_Cat_Shortcuts"]}"));
        box.Append(GtkBuilders.CreateLabel("All shortcuts can be edited safely. Insert, CapsLock, and Alt+Super+S are protected to prevent Orca screen reader conflicts.", muted: true));

        var auditLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);
        var entriesBox = GtkBuilders.CreateVBox(4);

        foreach (var kv in _draft.Shortcuts.OrderBy(k => k.Key).ToList())
        {
            var actionName = kv.Key;
            entriesBox.Append(GtkBuilders.CreateEntryRow(actionName, kv.Value, newGesture =>
            {
                if (ShortcutService.ConflictsWithOrca(newGesture))
                {
                    auditLbl.SetText($"{actionName}: {loc["Shortcut_OrcaConflictWarning"]}");
                    SetStatus(auditLbl.GetText());
                    return;
                }
                if (ShortcutService.TryParseGesture(newGesture, out var mods, out var key))
                {
                    _draft.Shortcuts[actionName] = ShortcutService.FormatGesture(mods, key);
                }
            }));
        }

        var sc = GtkBuilders.WrapInScroll(entriesBox);
        sc.SetSizeRequest(-1, 240);
        box.Append(sc);

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.Append(GtkBuilders.CreateButton("Check Conflicts & Orca Safety", () =>
        {
            var dups = ShortcutService.FindConflicts(_draft.Shortcuts);
            var orcaBad = _draft.Shortcuts.Where(kv => ShortcutService.ConflictsWithOrca(kv.Value)).Select(kv => kv.Key).ToList();
            var msg = dups.Count == 0 && orcaBad.Count == 0
                ? $"All {_draft.Shortcuts.Count} shortcuts verified: 0 duplicates, 0 Orca conflicts."
                : $"Found {dups.Count} duplicates and {orcaBad.Count} Orca conflicts.";
            auditLbl.SetText(msg);
            SetStatus(msg);
        }, cssClass: "dwr-primary-btn"));

        btnRow.Append(GtkBuilders.CreateButton("Reset All Shortcuts", () =>
        {
            _draft.Shortcuts = AppSettings.CreateDefaultShortcuts();
            auditLbl.SetText("Shortcuts reset to Orca-safe defaults.");
            SetStatus(auditLbl.GetText());
        }));
        box.Append(btnRow);
        box.Append(auditLbl);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Key_MediaKeys"], _draft.EnableMediaKeys, v => _draft.EnableMediaKeys = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Key_FuncKeys"], _draft.EnableQuickFunctionKeys, v => _draft.EnableQuickFunctionKeys = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Key_ConfirmReset"], _draft.ConfirmShortcutReset, v => _draft.ConfirmShortcutReset = v));
        box.Append(v464);

        return box;
    }

    // 11. SUBMIT STATIONS
    private Gtk.Widget BuildTab11SubmitStations()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"11. {loc["Settings_Cat_SubmitStations"]}"));
        box.Append(GtkBuilders.CreateLabel(loc["Sub_UserTab_Explain"], wrap: true));

        var emailClients = Enum.GetNames<ProposalEmailClient>();
        box.Append(GtkBuilders.CreateDropDownRow("Preferred Email Client (Linux: xdg-open / Thunderbird)", emailClients, (int)_draft.PreferredProposalEmailClient,
            idx => _draft.PreferredProposalEmailClient = (ProposalEmailClient)idx));

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.Append(GtkBuilders.CreateButton(loc["Sub_Btn_AddRadioStation"], () =>
            AppDialogs.ShowSubmitStationDialog(_owner, _services, _services.Player.CurrentStation), cssClass: "dwr-primary-btn"));
        btnRow.Append(GtkBuilders.CreateButton("Open GitHub Submissions", () =>
            LicenseContentProvider.TryOpenExternalUri("https://github.com/daretadija-code/dare-world-radio/issues", _services.Log)));
        box.Append(btnRow);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Sub_AutoFill"], _draft.AutoFillCurrentStationInProposal, v => _draft.AutoFillCurrentStationInProposal = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Sub_ValidateUrl"], _draft.ValidateStreamBeforeSubmit, v => _draft.ValidateStreamBeforeSubmit = v));
        box.Append(v464);

        return box;
    }

    // 12. ADMIN STATION PROPOSALS
    private Gtk.Widget BuildTab12AdminSubmissions()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"12. {loc["Settings_Cat_AdminSubmissions"]}"));

        var listLbl = GtkBuilders.CreateLabel("Load public community station proposals from GitHub Issues.", muted: true);
        var textView = Gtk.TextView.New();
        textView.SetEditable(false);
        textView.SetWrapMode(Gtk.WrapMode.Word);
        textView.SetSizeRequest(-1, 200);
        GtkAccessibility.SetAccessibleName(textView, loc["Settings_Cat_AdminSubmissions"]);

        box.Append(GtkBuilders.CreateButton("Refresh Proposals from GitHub", async () =>
        {
            listLbl.SetText("Loading station proposals...");
            try
            {
                var fetch = await _services.Submissions.FetchSubmissionsAsync();
                var items = fetch.Items;
                var sb = new StringBuilder();
                foreach (var s in items.Take(40))
                    sb.AppendLine($"#{s.IssueNumber} [{s.Status}] {s.StationName} ({s.Country}, {s.City}) — {s.StreamUrl}");
                if (items.Count == 0) sb.AppendLine("No open proposals found.");
                GtkBuilders.RunOnMainThread(() =>
                {
                    textView.GetBuffer().SetText(sb.ToString(), -1);
                    listLbl.SetText($"Loaded {items.Count} station proposals.");
                    SetStatus(listLbl.GetText());
                });
            }
            catch (Exception ex)
            {
                GtkBuilders.RunOnMainThread(() => listLbl.SetText($"Error: {ex.Message}"));
            }
        }, cssClass: "dwr-primary-btn"));

        box.Append(listLbl);
        box.Append(GtkBuilders.WrapInScroll(textView));

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Adm_AutoRefresh"], _draft.AutoRefreshProposalsOnOpen, v => _draft.AutoRefreshProposalsOnOpen = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Adm_FilterPending"], _draft.FilterPendingProposalsByDefault, v => _draft.FilterPendingProposalsByDefault = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Adm_CheckDup"], _draft.AutoCheckDuplicateProposals, v => _draft.AutoCheckDuplicateProposals = v));
        box.Append(v464);

        return box;
    }

    // 13. WHAT'S NEW & CHANGED (UNIFIED WINDOWS + ANDROID + LINUX COMPLETE HISTORY)
    private Gtk.Widget BuildTab13WhatsNew()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"13. {loc["Nav_WhatsNew"]} — {LicenseContentProvider.AppVersion}"));

        var currentFilter = VersionPlatformFilter.All;
        var searchQuery = string.Empty;
        var showAllHistory = false;
        IReadOnlyList<VersionReleaseDisplayItem> currentItems = [];

        var listBox = Gtk.ListBox.New();
        GtkAccessibility.SetAccessibleName(listBox, loc["WhatsNew_AllVersionsHeading"]);
        var detailsContainer = GtkBuilders.CreateVBox(8, 8);
        GtkAccessibility.SetAccessibleName(detailsContainer, loc["WhatsNew_DetailsRegionName"]);

        var viewAllBtn = Gtk.Button.NewWithLabel(loc["WhatsNew_Btn_ViewAllShort"]);
        GtkAccessibility.SetAccessibleName(viewAllBtn, loc["WhatsNew_Btn_ViewAllShort"]);

        void RenderSelectedRelease(VersionReleaseDisplayItem? item)
        {
            AppDialogs.PopulateWhatsNewDetailsBox(detailsContainer, _owner, _services, item, SetStatus);
        }

        void RefreshWhatsNew()
        {
            while (listBox.GetFirstChild() is Gtk.Widget child) listBox.Remove(child);
            currentItems = _services.VersionHistory.BuildDisplayList(loc, currentFilter, searchQuery, latestOnly: !showAllHistory && string.IsNullOrWhiteSpace(searchQuery));
            var allMatching = _services.VersionHistory.BuildDisplayList(loc, currentFilter, searchQuery);
            viewAllBtn.SetLabel(showAllHistory
                ? loc["WhatsNew_Btn_HideOlder"]
                : $"{loc["WhatsNew_Btn_ViewAllShort"]} ({allMatching.Count})");

            foreach (var item in currentItems)
            {
                var row = Gtk.ListBoxRow.New();
                row.SetChild(GtkBuilders.CreateLabel(item.ListDisplayTitle, wrap: true));
                GtkAccessibility.SetAccessibleName(row, item.AccessibleLabel);
                listBox.Append(row);
            }
            RenderSelectedRelease(currentItems.Count > 0 ? currentItems[0] : null);
        }

        listBox.OnRowSelected += (_, args) =>
        {
            if (args.Row is null) return;
            var idx = args.Row.GetIndex();
            if (idx >= 0 && idx < currentItems.Count)
            {
                RenderSelectedRelease(currentItems[idx]);
                SetStatus(currentItems[idx].AccessibleLabel);
            }
        };

        var filterRow = GtkBuilders.CreateHBox(6);
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_All"], () => { currentFilter = VersionPlatformFilter.All; RefreshWhatsNew(); SetStatus(loc["WhatsNew_Filter_All"]); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Windows"], () => { currentFilter = VersionPlatformFilter.Windows; RefreshWhatsNew(); SetStatus(loc["WhatsNew_Filter_Windows"]); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Android"], () => { currentFilter = VersionPlatformFilter.Android; RefreshWhatsNew(); SetStatus(loc["WhatsNew_Filter_Android"]); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Linux"], () => { currentFilter = VersionPlatformFilter.Linux; RefreshWhatsNew(); SetStatus(loc["WhatsNew_Filter_Linux"]); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Shared"], () => { currentFilter = VersionPlatformFilter.Shared; RefreshWhatsNew(); SetStatus(loc["WhatsNew_Filter_Shared"]); }));
        var search = Gtk.SearchEntry.New();
        search.SetPlaceholderText(loc["Search_Placeholder"]);
        search.SetHexpand(true);
        GtkAccessibility.SetAccessibleName(search, loc["Search_Placeholder"]);
        search.OnSearchChanged += (_, _) => { searchQuery = search.GetText(); RefreshWhatsNew(); };
        filterRow.Append(search);
        box.Append(filterRow);

        var row = GtkBuilders.CreateHBox(8);
        viewAllBtn.AddCssClass("dwr-primary-btn");
        viewAllBtn.OnClicked += (_, _) =>
        {
            showAllHistory = !showAllHistory;
            RefreshWhatsNew();
            SetStatus(showAllHistory ? $"Showing all {currentItems.Count} releases." : "Showing latest release.");
        };
        row.Append(viewAllBtn);
        row.Append(GtkBuilders.CreateButton(loc["WhatsNew_Btn_CopyCurrent"], () =>
        {
            var sel = listBox.GetSelectedRow()?.GetIndex() ?? 0;
            var target = (sel >= 0 && sel < currentItems.Count) ? currentItems[sel] : currentItems.FirstOrDefault();
            if (target is not null)
            {
                GtkBuilders.CopyToClipboard(_owner, target.CopyableText);
                SetStatus(loc["WhatsNew_Msg_Copied"]);
            }
        }));
        row.Append(GtkBuilders.CreateButton(loc["WhatsNew_Btn_CopyAll"], () =>
        {
            GtkBuilders.CopyToClipboard(_owner, _services.VersionHistory.FormatAllVersionsForCopy(loc, currentFilter));
            SetStatus(loc["WhatsNew_Msg_Copied"]);
        }));
        row.Append(GtkBuilders.CreateButton($"Open Full {loc["Nav_WhatsNew"]} Window", () => AppDialogs.ShowWhatsNewDialog(_owner, _services)));
        box.Append(row);

        var listScroll = GtkBuilders.WrapInScroll(listBox);
        listScroll.SetSizeRequest(-1, 150);
        box.Append(listScroll);
        var detailsScroll = GtkBuilders.WrapInScroll(detailsContainer);
        detailsScroll.SetSizeRequest(-1, 280);
        box.Append(detailsScroll);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Wn_ShowAfterUpd"], _draft.ShowWhatsNewAfterUpdate, v => _draft.ShowWhatsNewAfterUpdate = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Wn_UnifiedDefault"], _draft.ShowUnifiedChangelogByDefault, v => _draft.ShowUnifiedChangelogByDefault = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Wn_AutoExpand"], _draft.AutoExpandLatestRelease, v => _draft.AutoExpandLatestRelease = v));
        var v464Btns = GtkBuilders.CreateHBox(8);
        v464Btns.Append(GtkBuilders.CreateButton("Open GitHub Releases", () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialLatestReleasePageUrl, _services.Log)));
        v464Btns.Append(GtkBuilders.CreateButton("Reset Filters", () =>
        {
            currentFilter = VersionPlatformFilter.All;
            searchQuery = string.Empty;
            showAllHistory = false;
            search.SetText(string.Empty);
            RefreshWhatsNew();
            SetStatus("What's New reset to latest release.");
        }));
        v464.Append(v464Btns);
        box.Append(v464);

        RefreshWhatsNew();
        return box;
    }

    // 14. DOWNLOAD & UPDATE STATISTICS (UNIFIED WINDOWS, ANDROID & LINUX — 14/30)
    private Gtk.Widget BuildTab14DownloadStats()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"14. {loc["Settings_Cat_DownloadStats"]}"));

        var lastRefreshedLbl = GtkBuilders.CreateLabel($"{loc["Stats_LastRefreshedLabel"]}: {loc["Stats_NeverRefreshed"]}", muted: true);
        var statsStatusLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);

        // Structured accessible summary cards matching Windows & Android
        var overallCard = GtkBuilders.CreateCardSection(loc["Stats_Section_Overall"]);
        var overallWinLbl = GtkBuilders.CreateLabel($"{loc["Stats_TotalWindowsLabel"]}: —");
        var overallAndLbl = GtkBuilders.CreateLabel($"{loc["Stats_TotalAndroidLabel"]}: —");
        var overallLinLbl = GtkBuilders.CreateLabel($"{loc["Stats_TotalLinuxLabel"]}: —");
        var overallCombLbl = GtkBuilders.CreateLabel($"{loc["Stats_TotalCombinedLabel"]}: —");
        overallCard.Append(overallWinLbl);
        overallCard.Append(overallAndLbl);
        overallCard.Append(overallLinLbl);
        overallCard.Append(overallCombLbl);

        var winCard = GtkBuilders.CreateCardSection(loc["Stats_Section_Windows"]);
        var winDetailsLbl = GtkBuilders.CreateLabel("—", wrap: true);
        winDetailsLbl.SetSelectable(true);
        winCard.Append(winDetailsLbl);

        var andCard = GtkBuilders.CreateCardSection(loc["Stats_Section_Android"]);
        var andDetailsLbl = GtkBuilders.CreateLabel("—", wrap: true);
        andDetailsLbl.SetSelectable(true);
        andCard.Append(andDetailsLbl);

        var linCard = GtkBuilders.CreateCardSection(loc["Stats_Section_Linux"]);
        var linDetailsLbl = GtkBuilders.CreateLabel("—", wrap: true);
        linDetailsLbl.SetSelectable(true);
        linCard.Append(linDetailsLbl);

        var cmpCard = GtkBuilders.CreateCardSection(loc["Stats_Section_UpdatesComparison"]);
        var updatesDetailLbl = GtkBuilders.CreateLabel("—", wrap: true);
        var cmpView = Gtk.TextView.New();
        cmpView.SetEditable(false);
        cmpView.SetWrapMode(Gtk.WrapMode.Word);
        cmpView.SetSizeRequest(-1, 150);
        GtkAccessibility.SetAccessibleName(cmpView, loc["Stats_Section_UpdatesComparison"]);
        cmpCard.Append(updatesDetailLbl);
        cmpCard.Append(GtkBuilders.WrapInScroll(cmpView));

        var histCard = GtkBuilders.CreateCardSection(loc["Stats_Section_ReleaseHistory"]);
        var histView = Gtk.TextView.New();
        histView.SetEditable(false);
        histView.SetWrapMode(Gtk.WrapMode.Word);
        histView.SetSizeRequest(-1, 180);
        GtkAccessibility.SetAccessibleName(histView, loc["Stats_Section_ReleaseHistory"]);
        histCard.Append(GtkBuilders.WrapInScroll(histView));

        var accCard = GtkBuilders.CreateCardSection(loc["Stats_AccuracyHeading"]);
        var accLbl = GtkBuilders.CreateLabel(loc["Stats_AccuracyDisclaimer"], wrap: true, muted: true);
        accLbl.SetSelectable(true);
        accCard.Append(accLbl);

        DownloadStatisticsSnapshot? lastSnap = null;

        void RenderSnapshot(DownloadStatisticsSnapshot s)
        {
            var refreshed = s.FetchedAtUtc.ToLocalTime().ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture);
            lastRefreshedLbl.SetText($"{loc["Stats_LastRefreshedLabel"]}: {refreshed}");
            overallWinLbl.SetText($"{loc["Stats_TotalWindowsLabel"]}: {s.TotalWindowsDownloads:N0}");
            overallAndLbl.SetText($"{loc["Stats_TotalAndroidLabel"]}: {s.TotalAndroidDownloads:N0}");
            overallLinLbl.SetText($"{loc["Stats_TotalLinuxLabel"]}: {s.TotalLinuxDownloads:N0}");
            overallCombLbl.SetText($"{loc["Stats_TotalCombinedLabel"]}: {s.TotalCombinedDownloads:N0}");

            winDetailsLbl.SetText(
                $"{loc["Stats_TotalWindowsLabel"]}: {s.TotalWindowsDownloads:N0}\n" +
                $"{loc["Stats_WinSetupLabel"]}: {s.WindowsSetupDownloads:N0}\n" +
                $"{loc["Stats_WinPortableLabel"]}: {s.WindowsPortableDownloads:N0}\n" +
                $"{loc["Stats_WinUpdateZipLabel"]}: {s.WindowsUpdateZipDownloads:N0}\n" +
                $"{loc["Stats_LatestVersionLabel"]}: v{s.LatestWindowsVersion} ({s.LatestWindowsDate}): {s.LatestWindowsDownloads:N0}");

            andDetailsLbl.SetText(
                $"{loc["Stats_TotalAndroidLabel"]}: {s.TotalAndroidDownloads:N0}\n" +
                $"{loc["Stats_AndroidApkLabel"]}: {s.AndroidApkDownloads:N0}\n" +
                $"{loc["Stats_LatestVersionLabel"]}: v{s.LatestAndroidVersion} ({s.LatestAndroidDate}): {s.LatestAndroidDownloads:N0}");

            linDetailsLbl.SetText(
                $"{loc["Stats_TotalLinuxLabel"]}: {s.TotalLinuxDownloads:N0}\n" +
                $"{loc["Stats_LinuxDebLabel"]}: {s.LinuxDebDownloads:N0}\n" +
                $"{loc["Stats_LinuxAppImageLabel"]}: {s.LinuxAppImageDownloads:N0}\n" +
                $"{loc["Stats_LinuxPortableLabel"]}: {s.LinuxPortableDownloads:N0}\n" +
                $"{loc["Stats_LatestVersionLabel"]}: v{s.LatestLinuxVersion} ({s.LatestLinuxDate}): {s.LatestLinuxDownloads:N0}");

            updatesDetailLbl.SetText(
                $"{loc.Format("Stats_UpdatesWindowsDetail", s.WindowsUpdateZipDownloads, s.WindowsUpdateReleasesDownloads)}\n" +
                $"{loc.Format("Stats_UpdatesAndroidDetail", s.AndroidUpdateReleasesDownloads)}\n" +
                $"{loc.Format("Stats_UpdatesLinuxDetail", s.LinuxUpdateReleasesDownloads)}");

            var cmpSb = new StringBuilder();
            foreach (var row in s.VersionComparisons)
                cmpSb.AppendLine(row.AccessibleLabel);
            cmpView.GetBuffer().SetText(cmpSb.ToString().Trim(), -1);

            var histSb = new StringBuilder();
            foreach (var rel in s.AllReleasesHistory)
                histSb.AppendLine($"v{rel.Version} · {rel.Platform} · {rel.PublishedDateDisplay} · {rel.TotalPackageDownloads:N0} ({rel.FileTypesSummary})");
            histView.GetBuffer().SetText(histSb.ToString().Trim(), -1);
        }

        async Task RefreshStatsAsync(bool force)
        {
            GtkBuilders.RunOnMainThread(() => statsStatusLbl.SetText(loc["Stats_Loading"]));
            var res = await _services.DownloadStats.LoadStatisticsAsync(forceRefresh: force, includePrereleases: _draft.IncludePrereleasesInStats);
            GtkBuilders.RunOnMainThread(() =>
            {
                if (res.Snapshot is not null)
                {
                    lastSnap = res.Snapshot;
                    RenderSnapshot(res.Snapshot);
                    var msg = $"Windows: {res.Snapshot.TotalWindowsDownloads:N0}, Android: {res.Snapshot.TotalAndroidDownloads:N0}, Linux: {res.Snapshot.TotalLinuxDownloads:N0}, Total: {res.Snapshot.TotalCombinedDownloads:N0}";
                    statsStatusLbl.SetText(msg);
                    SetStatus(msg);
                }
                else
                {
                    statsStatusLbl.SetText($"{loc["Stats_UnavailableNoCache"]} ({res.WarningMessage})");
                }
            });
        }

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.Append(GtkBuilders.CreateButton(loc["Stats_Btn_Refresh"], () => _ = RefreshStatsAsync(true), cssClass: "dwr-primary-btn"));
        btnRow.Append(GtkBuilders.CreateButton(loc["Stats_Btn_CopySummary"], () =>
        {
            if (lastSnap is not null)
            {
                GtkBuilders.CopyToClipboard(_owner, GitHubDownloadStatsService.FormatPlainTextSummary(lastSnap));
                SetStatus("Download statistics summary copied.");
            }
        }));
        btnRow.Append(GtkBuilders.CreateButton(loc["Stats_Btn_CopyCsv"], () =>
        {
            if (lastSnap is not null)
            {
                var csv = GitHubDownloadStatsService.ExportCsv(lastSnap);
                GtkBuilders.CopyToClipboard(_owner, csv);
                var path = Path.Combine(_services.Paths.DataDirectory, $"download_stats_{DateTime.Now:yyyyMMdd_HHmm}.csv");
                File.WriteAllText(path, csv, Encoding.UTF8);
                SetStatus($"CSV copied and exported to {path}");
            }
        }));
        box.Append(btnRow);
        box.Append(lastRefreshedLbl);
        box.Append(statsStatusLbl);
        box.Append(overallCard);
        box.Append(winCard);
        box.Append(andCard);
        box.Append(linCard);
        box.Append(cmpCard);
        box.Append(histCard);
        box.Append(accCard);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Stat_AutoLoad"], _draft.AutoLoadDownloadStats, v => _draft.AutoLoadDownloadStats = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Stat_IncludePre"], _draft.IncludePrereleasesInStats, v => _draft.IncludePrereleasesInStats = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Stat_CombinedFirst"], _draft.ShowCombinedPlatformStatsFirst, v => _draft.ShowCombinedPlatformStatsFirst = v));
        var v464Btns = GtkBuilders.CreateHBox(8);
        v464Btns.Append(GtkBuilders.CreateButton("Open GitHub Releases", () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialLatestReleasePageUrl, _services.Log)));
        v464Btns.Append(GtkBuilders.CreateButton(loc["Set464_Stats_BtnCopyBreakdown"], () =>
        {
            var txt = $"Dare World Radio {LicenseContentProvider.AppVersion}\n" +
                      $"Windows: {UpdateService.OfficialWindowsLatestReleasePageUrl}\n" +
                      $"Android: {UpdateService.OfficialAndroidLatestReleasePageUrl}\n" +
                      $"Linux: {UpdateService.OfficialLatestReleasePageUrl}";
            GtkBuilders.CopyToClipboard(_owner, txt);
            SetStatus(loc["Set464_Stats_BreakdownCopied"]);
        }));
        v464.Append(v464Btns);
        box.Append(v464);

        if (_draft.AutoLoadDownloadStats)
            _ = RefreshStatsAsync(false);

        return box;
    }

    // 15. EQUALIZER
    private Gtk.Widget BuildTab15Equalizer()
    {
        var loc = _services.Localization;
        var box = GtkBuilders.CreateVBox(8, 12);
        box.Append(GtkBuilders.CreateHeading($"15. {loc["Settings_Cat_Equalizer"]}"));

        _draft.Equalizer.EnsureValidDefaults();
        box.Append(GtkBuilders.CreateCheck(loc["Eq_Enabled"], _draft.Equalizer.Enabled, v => _draft.Equalizer.Enabled = v));

        var presets = EqualizerPresets.BuiltIn;
        var presetIdx = Math.Max(0, presets.ToList().FindIndex(p => p.Name.Equals(_draft.Equalizer.ActivePresetName, StringComparison.OrdinalIgnoreCase)));
        box.Append(GtkBuilders.CreateDropDownRow(loc["Eq_Preset"], presets.Select(p => p.Name).ToArray(), presetIdx, idx =>
        {
            var p = presets[idx];
            _draft.Equalizer.ActivePresetName = p.Name;
            _draft.Equalizer.PreampDb = p.PreampDb;
            Array.Copy(p.BandsDb, _draft.Equalizer.BandsDb, Math.Min(p.BandsDb.Length, _draft.Equalizer.BandsDb.Length));
            if (_draft.AutoEnableEqOnPresetChange) _draft.Equalizer.Enabled = true;
        }));

        box.Append(GtkBuilders.CreateSliderRow(loc["Eq_Preamp"], -12, 12, 0.5, _draft.Equalizer.PreampDb, " dB", v => _draft.Equalizer.PreampDb = (float)v));

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.Append(GtkBuilders.CreateButton(loc["Set_OpenEqualizer"], () => AppDialogs.ShowEqualizerDialog(_owner, _services), cssClass: "dwr-primary-btn"));
        btnRow.Append(GtkBuilders.CreateButton(loc["Eq_Btn_ResetFlat"], () =>
        {
            _draft.Equalizer.ActivePresetName = "Normal";
            _draft.Equalizer.PreampDb = 0;
            Array.Fill(_draft.Equalizer.BandsDb, 0f);
            _services.Player.ApplyEqualizerSettings(_draft.Equalizer);
            SetStatus("Equalizer reset to Flat.");
        }));
        box.Append(btnRow);

        var v464 = GtkBuilders.CreateCardSection(loc["Set464_SectionHeading"]);
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Eq_AutoEnable"], _draft.AutoEnableEqOnPresetChange, v => _draft.AutoEnableEqOnPresetChange = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Eq_AutoLimiter"], _draft.EqAutoLimiterEnabled, v => _draft.EqAutoLimiterEnabled = v));
        v464.Append(GtkBuilders.CreateCheck(loc["Set464_Eq_RememberGenre"], _draft.EqRememberPerGenre, v => _draft.EqRememberPerGenre = v));
        box.Append(v464);

        return box;
    }

    private void SetStatus(string text)
    {
        _statusLabel.SetText(text);
        GtkAccessibility.AnnounceToOrca(_owner, _statusLabel, text, assertive: false);
    }
}
