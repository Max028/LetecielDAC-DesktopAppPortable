using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace LetecielDesk;

/// <summary>
/// Animated night-sky backdrop after leteciel.com: drifting/breathing nebulae, twinkling stars,
/// rising stardust and the occasional shooting star. Static when Windows animations are turned off.
/// </summary>
public sealed class NightSky : Canvas
{
    const int FrameRate = 20;
    readonly Random _rng = new(7);
    readonly DispatcherTimer _shootTimer = new();
    readonly bool _animate = SystemParameters.ClientAreaAnimation;
    Size _builtFor;

    static readonly (double X, double Y, double Size, Color Color, double Alpha)[] Nebulae =
    [
        (0.05, 0.02, 0.75, Color.FromRgb(0xA8, 0x8F, 0xE0), 0.30),
        (0.62, 0.45, 0.70, Color.FromRgb(0xE8, 0xC0, 0x8A), 0.16),
        (0.30, 0.25, 0.65, Color.FromRgb(0x5A, 0x6F, 0xC8), 0.18),
        (-0.10, 0.70, 0.60, Color.FromRgb(0xC9, 0x8F, 0xD0), 0.14),
    ];

    public NightSky()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x0F, 0x1E));
        SizeChanged += (_, e) =>
        {
            // Rebuild only on meaningful resizes; stars are laid out in absolute pixels.
            if (Math.Abs(e.NewSize.Width - _builtFor.Width) > 120 || Math.Abs(e.NewSize.Height - _builtFor.Height) > 120)
                Build(e.NewSize);
        };
        _shootTimer.Tick += (_, _) => ShootingStar();
        Unloaded += (_, _) => _shootTimer.Stop();
    }

    void Build(Size size)
    {
        _builtFor = size;
        Children.Clear();
        double w = size.Width, h = size.Height;

        foreach (var n in Nebulae)
        {
            double d = n.Size * Math.Max(w, h);
            var blob = new Ellipse
            {
                Width = d, Height = d,
                Fill = new RadialGradientBrush(Color.FromArgb((byte)(n.Alpha * 255), n.Color.R, n.Color.G, n.Color.B),
                                               Color.FromArgb(0, n.Color.R, n.Color.G, n.Color.B)),
                RenderTransformOrigin = new Point(0.5, 0.5),
                // Rasterise each soft blob once; moving it is then a cheap GPU transform.
                CacheMode = new BitmapCache(0.5)
            };
            SetLeft(blob, n.X * w);
            SetTop(blob, n.Y * h);
            Children.Add(blob);
            if (!_animate) continue;
            var move = new TranslateTransform();
            var scale = new ScaleTransform();
            blob.RenderTransform = new TransformGroup { Children = { scale, move } };
            double dur = 18 + _rng.NextDouble() * 10;
            Animate(move, TranslateTransform.XProperty, 0, (_rng.NextDouble() - 0.5) * w * 0.08, dur);
            Animate(move, TranslateTransform.YProperty, 0, (_rng.NextDouble() - 0.5) * h * 0.06, dur * 0.8);
            Animate(scale, ScaleTransform.ScaleXProperty, 1, 1.08, dur * 0.7);
            Animate(scale, ScaleTransform.ScaleYProperty, 1, 1.08, dur * 0.7);
            Animate(blob, OpacityProperty, 0.75, 1, 8);
        }

        int stars = (int)Math.Clamp(w * h / 9000, 40, 140);
        for (int i = 0; i < stars; i++)
        {
            double s = 0.8 + _rng.NextDouble() * 1.8;
            var star = new Ellipse { Width = s, Height = s, Fill = Brushes.White, Opacity = 0.2 + _rng.NextDouble() * 0.6 };
            SetLeft(star, _rng.NextDouble() * w);
            SetTop(star, _rng.NextDouble() * h);
            Children.Add(star);
            // Only some stars twinkle: each animation is a clock ticking every frame.
            if (_animate && i < 45) Animate(star, OpacityProperty, 0.15, 0.95, 2 + _rng.NextDouble() * 4, _rng.NextDouble() * 4);
        }

        if (_animate)
        {
            for (int i = 0; i < 14; i++) Stardust(w, h);
            ScheduleShootingStar();
        }
    }

    void Stardust(double w, double h)
    {
        double s = 1.5 + _rng.NextDouble() * 2;
        var gold = _rng.Next(3) == 0;
        var dot = new Ellipse
        {
            Width = s, Height = s, Opacity = 0,
            Fill = new SolidColorBrush(gold ? Color.FromRgb(0xE8, 0xC0, 0x8A) : Color.FromRgb(0xD8, 0xCC, 0xF2)),
        };
        var move = new TranslateTransform();
        dot.RenderTransform = move;
        SetLeft(dot, _rng.NextDouble() * w);
        SetTop(dot, h + 10);
        Children.Add(dot);

        var duration = TimeSpan.FromSeconds(16 + _rng.NextDouble() * 14);
        var begin = TimeSpan.FromSeconds(_rng.NextDouble() * 20);
        var rise = new DoubleAnimation(0, -(h + 40), duration) { BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever };
        var drift = new DoubleAnimation(0, (_rng.NextDouble() - 0.5) * 60, duration) { BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever };
        var peak = 0.3 + _rng.NextDouble() * 0.5;
        var fade = new DoubleAnimationUsingKeyFrames { BeginTime = begin, Duration = duration, RepeatBehavior = RepeatBehavior.Forever };
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(peak, KeyTime.FromPercent(0.12)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.25, KeyTime.FromPercent(0.85)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        foreach (var t in new Timeline[] { rise, drift, fade }) Timeline.SetDesiredFrameRate(t, FrameRate);
        move.BeginAnimation(TranslateTransform.YProperty, rise);
        move.BeginAnimation(TranslateTransform.XProperty, drift);
        dot.BeginAnimation(OpacityProperty, fade);
    }

    void ScheduleShootingStar()
    {
        _shootTimer.Interval = TimeSpan.FromSeconds(7 + _rng.NextDouble() * 9);
        _shootTimer.Start();
    }

    void ShootingStar()
    {
        _shootTimer.Stop();
        double w = ActualWidth, h = ActualHeight;
        if (w < 10 || !IsVisible) { ScheduleShootingStar(); return; }

        var streak = new Rectangle
        {
            Width = 140, Height = 1.6, Opacity = 0,
            Fill = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(230, 245, 240, 255), 0),
        };
        var move = new TranslateTransform();
        streak.RenderTransform = new TransformGroup { Children = { new RotateTransform(25 + _rng.NextDouble() * 20), move } };
        SetLeft(streak, _rng.NextDouble() * w * 0.6);
        SetTop(streak, _rng.NextDouble() * h * 0.4);
        Children.Add(streak);

        var duration = TimeSpan.FromSeconds(1.1);
        var travel = new DoubleAnimation(0, w * 0.5, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
        var fade = new DoubleAnimationUsingKeyFrames { Duration = duration };
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.1)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        fade.Completed += (_, _) => Children.Remove(streak);
        move.BeginAnimation(TranslateTransform.XProperty, travel);
        streak.BeginAnimation(OpacityProperty, fade);
        ScheduleShootingStar();
    }

    static void Animate(IAnimatable target, DependencyProperty property, double from, double to, double seconds, double delay = 0)
    {
        var animation = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            BeginTime = TimeSpan.FromSeconds(delay),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Timeline.SetDesiredFrameRate(animation, FrameRate);
        target.BeginAnimation(property, animation);
    }
}
