// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

namespace DareWorldRadio.Services;

public sealed record SettingsTabDefinition(
    int Index,
    string Id,
    string LocalizationKey,
    string FallbackEnglishTitle);

/// <summary>
/// Canonical, immutable 1..30 registry of all Settings tabs matching Dare World Radio 4.6.5
/// Windows and Android in exact order, name key, and coverage.
/// </summary>
public static class SettingsTabRegistry
{
    public const int ExpectedTabCount = 30;

    public static readonly IReadOnlyList<SettingsTabDefinition> AllTabs =
    [
        new(1,  "TabGeneral",               "Settings_Cat_General",              "General"),
        new(2,  "TabPlayback",              "Settings_Cat_Playback",             "Playback"),
        new(3,  "TabDatabase",              "Settings_Cat_Database",             "Radio Database"),
        new(4,  "TabAppearance",            "Settings_Cat_Appearance",           "Appearance"),
        new(5,  "TabAccessibility",         "Settings_Cat_Accessibility",        "Accessibility"),
        new(6,  "TabPrivacy",               "Settings_Cat_Privacy",              "Privacy"),
        new(7,  "TabRecording",             "Settings_Cat_Recording",            "Recording"),
        new(8,  "TabUpdates",               "Settings_Cat_Updates",              "Updates"),
        new(9,  "TabHelp",                  "Settings_Cat_Help",                 "Help"),
        new(10, "TabShortcuts",             "Settings_Cat_Shortcuts",            "Keyboard Shortcuts"),
        new(11, "TabSubmitStations",        "Settings_Cat_SubmitStations",       "Submit stations"),
        new(12, "TabAdminSubmissions",      "Settings_Cat_AdminSubmissions",     "Station proposals"),
        new(13, "TabWhatsNew",              "Nav_WhatsNew",                      "What's New & Changed"),
        new(14, "TabDownloadStats",         "Settings_Cat_DownloadStats",        "Download and Update Statistics"),
        new(15, "TabEqualizer",             "Settings_Cat_Equalizer",            "Equalizer"),
        new(16, "TabImportExport",          "Settings_Cat_ImportExport",         "Import & Export"),
        new(17, "TabMenuLayout",            "Settings_Cat_MenuLayout",           "Menu Layout & Style"),
        new(18, "TabAlarmTimer",            "Settings_Cat_AlarmTimer",           "Alarm & Timer"),
        new(19, "TabNotifications",         "Settings_Cat_Notifications",        "Notifications"),
        new(20, "TabCommunityAbout",        "Settings_Cat_CommunityAbout",       "Community & About"),
        new(21, "TabFavoritesCollections",  "Settings_Cat_FavoritesCollections", "Favorites & Collections"),
        new(22, "TabAudioDevicesSound",     "Settings_Cat_AudioDevices",         "Audio Devices & Sound"),
        new(23, "TabPersonalization",       "Settings_Cat_Personalization",      "Personalization"),
        new(24, "TabNetworkQuality",        "Settings_Cat_NetworkQuality",       "Network & Connection Quality"),
        new(25, "TabAudioOutputRouting",    "Settings_Cat_AudioOutputRouting",   "Audio Output & Volume Control"),
        new(26, "TabBackgroundPower",       "Settings_Cat_BackgroundPower",      "Background Operation & Power"),
        new(27, "TabStorageCache",          "Settings_Cat_StorageCache",         "Storage, Cache & Space"),
        new(28, "TabDataTransfer",          "Settings_Cat_DataTransfer",         "Cross-Device Data Transfer"),
        new(29, "TabPrivacyPermissions",    "Settings_Cat_PrivacyPermissions",   "Privacy & Permissions"),
        new(30, "TabDiagnosticsReporting",  "Settings_Cat_DiagnosticsReporting", "Diagnostics & Reporting")
    ];

    public static string GetLocalizedTitle(SettingsTabDefinition tab, LocalizationService loc)
    {
        var value = loc[tab.LocalizationKey];
        return string.IsNullOrWhiteSpace(value) || value == tab.LocalizationKey
            ? tab.FallbackEnglishTitle
            : value;
    }
}
