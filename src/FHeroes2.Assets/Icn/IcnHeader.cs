namespace FHeroes2.Assets.Icn;

/// <summary>
/// One ICN sprite descriptor, the 13 byte entry of the sprite header table. It is a one to one
/// port of <c>fheroes2::ICNHeader</c> in fheroes2 <c>src/engine/agg_file.h</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>struct ICNHeader</c> (agg_file.h:54-66) and its stream reader
/// <c>operator&gt;&gt;( IStreamBase &amp;, fheroes2::ICNHeader &amp; )</c> (agg_file.cpp:105-114).
/// </para>
/// <para>
/// <see cref="OffsetData"/> is relative to the 6 byte ICN file header, not to the file start.
/// <see cref="AnimationFrames"/> bit 5 (0x20) marks a monochromatic sprite, see
/// <c>decodeICNSprite</c> (image_tool.cpp:277).
/// </para>
/// </remarks>
public readonly record struct IcnHeader(
    short OffsetX,
    short OffsetY,
    ushort Width,
    ushort Height,
    byte AnimationFrames,
    uint OffsetData)
{
    /// <summary>Size in bytes of one descriptor: 2+2+2+2+1+4, <c>icnHeaderSize</c> in the reference.</summary>
    public const int SizeInBytes = 13;

    /// <summary>Bit 5 of <see cref="AnimationFrames"/> marks a monochromatic sprite (image_tool.cpp:277).</summary>
    public const byte MonochromaticFlag = 0x20;

    /// <summary>True when the sprite is monochromatic, <c>( animationFrames &amp; 0x20 )</c> (image_tool.cpp:277).</summary>
    public bool IsMonochromatic => (AnimationFrames & MonochromaticFlag) != 0;

    /// <summary>
    /// Reads one descriptor from <paramref name="data"/> starting at <paramref name="offset"/>,
    /// the <c>operator&gt;&gt;</c> of agg_file.cpp:105-114: offsetX, offsetY, width, height are
    /// little-endian 16 bit values, then 1 byte of animation flags and a little-endian 32 bit
    /// data offset.
    /// </summary>
    public static IcnHeader Read(ReadOnlySpan<byte> data, int offset)
    {
        if (offset < 0 || offset + SizeInBytes > data.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "The ICN header does not fit into the buffer.");
        }

        ReadOnlySpan<byte> descriptor = data.Slice(offset, SizeInBytes);

        return new IcnHeader(
            (short)ReadUInt16(descriptor, 0),
            (short)ReadUInt16(descriptor, 2),
            ReadUInt16(descriptor, 4),
            ReadUInt16(descriptor, 6),
            descriptor[8],
            ReadUInt32(descriptor, 9));
    }

    private static ushort ReadUInt16(ReadOnlySpan<byte> data, int offset) =>
        (ushort)(data[offset] | (data[offset + 1] << 8));

    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset) =>
        (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
}
