using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Ispvu.Desktop;

public sealed class SpeedChart : Control
{
    private IReadOnlyList<double> _values = Array.Empty<double>();
    private double _goal = 80;

    public IReadOnlyList<double> Values
    {
        get => _values;
        set { _values = value; InvalidateVisual(); }
    }

    public double Goal
    {
        get => _goal;
        set { _goal = value; InvalidateVisual(); }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 10 || height <= 10) return;

        var gridPen = new Pen(new SolidColorBrush(Color.Parse("#1B2B26")), 1);
        for (var i = 0; i <= 4; i++)
        {
            var y = height * i / 4;
            context.DrawLine(gridPen, new Point(0, y), new Point(width, y));
        }

        var values = _values;
        if (values.Count == 0) return;
        var max = Math.Max(values.Max() * 1.15, Math.Max(_goal * 1.15, 10));
        var goalY = height - (_goal / max * height);
        context.DrawLine(new Pen(new SolidColorBrush(Color.Parse("#55675F")), 1, dashStyle: DashStyle.Dash), new Point(0, goalY), new Point(width, goalY));

        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            for (var i = 0; i < values.Count; i++)
            {
                var x = values.Count == 1 ? width / 2 : i * width / (values.Count - 1);
                var y = height - values[i] / max * height;
                if (i == 0) stream.BeginFigure(new Point(x, y), false);
                else stream.LineTo(new Point(x, y));
            }
        }
        context.DrawGeometry(null, new Pen(new SolidColorBrush(Color.Parse("#55E89F")), 2.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geometry);

        for (var i = 0; i < values.Count; i++)
        {
            var x = values.Count == 1 ? width / 2 : i * width / (values.Count - 1);
            var y = height - values[i] / max * height;
            context.DrawEllipse(new SolidColorBrush(Color.Parse("#07100E")), new Pen(new SolidColorBrush(Color.Parse("#55E89F")), 2), new Point(x, y), 3.5, 3.5);
        }
    }
}
