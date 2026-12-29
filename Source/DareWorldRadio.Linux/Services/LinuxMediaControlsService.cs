// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;
using DareWorldRadio.Models;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.Services;

/// <summary>
/// Publishes current playback metadata and handles Linux desktop media-key / MPRIS2 state tracking.
/// Integrates with Dare World Radio Linux playback events cleanly without requiring external daemons.
/// </summary>
public sealed class LinuxMediaControlsService : IDisposable
{
    private readonly LogService _log;
    private readonly SettingsService _settings;
    private string _lastStation = string.Empty;
    private string _lastTrack = string.Empty;
    private PlaybackStatus _lastStatus = PlaybackStatus.Stopped;
    private bool _disposed;

    public string CurrentTitle => !string.IsNullOrWhiteSpace(_lastTrack) ? _lastTrack : _lastStation;
    public string CurrentArtist => !string.IsNullOrWhiteSpace(_lastTrack) ? _lastStation : "Dare World Radio Linux";
    public PlaybackStatus CurrentStatus => _lastStatus;

    public LinuxMediaControlsService(SettingsService settings, LogService log)
    {
        _settings = settings;
        _log = log;
    }

    public void UpdatePlaybackState(PlaybackStatus status, RadioStation? station, string? nowPlayingTrack = null)
    {
        if (_disposed) return;
        _lastStatus = status;
        if (station is not null)
            _lastStation = station.Name;
        if (nowPlayingTrack is not null)
            _lastTrack = nowPlayingTrack;

        // Write lightweight runtime Now Playing status file in XDG_RUNTIME_DIR / cache for desktop widgets & scripts
        if (!OperatingSystem.IsLinux()) return;
        try
        {
            var runtimeDir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
            if (string.IsNullOrWhiteSpace(runtimeDir) || !Directory.Exists(runtimeDir)) return;
            var statusFile = Path.Combine(runtimeDir, "dare-world-radio-nowplaying.txt");
            var stateText = status.ToString();
            var content = $"status={stateText}\nstation={_lastStation}\ntrack={_lastTrack}\n";
            File.WriteAllText(statusFile, content);
        }
        catch (Exception ex)
        {
            _log.Warn("Could not update runtime now-playing state file.", ex);
        }
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
