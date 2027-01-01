namespace FHeroes2.Assets.Fonts;

/// <summary>
/// Size of a text font, the equivalent of <c>fheroes2::FontSize</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_text.h:38-46</c>). The numeric values match the C++ enum.
/// </summary>
public enum FontSize : byte
{
    /// <summary>Eight pixel tall letters from <c>SMALFONT.ICN</c> (line height 11).</summary>
    Small = 0,

    /// <summary>Thirteen pixel tall letters from <c>FONT.ICN</c> (line height 17).</summary>
    Normal = 1,

    /// <summary>Scaled <c>FONT.ICN</c> (line height 33).</summary>
    Large = 2,

    /// <summary>Button font released state (line height 15, button colour WHITE or GRAY).</summary>
    ButtonReleased = 3,

    /// <summary>Button font pressed state (line height 15, button colour WHITE or GRAY).</summary>
    ButtonPressed = 4,
}

/// <summary>
/// Colour of a text font, the equivalent of <c>fheroes2::FontColor</c> (ui_text.h:48-55).
/// </summary>
public enum FontColor : byte
{
    White = 0,
    Gray = 1,
    Yellow = 2,
    GoldenGradient = 3,
    SilverGradient = 4,
}

/// <summary>
/// A font used to draw text, the equivalent of <c>fheroes2::FontType</c> (ui_text.h:57-100).
/// </summary>
public readonly record struct FontType(FontSize Size, FontColor Color)
{
    public static FontType NormalWhite => new(FontSize.Normal, FontColor.White);

    public static FontType NormalYellow => new(FontSize.Normal, FontColor.Yellow);

    public static FontType SmallWhite => new(FontSize.Small, FontColor.White);

    public static FontType SmallYellow => new(FontSize.Small, FontColor.Yellow);

    public static FontType LargeWhite => new(FontSize.Large, FontColor.White);

    public static FontType ButtonReleasedWhite => new(FontSize.ButtonReleased, FontColor.White);
}
