using FHeroes2.Core.Geometry;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// <c>Image</c> alpha blending and square division helpers of fheroes2
/// <c>src/engine/image.cpp</c>: <c>AlphaBlit</c> (image.cpp:961-1105) and
/// <c>DivideImageBySquares</c> (image.cpp:2127-2180).
/// </summary>
public static partial class ImageOps
{
    /// <summary>
    /// <c>AlphaBlit( const Image &amp; in, Image &amp; out, const uint8_t alphaValue,
    /// const bool flip = false )</c> (image.cpp:961-964): alpha blits the whole input onto
    /// (<c>0</c>, <c>0</c>) of the output.
    /// </summary>
    public static void AlphaBlit(Sprite input, Sprite output, byte alphaValue, bool flip = false)
    {
        ArgumentNullException.ThrowIfNull(input);
        AlphaBlit(input, 0, 0, output, 0, 0, input.Width, input.Height, alphaValue, flip);
    }

    /// <summary>
    /// <c>AlphaBlit( const Image &amp; in, Image &amp; out, int32_t outX, int32_t outY,
    /// const uint8_t alphaValue, const bool flip = false )</c> (image.cpp:966-969).
    /// </summary>
    public static void AlphaBlit(Sprite input, Sprite output, int outX, int outY, byte alphaValue, bool flip = false)
    {
        ArgumentNullException.ThrowIfNull(input);
        AlphaBlit(input, 0, 0, output, outX, outY, input.Width, input.Height, alphaValue, flip);
    }

    /// <summary>
    /// <c>AlphaBlit( in, inX, inY, out, outX, outY, width, height, alphaValue, flip )</c>
    /// (image.cpp:971-1105): blends the source region with the destination using the 6 bit game
    /// palette and maps the result back to a palette index through
    /// <see cref="ColorConversionTable.GetPalColorId"/>.
    /// </summary>
    /// <remarks>
    /// <c>alphaValue</c> 0 does nothing, 255 is a plain <see cref="Blit(Sprite, int, int, Sprite, int, int, int, int, bool)"/>.
    /// For a double layer input the transform layer is honoured: 1 skips the pixel, values above
    /// 1 use the transformed destination colour as source (image.cpp:1040-1046, 1085-1092).
    /// Only the image layer of <paramref name="output"/> is written, matching the reference.
    /// </remarks>
    public static void AlphaBlit(
        Sprite input,
        int inX,
        int inY,
        Sprite output,
        int outX,
        int outY,
        int width,
        int height,
        byte alphaValue,
        bool flip = false)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        if (alphaValue == 0)
        {
            // image.cpp:975-979: there is nothing we need to do.
            return;
        }

        if (alphaValue == 255)
        {
            // image.cpp:981-985: fully opaque, use the plain blit.
            Blit(input, inX, inY, output, outX, outY, width, height, flip);
            return;
        }

        if (!Verify(input, ref inX, ref inY, output, ref outX, ref outY, ref width, ref height))
        {
            return;
        }

        int widthIn = input.Width;
        int widthOut = output.Width;
        byte[] gamePalette = RgbGamePalette;
        byte[] imageIn = input.Image.Pixels;
        byte[] imageOut = output.Image.Pixels;
        byte[]? transformIn = input.Transform;
        ReadOnlySpan<byte> transformTable = PaletteTransformTable.All;

        uint behindValue = 255u - alphaValue;

        for (int y = 0; y < height; ++y)
        {
            for (int x = 0; x < width; ++x)
            {
                // image.cpp:997-1001 / 1072-1076: flipped input columns are read from the right
                // edge of the source rectangle backwards.
                int inOffset = ((inY + y) * widthIn) + (flip ? widthIn - 1 - (inX + x) : inX + x);
                int outOffset = ((outY + y) * widthOut) + outX + x;

                byte inValue;
                if (transformIn is not null)
                {
                    byte transform = transformIn[inOffset];
                    if (transform == 1)
                    {
                        // image.cpp:1005/1083: skip the transparent pixel.
                        continue;
                    }

                    if (transform > 1)
                    {
                        byte destColor = imageOut[outOffset];
                        inValue = transformTable[(transform * PaletteTransformTable.TransformSize) + destColor];
                    }
                    else
                    {
                        inValue = imageIn[inOffset];
                    }
                }
                else
                {
                    inValue = imageIn[inOffset];
                }

                byte outColor = imageOut[outOffset];
                int inIndex = inValue * 3;
                int outIndex = outColor * 3;
                uint red = ((uint)gamePalette[inIndex] * alphaValue) + ((uint)gamePalette[outIndex] * behindValue);
                uint green = ((uint)gamePalette[inIndex + 1] * alphaValue) + ((uint)gamePalette[outIndex + 1] * behindValue);
                uint blue = ((uint)gamePalette[inIndex + 2] * alphaValue) + ((uint)gamePalette[outIndex + 2] * behindValue);

                imageOut[outOffset] = ColorConversionTable.GetPalColorId((byte)(red / 255u), (byte)(green / 255u), (byte)(blue / 255u));
            }
        }
    }

    /// <summary>
    /// One square of an image divided by <see cref="DivideImageBySquares"/>:
    /// <c>outputImageInfo</c> of image.cpp:2127-2180 (a pair of the image offset within the square
    /// and the source rectangle inside <c>original</c>).
    /// </summary>
    public readonly record struct DividedImageInfo(Point ImageOffset, Rect Area);

    /// <summary>
    /// <c>DivideImageBySquares( spriteOffset, original, squareSize, outputSquareId, outputImageInfo )</c>
    /// (image.cpp:2127-2180): splits a sprite larger than <paramref name="squareSize"/> into tile
    /// squares, producing the tile offsets and the per-square image source regions.
    /// </summary>
    public static void DivideImageBySquares(
        Point spriteOffset,
        Sprite original,
        int squareSize,
        List<Point> outputSquareId,
        List<DividedImageInfo> outputImageInfo)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(outputSquareId);
        ArgumentNullException.ThrowIfNull(outputImageInfo);

        if (original.Width <= 0 || original.Height <= 0)
        {
            // image.cpp:2129-2131: an empty image produces nothing.
            return;
        }

        if (squareSize <= 0)
        {
            // image.cpp:2133-2136.
            return;
        }

        // image.cpp:2138-2146: C++ integer division truncates towards zero, the same as C#.
        int offsetX = spriteOffset.X / squareSize;
        int offsetY = spriteOffset.Y / squareSize;

        // The start of a square must be before the image offset so in case of a negative offset
        // the ID of the starting square is decreased.
        if (spriteOffset.X < 0 && offsetX * squareSize != spriteOffset.X)
        {
            --offsetX;
        }

        if (spriteOffset.Y < 0 && offsetY * squareSize != spriteOffset.Y)
        {
            --offsetY;
        }

        Point offset = new(offsetX, offsetY);

        // image.cpp:2148-2152.
        Point spriteRelativeOffset = new(spriteOffset.X - (offset.X * squareSize), spriteOffset.Y - (offset.Y * squareSize));
        Point stepPerDirection = new(
            (original.Width + spriteRelativeOffset.X + squareSize - 1) / squareSize,
            (original.Height + spriteRelativeOffset.Y + squareSize - 1) / squareSize);
        System.Diagnostics.Debug.Assert(stepPerDirection.X > 0 && stepPerDirection.Y > 0);

        Rect relativeRoi = new(spriteRelativeOffset.X, spriteRelativeOffset.Y, original.Width, original.Height);

        for (int y = 0; y < stepPerDirection.Y; ++y)
        {
            for (int x = 0; x < stepPerDirection.X; ++x)
            {
                Rect roi = new(x * squareSize, y * squareSize, squareSize, squareSize);
                Rect intersection = relativeRoi.Intersect(roi);
                System.Diagnostics.Debug.Assert(intersection.Width > 0 && intersection.Height > 0);

                outputSquareId.Add(offset + new Point(x, y));
                outputImageInfo.Add(new DividedImageInfo(
                    new Point(intersection.X - roi.X, intersection.Y - roi.Y),
                    new Rect(
                        intersection.X - spriteRelativeOffset.X,
                        intersection.Y - spriteRelativeOffset.Y,
                        intersection.Width,
                        intersection.Height)));
            }
        }
    }
}
