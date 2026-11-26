using System.Windows;
using System.Windows.Media;

namespace LetecielDesk;

/// <summary>Rising ladder of bars used as the volume slider's track. Pure rendering; the Slider handles input.</summary>
public sealed class LevelBars : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), 0.0);
    public static readonly DependencyProperty MaximumProperty = Register(nameof(Maximum), 60.0);
    public static readonly DependencyProperty LimitProperty = Register(nameof(Limit), 60.0);

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Limit { get => (double)GetValue(LimitProperty); set => SetValue(LimitProperty, value); }

    static readonly Color Low = Color.FromRgb(0x5B, 0x4A, 0x8F), High = Color.FromRgb(0xD8, 0xCC, 0xF2);
    static readonly Brush Off = Frozen(Color.FromArgb(0x1A, 0xEE, 0xF0, 0xF7));
    static readonly Brush Blocked = Frozen(Color.FromArgb(0x40, 0xE8, 0xC0, 0x8A));
    readonly Dictionary<int, Brush> _lit = new();

    static DependencyProperty Register(string name, double fallback) =>
        DependencyProperty.Register(name, typeof(double), typeof(LevelBars),
            new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        int count = Math.Max(1, (int)Maximum);
        const double gap = 3;
        double width = (ActualWidth - gap * (count - 1)) / count;
        if (width <= 0) return;
        for (int i = 0; i < count; i++)
        {
            int level = i + 1;
            double t = count == 1 ? 1 : (double)i / (count - 1);
            double height = ActualHeight * (0.22 + 0.78 * t);
            Brush brush = level <= Value ? LitBrush(i, t) : level > Limit ? Blocked : Off;
            dc.DrawRoundedRectangle(brush, null, new Rect(i * (width + gap), ActualHeight - height, width, height), 1.5, 1.5);
        }
    }

    Brush LitBrush(int i, double t)
    {
        if (_lit.TryGetValue(i, out var b)) return b;
        var c = Color.FromRgb(Lerp(Low.R, High.R, t), Lerp(Low.G, High.G, t), Lerp(Low.B, High.B, t));
        return _lit[i] = Frozen(c);
    }

    static byte Lerp(byte a, byte b, double t) => (byte)(a + (b - a) * t);

    static Brush Frozen(Color c)
    {
        var brush = new SolidColorBrush(c);
        brush.Freeze();
        return brush;
    }
}
