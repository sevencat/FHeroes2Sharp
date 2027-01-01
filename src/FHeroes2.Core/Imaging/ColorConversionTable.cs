using System.IO.Compression;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// RGB to palette index conversion table, the equivalent of the <c>rgbConversion</c> literal and
/// <c>getColorConversionTable</c> of fheroes2 <c>src/engine/image_color_conversion.cpp</c>
/// (lines 25-1372) and <c>GetPALColorId</c> (<c>src/engine/image.cpp:419-438</c>).
/// </summary>
/// <remarks>
/// The reference stores the 64x64x64 table (262144 bytes) as a zlib stream of 31810 bytes; the
/// same stream is embedded here and inflated on first use, exactly like the reference inflates
/// it. <c>GetColorId</c> (image.cpp:2660-2663) divides the 8 bit components by 4 and looks the
/// index up with <c>red + ( green &lt;&lt; 6 ) + ( blue &lt;&lt; 12 )</c>.
/// </remarks>
public static class ColorConversionTable
{
    /// <summary>Size of one dimension of the table (64), <c>originalSize = 64 * 64 * 64</c>.</summary>
    public const int OriginalSize = 64 * 64 * 64;

    private static byte[]? _table;

    private static ReadOnlySpan<byte> Table
    {
        get
        {
            if (_table is null)
            {
                _table = Inflate();
            }

            return _table;
        }
    }

    /// <summary>
    /// <c>GetColorId( red, green, blue )</c> (image.cpp:2660-2663): <c>GetPALColorId( red / 4,
    /// green / 4, blue / 4 )</c>.
    /// </summary>
    public static byte GetColorId(byte red, byte green, byte blue) =>
        GetPalColorId((byte)(red / 4), (byte)(green / 4), (byte)(blue / 4));

    /// <summary>
    /// <c>GetPALColorId( red, green, blue )</c> (image.cpp:419-438): the 6 bit components index the
    /// 64x64x64 table.
    /// </summary>
    public static byte GetPalColorId(byte red, byte green, byte blue) =>
        Table[red + (green << 6) + (blue << 12)];

    private static byte[] Inflate()
    {
        byte[] compressed = Convert.FromBase64String(Data);
        byte[] output = new byte[OriginalSize];
        using MemoryStream stream = new(compressed);
        using ZLibStream inflater = new(stream, CompressionMode.Decompress);
        int read = 0;
        while (read < output.Length)
        {
            int count = inflater.Read(output, read, output.Length - read);
            if (count == 0)
            {
                break;
            }

            read += count;
        }

        if (read != output.Length)
        {
            throw new InvalidDataException("The embedded RGB conversion table is truncated.");
        }

        return output;
    }

    private const string Data =
        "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";
}
