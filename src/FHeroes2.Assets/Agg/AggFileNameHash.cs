namespace FHeroes2.Assets.Agg;

/// <summary>
/// The 32 bit file name hash stored for every entry of an AGG archive. It is a one to one port of
/// <c>calculateAggFilenameHash</c> in fheroes2 <c>src/engine/agg_file.cpp</c> (lines 88-101).
/// </summary>
/// <remarks>
/// The name is walked from the last character to the first (agg_file.cpp:93),
/// every ASCII letter is upper cased (line 94), the running hash is rotated left by five bits
/// (line 96) and a running sum of the character codes is added to it (lines 98-99).
/// The function is used by <see cref="AssetArchive"/> to validate that an archive matches
/// its name table.
/// </remarks>
public static class AggFileNameHash
{
    /// <summary>Computes the hash of <paramref name="name"/>. Port of agg_file.cpp:88.</summary>
    public static uint Compute(ReadOnlySpan<char> name)
    {
        // agg_file.cpp:90-91: uint32_t hash = 0; uint32_t sum = 0;
        uint hash = 0;
        uint sum = 0;

        for (int i = name.Length - 1; i >= 0; --i)
        {
            byte c = ToUpperAscii((byte)name[i]);

            hash = (hash << 5) + (hash >> 25);

            sum += c;
            hash += sum + c;
        }

        return hash;
    }

    /// <summary>Computes the hash of an ASCII name held as bytes.</summary>
    public static uint Compute(ReadOnlySpan<byte> name)
    {
        uint hash = 0;
        uint sum = 0;

        for (int i = name.Length - 1; i >= 0; --i)
        {
            byte c = ToUpperAscii(name[i]);

            hash = (hash << 5) + (hash >> 25);

            sum += c;
            hash += sum + c;
        }

        return hash;
    }

    /// <summary>
    /// Upper cases an ASCII letter the way the C locale of <c>std::toupper</c> does: only
    /// <c>a..z</c> change, every other byte stays as it is.
    /// </summary>
    private static byte ToUpperAscii(byte value) =>
        value is >= (byte)'a' and <= (byte)'z' ? (byte)(value - ('a' - 'A')) : value;
}
