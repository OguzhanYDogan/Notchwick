using NAudio.CoreAudioApi;
using NAudio.Wave;
using Notchwick.Core.Clocks;

namespace Notchwick.Services;

/// <summary>Plays an alarm's melody on the default output. Windows may take its time to open one, so never on the UI thread.</summary>
public sealed class AlarmPlayer : IDisposable
{
    private const int Rate = 48000;

    private sealed class Source(AlarmMelody melody) : ISampleProvider
    {
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(Rate, 2);

        public int Read(float[] buffer, int offset, int count)
        {
            if (melody.IsOver) return 0; // this ends the playback
            melody.Read(buffer.AsSpan(offset, count));
            return count;
        }
    }

    private AlarmMelody? _melody;

    /// <param name="loop">Until <see cref="Stop"/>; otherwise one phrase.</param>
    public void Play(AlarmSound sound, bool loop)
    {
        Stop();
        var melody = _melody = new AlarmMelody(sound, loop, Rate);
        Task.Run(() =>
        {
            WasapiOut? output = null;
            try
            {
                output = new WasapiOut(AudioClientShareMode.Shared, useEventSync: true, latency: 100);
                var opened = output;
                opened.PlaybackStopped += (_, e) =>
                {
                    if (e.Exception != null) Log.Error("alarm.play", e.Exception);
                    Task.Run(opened.Dispose); // not here: it waits for the thread that raises this
                };
                opened.Init(new Source(melody));
                opened.Play();
            }
            catch (Exception e) // no output device: the notch still shows the alarm
            {
                Log.Error("alarm.open", e);
                output?.Dispose();
            }
        });
    }

    /// <summary>Fades out.</summary>
    public void Stop()
    {
        _melody?.Stop();
        _melody = null;
    }

    public void Dispose() => Stop();
}
