using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Fonts;

/// <summary>
/// The four generated button fonts of fheroes2: good released/pressed and evil released/pressed.
/// </summary>
/// <remarks>
/// Port of the button font generation of <c>src/fheroes2/gui/ui_font.cpp</c>:
/// <c>generateGoodButtonFontBaseShape</c> (4948-5602, in <see cref="ButtonFontBaseShape"/>),
/// the letter effects (119-144), <c>addContour</c> (80-117) and <c>updateButtonFont</c> (146-166).
/// The original game has no button font files: the engine builds them at run time from the
/// base shape.
/// </remarks>
public static class ButtonFonts
{
    /// <summary><c>buttonGoodReleasedColor</c> (ui_font.cpp:41).</summary>
    public const byte GoodReleasedColor = 56;

    /// <summary><c>buttonGoodPressedColor</c> (ui_font.cpp:42).</summary>
    public const byte GoodPressedColor = 62;

    /// <summary><c>buttonEvilReleasedColor</c> (ui_font.cpp:43).</summary>
    public const byte EvilReleasedColor = 30;

    /// <summary><c>buttonEvilPressedColor</c> (ui_font.cpp:44).</summary>
    public const byte EvilPressedColor = 36;

    /// <summary><c>buttonContourColor</c> (ui_font.cpp:45).</summary>
    public const byte ContourColor = 10;

    private static readonly object Sync = new();
    private static ButtonFontSet? _cached;

    /// <summary>
    /// Returns the four glyph tables indexed by character code (128 glyphs, ASCII).
    /// The tables are generated once and cached.
    /// </summary>
    public static ButtonFontSet Get()
    {
        lock (Sync)
        {
            return _cached ??= Build();
        }
    }

    private static ButtonFontSet Build()
    {
        Sprite[] goodReleased = ButtonFontBaseShape.Build();
        int count = goodReleased.Length;
        Sprite[] goodPressed = new Sprite[count];
        Sprite[] evilReleased = new Sprite[count];
        Sprite[] evilPressed = new Sprite[count];

        for (int i = 0; i < count; ++i)
        {
            goodPressed[i] = goodReleased[i].Clone();

            // ui_font.cpp:156-164: effects are applied in this order on the good tables.
            ApplyGoodButtonReleasedLetterEffects(goodReleased[i]);
            ApplyGoodButtonPressedLetterEffects(goodPressed[i]);

            evilReleased[i] = goodReleased[i].Clone();
            evilPressed[i] = goodPressed[i].Clone();

            ApplyEvilButtonReleasedLetterEffects(evilReleased[i]);
            ApplyEvilButtonPressedLetterEffects(evilPressed[i]);
        }

        return new ButtonFontSet(goodReleased, goodPressed, evilReleased, evilPressed);
    }

    /// <summary>ui_font.cpp:119-125.</summary>
    private static void ApplyGoodButtonReleasedLetterEffects(Sprite letter)
    {
        ImageOps.UpdateShadow(letter, new Point(1, -1), 2, true);
        ImageOps.UpdateShadow(letter, new Point(2, -2), 4, true);
        AddContour(letter, new Point(-1, 1), ContourColor);
        ImageOps.UpdateShadow(letter, new Point(-1, 1), 7, true);
    }

    /// <summary>ui_font.cpp:127-134.</summary>
    private static void ApplyGoodButtonPressedLetterEffects(Sprite letter)
    {
        ImageOps.ReplaceColorId(letter, GoodReleasedColor, GoodPressedColor);
        ImageOps.UpdateShadow(letter, new Point(1, -1), 2, true);
        ImageOps.UpdateShadow(letter, new Point(-1, 1), 7, true);
        ImageOps.UpdateShadow(letter, new Point(-2, 2), 8, true);
    }

    /// <summary>ui_font.cpp:136-139.</summary>
    private static void ApplyEvilButtonReleasedLetterEffects(Sprite letter) =>
        ImageOps.ReplaceColorId(letter, GoodReleasedColor, EvilReleasedColor);

    /// <summary>ui_font.cpp:141-144.</summary>
    private static void ApplyEvilButtonPressedLetterEffects(Sprite letter) =>
        ImageOps.ReplaceColorId(letter, GoodPressedColor, EvilPressedColor);

    /// <summary>
    /// <c>addContour( Sprite &amp; input, contourOffset, colorId )</c> (ui_font.cpp:80-117):
    /// creates a contour pixel around the solid pixels of the letter. Returns the modified
    /// sprite (the input is replaced in place since the reference assigns the result back to
    /// the same variable).
    /// </summary>
    private static void AddContour(Sprite letter, Point contourOffset, byte colorId)
    {
        if (letter.Width <= 0 || letter.Height <= 0 || letter.IsSingleLayer || contourOffset.X > 0 || contourOffset.Y < 0
            || -contourOffset.X >= letter.Width || contourOffset.Y >= letter.Height)
        {
            return;
        }

        int imageWidth = letter.Width;
        int width = imageWidth + contourOffset.X;
        int height = letter.Height - contourOffset.Y;
        int offsetY = imageWidth * contourOffset.Y;

        byte[] pixels = letter.Image.Pixels;
        byte[] transform = letter.Transform!;

        // The reference copies the sprite to 'output' and then modifies 'output' using the
        // 'input' transform layer as the source. In the single sprite the input is copied back
        // into the letter, so the transform is read from itself while writing.
        byte[] sourceTransform = (byte[])transform.Clone();

        // Pointer arithmetic of the reference, translated literally:
        //   transformInY  = input.transform() - contourOffset.x   (an offset from the image start)
        //   transformOutY = output.transform() + offsetY
        // Both then advance imageWidth per row; the inner loop walks 'width' columns.
        int inRowStart = -contourOffset.X;
        int outRowStart = offsetY;

        for (int y = 0; y < height; ++y)
        {
            int outRow = outRowStart + (imageWidth * y);
            int inRow = inRowStart + (imageWidth * y);

            for (int x = 0; x < width; ++x)
            {
                int outIndex = outRow + x;
                int inIndex = inRow + x;

                if (transform[outIndex] == 1
                    && (sourceTransform[inIndex] == 0
                        || (sourceTransform[inIndex + contourOffset.X] == 0 && sourceTransform[inIndex + offsetY] == 0)))
                {
                    pixels[outIndex] = colorId;
                    transform[outIndex] = 0;
                }
            }
        }
    }
}

/// <summary>The four button font glyph tables, indexed by character code.</summary>
public sealed class ButtonFontSet
{
    public ButtonFontSet(Sprite[] goodReleased, Sprite[] goodPressed, Sprite[] evilReleased, Sprite[] evilPressed)
    {
        GoodReleased = goodReleased;
        GoodPressed = goodPressed;
        EvilReleased = evilReleased;
        EvilPressed = evilPressed;
    }

    public Sprite[] GoodReleased { get; }

    public Sprite[] GoodPressed { get; }

    public Sprite[] EvilReleased { get; }

    public Sprite[] EvilPressed { get; }
}
