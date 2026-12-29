// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using DareWorldRadio.Models;

namespace DareWorldRadio.Services;

public sealed record LanguageOption(string Code, string NativeName, bool IsRightToLeft = false)
{
    public override string ToString() => NativeName;
}

public sealed class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; private set; } = null!;

    /// <summary>
    /// Complete unified set of all 27 languages from Dare World Radio Windows & Android 4.6.5.
    /// Default language is English ("en").
    /// </summary>
    public static readonly IReadOnlyList<LanguageOption> SupportedLanguages =
    [
        new("en", "English"),
        new("sr-Latn", "Srpski (latinica)"),
        new("sr-Cyrl", "Српски (ћирилица)"),
        new("de", "Deutsch"),
        new("fr", "Français"),
        new("es", "Español"),
        new("it", "Italiano"),
        new("ru", "Русский"),
        new("hr", "Hrvatski"),
        new("bs", "Bosanski"),
        new("sl", "Slovenščina"),
        new("mk", "Македонски"),
        new("sv", "Svenska"),
        new("nl", "Nederlands"),
        new("cs", "Čeština"),
        new("hu", "Magyar"),
        new("uk", "Українська"),
        new("zh-CN", "中文"),
        new("ar", "العربية", IsRightToLeft: true),
        new("ja", "日本語"),
        new("pt", "Português"),
        new("pl", "Polski"),
        new("tr", "Türkçe"),
        new("bg", "Български"),
        new("ro", "Română"),
        new("el", "Ελληνικά"),
        new("sq", "Shqip")
    ];

    private readonly string _localizationDir;
    private readonly LogService _log;
    private Dictionary<string, string> _englishFallbackStrings = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _secondaryFallbackStrings = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _currentStrings = new(StringComparer.OrdinalIgnoreCase);

    public string CurrentLanguageCode { get; private set; } = "en";
    public bool IsRightToLeft => IsRightToLeftLanguage(CurrentLanguageCode);
    public string CurrentFontFamilyName => GetPreferredFontFamilyName(CurrentLanguageCode);

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    public LocalizationService(AppPaths paths, LogService log, string? localizationDirectoryOverride = null)
    {
        _localizationDir = !string.IsNullOrWhiteSpace(localizationDirectoryOverride)
            ? localizationDirectoryOverride
            : paths.LocalizationDirectory;
        _log = log;
        Instance = this;
        _englishFallbackStrings = LoadFile("en");
        _secondaryFallbackStrings = LoadFile("sr-Latn");
        _currentStrings = _englishFallbackStrings.Count > 0
            ? new Dictionary<string, string>(_englishFallbackStrings, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(_secondaryFallbackStrings, StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsRightToLeftLanguage(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return false;
        var norm = languageCode.Trim().ToLowerInvariant();
        return norm == "ar" || norm.StartsWith("ar-", StringComparison.Ordinal);
    }

    public static string GetPreferredFontFamilyName(string? languageCode)
    {
        var norm = (languageCode ?? "en").Trim().ToLowerInvariant();
        if (norm.StartsWith("zh", StringComparison.Ordinal))
            return "Noto Sans CJK SC, WenQuanYi Micro Hei, Sans";
        if (norm.StartsWith("ja", StringComparison.Ordinal))
            return "Noto Sans CJK JP, IPAGothic, Sans";
        if (norm.StartsWith("ar", StringComparison.Ordinal))
            return "Noto Sans Arabic, DejaVu Sans, Sans";
        return "Cantarell, Noto Sans, Ubuntu, DejaVu Sans, Sans";
    }

    public static string DetectSystemLanguageCode(CultureInfo? uiCulture = null)
    {
        var culture = uiCulture;
        if (culture is null)
        {
            var linuxLang = Environment.GetEnvironmentVariable("LC_ALL")
                            ?? Environment.GetEnvironmentVariable("LC_MESSAGES")
                            ?? Environment.GetEnvironmentVariable("LANG");
            if (!string.IsNullOrWhiteSpace(linuxLang))
            {
                var cleaned = linuxLang.Split('.')[0].Split('@')[0].Replace('_', '-');
                try
                {
                    culture = CultureInfo.GetCultureInfo(cleaned);
                }
                catch
                {
                    culture = CultureInfo.CurrentUICulture;
                }
            }
            else
            {
                culture = CultureInfo.CurrentUICulture;
            }
        }

        if (culture is null) return "en";

        var name = culture.Name.Trim().ToLowerInvariant();
        var twoLetter = culture.TwoLetterISOLanguageName.Trim().ToLowerInvariant();

        if (twoLetter == "sr" || name.StartsWith("sr-", StringComparison.Ordinal))
        {
            if (name.Contains("cyrl", StringComparison.Ordinal))
                return "sr-Cyrl";
            return "sr-Latn";
        }

        if (twoLetter == "zh" || name.StartsWith("zh-", StringComparison.Ordinal))
            return "zh-CN";

        return twoLetter switch
        {
            "en" => "en",
            "de" => "de",
            "fr" => "fr",
            "es" => "es",
            "it" => "it",
            "ru" => "ru",
            "hr" => "hr",
            "bs" => "bs",
            "sl" => "sl",
            "mk" => "mk",
            "sv" => "sv",
            "nl" => "nl",
            "cs" => "cs",
            "hu" => "hu",
            "uk" => "uk",
            "ar" => "ar",
            "ja" => "ja",
            "pt" => "pt",
            "pl" => "pl",
            "tr" => "tr",
            "bg" => "bg",
            "ro" => "ro",
            "el" => "el",
            "sq" => "sq",
            _ => "en"
        };
    }

    public static string NormalizeLanguageCode(string? languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) return "en";
        var trimmed = languageCode.Trim();
        var exact = SupportedLanguages.FirstOrDefault(l => l.Code.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact.Code;

        try
        {
            return DetectSystemLanguageCode(CultureInfo.GetCultureInfo(trimmed));
        }
        catch
        {
            return "en";
        }
    }

    public string this[string key]
    {
        get
        {
            if (_currentStrings.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val))
                return val;
            if (_englishFallbackStrings.TryGetValue(key, out var enFb) && !string.IsNullOrWhiteSpace(enFb))
                return enFb;
            if (_secondaryFallbackStrings.TryGetValue(key, out var secFb) && !string.IsNullOrWhiteSpace(secFb))
                return secFb;
            return key;
        }
    }

    public string Format(string key, params object[] args)
    {
        var template = this[key];
        try
        {
            return string.Format(template, args);
        }
        catch
        {
            return template;
        }
    }

    public bool HasKey(string key) =>
        _currentStrings.ContainsKey(key) || _englishFallbackStrings.ContainsKey(key);

    public IReadOnlyDictionary<string, string> GetAllEnglishKeys() => _englishFallbackStrings;

    public void SetLanguage(string languageCode)
    {
        var normalized = NormalizeLanguageCode(languageCode);

        var loaded = LoadFile(normalized);
        if (loaded.Count == 0 && !normalized.Equals("en", StringComparison.OrdinalIgnoreCase))
        {
            loaded = new Dictionary<string, string>(_englishFallbackStrings, StringComparer.OrdinalIgnoreCase);
        }

        CurrentLanguageCode = normalized;
        _currentStrings = loaded;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguageCode)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsRightToLeft)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentFontFamilyName)));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private Dictionary<string, string> LoadFile(string code)
    {
        try
        {
            var path = Path.Combine(_localizationDir, $"{code}.json");
            if (!File.Exists(path))
            {
                _log.Warn($"Localization file not found: {path}");
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            var json = File.ReadAllText(path);
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return dict is not null
                ? new Dictionary<string, string>(dict, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _log.Error($"Failed to load localization '{code}'.", ex);
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}

[Flags]
public enum ShortcutModifiers
{
    None = 0,
    Control = 1,
    Shift = 2,
    Alt = 4,
    Super = 8
}

public sealed record ShortcutBinding(string ActionName, string Gesture, ShortcutModifiers Modifiers, string KeyName);

/// <summary>
/// Cross-platform keyboard shortcut parser, conflict detector, and Orca screen reader safety guard.
/// Avoids Orca desktop/laptop modifier keys (Insert+*, CapsLock+*, KP_Insert+*) so blind and
/// low-vision users never lose Orca commands.
/// </summary>
public sealed class ShortcutService
{
    private readonly Dictionary<string, ShortcutBinding> _bindings = new(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> OrcaReservedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "Insert", "KP_Insert", "CapsLock", "Caps_Lock"
    };

    private static readonly HashSet<string> AllowedFunctionKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12"
    };

    private static readonly HashSet<string> ValidKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "A","B","C","D","E","F","G","H","I","J","K","L","M","N","O","P","Q","R","S","T","U","V","W","X","Y","Z",
        "0","1","2","3","4","5","6","7","8","9",
        "F1","F2","F3","F4","F5","F6","F7","F8","F9","F10","F11","F12",
        "Up","Down","Left","Right","Home","End","PageUp","PageDown","Space","Return","Enter","Escape","Tab","Delete","BackSpace",
        "Plus","Minus","Equal","Comma","Period","Slash","MediaPlayPause","MediaStop","MediaNext","MediaPrev"
    };

    public IReadOnlyDictionary<string, ShortcutBinding> Bindings => _bindings;

    public void LoadFromMap(Dictionary<string, string> map)
    {
        _bindings.Clear();
        foreach (var (action, gesture) in map)
        {
            if (TryParseGesture(gesture, out var mods, out var key))
            {
                _bindings[action] = new ShortcutBinding(action, FormatGesture(mods, key), mods, key);
            }
        }
    }

    public string? FindAction(ShortcutModifiers modifiers, string keyName)
    {
        var normKey = NormalizeKeyName(keyName);
        foreach (var binding in _bindings.Values)
        {
            if (binding.Modifiers == modifiers &&
                binding.KeyName.Equals(normKey, StringComparison.OrdinalIgnoreCase))
            {
                return binding.ActionName;
            }
        }
        return null;
    }

    public static bool ConflictsWithOrca(string? gesture)
    {
        if (string.IsNullOrWhiteSpace(gesture)) return false;
        var tokens = gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var t in tokens)
        {
            if (OrcaReservedKeys.Contains(t))
                return true;
        }
        // Alt+Super+S is the standard GNOME toggle for Orca screen reader
        if (TryParseGesture(gesture, out var mods, out var key) &&
            mods == (ShortcutModifiers.Alt | ShortcutModifiers.Super) &&
            key.Equals("S", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        return false;
    }

    public static List<(string ActionA, string ActionB, string Gesture)> FindConflicts(Dictionary<string, string> map)
    {
        var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new List<(string, string, string)>();
        foreach (var (action, raw) in map)
        {
            if (!TryParseGesture(raw, out var mods, out var key)) continue;
            var canonical = FormatGesture(mods, key);
            if (seen.TryGetValue(canonical, out var existing))
            {
                conflicts.Add((existing, action, canonical));
            }
            else
            {
                seen[canonical] = action;
            }
        }
        return conflicts;
    }

    public static bool TryParseGesture(string? gesture, out ShortcutModifiers modifiers, out string keyName)
    {
        modifiers = ShortcutModifiers.None;
        keyName = string.Empty;

        if (string.IsNullOrWhiteSpace(gesture)) return false;

        var parts = gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return false;

        foreach (var part in parts)
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ShortcutModifiers.Control;
            }
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ShortcutModifiers.Shift;
            }
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ShortcutModifiers.Alt;
            }
            else if (part.Equals("Super", StringComparison.OrdinalIgnoreCase) ||
                     part.Equals("Meta", StringComparison.OrdinalIgnoreCase))
            {
                modifiers |= ShortcutModifiers.Super;
            }
            else
            {
                var normalized = NormalizeKeyName(part);
                if (!ValidKeys.Contains(normalized))
                    return false;
                keyName = normalized;
            }
        }

        if (string.IsNullOrWhiteSpace(keyName)) return false;
        if (modifiers == ShortcutModifiers.None && !AllowedFunctionKeys.Contains(keyName))
            return false;

        return true;
    }

    public static string NormalizeKeyName(string raw)
    {
        var trimmed = (raw ?? string.Empty).Trim();
        if (trimmed.Length == 1)
            return trimmed.ToUpperInvariant();

        return trimmed.ToLowerInvariant() switch
        {
            "up" or "uparrow" => "Up",
            "down" or "downarrow" => "Down",
            "left" or "leftarrow" => "Left",
            "right" or "rightarrow" => "Right",
            "return" or "enter" => "Return",
            "esc" or "escape" => "Escape",
            "space" => "Space",
            "tab" => "Tab",
            "del" or "delete" => "Delete",
            "backspace" => "BackSpace",
            "pgup" or "pageup" or "prior" => "PageUp",
            "pgdn" or "pagedown" or "next" => "PageDown",
            "home" => "Home",
            "end" => "End",
            "f1" => "F1",
            "f2" => "F2",
            "f3" => "F3",
            "f4" => "F4",
            "f5" => "F5",
            "f6" => "F6",
            "f7" => "F7",
            "f8" => "F8",
            "f9" => "F9",
            "f10" => "F10",
            "f11" => "F11",
            "f12" => "F12",
            _ => trimmed
        };
    }

    public static string FormatGesture(ShortcutModifiers modifiers, string keyName)
    {
        var parts = new List<string>(4);
        if (modifiers.HasFlag(ShortcutModifiers.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ShortcutModifiers.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ShortcutModifiers.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(ShortcutModifiers.Super)) parts.Add("Super");
        parts.Add(NormalizeKeyName(keyName));
        return string.Join('+', parts);
    }

    /// <summary>
    /// Converts a canonical Dare World Radio shortcut ("Ctrl+Shift+R", "F2") into GTK accelerator format ("&lt;Control&gt;&lt;Shift&gt;r", "F2").
    /// </summary>
    public static string ToGtkAccelerator(string gesture)
    {
        if (!TryParseGesture(gesture, out var mods, out var key))
            return string.Empty;

        var prefix = string.Empty;
        if (mods.HasFlag(ShortcutModifiers.Control)) prefix += "<Control>";
        if (mods.HasFlag(ShortcutModifiers.Alt)) prefix += "<Alt>";
        if (mods.HasFlag(ShortcutModifiers.Shift)) prefix += "<Shift>";
        if (mods.HasFlag(ShortcutModifiers.Super)) prefix += "<Super>";

        var gtkKey = key.Length == 1 ? key.ToLowerInvariant() : key;
        return prefix + gtkKey;
    }
}
