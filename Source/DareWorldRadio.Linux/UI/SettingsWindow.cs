// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using DareWorldRadio.Linux.Services;
using DareWorldRadio.Linux.UI.Tabs;
using DareWorldRadio.Models;
using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.UI;

/// <summary>
/// Full 30-Tab Settings Window for Dare World Radio Linux 4.6.5.
/// Matches the exact 30 tabs, exact order (1..30), exact localized titles, and real functional
/// controls of Windows & Android 4.6.5, natively rendered via GTK 4 Notebook with full AT-SPI2 / Orca support.
/// </summary>
public sealed class SettingsWindow
{
    private readonly AppServices _services;
    private readonly Gtk.Window _parent;
    private readonly Action _onSettingsApplied;
    private readonly Gtk.Window _window;
    private readonly Gtk.Notebook _notebook;
    private readonly Gtk.Label _liveStatusLabel;
    private AppSettings _draft;

    public Gtk.Window Window => _window;
    public int TabCount => _notebook.GetNPages();

    public SettingsWindow(
        Gtk.Window parent,
        AppServices services,
        Action onSettingsApplied,
        string? initialTabId = null)
    {
        _parent = parent;
        _services = services;
        _onSettingsApplied = onSettingsApplied;

        // Work on a deep clone via JSON so Cancel truly reverts unsaved edits
        var json = System.Text.Json.JsonSerializer.Serialize(services.Settings.Current);
        _draft = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        _draft.EnsureValidDefaults();

        var loc = services.Localization;
        _window = Dialogs.AppDialogs.CreateDialogShell(parent, loc["Settings_Title"], 1000, 720);

        var root = GtkBuilders.CreateVBox(10, 14);

        _liveStatusLabel = GtkBuilders.CreateLabel(
            $"{loc["Settings_Title"]} — 30 tabs (Ctrl+PageUp / Ctrl+PageDown)",
            muted: true);
        root.Append(_liveStatusLabel);

        _notebook = Gtk.Notebook.New();
        _notebook.SetScrollable(true);
        _notebook.SetVexpand(true);
        _notebook.SetHexpand(true);
        GtkAccessibility.SetAccessibleName(_notebook, loc["Settings_Title"]);

        BuildAll30Tabs();

        _notebook.OnSwitchPage += (_, args) =>
        {
            var idx = (int)args.PageNum;
            if (idx >= 0 && idx < SettingsTabRegistry.AllTabs.Count)
            {
                var def = SettingsTabRegistry.AllTabs[idx];
                var title = SettingsTabRegistry.GetLocalizedTitle(def, _services.Localization);
                var msg = $"{def.Index}/30: {title}";
                _liveStatusLabel.SetText(msg);
                GtkAccessibility.AnnounceToOrca(_window, _liveStatusLabel, msg, assertive: false);
                _draft.LastSettingsTabIndex = idx;
            }
        };

        root.Append(_notebook);

        // Footer buttons: Restore Defaults, Cancel, Save
        var footer = GtkBuilders.CreateHBox(10);
        footer.SetHalign(Gtk.Align.End);
        footer.Append(GtkBuilders.CreateButton(loc["Settings_Btn_RestoreDefaults"], () =>
        {
            Action doReset = () =>
            {
                _draft = _services.Settings.ResetToDefaults();
                _services.Localization.SetLanguage(_draft.LanguageCode);
                _services.Shortcuts.LoadFromMap(_draft.Shortcuts);
                GtkAccessibility.ApplyThemeCss(_draft);
                _onSettingsApplied();
                _services.Accessibility.Announce(loc["Settings_Btn_RestoreDefaults"], assertive: true);
                _window.Close();
            };

            if (_draft.ConfirmBeforeResetSettings)
            {
                Dialogs.AppDialogs.ShowConfirm(_window, _services, loc["Settings_Btn_RestoreDefaults"],
                    "Reset all 30 settings tabs to default values?", doReset);
            }
            else
            {
                doReset();
            }
        }));

        footer.Append(GtkBuilders.CreateButton(loc["Btn_Cancel"], () => _window.Close()));
        footer.Append(GtkBuilders.CreateButton(loc["Btn_Save"], SaveAndClose, cssClass: "dwr-primary-btn"));
        root.Append(footer);

        _window.SetChild(root);

        // Jump to requested tab or remembered last tab
        var startIdx = 0;
        if (!string.IsNullOrWhiteSpace(initialTabId))
        {
            var match = SettingsTabRegistry.AllTabs.ToList()
                .FindIndex(t => t.Id.Equals(initialTabId, StringComparison.OrdinalIgnoreCase));
            if (match >= 0) startIdx = match;
        }
        else if (_draft.RememberLastSettingsTab)
        {
            startIdx = Math.Clamp(_draft.LastSettingsTabIndex, 0, SettingsTabRegistry.ExpectedTabCount - 1);
        }
        _notebook.SetCurrentPage(startIdx);
    }

    public void Present() => _window.Present();

    private void SaveAndClose()
    {
        _draft.EnsureValidDefaults();
        _services.Settings.Save(_draft);
        _services.Localization.SetLanguage(_draft.LanguageCode);
        _services.Shortcuts.LoadFromMap(_draft.Shortcuts);
        GtkAccessibility.ApplyThemeCss(_draft);
        _onSettingsApplied();
        _services.Accessibility.Announce(_services.Localization["Status_SettingsSaved"], assertive: true);
        _window.Close();
    }

    private void BuildAll30Tabs()
    {
        var tabs1To15 = new SettingsTabs1To15(_window, _services, _draft, _liveStatusLabel, SaveAndClose);
        var tabs16To30 = new SettingsTabs16To30(_window, _services, _draft, _liveStatusLabel, SaveAndClose);

        foreach (var def in SettingsTabRegistry.AllTabs)
        {
            Gtk.Widget content = def.Index <= 15
                ? tabs1To15.BuildTab(def.Index)
                : tabs16To30.BuildTab(def.Index);

            var localizedTitle = SettingsTabRegistry.GetLocalizedTitle(def, _services.Localization);
            var tabLabel = Gtk.Label.New($"{def.Index}. {localizedTitle}");
            GtkAccessibility.SetAccessibleName(tabLabel, $"{def.Index}/30 {localizedTitle}");

            var scrolled = GtkBuilders.WrapInScroll(content);
            GtkAccessibility.SetAccessibleName(scrolled, $"{def.Index}/30 {localizedTitle}");
            _notebook.AppendPage(scrolled, tabLabel);
        }
    }
}
