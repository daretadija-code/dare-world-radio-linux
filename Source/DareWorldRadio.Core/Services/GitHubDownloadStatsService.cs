// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DareWorldRadio.Services;

public enum ReleaseAssetKind
{
    SetupExe,
    PortableZip,
    UpdateZip,
    AndroidApk,
    LinuxDeb,
    LinuxRpm,
    LinuxAppImage,
    LinuxPortableTarGz,
    Auxiliary
}

public sealed class ReleaseAssetDownloadInfo
{
    public string FileName { get; set; } = string.Empty;
    public ReleaseAssetKind Kind { get; set; }
    public long DownloadCount { get; set; }
    public long SizeBytes { get; set; }

    [JsonIgnore]
    public string FileTypeLabel => Kind switch
    {
        ReleaseAssetKind.SetupExe => "Windows Setup EXE",
        ReleaseAssetKind.PortableZip => "Windows Portable ZIP",
        ReleaseAssetKind.UpdateZip => "Windows Update ZIP",
        ReleaseAssetKind.AndroidApk => "Android APK",
        ReleaseAssetKind.LinuxDeb => "Linux DEB (amd64)",
        ReleaseAssetKind.LinuxRpm => "Linux RPM (x86_64)",
        ReleaseAssetKind.LinuxAppImage => "Linux AppImage (x86_64)",
        ReleaseAssetKind.LinuxPortableTarGz => "Linux Portable tar.gz",
        _ => "Auxiliary"
    };
}

public sealed class ReleaseDownloadInfo
{
    public string Version { get; set; } = string.Empty;
    public string TagName { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty; // "Linux", "Windows", or "Android"
    public DateTime PublishedAtUtc { get; set; }
    public bool IsPrerelease { get; set; }
    public long SetupDownloads { get; set; }
    public long PortableDownloads { get; set; }
    public long UpdateZipDownloads { get; set; }
    public long ApkDownloads { get; set; }
    public long LinuxDebDownloads { get; set; }
    public long LinuxRpmDownloads { get; set; }
    public long LinuxAppImageDownloads { get; set; }
    public long LinuxPortableDownloads { get; set; }
    public long TotalPackageDownloads { get; set; }
    public List<ReleaseAssetDownloadInfo> Assets { get; set; } = [];

    [JsonIgnore]
    public string PublishedDateDisplay =>
        PublishedAtUtc == DateTime.MinValue
            ? "—"
            : PublishedAtUtc.ToLocalTime().ToString("dd.MM.yyyy.", CultureInfo.InvariantCulture);

    [JsonIgnore]
    public string FileTypesSummary
    {
        get
        {
            var types = Assets
                .Where(a => a.Kind != ReleaseAssetKind.Auxiliary)
                .Select(a => $"{a.FileTypeLabel}: {a.DownloadCount:N0}")
                .ToList();
            return types.Count > 0 ? string.Join(" | ", types) : "—";
        }
    }

    [JsonIgnore]
    public string AccessibleLabel =>
        $"{Platform} {Version} ({PublishedDateDisplay}): {TotalPackageDownloads:N0} downloads. {FileTypesSummary}";
}

public sealed class VersionPlatformComparisonRow
{
    public string Version { get; set; } = string.Empty;
    public long LinuxDownloads { get; set; }
    public long WindowsDownloads { get; set; }
    public long AndroidDownloads { get; set; }
    public long CombinedDownloads => LinuxDownloads + WindowsDownloads + AndroidDownloads;
    public string LinuxDate { get; set; } = "—";
    public string WindowsDate { get; set; } = "—";
    public string AndroidDate { get; set; } = "—";

    [JsonIgnore]
    public string AccessibleLabel =>
        $"Version {Version}: Linux {LinuxDownloads:N0} ({LinuxDate}), Windows {WindowsDownloads:N0} ({WindowsDate}), Android {AndroidDownloads:N0} ({AndroidDate}), Total {CombinedDownloads:N0}";
}

public sealed class DownloadStatisticsSnapshot
{
    public int SchemaVersion { get; set; } = 2;
    public DateTime FetchedAtUtc { get; set; }

    // Linux — strictly separate
    public long TotalLinuxDownloads { get; set; }
    public long LinuxDebDownloads { get; set; }
    public long LinuxRpmDownloads { get; set; }
    public long LinuxAppImageDownloads { get; set; }
    public long LinuxPortableDownloads { get; set; }
    public long LinuxUpdateReleasesDownloads { get; set; }
    public string LatestLinuxVersion { get; set; } = string.Empty;
    public string LatestLinuxDate { get; set; } = "—";
    public long LatestLinuxDownloads { get; set; }

    // Windows — strictly separate
    public long TotalWindowsDownloads { get; set; }
    public long WindowsSetupDownloads { get; set; }
    public long WindowsPortableDownloads { get; set; }
    public long WindowsUpdateZipDownloads { get; set; }
    public long WindowsUpdateReleasesDownloads { get; set; }
    public string LatestWindowsVersion { get; set; } = string.Empty;
    public string LatestWindowsDate { get; set; } = "—";
    public long LatestWindowsDownloads { get; set; }

    // Android — strictly separate
    public long TotalAndroidDownloads { get; set; }
    public long AndroidApkDownloads { get; set; }
    public long AndroidUpdateReleasesDownloads { get; set; }
    public string LatestAndroidVersion { get; set; } = string.Empty;
    public string LatestAndroidDate { get; set; } = "—";
    public long LatestAndroidDownloads { get; set; }

    // Combined informational sum (note: file downloads, NOT unique users)
    public long TotalCombinedDownloads { get; set; }

    public List<ReleaseDownloadInfo> LinuxReleases { get; set; } = [];
    public List<ReleaseDownloadInfo> WindowsReleases { get; set; } = [];
    public List<ReleaseDownloadInfo> AndroidReleases { get; set; } = [];
    public List<ReleaseDownloadInfo> AllReleasesHistory { get; set; } = [];
    public List<VersionPlatformComparisonRow> VersionComparisons { get; set; } = [];
}

public sealed class DownloadStatsLoadResult
{
    public DownloadStatisticsSnapshot? Snapshot { get; init; }
    public bool FromCache { get; init; }
    public bool GitHubUnavailableFallback { get; init; }
    public string? WarningMessage { get; init; }
}

/// <summary>
/// Fetches, aggregates, and caches GitHub Release file-download statistics separately for:
/// - Dare World Radio Linux (daretadija-code/dare-world-radio-linux): .deb, .AppImage, Portable .tar.gz
/// - Dare World Radio Windows (daretadija-code/dare-world-radio): Setup .exe, Portable .zip, Update .zip
/// - Dare World Radio Android (daretadija-code/dare-world-radio-android): .apk
/// Excludes auxiliary files (update-manifest.json, SHA256SUMS.txt, catalog.db.gz).
/// Note: GitHub counts individual asset file downloads, not unique users.
/// </summary>
public sealed class GitHubDownloadStatsService : IDisposable
{
    public const string LinuxReleasesApiTemplate =
        "https://api.github.com/repos/daretadija-code/dare-world-radio-linux/releases?per_page=100&page={0}";
    public const string WindowsReleasesApiTemplate =
        "https://api.github.com/repos/daretadija-code/dare-world-radio/releases?per_page=100&page={0}";
    public const string AndroidReleasesApiTemplate =
        "https://api.github.com/repos/daretadija-code/dare-world-radio-android/releases?per_page=100&page={0}";

    public static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromHours(6);

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _cacheFilePath;
    private readonly LogService _log;
    private readonly HttpClient _http;
    private readonly bool _ownsHttp;

    public GitHubDownloadStatsService(AppPaths paths, LogService log, HttpClient? httpClient = null)
    {
        _cacheFilePath = Path.Combine(paths.CacheDirectory, "github_download_stats_cache.json");
        _log = log;
        if (httpClient is not null)
        {
            _http = httpClient;
            _ownsHttp = false;
        }
        else
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DareWorldRadioLinux", LicenseContentProvider.AppVersion));
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            _ownsHttp = true;
        }
    }

    public static ReleaseAssetKind ClassifyAsset(string fileName, string platform)
    {
        var lower = (fileName ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(lower)) return ReleaseAssetKind.Auxiliary;

        if (lower.EndsWith(".json") || lower.EndsWith(".txt") || lower.Contains("sha256") ||
            lower.Contains("catalog") || lower.EndsWith(".sig") || lower.EndsWith(".asc"))
            return ReleaseAssetKind.Auxiliary;

        if (platform.Equals("Linux", StringComparison.OrdinalIgnoreCase))
        {
            if (lower.EndsWith(".deb")) return ReleaseAssetKind.LinuxDeb;
            if (lower.EndsWith(".rpm")) return ReleaseAssetKind.LinuxRpm;
            if (lower.EndsWith(".appimage")) return ReleaseAssetKind.LinuxAppImage;
            if (lower.EndsWith(".tar.gz") || lower.EndsWith(".tgz")) return ReleaseAssetKind.LinuxPortableTarGz;
            return ReleaseAssetKind.Auxiliary;
        }

        if (platform.Equals("Android", StringComparison.OrdinalIgnoreCase))
        {
            return lower.EndsWith(".apk") ? ReleaseAssetKind.AndroidApk : ReleaseAssetKind.Auxiliary;
        }

        if (lower.EndsWith(".exe")) return ReleaseAssetKind.SetupExe;
        if (lower.EndsWith(".zip"))
        {
            if (lower.Contains("update")) return ReleaseAssetKind.UpdateZip;
            if (lower.Contains("portable")) return ReleaseAssetKind.PortableZip;
            return ReleaseAssetKind.PortableZip;
        }

        return ReleaseAssetKind.Auxiliary;
    }

    public async Task<DownloadStatsLoadResult> LoadStatisticsAsync(
        bool forceRefresh = false,
        bool includePrereleases = false,
        CancellationToken ct = default)
    {
        var cached = TryReadCache();
        if (!forceRefresh && cached is not null && (DateTime.UtcNow - cached.FetchedAtUtc) < DefaultCacheTtl)
        {
            return new DownloadStatsLoadResult { Snapshot = cached, FromCache = true };
        }

        try
        {
            var linuxTask = FetchRepoReleasesAsync(LinuxReleasesApiTemplate, "Linux", includePrereleases, ct);
            var winTask = FetchRepoReleasesAsync(WindowsReleasesApiTemplate, "Windows", includePrereleases, ct);
            var androidTask = FetchRepoReleasesAsync(AndroidReleasesApiTemplate, "Android", includePrereleases, ct);

            await Task.WhenAll(linuxTask, winTask, androidTask);

            var snapshot = BuildSnapshot(linuxTask.Result, winTask.Result, androidTask.Result);
            TryWriteCache(snapshot);
            return new DownloadStatsLoadResult { Snapshot = snapshot, FromCache = false };
        }
        catch (Exception ex)
        {
            _log.Warn("Could not fetch live GitHub download stats.", ex);
            if (cached is not null)
            {
                return new DownloadStatsLoadResult
                {
                    Snapshot = cached,
                    FromCache = true,
                    GitHubUnavailableFallback = true,
                    WarningMessage = ex.Message
                };
            }
            return new DownloadStatsLoadResult
            {
                Snapshot = null,
                GitHubUnavailableFallback = true,
                WarningMessage = ex.Message
            };
        }
    }

    public static (int Major, int Minor, int Patch) ParseVersionTuple(string version)
    {
        var clean = (version ?? string.Empty).Trim().TrimStart('v', 'V').Split('-')[0];
        var parts = clean.Split('.');
        int p0 = parts.Length > 0 && int.TryParse(parts[0], out var v0) ? v0 : 0;
        int p1 = parts.Length > 1 && int.TryParse(parts[1], out var v1) ? v1 : 0;
        int p2 = parts.Length > 2 && int.TryParse(parts[2], out var v2) ? v2 : 0;
        return (p0, p1, p2);
    }

    public static DownloadStatisticsSnapshot BuildSnapshot(
        List<ReleaseDownloadInfo> linuxReleases,
        List<ReleaseDownloadInfo> windowsReleases,
        List<ReleaseDownloadInfo> androidReleases)
    {
        var linSorted = linuxReleases
            .OrderByDescending(r => ParseVersionTuple(r.Version))
            .ThenByDescending(r => r.PublishedAtUtc)
            .ToList();
        var winSorted = windowsReleases
            .OrderByDescending(r => ParseVersionTuple(r.Version))
            .ThenByDescending(r => r.PublishedAtUtc)
            .ToList();
        var andSorted = androidReleases
            .OrderByDescending(r => ParseVersionTuple(r.Version))
            .ThenByDescending(r => r.PublishedAtUtc)
            .ToList();

        var snap = new DownloadStatisticsSnapshot
        {
            SchemaVersion = 2,
            FetchedAtUtc = DateTime.UtcNow,
            LinuxReleases = linSorted,
            WindowsReleases = winSorted,
            AndroidReleases = andSorted,
            LinuxDebDownloads = linSorted.Sum(r => r.LinuxDebDownloads),
            LinuxRpmDownloads = linSorted.Sum(r => r.LinuxRpmDownloads),
            LinuxAppImageDownloads = linSorted.Sum(r => r.LinuxAppImageDownloads),
            LinuxPortableDownloads = linSorted.Sum(r => r.LinuxPortableDownloads),
            TotalLinuxDownloads = linSorted.Sum(r => r.TotalPackageDownloads),
            LinuxUpdateReleasesDownloads = linSorted.Count > 1 ? linSorted.Take(linSorted.Count - 1).Sum(r => r.TotalPackageDownloads) : 0,
            WindowsSetupDownloads = winSorted.Sum(r => r.SetupDownloads),
            WindowsPortableDownloads = winSorted.Sum(r => r.PortableDownloads),
            WindowsUpdateZipDownloads = winSorted.Sum(r => r.UpdateZipDownloads),
            TotalWindowsDownloads = winSorted.Sum(r => r.TotalPackageDownloads),
            WindowsUpdateReleasesDownloads = winSorted.Count > 1 ? winSorted.Take(winSorted.Count - 1).Sum(r => r.TotalPackageDownloads) : 0,
            AndroidApkDownloads = andSorted.Sum(r => r.ApkDownloads),
            TotalAndroidDownloads = andSorted.Sum(r => r.TotalPackageDownloads),
            AndroidUpdateReleasesDownloads = andSorted.Count > 1 ? andSorted.Take(andSorted.Count - 1).Sum(r => r.TotalPackageDownloads) : 0
        };

        snap.TotalCombinedDownloads = snap.TotalLinuxDownloads + snap.TotalWindowsDownloads + snap.TotalAndroidDownloads;

        if (linSorted.Count > 0)
        {
            snap.LatestLinuxVersion = linSorted[0].Version;
            snap.LatestLinuxDate = linSorted[0].PublishedDateDisplay;
            snap.LatestLinuxDownloads = linSorted[0].TotalPackageDownloads;
        }
        if (winSorted.Count > 0)
        {
            snap.LatestWindowsVersion = winSorted[0].Version;
            snap.LatestWindowsDate = winSorted[0].PublishedDateDisplay;
            snap.LatestWindowsDownloads = winSorted[0].TotalPackageDownloads;
        }
        if (andSorted.Count > 0)
        {
            snap.LatestAndroidVersion = andSorted[0].Version;
            snap.LatestAndroidDate = andSorted[0].PublishedDateDisplay;
            snap.LatestAndroidDownloads = andSorted[0].TotalPackageDownloads;
        }

        snap.AllReleasesHistory = winSorted
            .Concat(andSorted)
            .Concat(linSorted)
            .OrderByDescending(r => ParseVersionTuple(r.Version))
            .ThenByDescending(r => r.PublishedAtUtc)
            .ThenBy(r => r.Platform, StringComparer.Ordinal)
            .ToList();

        var versions = snap.AllReleasesHistory
            .Select(r => r.Version)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(ParseVersionTuple)
            .ToList();
        foreach (var ver in versions)
        {
            var l = linSorted.FirstOrDefault(r => r.Version.Equals(ver, StringComparison.OrdinalIgnoreCase));
            var w = winSorted.FirstOrDefault(r => r.Version.Equals(ver, StringComparison.OrdinalIgnoreCase));
            var a = andSorted.FirstOrDefault(r => r.Version.Equals(ver, StringComparison.OrdinalIgnoreCase));
            snap.VersionComparisons.Add(new VersionPlatformComparisonRow
            {
                Version = ver,
                LinuxDownloads = l?.TotalPackageDownloads ?? 0,
                WindowsDownloads = w?.TotalPackageDownloads ?? 0,
                AndroidDownloads = a?.TotalPackageDownloads ?? 0,
                LinuxDate = l?.PublishedDateDisplay ?? "—",
                WindowsDate = w?.PublishedDateDisplay ?? "—",
                AndroidDate = a?.PublishedDateDisplay ?? "—"
            });
        }

        return snap;
    }

    private async Task<List<ReleaseDownloadInfo>> FetchRepoReleasesAsync(
        string apiTemplate,
        string platform,
        bool includePrereleases,
        CancellationToken ct)
    {
        var results = new List<ReleaseDownloadInfo>();
        for (var page = 1; page <= 15; page++)
        {
            var url = string.Format(CultureInfo.InvariantCulture, apiTemplate, page);
            using var resp = await _http.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode) break;

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
                break;

            foreach (var rel in doc.RootElement.EnumerateArray())
            {
                var isDraft = rel.TryGetProperty("draft", out var d) && d.GetBoolean();
                var isPre = rel.TryGetProperty("prerelease", out var p) && p.GetBoolean();
                if (isDraft || (isPre && !includePrereleases)) continue;

                var tag = rel.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
                var version = tag.TrimStart('v', 'V');
                var published = rel.TryGetProperty("published_at", out var pub) && pub.TryGetDateTime(out var dt)
                    ? dt
                    : DateTime.MinValue;

                var info = new ReleaseDownloadInfo
                {
                    Version = version,
                    TagName = tag,
                    Platform = platform,
                    PublishedAtUtc = published,
                    IsPrerelease = isPre
                };

                if (rel.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                        var count = asset.TryGetProperty("download_count", out var c) && c.TryGetInt64(out var dl) ? dl : 0;
                        var size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out var sz) ? sz : 0;
                        var kind = ClassifyAsset(name, platform);

                        info.Assets.Add(new ReleaseAssetDownloadInfo
                        {
                            FileName = name,
                            Kind = kind,
                            DownloadCount = count,
                            SizeBytes = size
                        });

                        switch (kind)
                        {
                            case ReleaseAssetKind.SetupExe: info.SetupDownloads += count; break;
                            case ReleaseAssetKind.PortableZip: info.PortableDownloads += count; break;
                            case ReleaseAssetKind.UpdateZip: info.UpdateZipDownloads += count; break;
                            case ReleaseAssetKind.AndroidApk: info.ApkDownloads += count; break;
                            case ReleaseAssetKind.LinuxDeb: info.LinuxDebDownloads += count; break;
                            case ReleaseAssetKind.LinuxRpm: info.LinuxRpmDownloads += count; break;
                            case ReleaseAssetKind.LinuxAppImage: info.LinuxAppImageDownloads += count; break;
                            case ReleaseAssetKind.LinuxPortableTarGz: info.LinuxPortableDownloads += count; break;
                        }
                    }
                }

                info.TotalPackageDownloads = info.Assets
                    .Where(a => a.Kind != ReleaseAssetKind.Auxiliary)
                    .Sum(a => a.DownloadCount);

                results.Add(info);
            }

            if (doc.RootElement.GetArrayLength() < 100) break;
        }
        return results;
    }

    public static string FormatPlainTextSummary(DownloadStatisticsSnapshot snap)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Dare World Radio — GitHub Release File Download Statistics ({snap.FetchedAtUtc:yyyy-MM-dd HH:mm} UTC)");
        sb.AppendLine("Note: GitHub counts file downloads per release asset, not unique users.");
        sb.AppendLine();
        sb.AppendLine($"Linux (daretadija-code/dare-world-radio-linux): {snap.TotalLinuxDownloads:N0}");
        sb.AppendLine($"  - Linux DEB (amd64): {snap.LinuxDebDownloads:N0}");
        sb.AppendLine($"  - Linux AppImage (x86_64): {snap.LinuxAppImageDownloads:N0}");
        sb.AppendLine($"  - Linux Portable tar.gz: {snap.LinuxPortableDownloads:N0}");
        sb.AppendLine();
        sb.AppendLine($"Windows (daretadija-code/dare-world-radio): {snap.TotalWindowsDownloads:N0}");
        sb.AppendLine($"  - Windows Setup EXE: {snap.WindowsSetupDownloads:N0}");
        sb.AppendLine($"  - Windows Portable ZIP: {snap.WindowsPortableDownloads:N0}");
        sb.AppendLine($"  - Windows Update ZIP: {snap.WindowsUpdateZipDownloads:N0}");
        sb.AppendLine();
        sb.AppendLine($"Android (daretadija-code/dare-world-radio-android): {snap.TotalAndroidDownloads:N0}");
        sb.AppendLine($"  - Android APK: {snap.AndroidApkDownloads:N0}");
        sb.AppendLine();
        sb.AppendLine($"Combined Package File Downloads (all 3 repos): {snap.TotalCombinedDownloads:N0}");
        return sb.ToString();
    }

    public static string ExportCsv(DownloadStatisticsSnapshot snap)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Platform,Version,PublishedDate,AssetName,AssetType,DownloadCount");
        foreach (var rel in snap.AllReleasesHistory)
        {
            foreach (var asset in rel.Assets.Where(a => a.Kind != ReleaseAssetKind.Auxiliary))
            {
                sb.AppendLine($"\"{rel.Platform}\",\"{rel.Version}\",\"{rel.PublishedDateDisplay}\",\"{asset.FileName}\",\"{asset.FileTypeLabel}\",{asset.DownloadCount}");
            }
        }
        return sb.ToString();
    }

    private DownloadStatisticsSnapshot? TryReadCache()
    {
        try
        {
            if (!File.Exists(_cacheFilePath)) return null;
            return JsonSerializer.Deserialize<DownloadStatisticsSnapshot>(File.ReadAllText(_cacheFilePath), JsonOpts);
        }
        catch { return null; }
    }

    private void TryWriteCache(DownloadStatisticsSnapshot snap)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cacheFilePath)!);
            File.WriteAllText(_cacheFilePath, JsonSerializer.Serialize(snap, JsonOpts), Encoding.UTF8);
        }
        catch { }
    }

    public void Dispose()
    {
        if (_ownsHttp) _http.Dispose();
    }
}
