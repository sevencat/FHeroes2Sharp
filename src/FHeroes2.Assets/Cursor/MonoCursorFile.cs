using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Cursor;

/// <summary>
/// Decoder for the monochrome cursor bitmaps stored in the AGG archives
/// (<c>ADVMBWnn.BMP</c>, <c>CMSEBWnn.BMP</c>, <c>SPELBWnn.BMP</c>). It is a one to one port of
/// <c>fheroes2::decodeBMPFile</c> in fheroes2 <c>src/engine/image_tool.cpp</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>fheroes2::decodeBMPFile</c> (image_tool.cpp:438-477).
/// </para>
/// <para>
/// These archive entries are not Windows bitmaps: a 6 byte header (black color index, a skipped
/// byte, little-endian uint16 width and height) is followed by <c>width * height</c> one byte
/// codes. <c>1</c> is a white pixel (palette index 11, transform 0), <c>2</c> is a black pixel
/// (palette index from the header, transform 0) and everything else is transparent (transform 1).
/// </para>
/// </remarks>
public static class MonoCursorFile
{
    /// <summary>Palette index of a white cursor pixel, <c>whiteColor = 11</c> (image_tool.cpp:447).</summary>
    public const byte WhiteColor = 11;

    /// <summary>Size of the cursor header (image_tool.cpp:444).</summary>
    public const int HeaderSize = 6;

    /// <summary>
    /// Decodes a monochrome cursor entry, the body of <c>decodeBMPFile</c>
    /// (image_tool.cpp:438-477).
    /// </summary>
    /// <returns>The cursor sprite with a transform layer, or <see langword="null"/> when the
    /// entry is not a valid monochrome cursor (<c>data.size() &lt; 6</c> or
    /// <c>size != 6 + width * height</c>, image_tool.cpp:441-455).</returns>
    public static Sprite? TryDecode(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize)
        {
            // image_tool.cpp:441-444: an invalid BMP file.
            return null;
        }

        // image_tool.cpp:446-447: get() blackColor, get() skipped byte.
        byte blackColor = data[0];
        const byte whiteColor = WhiteColor;

        // image_tool.cpp:452-453: width = getLE16(), height = getLE16().
        int width = ReadUInt16(data, 2);
        int height = ReadUInt16(data, 4);

        // image_tool.cpp:451-455: the entry must be exactly the header plus the pixels.
        if ((long)HeaderSize + ((long)width * height) != data.Length)
        {
            return null;
        }

        // image_tool.cpp:457: Sprite output( width, height ).
        Sprite output = new(width, height);

        PixelBuffer image = output.Image;
        byte[] transform = output.Transform!;
        int pixelCount = width * height;

        // image_tool.cpp:460-475: 1 = white, 2 = black, everything else transparent (skip).
        for (int index = 0; index < pixelCount; ++index)
        {
            byte value = data[HeaderSize + index];
            if (value == 1)
            {
                image.Pixels[index] = whiteColor;
                transform[index] = 0;
            }
            else if (value == 2)
            {
                image.Pixels[index] = blackColor;
                transform[index] = 0;
            }
            else
            {
                transform[index] = 1;
            }
        }

        return output;
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset) =>
        (ushort)(data[offset] | (data[offset + 1] << 8));
}
