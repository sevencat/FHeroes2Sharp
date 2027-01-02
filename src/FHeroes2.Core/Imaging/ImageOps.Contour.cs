using System.Diagnostics;

namespace FHeroes2.Core.Imaging;

public static partial class ImageOps
{
    /// <summary>
    /// <c>fheroes2::CreateContour</c> (fheroes2 <c>src/engine/image.cpp:1490-1531</c>): returns a
    /// sprite with <paramref name="value"/> drawn on transparent pixels (and shadows) adjacent to
    /// opaque pixels of <paramref name="image"/>.
    /// </summary>
    public static Sprite CreateContour(Sprite image, byte value)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (image.Width <= 0 || image.Height <= 0 || image.IsSingleLayer)
        {
            // A contour can be created only for non-empty images with the transform layer.
            Debug.Assert(false);
            return new Sprite(0, 0);
        }

        int width = image.Width;
        int height = image.Height;

        Sprite contour = new(width, height);
        contour.Reset();
        if (width < 2 || height < 2)
        {
            return contour;
        }

        byte[] inTransform = image.Transform!;
        byte[] outImage = contour.Image.Pixels;
        byte[] outTransform = contour.Transform!;

        int reducedWidth = width - 1;
        int reducedHeight = height - 1;

        for (int y = 0; y < height; ++y)
        {
            bool isNotTopRow = y > 0;
            bool isNotBottomRow = y < reducedHeight;
            int rowOffset = y * width;

            for (int x = 0; x < width; ++x)
            {
                byte transform = inTransform[rowOffset + x];

                // Draw contour only on transparent pixel ( 1 ) or shadow ( 2 - 5 ).
                if (transform > 0 && transform < 6
                    && ((x > 0 && inTransform[rowOffset + x - 1] == 0)
                        || (x < reducedWidth && inTransform[rowOffset + x + 1] == 0)
                        || (isNotTopRow && inTransform[rowOffset - width + x] == 0)
                        || (isNotBottomRow && inTransform[rowOffset + width + x] == 0)))
                {
                    outImage[rowOffset + x] = value;
                    outTransform[rowOffset + x] = 0;
                }
            }
        }

        return contour;
    }
}
