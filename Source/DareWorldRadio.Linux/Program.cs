// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using DareWorldRadio.Linux.Services;
using DareWorldRadio.Linux.UI;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux;

public static class Program
{
    public const string ApplicationId = "org.daresoftware.DareWorldRadioLinux";

    public static int Main(string[] args)
    {
        if (args.Any(a => a is "--version" or "-v"))
        {
            Console.WriteLine($"Dare World Radio Linux {LicenseContentProvider.AppVersion}");
            return 0;
        }

        if (args.Any(a => a is "--self-check"))
        {
            var dataDir = args.SkipWhile(a => a != "--data-dir").Skip(1).FirstOrDefault();
            return RunHeadlessSelfCheck(dataDir);
        }

        var minimized = args.Any(a => a is "--minimized");
        string? openSettingsTab = null;
        string? deepLink = null;

        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--open-settings-tab" && i + 1 < args.Length)
                openSettingsTab = args[++i];
            else if (args[i].StartsWith("dareworldradio://", StringComparison.OrdinalIgnoreCase))
                deepLink = args[i];
        }

        using var services = new AppServices();
        var app = Gtk.Application.New(ApplicationId, Gio.ApplicationFlags.FlagsNone);

        MainWindow? mainWindow = null;
        app.OnActivate += (_, _) =>
        {
            if (mainWindow is null)
            {
                mainWindow = new MainWindow(app, services);
                mainWindow.Present(minimized, openSettingsTab, deepLink);
            }
            else
            {
                mainWindow.Window.Present();
            }
        };

        return app.RunWithSynchronizationContext(null);
    }

    private static int RunHeadlessSelfCheck(string? overrideDataDir = null)
    {
        try
        {
            using var services = new AppServices(overrideDataDir);
            services.InitializeAsync().GetAwaiter().GetResult();
            var stats = services.Database.GetStatsAsync().GetAwaiter().GetResult();
            Console.WriteLine($"Dare World Radio Linux {LicenseContentProvider.AppVersion} Self-Check OK");
            Console.WriteLine($"Stations: {stats.TotalStations:N0} | Countries: {stats.TotalCountries:N0}");
            Console.WriteLine($"Languages: {LocalizationService.SupportedLanguages.Count} (Default: {services.Localization.CurrentLanguageCode})");
            Console.WriteLine($"Settings Tabs: {SettingsTabRegistry.AllTabs.Count}");
            Console.WriteLine($"XDG Config: {services.Paths.ConfigDirectory}");
            Console.WriteLine($"XDG Data: {services.Paths.DataDirectory}");
            return stats.TotalStations > 0 && SettingsTabRegistry.AllTabs.Count == 30 && LocalizationService.SupportedLanguages.Count == 27
                ? 0
                : 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Self-check failed: {ex}");
            return 1;
        }
    }
}
