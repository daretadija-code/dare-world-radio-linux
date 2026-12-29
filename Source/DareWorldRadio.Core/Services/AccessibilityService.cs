// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

namespace DareWorldRadio.Services;

public sealed record AccessibilityAnnouncement(string Message, bool Assertive, DateTime TimestampUtc);

/// <summary>
/// Central accessibility announcement hub for Linux AT-SPI2 / Orca screen reader.
/// UI hosts (GTK 4 MainWindow & SettingsWindow) subscribe to AnnouncementRequested
/// and forward announcements natively via gtk_accessible_announce (GTK 4.14+) and
/// AT-SPI2 live status labels.
/// </summary>
public sealed class AccessibilityService
{
    private readonly SettingsService _settings;
    private readonly LogService _log;
    private string _lastMessage = string.Empty;
    private DateTime _lastTimestampUtc = DateTime.MinValue;

    public event EventHandler<AccessibilityAnnouncement>? AnnouncementRequested;

    public string LastAnnouncedMessage => _lastMessage;

    public AccessibilityService(SettingsService settings, LogService log)
    {
        _settings = settings;
        _log = log;
    }

    public void Announce(string? message, bool assertive = false, bool force = false)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        if (!force && !_settings.Current.AccessibleNotificationsEnabled) return;

        var clean = message.Trim();
        var now = DateTime.UtcNow;
        if (!force &&
            string.Equals(clean, _lastMessage, StringComparison.Ordinal) &&
            (now - _lastTimestampUtc) < TimeSpan.FromMilliseconds(450))
        {
            return;
        }

        _lastMessage = clean;
        _lastTimestampUtc = now;

        try
        {
            AnnouncementRequested?.Invoke(this, new AccessibilityAnnouncement(clean, assertive, now));
        }
        catch (Exception ex)
        {
            _log.Warn("Accessibility announcement dispatch failed.", ex);
        }
    }

    public void AnnouncePlayback(string message)
    {
        if (!_settings.Current.AnnouncePlaybackChanges) return;
        Announce(message, assertive: false);
    }

    public void AnnounceSong(string message)
    {
        if (!_settings.Current.AnnounceSongChanges) return;
        Announce(message, assertive: false);
    }

    public void AnnounceVolume(string message)
    {
        if (!_settings.Current.AnnounceVolumeChanges) return;
        Announce(message, assertive: false);
    }

    public void AnnounceFavorite(string message)
    {
        if (!_settings.Current.AnnounceFavoriteChanges) return;
        Announce(message, assertive: false);
    }
}
