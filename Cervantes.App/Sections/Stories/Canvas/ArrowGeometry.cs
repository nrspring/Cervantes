using Avalonia;
using Avalonia.Layout;
using Avalonia.Media;
using Cervantes.Data.Support.Constants;
using Cervantes.Services.Support;

namespace Cervantes.App.Sections.Stories.Canvas;

/// <summary>
/// An arrow ready to draw: its curve, its head, its half way point and the area it can reach. A steep one runs more
/// up and down than across.
/// </summary>
public record ArrowShape(Geometry Line, Geometry Head, Point Middle, Rect Extent, bool Steep)
{
    /// <summary>The room a warning beside an arrow is given; it takes as much of it as it needs.</summary>
    public const double WARNING_WIDTH = 260;

    // Beside a steep arrow and above a flat one: clear of the line, and of the button on a picked arrow.
    public double WarningLeft => Steep ? Middle.X + 16 : Middle.X - WARNING_WIDTH / 2;
    public double WarningTop => Steep ? Middle.Y - 13 : Middle.Y - 42;
    public HorizontalAlignment WarningAlignment => Steep ? HorizontalAlignment.Left : HorizontalAlignment.Center;
}

/// <summary>Where the anchors are on a card, and the curve from one point to another. All in board coordinates.</summary>
public static class ArrowGeometry
{
    private const double HEAD_LENGTH = 10;
    private const double HEAD_WIDTH = 10;

    // How far the curve runs straight out of an edge before it turns: more the further apart the ends are.
    private const double SHORTEST_REACH = 30;
    private const double LONGEST_REACH = 120;

    // How far past the board's top and left edges a curve may bow. The view leaves a little more room than this there;
    // anything further would be cut off, as the canvas cannot be scrolled up or left of its corner.
    private const double OVERHANG = 6;

    /// <summary>The anchor's place on a card, as big as it is shown.</summary>
    public static Point Anchor(ICanvasCard card, int anchor) => Anchor(card.Left, card.Top, card.Width, card.Height, anchor);

    /// <summary>
    /// The anchor's place on a card whose top left corner is at <paramref name="left"/>, <paramref name="top"/> and
    /// which is <paramref name="width"/> by <paramref name="height"/>.
    /// </summary>
    public static Point Anchor(double left, double top, double width, double height, int anchor)
    {
        // A quarter, a half and three quarters of the way along the edge.
        var along = (anchor % AnchorConstants.PER_SIDE + 1.0) / (AnchorConstants.PER_SIDE + 1);

        return (anchor / AnchorConstants.PER_SIDE) switch
        {
            0 => new Point(left + width * along, top),
            1 => new Point(left + width, top + height * along),
            2 => new Point(left + width * along, top + height),
            _ => new Point(left, top + height * along)
        };
    }

    /// <summary>The direction pointing away from the card at that anchor, one unit long.</summary>
    public static Point Outward(int anchor) => (anchor / AnchorConstants.PER_SIDE) switch
    {
        0 => new Point(0, -1),
        1 => new Point(1, 0),
        2 => new Point(0, 1),
        _ => new Point(-1, 0)
    };

    /// <summary>
    /// A curve that leaves <paramref name="from"/> heading away from its card and arrives at <paramref name="to"/>
    /// pointing into the other one. Pass no direction for an end that is not on a card yet.
    /// </summary>
    public static ArrowShape Between(Point from, Point fromOutward, Point to, Point? toOutward)
    {
        var reach = Math.Clamp(Length(to - from) * 0.45, SHORTEST_REACH, LONGEST_REACH);
        var firstPull = OnBoard(from + fromOutward * reach);

        // A loose end faces back along the way the curve is coming.
        var back = toOutward ?? Unit(firstPull - to, fromOutward);
        var secondPull = OnBoard(to + back * (toOutward is null ? reach * 0.5 : reach));

        // The line stops inside the head, so that its end does not show past the point.
        var end = to + back * (HEAD_LENGTH - 1);

        var line = new StreamGeometry();
        using (var context = line.Open())
        {
            context.BeginFigure(from, false);
            context.CubicBezierTo(firstPull, secondPull, end);
            context.EndFigure(false);
        }

        var neck = to + back * HEAD_LENGTH;
        var side = new Point(-back.Y, back.X) * (HEAD_WIDTH / 2);
        var head = new StreamGeometry();
        using (var context = head.Open())
        {
            context.BeginFigure(to, true);
            context.LineTo(neck + side);
            context.LineTo(neck - side);
            context.EndFigure(true);
        }

        var middle = (from + firstPull * 3 + secondPull * 3 + end) * 0.125;

        // The curve stays within the points that shape it.
        var extent = new Rect(from, to).Union(new Rect(firstPull, secondPull));

        return new ArrowShape(line, head, middle, extent, Math.Abs(to.Y - from.Y) > Math.Abs(to.X - from.X));
    }

    public static double Length(Point vector) => Math.Sqrt(vector.X * vector.X + vector.Y * vector.Y);

    private static Point OnBoard(Point point) => new(Math.Max(-OVERHANG, point.X), Math.Max(-OVERHANG, point.Y));

    private static Point Unit(Point vector, Point otherwise)
    {
        var length = Length(vector);
        return length < 0.001 ? otherwise : vector * (1 / length);
    }
}
