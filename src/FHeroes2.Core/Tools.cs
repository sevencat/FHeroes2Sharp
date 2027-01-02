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
}
