using FHeroes2.Core.Geometry;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// Image flip operations of fheroes2 <c>src/engine/image.cpp</c>: <c>Flip</c>
/// (image.cpp:2398-2544) and <c>DrawBorder</c> (image.cpp:1831-1999).
/// </summary>
public static partial class ImageOps
{
    /// <summary>
    /// <c>Flip( const Image &amp; in, inX, inY, Image &amp; out, outX, outY, width, height,
    /// horizontally, vertically )</c> (image.cpp:2398-2544).
    /// </summary>
    /// <remarks>
    /// The transform layer is handled exactly like the reference: a single layer input writes solid
    /// pixels (transform 0) into a double layer output; a double layer input writes to a single
    /// layer output only the non-transparent pixels (transform 0); double layer to double layer
    /// copies both layers.
    /// </remarks>
    public static void Flip(
        Sprite input,
        int inX,
        int inY,
        Sprite output,
        int outX,
        int outY,
        int width,
        int height,
        bool horizontally,
        bool vertically)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        if (!Verify(input, ref inX, ref inY, output, ref outX, ref outY, ref width, ref height))
        {
            return;
        }

        if (!horizontally && !vertically)
        {
            // image.cpp:2404-2409: no flip is required.
            Copy(input, inX, inY, output, outX, outY, width, height);
            return;
        }

        int widthIn = input.Width;
        int widthOut = output.Width;
        byte[] imageIn = input.Image.Pixels;
        byte[] imageOut = output.Image.Pixels;
        byte[]? transformIn = input.Transform;
        byte[]? transformOut = output.Transform;

        for (int y = 0; y < height; ++y)
        {
            int srcY = vertically ? inY + height - 1 - y : inY + y;
            int srcRow = srcY * widthIn;
            int dstRow = (outY + y) * widthOut;

            for (int x = 0; x < width; ++x)
            {
                int srcX = horizontally ? inX + width - 1 - x : inX + x;
                int srcIndex = srcRow + srcX;
                int dstIndex = dstRow + outX + x;

                if (transformIn is null)
                {
                    imageOut[dstIndex] = imageIn[srcIndex];
                    if (transformOut is not null)
                    {
                        transformOut[dstIndex] = 0;
                    }
                }
                else if (transformOut is null)
                {
                    // image.cpp:2450-2453 / 2510-2513 / 2541-2544: copy only visible pixels.
                    if (transformIn[srcIndex] == 0)
                    {
                        imageOut[dstIndex] = imageIn[srcIndex];
                    }
                }
                else
                {
                    imageOut[dstIndex] = imageIn[srcIndex];
                    transformOut[dstIndex] = transformIn[srcIndex];
                }
            }
        }
    }

    /// <summary>
    /// <c>DrawBorder( Image &amp; image, const uint8_t value, const uint32_t skipFactor = 0 )</c>
    /// (image.cpp:1831-1999): draws a one pixel border around the image, optionally skipping every
    /// <c>skipFactor</c>-th border pixel.
    /// </summary>
    public static void DrawBorder(Sprite image, byte value, uint skipFactor = 0)
    {
        ArgumentNullException.ThrowIfNull(image);

        int width = image.Width;
        int height = image.Height;
        if (width < 2 || height < 2)
        {
            return;
        }

        byte[] pixels = image.Image.Pixels;
        byte[]? transform = image.Transform;

        void SetPixel(int index)
        {
            pixels[index] = value;
            if (transform is not null)
            {
                transform[index] = 0;
            }
        }

        if (skipFactor < 2)
        {
            // image.cpp:1845-1912: top, bottom, left and right sides without skipping.
            for (int x = 0; x < width; ++x)
            {
                SetPixel(x);
                SetPixel(((height - 1) * width) + x);
            }

            for (int y = 1; y < height - 1; ++y)
            {
                SetPixel(y * width);
                SetPixel((y * width) + width - 1);
            }

            return;
        }

        // image.cpp:1914-1997: the reference walks top, right, bottom (right to left) and left
        // (bottom to top) with one shared counter.
        uint counter = 1;

        // top side
        for (int x = 0; x < width; ++x)
        {
            if (counter % skipFactor != 0)
            {
                SetPixel(x);
            }

            ++counter;
        }

        // right side (rows 1 .. height-2)
        for (int y = 1; y < height - 1; ++y)
        {
            if (counter % skipFactor != 0)
            {
                SetPixel((y * width) + width - 1);
            }

            ++counter;
        }

        // bottom side (from right to left)
        int bottomRight = ((height - 1) * width) + width - 1;
        int bottomEnd = bottomRight - width;
        for (int index = bottomRight; index != bottomEnd; --index)
        {
            if (counter % skipFactor != 0)
            {
                SetPixel(index);
            }

            ++counter;
        }

        // left side (from bottom to top, rows height-2 .. 1)
        int leftStart = width * (height - 2);
        for (int index = leftStart; index != 0; index -= width)
        {
            if (counter % skipFactor != 0)
            {
                SetPixel(index);
            }

            ++counter;
        }
    }
}
