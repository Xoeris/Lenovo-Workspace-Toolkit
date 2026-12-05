using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using LenovoWorkspaceToolkit.Lib.Models;

namespace LenovoWorkspaceToolkit.Avalonia.Controls;

public partial class FanCurveControl : UserControl
{
    public static readonly StyledProperty<ObservableCollection<FanCurvePoint>?> PointsProperty =
        AvaloniaProperty.Register<FanCurveControl, ObservableCollection<FanCurvePoint>?>(nameof(Points));

    public ObservableCollection<FanCurvePoint>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    private const double MaxRpm = 5500.0;
    private int _dragIndex = -1;

    public FanCurveControl()
    {
        InitializeComponent();
        PointsProperty.Changed.AddClassHandler<FanCurveControl>((c, _) => c.Redraw());
        GraphCanvas.PointerMoved += GraphCanvas_PointerMoved;
        GraphCanvas.PointerReleased += (_, _) => _dragIndex = -1;
    }

    private void GraphCanvas_SizeChanged(object? sender, SizeChangedEventArgs e) => Redraw();

    private void Redraw()
    {
        GraphCanvas.Children.Clear();
        double w = GraphCanvas.Bounds.Width;
        double h = GraphCanvas.Bounds.Height;
        if (w <= 10 || h <= 10 || Points == null || Points.Count == 0) return;

        // Gridlines (WPF FanCurveControl style)
        var gridBrush = new SolidColorBrush(Color.Parse("#2E2E2E"));
        for (int i = 1; i <= 3; i++)
        {
            double y = h * i / 4.0;
            GraphCanvas.Children.Add(new Line { StartPoint = new Point(0, y), EndPoint = new Point(w, y), Stroke = gridBrush, StrokeThickness = 1 });
        }
        for (int i = 1; i < Points.Count; i++)
        {
            double x = w * i / (Points.Count - 1);
            GraphCanvas.Children.Add(new Line { StartPoint = new Point(x, 0), EndPoint = new Point(x, h), Stroke = gridBrush, StrokeThickness = 1 });
        }

        // Polyline curve
        var polyPoints = new Points();
        var pad = 12.0;
        var usableW = w - pad * 2;
        var usableH = h - pad * 2;

        for (int i = 0; i < Points.Count; i++)
        {
            double x = pad + (usableW * i / Math.Max(1, Points.Count - 1));
            double y = pad + usableH * (1.0 - Math.Clamp(Points[i].Fan1SpeedRpm / MaxRpm, 0, 1));
            polyPoints.Add(new Point(x, y));
        }

        GraphCanvas.Children.Add(new Polyline
        {
            Points = polyPoints,
            Stroke = new SolidColorBrush(Color.Parse("#4CC2FF")),
            StrokeThickness = 2.5
        });

        // Draggable circular nodes
        for (int i = 0; i < Points.Count; i++)
        {
            int idx = i;
            var pt = polyPoints[i];
            var dot = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = new SolidColorBrush(Color.Parse("#4CC2FF")),
                Stroke = Brushes.White,
                StrokeThickness = 2,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            Canvas.SetLeft(dot, pt.X - 6);
            Canvas.SetTop(dot, pt.Y - 6);

            dot.PointerPressed += (_, e) =>
            {
                _dragIndex = idx;
                HoverInfoText.Text = $"Point #{Points[idx].PointIndex}: {Points[idx].TemperatureC}°C → {Points[idx].Fan1SpeedRpm} RPM";
                e.Handled = true;
            };
            dot.PointerEntered += (_, _) =>
                HoverInfoText.Text = $"Point #{Points[idx].PointIndex}: {Points[idx].TemperatureC}°C → {Points[idx].Fan1SpeedRpm} RPM";

            GraphCanvas.Children.Add(dot);
        }
    }

    private void GraphCanvas_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragIndex < 0 || Points == null || _dragIndex >= Points.Count) return;

        double h = GraphCanvas.Bounds.Height;
        var pos = e.GetPosition(GraphCanvas);
        double pad = 12.0;
        double usableH = Math.Max(1, h - pad * 2);
        double norm = Math.Clamp(1.0 - (pos.Y - pad) / usableH, 0.0, 1.0);
        int newRpm = (int)(Math.Round((norm * MaxRpm) / 100.0) * 100);

        var old = Points[_dragIndex];
        Points[_dragIndex] = old with { Fan1SpeedRpm = newRpm, Fan2SpeedRpm = newRpm };
        HoverInfoText.Text = $"Point #{old.PointIndex}: {old.TemperatureC}°C → {newRpm} RPM";
        Redraw();
    }
}
