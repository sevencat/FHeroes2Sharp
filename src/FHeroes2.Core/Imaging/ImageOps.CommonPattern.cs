namespace FHeroes2.Core.Imaging;

/// <summary>
/// <c>ExtractCommonPattern</c> (image.cpp:2172-2240) and <c>FilterOnePixelNoise</c>
/// (image.cpp:2291-2350), the two helpers of <c>processICN</c> (game_assets.cpp:2819-2826,
/// 1944-1947 and 2232-2233).
/// </summary>
public static partial class ImageOps
{
    /// <summary>
    /// <c>fheroes2::ExtractCommonPattern( const std::vector&lt;const Image *&gt; &amp; input )</c>
    /// (image.cpp:2172-2240): returns an image that holds only the pixels (and transform values)
    /// which are identical in every input; the differing pixels stay transparent (transform 1).
    /// </summary>
    public static Sprite ExtractCommonPattern(IReadOnlyList<Sprite> input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.Count == 0)
        {
            return new Sprite(0, 0);
        }

        if (input.Count == 1)
        {
            return input[0].Clone();
        }

        Sprite first = input[0];
        if (first.Width == 0 || first.Height == 0)
        {
            return new Sprite(0, 0);
        }

        int width = first.Width;
        int height = first.Height;
        for (int i = 1; i < input.Count; ++i)
        {
            if (input[i].Width != width || input[i].Height != height)
            {
                return new Sprite(0, 0);
            }
        }

        Sprite output = new(width, height);
        output.Reset();

        byte[] outPixels = output.Image.Pixels;
        byte[] outTransform = output.Transform!;

        for (int index = 0; index < width * height; ++index)
        {
            bool isEqual = true;
            byte firstPixel = first.Image.Pixels[index];
            byte[]? firstTransform = first.Transform;

            for (int i = 1; i < input.Count; ++i)
            {
                Sprite other = input[i];
                if (firstPixel != other.Image.Pixels[index])
                {
                    isEqual = false;
                    break;
                }

                // image.cpp:2217-2220: transform values only matter when both layers exist.
                if (firstTransform is not null && other.Transform is not null && firstTransform[index] != other.Transform[index])
                {
                    isEqual = false;
                    break;
                }
            }

            if (isEqual)
            {
                outPixels[index] = firstPixel;
                outTransform[index] = firstTransform is null ? (byte)0 : firstTransform[index];
            }
        }

        return output;
    }

    /// <summary>
    /// <c>fheroes2::FilterOnePixelNoise( const Image &amp; input )</c> (image.cpp:2291-2350):
    /// keeps only the visible pixels that have at least one visible neighbour in the X and Y
    /// direction; everything else becomes transparent (transform 1).
    /// </summary>
    public static Sprite FilterOnePixelNoise(Sprite input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.Width < 3 || input.Height < 3)
        {
            return input;
        }

        int width = input.Width;
        int height = input.Height;

        Sprite output = new(width, height);
        if (input.IsSingleLayer)
        {
            output.DisableTransformLayer();
        }

        output.Reset();

        byte[] inPixels = input.Image.Pixels;
        byte[] outPixels = output.Image.Pixels;

        if (input.IsSingleLayer)
        {
            // image.cpp:2320-2331: for single layer images only the four corners are kept.
            for (int y = 0; y < height; ++y)
            {
                for (int x = 0; x < width; ++x)
                {
                    if ((x == 0 || x == width - 1) && (y == 0 || y == height - 1))
                    {
                        outPixels[(y * width) + x] = inPixels[(y * width) + x];
                    }
                }
            }

            return output;
        }

        byte[] inTransform = input.Transform!;
        byte[] outTransform = output.Transform!;

        for (int y = 0; y < height; ++y)
        {
            for (int x = 0; x < width; ++x)
            {
                int index = (y * width) + x;
                if (inTransform[index] != 0)
                {
                    continue;
                }

                // image.cpp:2333-2337: a visible neighbour in the same row and the same column.
                bool horizontalNeighbour = x == 0 || x == width - 1 || inTransform[index - 1] == 0 || inTransform[index + 1] == 0;
                bool verticalNeighbour = y == 0 || y == height - 1 || inTransform[index - width] == 0 || inTransform[index + width] == 0;
                if (horizontalNeighbour && verticalNeighbour)
                {
                    outTransform[index] = 0;
                    outPixels[index] = inPixels[index];
                }
            }
        }

        return output;
    }
}
