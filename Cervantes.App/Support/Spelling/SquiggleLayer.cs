using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Cervantes.App.Support.Spelling;

/// <summary>The wavy lines under misspelled words. It lies over the text and scrolls with it.</summary>
public class SquiggleLayer : Control
{
    private const double STEP = 2.5;
    private const double HEIGHT = 2.5;

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<SquiggleLayer, IBrush?>(nameof(Stroke));

    private IReadOnlyList<Rect> _lines = [];

    static SquiggleLayer()
    {
        IsHitTestVisibleProperty.OverrideDefaultValue<SquiggleLayer>(false);
        AffectsRender<SquiggleLayer>(StrokeProperty);
    }

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    /// <summary>Where the lines go: each as wide as what it marks, its top where the line's waves begin.</summary>
    public IReadOnlyList<Rect> Lines
    {
        get => _lines;
        set
        {
            _lines = value;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        if (_lines.Count == 0 || Stroke is null)
            return;

        var waves = new StreamGeometry();
        using (var path = waves.Open())
        {
            foreach (var line in _lines)
            {
                path.BeginFigure(new Point(line.Left, line.Top + HEIGHT), false);
                var up = true;
                for (var x = line.Left + STEP; x < line.Right + STEP; x += STEP, up = !up)
                    path.LineTo(new Point(Math.Min(x, line.Right), up ? line.Top : line.Top + HEIGHT));
                path.EndFigure(false);
            }
        }

        context.DrawGeometry(null, new Pen(Stroke, 1), waves);
    }
}
