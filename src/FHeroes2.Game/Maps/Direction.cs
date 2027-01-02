namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Direction::</c> (fheroes2 <c>src/fheroes2/heroes/direction.h:31-89</c>,
/// <c>direction.cpp:26-213</c>): the eight map directions, their bit masks and the small
/// helpers. The C# values keep the reference <c>Direction::</c> enum layout.
/// </summary>
public static class Direction
{
    public const int UNKNOWN = 0x0000;
    public const int TOP_LEFT = 0x0001;
    public const int TOP = 0x0002;
    public const int TOP_RIGHT = 0x0004;
    public const int RIGHT = 0x0008;
    public const int BOTTOM_RIGHT = 0x0010;
    public const int BOTTOM = 0x0020;
    public const int BOTTOM_LEFT = 0x0040;
    public const int LEFT = 0x0080;
    public const int CENTER = 0x0100;

    /// <summary><c>Direction::allNeighboringDirections</c> (direction.h:53).</summary>
    public static readonly int[] AllNeighboringDirections = [TOP_LEFT, TOP, TOP_RIGHT, RIGHT, BOTTOM_RIGHT, BOTTOM, BOTTOM_LEFT, LEFT];

    // The DIRECTION_*_ macro masks of direction.h:61-79.
    public const int TOP_ROW = TOP_LEFT | TOP | TOP_RIGHT;
    public const int BOTTOM_ROW = BOTTOM_LEFT | BOTTOM | BOTTOM_RIGHT;
    public const int CENTER_ROW = LEFT | CENTER | RIGHT;
    public const int LEFT_COL = TOP_LEFT | LEFT | BOTTOM_LEFT;
    public const int CENTER_COL = TOP | CENTER | BOTTOM;
    public const int RIGHT_COL = TOP_RIGHT | RIGHT | BOTTOM_RIGHT;
    public const int ALL = TOP_ROW | BOTTOM_ROW | CENTER_ROW;
    public const int AROUND = TOP_ROW | BOTTOM_ROW | LEFT | RIGHT;

    public const int TOP_RIGHT_CORNER = TOP | TOP_RIGHT | RIGHT;
    public const int TOP_LEFT_CORNER = TOP | TOP_LEFT | LEFT;
    public const int BOTTOM_RIGHT_CORNER = BOTTOM | BOTTOM_RIGHT | RIGHT;
    public const int BOTTOM_LEFT_CORNER = BOTTOM | BOTTOM_LEFT | LEFT;
    public const int ALL_CORNERS = TOP_RIGHT | BOTTOM_RIGHT | BOTTOM_LEFT | TOP_LEFT;

    /// <summary><c>Direction::String</c> (direction.cpp:26-67).</summary>
    public static string String(int direct)
    {
        string temp = string.Empty;
        if ((direct & CENTER) != 0)
        {
            temp += "center, ";
        }

        if ((direct & TOP) != 0)
        {
            temp += "top, ";
        }

        if ((direct & TOP_RIGHT) != 0)
        {
            temp += "top-right, ";
        }

        if ((direct & RIGHT) != 0)
        {
            temp += "right, ";
        }

        if ((direct & BOTTOM_RIGHT) != 0)
        {
            temp += "bottom-right, ";
        }

        if ((direct & BOTTOM) != 0)
        {
            temp += "bottom, ";
        }

        if ((direct & BOTTOM_LEFT) != 0)
        {
            temp += "bottom-left, ";
        }

        if ((direct & LEFT) != 0)
        {
            temp += "left, ";
        }

        if ((direct & TOP_LEFT) != 0)
        {
            temp += "top-left, ";
        }

        if (temp.Length > 0 && temp[^1] == ' ')
        {
            temp = temp[..^1];
        }

        if (temp.Length > 0 && temp[^1] == ',')
        {
            temp = temp[..^1];
        }

        return temp.Length == 0 ? "unknown" : temp;
    }

    /// <summary><c>Direction::isDiagonal</c> (direction.cpp:69-72).</summary>
    public static bool IsDiagonal(int direction) => (direction & ALL_CORNERS) != 0;

    /// <summary><c>Direction::ShortDistanceClockWise</c> (direction.cpp:74-185).</summary>
    public static bool ShortDistanceClockWise(int from, int to) => from switch
    {
        TOP => to is TOP_RIGHT or RIGHT or BOTTOM_RIGHT or BOTTOM,
        TOP_RIGHT => to is RIGHT or BOTTOM_RIGHT or BOTTOM or BOTTOM_LEFT,
        RIGHT => to is BOTTOM_RIGHT or BOTTOM or BOTTOM_LEFT or LEFT,
        BOTTOM_RIGHT => to is BOTTOM or BOTTOM_LEFT or LEFT or TOP_LEFT,
        BOTTOM => to is BOTTOM_LEFT or LEFT or TOP_LEFT or TOP,
        BOTTOM_LEFT => to is LEFT or TOP_LEFT or TOP or TOP_RIGHT,
        LEFT => to is TOP_LEFT or TOP or TOP_RIGHT or RIGHT,
        TOP_LEFT => to is TOP or TOP_RIGHT or RIGHT or BOTTOM_RIGHT,
        _ => false,
    };

    /// <summary><c>Direction::Reflect</c> (direction.cpp:187-213).</summary>
    public static int Reflect(int direct) => direct switch
    {
        TOP_LEFT => BOTTOM_RIGHT,
        TOP => BOTTOM,
        TOP_RIGHT => BOTTOM_LEFT,
        RIGHT => LEFT,
        BOTTOM_RIGHT => TOP_LEFT,
        BOTTOM => TOP,
        BOTTOM_LEFT => TOP_RIGHT,
        LEFT => RIGHT,
        CENTER => CENTER,
        _ => UNKNOWN,
    };
}
