using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Cervantes.Data.Support.Constants;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The anchors around a card, three to an edge, laid over it and following its size. Only the dots themselves take the
/// pointer.
/// </summary>
public class AnchorRing : Avalonia.Controls.Canvas
{
    public AnchorRing()
    {
        for (var anchor = 0; anchor < AnchorConstants.COUNT; anchor++)
            Children.Add(new AnchorDot(anchor));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (child is not AnchorDot dot)
                continue;

            var at = ArrowGeometry.Anchor(0, 0, finalSize.Width, finalSize.Height, dot.Anchor);
            SetLeft(dot, at.X - AnchorDot.SIZE / 2);
            SetTop(dot, at.Y - AnchorDot.SIZE / 2);
        }

        return base.ArrangeOverride(finalSize);
    }
}

/// <summary>One anchor: a small mark inside a larger area that is easier to hit.</summary>
public class AnchorDot : Border
{
    public const double SIZE = 14;

    public AnchorDot(int anchor)
    {
        Anchor = anchor;
        Width = SIZE;
        Height = SIZE;
        Background = Brushes.Transparent;
        Cursor = new Cursor(StandardCursorType.Cross);
        Classes.Add("AnchorDot");
        Child = new Ellipse
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    public int Anchor { get; }

    // Styled as a Border: a style selector matches the exact type.
    protected override Type StyleKeyOverride => typeof(Border);
}
