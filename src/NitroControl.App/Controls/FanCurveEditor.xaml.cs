using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using NitroControl.Hardware.Models;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace NitroControl_App.Controls;

public sealed partial class FanCurveEditor : UserControl
{
    public static readonly DependencyProperty CurveProperty =
        DependencyProperty.Register(nameof(Curve), typeof(FanCurve), typeof(FanCurveEditor), new PropertyMetadata(null, OnCurveChanged));

    public FanCurve Curve
    {
        get => (FanCurve)GetValue(CurveProperty);
        set => SetValue(CurveProperty, value);
    }

    private readonly List<Ellipse> _points = new();
    private Ellipse? _draggingPoint;
    private FanCurveNode? _draggingNode;

    public FanCurveEditor()
    {
        this.InitializeComponent();
        this.SizeChanged += FanCurveEditor_SizeChanged;
    }

    private static void OnCurveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FanCurveEditor editor)
        {
            editor.InitializeCurve();
        }
    }

    private void FanCurveEditor_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        DrawCurve();
    }

    private void InitializeCurve()
    {
        if (Curve == null) return;

        // Ensure we have some default points if empty
        if (Curve.Nodes.Count == 0)
        {
            Curve.Nodes.Add(new FanCurveNode { Temperature = 40, SpeedPercent = 30 });
            Curve.Nodes.Add(new FanCurveNode { Temperature = 60, SpeedPercent = 50 });
            Curve.Nodes.Add(new FanCurveNode { Temperature = 80, SpeedPercent = 80 });
            Curve.Nodes.Add(new FanCurveNode { Temperature = 90, SpeedPercent = 100 });
        }

        DrawCurve();
    }

    public event System.EventHandler CurveChanged;

    private void DrawCurve()
    {
        if (Curve == null || DrawingCanvas.ActualWidth == 0) return;

        DrawingCanvas.Children.Clear();
        _points.Clear();

        var polyline = new Polyline
        {
            Stroke = (Brush)Application.Current.Resources["AccentTextFillColorPrimaryBrush"],
            StrokeThickness = 3
        };

        var orderedNodes = Curve.Nodes.OrderBy(n => n.Temperature).ToList();
        
        // Draw grid lines and labels
        for(int i = 0; i <= 10; i++)
        {
            var yLine = new Line 
            { 
                X1 = 0, X2 = DrawingCanvas.ActualWidth, 
                Y1 = i * (DrawingCanvas.ActualHeight / 10), Y2 = i * (DrawingCanvas.ActualHeight / 10),
                Stroke = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"], 
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 4, 4 }
            };
            DrawingCanvas.Children.Add(yLine);
            
            // Y Axis Label (Speed)
            if (i % 2 == 0)
            {
                var yLabel = new TextBlock 
                {
                    Text = (100 - i * 10).ToString(),
                    FontSize = 10,
                    Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
                };
                Canvas.SetLeft(yLabel, -22);
                Canvas.SetTop(yLabel, i * (DrawingCanvas.ActualHeight / 10) - 8);
                DrawingCanvas.Children.Add(yLabel);
            }

            var xLine = new Line 
            { 
                X1 = i * (DrawingCanvas.ActualWidth / 10), X2 = i * (DrawingCanvas.ActualWidth / 10), 
                Y1 = 0, Y2 = DrawingCanvas.ActualHeight,
                Stroke = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"], 
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 4, 4 }
            };
            DrawingCanvas.Children.Add(xLine);

            // X Axis Label (Temp)
            if (i % 2 == 0)
            {
                var xLabel = new TextBlock 
                {
                    Text = (i * 10).ToString(),
                    FontSize = 10,
                    Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
                };
                Canvas.SetLeft(xLabel, i * (DrawingCanvas.ActualWidth / 10) - 5);
                Canvas.SetTop(xLabel, DrawingCanvas.ActualHeight + 5);
                DrawingCanvas.Children.Add(xLabel);
            }
        }

        foreach (var node in orderedNodes)
        {
            double x = (node.Temperature / 100.0) * DrawingCanvas.ActualWidth;
            double y = DrawingCanvas.ActualHeight - ((node.SpeedPercent / 100.0) * DrawingCanvas.ActualHeight);

            polyline.Points.Add(new Point(x, y));

            var ellipse = new Ellipse
            {
                Width = 16,
                Height = 16,
                Fill = (Brush)Application.Current.Resources["AccentFillColorDefaultBrush"],
                Stroke = (Brush)Application.Current.Resources["SolidBackgroundFillColorBaseBrush"],
                StrokeThickness = 2,
                Tag = node,
                IsHitTestVisible = true
            };
            
            ellipse.PointerPressed += Ellipse_PointerPressed;
            ellipse.RightTapped += Ellipse_RightTapped;

            Canvas.SetLeft(ellipse, x - 8);
            Canvas.SetTop(ellipse, y - 8);

            _points.Add(ellipse);

            // Add value label
            var valueLabel = new TextBlock
            {
                Text = $"{node.Temperature}°C\n{node.SpeedPercent}%",
                FontSize = 10,
                Foreground = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"],
                TextAlignment = TextAlignment.Center
            };
            Canvas.SetLeft(valueLabel, x - 15);
            Canvas.SetTop(valueLabel, y - 35);
            DrawingCanvas.Children.Add(valueLabel);
        }

        DrawingCanvas.Children.Add(polyline);
        foreach (var p in _points)
        {
            DrawingCanvas.Children.Add(p);
        }

        CurveChanged?.Invoke(this, System.EventArgs.Empty);
    }

    private void Ellipse_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Ellipse ellipse && ellipse.Tag is FanCurveNode node)
        {
            _draggingPoint = ellipse;
            _draggingNode = node;
            DrawingCanvas.CapturePointer(e.Pointer);
            e.Handled = true;
        }
    }

    private void DrawingCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_draggingPoint != null)
        {
            DrawingCanvas.ReleasePointerCapture(e.Pointer);
            _draggingPoint = null;
            _draggingNode = null;
            e.Handled = true;
        }
    }

    private void DrawingCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_draggingPoint != null && _draggingNode != null)
        {
            var pos = e.GetCurrentPoint(DrawingCanvas).Position;
            
            double x = pos.X;
            double y = pos.Y;

            // Clamp
            if (x < 0) x = 0;
            if (x > DrawingCanvas.ActualWidth) x = DrawingCanvas.ActualWidth;
            if (y < 0) y = 0;
            if (y > DrawingCanvas.ActualHeight) y = DrawingCanvas.ActualHeight;

            // Constrain X based on neighbors
            var orderedNodes = Curve.Nodes.OrderBy(n => n.Temperature).ToList();
            int index = orderedNodes.IndexOf(_draggingNode);
            
            double minX = 0;
            double maxX = DrawingCanvas.ActualWidth;

            if (index > 0)
                minX = (orderedNodes[index - 1].Temperature / 100.0) * DrawingCanvas.ActualWidth + 8; // Small buffer
            if (index < orderedNodes.Count - 1)
                maxX = (orderedNodes[index + 1].Temperature / 100.0) * DrawingCanvas.ActualWidth - 8;
            
            if (x < minX) x = minX;
            if (x > maxX) x = maxX;

            int temp = (int)((x / DrawingCanvas.ActualWidth) * 100);
            int speed = (int)(100 - (y / DrawingCanvas.ActualHeight) * 100);

            _draggingNode.Temperature = temp;
            _draggingNode.SpeedPercent = speed;

            DrawCurve();
        }
    }

    private void Ellipse_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (Curve.Nodes.Count <= 2) return; // Need at least 2 points
        
        if (sender is Ellipse ellipse && ellipse.Tag is FanCurveNode node)
        {
            Curve.Nodes.Remove(node);
            DrawCurve();
            e.Handled = true;
        }
    }

    private void DrawingCanvas_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        var pos = e.GetPosition(DrawingCanvas);
        int temp = (int)((pos.X / DrawingCanvas.ActualWidth) * 100);
        int speed = (int)(100 - (pos.Y / DrawingCanvas.ActualHeight) * 100);
        
        // Clamp
        if (temp < 0) temp = 0; if (temp > 100) temp = 100;
        if (speed < 0) speed = 0; if (speed > 100) speed = 100;
        
        Curve.Nodes.Add(new FanCurveNode { Temperature = temp, SpeedPercent = speed });
        DrawCurve();
    }
}
