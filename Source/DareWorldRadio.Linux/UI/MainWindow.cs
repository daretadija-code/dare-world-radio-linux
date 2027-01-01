// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;
using DareWorldRadio.Linux.Services;
using DareWorldRadio.Linux.UI.Dialogs;
using DareWorldRadio.Models;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.UI;

/// <summary>
/// Flagship native GTK 4 Main Window for Dare World Radio Linux 4.6.5.
/// Features complete keyboard-first operation, native AT-SPI2 / Orca screen reader support,
/// switchable Classic Top Menu Bar + 20-section Left Sidebar, complete 85,002-station offline SQLite
/// catalog (including full Balkan / Ex-YU / Serbia / Cities / Diaspora), independent LibVLC playback
/// and recording, 10-band equalizer, 27 languages, and all 30 settings tabs.
/// </summary>
public sealed class MainWindow
{
    private readonly Gtk.Application _app;
    private readonly AppServices _services;
    private readonly Gtk.ApplicationWindow _window;
    private readonly Gtk.PopoverMenuBar _menuBar;
    private readonly Gtk.Box _sidebarBox;
    private readonly Gtk.ListBox _navList;
    private readonly Gtk.SearchEntry _searchEntry;
    private readonly Gtk.Label _sectionTitleLabel;
    private readonly Gtk.Label _sectionSubtitleLabel;
    private readonly Gtk.Box _facetBar;
    private readonly Gtk.ListBox _stationList;
    private readonly Gtk.MenuButton _stationMenuButton;
    private readonly Gtk.Label _nowPlayingStationLabel;
    private readonly Gtk.Label _nowPlayingTrackLabel;
    private readonly Gtk.Label _qualityAndTimeLabel;
    private readonly Gtk.Label _recordingStatusLabel;
    private readonly Gtk.Label _liveStatusLabel;
    private readonly Gtk.Button _playPauseButton;
    private readonly Gtk.Button _recordButton;
    private readonly Gtk.Button _muteButton;
    private readonly Gtk.Button _favoriteButton;
    private readonly Gtk.Scale _volumeScale;
    private readonly Gtk.Label _volumePercentLabel;

    private List<RadioStation> _displayedStations = [];
    private List<RadioStation> _activePlaybackQueue = [];
    private bool _isPlayingFavoritesQueue;
    private string _currentSectionKey = "Home";
    private readonly AutoSkipCoordinator _autoSkipCoordinator = new();
    private RadioStation? _selectedStation;
    private bool _updatingVolumeSlider;
    private Process? _sleepInhibitorProcess;

    private static readonly (string Key, string LocKey, string Fallback)[] NavItems =
    [
        ("Home",           "Nav_Home",           "Home"),
        ("Balkan",         "Card_XyBalkan_Title","Balkan / Ex-YU"),
        ("AllStations",    "Nav_AllStations",    "All Stations"),
        ("Countries",      "Nav_Countries",      "Countries"),
        ("Continents",     "Nav_Continents",     "Continents"),
        ("Cities",         "Nav_Cities",         "Cities"),
        ("Genres",         "Nav_Genres",         "Genres"),
        ("Languages",      "Nav_Languages",      "Languages"),
        ("RadioNetworks",  "Nav_RadioNetworks",  "Radio Networks"),
        ("Categories",     "Nav_Categories",     "Categories"),
        ("Popular",        "Nav_Popular",        "Popular"),
        ("RecentlyPlayed", "Nav_RecentlyPlayed", "Recently Played"),
        ("History",        "Nav_History",        "History"),
        ("Favorites",      "Nav_Favorites",      "Favorites"),
        ("MyStations",     "Nav_MyStations",     "My Stations"),
        ("Recordings",     "Nav_Recordings",     "Recordings"),
        ("WhatsNew",       "Nav_WhatsNew",       "What's New & Changed"),
        ("Community",      "Nav_Community",      "Community"),
        ("Support",        "Nav_Support",        "Help & Support"),
        ("About",          "Nav_About",          "About & License")
    ];

    public Gtk.ApplicationWindow Window => _window;

    public MainWindow(Gtk.Application app, AppServices services)
    {
        _app = app;
        _services = services;
        var loc = services.Localization;

        _window = Gtk.ApplicationWindow.New(app);
        _window.SetTitle($"Dare World Radio Linux {LicenseContentProvider.AppVersion}");
        _window.SetDefaultSize(
            Math.Clamp((int)services.Settings.Current.WindowWidth, 920, 2200),
            Math.Clamp((int)services.Settings.Current.WindowHeight, 620, 1400));
        GtkAccessibility.SetAccessibleName(_window, $"Dare World Radio Linux {LicenseContentProvider.AppVersion}");

        RegisterAppActions();

        var root = GtkBuilders.CreateVBox(0);

        // 1. Classic Top Menu Bar
        _menuBar = Gtk.PopoverMenuBar.NewFromModel(BuildMainMenuModel());
        GtkAccessibility.SetAccessibleName(_menuBar, loc["MenuLayout_Classic"]);
        root.Append(_menuBar);

        // 2. Main workspace: Left Sidebar + Center Station Workspace
        var body = GtkBuilders.CreateHBox(0);
        body.SetVexpand(true);
        body.SetHexpand(true);

        _sidebarBox = GtkBuilders.CreateVBox(8, 8);
        _sidebarBox.AddCssClass("dwr-sidebar");
        _sidebarBox.SetSizeRequest(240, -1);

        var brandCard = GtkBuilders.CreateCardSection("Dare World Radio Linux");
        brandCard.Append(GtkBuilders.CreateLabel($"v{LicenseContentProvider.AppVersion} • Darko Tadić", muted: true));
        _sidebarBox.Append(brandCard);

        _navList = Gtk.ListBox.New();
        _navList.SetSelectionMode(Gtk.SelectionMode.Single);
        _navList.SetVexpand(true);
        GtkAccessibility.SetAccessibleName(_navList, "Main Navigation");
        PopulateNavigationList();
        _navList.OnRowActivated += (_, args) => HandleNavSelection(args.Row.GetIndex());
        _navList.OnRowSelected += (_, args) =>
        {
            if (args.Row is not null) HandleNavSelection(args.Row.GetIndex());
        };
        _sidebarBox.Append(GtkBuilders.WrapInScroll(_navList));

        _sidebarBox.Append(GtkBuilders.CreateButton(loc["Tray_Exit"], RequestExit, "Alt+F4", "dwr-danger-btn"));
        body.Append(_sidebarBox);

        // Center Workspace
        var center = GtkBuilders.CreateVBox(8, 12);
        center.SetHexpand(true);
        center.SetVexpand(true);

        // Top Search & Quick Actions Toolbar
        var toolbar = GtkBuilders.CreateHBox(8);
        _searchEntry = Gtk.SearchEntry.New();
        _searchEntry.SetPlaceholderText($"{loc["Search_Placeholder"]} (Ctrl+F)");
        _searchEntry.SetHexpand(true);
        GtkAccessibility.SetNameAndTooltip(_searchEntry, loc["Search_Placeholder"], "Ctrl+F");
        _searchEntry.OnActivate += (_, _) => _ = SearchStationsAsync(_searchEntry.GetText());
        _searchEntry.OnSearchChanged += (_, _) =>
        {
            var q = _searchEntry.GetText();
            if (q.Length == 0 || q.Length >= 2)
                _ = SearchStationsAsync(q);
        };
        toolbar.Append(_searchEntry);

        toolbar.Append(GtkBuilders.CreateButton(loc["Card_XyBalkan_Title"], () => _ = NavigateToSectionAsync("Balkan"), "Alt+X"));
        toolbar.Append(GtkBuilders.CreateButton(loc["Btn_RandomStation"], () => _ = PlayRandomStationAsync(), "Ctrl+L"));
        toolbar.Append(GtkBuilders.CreateButton(loc["Settings_Title"], () => OpenSettings(), "Ctrl+Shift+P", "dwr-primary-btn"));
        toolbar.Append(GtkBuilders.CreateButton(loc["Nav_WhatsNew"], () => AppDialogs.ShowWhatsNewDialog(_window, _services)));
        center.Append(toolbar);

        // Section Header
        _sectionTitleLabel = GtkBuilders.CreateHeading(loc["Nav_Home"]);
        _sectionSubtitleLabel = GtkBuilders.CreateLabel("Loading offline 85,002-station radio catalog...", muted: true);
        center.Append(_sectionTitleLabel);
        center.Append(_sectionSubtitleLabel);

        _facetBar = GtkBuilders.CreateHBox(6);
        center.Append(_facetBar);

        // Context Actions Bar (100% keyboard operable without mouse)
        var stationActionBar = GtkBuilders.CreateHBox(6);
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Btn_Play"], () => _ = PlaySelectedStationAsync(), "Enter / F2", "dwr-primary-btn"));
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Ctx_QuickAddFavorite"], () => _ = ToggleFavoriteSelectedAsync(), "Ctrl+D / Shift+F5"));
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Ctx_RecordStation"], () => _ = ToggleRecordingAsync(), "F3"));
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Btn_CopyUrl"], CopySelectedUrl, "Ctrl+Shift+C"));
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Btn_ShareStation"], ShareSelectedStation));
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Ctx_OpenWebsite"], OpenSelectedWebsite));
        stationActionBar.Append(GtkBuilders.CreateButton(loc["Sub_Btn_AddRadioStation"], () => AppDialogs.ShowSubmitStationDialog(_window, _services, _selectedStation)));
        _stationMenuButton = Gtk.MenuButton.New();
        _stationMenuButton.SetLabel(loc["Menu_Stations"]);
        _stationMenuButton.SetMenuModel(BuildStationContextMenuModel());
        GtkAccessibility.SetNameAndTooltip(_stationMenuButton, loc["Menu_Stations"], "Menu / Shift+F10");
        stationActionBar.Append(_stationMenuButton);
        center.Append(stationActionBar);

        // Accessible Station List
        _stationList = Gtk.ListBox.New();
        _stationList.SetSelectionMode(Gtk.SelectionMode.Single);
        _stationList.SetVexpand(true);
        _stationList.SetHexpand(true);
        GtkAccessibility.SetAccessibleName(_stationList, loc["Nav_AllStations"]);
        _stationList.OnRowSelected += (_, args) =>
        {
            if (args.Row is null) return;
            var idx = args.Row.GetIndex();
            if (idx >= 0 && idx < _displayedStations.Count)
            {
                _selectedStation = _displayedStations[idx];
                UpdateFavoriteButtonLabel();
            }
        };
        _stationList.OnRowActivated += (sender, args) =>
        {
            var idx = args.Row.GetIndex();
            if (idx >= 0 && idx < _displayedStations.Count)
            {
                _selectedStation = _displayedStations[idx];
                _ = PlayStationAsync(_selectedStation);
            }
        };
        AttachStationContextMenu();
        center.Append(GtkBuilders.WrapInScroll(_stationList));

        body.Append(center);
        root.Append(body);

        // 3. Persistent Bottom Player & Recording Bar
        var playerBar = GtkBuilders.CreateVBox(6, 0);
        playerBar.AddCssClass("dwr-player-bar");

        var nowRow = GtkBuilders.CreateHBox(12);
        var infoCol = GtkBuilders.CreateVBox(2);
        infoCol.SetHexpand(true);
        _nowPlayingStationLabel = GtkBuilders.CreateHeading(loc["Status_Stopped"]);
        _nowPlayingTrackLabel = GtkBuilders.CreateLabel("Select a radio station and press Enter or F2 to play.", muted: true);
        _qualityAndTimeLabel = GtkBuilders.CreateLabel("00:00", muted: true);
        _recordingStatusLabel = GtkBuilders.CreateLabel(string.Empty, muted: true);
        infoCol.Append(_nowPlayingStationLabel);
        infoCol.Append(_nowPlayingTrackLabel);
        infoCol.Append(_qualityAndTimeLabel);
        infoCol.Append(_recordingStatusLabel);
        nowRow.Append(infoCol);

        var controlsRow = GtkBuilders.CreateHBox(6);
        controlsRow.Append(GtkBuilders.CreateButton("⏮", () => _ = PlayAdjacentStationAsync(-1), "Previous Station (Ctrl+Left)"));
        _playPauseButton = GtkBuilders.CreateButton(loc["Btn_Play"], () => _ = TogglePlayPauseAsync(), "Play / Pause (F2 / Ctrl+P)", "dwr-primary-btn");
        controlsRow.Append(_playPauseButton);
        controlsRow.Append(GtkBuilders.CreateButton(loc["Btn_Stop"], () => _ = StopPlaybackAsync(), "Stop (Ctrl+S)"));
        controlsRow.Append(GtkBuilders.CreateButton("⏭", () => _ = PlayAdjacentStationAsync(1), "Next Station (Ctrl+Right)"));
        _recordButton = GtkBuilders.CreateButton(loc["Rec_Menu_StartStop"], () => _ = ToggleRecordingAsync(), "Start / Stop Recording (F3)");
        controlsRow.Append(_recordButton);
        _favoriteButton = GtkBuilders.CreateButton("★ " + loc["Nav_Favorites"], () => _ = ToggleFavoriteSelectedAsync(), "Toggle Favorite (Ctrl+D)");
        controlsRow.Append(_favoriteButton);
        controlsRow.Append(GtkBuilders.CreateButton("EQ", () => AppDialogs.ShowEqualizerDialog(_window, _services), loc["Settings_Cat_Equalizer"]));
        _muteButton = GtkBuilders.CreateButton(loc["Btn_Mute"], ToggleMute, "Mute (F7 / Ctrl+M)");
        controlsRow.Append(_muteButton);

        _volumeScale = Gtk.Scale.NewWithRange(Gtk.Orientation.Horizontal, 0, 100, 5);
        _volumeScale.SetSizeRequest(140, -1);
        _volumeScale.SetDrawValue(false);
        _volumeScale.SetValue(_services.Settings.Current.DefaultVolume);
        GtkAccessibility.SetAccessibleName(_volumeScale, loc["Set_DefaultVolume"]);
        _volumePercentLabel = GtkBuilders.CreateLabel($"{_services.Settings.Current.DefaultVolume}%", wrap: false);
        _volumeScale.OnValueChanged += (_, _) =>
        {
            if (_updatingVolumeSlider) return;
            var vol = (int)Math.Round(_volumeScale.GetValue());
            _volumePercentLabel.SetText($"{vol}%");
            _services.Player.SetVolume(vol);
            _services.Settings.Current.LastVolume = vol;
            _services.Accessibility.AnnounceVolume($"{loc["Set_DefaultVolume"]}: {vol}%");
        };
        controlsRow.Append(_volumeScale);
        controlsRow.Append(_volumePercentLabel);

        nowRow.Append(controlsRow);
        playerBar.Append(nowRow);

        _liveStatusLabel = GtkBuilders.CreateLabel($"Dare World Radio Linux {LicenseContentProvider.AppVersion} — Ready (Orca / AT-SPI2 enabled)", muted: true);
        playerBar.Append(_liveStatusLabel);
        root.Append(playerBar);

        _window.SetChild(root);

        AttachKeyboardShortcuts();
        SubscribeServiceEvents();
        ApplyLayoutVisibility();
        GtkAccessibility.ApplyThemeCss(_services.Settings.Current);
    }

    public void Present(bool minimized = false, string? initialSettingsTab = null, string? deepLinkUri = null)
    {
        _window.Present();
        if (minimized) _window.Minimize();

        _ = Task.Run(async () =>
        {
            await _services.InitializeAsync();
            var stats = await _services.Database.GetStatsAsync();
            GtkBuilders.RunOnMainThread(() =>
            {
                _updatingVolumeSlider = true;
                _volumeScale.SetValue(_services.Player.Volume);
                _volumePercentLabel.SetText($"{_services.Player.Volume}%");
                _updatingVolumeSlider = false;

                var startupMsg = $"Loaded {stats.TotalStations:N0} stations across {stats.TotalCountries:N0} countries.";
                _liveStatusLabel.SetText(startupMsg);
                _services.Accessibility.Announce($"Dare World Radio Linux {LicenseContentProvider.AppVersion}. {startupMsg}");

                var startSection = string.IsNullOrWhiteSpace(_services.Settings.Current.StartupScreen)
                    ? "Home"
                    : _services.Settings.Current.StartupScreen;
                _ = NavigateToSectionAsync(startSection);

                if (_services.Settings.Current.AutoFocusSearchOnStartup)
                    _searchEntry.GrabFocus();

                if (!string.IsNullOrWhiteSpace(initialSettingsTab))
                    OpenSettings(initialSettingsTab);

                if (!string.IsNullOrWhiteSpace(deepLinkUri))
                {
                    var linked = StationShareService.TryParseDeepLink(deepLinkUri);
                    if (linked is not null) _ = PlayStationAsync(linked);
                }
            });
        });
    }

    private void RegisterAppActions()
    {
        void AddAction(string name, Action handler)
        {
            var act = Gio.SimpleAction.New(name, null);
            act.OnActivate += (_, _) => handler();
            _app.AddAction(act);
        }

        AddAction("open-url", () => AppDialogs.ShowAddCustomOrOpenUrlDialog(_window, _services, PlayStationAsync, () => _ = NavigateToSectionAsync("MyStations")));
        AddAction("open-data-folder", () => LicenseContentProvider.TryOpenExternalUri(_services.Paths.DataDirectory, _services.Log));
        AddAction("open-recordings-folder", () => LicenseContentProvider.TryOpenExternalUri(_services.Recorder.GetEffectiveRecordingsDirectory(), _services.Log));
        AddAction("quit", RequestExit);

        AddAction("play-pause", () => _ = TogglePlayPauseAsync());
        AddAction("stop", () => _ = StopPlaybackAsync());
        AddAction("mute", ToggleMute);
        AddAction("vol-up", () => AdjustVolume(_services.Settings.Current.VolumeStepPercent));
        AddAction("vol-down", () => AdjustVolume(-_services.Settings.Current.VolumeStepPercent));
        AddAction("random", () => _ = PlayRandomStationAsync());
        AddAction("equalizer", () => AppDialogs.ShowEqualizerDialog(_window, _services));

        AddAction("nav-home", () => _ = NavigateToSectionAsync("Home"));
        AddAction("nav-balkan", () => _ = NavigateToSectionAsync("Balkan"));
        AddAction("nav-all", () => _ = NavigateToSectionAsync("AllStations"));
        AddAction("nav-countries", () => _ = NavigateToSectionAsync("Countries"));
        AddAction("nav-favorites", () => _ = NavigateToSectionAsync("Favorites"));
        AddAction("nav-recordings", () => _ = NavigateToSectionAsync("Recordings"));
        AddAction("copy-stream-url", CopySelectedUrl);
        AddAction("station-play", () => _ = PlaySelectedStationAsync());
        AddAction("station-favorite", () => _ = ToggleFavoriteSelectedAsync());
        AddAction("station-record", () => _ = ToggleRecordingAsync());
        AddAction("station-share", ShareSelectedStation);
        AddAction("station-website", OpenSelectedWebsite);
        AddAction("submit-station", () => AppDialogs.ShowSubmitStationDialog(_window, _services, _selectedStation));
        AddAction("refresh-db", () => _ = RefreshCatalogAsync());

        AddAction("record-toggle", () => _ = ToggleRecordingAsync());
        AddAction("record-single", () => _ = RecordSingleSongAsync());
        AddAction("scheduled-recordings", () => AppDialogs.ShowScheduledRecordingsDialog(_window, _services, _services.Player.CurrentStation ?? _selectedStation));
        AddAction("cloud-sync", () => AppDialogs.ShowCloudSyncDialog(_window, _services));

        AddAction("announce-now", AnnounceNowPlayingDetails);
        AddAction("announce-stream", AnnounceStreamAndRecordingDetails);
        AddAction("open-settings", () => OpenSettings());
        AddAction("open-settings-playback", () => OpenSettings("TabPlayback"));
        AddAction("open-settings-accessibility", () => OpenSettings("TabAccessibility"));
        AddAction("open-settings-shortcuts", () => OpenSettings("TabShortcuts"));
        AddAction("open-settings-stats", () => OpenSettings("TabDownloadStats"));
        AddAction("whats-new", () => AppDialogs.ShowWhatsNewDialog(_window, _services));
        AddAction("check-updates", () => AppDialogs.ShowUpdateDialog(_window, _services));
        AddAction("show-license", () => AppDialogs.ShowMessage(_window, _services, _services.Localization["Nav_License"],
            LicenseContentProvider.GetLicenseText(_services.Localization.CurrentLanguageCode)));
        AddAction("show-about", () => AppDialogs.ShowMessage(_window, _services, _services.Localization["Nav_About"],
            $"Dare World Radio Linux {LicenseContentProvider.AppVersion}\nAuthor: Darko Tadić (Dare Software)\nLicense: GNU GPL-3.0-only\nGitHub: {UpdateService.OfficialRepoUrl}"));
    }

    private Gio.Menu BuildMainMenuModel()
    {
        var loc = _services.Localization;
        var root = Gio.Menu.New();

        var file = Gio.Menu.New();
        file.Append(loc["Menu_OpenUrl"], "app.open-url");
        file.Append(loc["Menu_OpenDataFolder"], "app.open-data-folder");
        file.Append(loc["Menu_OpenRecordingsFolder"], "app.open-recordings-folder");
        file.Append(loc["Nav_Recordings"], "app.nav-recordings");
        file.Append(loc["Tray_Exit"], "app.quit");
        root.AppendSubmenu(loc["Menu_File"], file);

        var playback = Gio.Menu.New();
        playback.Append(loc["Btn_PlayPause"], "app.play-pause");
        playback.Append(loc["Btn_Stop"], "app.stop");
        playback.Append(loc["Btn_Mute"], "app.mute");
        playback.Append(loc["Shortcut_VolumeUp"], "app.vol-up");
        playback.Append(loc["Shortcut_VolumeDown"], "app.vol-down");
        playback.Append(loc["Btn_RandomStation"], "app.random");
        playback.Append(loc["Settings_Cat_Equalizer"], "app.equalizer");
        root.AppendSubmenu(loc["Menu_Playback"], playback);

        var stations = Gio.Menu.New();
        stations.Append(loc["Nav_Home"], "app.nav-home");
        stations.Append(loc["Card_XyBalkan_Title"], "app.nav-balkan");
        stations.Append(loc["Nav_AllStations"], "app.nav-all");
        stations.Append(loc["Nav_Countries"], "app.nav-countries");
        stations.Append(loc["Nav_Favorites"], "app.nav-favorites");
        stations.Append(loc["Btn_CopyUrl"], "app.copy-stream-url");
        stations.Append(loc["Sub_Btn_AddRadioStation"], "app.submit-station");
        stations.Append(loc["Shortcut_RefreshDatabase"], "app.refresh-db");
        root.AppendSubmenu(loc["Menu_Stations"], stations);

        var recording = Gio.Menu.New();
        recording.Append(loc["Rec_Menu_StartStop"], "app.record-toggle");
        recording.Append(loc["Menu_RecordSingleSong"], "app.record-single");
        recording.Append(loc["Shortcut_OpenScheduledRecordings"], "app.scheduled-recordings");
        recording.Append(loc["Menu_OpenRecordingsFolder"], "app.open-recordings-folder");
        root.AppendSubmenu(loc["Menu_Recording"], recording);

        var tools = Gio.Menu.New();
        tools.Append(loc["Menu_AnnounceNowPlaying"], "app.announce-now");
        tools.Append(loc["Menu_AnnounceStreamInfo"], "app.announce-stream");
        tools.Append(loc["Sync_Title"], "app.cloud-sync");
        tools.Append(loc["Settings_Cat_DownloadStats"], "app.open-settings-stats");
        root.AppendSubmenu(loc["Menu_Tools"], tools);

        var settings = Gio.Menu.New();
        settings.Append($"{loc["Settings_Title"]} (30 tabs)", "app.open-settings");
        settings.Append(loc["Settings_Cat_Playback"], "app.open-settings-playback");
        settings.Append(loc["Settings_Cat_Accessibility"], "app.open-settings-accessibility");
        settings.Append(loc["Settings_Cat_Shortcuts"], "app.open-settings-shortcuts");
        root.AppendSubmenu(loc["Menu_Settings"], settings);

        var help = Gio.Menu.New();
        help.Append(loc["Nav_WhatsNew"], "app.whats-new");
        help.Append(loc["Shortcut_CheckUpdates"], "app.check-updates");
        help.Append(loc["Nav_About"], "app.show-about");
        help.Append(loc["Nav_License"], "app.show-license");
        root.AppendSubmenu(loc["Menu_Help"], help);

        return root;
    }

    private void PopulateNavigationList()
    {
        while (_navList.GetFirstChild() is Gtk.Widget c) _navList.Remove(c);
        var loc = _services.Localization;
        foreach (var (_, locKey, fallback) in NavItems)
        {
            var title = loc.HasKey(locKey) ? loc[locKey] : fallback;
            var row = Gtk.ListBoxRow.New();
            row.SetChild(GtkBuilders.CreateLabel(title, wrap: false));
            GtkAccessibility.SetAccessibleName(row, title);
            _navList.Append(row);
        }
    }

    private void HandleNavSelection(int index)
    {
        if (index < 0 || index >= NavItems.Length) return;
        _ = NavigateToSectionAsync(NavItems[index].Key);
    }

    private async Task NavigateToSectionAsync(string sectionKey)
    {
        _currentSectionKey = sectionKey;
        var loc = _services.Localization;
        var onlyWorking = _services.Settings.Current.OnlyWorkingStations;
        ClearFacetBar();

        switch (sectionKey)
        {
            case "Home":
            {
                var stats = await _services.Database.GetStatsAsync();
                var popular = await _services.Database.QueryStationsAsync(new StationQuery
                {
                    OnlyWorking = onlyWorking,
                    SortBy = StationSortBy.Popularity,
                    PageSize = 80
                });
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText($"{loc["Nav_Home"]} — Dare World Radio Linux {LicenseContentProvider.AppVersion}");
                    _sectionSubtitleLabel.SetText($"Offline SQLite Catalog: {stats.TotalStations:N0} stations • {stats.TotalCountries:N0} countries • {stats.TotalFavorites:N0} favorites");
                    _facetBar.Append(GtkBuilders.CreateButton("🇷🇸 Balkan / Ex-YU", () => _ = NavigateToSectionAsync("Balkan"), cssClass: "dwr-primary-btn"));
                    _facetBar.Append(GtkBuilders.CreateButton("★ " + loc["Nav_Favorites"], () => _ = NavigateToSectionAsync("Favorites")));
                    _facetBar.Append(GtkBuilders.CreateButton(loc["Nav_Countries"], () => _ = NavigateToSectionAsync("Countries")));
                    _facetBar.Append(GtkBuilders.CreateButton(loc["Nav_RadioNetworks"], () => _ = NavigateToSectionAsync("RadioNetworks")));
                    _facetBar.Append(GtkBuilders.CreateButton(loc["Nav_WhatsNew"], () => AppDialogs.ShowWhatsNewDialog(_window, _services)));
                    RenderStationList(popular.Items);
                });
                break;
            }
            case "Balkan":
            {
                var serbia = await _services.Database.QueryStationsAsync(new StationQuery
                {
                    CountryCode = "RS",
                    OnlyWorking = onlyWorking,
                    PageSize = 250
                });
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Card_XyBalkan_Title"]);
                    _sectionSubtitleLabel.SetText("Serbia, Croatia, Bosnia & Herzegovina, Montenegro, Slovenia, North Macedonia & Ex-YU Diaspora");
                    foreach (var code in CountryLocalizationService.ExYuCountryCodes)
                    {
                        var c = code;
                        var label = CountryLocalizationService.GetLocalizedCountryName(c, c, loc.CurrentLanguageCode);
                        _facetBar.Append(GtkBuilders.CreateButton(label, async () =>
                        {
                            var res = await _services.Database.QueryStationsAsync(new StationQuery
                            {
                                CountryCode = c,
                                OnlyWorking = onlyWorking,
                                PageSize = 250
                            });
                            GtkBuilders.RunOnMainThread(() =>
                            {
                                _sectionSubtitleLabel.SetText($"{label}: {res.TotalCount:N0} stations");
                                RenderStationList(res.Items);
                            });
                        }));
                    }
                    _facetBar.Append(GtkBuilders.CreateButton("Ex-YU Diaspora", async () =>
                    {
                        var res = await _services.Database.QueryStationsAsync(new StationQuery
                        {
                            SearchText = "ex yu balkan dijaspora",
                            OnlyWorking = false,
                            PageSize = 250
                        });
                        GtkBuilders.RunOnMainThread(() =>
                        {
                            _sectionSubtitleLabel.SetText($"Ex-YU Diaspora: {res.TotalCount:N0} stations");
                            RenderStationList(res.Items);
                        });
                    }));
                    RenderStationList(serbia.Items);
                });
                break;
            }
            case "AllStations":
            {
                var res = await _services.Database.QueryStationsAsync(new StationQuery
                {
                    OnlyWorking = onlyWorking,
                    PageSize = 250
                });
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_AllStations"]);
                    _sectionSubtitleLabel.SetText($"Showing {res.Items.Count:N0} of {res.TotalCount:N0} stations (press Ctrl+F to search entire catalog)");
                    RenderStationList(res.Items);
                });
                break;
            }
            case "Countries":
            {
                var countries = await _services.Database.GetCountriesAsync();
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText($"{loc["Nav_Countries"]} ({countries.Count})");
                    _sectionSubtitleLabel.SetText("Select a country to browse its stations");
                    var names = countries.Select(c =>
                        $"{CountryLocalizationService.GetLocalizedCountryName(c.CountryCode, c.DisplayName, loc.CurrentLanguageCode)} ({c.Count:N0})").ToArray();
                    if (names.Length > 0)
                    {
                        _facetBar.Append(GtkBuilders.CreateDropDownRow(loc["Field_Country"], names, 0, async idx =>
                        {
                            var chosen = countries[idx];
                            var res = await _services.Database.QueryStationsAsync(new StationQuery
                            {
                                CountryCode = string.IsNullOrWhiteSpace(chosen.CountryCode) ? null : chosen.CountryCode,
                                Country = string.IsNullOrWhiteSpace(chosen.CountryCode) ? chosen.Key : null,
                                OnlyWorking = onlyWorking,
                                PageSize = 250
                            });
                            GtkBuilders.RunOnMainThread(() =>
                            {
                                _sectionSubtitleLabel.SetText($"{names[idx]} — {res.TotalCount:N0} stations");
                                RenderStationList(res.Items);
                            });
                        }));
                    }
                });
                if (countries.Count > 0)
                {
                    var first = await _services.Database.QueryStationsAsync(new StationQuery { CountryCode = countries[0].CountryCode, PageSize = 200 });
                    GtkBuilders.RunOnMainThread(() => RenderStationList(first.Items));
                }
                break;
            }
            case "Continents":
            {
                var continents = await _services.Database.GetContinentCountsAsync();
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText($"{loc["Nav_Continents"]} ({continents.Count})");
                    _sectionSubtitleLabel.SetText("Browse radio stations by world region");
                    foreach (var cont in continents)
                    {
                        var cKey = cont.Key;
                        _facetBar.Append(GtkBuilders.CreateButton(cont.DisplayWithCount, async () =>
                        {
                            var res = await _services.Database.QueryStationsAsync(new StationQuery { Continent = cKey, PageSize = 250 });
                            GtkBuilders.RunOnMainThread(() => RenderStationList(res.Items));
                        }));
                    }
                });
                break;
            }
            case "Cities":
            {
                var cities = await _services.Database.GetCitiesAsync(limit: 200);
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText($"{loc["Nav_Cities"]} ({cities.Count:N0})");
                    _sectionSubtitleLabel.SetText("Select a city to filter stations");
                    var labels = cities.Select(c => c.DisplayWithCount).ToArray();
                    if (labels.Length > 0)
                    {
                        _facetBar.Append(GtkBuilders.CreateDropDownRow(loc["Field_City"], labels, 0, async idx =>
                        {
                            var res = await _services.Database.QueryStationsAsync(new StationQuery { City = cities[idx].Key, PageSize = 200 });
                            GtkBuilders.RunOnMainThread(() => RenderStationList(res.Items));
                        }));
                    }
                });
                break;
            }
            case "Genres":
            {
                var genres = await _services.Database.GetGenresAsync(100);
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_Genres"]);
                    _sectionSubtitleLabel.SetText("Select a genre");
                    var labels = genres.Select(g => g.DisplayWithCount).ToArray();
                    if (labels.Length > 0)
                    {
                        _facetBar.Append(GtkBuilders.CreateDropDownRow(loc["Nav_Genres"], labels, 0, async idx =>
                        {
                            var res = await _services.Database.QueryStationsAsync(new StationQuery { Genre = genres[idx].Key, PageSize = 200 });
                            GtkBuilders.RunOnMainThread(() => RenderStationList(res.Items));
                        }));
                    }
                });
                break;
            }
            case "Languages":
            {
                var langs = await _services.Database.GetLanguagesAsync(100);
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_Languages"]);
                    _sectionSubtitleLabel.SetText("Select a broadcast language");
                    var labels = langs.Select(l => l.DisplayWithCount).ToArray();
                    if (labels.Length > 0)
                    {
                        _facetBar.Append(GtkBuilders.CreateDropDownRow(loc["Nav_Languages"], labels, 0, async idx =>
                        {
                            var res = await _services.Database.QueryStationsAsync(new StationQuery { Language = langs[idx].Key, PageSize = 200 });
                            GtkBuilders.RunOnMainThread(() => RenderStationList(res.Items));
                        }));
                    }
                });
                break;
            }
            case "RadioNetworks":
            {
                var networks = await RadioNetworkService.GetNetworkFacetsAsync(_services.Database);
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_RadioNetworks"]);
                    _sectionSubtitleLabel.SetText($"{networks.Count} regional & international radio networks");
                    var labels = networks.Select(n => n.DisplayWithCount).ToArray();
                    if (labels.Length > 0)
                    {
                        _facetBar.Append(GtkBuilders.CreateDropDownRow(loc["Nav_RadioNetworks"], labels, 0, async idx =>
                        {
                            var list = await RadioNetworkService.GetNetworkStationsAsync(_services.Database, networks[idx].DisplayName);
                            GtkBuilders.RunOnMainThread(() => RenderStationList(list));
                        }));
                    }
                });
                break;
            }
            case "Categories":
            {
                var cats = await _services.Database.GetCategoryCountsAsync(onlyWorking);
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_Categories"]);
                    _sectionSubtitleLabel.SetText("Browse curated radio categories");
                    var labels = cats.Select(c => c.DisplayWithCount).ToArray();
                    if (labels.Length > 0)
                    {
                        _facetBar.Append(GtkBuilders.CreateDropDownRow(loc["Nav_Categories"], labels, 0, async idx =>
                        {
                            var res = await _services.Database.QueryStationsAsync(new StationQuery { Category = cats[idx].Key, PageSize = 200 });
                            GtkBuilders.RunOnMainThread(() => RenderStationList(res.Items));
                        }));
                    }
                });
                break;
            }
            case "Popular":
            {
                var res = await _services.Database.QueryStationsAsync(new StationQuery
                {
                    OnlyWorking = onlyWorking,
                    SortBy = StationSortBy.Popularity,
                    PageSize = 150
                });
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_Popular"]);
                    _sectionSubtitleLabel.SetText($"Top {res.Items.Count:N0} popular stations");
                    RenderStationList(res.Items);
                });
                break;
            }
            case "RecentlyPlayed":
            case "History":
            {
                var entries = await _services.Database.GetHistoryAsync(_services.Settings.Current.MaxHistoryItems);
                var list = entries.Select(e => new RadioStation
                {
                    StationUuid = e.StationUuid,
                    Name = e.StationName,
                    Url = e.StreamUrl,
                    UrlResolved = e.StreamUrl,
                    Country = e.Country,
                    City = e.City,
                    Tags = e.Tags,
                    Codec = e.Codec,
                    Bitrate = e.Bitrate
                }).ToList();
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(sectionKey == "History" ? loc["Nav_History"] : loc["Nav_RecentlyPlayed"]);
                    _sectionSubtitleLabel.SetText($"{list.Count:N0} history entries");
                    RenderStationList(list);
                });
                break;
            }
            case "Favorites":
            {
                var list = await _services.Database.GetFavoritesAsync(null, _services.Settings.Current.FavoriteSortMode);
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_Favorites"]);
                    _sectionSubtitleLabel.SetText($"{list.Count:N0} favorite stations");
                    _facetBar.Append(GtkBuilders.CreateButton(loc["Sync_Title"], () => AppDialogs.ShowCloudSyncDialog(_window, _services), cssClass: "dwr-primary-btn"));
                    RenderStationList(list);
                });
                break;
            }
            case "MyStations":
            {
                var res = await _services.Database.QueryStationsAsync(new StationQuery { CustomOnly = true, OnlyWorking = false, PageSize = 250 });
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_MyStations"]);
                    _sectionSubtitleLabel.SetText($"{res.Items.Count:N0} custom stations");
                    _facetBar.Append(GtkBuilders.CreateButton("+ Add Custom Station / URL", () =>
                        AppDialogs.ShowAddCustomOrOpenUrlDialog(_window, _services, PlayStationAsync, () => _ = NavigateToSectionAsync("MyStations")), cssClass: "dwr-primary-btn"));
                    RenderStationList(res.Items);
                });
                break;
            }
            case "Recordings":
            {
                var dir = _services.Recorder.GetEffectiveRecordingsDirectory();
                Directory.CreateDirectory(dir);
                var files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".m4a", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".flac", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".opus", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .ToList();
                var asStations = files.Select(f => new RadioStation
                {
                    StationUuid = $"rec-{f.GetHashCode():X8}",
                    Name = Path.GetFileName(f),
                    Url = new Uri(f).AbsoluteUri,
                    UrlResolved = new Uri(f).AbsoluteUri,
                    Country = "Local Recording",
                    City = $"{new FileInfo(f).Length / 1024.0:0.0} KB"
                }).ToList();
                GtkBuilders.RunOnMainThread(() =>
                {
                    _sectionTitleLabel.SetText(loc["Nav_Recordings"]);
                    _sectionSubtitleLabel.SetText($"{files.Count} saved recordings in {dir}");
                    _facetBar.Append(GtkBuilders.CreateButton(loc["Menu_OpenRecordingsFolder"], () => LicenseContentProvider.TryOpenExternalUri(dir, _services.Log)));
                    _facetBar.Append(GtkBuilders.CreateButton(loc["Shortcut_OpenScheduledRecordings"], () => AppDialogs.ShowScheduledRecordingsDialog(_window, _services, _selectedStation)));
                    RenderStationList(asStations);
                });
                break;
            }
            case "WhatsNew":
                GtkBuilders.RunOnMainThread(() => AppDialogs.ShowWhatsNewDialog(_window, _services));
                break;
            case "Community":
            case "About":
                GtkBuilders.RunOnMainThread(() => OpenSettings("TabCommunityAbout"));
                break;
            case "Support":
                GtkBuilders.RunOnMainThread(() => OpenSettings("TabHelp"));
                break;
        }
    }

    private async Task SearchStationsAsync(string query)
    {
        var res = await _services.Database.QueryStationsAsync(new StationQuery
        {
            SearchText = query,
            OnlyWorking = _services.Settings.Current.OnlyWorkingStations,
            PageSize = 250
        });
        GtkBuilders.RunOnMainThread(() =>
        {
            _sectionTitleLabel.SetText(string.IsNullOrWhiteSpace(query)
                ? _services.Localization["Nav_AllStations"]
                : $"{_services.Localization["Search_Placeholder"]}: \"{query}\"");
            _sectionSubtitleLabel.SetText($"{res.TotalCount:N0} stations found");
            RenderStationList(res.Items);
            _services.Accessibility.Announce($"{res.TotalCount} stations found.");
        });
    }

    private void RenderStationList(List<RadioStation> stations)
    {
        _displayedStations = stations;
        while (_stationList.GetFirstChild() is Gtk.Widget c) _stationList.Remove(c);

        var activeUuid = _services.Player.CurrentStation?.StationUuid;
        var showTech = _services.Settings.Current.ShowTechnicalBadgesInList;
        var showLoc = _services.Settings.Current.ShowStationLocationSubtitle;

        foreach (var st in stations)
        {
            var isPlaying = !string.IsNullOrWhiteSpace(activeUuid) &&
                            string.Equals(st.StationUuid, activeUuid, StringComparison.OrdinalIgnoreCase);

            var rowBox = GtkBuilders.CreateHBox(10);
            var prefix = isPlaying ? "▶ " : (st.IsFavorite ? "★ " : "");
            var mainText = $"{prefix}{st.Name}";
            var subParts = new List<string>(4);
            if (showLoc && !string.IsNullOrWhiteSpace(st.Country))
                subParts.Add(string.IsNullOrWhiteSpace(st.City) ? st.Country : $"{st.Country}, {st.City}");
            if (showTech && !string.IsNullOrWhiteSpace(st.Codec))
                subParts.Add(st.Bitrate > 0 ? $"{st.Codec.ToUpperInvariant()} {st.Bitrate} kbps" : st.Codec.ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(st.Tags))
                subParts.Add(st.Tags.Length > 48 ? st.Tags[..48] + "…" : st.Tags);

            var subText = string.Join(" • ", subParts);
            var col = GtkBuilders.CreateVBox(2);
            col.SetHexpand(true);
            col.Append(GtkBuilders.CreateLabel(mainText, wrap: false));
            if (!string.IsNullOrWhiteSpace(subText))
                col.Append(GtkBuilders.CreateLabel(subText, wrap: false, muted: true));

            rowBox.Append(col);
            var row = Gtk.ListBoxRow.New();
            row.SetChild(rowBox);
            if (isPlaying && _services.Settings.Current.HighlightPlayingStationRow)
                row.AddCssClass("dwr-playing-row");

            var a11yLabel = string.IsNullOrWhiteSpace(subText) ? mainText : $"{mainText}. {subText}";
            GtkAccessibility.SetAccessibleName(row, a11yLabel);
            _stationList.Append(row);
        }

        if (stations.Count > 0)
            _selectedStation = stations[0];
    }

    private void ClearFacetBar()
    {
        while (_facetBar.GetFirstChild() is Gtk.Widget c) _facetBar.Remove(c);
    }

    private async Task PlaySelectedStationAsync()
    {
        if (_selectedStation is not null)
            await PlayStationAsync(_selectedStation);
    }

    private Task PlayStationAsync(RadioStation station) =>
        PlayStationAsync(station, preserveQueue: false, resetAutoSkip: true);

    private async Task PlayStationAsync(RadioStation station, bool preserveQueue, bool resetAutoSkip = true)
    {
        if (resetAutoSkip)
            _autoSkipCoordinator.Reset();

        if (!preserveQueue)
        {
            if (string.Equals(_currentSectionKey, "Favorites", StringComparison.OrdinalIgnoreCase))
            {
                var allFavs = PlaybackQueueNavigator.DeduplicateByUuid(
                    await _services.Database.GetFavoritesAsync(null, _services.Settings.Current.FavoriteSortMode));
                _activePlaybackQueue = allFavs.Count > 0 ? allFavs : [station];
                _isPlayingFavoritesQueue = true;
            }
            else
            {
                _activePlaybackQueue = _displayedStations.Count > 0
                    ? PlaybackQueueNavigator.DeduplicateByUuid(_displayedStations)
                    : [station];
                _isPlayingFavoritesQueue = false;
            }
        }

        _services.Accessibility.AnnouncePlayback($"Connecting to {station.Name}...");
        await _services.Player.PlayStationAsync(station);
        if (_services.Settings.Current.SaveListeningHistory)
            await _services.Database.RecordListeningHistoryAsync(station);
    }

    private async Task TogglePlayPauseAsync()
    {
        if (_services.Player.Status is PlaybackStatus.Playing or PlaybackStatus.Connecting or PlaybackStatus.Reconnecting or PlaybackStatus.Paused)
            await _services.Player.PauseOrResumeAsync();
        else if (_selectedStation is not null)
            await PlayStationAsync(_selectedStation);
    }

    private async Task StopPlaybackAsync()
    {
        _autoSkipCoordinator.Reset();
        await _services.Player.StopAsync();
        _services.Accessibility.AnnouncePlayback(_services.Localization["Status_Stopped"]);
    }

    private async Task<List<RadioStation>> LoadCatalogFallbackPoolAsync(RadioStation? referenceStation)
    {
        var onlyWorking = _services.Settings.Current.OnlyWorkingStations;
        var pool = new List<RadioStation>();

        if (!string.IsNullOrWhiteSpace(referenceStation?.Country))
        {
            var sameCountry = await _services.Database.QueryStationsAsync(new StationQuery
            {
                Country = referenceStation.Country,
                OnlyWorking = onlyWorking,
                Page = 1,
                PageSize = 50
            });
            pool.AddRange(sameCountry.Items);
        }

        var working = await _services.Database.QueryStationsAsync(new StationQuery
        {
            OnlyWorking = onlyWorking,
            Page = 1,
            PageSize = 100
        });
        pool.AddRange(working.Items);

        if (PlaybackQueueNavigator.DeduplicateByUuid(pool).Count <= 1 && onlyWorking)
        {
            var all = await _services.Database.QueryStationsAsync(new StationQuery
            {
                OnlyWorking = false,
                Page = 1,
                PageSize = 100
            });
            pool.AddRange(all.Items);
        }

        return PlaybackQueueNavigator.DeduplicateByUuid(pool);
    }

    private async Task PlayAdjacentStationAsync(int delta)
    {
        _autoSkipCoordinator.Reset();
        var isInFavoritesSection = string.Equals(_currentSectionKey, "Favorites", StringComparison.OrdinalIgnoreCase);
        var allFavs = (_isPlayingFavoritesQueue || isInFavoritesSection)
            ? await _services.Database.GetFavoritesAsync(null, _services.Settings.Current.FavoriteSortMode)
            : (IReadOnlyList<RadioStation>)[];

        var needsCatalog = (allFavs.Count == 1 && (_isPlayingFavoritesQueue || isInFavoritesSection)) ||
                           (allFavs.Count <= 1 &&
                            PlaybackQueueNavigator.DeduplicateByUuid(_activePlaybackQueue).Count <= 1 &&
                            PlaybackQueueNavigator.DeduplicateByUuid(_displayedStations).Count <= 1);

        var catalogFallback = needsCatalog
            ? await LoadCatalogFallbackPoolAsync(_services.Player.CurrentStation ?? _selectedStation)
            : (IReadOnlyList<RadioStation>)[];

        var nav = PlaybackQueueNavigator.ResolveAdjacentStation(
            step: delta,
            currentStation: _services.Player.CurrentStation,
            selectedStation: _selectedStation,
            isPlayingFavoritesQueue: _isPlayingFavoritesQueue,
            isInFavoritesSection: isInFavoritesSection,
            allFavorites: allFavs,
            activePlaybackQueue: _activePlaybackQueue,
            sectionList: _displayedStations,
            catalogFallback: catalogFallback);

        if (nav.TargetStation is null)
        {
            _services.Accessibility.Announce(_services.Localization["Msg_NoStationsInDatabase"], assertive: true);
            return;
        }

        _activePlaybackQueue = nav.UpdatedQueue.ToList();
        _isPlayingFavoritesQueue = nav.IsFavoritesQueue;
        _selectedStation = nav.TargetStation;

        if (nav.SwitchedFromSingleFavoriteToCatalog)
        {
            var notice = _services.Localization.Format("Msg_SingleFavoriteSwitchedToCatalog", nav.TargetStation.Name);
            _liveStatusLabel.SetText(notice);
            _services.Accessibility.AnnouncePlayback(notice);
        }

        await PlayStationAsync(nav.TargetStation, preserveQueue: true, resetAutoSkip: false);
    }

    private async Task TryAutoSkipBrokenStationAsync(RadioStation? failedStation, string? errorMessageKey)
    {
        var decision = _autoSkipCoordinator.TryBeginAutoSkip(
            autoSkipEnabled: _services.Settings.Current.AutoSkipBrokenStation,
            isNetworkAvailable: RadioPlayerService.IsNetworkCurrentlyAvailable(),
            errorMessageKey: errorMessageKey,
            failedStation: failedStation);

        if (decision == AutoSkipDecision.LimitReached)
        {
            var limitMsg = _services.Localization.Format("Msg_AutoSkipStoppedLimit", _autoSkipCoordinator.MaxConsecutiveSkips);
            GtkBuilders.RunOnMainThread(() =>
            {
                _liveStatusLabel.SetText(limitMsg);
                _services.Accessibility.Announce(limitMsg, assertive: true);
            });
            return;
        }

        if (decision != AutoSkipDecision.Proceed)
            return;

        var skipGen = _autoSkipCoordinator.Generation;
        try
        {
            await Task.Delay(350);
            if (!_autoSkipCoordinator.IsCurrentGeneration(skipGen)) return;

            var preferredQueue = _isPlayingFavoritesQueue
                ? (IReadOnlyList<RadioStation>)await _services.Database.GetFavoritesAsync(null, _services.Settings.Current.FavoriteSortMode)
                : _activePlaybackQueue;

            var catalogFallback = await LoadCatalogFallbackPoolAsync(failedStation);
            if (!_autoSkipCoordinator.IsCurrentGeneration(skipGen)) return;

            var pick = _autoSkipCoordinator.SelectNextCandidate(
                failedStation: failedStation,
                isPlayingFavoritesQueue: _isPlayingFavoritesQueue,
                preferredQueue: preferredQueue,
                catalogFallback: catalogFallback);

            if (pick.TargetStation is null)
            {
                var noStationMsg = _services.Localization["Msg_AutoSkipNoWorkingStation"];
                GtkBuilders.RunOnMainThread(() =>
                {
                    _liveStatusLabel.SetText(noStationMsg);
                    _services.Accessibility.Announce(noStationMsg, assertive: true);
                });
                return;
            }

            _activePlaybackQueue = pick.UpdatedQueue.ToList();
            _isPlayingFavoritesQueue = pick.IsFavoritesQueue;
            _selectedStation = pick.TargetStation;

            var failedName = failedStation?.Name ?? _services.Localization["Player_NoStation"];
            var skipMsg = _services.Localization.Format("Msg_AutoSkippingBrokenStation", failedName, pick.TargetStation.Name);
            _services.Log.Info($"Linux auto-skipping broken station '{failedName}' -> '{pick.TargetStation.Name}' (attempt {_autoSkipCoordinator.ConsecutiveSkipCount}/{_autoSkipCoordinator.MaxConsecutiveSkips}, catalogFallback={pick.UsedCatalogFallback}).");

            GtkBuilders.RunOnMainThread(() =>
            {
                _liveStatusLabel.SetText(skipMsg);
                _services.Accessibility.AnnouncePlayback(skipMsg);
            });

            await PlayStationAsync(pick.TargetStation, preserveQueue: true, resetAutoSkip: false);
        }
        catch (Exception ex)
        {
            _services.Log.Warn("Linux auto-skip broken station failed.", ex);
        }
        finally
        {
            _autoSkipCoordinator.EndSkipAttempt();
        }
    }

    private async Task PlayRandomStationAsync()
    {
        _autoSkipCoordinator.Reset();
        var random = await _services.Database.GetRandomStationAsync(new StationQuery
        {
            OnlyWorking = _services.Settings.Current.OnlyWorkingStations
        });
        if (random is not null)
        {
            _selectedStation = random;
            _isPlayingFavoritesQueue = false;
            await PlayStationAsync(random, preserveQueue: false, resetAutoSkip: false);
        }
    }

    private void ToggleMute()
    {
        _services.Player.ToggleMute();
        var muted = _services.Player.IsMuted;
        _muteButton.SetLabel(muted ? "Unmute" : _services.Localization["Btn_Mute"]);
        _services.Accessibility.AnnounceVolume(muted ? "Muted" : $"Unmuted ({_services.Player.Volume}%)");
    }

    private void AdjustVolume(int delta)
    {
        var next = Math.Clamp(_services.Player.Volume + delta, 0, 100);
        _updatingVolumeSlider = true;
        _volumeScale.SetValue(next);
        _volumePercentLabel.SetText($"{next}%");
        _updatingVolumeSlider = false;
        _services.Player.SetVolume(next);
        _services.Settings.Current.LastVolume = next;
        _services.Accessibility.AnnounceVolume($"{_services.Localization["Set_DefaultVolume"]}: {next}%");
    }

    private async Task ToggleFavoriteSelectedAsync()
    {
        var target = _selectedStation ?? _services.Player.CurrentStation;
        if (target is null) return;

        if (target.IsFavorite)
        {
            await _services.Database.RemoveFavoriteAsync(target.StationUuid);
            target.IsFavorite = false;
            _services.Accessibility.AnnounceFavorite($"Removed from favorites: {target.Name}");
        }
        else
        {
            await _services.Database.AddFavoriteAsync(target);
            target.IsFavorite = true;
            _services.Accessibility.AnnounceFavorite($"Added to favorites: {target.Name}");
        }

        GtkBuilders.RunOnMainThread(UpdateFavoriteButtonLabel);
    }

    private void UpdateFavoriteButtonLabel()
    {
        var isFav = (_selectedStation ?? _services.Player.CurrentStation)?.IsFavorite == true;
        _favoriteButton.SetLabel(isFav ? "★ Remove Favorite" : "☆ Add Favorite");
    }

    private async Task ToggleRecordingAsync()
    {
        if (_services.Recorder.IsSessionActive)
        {
            var res = await _services.Recorder.StopRecordingAsync();
            ReleaseSleepInhibitor();
            GtkBuilders.RunOnMainThread(() =>
            {
                _recordButton.SetLabel(_services.Localization["Rec_Menu_StartStop"]);
                var msg = res.FileSaved
                    ? $"Recording saved: {Path.GetFileName(res.FilePath)} ({res.FileSizeBytes / 1024.0:0.0} KB)"
                    : "Recording stopped.";
                _recordingStatusLabel.SetText(msg);
                _services.Accessibility.Announce(msg, assertive: true);
            });
            return;
        }

        var station = _services.Player.CurrentStation ?? _selectedStation;
        if (station is null)
        {
            _services.Accessibility.Announce("Select or play a station first to start recording.", assertive: true);
            return;
        }

        var startRes = await _services.Recorder.StartRecordingAsync(
            station,
            _services.Settings.Current.RecordingFormat,
            _services.Settings.Current.RecordingBitrateKbps);
        GtkBuilders.RunOnMainThread(() =>
        {
            if (startRes.Success)
            {
                if (_services.Settings.Current.PreventSleepWhileRecording)
                    _sleepInhibitorProcess = PowerAndEndActionService.TryAcquireRecordingSleepInhibitor(_services.Log);

                _recordButton.SetLabel("⏹ Stop Recording");
                var msg = $"Recording {station.Name} -> {Path.GetFileName(startRes.FilePath)}";
                _recordingStatusLabel.SetText(msg);
                _services.Accessibility.Announce(msg, assertive: true);
            }
            else
            {
                var err = $"Recording failed: {startRes.ErrorDetail ?? startRes.ErrorKey}";
                _recordingStatusLabel.SetText(err);
                _services.Accessibility.Announce(err, assertive: true);
            }
        });
    }

    private async Task RecordSingleSongAsync()
    {
        var prevMode = _services.Settings.Current.RecordingMode;
        _services.Settings.Current.RecordingMode = RecordingMode.SplitByTrack;
        await ToggleRecordingAsync();
        _services.Settings.Current.RecordingMode = prevMode;
    }

    private async Task RefreshCatalogAsync()
    {
        _liveStatusLabel.SetText("Checking for shared catalog updates...");
        var res = await _services.CentralCatalogSync.SyncUnifiedCatalogAsync(forceApply: true);
        var msg = res.AppliedUpdate
            ? $"Catalog synced ({res.CatalogVersion}): {res.TotalStationsSynced:N0} stations."
            : (string.IsNullOrWhiteSpace(res.ErrorDetail) ? $"Catalog is up to date ({res.CatalogVersion})." : res.ErrorDetail);
        GtkBuilders.RunOnMainThread(() =>
        {
            _liveStatusLabel.SetText(msg);
            _services.Accessibility.Announce(msg);
        });
    }

    private void CopySelectedUrl()
    {
        SyncSelectedStationFromList();
        var st = _selectedStation ?? _services.Player.CurrentStation;
        var url = StationShareService.TryResolveCopyableStreamUrl(st);
        if (st is null || string.IsNullOrWhiteSpace(url))
        {
            var err = _services.Localization["Msg_StreamUrlUnavailable"];
            _liveStatusLabel.SetText(err);
            _services.Accessibility.Announce(err, assertive: true);
            return;
        }

        if (!GtkBuilders.CopyToClipboard(_window, url))
        {
            var err = _services.Localization["Msg_CopyUrlFailed"];
            _liveStatusLabel.SetText(err);
            _services.Accessibility.Announce(err, assertive: true);
            return;
        }

        var msg = string.IsNullOrWhiteSpace(st.Name)
            ? _services.Localization["Msg_StreamUrlCopiedGeneric"]
            : _services.Localization.Format("Msg_StreamUrlCopied", st.Name);
        _liveStatusLabel.SetText(msg);
        _services.Accessibility.Announce(msg, assertive: true);
    }

    private void SyncSelectedStationFromList()
    {
        var row = _stationList.GetSelectedRow();
        if (row is not null)
        {
            var idx = row.GetIndex();
            if (idx >= 0 && idx < _displayedStations.Count)
                _selectedStation = _displayedStations[idx];
        }
        else if (_selectedStation is null && _displayedStations.Count > 0)
        {
            _selectedStation = _displayedStations[0];
        }
    }

    private Gio.Menu BuildStationContextMenuModel()
    {
        var loc = _services.Localization;
        var menu = Gio.Menu.New();
        menu.Append(loc["Btn_Play"], "app.station-play");
        menu.Append(loc["Ctx_QuickAddFavorite"], "app.station-favorite");
        menu.Append(loc["Ctx_RecordStation"], "app.station-record");
        menu.Append(loc["Btn_CopyUrl"], "app.copy-stream-url");
        menu.Append(loc["Btn_ShareStation"], "app.station-share");
        menu.Append(loc["Ctx_OpenWebsite"], "app.station-website");
        return menu;
    }

    private void AttachStationContextMenu()
    {
        var rightClick = Gtk.GestureClick.New();
        rightClick.SetButton(3);
        rightClick.OnPressed += (_, args) =>
        {
            var row = _stationList.GetRowAtY((int)args.Y);
            if (row is not null)
            {
                _stationList.SelectRow(row);
                var idx = row.GetIndex();
                if (idx >= 0 && idx < _displayedStations.Count)
                {
                    _selectedStation = _displayedStations[idx];
                    UpdateFavoriteButtonLabel();
                }
            }
            ShowStationContextMenu();
        };
        _stationList.AddController(rightClick);

        var listKeyCtrl = Gtk.EventControllerKey.New();
        listKeyCtrl.OnKeyPressed += (_, args) =>
        {
            var keyName = Gdk.Functions.KeyvalName(args.Keyval) ?? string.Empty;
            var isMenuKey = keyName.Equals("Menu", StringComparison.OrdinalIgnoreCase);
            var isShiftF10 = args.State.HasFlag(Gdk.ModifierType.ShiftMask) &&
                             keyName.Equals("F10", StringComparison.OrdinalIgnoreCase);
            if (!isMenuKey && !isShiftF10) return false;

            SyncSelectedStationFromList();
            ShowStationContextMenu();
            return true;
        };
        _stationList.AddController(listKeyCtrl);
    }

    private void ShowStationContextMenu()
    {
        SyncSelectedStationFromList();
        if (_selectedStation is null && _services.Player.CurrentStation is null) return;
        _stationMenuButton.SetMenuModel(BuildStationContextMenuModel());
        _stationMenuButton.Popup();
    }

    private void ShareSelectedStation()
    {
        var st = _selectedStation ?? _services.Player.CurrentStation;
        if (st is null) return;
        var msg = StationShareService.BuildShareMessage(st, _services.Localization);
        GtkBuilders.CopyToClipboard(_window, msg);
        AppDialogs.ShowMessage(_window, _services, _services.Localization["Btn_ShareStation"], msg);
    }

    private void OpenSelectedWebsite()
    {
        var st = _selectedStation ?? _services.Player.CurrentStation;
        if (st is null || string.IsNullOrWhiteSpace(st.Homepage)) return;
        LicenseContentProvider.TryOpenExternalUri(st.Homepage, _services.Log);
    }

    private void AnnounceNowPlayingDetails()
    {
        var st = _services.Player.CurrentStation;
        var msg = st is null
            ? _services.Localization["Status_Stopped"]
            : $"Now Playing: {st.Name} ({st.Country}). Track: {_services.MediaControls.CurrentTitle}. Volume: {_services.Player.Volume}%.";
        _services.Accessibility.Announce(msg, assertive: true, force: true);
    }

    private void AnnounceStreamAndRecordingDetails()
    {
        var q = _services.Player.CurrentAudioQuality.FormatDisplaySummary();
        var rec = _services.Recorder.IsRecording
            ? $"Recording active: {_services.Recorder.Elapsed:hh\\:mm\\:ss}"
            : "Not recording";
        var msg = $"Stream quality: {(string.IsNullOrWhiteSpace(q) ? "Unknown" : q)}. {rec}.";
        _services.Accessibility.Announce(msg, assertive: true, force: true);
    }

    public void OpenSettings(string? initialTabId = null)
    {
        var dlg = new SettingsWindow(_window, _services, OnSettingsApplied, initialTabId);
        dlg.Present();
    }

    private void OnSettingsApplied()
    {
        PopulateNavigationList();
        ApplyLayoutVisibility();
        _window.SetTitle($"Dare World Radio Linux {LicenseContentProvider.AppVersion}");
    }

    private void ApplyLayoutVisibility()
    {
        var mode = _services.Settings.Current.MenuLayoutMode;
        _menuBar.SetVisible(true);
        _sidebarBox.SetVisible(mode == MenuLayoutMode.LegacySidebar || !_services.Settings.Current.CompactMode);
        _liveStatusLabel.SetVisible(_services.Settings.Current.ShowBottomStatusBar);
    }

    private void SubscribeServiceEvents()
    {
        _services.Accessibility.AnnouncementRequested += (_, ann) =>
        {
            GtkBuilders.RunOnMainThread(() =>
                GtkAccessibility.AnnounceToOrca(_window, _liveStatusLabel, ann.Message, ann.Assertive));
        };

        _services.Player.StateChanged += (_, args) =>
        {
            GtkBuilders.RunOnMainThread(() =>
            {
                var stName = args.Station?.Name ?? _services.Localization["Status_Stopped"];
                _nowPlayingStationLabel.SetText($"{stName} — {args.Status}");
                _playPauseButton.SetLabel(args.Status == PlaybackStatus.Playing
                    ? _services.Localization["Btn_Pause"]
                    : _services.Localization["Btn_Play"]);
                _services.MediaControls.UpdatePlaybackState(args.Status, args.Station);
                if (args.Status == PlaybackStatus.Playing)
                {
                    _autoSkipCoordinator.Reset();
                    _services.Accessibility.AnnouncePlayback($"Playing {stName}");
                }
                else if (args.Status == PlaybackStatus.Error)
                {
                    var errText = !string.IsNullOrWhiteSpace(args.MessageKey) && _services.Localization.HasKey(args.MessageKey)
                        ? _services.Localization[args.MessageKey]
                        : (args.Detail ?? _services.Localization["Err_StreamUnavailable"]);
                    _liveStatusLabel.SetText(errText);
                    _services.Accessibility.Announce($"Stream error: {errText}", assertive: true);

                    if (_services.Settings.Current.AutoSkipBrokenStation &&
                        PlaybackQueueNavigator.IsAutoSkipEligibleError(args.MessageKey))
                    {
                        var failedStation = args.Station ?? _services.Player.CurrentStation;
                        _ = TryAutoSkipBrokenStationAsync(failedStation, args.MessageKey);
                    }
                }
            });
        };

        _services.Player.NowPlayingInfoChanged += (_, info) =>
        {
            GtkBuilders.RunOnMainThread(() =>
            {
                if (!_services.Settings.Current.ShowSongMetadata) return;
                var display = info.DisplayText;
                if (!string.IsNullOrWhiteSpace(display))
                {
                    _nowPlayingTrackLabel.SetText(display);
                    _services.MediaControls.UpdatePlaybackState(_services.Player.Status, _services.Player.CurrentStation, display);
                    _services.Accessibility.AnnounceSong($"Now playing: {display}");
                }
            });
        };

        _services.Player.ElapsedChanged += (_, elapsed) =>
        {
            GtkBuilders.RunOnMainThread(() =>
            {
                var q = _services.Player.CurrentAudioQuality.FormatDisplaySummary();
                var text = string.IsNullOrWhiteSpace(q)
                    ? $"{elapsed:hh\\:mm\\:ss}"
                    : $"{elapsed:hh\\:mm\\:ss} • {q}";
                _qualityAndTimeLabel.SetText(text);
            });
        };

        _services.Recorder.ProgressUpdated += (_, prog) =>
        {
            GtkBuilders.RunOnMainThread(() =>
            {
                _recordingStatusLabel.SetText($"● REC {prog.Elapsed:hh\\:mm\\:ss} ({prog.FileSizeBytes / 1024.0:0.0} KB)");
            });
        };
    }

    private void AttachKeyboardShortcuts()
    {
        var keyCtrl = Gtk.EventControllerKey.New();
        keyCtrl.OnKeyPressed += (sender, args) =>
        {
            var mods = ShortcutModifiers.None;
            if (args.State.HasFlag(Gdk.ModifierType.ControlMask)) mods |= ShortcutModifiers.Control;
            if (args.State.HasFlag(Gdk.ModifierType.ShiftMask)) mods |= ShortcutModifiers.Shift;
            if (args.State.HasFlag(Gdk.ModifierType.AltMask)) mods |= ShortcutModifiers.Alt;
            if (args.State.HasFlag(Gdk.ModifierType.SuperMask)) mods |= ShortcutModifiers.Super;

            var keyName = Gdk.Functions.KeyvalName(args.Keyval) ?? string.Empty;
            var action = _services.Shortcuts.FindAction(mods, keyName);

            if (action is null && mods == ShortcutModifiers.Alt && keyName.Equals("x", StringComparison.OrdinalIgnoreCase))
            {
                _ = NavigateToSectionAsync("Balkan");
                return true;
            }

            if (action is null) return false;
            return ExecuteShortcutAction(action);
        };
        _window.AddController(keyCtrl);
    }

    private bool ExecuteShortcutAction(string action)
    {
        switch (action)
        {
            case ShortcutActionNames.FocusSearch: _searchEntry.GrabFocus(); return true;
            case ShortcutActionNames.PlayPause:
            case ShortcutActionNames.QuickPlayStop: _ = TogglePlayPauseAsync(); return true;
            case ShortcutActionNames.Stop: _ = StopPlaybackAsync(); return true;
            case ShortcutActionNames.VolumeUp: AdjustVolume(_services.Settings.Current.VolumeStepPercent); return true;
            case ShortcutActionNames.VolumeDown: AdjustVolume(-_services.Settings.Current.VolumeStepPercent); return true;
            case ShortcutActionNames.ToggleMute: ToggleMute(); return true;
            case ShortcutActionNames.ToggleFavorite:
            case ShortcutActionNames.QuickAddFavorite: _ = ToggleFavoriteSelectedAsync(); return true;
            case ShortcutActionNames.RefreshDatabase: _ = RefreshCatalogAsync(); return true;
            case ShortcutActionNames.OpenHistory: _ = NavigateToSectionAsync("History"); return true;
            case ShortcutActionNames.OpenFavorites: _ = NavigateToSectionAsync("Favorites"); return true;
            case ShortcutActionNames.ToggleRecording:
            case ShortcutActionNames.QuickRecord: _ = ToggleRecordingAsync(); return true;
            case ShortcutActionNames.RecordSingleSong: _ = RecordSingleSongAsync(); return true;
            case ShortcutActionNames.OpenRecordings: _ = NavigateToSectionAsync("Recordings"); return true;
            case ShortcutActionNames.CopyStreamUrl: CopySelectedUrl(); return true;
            case ShortcutActionNames.PlayRandomStation: _ = PlayRandomStationAsync(); return true;
            case ShortcutActionNames.CheckUpdates: AppDialogs.ShowUpdateDialog(_window, _services); return true;
            case ShortcutActionNames.NextStation: _ = PlayAdjacentStationAsync(1); return true;
            case ShortcutActionNames.PreviousStation: _ = PlayAdjacentStationAsync(-1); return true;
            case ShortcutActionNames.AnnounceNowPlaying: AnnounceNowPlayingDetails(); return true;
            case ShortcutActionNames.AnnounceStreamInfo: AnnounceStreamAndRecordingDetails(); return true;
            case ShortcutActionNames.OpenPreferences: OpenSettings(); return true;
            case ShortcutActionNames.OpenScheduledRecordings: AppDialogs.ShowScheduledRecordingsDialog(_window, _services, _selectedStation); return true;
            case ShortcutActionNames.ToggleCompactWindow:
                _services.Settings.Current.CompactMode = !_services.Settings.Current.CompactMode;
                ApplyLayoutVisibility();
                return true;
            default: return false;
        }
    }

    private void RequestExit()
    {
        if (_services.Settings.Current.ConfirmBeforeExit)
        {
            AppDialogs.ShowConfirm(_window, _services, _services.Localization["Tray_Exit"],
                "Exit Dare World Radio Linux?", PerformExit);
        }
        else
        {
            PerformExit();
        }
    }

    private void PerformExit()
    {
        ReleaseSleepInhibitor();
        _services.Settings.Save(_services.Settings.Current);
        if (_services.Settings.Current.AutoClearHistoryOnExit)
            _ = _services.Database.ClearHistoryAsync();
        _window.Close();
        _app.Quit();
    }

    private void ReleaseSleepInhibitor()
    {
        try
        {
            if (_sleepInhibitorProcess is not null && !_sleepInhibitorProcess.HasExited)
                _sleepInhibitorProcess.Kill();
            _sleepInhibitorProcess?.Dispose();
        }
        catch { }
        _sleepInhibitorProcess = null;
    }
}
