// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using DareWorldRadio.Services;

namespace DareWorldRadio.Linux.UI;

/// <summary>
/// Reusable factory helpers that construct Orca/AT-SPI2-accessible GTK 4 widgets with
/// consistent spacing, accessible labels, tooltips, and keyboard focusability.
/// </summary>
public static class GtkBuilders
{
    public static Gtk.Box CreateVBox(int spacing = 8, int margin = 0)
    {
        var box = Gtk.Box.New(Gtk.Orientation.Vertical, spacing);
        if (margin > 0)
        {
            box.SetMarginTop(margin);
            box.SetMarginBottom(margin);
            box.SetMarginStart(margin);
            box.SetMarginEnd(margin);
        }
        return box;
    }

    public static Gtk.Box CreateHBox(int spacing = 8, int margin = 0)
    {
        var box = Gtk.Box.New(Gtk.Orientation.Horizontal, spacing);
        if (margin > 0)
        {
            box.SetMarginTop(margin);
            box.SetMarginBottom(margin);
            box.SetMarginStart(margin);
            box.SetMarginEnd(margin);
        }
        return box;
    }

    public static Gtk.Label CreateHeading(string text)
    {
        var label = Gtk.Label.New(text);
        label.SetXalign(0);
        label.SetWrap(true);
        label.AddCssClass("dwr-accent");
        GtkAccessibility.SetAccessibleName(label, text);
        return label;
    }

    public static Gtk.Label CreateLabel(string text, bool wrap = true, bool muted = false)
    {
        var label = Gtk.Label.New(text);
        label.SetXalign(0);
        label.SetWrap(wrap);
        if (muted) label.AddCssClass("dwr-muted");
        GtkAccessibility.SetAccessibleName(label, text);
        return label;
    }

    public static Gtk.Button CreateButton(string label, Action onClick, string? accessibleDesc = null, string? cssClass = null)
    {
        var btn = Gtk.Button.NewWithLabel(label);
        btn.SetFocusable(true);
        GtkAccessibility.SetNameAndTooltip(btn, label, accessibleDesc);
        if (!string.IsNullOrWhiteSpace(cssClass))
            btn.AddCssClass(cssClass);
        btn.OnClicked += (_, _) => onClick();
        return btn;
    }

    public static Gtk.CheckButton CreateCheck(string label, bool initialValue, Action<bool> onChanged, string? description = null)
    {
        var cb = Gtk.CheckButton.NewWithLabel(label);
        cb.SetActive(initialValue);
        cb.SetFocusable(true);
        GtkAccessibility.SetNameAndTooltip(cb, label, description);
        cb.OnToggled += (_, _) => onChanged(cb.GetActive());
        return cb;
    }

    public static Gtk.Box CreateSliderRow(
        string labelText,
        double min,
        double max,
        double step,
        double initialValue,
        string unitSuffix,
        Action<double> onChanged)
    {
        var row = CreateHBox(10);
        var lbl = CreateLabel(labelText, wrap: false);
        lbl.SetSizeRequest(220, -1);

        var scale = Gtk.Scale.NewWithRange(Gtk.Orientation.Horizontal, min, max, step);
        scale.SetValue(Math.Clamp(initialValue, min, max));
        scale.SetDrawValue(false);
        scale.SetHexpand(true);
        scale.SetFocusable(true);
        GtkAccessibility.SetAccessibleName(scale, labelText);

        var valLabel = CreateLabel($"{Math.Round(initialValue)}{unitSuffix}", wrap: false);
        valLabel.SetSizeRequest(72, -1);

        scale.OnValueChanged += (_, _) =>
        {
            var v = scale.GetValue();
            valLabel.SetText($"{Math.Round(v)}{unitSuffix}");
            onChanged(v);
        };

        row.Append(lbl);
        row.Append(scale);
        row.Append(valLabel);
        return row;
    }

    public static Gtk.Box CreateDropDownRow(
        string labelText,
        string[] options,
        int selectedIndex,
        Action<int> onChanged)
    {
        var row = CreateHBox(10);
        var lbl = CreateLabel(labelText, wrap: false);
        lbl.SetSizeRequest(220, -1);

        var dd = Gtk.DropDown.NewFromStrings(options);
        if (options.Length > 0)
            dd.SetSelected((uint)Math.Clamp(selectedIndex, 0, options.Length - 1));
        dd.SetHexpand(true);
        dd.SetFocusable(true);
        GtkAccessibility.SetAccessibleName(dd, labelText);
        dd.OnNotify += (_, args) =>
        {
            if (args.Pspec.GetName() == "selected")
            {
                var idx = (int)dd.GetSelected();
                if (idx >= 0 && idx < options.Length)
                    onChanged(idx);
            }
        };

        row.Append(lbl);
        row.Append(dd);
        return row;
    }

    public static Gtk.Box CreateEntryRow(
        string labelText,
        string initialValue,
        Action<string> onChanged,
        string? placeholder = null)
    {
        var row = CreateHBox(10);
        var lbl = CreateLabel(labelText, wrap: false);
        lbl.SetSizeRequest(220, -1);

        var entry = Gtk.Entry.New();
        entry.SetText(initialValue ?? string.Empty);
        if (!string.IsNullOrWhiteSpace(placeholder))
            entry.SetPlaceholderText(placeholder);
        entry.SetHexpand(true);
        entry.SetFocusable(true);
        GtkAccessibility.SetAccessibleName(entry, labelText);
        entry.OnChanged += (_, _) => onChanged(entry.GetText());

        row.Append(lbl);
        row.Append(entry);
        return row;
    }

    public static Gtk.Box CreateCardSection(string title)
    {
        var card = CreateVBox(6, 0);
        card.AddCssClass("dwr-card");
        card.Append(CreateHeading(title));
        return card;
    }

    public static Gtk.ScrolledWindow WrapInScroll(Gtk.Widget child)
    {
        var sc = Gtk.ScrolledWindow.New();
        sc.SetVexpand(true);
        sc.SetHexpand(true);
        sc.SetPolicy(Gtk.PolicyType.Automatic, Gtk.PolicyType.Automatic);
        sc.SetChild(child);
        return sc;
    }

    public static bool CopyToClipboard(Gtk.Widget widget, string text)
    {
        try
        {
            var clipboard = widget.GetClipboard();
            clipboard.SetText(text ?? string.Empty);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void RunOnMainThread(Action action)
    {
        GLib.Functions.IdleAdd(0, () =>
        {
            try { action(); } catch { }
            return false;
        });
    }
}
