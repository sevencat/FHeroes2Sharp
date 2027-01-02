namespace FHeroes2.Core;

/// <summary>
/// Small engine tools (fheroes2 <c>src/engine/tools.h</c>) used by the game layer.
/// </summary>
public static class Tools
{
    /// <summary>
    /// <c>CountBits( uint32_t )</c> (tools.h:66-81): the number of set bits in
    /// <paramref name="val"/> using Brian Kernighan's algorithm.
    /// </summary>
    public static int CountBits(uint val)
    {
        int result = 0;
        while (val != 0)
        {
            val &= val - 1;
            ++result;
        }

        return result;
    }

    /// <summary>
    /// <c>fheroes2::appendModifierToString( std::string &amp; str, const int mod )</c>
    /// (tools.cpp:168-179): appends <c>" +N"</c> for a positive modifier and <c>" -N"</c> for a
    /// negative one.
    /// </summary>
    public static void AppendModifierToString(ref string? str, int mod)
    {
        str ??= string.Empty;

        if (mod < 0)
        {
            // The minus sign is already present.
            str += " ";
        }
        else if (mod > 0)
        {
            str += " +";
        }

        str += mod.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
