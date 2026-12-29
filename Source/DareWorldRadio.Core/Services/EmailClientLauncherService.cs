// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;
using System.IO;
using System.Text;
using DareWorldRadio.Models;

namespace DareWorldRadio.Services;

public sealed record EmailComposePayload(string Recipient, string Subject, string Body, string MailtoUrl);

public sealed record EmailClientLaunchResult(
    bool Success,
    bool ClientNotFound,
    ProposalEmailClient Client,
    string? ResolvedExecutablePath = null,
    string? ErrorMessage = null);

/// <summary>
/// Launches the selected Linux email client (Default xdg-open mailto handler, Mozilla Thunderbird,
/// or Evolution/Outlook fallback) with a pre-filled UTF-8 station proposal message.
/// </summary>
public sealed class EmailClientLauncherService
{
    private readonly LogService? _log;

    public EmailClientLauncherService(LogService? log = null)
    {
        _log = log;
    }

    public static EmailComposePayload BuildProposalPayload(StationSubmissionDraft draft) => new(
        Recipient: StationProblemReportService.AdminContactEmail,
        Subject: GitHubSubmissionService.BuildProposalEmailSubject(draft),
        Body: GitHubSubmissionService.BuildProposalEmailBody(draft),
        MailtoUrl: GitHubSubmissionService.BuildZeroGitHubMailtoUrl(draft));

    public EmailClientLaunchResult Launch(ProposalEmailClient client, EmailComposePayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (client == ProposalEmailClient.MozillaThunderbird)
        {
            var tb = FindInPath("thunderbird");
            if (!string.IsNullOrWhiteSpace(tb))
            {
                try
                {
                    var composeArg = $"to='{EscapeCompose(payload.Recipient)}',subject='{EscapeCompose(payload.Subject)}',body='{EscapeCompose(payload.Body)}'";
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = tb,
                        ArgumentList = { "-compose", composeArg },
                        UseShellExecute = false
                    });
                    return new EmailClientLaunchResult(true, false, client, tb);
                }
                catch (Exception ex)
                {
                    _log?.Warn("Could not start Thunderbird compose window.", ex);
                }
            }
            return new EmailClientLaunchResult(false, true, client, null, "Mozilla Thunderbird not found in PATH.");
        }

        // Default Linux mailto handler via xdg-open
        var opened = LicenseContentProvider.TryOpenExternalUri(payload.MailtoUrl, _log);
        return opened
            ? new EmailClientLaunchResult(true, false, client, "xdg-open")
            : new EmailClientLaunchResult(false, false, client, null, "Could not open default Linux email client.");
    }

    private static string EscapeCompose(string value) =>
        (value ?? string.Empty).Replace("'", "\\'").Replace("\r\n", "\n");

    private static string? FindInPath(string binaryName)
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(dir, binaryName);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
