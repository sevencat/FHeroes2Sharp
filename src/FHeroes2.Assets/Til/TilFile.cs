using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Til;

/// <summary>
/// A decoded TIL archive entry: the tile grid of the adventure map terrain. It is the counterpart
/// of <c>fheroes2::decodeTILImages</c> and <c>GetMaximumTILIndex</c> in fheroes2.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>decodeTILImages</c> (<c>src/engine/image_tool.cpp:422-437</c>) and the file header
/// parse of <c>GetMaximumTILIndex</c> (<c>src/fheroes2/game/game_assets.cpp:5825-5870</c>); the
/// header size is <c>headerSize = 6</c> (game_assets.cpp:69).
/// </para>
/// <para>
/// Layout of a TIL entry:
/// <code>
/// uint16        tile count
/// uint16        tile width
/// uint16        tile height
/// count * w * h raw indexed pixels, one tile after the other
/// </code>
/// </para>
/// </remarks>
public sealed class TilFile
{
    /// <summary>Size of the file header: <c>headerSize = 6</c> (game_assets.cpp:69).</summary>
    public const int HeaderSize = 6;

    private readonly Sprite[] _images;

    private TilFile(int width, int height, Sprite[] images)
    {
        Width = width;
        Height = height;
        _images = images;
    }

    /// <summary>Width of one tile in pixels.</summary>
    public int Width { get; }

    /// <summary>Height of one tile in pixels.</summary>
    public int Height { get; }

    /// <summary>Number of tiles in the entry.</summary>
    public int Count => _images.Length;

    /// <summary>The decoded tiles, in file order.</summary>
    public IReadOnlyList<Sprite> Images => _images;

    /// <summary>
    /// Parses and decodes a whole TIL entry, the body of <c>GetMaximumTILIndex</c>
    /// (game_assets.cpp:5825-5863).
    /// </summary>
    /// <returns><see langword="null"/> when the entry is too short or the header is invalid
    /// (<c>count &lt; 1 || width &lt; 1 || height &lt; 1 || headerSize + count * width * height != size</c>,
    /// game_assets.cpp:5842-5845).</returns>
    public static TilFile? TryParse(ReadOnlySpan<byte> data)
    {
        // game_assets.cpp:5835-5838: a body smaller than the header is not a TIL.
        if (data.Length < HeaderSize)
        {
            return null;
        }

        // game_assets.cpp:5840-5841: count = getLE16(), width = getLE16(), height = getLE16().
        int count = ReadUInt16(data, 0);
        int width = ReadUInt16(data, 2);
        int height = ReadUInt16(data, 4);

        // game_assets.cpp:5842-5845: reject a grid that does not match the entry size.
        if (count < 1 || width < 1 || height < 1)
        {
            return null;
        }

        if ((long)HeaderSize + ((long)count * width * height) != data.Length)
        {
            return null;
        }

        // game_assets.cpp:5849: decodeTILImages( data + headerSize, count, width, height, originalTIL ).
        Sprite[] images = new Sprite[count];
        int imageSize = width * height;

        for (int i = 0; i < count; ++i)
        {
            // image_tool.cpp:432-434: every tile is a single layer image; the reference does
            // image._disableTransformLayer() before resizing.
            PixelBuffer pixels = new(width, height);
            data.Slice(HeaderSize + (i * imageSize), imageSize).CopyTo(pixels.Pixels);
            Sprite tile = new(pixels);
            tile.DisableTransformLayer();
            images[i] = tile;
        }

        return new TilFile(width, height, images);
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset) =>
        (ushort)(data[offset] | (data[offset + 1] << 8));
}
