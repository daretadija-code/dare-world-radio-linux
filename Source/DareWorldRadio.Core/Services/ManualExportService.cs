// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.IO;
using System.Text;

namespace DareWorldRadio.Services;

public enum ManualExportFormat
{
    Txt,
    Markdown
}

/// <summary>
/// Exports the complete Dare World Radio Linux user manual in accessible UTF-8 TXT or Markdown.
/// </summary>
public static class ManualExportService
{
    public static string BuildSuggestedFileName(string? languageCode, ManualExportFormat format)
    {
        var normalized = LocalizationService.NormalizeLanguageCode(languageCode);
        var ext = format == ManualExportFormat.Markdown ? "md" : "txt";
        return $"Dare_World_Radio_Linux_{LicenseContentProvider.AppVersion}_Manual_{normalized}.{ext}";
    }

    public static string BuildCompletePlainText(
        LocalizationService loc,
        IReadOnlyDictionary<string, string>? activeShortcuts = null)
    {
        var topics = HelpContentProvider.GetTopics(loc, activeShortcuts);
        var complete = topics.FirstOrDefault(t => t.Id == "complete");
        if (complete is not null && !string.IsNullOrWhiteSpace(complete.Content))
            return complete.Content;

        var sb = new StringBuilder();
        foreach (var t in topics)
        {
            sb.AppendLine(t.Title);
            sb.AppendLine(new string('=', Math.Min(60, Math.Max(12, t.Title.Length))));
            sb.AppendLine(t.Content);
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }

    public static void ExportTxt(
        string outputPath,
        LocalizationService loc,
        IReadOnlyDictionary<string, string>? activeShortcuts = null)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var text = BuildCompletePlainText(loc, activeShortcuts);
        File.WriteAllText(outputPath, text + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public static void ExportMarkdown(
        string outputPath,
        LocalizationService loc,
        IReadOnlyDictionary<string, string>? activeShortcuts = null)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var topics = HelpContentProvider.GetTopics(loc, activeShortcuts).Where(t => t.Id != "complete");
        var sb = new StringBuilder();
        sb.AppendLine($"# Dare World Radio Linux {LicenseContentProvider.AppVersion}");
        sb.AppendLine();
        foreach (var t in topics)
        {
            sb.AppendLine($"## {t.Title}");
            sb.AppendLine();
            sb.AppendLine(t.Content);
            sb.AppendLine();
        }
        File.WriteAllText(outputPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
