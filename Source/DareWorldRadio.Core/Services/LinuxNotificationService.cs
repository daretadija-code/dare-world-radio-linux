// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;

namespace DareWorldRadio.Services;

/// <summary>
/// Sends Freedesktop desktop notifications on Linux via notify-send (libnotify)
/// while respecting SilentNotificationsMode and forwarding accessible messages to Orca.
/// </summary>
public sealed class LinuxNotificationService
{
    private readonly SettingsService _settings;
    private readonly AccessibilityService _a11y;
    private readonly LogService _log;

    public LinuxNotificationService(SettingsService settings, AccessibilityService a11y, LogService log)
    {
        _settings = settings;
        _a11y = a11y;
        _log = log;
    }

    public void Notify(string title, string body, bool urgent = false)
    {
        if (!_settings.Current.TrayNotificationsEnabled || _settings.Current.SilentNotificationsMode)
            return;

        _a11y.Announce($"{title}. {body}", assertive: urgent);

        if (!OperatingSystem.IsLinux())
            return;

        try
        {
            var urgency = urgent ? "critical" : "normal";
            Process.Start(new ProcessStartInfo
            {
                FileName = "notify-send",
                ArgumentList =
                {
                    "--app-name=Dare World Radio Linux",
                    "--icon=dare-world-radio-linux",
                    $"--urgency={urgency}",
                    title,
                    body
                },
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch (Exception ex)
        {
            _log.Warn("Could not send Freedesktop desktop notification via notify-send.", ex);
        }
    }
}
