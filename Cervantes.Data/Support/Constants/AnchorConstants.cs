namespace Cervantes.Data.Support.Constants;

/// <summary>
/// The points on a canvas card where an arrow can start or end: three along each edge. An anchor is stored as
/// <c>side * PER_SIDE + position</c>, the sides being top, right, bottom and left, and the position counting from the
/// left or the top.
/// </summary>
public static class AnchorConstants
{
    public const int PER_SIDE = 3;
    public const int SIDES = 4;
    public const int COUNT = SIDES * PER_SIDE;
}
