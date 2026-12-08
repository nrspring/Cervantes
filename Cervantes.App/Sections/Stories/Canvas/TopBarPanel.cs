using Avalonia;
using Avalonia.Controls;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// The canvas's top bar. It takes two children: the buttons at the left, and the menu. The menu sits in the middle,
/// moved over if the buttons need the room; where there is not room for both, the buttons go underneath.
/// </summary>
public class TopBarPanel : Panel
{
    private const double GAP = 8;

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
            child.Measure(Size.Infinity);

        var side = Children[0].DesiredSize;
        var menu = Children[1].DesiredSize;
        var width = double.IsInfinity(availableSize.Width) ? side.Width + GAP + menu.Width : availableSize.Width;

        var height = Stacked(width) ? menu.Height + GAP + side.Height : Math.Max(side.Height, menu.Height);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var side = Children[0].DesiredSize;
        var menu = Children[1].DesiredSize;
        var centred = Math.Max(0, (finalSize.Width - menu.Width) / 2);

        if (Stacked(finalSize.Width))
        {
            Children[1].Arrange(new Rect(centred, 0, menu.Width, menu.Height));
            Children[0].Arrange(new Rect(0, menu.Height + GAP, side.Width, side.Height));
        }
        else
        {
            var left = side.Width == 0 ? centred : Math.Max(centred, side.Width + GAP);
            Children[1].Arrange(new Rect(left, (finalSize.Height - menu.Height) / 2, menu.Width, menu.Height));
            Children[0].Arrange(new Rect(0, (finalSize.Height - side.Height) / 2, side.Width, side.Height));
        }

        return finalSize;
    }

    private bool Stacked(double width) =>
        Children[0].DesiredSize.Width > 0 && Children[0].DesiredSize.Width + GAP + Children[1].DesiredSize.Width > width;
}
