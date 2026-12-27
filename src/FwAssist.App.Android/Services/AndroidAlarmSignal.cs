using Android.Content;
using Android.Media;
using Android.OS;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Android.Services;

/// <summary>
/// A two-tone alarm and a repeating vibration until it is stopped. It plays as an alarm: at the
/// alarm volume, which a phone set to silent or vibrate leaves alone. The tone is calculated here,
/// so the app ships no sound file. While the app is in the background it is quiet and goes on
/// when the app comes back.
/// </summary>
internal sealed class AndroidAlarmSignal : IAlarmSignal, IDisposable
{
    private const int SampleRate = 22_050;

    // Two tones of a quarter second each, in the range where the ear and a phone's speaker are
    // strongest, then half a second of silence, over and over.
    private const double HighHertz = 2_600;
    private const double LowHertz = 2_000;
    private const double ToneSeconds = 0.25;
    private const double LoopSeconds = 1;

    // Wait, vibrate, wait, in milliseconds, repeated from the start.
    private static readonly long[] Vibration = [0, 500, 500];

    private readonly Context _context;
    private AudioTrack? _track;
    private bool _running;
    private bool _paused;

    public AndroidAlarmSignal(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    private Vibrator? Motor => _context.GetSystemService(Java.Lang.Class.FromType(typeof(Vibrator))) as Vibrator;

    public void Start()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        if (!_paused)
        {
            Sound();
        }
    }

    public void Stop()
    {
        if (_running)
        {
            _running = false;
            Silence();
        }
    }

    /// <summary>The app went to the background.</summary>
    public void Pause()
    {
        _paused = true;
        if (_running)
        {
            Silence();
        }
    }

    /// <summary>The app is in front again: an alarm nobody confirmed goes on.</summary>
    public void Resume()
    {
        if (_paused && _running)
        {
            Sound();
        }

        _paused = false;
    }

    public void Dispose() => _track?.Dispose();

    private static short[] Tones()
    {
        var samples = new short[(int)(SampleRate * LoopSeconds)];
        for (var i = 0; i < samples.Length; i++)
        {
            var second = (double)i / SampleRate;
            var hertz = second < ToneSeconds ? HighHertz : LowHertz;
            if (second < 2 * ToneSeconds)
            {
                samples[i] = (short)(short.MaxValue * 0.9 * Math.Sin(2 * Math.PI * hertz * second));
            }
        }

        return samples;
    }

    private void Sound()
    {
        _track ??= Track();
        _track.Play();
        Vibrate();
    }

    private void Silence()
    {
        // Paused, not stopped: a static track keeps its samples and starts again at once.
        _track?.Pause();
        Motor?.Cancel();
    }

    private static AudioTrack Track()
    {
        var samples = Tones();
        using var alarm = AlarmAudio();
        using var format = new AudioFormat.Builder()
            .SetEncoding(Encoding.Pcm16bit)!
            .SetSampleRate(SampleRate)!
            .SetChannelMask(ChannelOut.Mono)!
            .Build()!;
        var track = new AudioTrack(alarm, format, samples.Length * sizeof(short), AudioTrackMode.Static, AudioManager.AudioSessionIdGenerate);
        track.Write(samples, 0, samples.Length);
        track.SetLoopPoints(0, samples.Length, -1);
        return track;
    }

    private static AudioAttributes AlarmAudio() =>
        new AudioAttributes.Builder().SetUsage(AudioUsageKind.Alarm)!.SetContentType(AudioContentType.Sonification)!.Build()!;

    // Android 7 has no VibrationEffect, and its older call is deprecated; it gets the tone alone.
    private void Vibrate()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26) || Motor is not { HasVibrator: true } motor)
        {
            return;
        }

        using var effect = VibrationEffect.CreateWaveform(Vibration, 0);
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            using var alarm = VibrationAttributes.CreateForUsage((int)VibrationAttributesUsageType.Alarm);
            motor.Vibrate(effect!, alarm);
            return;
        }

        using var audio = AlarmAudio();
        motor.Vibrate(effect, audio);
    }
}
