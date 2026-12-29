namespace Notchwick.Core.Clocks;

/// <summary>A sound to choose, with the name it has in the settings file. The first one is the default.</summary>
public sealed record AlarmSound(string Key, string Name)
{
    public static readonly IReadOnlyList<AlarmSound> All = [new("drops", "Damla"), new("kalimba", "Kalimba"), new("dawn", "Şafak")];
    public static AlarmSound Find(string? key) => All.FirstOrDefault(s => s.Key == key) ?? All[0];
}

/// <summary>
/// The melody of an alarm, computed as it plays: no sound file and no licence. Starts quietly and gets louder each
/// time round. Two phrases answer each other, so it reads as a tune and not as a bell pressed again and again.
/// </summary>
public sealed class AlarmMelody
{
    /// <summary>A sine that swells and dies away. Glide: slides up to this pitch at its start.</summary>
    private readonly record struct Note(double Start, double Pitch, double Attack, double Length, double Volume, double Glide = 0);

    private sealed class Voice(Note note, long start) { public Note Note => note; public long Start => start; public double Phase; }

    private readonly int _rate;
    private readonly string _sound;
    private readonly bool _loop;
    private readonly double _volume;
    private readonly List<Voice> _voices = [];
    private readonly Room _room;
    private long _at, _next;
    private int _round;
    private double _fade = 1;
    private volatile bool _stopping;

    /// <param name="loop">Until stopped; otherwise one phrase.</param>
    /// <param name="volume">Of a single phrase, 0 to 1; a loop finds its own.</param>
    public AlarmMelody(AlarmSound sound, bool loop, int rate = 48000, double volume = 0.7)
    {
        (_sound, _loop, _rate, _volume) = (sound.Key, loop, rate, volume);
        _room = new Room(rate);
    }

    /// <summary>Everything has died away.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Fades out within a fraction of a second.</summary>
    public void Stop() => _stopping = true;

    private double LoopSeconds => _sound switch { "dawn" => 3.0, "drops" => 2.0, _ => 2.4 };

    /// <summary>Fills left and right samples in turn.</summary>
    public void Read(Span<float> buffer)
    {
        for (var i = 0; i + 1 < buffer.Length; i += 2)
        {
            if (_at == _next && (_loop || _round == 0)) Begin();
            double dry = 0;
            for (var v = _voices.Count - 1; v >= 0; v--)
            {
                var t = (_at - _voices[v].Start) / (double)_rate;
                if (t >= _voices[v].Note.Length) _voices.RemoveAt(v);
                else if (t >= 0) dry += Sample(_voices[v], t);
            }
            var (left, right) = _room.Add(dry);
            if (_stopping) _fade *= Math.Exp(-1 / (0.07 * _rate));
            buffer[i] = (float)(left * _fade);
            buffer[i + 1] = (float)(right * _fade);
            _at++;
        }
        if (buffer.Length % 2 == 1) buffer[^1] = 0;
        if (_stopping ? _fade < 0.0005 : !_loop && _voices.Count == 0 && _at > _rate * 4L) IsOver = true;
    }

    private void Begin()
    {
        var volume = _loop ? Math.Min(1, 0.25 + 0.11 * _round) : _volume;
        foreach (var n in Phrase(_sound, _round % 2 == 1))
            _voices.Add(new Voice(n with { Volume = n.Volume * volume }, _at + (long)(n.Start * _rate)));
        _round++;
        _next = _at + (long)(LoopSeconds * _rate);
    }

    private double Sample(Voice voice, double t)
    {
        var n = voice.Note;
        const double slide = 0.09, silence = 0.0001;
        var pitch = n.Glide > 0 ? n.Pitch * Math.Pow(n.Glide / n.Pitch, Math.Min(1, t / slide)) : n.Pitch;
        voice.Phase += pitch / _rate;
        var level = t < n.Attack ? n.Volume * t / n.Attack : n.Volume * Math.Pow(silence / n.Volume, (t - n.Attack) / (n.Length - n.Attack));
        return Math.Sin(voice.Phase * Math.Tau) * level;
    }

    private static IEnumerable<Note> Phrase(string sound, bool answer)
    {
        if (sound == "dawn")
        {
            var i = 0;
            foreach (var f in answer ? new double[] { 220, 330, 440, 554 } : [196, 294, 392, 494])
            {
                var at = 0.16 * i++;
                yield return new(at, f, 0.55, 2.9, 0.13);
                yield return new(at, f * 1.004, 0.6, 2.9, 0.09); // slightly off, so the chord breathes
            }
        }
        else if (sound == "drops")
        {
            foreach (var (at, f) in answer ? new (double, double)[] { (0, 523), (0.26, 659) } : [(0, 587), (0.26, 784), (0.52, 659)])
            {
                yield return new(at, f * 0.72, 0.008, 0.7, 0.26, f);
                yield return new(at, f / 2, 0.01, 0.5, 0.08);
            }
        }
        else
        {
            foreach (var (at, f) in answer
                ? new (double, double)[] { (0, 330), (0.2, 494), (0.4, 587), (0.8, 440), (1.2, 494) }
                : [(0, 392), (0.2, 587), (0.4, 659), (0.8, 494), (1.2, 587)])
            {
                var volume = at > 0 ? 0.2 : 0.26;
                yield return new(at, f, 0.006, 1.5, volume);
                yield return new(at, f * 2, 0.004, 0.5, volume * 0.22);
                yield return new(at, f / 2, 0.01, 0.9, volume * 0.25);
            }
        }
    }

    /// <summary>Takes the edge off and adds a small room: combs for the echoes, then all-passes to blur them.</summary>
    private sealed class Room
    {
        private const double Wet = 0.05, Feedback = 0.74, Damp = 0.35;
        private static readonly double[] Combs = [0.0253, 0.0269, 0.0290, 0.0307, 0.0322, 0.0338], Passes = [0.0126, 0.0100];
        private readonly double[][][] _combs, _passes; // for each side
        private readonly int[][] _combAt, _passAt;
        private readonly double[][] _damped;
        private readonly double _b0, _a1, _a2;
        private double _x1, _x2, _y1, _y2;

        public Room(int rate)
        {
            // Low-pass at 3.2 kHz
            var w = Math.Tau * 3200 / rate;
            double alpha = Math.Sin(w) / (2 * 1.12), a0 = 1 + alpha;
            (_b0, _a1, _a2) = ((1 - Math.Cos(w)) / 2 / a0, -2 * Math.Cos(w) / a0, (1 - alpha) / a0);
            double[][][] Lines(double[] times) => [.. new[] { 0, 0.0005 }.Select(side => times.Select(t => new double[(int)((t + side) * rate)]).ToArray())];
            (_combs, _passes) = (Lines(Combs), Lines(Passes));
            (_combAt, _passAt) = ([new int[Combs.Length], new int[Combs.Length]], [new int[Passes.Length], new int[Passes.Length]]);
            _damped = [new double[Combs.Length], new double[Combs.Length]];
        }

        public (double Left, double Right) Add(double x)
        {
            var y = _b0 * (x + 2 * _x1 + _x2) - _a1 * _y1 - _a2 * _y2;
            (_x2, _x1, _y2, _y1) = (_x1, x, _y1, y);
            return (y + Wet * Echo(0, y), y + Wet * Echo(1, y));
        }

        private double Echo(int side, double x)
        {
            double sum = 0;
            for (var i = 0; i < _combs[side].Length; i++)
            {
                var line = _combs[side][i];
                ref var at = ref _combAt[side][i];
                var old = line[at];
                sum += old;
                ref var damped = ref _damped[side][i];
                damped = old * (1 - Damp) + damped * Damp;
                line[at] = x + damped * Feedback;
                if (++at == line.Length) at = 0;
            }
            for (var i = 0; i < _passes[side].Length; i++)
            {
                var line = _passes[side][i];
                ref var at = ref _passAt[side][i];
                var old = line[at];
                line[at] = sum + old * 0.5;
                sum = old - sum;
                if (++at == line.Length) at = 0;
            }
            return sum;
        }
    }
}
