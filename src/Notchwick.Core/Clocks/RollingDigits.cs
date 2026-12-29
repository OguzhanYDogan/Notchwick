namespace Notchwick.Core.Clocks;

/// <summary>
/// A number whose digits roll like the big date in the calendar: each place passes through the digits in between,
/// upwards when the number grows and downwards when it shrinks.
/// </summary>
public sealed class RollingDigits
{
    /// <summary>One character. A digit is a strip of cells; between two of them it shows a part of each.</summary>
    public sealed class Slot
    {
        internal readonly Dictionary<int, char> Cells = [];
        internal int End;
        internal char? Digit;

        /// <summary>A sign between the digits, which does not roll.</summary>
        public char? Sign { get; internal set; }
        public double Position { get; internal set; }
        public bool IsMoving => Position != End;

        /// <summary>The cell in view and the one after it, and how far it has moved on from the first (0 to 1).</summary>
        public (char? First, char? Second, double Moved) View()
        {
            var first = (int)Math.Floor(Position);
            return (At(first), At(first + 1), Position - first);
            char? At(int i) => Cells.TryGetValue(i, out var c) ? c : null;
        }

        internal void Jump(char? c) { Cells.Clear(); Position = End = 0; Digit = c; if (c is { } d) Cells[0] = d; }

        internal void Roll(char to, int dir)
        {
            if (Digit == to) return;
            // Through the digits in between where there are any that way; otherwise over the edge (9 to 0) in one step.
            if (Digit is { } from && (to - from) * dir > 0) for (var d = from + dir; d != to + dir; d += dir) Cells[End += dir] = (char)d;
            else Cells[End += dir] = to;
            Digit = to;
        }
    }

    private readonly List<Slot> _slots = []; // from the right: a number grows on the left
    private string _shape = "";
    private double _value;

    public string Text { get; private set; } = "";
    public IEnumerable<Slot> Slots => Enumerable.Reverse(_slots);
    public bool IsMoving => _slots.Any(s => s.IsMoving);

    /// <summary>Shows a text; the value behind it says which way to roll.</summary>
    public void Set(string text, double value)
    {
        if (text == Text) { _value = value; return; }
        var shape = string.Concat(text.Select(c => char.IsAsciiDigit(c) ? '0' : c));
        if (!shape.EndsWith(_shape, StringComparison.Ordinal) && !_shape.EndsWith(shape, StringComparison.Ordinal)) { _slots.Clear(); _shape = ""; }
        var fresh = _shape.Length == 0;
        var dir = value < _value ? -1 : 1;
        var tenths = text.Contains(','); // too fast to roll
        if (_slots.Count > text.Length) _slots.RemoveRange(text.Length, _slots.Count - text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[^(i + 1)];
            if (i == _slots.Count) _slots.Add(new Slot());
            var slot = _slots[i];
            if (!char.IsAsciiDigit(c)) slot.Sign = c;
            else if (fresh || tenths && i == 0) slot.Jump(c);
            else slot.Roll(c, dir);
        }
        (Text, _shape, _value) = (text, shape, value);
    }

    /// <summary>Advances by the time since the last frame; false once all digits stand still.</summary>
    public bool Step(double seconds)
    {
        foreach (var s in _slots.Where(s => s.IsMoving))
        {
            s.Position += (s.End - s.Position) * (1 - Math.Exp(-seconds * 11));
            if (Math.Abs(s.End - s.Position) < 0.004) Rest(s);
        }
        return IsMoving;
    }

    /// <summary>To the end at once.</summary>
    public void Finish() { foreach (var s in _slots) if (s.IsMoving) Rest(s); }

    private static void Rest(Slot s) => s.Jump(s.Digit);
}
