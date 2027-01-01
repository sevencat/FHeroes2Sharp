using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Icn;

/// <summary>
/// Decoder for one ICN sprite stream. It is a one to one port of
/// <c>fheroes2::decodeICNSprite</c> in fheroes2 <c>src/engine/image_tool.cpp</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>fheroes2::decodeICNSprite</c> (image_tool.cpp:262-421). The two control plots are
/// the monochromatic stream (image_tool.cpp:279-319) and the color stream
/// (image_tool.cpp:320-412); the <c>_disableTransformLayer()</c> call at the end is
/// image_tool.cpp:420.
/// </para>
/// <para>
/// The control bytes of the color stream follow image_tool.cpp:322-408:
/// <c>0x00</c> ends the row, <c>0x01..0x7F</c> copies that many literal pixels,
/// <c>0x80</c> ends the image, <c>0x81..0xBF</c> skips that many transparent pixels
/// (<c>value - 0x80</c>), <c>0xC0</c> sets transform layer pixels and <c>0xC1..0xFF</c> is a
/// run of one color (the count is the next byte for <c>0xC1</c>, otherwise <c>value - 0xC0</c>).
/// </para>
/// </remarks>
public static class IcnSpriteDecoder
{
    /// <summary>
    /// Decodes the sprite described by <paramref name="header"/> from
    /// <paramref name="data"/>[<paramref name="dataOffset"/>..<paramref name="dataEnd"/>], the
    /// body of <c>decodeICNSprite</c> (image_tool.cpp:262-421).
    /// </summary>
    /// <param name="data">The whole archive entry, the ICN file.</param>
    /// <param name="dataOffset">Start of this sprite's compressed data, that is
    /// <c>6 + header.offsetData</c> of the decoding caller (game_assets.cpp:725-726).</param>
    /// <param name="dataEnd">End of this sprite's compressed data.</param>
    /// <param name="header">The descriptor read from the sprite header table.</param>
    public static Sprite Decode(ReadOnlySpan<byte> data, int dataOffset, int dataEnd, in IcnHeader header)
    {
        if (dataOffset < 0 || dataEnd > data.Length || dataOffset > dataEnd)
        {
            throw new ArgumentOutOfRangeException(nameof(dataOffset), "The sprite data range does not fit into the buffer.");
        }

        Sprite sprite = new(header.Width, header.Height, header.OffsetX, header.OffsetY);

        // image_tool.cpp:264-265: sprite.reset() sets the image layer to 0 and the transform layer
        // to 1 (skip).
        sprite.Reset();

        byte[] image = sprite.Image.Pixels;
        byte[] transform = sprite.Transform!;
        int width = header.Width;

        int posX = 0;

        // image_tool.cpp:270: the need for a transform layer can only be determined during decoding.
        bool noTransformLayer = true;

        // image_tool.cpp:274-277: the 6th bit in animationFrames marks a monochromatic image.
        bool isMonochromatic = header.IsMonochromatic;

        // The reference walks raw pointers from 'data' to 'dataEnd'; mirror that with a cursor.
        int cursor = dataOffset;

        if (isMonochromatic)
        {
            // image_tool.cpp:279-319: monochromatic stream, only the transform layer is written.
            int imageRowOffset = 0;

            while (cursor < dataEnd)
            {
                byte control = data[cursor];

                if (control == 0)
                {
                    // image_tool.cpp:281-286: end of row, go to the first pixel of the next row.
                    noTransformLayer = noTransformLayer && posX >= width;
                    imageRowOffset += width;
                    posX = 0;
                    ++cursor;
                }
                else if (control < 0x80)
                {
                    // image_tool.cpp:289-295: 0x01-0x7F black pixels, the image layer is zeroed
                    // and the transform layer is set to 0.
                    int pixelCount = control;
                    WriteRepeated(transform, imageRowOffset + posX, pixelCount, 0);
                    ++cursor;
                    posX += pixelCount;
                }
                else if (control == 0x80)
                {
                    // image_tool.cpp:297-300: end of image.
                    break;
                }
                else
                {
                    // image_tool.cpp:303-314: 0x81..0xFF transparent pixels (value - 0x80).
                    noTransformLayer = false;
                    posX += control - 0x80;
                    ++cursor;
                }
            }
        }
        else
        {
            // image_tool.cpp:321-412: color stream writes both layers.
            int rowOffset = 0;

            while (cursor < dataEnd)
            {
                byte control = data[cursor];

                if (control == 0)
                {
                    // image_tool.cpp:324-333: end of row; the remaining pixels of the line are
                    // transparent.
                    noTransformLayer = noTransformLayer && posX >= width;
                    rowOffset += width;
                    posX = 0;
                    ++cursor;
                }
                else if (control < 0x80)
                {
                    // image_tool.cpp:337-347: 0x01-0x7F literal pixels of the image layer.
                    int pixelCount = control;
                    ++cursor;

                    if (cursor + pixelCount > dataEnd)
                    {
                        // image_tool.cpp:342-345: corrupted data, cannot read beyond dataEnd.
                        break;
                    }

                    WriteBytes(image, rowOffset + posX, data.Slice(cursor, pixelCount));
                    WriteRepeated(transform, rowOffset + posX, pixelCount, 0);

                    cursor += pixelCount;
                    posX += pixelCount;
                }
                else if (control == 0x80)
                {
                    // image_tool.cpp:352-356: end of image.
                    noTransformLayer = noTransformLayer && posX >= width;
                    break;
                }
                else if (control < 0xC0)
                {
                    // image_tool.cpp:364-368: 0x81-0xBF transparent pixels (value - 0x80).
                    noTransformLayer = false;
                    posX += control - 0x80;
                    ++cursor;
                }
                else if (control == 0xC0)
                {
                    // image_tool.cpp:373-406: transform layer segment.
                    noTransformLayer = false;

                    ++cursor;

                    byte transformValue = data[cursor];

                    int countValue = transformValue & 0x03;
                    int pixelCount = countValue != 0 ? countValue : data[++cursor];

                    if ((transformValue & 0x40) != 0)
                    {
                        // image_tool.cpp:391-403: transform data types: 0 no transparency,
                        // 1 full transparency, 2..5 darkening, 6..10 lightening.
                        byte transformType = (byte)(((transformValue & 0x3C) >> 2) + 2);

                        if (transformType < 16)
                        {
                            WriteRepeated(transform, rowOffset + posX, pixelCount, transformType);
                        }
                    }

                    posX += pixelCount;

                    ++cursor;
                }
                else
                {
                    // image_tool.cpp:404-411: 0xC1 next byte is the count, 0xC2..0xFF the count is
                    // value - 0xC0; the byte after that is the color.
                    int pixelCount = control == 0xC1 ? data[++cursor] : control - 0xC0;
                    ++cursor;

                    WriteRepeated(image, rowOffset + posX, pixelCount, data[cursor]);
                    WriteRepeated(transform, rowOffset + posX, pixelCount, 0);

                    posX += pixelCount;

                    ++cursor;
                }
            }
        }

        // image_tool.cpp:418-420: drop the transform layer when the stream never needed it.
        if (noTransformLayer)
        {
            sprite.DisableTransformLayer();
        }

        return sprite;
    }

    /// <summary>
    /// <c>memcpy( buffer + offset, source, count )</c> clipped to the buffer, so a corrupted
    /// stream cannot write past the sprite.
    /// </summary>
    private static void WriteBytes(byte[] buffer, int offset, ReadOnlySpan<byte> source)
    {
        if (source.IsEmpty || offset >= buffer.Length)
        {
            return;
        }

        int start = Math.Max(0, offset);
        int skip = start - offset;
        int length = Math.Min(source.Length - skip, buffer.Length - start);
        if (length > 0)
        {
            source.Slice(skip, length).CopyTo(buffer.AsSpan(start, length));
        }
    }

    /// <summary>
    /// <c>memset( buffer + offset, value, count )</c> clipped to the buffer, so a corrupted stream
    /// cannot write past the sprite.
    /// </summary>
    private static void WriteRepeated(byte[] buffer, int offset, int count, byte value)
    {
        if (count <= 0 || offset >= buffer.Length)
        {
            return;
        }

        int start = Math.Max(0, offset);
        int length = Math.Min(count - (start - offset), buffer.Length - start);
        if (length > 0)
        {
            buffer.AsSpan(start, length).Fill(value);
        }
    }
}
