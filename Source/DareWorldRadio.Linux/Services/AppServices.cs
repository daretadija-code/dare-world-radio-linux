// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using DareWorldRadio.Models;
using DareWorldRadio.Services;
using DareWorldRadio.Services.Sources;

namespace DareWorldRadio.Linux.Services;

/// <summary>
/// Central composition root for all modular Dare World Radio Linux services.
/// </summary>
public sealed class AppServices : IDisposable
{
    public AppPaths Paths { get; }
    public LogService Log { get; }
    public SettingsService Settings { get; }
    public LocalizationService Localization { get; }
    public ShortcutService Shortcuts { get; }
    public AccessibilityService Accessibility { get; }
    public LinuxNotificationService Notifications { get; }
    public DatabaseService Database { get; }
    public NavigationStateService NavigationState { get; }
    public LocalStreamProxyService StreamProxy { get; }
    public AudioEqualizerEngine EqualizerEngine { get; }
    public RadioPlayerService Player { get; }
    public RecordingService Recorder { get; }
    public ScheduledRecordingService ScheduledRecordings { get; }
    public UpdateService Updater { get; }
    public VersionHistoryService VersionHistory { get; }
    public GitHubDownloadStatsService DownloadStats { get; }
    public FavoritesCloudSyncService CloudSync { get; }
    public StationProblemReportService ProblemReports { get; }
    public GitHubSubmissionService Submissions { get; }
    public EmailClientLauncherService EmailLauncher { get; }
    public RadioBrowserApiService RadioBrowserApi { get; }
    public CentralCatalogSyncService CentralCatalogSync { get; }
    public MultiSourceCatalogService MultiSourceCatalog { get; }
    public StreamCatalogAuditService StreamAudit { get; }
    public LinuxMediaControlsService MediaControls { get; }

    public AppServices(string? overrideDataDirectory = null)
    {
        Paths = new AppPaths(overrideDataDirectory);
        Log = new LogService(Paths);
        Settings = new SettingsService(Paths, Log);
        Localization = new LocalizationService(Paths, Log);
        Localization.SetLanguage(Settings.Current.LanguageCode);

        Shortcuts = new ShortcutService();
        Shortcuts.LoadFromMap(Settings.Current.Shortcuts);

        Accessibility = new AccessibilityService(Settings, Log);
        Notifications = new LinuxNotificationService(Settings, Accessibility, Log);
        Database = new DatabaseService(Paths, Log);
        NavigationState = new NavigationStateService(Paths, Log);
        StreamProxy = new LocalStreamProxyService(Log);
        EqualizerEngine = new AudioEqualizerEngine(Log);
        Player = new RadioPlayerService(Log, Database, Settings, Paths.LibVlcDirectory);
        Recorder = new RecordingService(Paths, Settings, Log, StreamProxy);
        ScheduledRecordings = new ScheduledRecordingService(Paths, Recorder, Log);
        Updater = new UpdateService(Paths, Log);
        VersionHistory = new VersionHistoryService(Log);
        DownloadStats = new GitHubDownloadStatsService(Paths, Log);
        CloudSync = new FavoritesCloudSyncService(Paths, Database, Log);
        ProblemReports = new StationProblemReportService(Log, Paths);
        Submissions = new GitHubSubmissionService(Log);
        EmailLauncher = new EmailClientLauncherService(Log);
        RadioBrowserApi = new RadioBrowserApiService(Log);
        CentralCatalogSync = new CentralCatalogSyncService(Database, Log);
        MultiSourceCatalog = new MultiSourceCatalogService(Paths, Database, Log);
        StreamAudit = new StreamCatalogAuditService();
        MediaControls = new LinuxMediaControlsService(Settings, Log);
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await Database.InitializeAsync(ct);
        var initialVol = Settings.Current.RestoreLastVolumeOnStartup
            ? Settings.Current.LastVolume
            : Settings.Current.DefaultVolume;
        if (Settings.Current.SafeStartupVolumeCapEnabled && initialVol > 70)
            initialVol = 70;
        Player.SetVolume(initialVol);
        ScheduledRecordings.Start();
    }

    public void Dispose()
    {
        try { Recorder.Dispose(); } catch { }
        try { Player.Dispose(); } catch { }
        try { EqualizerEngine.Dispose(); } catch { }
        try { StreamProxy.Dispose(); } catch { }
        try { Updater.Dispose(); } catch { }
        try { DownloadStats.Dispose(); } catch { }
        try { MediaControls.Dispose(); } catch { }
        try { ScheduledRecordings.Dispose(); } catch { }
        try { CentralCatalogSync.Dispose(); } catch { }
        try { Submissions.Dispose(); } catch { }
    }
}
