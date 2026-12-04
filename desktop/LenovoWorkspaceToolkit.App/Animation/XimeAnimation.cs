using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace XIME.Animation;

/// <summary>
/// Port of XIME.Animation's SpringInterpolator (damped harmonic oscillator) for Avalonia.
/// </summary>
public sealed class SpringInterpolator
{
    public double Stiffness { get; }
    public double DampingRatio { get; }

    public SpringInterpolator(double stiffness = 380.0, double dampingRatio = 0.82)
    {
        Stiffness = stiffness;
        DampingRatio = Math.Clamp(dampingRatio, 0.1, 1.0);
    }

    public double Evaluate(double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;

        double omega = Math.Sqrt(Stiffness);
        double zeta = DampingRatio;
        // Scale normalized t [0..1] to physical seconds (~0.45s settle)
        double time = t * 0.45;

        if (zeta < 1.0)
        {
            double omegaD = omega * Math.Sqrt(1.0 - zeta * zeta);
            double decay = Math.Exp(-zeta * omega * time);
            return 1.0 - decay * (Math.Cos(omegaD * time) + (zeta * omega / omegaD) * Math.Sin(omegaD * time));
        }

        double exp = Math.Exp(-omega * time);
        return 1.0 - exp * (1.0 + omega * time);
    }
}

/// <summary>
/// Port of XIME.Animation's MotionCurve easing presets.
/// </summary>
public static class MotionCurve
{
    public static double EaseOutCubic(double t)
    {
        t = Math.Clamp(t, 0, 1);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    public static double EaseOutQuint(double t)
    {
        t = Math.Clamp(t, 0, 1);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv * inv * inv;
    }
}

/// <summary>
/// Port of XIME.Animation's MotionAnimator &amp; SpringAnimator for smooth Avalonia sidebar &amp; page transitions.
/// </summary>
public static class MotionAnimator
{
    private static readonly Dictionary<Visual, DispatcherTimer> ActiveTimers = new();

    public static void AnimatePageEntrance(Control target, double slideDistanceY = 14.0, int durationMs = 260)
    {
        StopExisting(target);

        var transform = target.RenderTransform as TranslateTransform ?? new TranslateTransform();
        target.RenderTransform = transform;

        target.Opacity = 0;
        transform.Y = slideDistanceY;

        var spring = new SpringInterpolator(stiffness: 420.0, dampingRatio: 0.86);
        var start = DateTime.UtcNow;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) =>
        {
            double elapsed = (DateTime.UtcNow - start).TotalMilliseconds;
            double t = Math.Clamp(elapsed / durationMs, 0.0, 1.0);

            double opacityProgress = MotionCurve.EaseOutCubic(t);
            double slideProgress = spring.Evaluate(t);

            target.Opacity = opacityProgress;
            transform.Y = slideDistanceY * (1.0 - slideProgress);

            if (t >= 1.0)
            {
                target.Opacity = 1.0;
                transform.Y = 0;
                timer.Stop();
                ActiveTimers.Remove(target);
            }
        };

        ActiveTimers[target] = timer;
        timer.Start();
    }

    public static void AnimateTranslateY(Control target, double toY, int durationMs = 240)
    {
        StopExisting(target);

        var transform = target.RenderTransform as TranslateTransform ?? new TranslateTransform();
        target.RenderTransform = transform;

        double fromY = transform.Y;
        var spring = new SpringInterpolator(stiffness: 460.0, dampingRatio: 0.84);
        var start = DateTime.UtcNow;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) =>
        {
            double elapsed = (DateTime.UtcNow - start).TotalMilliseconds;
            double t = Math.Clamp(elapsed / durationMs, 0.0, 1.0);
            double p = spring.Evaluate(t);

            transform.Y = fromY + (toY - fromY) * p;

            if (t >= 1.0)
            {
                transform.Y = toY;
                timer.Stop();
                ActiveTimers.Remove(target);
            }
        };

        ActiveTimers[target] = timer;
        timer.Start();
    }

    private static void StopExisting(Visual visual)
    {
        if (ActiveTimers.TryGetValue(visual, out var existing))
        {
            existing.Stop();
            ActiveTimers.Remove(visual);
        }
    }
}

/// <summary>
/// XIME Smooth Scroll controller for Avalonia ScrollViewer.
/// Intercepts mouse wheel input and smoothly interpolates ScrollViewer.Offset with damped inertia.
/// </summary>
public sealed class SmoothScrollController
{
    private readonly ScrollViewer _scrollViewer;
    private readonly DispatcherTimer _timer;
    private double _targetY;
    private bool _isAnimating;

    public double StepSize { get; set; } = 96.0;
    public double SmoothingFactor { get; set; } = 0.20;

    private SmoothScrollController(ScrollViewer scrollViewer)
    {
        _scrollViewer = scrollViewer;
        _targetY = scrollViewer.Offset.Y;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTick;

        _scrollViewer.AddHandler(
            Avalonia.Input.InputElement.PointerWheelChangedEvent,
            OnPointerWheelChanged,
            Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    public static SmoothScrollController Attach(ScrollViewer scrollViewer) => new(scrollViewer);

    public void ResetToTop()
    {
        _timer.Stop();
        _isAnimating = false;
        _targetY = 0;
        _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, 0);
    }

    private void OnPointerWheelChanged(object? sender, Avalonia.Input.PointerWheelEventArgs e)
    {
        if (Math.Abs(e.Delta.Y) < 0.001) return;

        double maxY = Math.Max(0, _scrollViewer.Extent.Height - _scrollViewer.Viewport.Height);
        if (maxY <= 0) return;

        if (!_isAnimating)
            _targetY = _scrollViewer.Offset.Y;

        _targetY = Math.Clamp(_targetY - (e.Delta.Y * StepSize), 0, maxY);
        e.Handled = true;

        if (!_isAnimating)
        {
            _isAnimating = true;
            _timer.Start();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        double maxY = Math.Max(0, _scrollViewer.Extent.Height - _scrollViewer.Viewport.Height);
        _targetY = Math.Clamp(_targetY, 0, maxY);

        double currentY = _scrollViewer.Offset.Y;
        double diff = _targetY - currentY;

        if (Math.Abs(diff) < 0.5)
        {
            _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, _targetY);
            _timer.Stop();
            _isAnimating = false;
            return;
        }

        double nextY = currentY + diff * SmoothingFactor;
        _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, nextY);
    }
}
