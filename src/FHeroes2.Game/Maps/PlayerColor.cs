namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>PlayerColor</c> (<c>src/fheroes2/kingdom/color.h:52-61</c>). The values are bit flags of the
/// <c>PlayerColorsSet</c> mask and are used by the map format, so the order must not change.
/// </summary>
public enum PlayerColor : byte
{
    NONE = 0x00,
    BLUE = 0x01,
    GREEN = 0x02,
    RED = 0x04,
    YELLOW = 0x08,
    ORANGE = 0x10,
    PURPLE = 0x20,
    UNUSED = 0x80,
}

/// <summary>
/// The <c>PlayerColorsSet</c> mask helpers and the <c>Color::</c> namespace of
/// <c>src/fheroes2/kingdom/color.cpp:51-170</c>.
/// </summary>
public static class PlayerColors
{
    /// <summary><c>Color::allPlayerColors()</c> (color.h:104-107): the six playable colours.</summary>
    public const int All = (int)(PlayerColor.BLUE | PlayerColor.GREEN | PlayerColor.RED | PlayerColor.YELLOW | PlayerColor.ORANGE | PlayerColor.PURPLE);

    /// <summary><c>PlayerColorsVector</c> (color.cpp:51-73): the colours of <paramref name="colors"/> in canonical order.</summary>
    public static List<PlayerColor> ToList(int colors)
    {
        List<PlayerColor> result = new(6);
        if ((colors & (int)PlayerColor.BLUE) != 0)
        {
            result.Add(PlayerColor.BLUE);
        }

        if ((colors & (int)PlayerColor.GREEN) != 0)
        {
            result.Add(PlayerColor.GREEN);
        }

        if ((colors & (int)PlayerColor.RED) != 0)
        {
            result.Add(PlayerColor.RED);
        }

        if ((colors & (int)PlayerColor.YELLOW) != 0)
        {
            result.Add(PlayerColor.YELLOW);
        }

        if ((colors & (int)PlayerColor.ORANGE) != 0)
        {
            result.Add(PlayerColor.ORANGE);
        }

        if ((colors & (int)PlayerColor.PURPLE) != 0)
        {
            result.Add(PlayerColor.PURPLE);
        }

        return result;
    }

    /// <summary><c>Color::Count( colors )</c> (color.h:112-115): number of playable colours in the mask.</summary>
    public static int Count(int colors) => System.Numerics.BitOperations.PopCount((uint)(colors & All));

    /// <summary><c>Color::GetFirst( colors )</c> (color.cpp:125-147).</summary>
    public static PlayerColor GetFirst(int colors)
    {
        if ((colors & (int)PlayerColor.BLUE) != 0)
        {
            return PlayerColor.BLUE;
        }

        if ((colors & (int)PlayerColor.GREEN) != 0)
        {
            return PlayerColor.GREEN;
        }

        if ((colors & (int)PlayerColor.RED) != 0)
        {
            return PlayerColor.RED;
        }

        if ((colors & (int)PlayerColor.YELLOW) != 0)
        {
            return PlayerColor.YELLOW;
        }

        if ((colors & (int)PlayerColor.ORANGE) != 0)
        {
            return PlayerColor.ORANGE;
        }

        if ((colors & (int)PlayerColor.PURPLE) != 0)
        {
            return PlayerColor.PURPLE;
        }

        return PlayerColor.NONE;
    }

    /// <summary><c>Color::GetIndex( color )</c> (color.cpp:102-123).</summary>
    public static int GetIndex(PlayerColor color) => color switch
    {
        PlayerColor.BLUE => 0,
        PlayerColor.GREEN => 1,
        PlayerColor.RED => 2,
        PlayerColor.YELLOW => 3,
        PlayerColor.ORANGE => 4,
        PlayerColor.PURPLE => 5,
        _ => 6,
    };

    /// <summary><c>Color::IndexToColor( index )</c> (color.cpp:149-169).</summary>
    public static PlayerColor IndexToColor(int index) => index switch
    {
        0 => PlayerColor.BLUE,
        1 => PlayerColor.GREEN,
        2 => PlayerColor.RED,
        3 => PlayerColor.YELLOW,
        4 => PlayerColor.ORANGE,
        5 => PlayerColor.PURPLE,
        _ => PlayerColor.NONE,
    };
}
