// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DareWorldRadio.Services;

public enum VersionPlatformFilter
{
    All,
    Linux,
    Windows,
    Android,
    Shared
}

public sealed class VersionChangeItem
{
    public string Category { get; init; } = "added";
    public string Platform { get; init; } = "both";
    public string Sr { get; init; } = string.Empty;
    public string En { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> Translations { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public sealed class VersionReleaseRecord
{
    public string Version { get; init; } = string.Empty;
    public string ReleaseDate { get; init; } = string.Empty;
    public IReadOnlyList<string> Platforms { get; init; } = Array.Empty<string>();
    public string TitleSr { get; init; } = string.Empty;
    public string TitleEn { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> TitleByLang { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public string SummarySr { get; init; } = string.Empty;
    public string SummaryEn { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> SummaryByLang { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyList<VersionChangeItem> Entries { get; init; } = Array.Empty<VersionChangeItem>();
}

public sealed class VersionReleaseSectionItem
{
    public string Version { get; init; } = string.Empty;
    public string ReleaseDate { get; init; } = string.Empty;
    public string SectionKey { get; init; } = string.Empty;
    public string Heading { get; init; } = string.Empty;
    public string BodyText { get; init; } = string.Empty;
    public string CopyText { get; init; } = string.Empty;
    public string CopyButtonText { get; init; } = "Copy";
    public string CopyButtonAccessibleName { get; init; } = string.Empty;
    public string SectionAccessibleName { get; init; } = string.Empty;
    public string CopiedAnnouncement { get; init; } = string.Empty;
}

public sealed partial class VersionReleaseDisplayItem : ObservableObject
{
    public string Version { get; init; } = string.Empty;
    public string ReleaseDate { get; init; } = string.Empty;
    public bool IsLatest { get; init; }
    public string PlatformBadge { get; init; } = string.Empty;
    public string LatestBadge { get; init; } = string.Empty;
    public string StateExpandedText { get; init; } = "Expanded";
    public string StateCollapsedText { get; init; } = "Collapsed";
    public string Title { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public bool HasSummary => !string.IsNullOrWhiteSpace(Summary);
    public string FormattedDetails { get; init; } = string.Empty;
    public string CopyableText { get; init; } = string.Empty;
    public string CopyVersionAccessibleName { get; init; } = string.Empty;
    public string CopyAddedSectionText { get; init; } = string.Empty;
    public string CopyFixedSectionText { get; init; } = string.Empty;
    public string CopyChangedSectionText { get; init; } = string.Empty;
    public string CopyRemovedSectionText { get; init; } = string.Empty;
    public bool HasAddedSection => !string.IsNullOrWhiteSpace(CopyAddedSectionText);
    public bool HasFixedSection => !string.IsNullOrWhiteSpace(CopyFixedSectionText);
    public bool HasChangedSection => !string.IsNullOrWhiteSpace(CopyChangedSectionText);
    public bool HasRemovedSection => !string.IsNullOrWhiteSpace(CopyRemovedSectionText);
    public IReadOnlyList<VersionReleaseSectionItem> Sections { get; init; } = Array.Empty<VersionReleaseSectionItem>();

    [ObservableProperty]
    private bool _isExpanded;

    public string ListDisplayTitle => IsLatest
        ? $"Dare World Radio {Version} ({ReleaseDate}) — {LatestBadge} [{PlatformBadge}]"
        : $"Dare World Radio {Version} ({ReleaseDate}) [{PlatformBadge}]";

    public string AccessibleLabel => $"{ListDisplayTitle}. {Title}";

    public override string ToString() => AccessibleLabel;
}

/// <summary>
/// Loads the complete Linux + Windows + Android release history (Database/version-history.json),
/// filters by platform, and formats Orca-accessible localized "What's New" notes in all 27 languages.
/// </summary>
public sealed class VersionHistoryService
{
    public const string RemoteHistoryUrl =
        "https://raw.githubusercontent.com/daretadija-code/dare-world-radio/main/Catalog/version-history.json";

    private static readonly string[] CategoryOrder =
    [
        "added",
        "improved",
        "fixed",
        "changed",
        "removed",
        "optimizations"
    ];

    private readonly LogService? _log;
    private IReadOnlyList<VersionReleaseRecord> _releases = Array.Empty<VersionReleaseRecord>();

    public IReadOnlyList<VersionReleaseRecord> Releases => _releases;
    public VersionReleaseRecord? LatestRelease => _releases.Count > 0 ? _releases[0] : null;

    public VersionHistoryService(LogService? log = null)
    {
        _log = log;
        LoadBundled();
    }

    public void LoadBundled()
    {
        var json = TryReadLocalFile() ?? TryReadEmbeddedResource();
        if (!string.IsNullOrWhiteSpace(json))
        {
            var parsed = ParseJson(json);
            if (parsed.Count > 0)
                _releases = parsed;
        }
    }

    public async Task<bool> TryRefreshFromRemoteAsync(HttpClient? client = null, CancellationToken ct = default)
    {
        try
        {
            using var owned = client is null ? new HttpClient { Timeout = TimeSpan.FromSeconds(10) } : null;
            var http = client ?? owned!;
            var json = await http.GetStringAsync(RemoteHistoryUrl, ct);
            var parsed = ParseJson(json);
            if (parsed.Count > 0)
            {
                _releases = parsed;
                return true;
            }
        }
        catch (Exception ex)
        {
            _log?.Warn("Could not refresh remote version-history.json; using local bundled copy.", ex);
        }
        return false;
    }

    public static string ResolveLocalizedText(
        IReadOnlyDictionary<string, string>? translations,
        string srFallback,
        string enFallback,
        string languageCode)
    {
        var lang = (languageCode ?? "en").Trim();
        if (translations is not null && translations.TryGetValue(lang, out var exact) && !string.IsNullOrWhiteSpace(exact))
            return exact;

        if (lang.Equals("sr-Latn", StringComparison.OrdinalIgnoreCase) ||
            lang.Equals("hr", StringComparison.OrdinalIgnoreCase) ||
            lang.Equals("bs", StringComparison.OrdinalIgnoreCase))
        {
            return !string.IsNullOrWhiteSpace(srFallback) ? srFallback : enFallback;
        }

        if (lang.Equals("sr-Cyrl", StringComparison.OrdinalIgnoreCase))
        {
            return !string.IsNullOrWhiteSpace(srFallback) ? TransliterateSerbianLatinToCyrillic(srFallback) : enFallback;
        }

        return !string.IsNullOrWhiteSpace(enFallback) ? enFallback : srFallback;
    }

    public IReadOnlyList<VersionReleaseDisplayItem> BuildDisplayList(
        LocalizationService loc,
        VersionPlatformFilter filter = VersionPlatformFilter.All,
        string? searchQuery = null,
        bool latestOnly = false)
    {
        var lang = loc.CurrentLanguageCode;
        var q = (searchQuery ?? string.Empty).Trim();
        var results = new List<VersionReleaseDisplayItem>();

        for (var idx = 0; idx < _releases.Count; idx++)
        {
            var rel = _releases[idx];
            if (!MatchesPlatformFilter(rel, filter)) continue;

            var title = ResolveLocalizedText(rel.TitleByLang, rel.TitleSr, rel.TitleEn, lang);
            var summary = ResolveLocalizedText(rel.SummaryByLang, rel.SummarySr, rel.SummaryEn, lang);
            var matchingEntries = rel.Entries.Where(e => MatchesEntryPlatform(e, filter)).ToList();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var hay = $"{rel.Version} {rel.ReleaseDate} {title} {summary} " +
                          string.Join(' ', matchingEntries.Select(e => ResolveLocalizedText(e.Translations, e.Sr, e.En, lang)));
                if (!hay.Contains(q, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            var sb = new StringBuilder();
            sb.AppendLine(summary);
            sb.AppendLine();

            (Func<VersionChangeItem, bool> Predicate, string HeadingKey)[] platformGroups =
            [
                (e => e.Platform.Equals("all", StringComparison.OrdinalIgnoreCase) || e.Platform.Equals("both", StringComparison.OrdinalIgnoreCase), "WhatsNew_Sec_Shared"),
                (e => e.Platform.Equals("windows", StringComparison.OrdinalIgnoreCase), "WhatsNew_Sec_Windows"),
                (e => e.Platform.Equals("android", StringComparison.OrdinalIgnoreCase), "WhatsNew_Sec_Android"),
                (e => e.Platform.Equals("linux", StringComparison.OrdinalIgnoreCase), "WhatsNew_Sec_Linux")
            ];

            foreach (var (predicate, headingKey) in platformGroups)
            {
                var groupEntries = matchingEntries.Where(predicate).ToList();
                if (groupEntries.Count == 0) continue;

                sb.AppendLine($"=== {loc[headingKey]} ===");
                foreach (var cat in CategoryOrder)
                {
                    var catItems = groupEntries.Where(e => e.Category.Equals(cat, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (catItems.Count == 0) continue;

                    var catHeading = FormatCategoryHeading(cat, loc);
                    sb.AppendLine($"  [{catHeading}]");
                    foreach (var item in catItems)
                    {
                        var text = ResolveLocalizedText(item.Translations, item.Sr, item.En, lang);
                        var platTag = $"[{FormatItemPlatformBadge(item.Platform, loc)}] ";
                        var line = $"  • {platTag}{text}";
                        sb.AppendLine(line);
                    }
                }
                sb.AppendLine();
            }

            var details = sb.ToString().Trim();
            var platBadge = FormatPlatformsBadge(rel.Platforms);
            var isLatest = idx == 0;
            var copyableText = FormatSingleVersionForCopy(rel, filter, loc);
            var sections = BuildReleaseSections(rel, matchingEntries, filter, lang, loc);
            var displayItem = new VersionReleaseDisplayItem
            {
                Version = rel.Version,
                ReleaseDate = rel.ReleaseDate,
                IsLatest = isLatest,
                PlatformBadge = platBadge,
                LatestBadge = loc["WhatsNew_Badge_Latest"],
                StateExpandedText = loc["WhatsNew_State_Expanded"],
                StateCollapsedText = loc["WhatsNew_State_Collapsed"],
                Title = title,
                Summary = summary,
                FormattedDetails = details,
                CopyableText = copyableText,
                CopyVersionAccessibleName = $"{loc["WhatsNew_Btn_CopyCurrent"]} — Dare World Radio {rel.Version}",
                CopyAddedSectionText = FormatSectionForCopy(rel, "added", filter, loc),
                CopyFixedSectionText = FormatSectionForCopy(rel, "fixed", filter, loc),
                CopyChangedSectionText = FormatSectionForCopy(rel, "changed", filter, loc),
                CopyRemovedSectionText = FormatSectionForCopy(rel, "removed", filter, loc),
                Sections = sections,
                IsExpanded = isLatest
            };

            results.Add(displayItem);
            if (latestOnly) break;
        }

        return results;
    }

    public static string NormalizeToFourSectionBucket(string category) => (category ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "added" => "added",
        "fixed" => "fixed",
        "removed" => "removed",
        _ => "changed" // improved, changed, optimizations -> Šta je izmenjeno (aligned with Windows & Android)
    };

    private static string GetFourSectionHeading(string bucket, LocalizationService loc) => bucket switch
    {
        "added" => loc["WhatsNew_Sec4_New"],
        "fixed" => loc["WhatsNew_Sec4_Fixed"],
        "removed" => loc["WhatsNew_Sec4_Removed"],
        _ => loc["WhatsNew_Sec4_Changed"]
    };

    private static string FormatItemPlatformBadge(string platform, LocalizationService loc) => (platform ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "linux" => loc["WhatsNew_Platform_LinuxOnly"],
        "windows" => loc["WhatsNew_Platform_WindowsOnly"],
        "android" => loc["WhatsNew_Platform_AndroidOnly"],
        "all" => loc["WhatsNew_Platform_All3"],
        _ => loc["WhatsNew_Platform_Both"]
    };

    public string FormatSingleVersionForCopy(
        VersionReleaseRecord rel,
        VersionPlatformFilter filter,
        LocalizationService loc)
    {
        var lang = loc.CurrentLanguageCode;
        var entries = rel.Entries.Where(e => MatchesEntryPlatform(e, filter)).ToList();
        var title = ResolveLocalizedText(rel.TitleByLang, rel.TitleSr, rel.TitleEn, lang);
        var summary = ResolveLocalizedText(rel.SummaryByLang, rel.SummarySr, rel.SummaryEn, lang);

        var sb = new StringBuilder();
        sb.AppendLine($"Dare World Radio {rel.Version} ({rel.ReleaseDate})");
        if (!string.IsNullOrWhiteSpace(title))
            sb.AppendLine(title);
        if (!string.IsNullOrWhiteSpace(summary))
        {
            sb.AppendLine();
            sb.AppendLine(summary);
        }

        string[] buckets = ["added", "fixed", "changed", "removed"];
        foreach (var bucket in buckets)
        {
            var bucketItems = entries.Where(e => NormalizeToFourSectionBucket(e.Category) == bucket).ToList();
            if (bucketItems.Count == 0) continue;

            sb.AppendLine();
            sb.AppendLine($"{GetFourSectionHeading(bucket, loc)}:");
            foreach (var item in bucketItems)
            {
                var text = ResolveLocalizedText(item.Translations, item.Sr, item.En, lang);
                var badge = FormatItemPlatformBadge(item.Platform, loc);
                sb.AppendLine($"- [{badge}] {text}");
            }
        }

        return sb.ToString().Trim();
    }

    public string FormatSectionForCopy(
        VersionReleaseRecord rel,
        string sectionBucket,
        VersionPlatformFilter filter,
        LocalizationService loc)
    {
        var lang = loc.CurrentLanguageCode;
        var bucket = NormalizeToFourSectionBucket(sectionBucket);
        var entries = rel.Entries
            .Where(e => MatchesEntryPlatform(e, filter))
            .Where(e => NormalizeToFourSectionBucket(e.Category) == bucket)
            .ToList();
        if (entries.Count == 0) return string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine($"Dare World Radio {rel.Version} ({rel.ReleaseDate}) — {GetFourSectionHeading(bucket, loc)}:");
        foreach (var item in entries)
        {
            var text = ResolveLocalizedText(item.Translations, item.Sr, item.En, lang);
            var badge = FormatItemPlatformBadge(item.Platform, loc);
            sb.AppendLine($"- [{badge}] {text}");
        }
        return sb.ToString().Trim();
    }

    private IReadOnlyList<VersionReleaseSectionItem> BuildReleaseSections(
        VersionReleaseRecord rel,
        IReadOnlyList<VersionChangeItem> matchingEntries,
        VersionPlatformFilter filter,
        string lang,
        LocalizationService loc)
    {
        var copyLabel = loc["WhatsNew_Btn_Copy"];
        if (string.IsNullOrWhiteSpace(copyLabel) || copyLabel == "WhatsNew_Btn_Copy")
            copyLabel = "Copy";

        var result = new List<VersionReleaseSectionItem>(4);
        string[] buckets = ["added", "fixed", "changed", "removed"];
        foreach (var bucket in buckets)
        {
            var items = matchingEntries
                .Where(e => NormalizeToFourSectionBucket(e.Category) == bucket)
                .ToList();
            if (items.Count == 0) continue;

            var heading = GetFourSectionHeading(bucket, loc);
            var bodySb = new StringBuilder();
            foreach (var item in items)
            {
                var text = ResolveLocalizedText(item.Translations, item.Sr, item.En, lang);
                var badge = FormatItemPlatformBadge(item.Platform, loc);
                bodySb.AppendLine($"• [{badge}] {text}");
            }

            var copyText = FormatSectionForCopy(rel, bucket, filter, loc);
            var copiedAnnouncement = loc.Format("WhatsNew_Msg_SectionCopied", heading, rel.Version);
            if (string.IsNullOrWhiteSpace(copiedAnnouncement) || copiedAnnouncement == "WhatsNew_Msg_SectionCopied")
                copiedAnnouncement = loc["WhatsNew_Msg_Copied"];

            result.Add(new VersionReleaseSectionItem
            {
                Version = rel.Version,
                ReleaseDate = rel.ReleaseDate,
                SectionKey = bucket,
                Heading = heading,
                BodyText = bodySb.ToString().TrimEnd(),
                CopyText = copyText,
                CopyButtonText = copyLabel,
                CopyButtonAccessibleName = $"{copyLabel}: {heading} — Dare World Radio {rel.Version}",
                SectionAccessibleName = $"{heading} — Dare World Radio {rel.Version}",
                CopiedAnnouncement = copiedAnnouncement
            });
        }

        return result;
    }

    public string FormatAllVersionsForCopy(
        LocalizationService loc,
        VersionPlatformFilter filter = VersionPlatformFilter.All)
    {
        var items = BuildDisplayList(loc, filter);
        var sb = new StringBuilder();
        sb.AppendLine($"Dare World Radio — {loc["WhatsNew_AllVersionsHeading"]}");
        sb.AppendLine(new string('=', 48));
        foreach (var item in items)
        {
            sb.AppendLine();
            sb.AppendLine(item.CopyableText);
            sb.AppendLine();
            sb.AppendLine(new string('-', 40));
        }
        return sb.ToString().Trim();
    }

    private static bool MatchesPlatformFilter(VersionReleaseRecord rel, VersionPlatformFilter filter) => filter switch
    {
        VersionPlatformFilter.All => true,
        VersionPlatformFilter.Linux => rel.Platforms.Any(p => p.Equals("linux", StringComparison.OrdinalIgnoreCase)),
        VersionPlatformFilter.Windows => rel.Platforms.Any(p => p.Equals("windows", StringComparison.OrdinalIgnoreCase)),
        VersionPlatformFilter.Android => rel.Platforms.Any(p => p.Equals("android", StringComparison.OrdinalIgnoreCase)),
        VersionPlatformFilter.Shared => rel.Platforms.Count >= 2,
        _ => true
    };

    private static bool MatchesEntryPlatform(VersionChangeItem item, VersionPlatformFilter filter) => filter switch
    {
        VersionPlatformFilter.All => true,
        VersionPlatformFilter.Linux => item.Platform.Equals("linux", StringComparison.OrdinalIgnoreCase) || item.Platform.Equals("all", StringComparison.OrdinalIgnoreCase),
        VersionPlatformFilter.Windows => item.Platform.Equals("windows", StringComparison.OrdinalIgnoreCase) || item.Platform.Equals("all", StringComparison.OrdinalIgnoreCase) || item.Platform.Equals("both", StringComparison.OrdinalIgnoreCase),
        VersionPlatformFilter.Android => item.Platform.Equals("android", StringComparison.OrdinalIgnoreCase) || item.Platform.Equals("all", StringComparison.OrdinalIgnoreCase) || item.Platform.Equals("both", StringComparison.OrdinalIgnoreCase),
        VersionPlatformFilter.Shared => item.Platform.Equals("both", StringComparison.OrdinalIgnoreCase) || item.Platform.Equals("all", StringComparison.OrdinalIgnoreCase),
        _ => true
    };

    private static string FormatPlatformsBadge(IReadOnlyList<string> platforms)
    {
        if (platforms.Count == 0) return "Linux / Windows / Android";
        return string.Join(" + ", platforms.Select(p => p.ToLowerInvariant() switch
        {
            "linux" => "Linux",
            "windows" => "Windows",
            "android" => "Android",
            _ => p
        }));
    }

    private static string FormatCategoryHeading(string category, LocalizationService loc) => category.ToLowerInvariant() switch
    {
        "added" => loc["WhatsNew_Cat_Added"],
        "improved" => loc["WhatsNew_Cat_Improved"],
        "fixed" => loc["WhatsNew_Cat_Fixed"],
        "changed" => loc["WhatsNew_Cat_Changed"],
        "removed" => loc["WhatsNew_Cat_Removed"],
        "optimizations" => loc["WhatsNew_Cat_Optimizations"],
        _ => category
    };

    private static string? TryReadLocalFile()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Catalog", "version-history.json"),
            Path.Combine(AppContext.BaseDirectory, "Database", "version-history.json"),
            "/usr/share/dare-world-radio-linux/Database/version-history.json"
        ];
        foreach (var path in candidates)
        {
            try
            {
                if (File.Exists(path))
                    return File.ReadAllText(path, Encoding.UTF8);
            }
            catch { }
        }
        return null;
    }

    private static string? TryReadEmbeddedResource()
    {
        try
        {
            var asm = typeof(VersionHistoryService).Assembly;
            using var stream = asm.GetManifestResourceStream("DareWorldRadio.Catalog.version-history.json");
            if (stream is null) return null;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch
        {
            return null;
        }
    }

    public static List<VersionReleaseRecord> ParseJson(string json)
    {
        var list = new List<VersionReleaseRecord>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("releases", out var relArr) || relArr.ValueKind != JsonValueKind.Array)
                return list;

            foreach (var r in relArr.EnumerateArray())
            {
                var version = r.TryGetProperty("version", out var v) ? v.GetString() ?? "" : "";
                var date = r.TryGetProperty("releaseDate", out var d) ? d.GetString() ?? "" : "";
                var platforms = new List<string>();
                if (r.TryGetProperty("platforms", out var pArr) && pArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var p in pArr.EnumerateArray())
                    {
                        var ps = p.GetString();
                        if (!string.IsNullOrWhiteSpace(ps)) platforms.Add(ps);
                    }
                }

                var (titleSr, titleEn, titleMap) = ReadLangObject(r, "title");
                var (sumSr, sumEn, sumMap) = ReadLangObject(r, "summary");
                var entries = new List<VersionChangeItem>();
                if (r.TryGetProperty("entries", out var eArr) && eArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var e in eArr.EnumerateArray())
                    {
                        var cat = e.TryGetProperty("category", out var c) ? c.GetString() ?? "added" : "added";
                        var plat = e.TryGetProperty("platform", out var pl) ? pl.GetString() ?? "both" : "both";
                        var sr = e.TryGetProperty("sr", out var s) ? s.GetString() ?? "" : "";
                        var en = e.TryGetProperty("en", out var enP) ? enP.GetString() ?? "" : "";
                        var tMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var prop in e.EnumerateObject())
                        {
                            if (prop.Name is "category" or "platform") continue;
                            if (prop.Value.ValueKind == JsonValueKind.String)
                                tMap[prop.Name] = prop.Value.GetString() ?? "";
                        }
                        entries.Add(new VersionChangeItem { Category = cat, Platform = plat, Sr = sr, En = en, Translations = tMap });
                    }
                }

                list.Add(new VersionReleaseRecord
                {
                    Version = version,
                    ReleaseDate = date,
                    Platforms = platforms,
                    TitleSr = titleSr,
                    TitleEn = titleEn,
                    TitleByLang = titleMap,
                    SummarySr = sumSr,
                    SummaryEn = sumEn,
                    SummaryByLang = sumMap,
                    Entries = entries
                });
            }
        }
        catch { }

        return list;
    }

    private static (string Sr, string En, Dictionary<string, string> Map) ReadLangObject(JsonElement parent, string propName)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var sr = string.Empty;
        var en = string.Empty;
        if (parent.TryGetProperty(propName, out var obj) && obj.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in obj.EnumerateObject())
            {
                if (p.Value.ValueKind != JsonValueKind.String) continue;
                var val = p.Value.GetString() ?? string.Empty;
                map[p.Name] = val;
                if (p.Name.Equals("sr", StringComparison.OrdinalIgnoreCase)) sr = val;
                else if (p.Name.Equals("en", StringComparison.OrdinalIgnoreCase)) en = val;
            }
        }
        return (sr, en, map);
    }

    private static string TransliterateSerbianLatinToCyrillic(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var result = text
            .Replace("DŽ", "Џ").Replace("Dž", "Џ").Replace("dž", "џ")
            .Replace("LJ", "Љ").Replace("Lj", "Љ").Replace("lj", "љ")
            .Replace("NJ", "Њ").Replace("Nj", "Њ").Replace("nj", "њ");
        var map = new Dictionary<char, char>
        {
            ['A']='А',['B']='Б',['V']='В',['G']='Г',['D']='Д',['Đ']='Ђ',['E']='Е',['Ž']='Ж',['Z']='З',['I']='И',
            ['J']='Ј',['K']='К',['L']='Л',['M']='М',['N']='Н',['O']='О',['P']='П',['R']='Р',['S']='С',['T']='Т',
            ['Ć']='Ћ',['U']='У',['F']='Ф',['H']='Х',['C']='Ц',['Č']='Ч',['Š']='Ш',
            ['a']='а',['b']='б',['v']='в',['g']='г',['d']='д',['đ']='ђ',['e']='е',['ž']='ж',['z']='з',['i']='и',
            ['j']='ј',['k']='к',['l']='л',['m']='м',['n']='н',['o']='о',['p']='п',['r']='р',['s']='с',['t']='т',
            ['ć']='ћ',['u']='у',['f']='ф',['h']='х',['c']='ц',['č']='ч',['š']='ш'
        };
        var sb = new StringBuilder(result.Length);
        foreach (var ch in result) sb.Append(map.TryGetValue(ch, out var cyr) ? cyr : ch);
        return sb.ToString();
    }
}
