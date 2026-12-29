// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.IO;

namespace DareWorldRadio.Services;

/// <summary>
/// Resolves XDG-compliant Linux directories (~/.config/dare-world-radio, ~/.local/share/dare-world-radio,
/// ~/.cache/dare-world-radio, XDG Music recordings) and Portable mode (portable.flag) cleanly.
/// </summary>
public sealed class AppPaths
{
    public const string AppFolderSlug = "dare-world-radio";

    public string BaseDirectory { get; }
    public string ConfigDirectory { get; }
    public string DataDirectory { get; }
    public string CacheDirectory { get; }
    public string DatabaseDirectory { get; }
    public string DatabaseFilePath { get; }
    public string? BundledDatabaseFilePath { get; }
    public string? BundledDatabaseGzipPath { get; }
    public string LogsDirectory { get; }
    public string DefaultRecordingsDirectory { get; }
    public string UpdatesDirectory { get; }
    public string SettingsFilePath { get; }
    public string LocalStateDirectory { get; }
    public string NavigationStateFilePath { get; }
    public string LocalizationDirectory { get; }
    public string VoiceModelsDirectory { get; }
    public string BundledVoiceModelsDirectory { get; }
    public string AutostartDirectory { get; }
    public string AutostartDesktopFilePath { get; }
    public string? LibVlcDirectory { get; }
    public bool IsPortableMode { get; }
    public bool IsAppImageMode { get; }

    public AppPaths(string? overrideDataDirectory = null, string? bundledDatabasePathOverride = null)
    {
        var processDir = Path.GetDirectoryName(Environment.ProcessPath);
        BaseDirectory = !string.IsNullOrWhiteSpace(processDir) && Directory.Exists(processDir)
            ? processDir
            : AppContext.BaseDirectory;

        IsAppImageMode = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APPIMAGE"));

        if (!string.IsNullOrWhiteSpace(overrideDataDirectory))
        {
            IsPortableMode = true;
            DataDirectory = overrideDataDirectory;
            ConfigDirectory = overrideDataDirectory;
            CacheDirectory = Path.Combine(overrideDataDirectory, "Cache");
            LocalStateDirectory = overrideDataDirectory;
        }
        else
        {
            var exeName = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? string.Empty);
            var portableFlag = File.Exists(Path.Combine(BaseDirectory, "portable.flag"));
            IsPortableMode = portableFlag || exeName.Contains("Portable", StringComparison.OrdinalIgnoreCase);

            if (IsPortableMode)
            {
                var portableData = Path.Combine(BaseDirectory, "Data");
                if (CanCreateOrWriteDirectory(portableData))
                {
                    DataDirectory = portableData;
                    ConfigDirectory = Path.Combine(portableData, "Config");
                    CacheDirectory = Path.Combine(portableData, "Cache");
                    LocalStateDirectory = portableData;
                }
                else
                {
                    (ConfigDirectory, DataDirectory, CacheDirectory) = ResolveXdgDirectories();
                    LocalStateDirectory = DataDirectory;
                }
            }
            else
            {
                (ConfigDirectory, DataDirectory, CacheDirectory) = ResolveXdgDirectories();
                LocalStateDirectory = DataDirectory;
            }
        }

        DatabaseDirectory = Path.Combine(DataDirectory, "Database");
        LogsDirectory = Path.Combine(CacheDirectory, "Logs");
        DefaultRecordingsDirectory = ResolveDefaultRecordingsDirectory(overrideDataDirectory);
        UpdatesDirectory = Path.Combine(CacheDirectory, "Updates");
        VoiceModelsDirectory = Path.Combine(DataDirectory, "VoiceModels");
        DatabaseFilePath = Path.Combine(DatabaseDirectory, "dare_world_radio.db");
        SettingsFilePath = Path.Combine(ConfigDirectory, "settings.json");
        NavigationStateFilePath = Path.Combine(LocalStateDirectory, "navigation_state.json");

        var xdgConfigHome = GetXdgPath("XDG_CONFIG_HOME", ".config");
        AutostartDirectory = Path.Combine(xdgConfigHome, "autostart");
        AutostartDesktopFilePath = Path.Combine(AutostartDirectory, "dare-world-radio-linux.desktop");

        BundledVoiceModelsDirectory = ResolveResourceDirectory("VoiceModels", Path.Combine("Resources", "VoiceModels"));
        LocalizationDirectory = ResolveResourceDirectory("Localization", Path.Combine("Resources", "Localization"));
        LibVlcDirectory = ResolveLibVlcDirectory(BaseDirectory);

        (BundledDatabaseFilePath, BundledDatabaseGzipPath) = ResolveBundledDatabasePaths(
            overrideDataDirectory,
            bundledDatabasePathOverride);

        EnsureDirectoriesExist();
    }

    private static (string Config, string Data, string Cache) ResolveXdgDirectories()
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsFreeBSD())
        {
            var configHome = GetXdgPath("XDG_CONFIG_HOME", ".config");
            var dataHome = GetXdgPath("XDG_DATA_HOME", Path.Combine(".local", "share"));
            var cacheHome = GetXdgPath("XDG_CACHE_HOME", ".cache");
            return (
                Path.Combine(configHome, AppFolderSlug),
                Path.Combine(dataHome, AppFolderSlug),
                Path.Combine(cacheHome, AppFolderSlug)
            );
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var root = Path.Combine(localAppData, "Dare World Radio Linux");
        return (root, root, Path.Combine(root, "Cache"));
    }

    private static string GetXdgPath(string envVar, string fallbackRelativeToHome)
    {
        var envVal = Environment.GetEnvironmentVariable(envVar);
        if (!string.IsNullOrWhiteSpace(envVal) && Path.IsPathRooted(envVal))
            return envVal;

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(home))
            home = Environment.GetEnvironmentVariable("HOME") ?? Path.GetTempPath();
        return Path.Combine(home, fallbackRelativeToHome);
    }

    private string ResolveDefaultRecordingsDirectory(string? overrideDataDirectory)
    {
        if (!string.IsNullOrWhiteSpace(overrideDataDirectory) || IsPortableMode)
            return Path.Combine(DataDirectory, "Recordings");

        try
        {
            var music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if (!string.IsNullOrWhiteSpace(music))
            {
                var candidate = Path.Combine(music, "DareWorldRadio");
                if (CanCreateOrWriteDirectory(candidate))
                    return candidate;
            }
        }
        catch
        {
            // Fall through to DataDirectory
        }

        return Path.Combine(DataDirectory, "Recordings");
    }

    private string ResolveResourceDirectory(string rootFolderName, string relativeUnderResources)
    {
        var candidates = new List<string>
        {
            Path.Combine(BaseDirectory, relativeUnderResources),
            Path.Combine(AppContext.BaseDirectory, relativeUnderResources),
            Path.Combine(BaseDirectory, rootFolderName),
            Path.Combine(AppContext.BaseDirectory, rootFolderName),
            Path.Combine("/usr/share/dare-world-radio-linux", rootFolderName),
            Path.Combine("/usr/share/dare-world-radio-linux", relativeUnderResources)
        };

        var appDir = Environment.GetEnvironmentVariable("APPDIR");
        if (!string.IsNullOrWhiteSpace(appDir))
        {
            candidates.Add(Path.Combine(appDir, "usr", "share", "dare-world-radio-linux", rootFolderName));
            candidates.Add(Path.Combine(appDir, "usr", "lib", "dare-world-radio-linux", relativeUnderResources));
        }

        var devRoot = TryFindProjectRoot(BaseDirectory) ?? TryFindProjectRoot(AppContext.BaseDirectory);
        if (devRoot is not null)
        {
            candidates.Add(Path.Combine(devRoot, rootFolderName));
            candidates.Add(Path.Combine(devRoot, relativeUnderResources));
        }

        foreach (var dir in candidates)
        {
            if (Directory.Exists(dir))
                return dir;
        }

        return candidates[0];
    }

    private (string? DbPath, string? GzipPath) ResolveBundledDatabasePaths(
        string? overrideDataDirectory,
        string? bundledDatabasePathOverride)
    {
        if (!string.IsNullOrWhiteSpace(bundledDatabasePathOverride))
        {
            if (File.Exists(bundledDatabasePathOverride))
            {
                return bundledDatabasePathOverride.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
                    ? (null, bundledDatabasePathOverride)
                    : (bundledDatabasePathOverride, null);
            }
            return (null, null);
        }

        // Isolated test directories start empty unless explicitly provided
        if (!string.IsNullOrWhiteSpace(overrideDataDirectory))
            return (null, null);

        var dbDir = ResolveResourceDirectory("Database", Path.Combine("Resources", "Database"));
        var targetFull = Path.GetFullPath(DatabaseFilePath);

        string[] dbCandidates =
        [
            Path.Combine(BaseDirectory, "Resources", "Database", "dare_world_radio.db"),
            Path.Combine(AppContext.BaseDirectory, "Resources", "Database", "dare_world_radio.db"),
            Path.Combine(dbDir, "dare_world_radio.db"),
            "/usr/share/dare-world-radio-linux/Database/dare_world_radio.db"
        ];

        string? resolvedDb = null;
        foreach (var candidate in dbCandidates)
        {
            if (File.Exists(candidate) &&
                !string.Equals(Path.GetFullPath(candidate), targetFull, StringComparison.OrdinalIgnoreCase))
            {
                resolvedDb = candidate;
                break;
            }
        }

        string[] gzCandidates =
        [
            Path.Combine(BaseDirectory, "Resources", "Database", "catalog.db.gz"),
            Path.Combine(AppContext.BaseDirectory, "Resources", "Database", "catalog.db.gz"),
            Path.Combine(dbDir, "catalog.db.gz"),
            "/usr/share/dare-world-radio-linux/Database/catalog.db.gz"
        ];

        string? resolvedGz = null;
        foreach (var candidate in gzCandidates)
        {
            if (File.Exists(candidate))
            {
                resolvedGz = candidate;
                break;
            }
        }

        return (resolvedDb, resolvedGz);
    }

    private static string? ResolveLibVlcDirectory(string baseDir)
    {
        string[] candidates =
        [
            Path.Combine(baseDir, "libvlc", "linux-x64"),
            Path.Combine(AppContext.BaseDirectory, "libvlc", "linux-x64"),
            "/usr/lib/x86_64-linux-gnu",
            "/usr/lib64",
            "/usr/lib"
        ];

        foreach (var dir in candidates)
        {
            if (Directory.Exists(dir) &&
                (File.Exists(Path.Combine(dir, "libvlc.so.5")) || File.Exists(Path.Combine(dir, "libvlc.so"))))
            {
                return dir;
            }
        }

        return null;
    }

    public void EnsureDirectoriesExist()
    {
        TryCreateDirectory(ConfigDirectory);
        TryCreateDirectory(DataDirectory);
        TryCreateDirectory(CacheDirectory);
        TryCreateDirectory(LocalStateDirectory);
        TryCreateDirectory(DatabaseDirectory);
        TryCreateDirectory(LogsDirectory);
        TryCreateDirectory(DefaultRecordingsDirectory);
        TryCreateDirectory(UpdatesDirectory);
    }

    private static void TryCreateDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        Directory.CreateDirectory(path);
    }

    private static bool CanCreateOrWriteDirectory(string dirPath)
    {
        try
        {
            Directory.CreateDirectory(dirPath);
            var probe = Path.Combine(dirPath, $".dwr_probe_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsCloudSyncedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var norm = path.Replace('\\', '/');
        return norm.Contains("/OneDrive", StringComparison.OrdinalIgnoreCase)
            || norm.Contains("/Dropbox", StringComparison.OrdinalIgnoreCase)
            || norm.Contains("/Nextcloud", StringComparison.OrdinalIgnoreCase)
            || norm.Contains("/Google Drive", StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryFindProjectRoot(string startDir)
    {
        try
        {
            var current = new DirectoryInfo(startDir);
            for (var i = 0; i < 8 && current is not null; i++)
            {
                if (Directory.Exists(Path.Combine(current.FullName, "Localization")) &&
                    Directory.Exists(Path.Combine(current.FullName, "Database")))
                {
                    return current.FullName;
                }
                current = current.Parent;
            }
        }
        catch
        {
            // Ignore filesystem traversal issues
        }
        return null;
    }
}
