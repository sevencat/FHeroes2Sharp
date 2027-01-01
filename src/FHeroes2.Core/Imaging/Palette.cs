namespace FHeroes2.Core.Imaging;

/// <summary>
/// A 256 entry indexed palette. The original engine stores palettes as raw 768 byte
/// RGB triples (for example <c>KB.PAL</c> inside <c>heroes2.agg</c>).
/// </summary>
/// <remarks>
/// Port of the game palette in fheroes2 <c>src/engine/image_palette.cpp</c>:
/// <c>PaletteHolder</c> (line 28), <c>setGamePalette</c> (line 101) and
/// <c>getNormalizedRGBGamePalette</c> (line 87). The layout constants are in
/// <c>src/engine/image_palette.h</c>: <c>struct RGB</c> (line 32), <c>paletteSize</c> (line 27) and
/// <c>paletteSizeBytes</c> (line 70).
/// </remarks>
public sealed class Palette
{
    /// <summary>Number of palette entries, <c>fheroes2::paletteSize</c> (image_palette.h:27).</summary>
    public const int ColorCount = 256;

    /// <summary>Size in bytes of a raw palette, <c>fheroes2::paletteSizeBytes</c> (image_palette.h:70).</summary>
    private const int RawSize = ColorCount * 3;

    private readonly RgbaColor[] _colors = new RgbaColor[ColorCount];

    /// <summary>
    /// Creates a palette filled with a grayscale ramp, used when no game data is available.
    /// C#-only fallback: the reference has no equivalent, its <c>PaletteHolder</c> constructor
    /// (image_palette.cpp:41-78) fills the buffer with the temporary startup palette.
    /// </summary>
    public Palette()
    {
        for (int i = 0; i < ColorCount; ++i)
        {
            byte value = (byte)i;
            _colors[i] = new RgbaColor(value, value, value);
        }
    }

    /// <summary>Creates a palette from a raw 768 byte RGB triple table.</summary>
    public Palette(ReadOnlySpan<byte> rawRgb)
    {
        Load(rawRgb);
    }

    public ReadOnlySpan<RgbaColor> Colors => _colors;

    public static int RawPaletteSize => RawSize;

    public RgbaColor this[int index]
    {
        get => _colors[index];
        set => _colors[index] = value;
    }

    public static Palette FromRaw(ReadOnlySpan<byte> rawRgb) => new(rawRgb);

    /// <summary>
    /// Returns the index of the darkest colour, the usual pick for a bar that has to stay readable
    /// under light text. Luminance is weighted like the eye perceives it, and ties keep the lowest
    /// index so the result is stable across calls.
    /// </summary>
    /// <remarks>
    /// C#-only helper, no counterpart in the reference implementation; the luminance weights
    /// (299/587/114) are the standard NTSC ones.
    /// </remarks>
    public byte FindDarkestIndex() => FindExtremeIndex(brightest: false);

    /// <summary>Returns the index of the brightest colour, the counterpart of <see cref="FindDarkestIndex"/>.</summary>
    /// <remarks>C#-only helper, no counterpart in the reference implementation.</remarks>
    public byte FindBrightestIndex() => FindExtremeIndex(brightest: true);

    /// <summary>
    /// Returns the index of the colour closest to <paramref name="color"/>, so painted UI can ask for
    /// "a warm wood tone" without hard coding an index that only holds for one palette. Distance is
    /// squared RGB, and ties keep the lowest index like the other finders.
    /// </summary>
    /// <remarks>
    /// C#-only helper. The reference engine picks the nearest palette entry in
    /// <c>fheroes2::GetColorId</c> (image.cpp:414) with a precomputed RGB to index table.
    /// </remarks>
    public byte FindClosestIndex(RgbaColor color)
    {
        int best = 0;
        int bestDistance = int.MaxValue;

        for (int index = 0; index < _colors.Length; ++index)
        {
            RgbaColor candidate = _colors[index];
            int dr = candidate.R - color.R;
            int dg = candidate.G - color.G;
            int db = candidate.B - color.B;
            int distance = (dr * dr) + (dg * dg) + (db * db);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = index;
            }
        }

        return (byte)best;
    }

    /// <summary>
    /// Loads a palette exactly the way <c>fheroes2::setGamePalette</c> does for <c>KB.PAL</c>:
    /// the file stores 6 bit VGA components (0..63) which are shifted left by two bits, and the
    /// color cycling entries are duplicated into their non-cycling slots (water 231..233/235 ->
    /// 246..249, lava 214..217 -> 250..253) so images render identically without cycling.
    /// </summary>
    /// <remarks>
    /// Port of <c>setGamePalette</c> (image_palette.cpp:101-121):
    /// <list type="number">
    /// <item>6 bit components shifted left by two: <c>getNormalizedRGBGamePalette</c>
    /// (image_palette.cpp:87-99, the loop at line 95 does <c>originalPalette[i] &lt;&lt; 2</c>);</item>
    /// <item>copy the water cycling colors 231, 232, 233 and 235 to 246..249
    /// (image_palette.cpp:114-115);</item>
    /// <item>copy the lava cycling colors 214..217 to 250..253
    /// (image_palette.cpp:118).</item>
    /// </list>
    /// </remarks>
    public static Palette FromGamePalette(ReadOnlySpan<byte> rawVga)
    {
        if (rawVga.Length < RawSize)
        {
            throw new ArgumentException(
                $"A palette needs at least {RawSize} bytes but only {rawVga.Length} were provided.",
                nameof(rawVga));
        }

        Palette palette = new();

        for (int i = 0; i < ColorCount; ++i)
        {
            palette._colors[i] = new RgbaColor(
                (byte)(rawVga[i * 3] << 2),
                (byte)(rawVga[(i * 3) + 1] << 2),
                (byte)(rawVga[(i * 3) + 2] << 2));
        }

        // image_palette.cpp:114-115: water cycling colors copied to their static slots.
        CopyColor(palette, 231, 246);
        CopyColor(palette, 232, 247);
        CopyColor(palette, 233, 248);
        CopyColor(palette, 235, 249);

        // image_palette.cpp:118: lava cycling colors copied to their static slots.
        for (int i = 0; i < 4; ++i)
        {
            CopyColor(palette, 214 + i, 250 + i);
        }

        return palette;
    }

    private static void CopyColor(Palette palette, int source, int destination) =>
        palette._colors[destination] = palette._colors[source];

    /// <summary>C#-only helper: scans the table for the darkest or brightest entry.</summary>
    private byte FindExtremeIndex(bool brightest)
    {
        byte bestIndex = 0;
        int bestScore = brightest ? -1 : int.MaxValue;

        for (int index = 0; index < ColorCount; ++index)
        {
            RgbaColor color = _colors[index];
            int score = (color.R * 299) + (color.G * 587) + (color.B * 114);

            if (brightest ? score > bestScore : score < bestScore)
            {
                bestScore = score;
                bestIndex = (byte)index;
            }
        }

        return bestIndex;
    }

    /// <summary>Loads a raw 768 byte RGB table, the counterpart of <c>RGB</c> in image_palette.h:32.</summary>
    public void Load(ReadOnlySpan<byte> rawRgb)
    {
        if (rawRgb.Length < RawSize)
        {
            throw new ArgumentException(
                $"A palette needs at least {RawSize} bytes but only {rawRgb.Length} were provided.",
                nameof(rawRgb));
        }

        for (int i = 0; i < ColorCount; ++i)
        {
            _colors[i] = new RgbaColor(rawRgb[i * 3], rawRgb[(i * 3) + 1], rawRgb[(i * 3) + 2]);
        }
    }

    /// <summary>Writes the palette back as 768 raw RGB bytes.</summary>
    public byte[] ToRaw()
    {
        byte[] raw = new byte[RawSize];
        for (int i = 0; i < ColorCount; ++i)
        {
            raw[i * 3] = _colors[i].R;
            raw[(i * 3) + 1] = _colors[i].G;
            raw[(i * 3) + 2] = _colors[i].B;
        }

        return raw;
    }

    public Palette Clone()
    {
        Palette copy = new();
        _colors.CopyTo(copy._colors, 0);
        return copy;
    }
}
