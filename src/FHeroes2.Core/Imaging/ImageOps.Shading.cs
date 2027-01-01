using FHeroes2.Core.Geometry;

namespace FHeroes2.Core.Imaging;

/// <summary>
/// The dialog effects of the reference engine: the two gradient shadow helpers and the dithered
/// transition. They live in <c>src/engine/image.cpp</c> next to the other image operations.
/// </summary>
/// <remarks>
/// Source: <c>addGradientShadow</c> (image.cpp:775-916), <c>addGradientShadowForArea</c>
/// (image.cpp:918-947) and <c>CreateDitheringTransition</c> (image.cpp:1537-1777).
/// </remarks>
public static partial class ImageOps
{
    /// <summary>
    /// Draws the soft shadow of a sprite, <c>addGradientShadow( in, out, outPos, shadowOffset )</c>
    /// (image.cpp:775-916).
    /// </summary>
    /// <param name="input">The shadow casting sprite.</param>
    /// <param name="output">The canvas receiving the shadow.</param>
    /// <param name="outPos">Where the sprite is drawn on the canvas.</param>
    /// <param name="shadowOffset">Offset of the shadow relative to the sprite.</param>
    public static void AddGradientShadow(Sprite input, Sprite output, Point outPos, Point shadowOffset)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        // image.cpp:777-779: one of the two images is empty, no offset, or a negative position.
        if (input.Width <= 0 || input.Height <= 0 || output.Width <= 0 || output.Height <= 0
            || (shadowOffset.X == 0 && shadowOffset.Y == 0) || outPos.X < 0 || outPos.Y < 0)
        {
            return;
        }

        int outWidth = output.Width;
        int inWidth = input.Width;
        if (outWidth < inWidth + outPos.X + Math.Max(shadowOffset.X, 0))
        {
            inWidth = outWidth - (outPos.X + Math.Max(shadowOffset.X, 0));
        }

        int inHeight = input.Height;
        if (output.Height < inHeight + outPos.Y + Math.Max(shadowOffset.Y, 0))
        {
            inHeight = output.Height - (outPos.Y + Math.Max(shadowOffset.Y, 0));
        }

        if (inWidth <= 1 || inHeight <= 1)
        {
            return;
        }

        // image.cpp:798-800
        int shadowOffsetX = Math.Min(shadowOffset.X, 0);
        int shadowOffsetY = Math.Min(shadowOffset.Y, 0);
        int outStartOffset = outPos.X + shadowOffsetX + input.OffsetX + ((outPos.Y + shadowOffsetY + input.OffsetY) * outWidth);

        int absOffsetX = Math.Abs(shadowOffset.X);
        int absOffsetY = Math.Abs(shadowOffset.Y);

        // image.cpp:806-836: compute the shadow line from the object.
        List<Point> shadowLine = new(Math.Max(absOffsetX, absOffsetY) + 1);
        if (shadowOffset.X == 0)
        {
            int maxY = absOffsetY + shadowOffsetY;
            for (int y = shadowOffsetY; y <= maxY; ++y)
            {
                shadowLine.Add(new Point(0, y));
            }
        }
        else
        {
            double slopeFactor = (double)shadowOffset.Y / shadowOffset.X;
            if (absOffsetX >= absOffsetY)
            {
                int maxX = absOffsetX + shadowOffsetX;
                for (int x = shadowOffsetX; x <= maxX; ++x)
                {
                    shadowLine.Add(new Point(x, (int)Math.Round(x * slopeFactor, MidpointRounding.AwayFromZero)));
                }
            }
            else
            {
                int maxY = absOffsetY + shadowOffsetY;
                for (int y = shadowOffsetY; y <= maxY; ++y)
                {
                    shadowLine.Add(new Point((int)Math.Round(y / slopeFactor, MidpointRounding.AwayFromZero), y));
                }
            }
        }

        int maxX2 = inWidth + absOffsetX;
        int maxY2 = inHeight + absOffsetY;

        // image.cpp:843-847: pointers into the transform layers (null for single layer images).
        bool inSingleLayer = input.IsSingleLayer;
        byte[] inTransform = inSingleLayer ? [] : input.Transform!;
        bool outSingleLayer = output.IsSingleLayer;
        byte[] outTransform = outSingleLayer ? [] : output.Transform!;
        int outTransformOffset = outSingleLayer ? 0 : outStartOffset;

        bool IsTransparent(int offsetX, int offsetY)
        {
            // image.cpp:851-866: outside the sprite, or transform == 1.
            if (offsetX < 0 || offsetY < 0 || offsetX >= inWidth || offsetY >= inHeight)
            {
                return true;
            }

            if (inSingleLayer)
            {
                return false;
            }

            return inTransform[offsetX + (offsetY * inWidth)] == 1;
        }

        ReadOnlySpan<byte> transformTable = PaletteTransformTable.All;

        // image.cpp:868-915
        for (int y = 0; y < maxY2; ++y)
        {
            int offsetY = y + shadowOffsetY;
            for (int x = 0; x < maxX2; ++x)
            {
                int offsetX = x + shadowOffsetX;

                if (!IsTransparent(offsetX, offsetY))
                {
                    // image.cpp:874-877: add a shadow only to the transparent pixels.
                    continue;
                }

                // image.cpp:880-901: walk the shadow line towards the object and strengthen the
                // shadow for every source pixel found (table ids 2..5).
                byte transformTableId = 6;
                foreach (Point shadowLineOffset in shadowLine)
                {
                    int shadowLineOffsetX = offsetX - shadowLineOffset.X;
                    int shadowLineOffsetY = offsetY - shadowLineOffset.Y;

                    if (!IsTransparent(shadowLineOffsetX, shadowLineOffsetY))
                    {
                        --transformTableId;

                        if (transformTableId == 2)
                        {
                            break;
                        }
                    }
                }

                if (transformTableId == 6)
                {
                    continue;
                }

                // image.cpp:906-913: apply the shadow.
                int outOffset = x + (y * outWidth);

                if (!outSingleLayer)
                {
                    int transformOutIndex = outTransformOffset + outOffset;
                    if (outTransform[transformOutIndex] == 0)
                    {
                        // image.cpp:891-896: apply the transform to the out image pixel.
                        int imageIndex = outStartOffset + outOffset;
                        output.Image.Pixels[imageIndex] = transformTable[(transformTableId * PaletteTransformTable.TransformSize) + output.Image.Pixels[imageIndex]];
                    }
                    else if (outTransform[transformOutIndex] > 1 && outTransform[transformOutIndex] < 6)
                    {
                        // image.cpp:897-900: strengthen an existing shadow, limited to 2.
                        outTransform[transformOutIndex] = (byte)(outTransform[transformOutIndex] < 2 + transformTableId ? 2 : outTransform[transformOutIndex] - transformTableId);
                    }
                    else
                    {
                        outTransform[transformOutIndex] = transformTableId;
                    }
                }
                else
                {
                    int imageIndex = outStartOffset + outOffset;
                    output.Image.Pixels[imageIndex] = transformTable[(transformTableId * PaletteTransformTable.TransformSize) + output.Image.Pixels[imageIndex]];
                }
            }
        }
    }

    /// <summary>
    /// Draws the border shadow of a rectangle, <c>addGradientShadowForArea</c> (image.cpp:918-947).
    /// </summary>
    public static void AddGradientShadowForArea(Sprite output, Point outPos, int areaWidth, int areaHeight, int shadowOffset)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (output.Width <= 0 || output.Height <= 0 || outPos.X < 0 || outPos.Y < 0 || shadowOffset < 1)
        {
            return;
        }

        // image.cpp:923-933: shadow at the left side of the area.
        int offsetY = outPos.Y + shadowOffset;
        ApplyTransform(output, outPos.X - shadowOffset, offsetY, shadowOffset, 1, 5);
        ++offsetY;
        ApplyTransform(output, outPos.X - shadowOffset, offsetY, 1, areaHeight, 5);
        ApplyTransform(output, outPos.X - shadowOffset + 1, offsetY, shadowOffset - 1, 1, 4);
        ++offsetY;
        ApplyTransform(output, outPos.X - shadowOffset + 1, offsetY, 1, areaHeight - 4, 4);
        ApplyTransform(output, outPos.X - shadowOffset + 2, offsetY, shadowOffset - 2, 1, 3);
        ++offsetY;
        ApplyTransform(output, outPos.X - shadowOffset + 2, offsetY, 1, areaHeight - 6, 3);
        ApplyTransform(output, outPos.X - shadowOffset + 3, offsetY, shadowOffset - 3, areaHeight - shadowOffset - 3, 2);

        // image.cpp:935-946: shadow at the bottom side of the area.
        offsetY = outPos.Y + areaHeight;
        int shadowBottomEdge = outPos.Y + areaHeight + shadowOffset;
        ApplyTransform(output, outPos.X - shadowOffset + 3, offsetY, areaWidth - 6, shadowOffset - 3, 2);
        ApplyTransform(output, outPos.X - shadowOffset + 2, shadowBottomEdge - 3, areaWidth - 4, 1, 3);
        ApplyTransform(output, outPos.X - shadowOffset + areaWidth - 3, offsetY, 1, shadowOffset - 3, 3);
        ApplyTransform(output, outPos.X - shadowOffset + 1, shadowBottomEdge - 2, areaWidth - 2, 1, 4);
        ApplyTransform(output, outPos.X - shadowOffset + areaWidth - 2, offsetY, 1, shadowOffset - 2, 4);
        ApplyTransform(output, outPos.X - shadowOffset, shadowBottomEdge - 1, areaWidth, 1, 5);
        ApplyTransform(output, outPos.X - shadowOffset + areaWidth - 1, offsetY, 1, shadowOffset, 5);
    }

    /// <summary>
    /// Renders the dithered transition between two images, <c>CreateDitheringTransition</c>
    /// (image.cpp:1537-1777).
    /// </summary>
    /// <param name="input">The image copied into the transition.</param>
    /// <param name="output">The canvas that receives the transition.</param>
    /// <param name="isVertical">True for a left/right symmetric transition, false for a top/bottom one.</param>
    /// <param name="isReverse">Swaps the two halves of the pattern.</param>
    public static void CreateDitheringTransition(
        Sprite input,
        int inX,
        int inY,
        Sprite output,
        int outX,
        int outY,
        int width,
        int height,
        bool isVertical,
        bool isReverse)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        if (!Verify(input, ref inX, ref inY, output, ref outX, ref outY, ref width, ref height))
        {
            return;
        }

        int widthIn = input.Width;
        int offsetIn = (inY * widthIn) + inX;
        byte[] imageIn = input.Image.Pixels;
        bool hasInTransform = !input.IsSingleLayer;
        byte[] transformIn = hasInTransform ? input.Transform! : [];
        int offsetInTransform = offsetIn;

        int widthOut = output.Width;
        int offsetOut = (outY * widthOut) + outX;
        byte[] imageOut = output.Image.Pixels;
        bool hasOutTransform = !output.IsSingleLayer;
        byte[] transformOut = hasOutTransform ? output.Transform! : [];
        int offsetOutTransform = offsetOut;

        if (isVertical)
        {
            // image.cpp:1553-1664.
            int imageInRight = offsetIn + width - 1;
            int imageOutRight = offsetOut + width - 1;
            int transformInRight = hasInTransform ? offsetIn + width - 1 : 0;
            int transformOutRight = hasOutTransform ? offsetOut + width - 1 : 0;

            int halfWidth = width / 2;

            // image.cpp:1562-1590: a symmetric transition; an odd width shifts one line right.
            if (width % 2 == 1)
            {
                if (isReverse)
                {
                    --imageOutRight;
                    --imageInRight;

                    if (hasOutTransform)
                    {
                        --transformOutRight;
                    }

                    if (hasInTransform)
                    {
                        --transformInRight;
                    }
                }
                else
                {
                    ++offsetOut;
                    ++offsetIn;

                    if (hasOutTransform)
                    {
                        ++offsetOutTransform;
                    }

                    if (hasInTransform)
                    {
                        ++offsetInTransform;
                    }
                }
            }

            for (int x = 0; x < halfWidth; ++x)
            {
                // image.cpp:1594-1600
                int stepPower = Math.Min(30, ((halfWidth - x) / 2) + 1);
                int stepY = 1 << stepPower;
                int patternPoint = (stepY / 2) * ((x + halfWidth) % 2);

                for (int y = 0; y < height; ++y)
                {
                    int offsetOutX = y * widthOut;
                    int offsetInX = y * widthIn;
                    int offsetY = y % stepY;

                    if (isReverse == (patternPoint != offsetY))
                    {
                        // image.cpp:1612-1644: copy a single pixel.
                        if (hasInTransform && !hasOutTransform && transformIn[offsetInTransform + offsetInX] == 1)
                        {
                            continue;
                        }

                        imageOut[offsetOut + offsetOutX] = imageIn[offsetIn + offsetInX];

                        if (!hasOutTransform)
                        {
                            continue;
                        }

                        transformOut[offsetOutTransform + offsetOutX] = hasInTransform
                            ? transformIn[offsetInTransform + offsetInX]
                            : (byte)0;
                    }
                    else
                    {
                        if (hasInTransform && !hasOutTransform && transformIn[transformInRight + offsetInX] == 1)
                        {
                            continue;
                        }

                        imageOut[imageOutRight + offsetOutX] = imageIn[imageInRight + offsetInX];

                        if (!hasOutTransform)
                        {
                            continue;
                        }

                        transformOut[transformOutRight + offsetOutX] = hasInTransform
                            ? transformIn[transformInRight + offsetInX]
                            : (byte)0;
                    }
                }

                ++offsetOut;
                --imageOutRight;
                ++offsetIn;
                --imageInRight;

                if (hasOutTransform)
                {
                    ++offsetOutTransform;
                    --transformOutRight;
                }

                if (hasInTransform)
                {
                    ++offsetInTransform;
                    --transformInRight;
                }
            }
        }
        else
        {
            // image.cpp:1665-1777.
            int offsetInBottomOffset = (height - 1) * widthIn;
            int offsetOutBottomOffset = (height - 1) * widthOut;
            int imageInBottom = offsetIn + offsetInBottomOffset;
            int imageOutBottom = offsetOut + offsetOutBottomOffset;
            int transformInBottom = hasInTransform ? offsetIn + offsetInBottomOffset : 0;
            int transformOutBottom = hasOutTransform ? offsetOut + offsetOutBottomOffset : 0;

            int halfHeight = height / 2;

            if (height % 2 == 1)
            {
                if (isReverse)
                {
                    imageOutBottom -= widthOut;
                    imageInBottom -= widthIn;

                    if (hasOutTransform)
                    {
                        transformOutBottom -= widthOut;
                    }

                    if (hasInTransform)
                    {
                        transformInBottom -= widthIn;
                    }
                }
                else
                {
                    offsetOut += widthOut;
                    offsetIn += widthIn;

                    if (hasOutTransform)
                    {
                        offsetOutTransform += widthOut;
                    }

                    if (hasInTransform)
                    {
                        offsetInTransform += widthIn;
                    }
                }
            }

            for (int y = 0; y < halfHeight; ++y)
            {
                int stepPower = Math.Min(30, ((halfHeight - y) / 2) + 1);
                int stepX = 1 << stepPower;
                int patternPoint = (stepX / 2) * ((y + halfHeight) % 2);

                for (int x = 0; x < width; ++x)
                {
                    int offsetX = x % stepX;

                    if (isReverse == (patternPoint != offsetX))
                    {
                        if (hasInTransform && !hasOutTransform && transformIn[offsetInTransform + x] == 1)
                        {
                            continue;
                        }

                        imageOut[offsetOut + x] = imageIn[offsetIn + x];

                        if (!hasOutTransform)
                        {
                            continue;
                        }

                        transformOut[offsetOutTransform + x] = hasInTransform
                            ? transformIn[offsetInTransform + x]
                            : (byte)0;
                    }
                    else
                    {
                        if (hasInTransform && !hasOutTransform && transformIn[transformInBottom + x] == 1)
                        {
                            continue;
                        }

                        imageOut[imageOutBottom + x] = imageIn[imageInBottom + x];

                        if (!hasOutTransform)
                        {
                            continue;
                        }

                        transformOut[transformOutBottom + x] = hasInTransform
                            ? transformIn[transformInBottom + x]
                            : (byte)0;
                    }
                }

                offsetOut += widthOut;
                imageOutBottom -= widthOut;
                offsetIn += widthIn;
                imageInBottom -= widthIn;

                if (hasOutTransform)
                {
                    offsetOutTransform += widthOut;
                    transformOutBottom -= widthOut;
                }

                if (hasInTransform)
                {
                    offsetInTransform += widthIn;
                    transformInBottom -= widthIn;
                }
            }
        }
    }
}
