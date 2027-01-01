using FHeroes2.Core.Geometry;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// Indexed image operations, the equivalent of the free functions of fheroes2
/// <c>src/engine/image.cpp</c>. Images are modelled by <see cref="Sprite"/>: its
/// <see cref="Sprite.Image"/> layer is the C++ <c>Image::image()</c> buffer and
/// <see cref="Sprite.Transform"/> is the optional <c>Image::transform()</c> layer;
/// <see langword="null"/> means the C++ "single layer" image.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>Copy</c> (image.cpp:1356-1385), <c>Copy</c> with a region (image.cpp:1388-1432),
/// <c>Blit</c> (image.cpp:1230-1354), <c>Fill</c> (image.cpp:2242-2271), <c>FillTransform</c>
/// (image.cpp:2273-2289), <c>SetPixel</c> (image.cpp:2874-2885), <c>DrawLine</c>
/// (image.cpp:2003-2113) and <c>DrawRect</c> (image.cpp:2115-2125).
/// </para>
/// <para>
/// The two <c>Verify</c> helpers are <c>Verify( Image &amp;, ... )</c> (image.cpp:221-254) and
/// <c>Verify( inX, ..., widthOut, heightOut )</c> (image.cpp:274-345).
/// </para>
/// </remarks>
public static partial class ImageOps
{
    /// <summary>
    /// Clips (<paramref name="x"/>, <paramref name="y"/>, <paramref name="width"/>,
    /// <paramref name="height"/>) to <paramref name="image"/> bounds, the <c>Verify</c> at
    /// image.cpp:221-254.
    /// </summary>
    /// <returns><see langword="false"/> when the rectangle is outside the image.</returns>
    public static bool Verify(Sprite image, ref int x, ref int y, ref int width, ref int height)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (image.Width <= 0 || image.Height <= 0 || width <= 0 || height <= 0)
        {
            return false;
        }

        int widthOut = image.Width;
        int heightOut = image.Height;

        if (x < 0)
        {
            int offsetX = -x;
            if (offsetX >= width)
            {
                return false;
            }

            x = 0;
            width -= offsetX;
        }

        if (y < 0)
        {
            int offsetY = -y;
            if (offsetY >= height)
            {
                return false;
            }

            y = 0;
            height -= offsetY;
        }

        if (x > widthOut || y > heightOut)
        {
            return false;
        }

        if (x + width > widthOut)
        {
            int offsetX = x + width - widthOut;
            if (offsetX >= width)
            {
                return false;
            }

            width -= offsetX;
        }

        if (y + height > heightOut)
        {
            int offsetY = y + height - heightOut;
            if (offsetY >= height)
            {
                return false;
            }

            height -= offsetY;
        }

        return true;
    }

    /// <summary>
    /// Clips a rectangle that moves between two images, the <c>Verify</c> at image.cpp:274-345.
    /// </summary>
    /// <returns><see langword="false"/> when the two rectangles do not overlap.</returns>
    public static bool Verify(
        Sprite input,
        ref int inX,
        ref int inY,
        Sprite output,
        ref int outX,
        ref int outY,
        ref int width,
        ref int height)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        return Verify(
            ref inX,
            ref inY,
            ref outX,
            ref outY,
            ref width,
            ref height,
            input.Width,
            input.Height,
            output.Width,
            output.Height);
    }

    /// <summary>The core of <c>Verify</c> (image.cpp:274-345), <c>inX</c>/<c>outX</c> clipping both images.</summary>
    public static bool Verify(
        ref int inX,
        ref int inY,
        ref int outX,
        ref int outY,
        ref int width,
        ref int height,
        int widthIn,
        int heightIn,
        int widthOut,
        int heightOut)
    {
        if (widthIn <= 0 || heightIn <= 0 || widthOut <= 0 || heightOut <= 0 || width <= 0 || height <= 0)
        {
            return false;
        }

        if (inX < 0 || inY < 0 || inX > widthIn || inY > heightIn)
        {
            return false;
        }

        if (outX < 0)
        {
            int offsetX = -outX;
            if (offsetX >= width)
            {
                return false;
            }

            inX += offsetX;
            outX = 0;
            width -= offsetX;
        }

        if (outY < 0)
        {
            int offsetY = -outY;
            if (offsetY >= height)
            {
                return false;
            }

            inY += offsetY;
            outY = 0;
            height -= offsetY;
        }

        if (outX > widthOut || outY > heightOut)
        {
            return false;
        }

        if (inX + width > widthIn)
        {
            int offsetX = inX + width - widthIn;
            if (offsetX >= width)
            {
                return false;
            }

            width -= offsetX;
        }

        if (inY + height > heightIn)
        {
            int offsetY = inY + height - heightIn;
            if (offsetY >= height)
            {
                return false;
            }

            height -= offsetY;
        }

        if (outX + width > widthOut)
        {
            int offsetX = outX + width - widthOut;
            if (offsetX >= width)
            {
                return false;
            }

            width -= offsetX;
        }

        if (outY + height > heightOut)
        {
            int offsetY = outY + height - heightOut;
            if (offsetY >= height)
            {
                return false;
            }

            height -= offsetY;
        }

        return true;
    }

    /// <summary>
    /// Copies the whole of <paramref name="input"/> into <paramref name="output"/>,
    /// <c>Copy( const Image &amp; in, Image &amp; out )</c> (image.cpp:1356-1385).
    /// </summary>
    public static void Copy(Sprite input, Sprite output)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        if (!output.IsSingleLayer && !input.IsSingleLayer)
        {
            // image.cpp:1358-1362: both images have a transform layer, copy everything.
            output.Image.Pixels.AsSpan(0, input.Width * input.Height).CopyTo(output.Image.Pixels);
            input.Transform.AsSpan(0, input.Width * input.Height).CopyTo(output.Transform);
            return;
        }

        output.Resize(input.Width, input.Height);

        int size = input.Width * input.Height;
        if (output.IsSingleLayer)
        {
            // image.cpp:1375-1378: copy only the image layer.
            input.Image.Pixels.AsSpan(0, size).CopyTo(output.Image.Pixels);
        }
        else
        {
            // image.cpp:1380-1383: copy the image layer and make the pixels visible.
            input.Image.Pixels.AsSpan(0, size).CopyTo(output.Image.Pixels);
            output.Transform.AsSpan(0, size).Clear();
        }
    }

    /// <summary>
    /// Copies a region, <c>Copy( in, inX, inY, out, outX, outY, width, height )</c>
    /// (image.cpp:1388-1432).
    /// </summary>
    public static void Copy(
        Sprite input,
        int inX,
        int inY,
        Sprite output,
        int outX,
        int outY,
        int width,
        int height)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        if (!Verify(input, ref inX, ref inY, output, ref outX, ref outY, ref width, ref height))
        {
            return;
        }

        int widthIn = input.Width;
        int widthOut = output.Width;

        if (inX == 0 && inY == 0 && outX == 0 && outY == 0 && width == widthIn && width == widthOut && height == input.Height && height == output.Height)
        {
            // image.cpp:1395-1400: a whole image copy.
            Copy(input, output);
            return;
        }

        for (int y = 0; y < height; ++y)
        {
            int inOffset = ((inY + y) * widthIn) + inX;
            int outOffset = ((outY + y) * widthOut) + outX;

            input.Image.Pixels.AsSpan(inOffset, width).CopyTo(output.Image.Pixels.AsSpan(outOffset, width));

            if (output.IsSingleLayer)
            {
                // image.cpp:1411-1418: only the image layer.
            }
            else if (input.IsSingleLayer)
            {
                // image.cpp:1419-1425: the copied pixels are visible.
                output.Transform.AsSpan(outOffset, width).Clear();
            }
            else
            {
                // image.cpp:1426-1431: copy both layers.
                input.Transform.AsSpan(inOffset, width).CopyTo(output.Transform.AsSpan(outOffset, width));
            }
        }
    }

    /// <summary>
    /// Copies a region described by a destination rectangle, the overload at image.cpp:1383-1386.
    /// </summary>
    public static void Copy(Sprite input, int inX, int inY, Sprite output, in Rect outRoi) =>
        Copy(input, inX, inY, output, outRoi.X, outRoi.Y, outRoi.Width, outRoi.Height);

    /// <summary>
    /// Blits a region with the transform layer semantics, <c>Blit( in, inX, inY, out, outX, outY,
    /// width, height, flip )</c> (image.cpp:1230-1354).
    /// </summary>
    /// <remarks>
    /// Transform layer entries: <c>0</c> copies the image pixel, <c>1</c> skips the pixel, every
    /// other value converts the destination color through <see cref="PaletteTransformTable"/>
    /// (image.cpp:1340-1350).
    /// </remarks>
    public static void Blit(
        Sprite input,
        int inX,
        int inY,
        Sprite output,
        int outX,
        int outY,
        int width,
        int height,
        bool flip = false)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        if (input.IsSingleLayer && !flip)
        {
            // image.cpp:1232-1235: a single layer input is a plain copy.
            Copy(input, inX, inY, output, outX, outY, width, height);
            return;
        }

        if (!Verify(input, ref inX, ref inY, output, ref outX, ref outY, ref width, ref height))
        {
            return;
        }

        int widthIn = input.Width;
        int widthOut = output.Width;
        ReadOnlySpan<byte> transformTable = PaletteTransformTable.All;

        for (int y = 0; y < height; ++y)
        {
            for (int x = 0; x < width; ++x)
            {
                int inRow = ((inY + y) * widthIn) + (flip ? widthIn - 1 - (inX + x) : inX + x);
                int outRow = ((outY + y) * widthOut) + outX + x;

                byte transform = input.Transform is null ? (byte)0 : input.Transform[inRow];

                if (output.IsSingleLayer)
                {
                    // image.cpp:1306-1314 and 1321-1329: apply the transform on the destination.
                    if (transform > 0)
                    {
                        if (transform != 1)
                        {
                            output.Image.Pixels[outRow] = transformTable[(transform * PaletteTransformTable.TransformSize) + output.Image.Pixels[outRow]];
                        }
                    }
                    else
                    {
                        output.Image.Pixels[outRow] = input.Image.Pixels[inRow];
                    }
                }
                else
                {
                    // image.cpp:1316-1350: double layer output.
                    byte[] outTransform = output.Transform!;
                    if (transform == 1)
                    {
                        continue;
                    }

                    if (transform > 0 && outTransform[outRow] == 0)
                    {
                        output.Image.Pixels[outRow] = transformTable[(transform * PaletteTransformTable.TransformSize) + output.Image.Pixels[outRow]];
                    }
                    else
                    {
                        outTransform[outRow] = transform;
                        output.Image.Pixels[outRow] = input.Image.Pixels[inRow];
                    }
                }
            }
        }
    }

    /// <summary>
    /// Fills the whole of <paramref name="image"/> with <paramref name="value"/>, the
    /// <c>Image::fill</c> (image.cpp:537-547): the transform layer is set to 0.
    /// </summary>
    public static void FillSprite(Sprite image, byte value)
    {
        ArgumentNullException.ThrowIfNull(image);

        image.Image.Fill(value);
        image.Transform?.AsSpan(0, image.Width * image.Height).Clear();
    }

    /// <summary>
    /// Fills a rectangle with <paramref name="color"/>, <c>Fill( image, x, y, width, height,
    /// colorId )</c> (image.cpp:2242-2271).
    /// </summary>
    public static void Fill(Sprite image, int x, int y, int width, int height, byte color)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (!Verify(image, ref x, ref y, ref width, ref height))
        {
            return;
        }

        if (image.Width == width && image.Height == height)
        {
            // image.cpp:2247-2251: the whole image.
            image.Image.Fill(color);
            image.Transform?.AsSpan(0, width * height).Clear();
            return;
        }

        int imageWidth = image.Width;
        for (int row = 0; row < height; ++row)
        {
            int offset = ((y + row) * imageWidth) + x;
            image.Image.Pixels.AsSpan(offset, width).Fill(color);
            image.Transform?.AsSpan(offset, width).Clear();
        }
    }

    /// <summary>
    /// Fills the transform layer with <paramref name="transformId"/>, <c>FillTransform</c>
    /// (image.cpp:2273-2289). No-op for single layer images.
    /// </summary>
    public static void FillTransform(Sprite image, int x, int y, int width, int height, byte transformId)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (!Verify(image, ref x, ref y, ref width, ref height) || image.IsSingleLayer)
        {
            return;
        }

        int imageWidth = image.Width;
        for (int row = 0; row < height; ++row)
        {
            int offset = ((y + row) * imageWidth) + x;
            image.Image.Pixels.AsSpan(offset, width).Clear();
            image.Transform!.AsSpan(offset, width).Fill(transformId);
        }
    }

    /// <summary>
    /// Sets one pixel and makes it visible, <c>SetPixel</c> (image.cpp:2874-2885).
    /// </summary>
    public static void SetPixel(Sprite image, int x, int y, byte value)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (image.Width <= 0 || image.Height <= 0 || x >= image.Width || y >= image.Height || x < 0 || y < 0)
        {
            return;
        }

        int offset = (y * image.Width) + x;
        image.Image.Pixels[offset] = value;
        if (!image.IsSingleLayer)
        {
            image.Transform![offset] = 0;
        }
    }

    /// <summary>
    /// Sets the pixels listed in <paramref name="points"/>, the second <c>SetPixel</c>
    /// (image.cpp:2887-2906).
    /// </summary>
    public static void SetPixel(Sprite image, IReadOnlyList<Point> points, byte value)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(points);

        if (image.Width <= 0 || image.Height <= 0)
        {
            return;
        }

        int width = image.Width;
        int height = image.Height;
        bool isDoubleLayer = !image.IsSingleLayer;

        foreach (Point point in points)
        {
            if (point.X >= width || point.Y >= height || point.X < 0 || point.Y < 0)
            {
                continue;
            }

            int offset = (point.Y * width) + point.X;
            image.Image.Pixels[offset] = value;
            if (isDoubleLayer)
            {
                image.Transform![offset] = 0;
            }
        }
    }

    /// <summary>
    /// Draws a line, <c>DrawLine</c> (image.cpp:2003-2113): the integer Bresenham of the
    /// reference with the <c>ns = dx/2</c> start value.
    /// </summary>
    public static void DrawLine(Sprite image, Point start, Point end, byte value, Rect roi = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (image.Width <= 0 || image.Height <= 0)
        {
            return;
        }

        int width = image.Width;
        int height = image.Height;

        int x1 = start.X;
        int y1 = start.Y;
        int x2 = end.X;
        int y2 = end.Y;

        int dx = Math.Abs(x2 - x1);
        int dy = Math.Abs(y2 - y1);

        bool isValidRoi = roi.Width > 0 && roi.Height > 0;
        int minX = isValidRoi ? Math.Max(roi.X, 0) : 0;
        int minY = isValidRoi ? Math.Max(roi.Y, 0) : 0;
        int maxX = isValidRoi ? roi.X + roi.Width : width;
        int maxY = isValidRoi ? roi.Y + roi.Height : height;

        if (minX >= width || minY >= height)
        {
            return;
        }

        if (maxX >= width)
        {
            maxX = width;
        }

        if (maxY >= height)
        {
            maxY = height;
        }

        bool singleLayer = image.IsSingleLayer;

        void Plot()
        {
            if (x1 < minX || x1 >= maxX || y1 < minY || y1 >= maxY)
            {
                return;
            }

            int offset = x1 + (y1 * width);
            image.Image.Pixels[offset] = value;
            if (!singleLayer)
            {
                image.Transform![offset] = 0;
            }
        }

        if (dx >= dy)
        {
            int ns = dx / 2;
            for (int i = 0; i <= dx; ++i)
            {
                Plot();
                if (x1 < x2)
                {
                    ++x1;
                }
                else
                {
                    --x1;
                }

                ns -= dy;
                if (ns < 0)
                {
                    if (y1 < y2)
                    {
                        ++y1;
                    }
                    else
                    {
                        --y1;
                    }

                    ns += dx;
                }
            }
        }
        else
        {
            int ns = dy / 2;
            for (int i = 0; i <= dy; ++i)
            {
                Plot();
                if (y1 < y2)
                {
                    ++y1;
                }
                else
                {
                    --y1;
                }

                ns -= dx;
                if (ns < 0)
                {
                    if (x1 < x2)
                    {
                        ++x1;
                    }
                    else
                    {
                        --x1;
                    }

                    ns += dy;
                }
            }
        }
    }

    /// <summary>
    /// Draws the outline of <paramref name="roi"/>, <c>DrawRect</c> (image.cpp:2115-2125).
    /// </summary>
    public static void DrawRect(Sprite image, Rect roi, byte value)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (image.Width <= 0 || image.Height <= 0 || roi.Width < 1 || roi.Height < 1)
        {
            return;
        }

        DrawLine(image, new Point(roi.X, roi.Y), new Point(roi.X + roi.Width, roi.Y), value, roi);
        DrawLine(image, new Point(roi.X, roi.Y), new Point(roi.X, roi.Y + roi.Height), value, roi);
        DrawLine(image, new Point(roi.X + roi.Width - 1, roi.Y), new Point(roi.X + roi.Width - 1, roi.Y + roi.Height), value, roi);
        DrawLine(image, new Point(roi.X, roi.Y + roi.Height - 1), new Point(roi.X + roi.Width, roi.Y + roi.Height - 1), value, roi);
    }

    /// <summary>
    /// Applies transform table <paramref name="transformId"/> to a rectangle of <paramref name="image"/>,
    /// <c>ApplyTransform</c> (image.cpp:1170-1208).
    /// </summary>
    public static void ApplyTransform(Sprite image, int x, int y, int width, int height, byte transformId)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (!Verify(image, ref x, ref y, ref width, ref height))
        {
            return;
        }

        int imageWidth = image.Width;
        ReadOnlySpan<byte> table = PaletteTransformTable.Get(transformId);

        for (int row = 0; row < height; ++row)
        {
            int offset = ((y + row) * imageWidth) + x;
            if (image.IsSingleLayer)
            {
                for (int column = 0; column < width; ++column)
                {
                    int index = offset + column;
                    image.Image.Pixels[index] = table[image.Image.Pixels[index]];
                }
            }
            else
            {
                for (int column = 0; column < width; ++column)
                {
                    int index = offset + column;
                    if (image.Transform![index] == 0)
                    {
                        image.Image.Pixels[index] = table[image.Image.Pixels[index]];
                    }
                }
            }
        }
    }

    /// <summary>
    /// Applies a palette table to the whole image, <c>ApplyPalette( Image &amp;, const std::vector&lt;uint8_t&gt; &amp; )</c>
    /// (image.cpp:1106-1109).
    /// </summary>
    public static void ApplyPalette(Sprite image, ReadOnlySpan<byte> palette)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (palette.Length != PaletteTable.Size)
        {
            throw new ArgumentException($"A palette table needs {PaletteTable.Size} entries.", nameof(palette));
        }

        if (image.Width <= 0 || image.Height <= 0)
        {
            return;
        }

        int size = image.Width * image.Height;
        for (int index = 0; index < size; ++index)
        {
            if (image.Transform is null || image.Transform[index] == 0)
            {
                image.Image.Pixels[index] = palette[image.Image.Pixels[index]];
            }
        }
    }

    /// <summary>Applies the table of <paramref name="paletteId"/>, the overload at image.cpp:1120-1123.</summary>
    public static void ApplyPalette(Sprite image, PaletteId paletteId) =>
        ApplyPalette(image, PaletteTable.Get(paletteId));

    /// <summary>Applies a palette table to the pixels of <paramref name="image"/>, the overload at image.cpp:1106.</summary>
    public static void ApplyPalette(PixelBuffer image, ReadOnlySpan<byte> palette)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (palette.Length != PaletteTable.Size)
        {
            throw new ArgumentException($"A palette table needs {PaletteTable.Size} entries.", nameof(palette));
        }

        for (int index = 0; index < image.Width * image.Height; ++index)
        {
            image.Pixels[index] = palette[image.Pixels[index]];
        }
    }

    /// <summary>Applies the table of <paramref name="paletteId"/> to a <see cref="PixelBuffer"/>.</summary>
    public static void ApplyPalette(PixelBuffer image, PaletteId paletteId) =>
        ApplyPalette(image, PaletteTable.Get(paletteId));

    /// <summary>
    /// Draws <paramref name="sprite"/> at <paramref name="destinationOffset"/> with its transform
    /// layer applied, the equivalent of <c>fheroes2::Blit( const Sprite &amp; in, Image &amp; out )</c>
    /// on a single layer destination (image.cpp:1230-1354, the <c>out.singleLayer()</c> branch).
    /// </summary>
    /// <remarks>
    /// A transform value of <c>0</c> copies the image layer, <c>1</c> keeps the destination pixel
    /// untouched and any other value converts the <i>destination</i> color through
    /// <see cref="PaletteTransformTable"/>, which is what makes shadows and light effects work.
    /// </remarks>
    public static void BlitSprite(PixelBuffer destination, Point destinationOffset, Sprite sprite)
    {
        ArgumentNullException.ThrowIfNull(sprite);

        BlitSprite(destination, destinationOffset, sprite, sprite.Image.Bounds);
    }

    /// <summary>
    /// Draws the <paramref name="sourceArea"/> part of <paramref name="sprite"/> at
    /// <paramref name="destinationOffset"/>; <paramref name="sourceArea"/> is in sprite local
    /// coordinates, which is what clipping a single character of a bitmap font needs.
    /// </summary>
    public static void BlitSprite(PixelBuffer destination, Point destinationOffset, Sprite sprite, in Rect sourceArea)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(sprite);

        Rect sourceRect = sourceArea.Intersect(sprite.Image.Bounds);
        if (sourceRect.IsEmpty)
        {
            return;
        }

        Rect destinationRect = new(
            destinationOffset.X + sourceRect.X,
            destinationOffset.Y + sourceRect.Y,
            sourceRect.Width,
            sourceRect.Height);

        Rect clipped = destinationRect.Intersect(destination.Bounds);
        if (clipped.IsEmpty)
        {
            return;
        }

        int skipX = clipped.X - destinationRect.X;
        int skipY = clipped.Y - destinationRect.Y;
        int sourceX = sourceRect.X + skipX;
        int sourceY = sourceRect.Y + skipY;

        ReadOnlySpan<byte> image = sprite.Image.Pixels;
        byte[]? transform = sprite.Transform;

        for (int y = 0; y < clipped.Height; ++y)
        {
            int sourceRow = ((sourceY + y) * sprite.Image.Stride) + sourceX;
            Span<byte> destinationRow = destination.Row(clipped.Y + y);

            for (int x = 0; x < clipped.Width; ++x)
            {
                int sourceIndex = sourceRow + x;
                int destinationIndex = clipped.X + x;
                byte transformId = transform is null ? (byte)0 : transform[sourceIndex];

                if (transformId == 0)
                {
                    destinationRow[destinationIndex] = image[sourceIndex];
                }
                else if (transformId != 1 && transformId < PaletteTransformTable.TransformCount)
                {
                    destinationRow[destinationIndex] =
                        PaletteTransformTable.Apply(transformId, destinationRow[destinationIndex]);
                }
            }
        }
    }
}
