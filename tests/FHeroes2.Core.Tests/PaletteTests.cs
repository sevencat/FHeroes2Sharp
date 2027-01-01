using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Tests;

public sealed class PaletteTests
{
    [Fact]
    public void Palette_RoundTripsRawTable()
    {
        byte[] raw = new byte[Palette.RawPaletteSize];
        for (int i = 0; i < 256; ++i)
        {
            raw[i * 3] = (byte)i;
            raw[(i * 3) + 1] = (byte)(255 - i);
            raw[(i * 3) + 2] = 0x42;
        }

        Palette palette = new(raw);

        Assert.Equal(new RgbaColor(0, 255, 0x42), palette[0]);
        Assert.Equal(new RgbaColor(255, 0, 0x42), palette[255]);
        Assert.Equal(raw, palette.ToRaw());
    }

    [Fact]
    public void FromGamePalette_NormalizesSixBitComponents()
    {
        byte[] raw = new byte[Palette.RawPaletteSize];
        raw[0] = 63;
        raw[1] = 1;
        raw[2] = 0;

        Palette palette = Palette.FromGamePalette(raw);

        Assert.Equal(new RgbaColor(252, 4, 0), palette[0]);
    }

    [Fact]
    public void FromGamePalette_DuplicatesCyclingColors()
    {
        byte[] raw = new byte[Palette.RawPaletteSize];
        for (int index = 0; index < Palette.ColorCount; ++index)
        {
            raw[index * 3] = (byte)index;
            raw[(index * 3) + 1] = (byte)index;
            raw[(index * 3) + 2] = (byte)index;
        }

        Palette palette = Palette.FromGamePalette(raw);

        // Water cycling colors.
        Assert.Equal(palette[231], palette[246]);
        Assert.Equal(palette[233], palette[248]);
        Assert.Equal(palette[235], palette[249]);

        // Lava cycling colors.
        Assert.Equal(palette[214], palette[250]);
        Assert.Equal(palette[217], palette[253]);
    }

    [Fact]
    public void Palette_RejectsShortInput()
    {
        Assert.Throws<ArgumentException>(() => new Palette(new byte[100]));
    }

    [Fact]
    public void Palette_DefaultIsGrayscaleRamp()
    {
        Palette palette = new();

        Assert.Equal(new RgbaColor(0, 0, 0), palette[0]);
        Assert.Equal(new RgbaColor(255, 255, 255), palette[255]);
    }

    [Fact]
    public void Palette_FindExtremeIndices_FollowLuminance()
    {
        byte[] raw = new byte[Palette.RawPaletteSize];
        for (int index = 0; index < Palette.ColorCount; ++index)
        {
            raw[index * 3] = 40;
            raw[(index * 3) + 1] = 40;
            raw[(index * 3) + 2] = 40;
        }

        // A dark blue is darker than a medium grey even though the raw channel values suggest
        // otherwise; the brightest entry is the white one, not the most saturated one.
        raw[10 * 3] = 0;
        raw[(10 * 3) + 1] = 0;
        raw[(10 * 3) + 2] = 20;
        raw[200 * 3] = 63;
        raw[(200 * 3) + 1] = 63;
        raw[(200 * 3) + 2] = 63;

        Palette palette = Palette.FromGamePalette(raw);

        Assert.Equal(10, palette.FindDarkestIndex());
        Assert.Equal(200, palette.FindBrightestIndex());
    }

    [Fact]
    public void Palette_FindExtremeIndices_KeepTheLowestIndexOfATie()
    {
        Palette palette = new(rawRgb: new byte[Palette.RawPaletteSize]);

        Assert.Equal(0, palette.FindDarkestIndex());
        Assert.Equal(0, palette.FindBrightestIndex());
    }

    [Fact]
    public void Palette_FindClosestIndex_ReturnsTheNearestEntry()
    {
        byte[] raw = new byte[Palette.RawPaletteSize];
        for (int index = 0; index < Palette.ColorCount; ++index)
        {
            raw[index * 3] = 255;
            raw[(index * 3) + 1] = 255;
            raw[(index * 3) + 2] = 255;
        }

        // Two warm browns: the query must land on the nearer one, not just on "some dark colour".
        raw[40 * 3] = 74;
        raw[(40 * 3) + 1] = 44;
        raw[(40 * 3) + 2] = 18;
        raw[90 * 3] = 38;
        raw[(90 * 3) + 1] = 22;
        raw[(90 * 3) + 2] = 10;

        Palette palette = new(raw);

        Assert.Equal(40, palette.FindClosestIndex(new RgbaColor(70, 40, 20)));
        Assert.Equal(90, palette.FindClosestIndex(new RgbaColor(40, 24, 12)));
    }

    [Fact]
    public void RgbaColor_PacksAsAbgr8888()
    {
        RgbaColor color = new(0x11, 0x22, 0x33, 0x44);

        Assert.Equal(0x44332211u, color.ToPackedAbgr());
    }
}
