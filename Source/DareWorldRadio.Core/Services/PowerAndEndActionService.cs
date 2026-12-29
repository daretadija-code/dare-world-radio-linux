// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;
using DareWorldRadio.Models;

namespace DareWorldRadio.Services;

/// <summary>
/// Executes Linux power actions (systemctl suspend / systemctl poweroff) for Sleep Timer
/// and Scheduled Recording with mandatory explicit user confirmation, plus systemd-inhibit
/// sleep prevention while recording.
/// </summary>
public static class PowerAndEndActionService
{
    public static bool RequiresUserConfirmation(TimerEndAction action) =>
        action is TimerEndAction.SleepComputer or TimerEndAction.ShutdownComputer;

    public static void ExecutePowerAction(
        TimerEndAction action,
        LogService log,
        Func<TimerEndAction, bool>? confirmCallback = null)
    {
        if (!RequiresUserConfirmation(action)) return;

        var confirmed = confirmCallback is not null && confirmCallback(action);
        if (!confirmed)
        {
            log.Info($"Power end action '{action}' cancelled by user.");
            return;
        }

        if (!OperatingSystem.IsLinux())
        {
            log.Info($"Power action '{action}' skipped on non-Linux host.");
            return;
        }

        try
        {
            var verb = action == TimerEndAction.ShutdownComputer ? "poweroff" : "suspend";
            log.Info($"Executing confirmed Linux power action via systemctl {verb}.");
            Process.Start(new ProcessStartInfo
            {
                FileName = "systemctl",
                ArgumentList = { verb },
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch (Exception ex)
        {
            log.Error($"Failed to execute Linux power action '{action}'.", ex);
        }
    }

    public static Process? TryAcquireRecordingSleepInhibitor(LogService log)
    {
        if (!OperatingSystem.IsLinux()) return null;
        try
        {
            return Process.Start(new ProcessStartInfo
            {
                FileName = "systemd-inhibit",
                ArgumentList =
                {
                    "--what=idle:sleep",
                    "--who=Dare World Radio Linux",
                    "--why=Active radio recording in progress",
                    "sleep",
                    "86400"
                },
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        catch (Exception ex)
        {
            log.Warn("systemd-inhibit unavailable; sleep prevention disabled.", ex);
            return null;
        }
    }
}
