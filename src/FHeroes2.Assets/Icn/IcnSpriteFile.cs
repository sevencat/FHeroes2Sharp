namespace FHeroes2.Assets.Icn;

/// <summary>
/// A decoded ICN archive entry: the sprite header table and the decoded sprites. It is the
/// counterpart of <c>readIcnFromAgg</c> in fheroes2 <c>src/fheroes2/game/game_assets.cpp</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>readIcnFromAgg</c> (game_assets.cpp:679-742) and the file header size
/// <c>headerSize = 6</c> (game_assets.cpp:69).
/// </para>
/// <para>
/// Layout of an ICN entry:
/// <code>
/// uint16                     sprite count
/// uint32                     block size (the whole compressed data)
/// count x 13 byte            sprite headers (IcnHeader)
/// ...                        compressed sprite data, offsetData relative to the 6 byte header
/// </code>
/// </para>
/// </remarks>
public sealed class IcnSpriteFile
{
    /// <summary>Size of the file header: <c>headerSize = 6</c> (game_assets.cpp:69).</summary>
    public const int HeaderSize = 6;

    private readonly IcnHeader[] _headers;
    private readonly Core.Imaging.Sprite[] _sprites;

    private IcnSpriteFile(IcnHeader[] headers, Core.Imaging.Sprite[] sprites)
    {
        _headers = headers;
        _sprites = sprites;
    }

    /// <summary>Number of sprites in the entry.</summary>
    public int Count => _sprites.Length;

    /// <summary>The sprite descriptors, in file order.</summary>
    public IReadOnlyList<IcnHeader> Headers => _headers;

    /// <summary>The decoded sprites, in file order.</summary>
    public IReadOnlyList<Core.Imaging.Sprite> Sprites => _sprites;

    /// <summary>
    /// Parses and decodes a whole ICN entry, the body of <c>readIcnFromAgg</c>
    /// (game_assets.cpp:679-742).
    /// </summary>
    /// <returns><see langword="null"/> when the entry is missing or its header is invalid
    /// (<c>count == 0 || blockSize == 0</c>, game_assets.cpp:689-691).</returns>
    public static IcnSpriteFile? TryParse(ReadOnlySpan<byte> body)
    {
        if (body.Length < HeaderSize)
        {
            // game_assets.cpp:683-686: an empty body means the resource is missing.
            return null;
        }

        // game_assets.cpp:688-691: count = getLE16(), blockSize = getLE32().
        uint count = ReadUInt16(body, 0);
        uint blockSize = ReadUInt32(body, 2);
        if (count == 0 || blockSize == 0)
        {
            return null;
        }

        // game_assets.cpp:695-697: seek to every descriptor: headerSize + i * 13.
        IcnHeader[] headers = new IcnHeader[count];
        Core.Imaging.Sprite[] sprites = new Core.Imaging.Sprite[count];

        for (uint i = 0; i < count; ++i)
        {
            int descriptorOffset = HeaderSize + (int)(i * IcnHeader.SizeInBytes);
            if (descriptorOffset + IcnHeader.SizeInBytes > body.Length)
            {
                // The reference would read past the buffer; treat it as corrupted data.
                throw new InvalidDataException("The ICN sprite header table is truncated.");
            }

            IcnHeader header = IcnHeader.Read(body, descriptorOffset);
            headers[i] = header;

            // game_assets.cpp:702-711: the data size is the next descriptor's offsetData minus
            // ours, or blockSize - offsetData for the last sprite.
            uint dataSize;
            if (i + 1 != count)
            {
                int nextDescriptorOffset = descriptorOffset + IcnHeader.SizeInBytes;
                if (nextDescriptorOffset + IcnHeader.SizeInBytes > body.Length)
                {
                    throw new InvalidDataException("The ICN sprite header table is truncated.");
                }

                IcnHeader header2 = IcnHeader.Read(body, nextDescriptorOffset);
                dataSize = unchecked(header2.OffsetData - header.OffsetData);
            }
            else
            {
                dataSize = unchecked(blockSize - header.OffsetData);
            }

            // game_assets.cpp:718-723: refuse a sprite whose data would end past the entry.
            if ((ulong)HeaderSize + header.OffsetData + dataSize > (ulong)body.Length)
            {
                throw new InvalidDataException("A sprite of the ICN entry is corrupted: its data ends past the archive entry.");
            }

            // game_assets.cpp:725-729: data = body + headerSize + offsetData, dataEnd = data + dataSize.
            int dataOffset = HeaderSize + (int)header.OffsetData;
            int dataEnd = dataOffset + (int)dataSize;

            sprites[i] = IcnSpriteDecoder.Decode(body, dataOffset, dataEnd, header);
        }

        return new IcnSpriteFile(headers, sprites);
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset) =>
        (ushort)(data[offset] | (data[offset + 1] << 8));

    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset) =>
        (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
}
