// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Globalization;
using System.Text;
using DareWorldRadio.Linux.Services;
using DareWorldRadio.Models;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.UI.Dialogs;

/// <summary>
/// Full suite of keyboard-accessible, Orca/AT-SPI2-ready GTK 4 dialogs for Dare World Radio Linux 4.6.5.
/// </summary>
public static class AppDialogs
{
    public static Gtk.Window CreateDialogShell(Gtk.Window parent, string title, int width = 680, int height = 520)
    {
        var win = Gtk.Window.New();
        win.SetTitle(title);
        win.SetTransientFor(parent);
        win.SetModal(true);
        win.SetDefaultSize(width, height);
        GtkAccessibility.SetAccessibleName(win, title);

        var keyCtrl = Gtk.EventControllerKey.New();
        keyCtrl.OnKeyPressed += (_, args) =>
        {
            if (args.Keyval == 0xff1b) // GDK_KEY_Escape
            {
                win.Close();
                return true;
            }
            return false;
        };
        win.AddController(keyCtrl);
        return win;
    }

    public static void ShowMessage(Gtk.Window parent, AppServices services, string title, string message)
    {
        var win = CreateDialogShell(parent, title, 520, 260);
        var root = GtkBuilders.CreateVBox(12, 16);
        var lbl = GtkBuilders.CreateLabel(message, wrap: true);
        lbl.SetSelectable(true);
        root.Append(GtkBuilders.WrapInScroll(lbl));

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.SetHalign(Gtk.Align.End);
        btnRow.Append(GtkBuilders.CreateButton(services.Localization["Btn_Close"], () => win.Close(), cssClass: "dwr-primary-btn"));
        root.Append(btnRow);

        win.SetChild(root);
        services.Accessibility.Announce($"{title}. {message}", assertive: true);
        win.Present();
    }

    public static void ShowConfirm(Gtk.Window parent, AppServices services, string title, string message, Action onConfirmed)
    {
        var win = CreateDialogShell(parent, title, 500, 200);
        var root = GtkBuilders.CreateVBox(12, 16);
        root.Append(GtkBuilders.CreateLabel(message, wrap: true));

        var btnRow = GtkBuilders.CreateHBox(10);
        btnRow.SetHalign(Gtk.Align.End);
        btnRow.Append(GtkBuilders.CreateButton(services.Localization["Btn_Cancel"], () => win.Close()));
        btnRow.Append(GtkBuilders.CreateButton(services.Localization["Btn_Confirm"], () =>
        {
            win.Close();
            onConfirmed();
        }, cssClass: "dwr-danger-btn"));
        root.Append(btnRow);

        win.SetChild(root);
        services.Accessibility.Announce($"{title}. {message}", assertive: true);
        win.Present();
    }

    public static void ShowEqualizerDialog(Gtk.Window parent, AppServices services)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, loc["Settings_Cat_Equalizer"], 760, 620);
        var eq = services.Settings.Current.Equalizer.Clone();
        eq.EnsureValidDefaults();

        var root = GtkBuilders.CreateVBox(10, 16);
        var statusLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);

        var enabledCheck = GtkBuilders.CreateCheck(loc["Eq_Enabled"], eq.Enabled, v =>
        {
            eq.Enabled = v;
            services.Player.ApplyEqualizerSettings(eq);
        });
        root.Append(enabledCheck);

        var presets = EqualizerPresets.BuiltIn;
        var presetNames = presets.Select(p => p.Name).ToArray();
        var selIdx = Math.Max(0, presets.ToList().FindIndex(p => p.Name.Equals(eq.ActivePresetName, StringComparison.OrdinalIgnoreCase)));

        var bandSliders = new Gtk.Scale[10];

        root.Append(GtkBuilders.CreateDropDownRow(loc["Eq_Preset"], presetNames, selIdx, idx =>
        {
            var p = presets[idx];
            eq.ActivePresetName = p.Name;
            eq.PreampDb = p.PreampDb;
            Array.Copy(p.BandsDb, eq.BandsDb, Math.Min(p.BandsDb.Length, eq.BandsDb.Length));
            if (services.Settings.Current.AutoEnableEqOnPresetChange)
            {
                eq.Enabled = true;
                enabledCheck.SetActive(true);
            }
            for (var i = 0; i < 10; i++)
                bandSliders[i]?.SetValue(eq.BandsDb[i]);
            services.Player.ApplyEqualizerSettings(eq);
            statusLbl.SetText($"{loc["Eq_Preset"]}: {p.Name}");
            services.Accessibility.Announce($"{loc["Eq_Preset"]}: {p.Name}");
        }));

        root.Append(GtkBuilders.CreateSliderRow(loc["Eq_Preamp"], -12, 12, 0.5, eq.PreampDb, " dB", v =>
        {
            eq.PreampDb = (float)v;
            services.Player.ApplyEqualizerSettings(eq);
        }));
        root.Append(GtkBuilders.CreateSliderRow(loc["Eq_Bass"], -12, 12, 0.5, eq.BassDb, " dB", v =>
        {
            eq.BassDb = (float)v;
            services.Player.ApplyEqualizerSettings(eq);
        }));
        root.Append(GtkBuilders.CreateSliderRow(loc["Eq_Mid"], -12, 12, 0.5, eq.MidDb, " dB", v =>
        {
            eq.MidDb = (float)v;
            services.Player.ApplyEqualizerSettings(eq);
        }));
        root.Append(GtkBuilders.CreateSliderRow(loc["Eq_Treble"], -12, 12, 0.5, eq.TrebleDb, " dB", v =>
        {
            eq.TrebleDb = (float)v;
            services.Player.ApplyEqualizerSettings(eq);
        }));
        root.Append(GtkBuilders.CreateSliderRow(loc["Eq_Balance"], -100, 100, 5, eq.Balance, "%", v =>
        {
            eq.Balance = (int)Math.Round(v);
            services.Player.ApplyEqualizerSettings(eq);
        }));

        var optionsRow = GtkBuilders.CreateHBox(12);
        optionsRow.Append(GtkBuilders.CreateCheck(loc["Eq_BassBoost"], eq.BassBoostEnabled, v => { eq.BassBoostEnabled = v; services.Player.ApplyEqualizerSettings(eq); }));
        optionsRow.Append(GtkBuilders.CreateCheck(loc["Eq_Loudness"], eq.LoudnessEnabled, v => { eq.LoudnessEnabled = v; services.Player.ApplyEqualizerSettings(eq); }));
        optionsRow.Append(GtkBuilders.CreateCheck(loc["Eq_VirtualSurround"], eq.VirtualSurroundEnabled, v => { eq.VirtualSurroundEnabled = v; services.Player.ApplyEqualizerSettings(eq); }));
        root.Append(optionsRow);

        var bandsBox = GtkBuilders.CreateVBox(4);
        var freqs = EqualizerPresets.BandLabels;
        for (var i = 0; i < 10; i++)
        {
            var bandIdx = i;
            var bRow = GtkBuilders.CreateHBox(8);
            var bLbl = GtkBuilders.CreateLabel(freqs[i], wrap: false);
            bLbl.SetSizeRequest(70, -1);
            var sc = Gtk.Scale.NewWithRange(Gtk.Orientation.Horizontal, -12, 12, 0.5);
            sc.SetValue(eq.BandsDb[bandIdx]);
            sc.SetDrawValue(false);
            sc.SetHexpand(true);
            GtkAccessibility.SetAccessibleName(sc, $"{loc["Settings_Cat_Equalizer"]} {freqs[i]}");
            var vLbl = GtkBuilders.CreateLabel($"{eq.BandsDb[bandIdx]:+0.0;-0.0;0.0} dB", wrap: false);
            vLbl.SetSizeRequest(75, -1);
            sc.OnValueChanged += (_, _) =>
            {
                var val = (float)sc.GetValue();
                eq.BandsDb[bandIdx] = val;
                vLbl.SetText($"{val:+0.0;-0.0;0.0} dB");
                services.Player.ApplyEqualizerSettings(eq);
            };
            bandSliders[i] = sc;
            bRow.Append(bLbl);
            bRow.Append(sc);
            bRow.Append(vLbl);
            bandsBox.Append(bRow);
        }

        root.Append(GtkBuilders.WrapInScroll(bandsBox));
        root.Append(statusLbl);

        var footer = GtkBuilders.CreateHBox(10);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(GtkBuilders.CreateButton(loc["Eq_Btn_ResetFlat"], () =>
        {
            eq.ActivePresetName = "Normal";
            eq.PreampDb = 0;
            eq.BassDb = 0;
            eq.MidDb = 0;
            eq.TrebleDb = 0;
            Array.Fill(eq.BandsDb, 0f);
            for (var i = 0; i < 10; i++) bandSliders[i].SetValue(0);
            services.Player.ApplyEqualizerSettings(eq);
            statusLbl.SetText(loc["Eq_Btn_ResetFlat"]);
            services.Accessibility.Announce(loc["Eq_Btn_ResetFlat"]);
        }));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Save"], () =>
        {
            services.Settings.Current.Equalizer = eq.Clone();
            services.Settings.Save(services.Settings.Current);
            services.Player.ApplyEqualizerSettings(eq);
            services.Accessibility.Announce(loc["Status_SettingsSaved"]);
            win.Close();
        }, cssClass: "dwr-primary-btn"));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Close"], () => win.Close()));
        root.Append(footer);

        win.SetChild(root);
        win.Present();
    }

    public static void PopulateWhatsNewDetailsBox(
        Gtk.Box container,
        Gtk.Widget clipboardOwner,
        AppServices services,
        VersionReleaseDisplayItem? item,
        Action<string>? onStatus = null)
    {
        var loc = services.Localization;
        while (container.GetFirstChild() is Gtk.Widget child)
            container.Remove(child);

        if (item is null)
        {
            container.Append(GtkBuilders.CreateLabel(loc["Status_NoResults"], wrap: true, muted: true));
            return;
        }

        void Notify(string message)
        {
            onStatus?.Invoke(message);
            services.Accessibility.Announce(message);
        }

        container.Append(GtkBuilders.CreateHeading(item.ListDisplayTitle));
        if (!string.IsNullOrWhiteSpace(item.Title))
            container.Append(GtkBuilders.CreateLabel(item.Title, wrap: true));
        if (item.HasSummary)
        {
            var summaryLbl = GtkBuilders.CreateLabel(item.Summary, wrap: true);
            summaryLbl.SetSelectable(true);
            container.Append(summaryLbl);
        }

        var versionActionRow = GtkBuilders.CreateHBox(8);
        var copyVersionBtn = Gtk.Button.NewWithLabel(loc["WhatsNew_Btn_CopyCurrent"]);
        copyVersionBtn.SetFocusable(true);
        var copyVerAccName = !string.IsNullOrWhiteSpace(item.CopyVersionAccessibleName)
            ? item.CopyVersionAccessibleName
            : $"{loc["WhatsNew_Btn_CopyCurrent"]} — Dare World Radio {item.Version}";
        GtkAccessibility.SetNameAndTooltip(copyVersionBtn, copyVerAccName, copyVerAccName);
        copyVersionBtn.OnClicked += (_, _) =>
        {
            GtkBuilders.CopyToClipboard(clipboardOwner, item.CopyableText);
            Notify(loc["WhatsNew_Msg_Copied"]);
        };
        versionActionRow.Append(copyVersionBtn);
        container.Append(versionActionRow);

        foreach (var section in item.Sections)
        {
            var card = GtkBuilders.CreateVBox(6, 8);
            card.AddCssClass("dwr-card");

            var headerRow = GtkBuilders.CreateHBox(8);
            var headingLbl = GtkBuilders.CreateHeading(section.Heading);
            headingLbl.SetHexpand(true);
            headerRow.Append(headingLbl);

            var copySecBtn = Gtk.Button.NewWithLabel(section.CopyButtonText);
            copySecBtn.SetFocusable(true);
            GtkAccessibility.SetNameAndTooltip(copySecBtn, section.CopyButtonAccessibleName, section.CopyButtonAccessibleName);
            var capturedSection = section;
            copySecBtn.OnClicked += (_, _) =>
            {
                GtkBuilders.CopyToClipboard(clipboardOwner, capturedSection.CopyText);
                Notify(capturedSection.CopiedAnnouncement);
            };
            headerRow.Append(copySecBtn);
            card.Append(headerRow);

            var bodyLbl = GtkBuilders.CreateLabel(section.BodyText, wrap: true);
            bodyLbl.SetSelectable(true);
            GtkAccessibility.SetAccessibleName(bodyLbl, section.SectionAccessibleName);
            card.Append(bodyLbl);

            container.Append(card);
        }
    }

    public static void ShowWhatsNewDialog(Gtk.Window parent, AppServices services)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, $"{loc["Nav_WhatsNew"]} — {LicenseContentProvider.AppVersion}", 840, 640);
        var root = GtkBuilders.CreateVBox(10, 16);

        var currentFilter = VersionPlatformFilter.All;
        var searchQuery = string.Empty;

        root.Append(GtkBuilders.CreateHeading($"Dare World Radio Linux {LicenseContentProvider.AppVersion} ({LicenseContentProvider.ReleaseDateIso})"));

        var filterRow = GtkBuilders.CreateHBox(6);
        var listBox = Gtk.ListBox.New();
        GtkAccessibility.SetAccessibleName(listBox, loc["WhatsNew_AllVersionsHeading"]);
        var detailsBox = GtkBuilders.CreateVBox(8, 8);
        GtkAccessibility.SetAccessibleName(detailsBox, loc["WhatsNew_DetailsRegionName"]);

        IReadOnlyList<VersionReleaseDisplayItem> currentItems = [];

        void RefreshList()
        {
            while (listBox.GetFirstChild() is Gtk.Widget child) listBox.Remove(child);
            currentItems = services.VersionHistory.BuildDisplayList(loc, currentFilter, searchQuery);
            foreach (var item in currentItems)
            {
                var row = Gtk.ListBoxRow.New();
                row.SetChild(GtkBuilders.CreateLabel(item.ListDisplayTitle, wrap: true));
                GtkAccessibility.SetAccessibleName(row, item.AccessibleLabel);
                listBox.Append(row);
            }
            PopulateWhatsNewDetailsBox(detailsBox, win, services, currentItems.Count > 0 ? currentItems[0] : null);
        }

        listBox.OnRowSelected += (_, args) =>
        {
            if (args.Row is null) return;
            var idx = args.Row.GetIndex();
            if (idx >= 0 && idx < currentItems.Count)
            {
                PopulateWhatsNewDetailsBox(detailsBox, win, services, currentItems[idx]);
                services.Accessibility.Announce(currentItems[idx].AccessibleLabel);
            }
        };

        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_All"], () => { currentFilter = VersionPlatformFilter.All; RefreshList(); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Windows"], () => { currentFilter = VersionPlatformFilter.Windows; RefreshList(); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Android"], () => { currentFilter = VersionPlatformFilter.Android; RefreshList(); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Linux"], () => { currentFilter = VersionPlatformFilter.Linux; RefreshList(); }));
        filterRow.Append(GtkBuilders.CreateButton(loc["WhatsNew_Filter_Shared"], () => { currentFilter = VersionPlatformFilter.Shared; RefreshList(); }));

        var search = Gtk.SearchEntry.New();
        search.SetPlaceholderText(loc["Search_Placeholder"]);
        search.SetHexpand(true);
        GtkAccessibility.SetAccessibleName(search, loc["Search_Placeholder"]);
        search.OnSearchChanged += (_, _) => { searchQuery = search.GetText(); RefreshList(); };
        filterRow.Append(search);
        root.Append(filterRow);

        var paned = Gtk.Paned.New(Gtk.Orientation.Horizontal);
        paned.SetVexpand(true);
        paned.SetPosition(280);
        paned.SetStartChild(GtkBuilders.WrapInScroll(listBox));
        paned.SetEndChild(GtkBuilders.WrapInScroll(detailsBox));
        root.Append(paned);

        var footer = GtkBuilders.CreateHBox(8);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(GtkBuilders.CreateButton(loc["WhatsNew_Btn_CopyCurrent"], () =>
        {
            var sel = listBox.GetSelectedRow()?.GetIndex() ?? 0;
            if (sel >= 0 && sel < currentItems.Count)
            {
                GtkBuilders.CopyToClipboard(win, currentItems[sel].CopyableText);
                services.Accessibility.Announce(loc["WhatsNew_Msg_Copied"]);
            }
        }));
        footer.Append(GtkBuilders.CreateButton(loc["WhatsNew_Btn_CopyAll"], () =>
        {
            GtkBuilders.CopyToClipboard(win, services.VersionHistory.FormatAllVersionsForCopy(loc, currentFilter));
            services.Accessibility.Announce(loc["WhatsNew_Msg_Copied"]);
        }));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Close"], () => win.Close(), cssClass: "dwr-primary-btn"));
        root.Append(footer);

        RefreshList();
        win.SetChild(root);
        services.Accessibility.Announce($"{loc["Nav_WhatsNew"]}. Dare World Radio Linux {LicenseContentProvider.AppVersion}");
        win.Present();
    }

    public static void ShowUpdateDialog(Gtk.Window parent, AppServices services)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, loc["Settings_Cat_Updates"], 640, 440);
        var root = GtkBuilders.CreateVBox(10, 16);

        root.Append(GtkBuilders.CreateHeading($"Dare World Radio Linux {services.Updater.CurrentVersion}"));
        var statusLbl = GtkBuilders.CreateLabel(loc["Update_Stage_Checking"], wrap: true);
        var notesView = Gtk.TextView.New();
        notesView.SetEditable(false);
        notesView.SetWrapMode(Gtk.WrapMode.Word);
        GtkAccessibility.SetAccessibleName(notesView, loc["Settings_Cat_Updates"]);

        UpdateReleaseInfo? discoveredRelease = null;
        var downloadBtn = GtkBuilders.CreateButton(loc["Update_Btn_Download"], async () =>
        {
            if (discoveredRelease is null) return;
            statusLbl.SetText(loc["Update_Stage_Downloading"]);
            var res = await services.Updater.DownloadAndVerifyPackageAsync(
                discoveredRelease,
                new Progress<UpdateProgressReport>(p => GtkBuilders.RunOnMainThread(() => statusLbl.SetText($"{loc[p.StageKey]} ({p.Percent:0}%)"))),
                services.Settings.Current.VerifyUpdateSha256Strict);
            GtkBuilders.RunOnMainThread(() =>
            {
                if (res.Success)
                {
                    var hint = UpdateService.BuildUserInstallHint(discoveredRelease, res.DownloadedFilePath);
                    var msg = $"Downloaded: {res.DownloadedFilePath}\nSHA-256: {res.ComputedSha256}\nVerified: {res.ChecksumVerified}\n\nInstall command (preserves your database, favorites, and settings):\n{hint}";
                    statusLbl.SetText(loc["Update_DownloadReady"]);
                    notesView.GetBuffer().SetText(msg, -1);
                    services.Accessibility.Announce(loc["Update_DownloadReady"], assertive: true);
                }
                else
                {
                    statusLbl.SetText($"{loc[res.ErrorKey ?? "Update_Error_Generic"]}: {res.ErrorDetail}");
                    services.Accessibility.Announce(statusLbl.GetText(), assertive: true);
                }
            });
        }, cssClass: "dwr-primary-btn");
        downloadBtn.SetSensitive(false);

        root.Append(statusLbl);
        root.Append(GtkBuilders.WrapInScroll(notesView));

        var dlRow = GtkBuilders.CreateHBox(6);
        dlRow.Append(GtkBuilders.CreateButton(loc["Update_Btn_DirectWindows"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialWindowsLatestReleasePageUrl, services.Log)));
        dlRow.Append(GtkBuilders.CreateButton(loc["Update_Btn_DirectAndroid"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialAndroidLatestReleasePageUrl, services.Log)));
        dlRow.Append(GtkBuilders.CreateButton(loc["Update_Btn_DirectLinux"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialLatestReleasePageUrl, services.Log)));
        root.Append(dlRow);
        var guideLbl = GtkBuilders.CreateLabel(loc["Update_InstallGuidesBody"], wrap: true, muted: true);
        guideLbl.SetSelectable(true);
        root.Append(guideLbl);

        var footer = GtkBuilders.CreateHBox(8);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(downloadBtn);
        footer.Append(GtkBuilders.CreateButton(loc["Update_Btn_OpenReleases"], () =>
            LicenseContentProvider.TryOpenExternalUri(UpdateService.OfficialLatestReleasePageUrl, services.Log)));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Close"], () => win.Close()));
        root.Append(footer);

        win.SetChild(root);
        win.Present();

        _ = Task.Run(async () =>
        {
            var result = await services.Updater.CheckForUpdatesAsync();
            GtkBuilders.RunOnMainThread(() =>
            {
                if (!result.Success)
                {
                    statusLbl.SetText($"{loc[result.ErrorKey ?? "Update_Error_Generic"]}: {result.ErrorDetail}");
                    notesView.GetBuffer().SetText($"Repository: {UpdateService.OfficialLatestReleasePageUrl}\nCurrent version: {result.CurrentVersion}", -1);
                }
                else if (result.IsUpdateAvailable && result.LatestRelease is not null)
                {
                    discoveredRelease = result.LatestRelease;
                    statusLbl.SetText($"New Linux version available: {result.LatestRelease.Version} ({result.LatestRelease.PackageFileName})");
                    notesView.GetBuffer().SetText(result.LatestRelease.ReleaseNotes, -1);
                    downloadBtn.SetSensitive(!string.IsNullOrWhiteSpace(result.LatestRelease.PackageDownloadUrl));
                }
                else
                {
                    statusLbl.SetText($"{loc["Update_UpToDate"]} ({result.CurrentVersion})");
                    notesView.GetBuffer().SetText(result.LatestRelease?.ReleaseNotes ?? $"Dare World Radio Linux {result.CurrentVersion} is up to date.", -1);
                }
                services.Accessibility.Announce(statusLbl.GetText());
            });
        });
    }

    public static void ShowSubmitStationDialog(Gtk.Window parent, AppServices services, RadioStation? prefill = null)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, loc["Sub_Btn_AddRadioStation"], 620, 540);
        var root = GtkBuilders.CreateVBox(8, 16);

        var draft = new StationSubmissionDraft
        {
            Name = prefill?.Name ?? string.Empty,
            StreamUrl = prefill is not null ? StationShareService.GetEffectiveUrl(prefill) : string.Empty,
            Country = prefill?.Country ?? string.Empty,
            City = prefill?.City ?? string.Empty,
            Genre = prefill?.Tags ?? string.Empty,
            Website = prefill?.Homepage ?? string.Empty,
            Platform = "Linux"
        };

        root.Append(GtkBuilders.CreateEntryRow(loc["Field_Name"], draft.Name, v => draft.Name = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_StreamUrl"], draft.StreamUrl, v => draft.StreamUrl = v, "https://..."));
        root.Append(GtkBuilders.CreateEntryRow(loc["Field_Country"], draft.Country, v => draft.Country = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Field_City"], draft.City, v => draft.City = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_Genre"], draft.Genre, v => draft.Genre = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_Website"], draft.Website, v => draft.Website = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_Notes"], draft.Notes, v => draft.Notes = v));

        var feedbackLbl = GtkBuilders.CreateLabel(string.Empty, muted: true);
        root.Append(feedbackLbl);

        var btnRow = GtkBuilders.CreateHBox(8);
        btnRow.SetHalign(Gtk.Align.End);
        btnRow.Append(GtkBuilders.CreateButton("Email Proposal", () =>
        {
            var payload = EmailClientLauncherService.BuildProposalPayload(draft);
            var res = services.EmailLauncher.Launch(services.Settings.Current.PreferredProposalEmailClient, payload);
            feedbackLbl.SetText(res.Success ? "Opened email client with station proposal." : (res.ErrorMessage ?? "Email launch failed."));
            services.Accessibility.Announce(feedbackLbl.GetText());
        }, cssClass: "dwr-primary-btn"));
        btnRow.Append(GtkBuilders.CreateButton("GitHub Issue Form", () =>
        {
            var url = GitHubSubmissionService.BuildPreFilledIssueFormUrl(draft);
            LicenseContentProvider.TryOpenExternalUri(url, services.Log);
        }));
        btnRow.Append(GtkBuilders.CreateButton(loc["Btn_Close"], () => win.Close()));
        root.Append(btnRow);

        win.SetChild(root);
        win.Present();
    }

    public static void ShowAddCustomOrOpenUrlDialog(
        Gtk.Window parent,
        AppServices services,
        Func<RadioStation, Task> onPlayStation,
        Action? onSavedCustom = null)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, loc["Menu_OpenUrl"], 560, 340);
        var root = GtkBuilders.CreateVBox(8, 16);

        string name = string.Empty, url = string.Empty, country = "Serbia", city = string.Empty, tags = string.Empty;
        root.Append(GtkBuilders.CreateEntryRow(loc["Field_Name"], name, v => name = v, "My Radio Station"));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_StreamUrl"], url, v => url = v, "https://stream.example.com/live.mp3"));
        root.Append(GtkBuilders.CreateEntryRow(loc["Field_Country"], country, v => country = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Field_City"], city, v => city = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_Genre"], tags, v => tags = v));

        var footer = GtkBuilders.CreateHBox(8);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Play"], () =>
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            var st = new RadioStation
            {
                StationUuid = $"custom-{Guid.NewGuid():N}",
                Name = string.IsNullOrWhiteSpace(name) ? url.Trim() : name.Trim(),
                Url = url.Trim(),
                UrlResolved = url.Trim(),
                Country = country.Trim(),
                City = city.Trim(),
                Tags = tags.Trim(),
                IsCustom = true
            };
            win.Close();
            _ = onPlayStation(st);
        }, cssClass: "dwr-primary-btn"));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Save"], async () =>
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            var st = new RadioStation
            {
                StationUuid = $"custom-{Guid.NewGuid():N}",
                Name = string.IsNullOrWhiteSpace(name) ? url.Trim() : name.Trim(),
                Url = url.Trim(),
                UrlResolved = url.Trim(),
                Country = country.Trim(),
                City = city.Trim(),
                Tags = tags.Trim(),
                IsCustom = true,
                LastCheckOk = true
            };
            await services.Database.SaveCustomStationAsync(st);
            onSavedCustom?.Invoke();
            services.Accessibility.Announce($"Saved custom station: {st.Name}");
            win.Close();
        }));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Cancel"], () => win.Close()));
        root.Append(footer);

        win.SetChild(root);
        win.Present();
    }

    public static void ShowScheduledRecordingsDialog(Gtk.Window parent, AppServices services, RadioStation? currentStation)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, loc["Shortcut_OpenScheduledRecordings"], 680, 500);
        var root = GtkBuilders.CreateVBox(10, 16);

        var listBox = Gtk.ListBox.New();
        GtkAccessibility.SetAccessibleName(listBox, loc["Shortcut_OpenScheduledRecordings"]);

        void ReloadList()
        {
            while (listBox.GetFirstChild() is Gtk.Widget c) listBox.Remove(c);
            foreach (var job in services.ScheduledRecordings.GetJobs())
            {
                var rowBox = GtkBuilders.CreateHBox(8);
                var lbl = GtkBuilders.CreateLabel(job.AccessibleLabel);
                lbl.SetHexpand(true);
                rowBox.Append(lbl);
                rowBox.Append(GtkBuilders.CreateButton(loc["Btn_Delete"], () =>
                {
                    services.ScheduledRecordings.RemoveSchedule(job.Id);
                    ReloadList();
                }, cssClass: "dwr-danger-btn"));
                var row = Gtk.ListBoxRow.New();
                row.SetChild(rowBox);
                GtkAccessibility.SetAccessibleName(row, job.AccessibleLabel);
                listBox.Append(row);
            }
        }

        string stName = currentStation?.Name ?? string.Empty;
        string stUrl = currentStation is not null ? StationShareService.GetEffectiveUrl(currentStation) : string.Empty;
        int durationMin = 60;
        int delayMin = 15;

        root.Append(GtkBuilders.CreateEntryRow(loc["Field_Name"], stName, v => stName = v));
        root.Append(GtkBuilders.CreateEntryRow(loc["Sub_Field_StreamUrl"], stUrl, v => stUrl = v));
        root.Append(GtkBuilders.CreateSliderRow("Start in (minutes)", 1, 1440, 5, delayMin, " min", v => delayMin = (int)Math.Round(v)));
        root.Append(GtkBuilders.CreateSliderRow("Duration (minutes)", 5, 480, 5, durationMin, " min", v => durationMin = (int)Math.Round(v)));

        var addBtn = GtkBuilders.CreateButton(loc["Btn_Save"], () =>
        {
            if (string.IsNullOrWhiteSpace(stUrl)) return;
            var target = currentStation ?? new RadioStation
            {
                StationUuid = $"sched-{Guid.NewGuid():N}",
                Name = string.IsNullOrWhiteSpace(stName) ? stUrl : stName,
                Url = stUrl,
                UrlResolved = stUrl
            };
            var start = DateTime.Now.AddMinutes(delayMin);
            services.ScheduledRecordings.AddSchedule(
                target,
                start,
                start.AddMinutes(durationMin),
                services.Settings.Current.RecordingFormat,
                services.Settings.Current.RecordingBitrateKbps,
                ScheduleRecurrence.OneTime,
                false,
                services.Settings.Current.ScheduledRecordingEndAction);
            ReloadList();
            services.Accessibility.Announce("Scheduled recording added.");
        }, cssClass: "dwr-primary-btn");

        var topActions = GtkBuilders.CreateHBox(8);
        topActions.Append(addBtn);
        root.Append(topActions);
        root.Append(GtkBuilders.WrapInScroll(listBox));

        var footer = GtkBuilders.CreateHBox(8);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Close"], () => win.Close()));
        root.Append(footer);

        ReloadList();
        win.SetChild(root);
        win.Present();
    }

    public static void ShowCloudSyncDialog(Gtk.Window parent, AppServices services)
    {
        var loc = services.Localization;
        var win = CreateDialogShell(parent, loc["Sync_Title"], 640, 440);
        var root = GtkBuilders.CreateVBox(10, 16);

        var session = services.CloudSync.CurrentSession;
        var statusLbl = GtkBuilders.CreateLabel(
            session is not null
                ? $"Signed in: {(services.Settings.Current.MaskSyncAccountInUi ? "***" : session.Email)}"
                : "Not signed in. Connect your Dare World Radio account (GitHub Gist / Sync Relay) to sync favorites across Linux, Windows, and Android.",
            wrap: true);
        root.Append(statusLbl);

        string customRelayUrl = services.Settings.Current.SyncServerUrl;
        root.Append(GtkBuilders.CreateEntryRow("Custom Relay URL (optional)", customRelayUrl, v => customRelayUrl = v, "https://..."));

        var actionRow = GtkBuilders.CreateHBox(8);
        actionRow.Append(GtkBuilders.CreateButton("Sync Now", async () =>
        {
            services.Settings.Current.SyncServerUrl = customRelayUrl.Trim();
            services.Settings.Save(services.Settings.Current);
            statusLbl.SetText("Syncing favorites...");
            var res = await services.CloudSync.SyncNowAsync();
            GtkBuilders.RunOnMainThread(() =>
            {
                statusLbl.SetText(res.Message);
                services.Accessibility.Announce(res.Message);
            });
        }, cssClass: "dwr-primary-btn"));

        actionRow.Append(GtkBuilders.CreateButton("Open Sign-In Page", () =>
            LicenseContentProvider.TryOpenExternalUri("https://github.com/settings/tokens", services.Log)));

        actionRow.Append(GtkBuilders.CreateButton("Sign Out", () =>
        {
            services.CloudSync.SignOut();
            statusLbl.SetText("Signed out and encrypted local session removed.");
            services.Accessibility.Announce(statusLbl.GetText());
        }, cssClass: "dwr-danger-btn"));
        root.Append(actionRow);

        var footer = GtkBuilders.CreateHBox(8);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Close"], () => win.Close()));
        root.Append(footer);

        win.SetChild(root);
        win.Present();
    }
}
