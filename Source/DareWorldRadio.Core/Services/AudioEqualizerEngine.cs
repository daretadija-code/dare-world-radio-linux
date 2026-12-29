// Dare World Radio Linux — Original software by Darko Tadić – Dare
// Copyright (C) 2026 Darko Tadić – Dare
// SPDX-License-Identifier: GPL-3.0-only
// Do not remove this copyright notice. See LICENSE, COPYRIGHT, and NOTICE.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using DareWorldRadio.Models;
using LibVLCSharp.Shared;

namespace DareWorldRadio.Services;

/// <summary>
/// Manages real-time audio processing for Dare World Radio Linux via LibVLC:
/// - True 10-band LibVLC ISO Equalizer mapped accurately from UI octave bands (31 Hz..16 kHz)
///   onto LibVLC ISO center frequencies (60 Hz..16 kHz) using log-frequency interpolation.
/// - Preamp, Bass/Mid/Treble tone controls, Bass Boost, Loudness, Volume Normalization (normvol),
///   Virtual Surround (stereo_widen), and true Mono/Stereo downmix (remap).
/// - Per-app Left/Right stereo balance on Linux via PulseAudio/PipeWire (pactl sink-input).
/// </summary>
public sealed class AudioEqualizerEngine : IDisposable
{
    public static readonly float[] LibVlcIsoBandFrequenciesHz =
    [
        60f, 170f, 310f, 600f, 1000f, 3000f, 6000f, 12000f, 14000f, 16000f
    ];

    private readonly LogService _log;
    private readonly object _eqLock = new();
    private Equalizer? _vlcEqualizer;
    private EqualizerSettings _current = new();
    private bool _hasAppliedEqualizer;
    private string _lastAppliedEqSignature = string.Empty;
    private AudioOutputChannel _lastAppliedChannel = AudioOutputChannel.Stereo;
    private int _lastAppliedBalance;
    private bool _disposed;

    public AudioEqualizerEngine(LogService log)
    {
        _log = log;
    }

    public EqualizerSettings CurrentSettings
    {
        get { lock (_eqLock) { return _current.Clone(); } }
    }

    public static bool RequiresPostPlayApply(EqualizerSettings? settings)
    {
        if (settings is null) return false;
        return settings.Enabled || settings.Balance != 0;
    }

    public void NotifyNewMediaStarting()
    {
        lock (_eqLock)
        {
            _hasAppliedEqualizer = false;
            _lastAppliedEqSignature = string.Empty;
            _lastAppliedChannel = AudioOutputChannel.Stereo;
        }
    }

    public void ResetAppliedState()
    {
        lock (_eqLock)
        {
            _hasAppliedEqualizer = false;
            _lastAppliedEqSignature = string.Empty;
            _lastAppliedChannel = AudioOutputChannel.Stereo;
            _lastAppliedBalance = 0;
        }
    }

    public static float[] MapUiBandsToLibVlcIsoBands(float[] uiBands)
    {
        var result = new float[LibVlcIsoBandFrequenciesHz.Length];
        if (uiBands is null || uiBands.Length == 0) return result;

        var srcFreqs = EqualizerPresets.BandFrequenciesHz;
        var count = Math.Min(uiBands.Length, srcFreqs.Length);

        for (var i = 0; i < LibVlcIsoBandFrequenciesHz.Length; i++)
        {
            var targetFreq = LibVlcIsoBandFrequenciesHz[i];
            if (targetFreq <= srcFreqs[0])
            {
                result[i] = Math.Clamp(uiBands[0], -20f, 20f);
                continue;
            }
            if (targetFreq >= srcFreqs[count - 1])
            {
                result[i] = Math.Clamp(uiBands[count - 1], -20f, 20f);
                continue;
            }

            for (var j = 0; j < count - 1; j++)
            {
                if (targetFreq >= srcFreqs[j] && targetFreq <= srcFreqs[j + 1])
                {
                    var logLow = Math.Log(srcFreqs[j]);
                    var logHigh = Math.Log(srcFreqs[j + 1]);
                    var logTarget = Math.Log(targetFreq);
                    var t = (float)((logTarget - logLow) / (logHigh - logLow));
                    var interpolated = uiBands[j] + (uiBands[j + 1] - uiBands[j]) * t;
                    result[i] = Math.Clamp(interpolated, -20f, 20f);
                    break;
                }
            }
        }

        return result;
    }

    public bool NeedsMediaFilterRestart(EqualizerSettings next, bool prevVolumeNormalization = false, bool nextVolumeNormalization = false)
    {
        lock (_eqLock)
        {
            var prevSurround = _current.Enabled && _current.VirtualSurroundEnabled && _current.OutputMode == AudioOutputMode.Stereo;
            var nextSurround = next.Enabled && next.VirtualSurroundEnabled && next.OutputMode == AudioOutputMode.Stereo;
            return _current.OutputMode != next.OutputMode
                || prevSurround != nextSurround
                || (prevSurround && nextSurround && Math.Abs(_current.VirtualSurroundStrength - next.VirtualSurroundStrength) >= 5)
                || prevVolumeNormalization != nextVolumeNormalization;
        }
    }

    public void SyncPostPlayWasapiBalanceOnly(EqualizerSettings settings) =>
        SyncPostPlayLinuxBalanceOnly(settings);

    public void SyncPostPlayLinuxBalanceOnly(EqualizerSettings settings)
    {
        if (_disposed) return;
        settings.EnsureValidDefaults();
        int targetBalance;
        lock (_eqLock)
        {
            targetBalance = Math.Clamp(settings.Balance, -100, 100);
            if (targetBalance == 0 && _lastAppliedBalance == 0) return;
        }
        ApplyPerAppLinuxBalance(targetBalance);
    }

    public void ConfigureMediaOptions(Media media, EqualizerSettings settings, bool volumeNormalizationEnabled = false)
    {
        settings.EnsureValidDefaults();
        var filters = new List<string>();

        if (settings.Enabled)
        {
            filters.Add("equalizer");
            var vlcBands = MapUiBandsToLibVlcIsoBands(settings.ComputeEffective10Bands());
            var effectivePreamp = settings.ComputeEffectivePreampDb();
            media.AddOption($":equalizer-preamp={effectivePreamp.ToString("0.00", CultureInfo.InvariantCulture)}");
            var bandsStr = string.Join(' ', vlcBands.Select(b => b.ToString("0.00", CultureInfo.InvariantCulture)));
            media.AddOption($":equalizer-bands={bandsStr}");
            lock (_eqLock)
            {
                _current = settings.Clone();
                _hasAppliedEqualizer = true;
                _lastAppliedEqSignature = BuildEqSignature(effectivePreamp, vlcBands);
            }
        }

        if (volumeNormalizationEnabled)
        {
            filters.Add("normvol");
            media.AddOption(":norm-buff-size=20");
            media.AddOption(":norm-max-level=0.85");
        }

        if (settings.Enabled && settings.VirtualSurroundEnabled && settings.OutputMode == AudioOutputMode.Stereo)
        {
            filters.Add("stereo_widen");
            var strength = Math.Clamp(settings.VirtualSurroundStrength / 100.0, 0.05, 1.0);
            var crossfeed = (0.15 + strength * 0.45).ToString("0.00", CultureInfo.InvariantCulture);
            var feedback = (0.15 + strength * 0.45).ToString("0.00", CultureInfo.InvariantCulture);
            media.AddOption($":stereo-widen-crossfeed={crossfeed}");
            media.AddOption($":stereo-widen-feedback={feedback}");
        }

        if (settings.OutputMode == AudioOutputMode.Mono)
        {
            filters.Add("remap");
            media.AddOption(":remap-normalize");
            media.AddOption(":aout-remap-channel-left=0");
            media.AddOption(":aout-remap-channel-right=0");
        }

        if (filters.Count > 0)
        {
            media.AddOption($":audio-filter={string.Join(':', filters)}");
        }
    }

    public void ApplyLive(MediaPlayer? mediaPlayer, EqualizerSettings settings, bool forceBalanceSync = false, bool forceEqualizerReapply = false)
    {
        if (_disposed) return;
        settings.EnsureValidDefaults();
        int targetBalance;
        bool shouldSyncBalance;
        lock (_eqLock)
        {
            _current = settings.Clone();
            ApplyLibVlcEqualizerLocked(mediaPlayer, _current, forceEqualizerReapply);
            ApplyLibVlcChannelModeLocked(mediaPlayer, _current);
            targetBalance = Math.Clamp(_current.Balance, -100, 100);
            shouldSyncBalance = targetBalance != _lastAppliedBalance || (forceBalanceSync && targetBalance != 0);
        }

        if (shouldSyncBalance)
        {
            ApplyPerAppLinuxBalance(targetBalance);
        }
    }

    private void ApplyLibVlcEqualizerLocked(MediaPlayer? mediaPlayer, EqualizerSettings settings, bool forceReapply)
    {
        if (mediaPlayer is null) return;
        try
        {
            if (!settings.Enabled)
            {
                if (_hasAppliedEqualizer)
                {
                    mediaPlayer.UnsetEqualizer();
                    _hasAppliedEqualizer = false;
                    _lastAppliedEqSignature = string.Empty;
                    _log.Info("LibVLC equalizer disabled (UnsetEqualizer applied).");
                }
                return;
            }

            var uiEffectiveBands = settings.ComputeEffective10Bands();
            var vlcBands = MapUiBandsToLibVlcIsoBands(uiEffectiveBands);
            var effectivePreamp = settings.ComputeEffectivePreampDb();
            var signature = BuildEqSignature(effectivePreamp, vlcBands);

            if (!forceReapply && _hasAppliedEqualizer && string.Equals(signature, _lastAppliedEqSignature, StringComparison.Ordinal))
            {
                return;
            }

            _vlcEqualizer ??= new Equalizer();
            _vlcEqualizer.SetPreamp(effectivePreamp);
            var bandCount = (int)Math.Min(_vlcEqualizer.BandCount, (uint)vlcBands.Length);
            for (var i = 0; i < bandCount; i++)
            {
                _vlcEqualizer.SetAmp(vlcBands[i], (uint)i);
            }

            var applied = mediaPlayer.SetEqualizer(_vlcEqualizer);
            if (!applied)
            {
                try { _vlcEqualizer.Dispose(); } catch { }
                _vlcEqualizer = new Equalizer();
                _vlcEqualizer.SetPreamp(effectivePreamp);
                for (var i = 0; i < bandCount; i++)
                {
                    _vlcEqualizer.SetAmp(vlcBands[i], (uint)i);
                }
                applied = mediaPlayer.SetEqualizer(_vlcEqualizer);
            }

            if (applied)
            {
                _hasAppliedEqualizer = true;
                _lastAppliedEqSignature = signature;
            }
        }
        catch (Exception ex)
        {
            _log.Warn("Could not apply LibVLC equalizer settings.", ex);
        }
    }

    private static string BuildEqSignature(float preampDb, float[] vlcBands)
    {
        var sb = new StringBuilder(96);
        sb.Append(preampDb.ToString("0.00", CultureInfo.InvariantCulture));
        for (var i = 0; i < vlcBands.Length; i++)
        {
            sb.Append('|').Append(vlcBands[i].ToString("0.00", CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    private void ApplyLibVlcChannelModeLocked(MediaPlayer? mediaPlayer, EqualizerSettings settings)
    {
        if (mediaPlayer is null) return;
        try
        {
            if (settings.OutputMode == AudioOutputMode.Stereo && _lastAppliedChannel != AudioOutputChannel.Stereo)
            {
                mediaPlayer.SetChannel(AudioOutputChannel.Stereo);
                _lastAppliedChannel = AudioOutputChannel.Stereo;
            }
        }
        catch
        {
            // Safe no-op when audio output is not yet active
        }
    }

    public void ApplyPerAppLinuxBalance(int balance)
    {
        var clamped = Math.Clamp(balance, -100, 100);
        if (!OperatingSystem.IsLinux())
        {
            lock (_eqLock) { _lastAppliedBalance = clamped; }
            return;
        }

        try
        {
            // Best-effort PulseAudio / PipeWire per-app sink-input balance using pactl
            var norm = clamped / 100f;
            var leftPct = (int)Math.Round((norm > 0f ? Math.Clamp(1f - norm, 0f, 1f) : 1f) * 100);
            var rightPct = (int)Math.Round((norm < 0f ? Math.Clamp(1f + norm, 0f, 1f) : 1f) * 100);
            var pidStr = Environment.ProcessId.ToString(CultureInfo.InvariantCulture);

            using var listProc = Process.Start(new ProcessStartInfo
            {
                FileName = "pactl",
                Arguments = "list sink-inputs",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (listProc is null) return;
            var output = listProc.StandardOutput.ReadToEnd();
            listProc.WaitForExit(1500);

            string? currentId = null;
            foreach (var rawLine in output.Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.StartsWith("Sink Input #", StringComparison.OrdinalIgnoreCase))
                {
                    currentId = line["Sink Input #".Length..].Trim();
                }
                else if (currentId is not null &&
                         line.Contains($"application.process.id = \"{pidStr}\"", StringComparison.Ordinal))
                {
                    using var setProc = Process.Start(new ProcessStartInfo
                    {
                        FileName = "pactl",
                        Arguments = $"set-sink-input-volume {currentId} {leftPct}% {rightPct}%",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    setProc?.WaitForExit(1000);
                    break;
                }
            }

            lock (_eqLock) { _lastAppliedBalance = clamped; }
        }
        catch
        {
            // Headless CI or ALSA-only systems without pactl: safe no-op
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _vlcEqualizer?.Dispose(); } catch { }
        _vlcEqualizer = null;
    }
}
