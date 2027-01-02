using FHeroes2.Core.Geometry;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// The image resize functions of <c>src/engine/image.cpp</c>: nearest-neighbour
/// <c>Resize</c> (lines 2762-2872) and bilinear <c>SubpixelResize</c> (lines 2986-3236).
/// The bilinear path works on the 6-bit game palette (<c>getRGBGamePalette</c>, image_palette.cpp:82-85)
/// and maps the interpolated colour back with <c>GetPALColorId</c> (image.cpp:419-438).
/// </summary>
public static partial class ImageOps
{
    /// <summary>
    /// <c>Resize( in, out )</c> (image.cpp:2762-2769): nearest-neighbour resize of the whole
    /// image into <paramref name="output"/> (which keeps its own size).
    /// </summary>
    public static void ResizeImage(Sprite input, Sprite output)
    {
        if (input.Width == 0 || input.Height == 0 || output.Width == 0 || output.Height == 0)
        {
            return;
        }

        ResizeRegion(input, 0, 0, input.Width, input.Height, output, 0, 0, output.Width, output.Height);
    }

    /// <summary><c>Resize( in, inX, inY, widthRoiIn, heightRoiIn, out, outX, outY, widthRoiOut, heightRoiOut )</c> (image.cpp:2771-2872).</summary>
    public static void ResizeRegion(Sprite input, int inX, int inY, int widthRoiIn, int heightRoiIn, Sprite output, int outX, int outY, int widthRoiOut, int heightRoiOut)
    {
        if (widthRoiIn <= 0 || heightRoiIn <= 0 || widthRoiOut <= 0 || heightRoiOut <= 0
            || inX < 0 || inY < 0 || inX + widthRoiIn > input.Width || inY + heightRoiIn > input.Height
            || outX < 0 || outY < 0 || outX + widthRoiOut > output.Width || outY + heightRoiOut > output.Height)
        {
            return;
        }

        if (widthRoiIn == widthRoiOut && heightRoiIn == heightRoiOut)
        {
            Copy(input, inX, inY, output, outX, outY, widthRoiIn, heightRoiIn);
            return;
        }

        int widthIn = input.Width;
        int widthOut = output.Width;
        byte[] imageIn = input.Image.Pixels;
        byte[] imageOut = output.Image.Pixels;
        byte[]? transformIn = input.Transform;
        byte[]? transformOut = output.Transform;

        int[] positionX = new int[widthRoiOut];
        for (int x = 0; x < widthRoiOut; ++x)
        {
            positionX[x] = (x * widthRoiIn) / widthRoiOut;
        }

        int offsetInY = (inY * widthIn) + inX;
        int offsetOutY = (outY * widthOut) + outX;

        if (transformIn is null)
        {
            if (transformOut is not null)
            {
                // In this case we make the output image fully non-transparent in the given output area.
                for (int y = 0; y < heightRoiOut; ++y)
                {
                    Array.Clear(transformOut, offsetOutY + (y * widthOut), widthRoiOut);
                }
            }

            for (int idY = 0; idY < heightRoiOut; ++idY)
            {
                int offset = ((idY * heightRoiIn) / heightRoiOut) * widthIn;
                int rowIn = offsetInY + offset;
                int rowOut = offsetOutY + (idY * widthOut);
                for (int x = 0; x < widthRoiOut; ++x)
                {
                    imageOut[rowOut + x] = imageIn[rowIn + positionX[x]];
                }
            }
        }
        else if (transformOut is null)
        {
            for (int idY = 0; idY < heightRoiOut; ++idY)
            {
                int offset = ((idY * heightRoiIn) / heightRoiOut) * widthIn;
                int rowIn = offsetInY + offset;
                int rowOut = offsetOutY + (idY * widthOut);
                for (int x = 0; x < widthRoiOut; ++x)
                {
                    int src = rowIn + positionX[x];
                    byte transform = transformIn[src];
                    byte value = imageIn[src];
                    if (transform > 0)
                    {
                        if (transform != 1)
                        {
                            // Apply a transformation.
                            value = PaletteTransformTable.Apply(transform, value);
                        }
                    }

                    imageOut[rowOut + x] = value;
                }
            }
        }
        else
        {
            // Both 'in' and 'out' are double-layer.
            for (int idY = 0; idY < heightRoiOut; ++idY)
            {
                int offset = ((idY * heightRoiIn) / heightRoiOut) * widthIn;
                int rowIn = offsetInY + offset;
                int rowOut = offsetOutY + (idY * widthOut);
                for (int x = 0; x < widthRoiOut; ++x)
                {
                    int src = rowIn + positionX[x];
                    imageOut[rowOut + x] = imageIn[src];
                    transformOut[rowOut + x] = transformIn[src];
                }
            }
        }
    }

    /// <summary>
    /// <c>SubpixelResize( in, out )</c> (image.cpp:2986-2993): bilinear resize of the whole
    /// image. The 6-bit game palette must be initialized with <see cref="SetRgbGamePalette"/>
    /// (the reference's <c>setGamePalette</c> loads it from KB.PAL at startup).
    /// </summary>
    public static void SubpixelResize(Sprite input, Sprite output)
    {
        if (input.Width == 0 || input.Height == 0 || output.Width == 0 || output.Height == 0)
        {
            return;
        }

        SubpixelResizeRegion(input, 0, 0, input.Width, input.Height, output, 0, 0, output.Width, output.Height);
    }

    /// <summary>
    /// The 6-bit RGB game palette (<c>PaletteHolder::gamePalette</c>, image_palette.cpp:28-79) that
    /// <see cref="SubpixelResizeRegion"/> interpolates in. <c>setGamePalette</c> stores the raw
    /// KB.PAL bytes; every entry is an R, G, B triple of 0..63 values.
    /// </summary>
    private static byte[]? _rgbGamePalette;

    /// <summary>Sets the 6-bit game palette used by <see cref="SubpixelResize"/> (768 raw KB.PAL bytes).</summary>
    public static void SetRgbGamePalette(ReadOnlySpan<byte> rawVga)
    {
        if (rawVga.Length < 768)
        {
            return;
        }

        _rgbGamePalette ??= new byte[768];
        rawVga[..768].CopyTo(_rgbGamePalette);
    }

    private static byte[] RgbGamePalette => _rgbGamePalette ?? throw new InvalidOperationException("The game palette was not set; call ImageOps.SetRgbGamePalette(KB.PAL) first.");

    /// <summary>
    /// <c>getNormalizedRGBGamePalette()</c> (image_palette.cpp:87-99): the 8-bit RGB game palette
    /// derived from the 6-bit KB.PAL (including the static copies of the cycling slots), or
    /// <see langword="null"/> when <see cref="SetRgbGamePalette"/> has not been called.
    /// </summary>
    public static byte[]? GetNormalizedRgbGamePalette()
    {
        if (_rgbGamePalette is null)
        {
            return null;
        }

        return Palette.FromGamePalette(_rgbGamePalette).ToRaw();
    }

    /// <summary><c>SubpixelResize( in, ..., out, ... )</c> (image.cpp:2995-3236): corner-aligned bilinear resize.</summary>
    public static void SubpixelResizeRegion(Sprite input, int inX, int inY, int widthRoiIn, int heightRoiIn, Sprite output, int outX, int outY, int widthRoiOut, int heightRoiOut)
    {
        if (widthRoiIn <= 0 || heightRoiIn <= 0 || widthRoiOut <= 0 || heightRoiOut <= 0
            || inX < 0 || inY < 0 || inX + widthRoiIn > input.Width || inY + heightRoiIn > input.Height
            || outX < 0 || outY < 0 || outX + widthRoiOut > output.Width || outY + heightRoiOut > output.Height)
        {
            return;
        }

        if (widthRoiIn == widthRoiOut && heightRoiIn == heightRoiOut)
        {
            Copy(input, inX, inY, output, outX, outY, widthRoiIn, heightRoiIn);
            return;
        }

        int widthIn = input.Width;
        int widthOut = output.Width;
        byte[] imageIn = input.Image.Pixels;
        byte[] imageOut = output.Image.Pixels;
        byte[]? transformIn = input.Transform;
        byte[]? transformOut = output.Transform;

        // Using "corner alignment" resize to bilinear resize the image without repeated columns/rows at the end
        // and with higher sharpness on integer scaling factors than using pixel center alignment (startPos = 0.5 * (step - 1).).
        double stepX = (double)(widthRoiIn - 1) / (double)(widthRoiOut - 1);
        double stepY = (double)(heightRoiIn - 1) / (double)(heightRoiOut - 1);

        float[] axisPos = new float[widthRoiOut];
        float[] axisCoeffRight = new float[widthRoiOut];
        float[] axisCoeffLeft = new float[widthRoiOut];
        int[] axisStart = new int[widthRoiOut];
        for (int x = 0; x < widthRoiOut; ++x)
        {
            float pos = (float)(x * stepX);
            int start = (int)pos;
            float fraction = pos - (float)start;
            axisPos[x] = pos;
            axisCoeffRight[x] = fraction;
            axisCoeffLeft[x] = 1.0f - fraction;
            axisStart[x] = start;
        }

        byte[] gamePalette = RgbGamePalette;
        int offsetInY = (inY * widthIn) + inX;
        int offsetOutY = (outY * widthOut) + outX;

        if (transformIn is null)
        {
            if (transformOut is not null)
            {
                // In this case we make the output image fully non-transparent in the given output area.
                for (int y = 0; y < heightRoiOut; ++y)
                {
                    Array.Clear(transformOut, offsetOutY + (y * widthOut), widthRoiOut);
                }
            }

            int preLastOutX = widthRoiOut - 1;
            int preLastOutY = heightRoiOut - 1;

            for (int y = 0; y < preLastOutY; ++y)
            {
                float posY = (float)(y * stepY);
                int startY = (int)posY * widthIn;
                float coeffToBottomY = posY - (float)(int)posY;
                float coeffToTopY = 1.0f - coeffToBottomY;
                int rowOut = offsetOutY + (y * widthOut);

                for (int x = 0; x < preLastOutX; ++x)
                {
                    int offsetIn = offsetInY + startY + axisStart[x];
                    byte topLeftId = imageIn[offsetIn];
                    byte topRightId = imageIn[offsetIn + 1];
                    byte bottomLeftId = imageIn[offsetIn + widthIn];
                    byte bottomRightId = imageIn[offsetIn + widthIn + 1];

                    float coeffTopLeft = axisCoeffLeft[x] * coeffToTopY;
                    float coeffTopRight = axisCoeffRight[x] * coeffToTopY;
                    float coeffBottomLeft = axisCoeffLeft[x] * coeffToBottomY;
                    float coeffBottomRight = axisCoeffRight[x] * coeffToBottomY;

                    float red = (gamePalette[topLeftId * 3] * coeffTopLeft) + (gamePalette[topRightId * 3] * coeffTopRight) + (gamePalette[bottomLeftId * 3] * coeffBottomLeft) + (gamePalette[bottomRightId * 3] * coeffBottomRight) + 0.5f;
                    float green = (gamePalette[(topLeftId * 3) + 1] * coeffTopLeft) + (gamePalette[(topRightId * 3) + 1] * coeffTopRight) + (gamePalette[(bottomLeftId * 3) + 1] * coeffBottomLeft) + (gamePalette[(bottomRightId * 3) + 1] * coeffBottomRight) + 0.5f;
                    float blue = (gamePalette[(topLeftId * 3) + 2] * coeffTopLeft) + (gamePalette[(topRightId * 3) + 2] * coeffTopRight) + (gamePalette[(bottomLeftId * 3) + 2] * coeffBottomLeft) + (gamePalette[(bottomRightId * 3) + 2] * coeffBottomRight) + 0.5f;

                    imageOut[rowOut + x] = ColorConversionTable.GetPalColorId((byte)red, (byte)green, (byte)blue);
                }

                // The last column of the image: interpolate only vertically.
                {
                    int offsetIn = offsetInY + startY + widthRoiIn - 1;
                    byte topId = imageIn[offsetIn];
                    byte bottomId = imageIn[offsetIn + widthIn];

                    float red = (gamePalette[topId * 3] * coeffToTopY) + (gamePalette[bottomId * 3] * coeffToBottomY) + 0.5f;
                    float green = (gamePalette[(topId * 3) + 1] * coeffToTopY) + (gamePalette[(bottomId * 3) + 1] * coeffToBottomY) + 0.5f;
                    float blue = (gamePalette[(topId * 3) + 2] * coeffToTopY) + (gamePalette[(bottomId * 3) + 2] * coeffToBottomY) + 0.5f;

                    imageOut[rowOut + preLastOutX] = ColorConversionTable.GetPalColorId((byte)red, (byte)green, (byte)blue);
                }
            }

            // The last row of the image: interpolate only horizontally.
            {
                int startY = (int)(preLastOutY * stepY) * widthIn;
                int rowOut = offsetOutY + (preLastOutY * widthOut);
                for (int x = 0; x < preLastOutX; ++x)
                {
                    int offsetIn = offsetInY + startY + axisStart[x];
                    byte leftId = imageIn[offsetIn];
                    byte rightId = imageIn[offsetIn + 1];

                    float red = (gamePalette[leftId * 3] * axisCoeffLeft[x]) + (gamePalette[rightId * 3] * axisCoeffRight[x]) + 0.5f;
                    float green = (gamePalette[(leftId * 3) + 1] * axisCoeffLeft[x]) + (gamePalette[(rightId * 3) + 1] * axisCoeffRight[x]) + 0.5f;
                    float blue = (gamePalette[(leftId * 3) + 2] * axisCoeffLeft[x]) + (gamePalette[(rightId * 3) + 2] * axisCoeffRight[x]) + 0.5f;

                    imageOut[rowOut + x] = ColorConversionTable.GetPalColorId((byte)red, (byte)green, (byte)blue);
                }

                // The output bottom-right pixel is a copy of the input bottom-right pixel.
                imageOut[rowOut + preLastOutX] = imageIn[offsetInY + ((widthRoiIn - 1) * heightRoiIn) - 1 + (preLastOutY * widthIn)];
            }
        }
        else
        {
            bool isOutNotSingleLayer = transformOut is not null;
            float maxPosX = widthRoiIn - 1;
            float maxPosY = heightRoiIn - 1;
            byte blackColor = ColorConversionTable.GetPalColorId(0, 0, 0);

            for (int y = 0; y < heightRoiOut; ++y)
            {
                float posY = (float)(y * stepY);
                int startY = (int)posY * widthIn;
                float coeffToBottomY = posY - (float)(int)posY;
                float coeffToTopY = 1.0f - coeffToBottomY;
                int rowOut = offsetOutY + (y * widthOut);

                for (int x = 0; x < widthRoiOut; ++x)
                {
                    int offsetIn = offsetInY + startY + axisStart[x];
                    int idx = offsetIn;

                    // The output weight is the weight of non-transparent image data in the output pixel.
                    float outWeight = 0.0f;
                    float red = 0.0f;
                    float green = 0.0f;
                    float blue = 0.0f;

                    void AddPixel(int srcIndex, float coeff)
                    {
                        if (transformIn[srcIndex] == 0 && coeff > 0.0f)
                        {
                            outWeight += coeff;
                            byte colorId = imageIn[srcIndex];
                            red += gamePalette[colorId * 3] * coeff;
                            green += gamePalette[(colorId * 3) + 1] * coeff;
                            blue += gamePalette[(colorId * 3) + 2] * coeff;
                        }
                    }

                    if (axisPos[x] < maxPosX && posY < maxPosY)
                    {
                        float coeffTopLeft = axisCoeffLeft[x] * coeffToTopY;
                        float coeffTopRight = axisCoeffRight[x] * coeffToTopY;
                        float coeffBottomLeft = axisCoeffLeft[x] * coeffToBottomY;
                        float coeffBottomRight = axisCoeffRight[x] * coeffToBottomY;

                        AddPixel(idx, coeffTopLeft);
                        AddPixel(idx + 1, coeffTopRight);
                        AddPixel(idx + widthIn, coeffBottomLeft);
                        AddPixel(idx + widthIn + 1, coeffBottomRight);
                    }
                    else if (posY < maxPosY)
                    {
                        // The last column of the image: interpolate only vertically.
                        AddPixel(idx, coeffToTopY);
                        AddPixel(idx + widthIn, coeffToBottomY);
                    }
                    else if (axisPos[x] < maxPosX)
                    {
                        // The last row of the image: interpolate only horizontally.
                        AddPixel(idx, axisCoeffLeft[x]);
                        AddPixel(idx + 1, axisCoeffRight[x]);
                    }
                    else
                    {
                        // The output bottom-right pixel is a copy of the input bottom-right pixel.
                        AddPixel(idx, 1.0f);
                    }

                    // The output pixel is non-transparent if its weight is not less than 0.5.
                    if (outWeight >= 0.5f)
                    {
                        // Normalize color channels.
                        red /= outWeight;
                        green /= outWeight;
                        blue /= outWeight;

                        // To round positive values faster than using std::round(), we add 0.5 and discard the fractional part.
                        red += 0.5f;
                        green += 0.5f;
                        blue += 0.5f;

                        imageOut[rowOut + x] = ColorConversionTable.GetPalColorId((byte)red, (byte)green, (byte)blue);

                        if (isOutNotSingleLayer)
                        {
                            transformOut![rowOut + x] = 0;
                        }
                    }
                    else
                    {
                        // Make the output pixel transparent and for single-layer images make it black.
                        imageOut[rowOut + x] = blackColor;
                        if (isOutNotSingleLayer)
                        {
                            transformOut![rowOut + x] = 1;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// <c>setTransformLayerTransparent</c> (game_assets.cpp:617-630): turns every shadow/transform
    /// entry above 1 into 1 (fully transparent).
    /// </summary>
    public static void SetTransformLayerTransparent(Sprite image)
    {
        if (image.Transform is null)
        {
            return;
        }

        for (int i = 0; i < image.Transform.Length; ++i)
        {
            if (image.Transform[i] > 1)
            {
                image.Transform[i] = 1;
            }
        }
    }
}
