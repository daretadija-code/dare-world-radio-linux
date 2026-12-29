// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.IO;
using System.Text;
using System.Text.Json;
using DareWorldRadio.Models;

namespace DareWorldRadio.Services;

/// <summary>
/// Persists Dare World Radio Linux settings atomically in XDG Config (~/.config/dare-world-radio/settings.json)
/// with 0600 permissions, corrupt-file quarantine, and XDG Autostart (~/.config/autostart/*.desktop) support.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly AppPaths _paths;
    private readonly LogService _log;

    public AppSettings Current { get; private set; } = new();
    public bool SettingsFileExistedOnLoad { get; private set; }

    public SettingsService(AppPaths paths, LogService log)
    {
        _paths = paths;
        _log = log;
        Load();
    }

    public AppSettings Load()
    {
        try
        {
            SettingsFileExistedOnLoad = File.Exists(_paths.SettingsFilePath);
            if (SettingsFileExistedOnLoad)
            {
                var json = File.ReadAllText(_paths.SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.EnsureValidDefaults();
                    Current = loaded;
                    return Current;
                }
            }
        }
        catch (Exception ex)
        {
            _log.Error("Failed to load settings file, quarantining corrupt file and using defaults.", ex);
            SettingsFileExistedOnLoad = false;
            try
            {
                if (File.Exists(_paths.SettingsFilePath))
                {
                    var backupPath = $"{_paths.SettingsFilePath}.corrupt.{DateTime.Now:yyyyMMdd_HHmmss}";
                    File.Copy(_paths.SettingsFilePath, backupPath, overwrite: true);
                }
            }
            catch
            {
                // Ignore quarantine backup errors
            }
        }

        Current = new AppSettings();
        Current.EnsureValidDefaults();
        return Current;
    }

    public void Save(AppSettings settings)
    {
        settings.EnsureValidDefaults();

        try
        {
            _paths.EnsureDirectoriesExist();
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            var tempPath = _paths.SettingsFilePath + ".tmp";
            File.WriteAllText(tempPath, json, Encoding.UTF8);
            LinuxSecretStore.ApplyOwnerOnlyPermissions(tempPath);
            File.Move(tempPath, _paths.SettingsFilePath, overwrite: true);
            LinuxSecretStore.ApplyOwnerOnlyPermissions(_paths.SettingsFilePath);

            Current = settings;
            ApplyAutostartEntry(settings.StartWithWindows, settings.StartMinimized);
        }
        catch (Exception ex)
        {
            _log.Error("Failed to save settings.", ex);
            throw;
        }
    }

    public AppSettings ResetToDefaults()
    {
        var defaults = new AppSettings();
        defaults.EnsureValidDefaults();
        Save(defaults);
        return defaults;
    }

    public static string BuildAutostartDesktopEntry(string executablePath, bool startMinimized)
    {
        var cleanPath = (executablePath ?? "dare-world-radio-linux").Trim().Trim('"');
        var execLine = cleanPath.Contains(' ') ? $"\"{cleanPath}\"" : cleanPath;
        if (startMinimized)
            execLine += " --minimized";

        return $"""
[Desktop Entry]
Type=Application
Version=1.0
Name=Dare World Radio Linux
Comment=Accessible worldwide internet radio player for Linux
Exec={execLine}
Icon=dare-world-radio-linux
Terminal=false
Categories=AudioVideo;Audio;Player;Network;
X-GNOME-Autostart-enabled=true
""";
    }

    private void ApplyAutostartEntry(bool enable, bool startMinimized)
    {
        if (_paths.IsPortableMode)
            return;

        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsFreeBSD())
            return;

        try
        {
            var autostartFile = _paths.AutostartDesktopFilePath;
            if (enable)
            {
                Directory.CreateDirectory(_paths.AutostartDirectory);
                var exePath = Environment.GetEnvironmentVariable("APPIMAGE")
                              ?? Environment.ProcessPath
                              ?? "/usr/bin/dare-world-radio-linux";
                var content = BuildAutostartDesktopEntry(exePath, startMinimized);
                File.WriteAllText(autostartFile, content, Encoding.UTF8);
            }
            else if (File.Exists(autostartFile))
            {
                File.Delete(autostartFile);
            }
        }
        catch (Exception ex)
        {
            _log.Warn("Could not update XDG autostart desktop entry.", ex);
        }
    }
}
