namespace FHeroes2.Assets.Tests;

/// <summary>Reads the 8 bit indexed BMP files written by <c>fheroes2::Save</c> (SDL_SaveBMP).</summary>
internal static class BmpTestHelper
{
    /// <summary>
    /// Reads an 8 bit indexed BMP and returns its pixels in top-down order.
    /// SDL_SaveBMP writes bottom-up rows padded to a multiple of four bytes.
    /// </summary>
    public static byte[] ReadIndexedBmp(byte[] bmp, out int width, out int height)
    {
        width = BitConverter.ToInt32(bmp, 18);
        height = BitConverter.ToInt32(bmp, 22);
        int bitsPerPixel = BitConverter.ToUInt16(bmp, 28);
        if (bitsPerPixel != 8)
        {
            throw new InvalidDataException($"Expected an 8 bit BMP, got {bitsPerPixel} bpp.");
        }

        int pixelOffset = BitConverter.ToInt32(bmp, 10);
        int rowSize = (((width * bitsPerPixel) + 31) / 32) * 4;

        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; ++y)
        {
            int bmpRow = height - 1 - y;
            Buffer.BlockCopy(bmp, pixelOffset + (bmpRow * rowSize), pixels, y * width, width);
        }

        return pixels;
    }
}
