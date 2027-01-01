// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DareWorldRadio.Services;

public enum UpdateKind
{
    SmallUpdate,
    MajorUpdate
}

public enum UpdateDeliveryMode
{
    DebianPackage,
    RpmPackage,
    AppImage,
    PortableTarGz
}

public enum UpdateErrorKind
{
    None,
    NoInternet,
    GitHubRateLimited,
    GitHubUnavailable,
    Timeout,
    TlsError,
    ManifestInvalid,
    ChecksumInvalid,
    DownloadFailed,
    Cancelled,
    AlreadyRunning,
    Other
}

public sealed record UpdateProgressReport(double Percent, string StageKey);

public sealed class UpdateReleaseInfo
{
    public string TagName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string ReleaseName { get; init; } = string.Empty;
    public string ReleaseNotes { get; init; } = string.Empty;
    public string HtmlUrl { get; init; } = string.Empty;
    public DateTime? PublishedAtUtc { get; init; }
    public string PackageFileName { get; init; } = string.Empty;
    public string PackageDownloadUrl { get; init; } = string.Empty;
    public long PackageSizeBytes { get; init; }
    public string ExpectedSha256 { get; init; } = string.Empty;
    public bool IsPortablePackage { get; init; }
    public UpdateKind UpdateKind { get; init; } = UpdateKind.SmallUpdate;
    public UpdateDeliveryMode DeliveryMode { get; init; } = UpdateDeliveryMode.DebianPackage;
}

public sealed class UpdateCheckResult
{
    public bool Success { get; init; }
    public bool IsUpdateAvailable { get; init; }
    public string CurrentVersion { get; init; } = string.Empty;
    public UpdateReleaseInfo? LatestRelease { get; init; }
    public UpdateErrorKind ErrorKind { get; init; } = UpdateErrorKind.None;
    public string? ErrorKey { get; init; }
    public string? ErrorDetail { get; init; }
}

public sealed class UpdateDownloadResult
{
    public bool Success { get; init; }
    public string DownloadedFilePath { get; init; } = string.Empty;
    public string ComputedSha256 { get; init; } = string.Empty;
    public bool ChecksumVerified { get; init; }
    public UpdateErrorKind ErrorKind { get; init; } = UpdateErrorKind.None;
    public string? ErrorKey { get; init; }
    public string? ErrorDetail { get; init; }
}

/// <summary>
/// Checks official Dare World Radio Linux releases on GitHub (daretadija-code/dare-world-radio-linux),
/// verifies SHA-256 checksums, downloads .deb / .AppImage / Portable .tar.gz packages, and NEVER
/// overwrites user database, favorites, recordings, or configuration files.
/// </summary>
public sealed class UpdateService : IDisposable
{
    public const string RepoOwner = "daretadija-code";
    public const string RepoName = "dare-world-radio-linux";
    public const string OfficialRepoUrl = "https://github.com/daretadija-code/dare-world-radio-linux";
    public const string OfficialLatestReleasePageUrl = "https://github.com/daretadija-code/dare-world-radio-linux/releases/latest";
    public const string OfficialWindowsLatestReleasePageUrl = "https://github.com/daretadija-code/dare-world-radio/releases/latest";
    public const string OfficialAndroidLatestReleasePageUrl = "https://github.com/daretadija-code/dare-world-radio-android/releases/latest";
    public const string OfficialLatestReleaseApiUrl = "https://api.github.com/repos/daretadija-code/dare-world-radio-linux/releases/latest";
    public const string OfficialReleasesListApiUrl = "https://api.github.com/repos/daretadija-code/dare-world-radio-linux/releases?per_page=15";
    public const string OfficialDirectManifestUrl = "https://github.com/daretadija-code/dare-world-radio-linux/releases/latest/download/update-manifest.json";

    private static readonly Regex Sha256HexRegex = new(@"\b[0-9a-fA-F]{64}\b", RegexOptions.Compiled);

    private readonly AppPaths _paths;
    private readonly LogService _log;
    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private int _isBusyFlag;

    public bool IsBusy => Volatile.Read(ref _isBusyFlag) != 0;
    public string CurrentVersion => LicenseContentProvider.AppVersion;
    public bool IsPortableMode => _paths.IsPortableMode;
    public bool IsAppImageMode => _paths.IsAppImageMode;

    public UpdateService(AppPaths paths, LogService log, HttpClient? httpClient = null)
    {
        _paths = paths;
        _log = log;
        if (httpClient is not null)
        {
            _http = httpClient;
            _ownsHttp = false;
        }
        else
        {
            var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = true,
                MaxAutomaticRedirections = 10,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                ConnectTimeout = TimeSpan.FromSeconds(10),
                SslOptions = new SslClientAuthenticationOptions
                {
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13
                }
            };
            _http = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromMinutes(5)
            };
            _http.DefaultRequestHeaders.UserAgent.Clear();
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DareWorldRadioLinux", CurrentVersion));
            _ownsHttp = true;
        }
    }

    public static bool IsTrustedOfficialDownloadUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
        if (!uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)) return false;

        var expectedPrefix = $"/{RepoOwner}/{RepoName}/releases/download/";
        return uri.AbsolutePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryParseVersion(string? raw, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var cleaned = raw.Trim();
        if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned[1..];

        var dashIdx = cleaned.IndexOfAny(['-', '+']);
        if (dashIdx > 0) cleaned = cleaned[..dashIdx];

        var parts = cleaned.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2) cleaned += ".0";

        if (Version.TryParse(cleaned, out var parsed) && parsed is not null)
        {
            version = new Version(Math.Max(0, parsed.Major), Math.Max(0, parsed.Minor), Math.Max(0, parsed.Build));
            return true;
        }
        return false;
    }

    public static bool IsNewerVersion(string? candidateVersion, string? currentVersion) =>
        TryParseVersion(candidateVersion, out var cand) &&
        TryParseVersion(currentVersion, out var curr) &&
        cand > curr;

    public UpdateDeliveryMode DetectPreferredDeliveryMode()
    {
        if (_paths.IsAppImageMode) return UpdateDeliveryMode.AppImage;
        if (_paths.IsPortableMode) return UpdateDeliveryMode.PortableTarGz;
        if (OperatingSystem.IsLinux() &&
            !File.Exists("/usr/bin/dpkg") &&
            (File.Exists("/usr/bin/rpm") || File.Exists("/bin/rpm")))
        {
            return UpdateDeliveryMode.RpmPackage;
        }
        return UpdateDeliveryMode.DebianPackage;
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        if (Interlocked.CompareExchange(ref _isBusyFlag, 1, 0) != 0)
        {
            return new UpdateCheckResult
            {
                Success = false,
                CurrentVersion = CurrentVersion,
                ErrorKind = UpdateErrorKind.AlreadyRunning,
                ErrorKey = "Update_Error_AlreadyRunning"
            };
        }

        try
        {
            var release = await TryFetchFromDirectManifestAsync(ct) ?? await TryFetchFromGitHubApiAsync(ct);
            if (release is null)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = CurrentVersion,
                    ErrorKind = UpdateErrorKind.GitHubUnavailable,
                    ErrorKey = "Update_Error_GitHubUnavailable",
                    ErrorDetail = "No Linux release metadata available yet from GitHub."
                };
            }

            var isNewer = IsNewerVersion(release.Version, CurrentVersion);
            return new UpdateCheckResult
            {
                Success = true,
                IsUpdateAvailable = isNewer,
                CurrentVersion = CurrentVersion,
                LatestRelease = release
            };
        }
        catch (OperationCanceledException)
        {
            return new UpdateCheckResult
            {
                Success = false,
                CurrentVersion = CurrentVersion,
                ErrorKind = UpdateErrorKind.Cancelled,
                ErrorKey = "Update_Error_Cancelled"
            };
        }
        catch (HttpRequestException ex)
        {
            _log.Warn("Update check failed due to network error.", ex);
            return new UpdateCheckResult
            {
                Success = false,
                CurrentVersion = CurrentVersion,
                ErrorKind = UpdateErrorKind.NoInternet,
                ErrorKey = "Update_Error_Network",
                ErrorDetail = ex.Message
            };
        }
        catch (Exception ex)
        {
            _log.Warn("Update check failed.", ex);
            return new UpdateCheckResult
            {
                Success = false,
                CurrentVersion = CurrentVersion,
                ErrorKind = UpdateErrorKind.Other,
                ErrorKey = "Update_Error_Generic",
                ErrorDetail = ex.Message
            };
        }
        finally
        {
            Volatile.Write(ref _isBusyFlag, 0);
        }
    }

    private async Task<UpdateReleaseInfo?> TryFetchFromDirectManifestAsync(CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync(OfficialDirectManifestUrl, ct);
            if (!resp.IsSuccessStatusCode) return null;
            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var version = root.TryGetProperty("version", out var v) ? v.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(version)) return null;

            var mode = DetectPreferredDeliveryMode();
            var pkgUrl = string.Empty;
            var pkgName = string.Empty;
            var sha = string.Empty;
            long size = 0;

            string key = mode switch
            {
                UpdateDeliveryMode.RpmPackage => "rpm",
                UpdateDeliveryMode.AppImage => "appimage",
                UpdateDeliveryMode.PortableTarGz => "portable",
                _ => "deb"
            };

            if (root.TryGetProperty("packages", out var pkgs) && pkgs.ValueKind == JsonValueKind.Object)
            {
                if (!pkgs.TryGetProperty(key, out var pkgObj))
                    pkgs.TryGetProperty("deb", out pkgObj);

                if (pkgObj.ValueKind == JsonValueKind.Object)
                {
                    pkgName = pkgObj.TryGetProperty("fileName", out var fn) ? fn.GetString() ?? "" : "";
                    pkgUrl = pkgObj.TryGetProperty("downloadUrl", out var du) ? du.GetString() ?? "" : "";
                    sha = pkgObj.TryGetProperty("sha256", out var sh) ? sh.GetString() ?? "" : "";
                    size = pkgObj.TryGetProperty("sizeBytes", out var sz) && sz.TryGetInt64(out var l) ? l : 0;
                }
            }

            return new UpdateReleaseInfo
            {
                TagName = root.TryGetProperty("tag", out var t) ? t.GetString() ?? $"v{version}" : $"v{version}",
                Version = version,
                ReleaseName = root.TryGetProperty("name", out var n) ? n.GetString() ?? $"Dare World Radio Linux {version}" : $"Dare World Radio Linux {version}",
                ReleaseNotes = root.TryGetProperty("notes", out var rn) ? rn.GetString() ?? "" : "",
                HtmlUrl = root.TryGetProperty("releaseUrl", out var hu) ? hu.GetString() ?? OfficialLatestReleasePageUrl : OfficialLatestReleasePageUrl,
                PackageFileName = pkgName,
                PackageDownloadUrl = pkgUrl,
                PackageSizeBytes = size,
                ExpectedSha256 = sha,
                IsPortablePackage = mode == UpdateDeliveryMode.PortableTarGz,
                DeliveryMode = mode
            };
        }
        catch
        {
            return null;
        }
    }

    private async Task<UpdateReleaseInfo?> TryFetchFromGitHubApiAsync(CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, OfficialLatestReleaseApiUrl);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var resp = await _http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode) return null;

        var json = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        var version = tag.TrimStart('v', 'V');
        if (string.IsNullOrWhiteSpace(version)) return null;

        var mode = DetectPreferredDeliveryMode();
        string selectedName = string.Empty, selectedUrl = string.Empty, sha = string.Empty;
        long selectedSize = 0;

        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            var list = assets.EnumerateArray().ToList();
            JsonElement? Pick(Func<string, bool> pred) =>
                list.Cast<JsonElement?>().FirstOrDefault(a =>
                    a!.Value.TryGetProperty("name", out var n) && pred(n.GetString() ?? ""));

            var match = mode switch
            {
                UpdateDeliveryMode.RpmPackage => Pick(n => n.EndsWith(".rpm", StringComparison.OrdinalIgnoreCase)),
                UpdateDeliveryMode.AppImage => Pick(n => n.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase)),
                UpdateDeliveryMode.PortableTarGz => Pick(n => n.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)),
                _ => Pick(n => n.EndsWith(".deb", StringComparison.OrdinalIgnoreCase))
            } ?? Pick(n => n.EndsWith(".deb", StringComparison.OrdinalIgnoreCase)
                        || n.EndsWith(".rpm", StringComparison.OrdinalIgnoreCase)
                        || n.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase)
                        || n.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase));

            if (match.HasValue)
            {
                selectedName = match.Value.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                selectedUrl = match.Value.TryGetProperty("browser_download_url", out var u) ? u.GetString() ?? "" : "";
                selectedSize = match.Value.TryGetProperty("size", out var s) && s.TryGetInt64(out var l) ? l : 0;
                if (match.Value.TryGetProperty("digest", out var dig) && dig.GetString() is string dStr && dStr.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                {
                    sha = dStr["sha256:".Length..].Trim();
                }
            }
        }

        var body = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
        if (string.IsNullOrWhiteSpace(sha) && !string.IsNullOrWhiteSpace(selectedName))
        {
            var m = Sha256HexRegex.Match(body);
            if (m.Success) sha = m.Value;
        }

        return new UpdateReleaseInfo
        {
            TagName = tag,
            Version = version,
            ReleaseName = root.TryGetProperty("name", out var nm) ? nm.GetString() ?? $"Dare World Radio Linux {version}" : $"Dare World Radio Linux {version}",
            ReleaseNotes = body,
            HtmlUrl = root.TryGetProperty("html_url", out var hu) ? hu.GetString() ?? OfficialLatestReleasePageUrl : OfficialLatestReleasePageUrl,
            PublishedAtUtc = root.TryGetProperty("published_at", out var pub) && pub.TryGetDateTime(out var dt) ? dt : null,
            PackageFileName = selectedName,
            PackageDownloadUrl = selectedUrl,
            PackageSizeBytes = selectedSize,
            ExpectedSha256 = sha,
            IsPortablePackage = mode == UpdateDeliveryMode.PortableTarGz,
            DeliveryMode = mode
        };
    }

    public async Task<UpdateDownloadResult> DownloadAndVerifyPackageAsync(
        UpdateReleaseInfo release,
        IProgress<UpdateProgressReport>? progress = null,
        bool strictSha256 = true,
        CancellationToken ct = default)
    {
        if (!IsTrustedOfficialDownloadUrl(release.PackageDownloadUrl))
        {
            return new UpdateDownloadResult
            {
                Success = false,
                ErrorKind = UpdateErrorKind.ManifestInvalid,
                ErrorKey = "Update_Error_UntrustedUrl",
                ErrorDetail = release.PackageDownloadUrl
            };
        }

        try
        {
            Directory.CreateDirectory(_paths.UpdatesDirectory);
            var safeName = Path.GetFileName(string.IsNullOrWhiteSpace(release.PackageFileName)
                ? $"dare-world-radio-linux-{release.Version}.deb"
                : release.PackageFileName);
            var targetPath = Path.Combine(_paths.UpdatesDirectory, safeName);
            var tempPath = targetPath + ".part";

            progress?.Report(new UpdateProgressReport(0, "Update_Stage_Downloading"));
            using var resp = await _http.GetAsync(release.PackageDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            var totalBytes = resp.Content.Headers.ContentLength ?? release.PackageSizeBytes;
            await using (var src = await resp.Content.ReadAsStreamAsync(ct))
            await using (var dst = File.Create(tempPath))
            {
                var buffer = new byte[65536];
                long readTotal = 0;
                int read;
                while ((read = await src.ReadAsync(buffer, ct)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, read), ct);
                    readTotal += read;
                    if (totalBytes > 0)
                    {
                        progress?.Report(new UpdateProgressReport(Math.Min(100, readTotal * 100.0 / totalBytes), "Update_Stage_Downloading"));
                    }
                }
            }

            progress?.Report(new UpdateProgressReport(100, "Update_Stage_Verifying"));
            var computedSha = ComputeFileSha256(tempPath);
            var verified = false;
            if (!string.IsNullOrWhiteSpace(release.ExpectedSha256))
            {
                verified = computedSha.Equals(release.ExpectedSha256.Trim(), StringComparison.OrdinalIgnoreCase);
                if (!verified && strictSha256)
                {
                    try { File.Delete(tempPath); } catch { }
                    return new UpdateDownloadResult
                    {
                        Success = false,
                        ComputedSha256 = computedSha,
                        ChecksumVerified = false,
                        ErrorKind = UpdateErrorKind.ChecksumInvalid,
                        ErrorKey = "Update_Error_ChecksumMismatch",
                        ErrorDetail = $"Expected {release.ExpectedSha256}, got {computedSha}"
                    };
                }
            }

            File.Move(tempPath, targetPath, overwrite: true);
            return new UpdateDownloadResult
            {
                Success = true,
                DownloadedFilePath = targetPath,
                ComputedSha256 = computedSha,
                ChecksumVerified = verified
            };
        }
        catch (Exception ex)
        {
            _log.Error("Update package download failed.", ex);
            return new UpdateDownloadResult
            {
                Success = false,
                ErrorKind = UpdateErrorKind.DownloadFailed,
                ErrorKey = "Update_Error_DownloadFailed",
                ErrorDetail = ex.Message
            };
        }
    }

    public static string ComputeFileSha256(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        var hash = SHA256.HashData(fs);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string BuildUserInstallHint(UpdateReleaseInfo release, string downloadedFilePath) =>
        release.DeliveryMode switch
        {
            UpdateDeliveryMode.DebianPackage => $"sudo apt install \"{downloadedFilePath}\"",
            UpdateDeliveryMode.AppImage => $"chmod +x \"{downloadedFilePath}\" && \"{downloadedFilePath}\"",
            _ => $"tar -xzf \"{downloadedFilePath}\" -C ./dare-world-radio-linux-portable"
        };

    public void Dispose()
    {
        if (_ownsHttp)
            _http.Dispose();
    }
}
