// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Runtime.InteropServices;
using System.Text;
using DareWorldRadio.Models;

namespace DareWorldRadio.Linux.UI;

/// <summary>
/// Native GTK 4 AT-SPI2 / Orca screen reader accessibility utilities and CSS theme manager.
/// - Attaches W3C ARIA / GtkAccessible properties (Label, Description) directly to GTK 4 widgets
///   so Orca reads every control accurately over AT-SPI2 D-Bus.
/// - Invokes native gtk_accessible_announce (GTK 4.14+) dynamically via NativeLibrary when present,
///   with graceful fallback on GTK 4.6–4.12 so older distros (Ubuntu 22.04 / Debian 12) never crash.
/// </summary>
public static class GtkAccessibility
{
    private delegate void GtkAccessibleAnnounceDelegate(IntPtr accessible, IntPtr messageUtf8, int priority);

    private static bool _announceResolved;
    private static GtkAccessibleAnnounceDelegate? _gtkAccessibleAnnounce;
    private static Gtk.CssProvider? _activeCssProvider;

    public static void SetAccessibleName(Gtk.Widget widget, string? name)
    {
        if (widget is null || string.IsNullOrWhiteSpace(name)) return;
        var clean = name.Trim();
        try
        {
            widget.SetName(clean);
            UpdateGtkAccessibleStringProperty(widget, (int)Gtk.AccessibleProperty.Label, clean);
        }
        catch
        {
            // Ignore in headless/non-GTK test environments
        }
    }

    public static void SetAccessibleDescription(Gtk.Widget widget, string? description)
    {
        if (widget is null || string.IsNullOrWhiteSpace(description)) return;
        var clean = description.Trim();
        try
        {
            UpdateGtkAccessibleStringProperty(widget, (int)Gtk.AccessibleProperty.Description, clean);
        }
        catch
        {
            // Ignore in headless/non-GTK test environments
        }
    }

    private delegate void GtkAccessibleUpdatePropertyValueDelegate(IntPtr accessible, int nProperties, ref int properties, IntPtr values);

    private static void UpdateGtkAccessibleStringProperty(Gtk.Widget widget, int gtkAccessibleProperty, string text)
    {
        if (!OperatingSystem.IsLinux()) return;
        try
        {
            var handle = ExtractWidgetHandle(widget);
            if (handle == IntPtr.Zero) return;
            if (NativeLibrary.TryLoad("libgtk-4.so.1", out var lib) || NativeLibrary.TryLoad("libgtk-4.so", out lib))
            {
                if (NativeLibrary.TryGetExport(lib, "gtk_accessible_update_property", out var sym))
                {
                    var fn = Marshal.GetDelegateForFunctionPointer<GtkAccessibleUpdateSinglePropDelegate>(sym);
                    var utf8 = Encoding.UTF8.GetBytes(text + "\0");
                    var mem = Marshal.AllocHGlobal(utf8.Length);
                    try
                    {
                        Marshal.Copy(utf8, 0, mem, utf8.Length);
                        fn(handle, gtkAccessibleProperty, mem, -1);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(mem);
                    }
                }
            }
        }
        catch
        {
            // Safe fallback
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GtkAccessibleUpdateSinglePropDelegate(IntPtr accessible, int property, IntPtr valueUtf8, int sentinel);

    private static IntPtr ExtractWidgetHandle(Gtk.Widget widget)
    {
        var handleProp = widget.GetType().GetProperty("Handle",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var handleObj = handleProp?.GetValue(widget);
        if (handleObj is SafeHandle sh && !sh.IsInvalid)
            return sh.DangerousGetHandle();
        if (handleObj is IntPtr ptr)
            return ptr;
        return IntPtr.Zero;
    }

    public static void SetNameAndTooltip(Gtk.Widget widget, string name, string? tooltip = null, bool showTooltip = true)
    {
        SetAccessibleName(widget, name);
        if (!string.IsNullOrWhiteSpace(tooltip))
        {
            SetAccessibleDescription(widget, tooltip);
            if (showTooltip)
                widget.SetTooltipText(tooltip);
        }
    }

    /// <summary>
    /// Announces a live message directly to Orca via GTK 4.14+ gtk_accessible_announce over AT-SPI2,
    /// and updates an optional visible/accessible status label as a universal fallback.
    /// </summary>
    public static void AnnounceToOrca(Gtk.Widget? targetWidget, Gtk.Label? fallbackLiveLabel, string message, bool assertive)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        var clean = message.Trim();

        if (fallbackLiveLabel is not null)
        {
            try
            {
                fallbackLiveLabel.SetText(clean);
                SetAccessibleName(fallbackLiveLabel, clean);
            }
            catch { }
        }

        if (targetWidget is null || !OperatingSystem.IsLinux()) return;

        try
        {
            EnsureAnnounceDelegateResolved();
            if (_gtkAccessibleAnnounce is not null)
            {
                // GTK_ACCESSIBLE_ANNOUNCEMENT_PRIORITY_MEDIUM = 1, HIGH = 2
                var priority = assertive ? 2 : 1;
                var utf8Bytes = Encoding.UTF8.GetBytes(clean + "\0");
                var mem = Marshal.AllocHGlobal(utf8Bytes.Length);
                try
                {
                    Marshal.Copy(utf8Bytes, 0, mem, utf8Bytes.Length);
                    var handleProp = targetWidget.GetType().GetProperty("Handle",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var handleObj = handleProp?.GetValue(targetWidget);
                    if (handleObj is SafeHandle sh && !sh.IsInvalid)
                    {
                        _gtkAccessibleAnnounce(sh.DangerousGetHandle(), mem, priority);
                    }
                    else if (handleObj is IntPtr ptr && ptr != IntPtr.Zero)
                    {
                        _gtkAccessibleAnnounce(ptr, mem, priority);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(mem);
                }
            }
        }
        catch
        {
            // Fallback label already updated cleanly
        }
    }

    private static void EnsureAnnounceDelegateResolved()
    {
        if (_announceResolved) return;
        _announceResolved = true;

        try
        {
            if (NativeLibrary.TryLoad("libgtk-4.so.1", out var lib) ||
                NativeLibrary.TryLoad("libgtk-4.so", out lib))
            {
                if (NativeLibrary.TryGetExport(lib, "gtk_accessible_announce", out var sym))
                {
                    _gtkAccessibleAnnounce = Marshal.GetDelegateForFunctionPointer<GtkAccessibleAnnounceDelegate>(sym);
                }
            }
        }
        catch
        {
            _gtkAccessibleAnnounce = null;
        }
    }

    public static void ApplyThemeCss(AppSettings settings)
    {
        if (!OperatingSystem.IsLinux()) return;
        try
        {
            var display = Gdk.Display.GetDefault();
            if (display is null) return;

            var css = BuildThemeCss(settings);
            if (_activeCssProvider is not null)
            {
                Gtk.StyleContext.RemoveProviderForDisplay(display, _activeCssProvider);
            }

            _activeCssProvider = Gtk.CssProvider.New();
            _activeCssProvider.LoadFromString(css);
            Gtk.StyleContext.AddProviderForDisplay(
                display,
                _activeCssProvider,
                Gtk.Constants.STYLE_PROVIDER_PRIORITY_APPLICATION);
        }
        catch
        {
            // Safe no-op in headless/non-display environments
        }
    }

    public static string BuildThemeCss(AppSettings settings)
    {
        var fontSize = Math.Clamp((int)Math.Round(settings.FontSize), 10, 26);
        var radius = settings.UseRoundedCardCorners ? 8 : 2;
        var focusWidth = settings.EnhancedFocusIndicator || settings.HighContrastMode ? 3 : 2;
        var rowPad = settings.StationListRowDensity switch
        {
            "Compact" => 4,
            "Comfortable" => 10,
            _ => 7
        };

        var (bg, card, sidebar, fg, muted, accent, border, danger) = settings.HighContrastMode
            ? ("#000000", "#0A0A0A", "#000000", "#FFFFFF", "#FFFF00", "#00FFFF", "#FFFFFF", "#FF4444")
            : settings.Theme switch
            {
                AppTheme.Light => ("#F5F7FA", "#FFFFFF", "#E9EEF5", "#111827", "#4B5563", "#1D4ED8", "#CBD5E1", "#DC2626"),
                AppTheme.Blue => ("#0B162C", "#13223F", "#0E1B33", "#F1F5F9", "#94A3B8", "#38BDF8", "#233A63", "#EF4444"),
                AppTheme.Green => ("#0A1F18", "#112D23", "#0D241C", "#ECFDF5", "#A7F3D0", "#10B981", "#1F4B3B", "#EF4444"),
                _ => ("#12161F", "#1B2130", "#151A25", "#F3F4F6", "#9CA3AF", "#3B82F6", "#2D3648", "#EF4444")
            };

        return $$"""
            window, .background {
                background-color: {{bg}};
                color: {{fg}};
                font-size: {{fontSize}}px;
            }
            .dwr-sidebar {
                background-color: {{sidebar}};
                border-right: 1px solid {{border}};
                padding: 8px;
            }
            .dwr-card {
                background-color: {{card}};
                border: 1px solid {{border}};
                border-radius: {{radius}}px;
                padding: 12px;
            }
            .dwr-player-bar {
                background-color: {{sidebar}};
                border-top: 1px solid {{border}};
                padding: 10px 14px;
            }
            .dwr-muted {
                color: {{muted}};
            }
            .dwr-accent {
                color: {{accent}};
                font-weight: bold;
            }
            .dwr-primary-btn {
                background-color: {{accent}};
                color: #FFFFFF;
                border-radius: {{radius}}px;
                font-weight: bold;
                padding: 6px 14px;
            }
            .dwr-danger-btn {
                background-color: {{danger}};
                color: #FFFFFF;
                border-radius: {{radius}}px;
                font-weight: bold;
                padding: 6px 14px;
            }
            .dwr-playing-row {
                border-left: 4px solid {{accent}};
                font-weight: bold;
            }
            listbox row {
                padding: {{rowPad}}px 10px;
                border-radius: {{radius}}px;
            }
            *:focus {
                outline: {{focusWidth}}px solid {{accent}};
                outline-offset: 2px;
            }
            """;
    }
}
