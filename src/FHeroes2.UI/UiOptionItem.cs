using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;

namespace FHeroes2.UI;

/// <summary>
/// Text widths of the option rows, the equivalent of <c>fheroes2::UiOptionTextWidth</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_option_item.h:31-35</c>).
/// </summary>
public static class UiOptionTextWidth
{
    public const int TwoElementsRow = 113;
    public const int ThreeElementsRow = 87;
}

/// <summary>
/// The option-row drawing functions of the game settings dialog, the equivalent of
/// <c>src/fheroes2/gui/ui_option_item.cpp:39-176</c>. The layout constants live in
/// <see cref="UiOptionLayout"/>.
/// </summary>
public static class UiOptionLayout
{
    /// <summary><c>threeOptionsStepX</c> (ui_option_item.h:38).</summary>
    public const int ThreeOptionsStepX = 92;

    /// <summary><c>twoOptionsStepX</c> (ui_option_item.h:41).</summary>
    public const int TwoOptionsStepX = 118;

    /// <summary><c>optionsStepY</c> (ui_option_item.h:44).</summary>
    public const int OptionsStepY = 110;

    /// <summary><c>threeOptionsOffsetX</c> (ui_option_item.h:47).</summary>
    public const int ThreeOptionsOffsetX = 20;

    /// <summary><c>twoOptionsOffsetX</c> (ui_option_item.h:50).</summary>
    public const int TwoOptionsOffsetX = 53;

    /// <summary><c>optionsOffsetY</c> (ui_option_item.h:53).</summary>
    public const int OptionsOffsetY = 31;

    /// <summary><c>optionIconSize</c> (ui_option_item.h:56).</summary>
    public const int OptionIconSize = 65;
}

/// <summary>
/// The option-row widgets of the game settings dialog, the equivalent of
/// <c>src/fheroes2/gui/ui_option_item.cpp</c> (drawOption 42-59, drawScrollSpeed 61-96,
/// drawInterfaceType 98-121, drawCursorType 123-135, drawHotKeyOptions 137-140,
/// drawAudioOptions 142-145, drawGraphics 147-150, drawLanguage 152-159,
/// drawTextSupportModeOptions 161-175).
/// </summary>
public static class UiOptionItem
{
    /// <summary><c>textVerticalOffset</c> (ui_option_item.cpp:37).</summary>
    private const int TextVerticalOffset = 12;

    /// <summary><c>nameVerticalOffset</c> (ui_option_item.cpp:38).</summary>
    private const int NameVerticalOffset = 6;

    /// <summary>
    /// <c>fheroes2::drawOption</c> (ui_option_item.cpp:42-59): draws the icon with its gradient
    /// shadow and the two small-white text lines around it: the title above the icon and the
    /// value below.
    /// </summary>
    public static void DrawOption(IcnAssets? assets, Sprite display, Rect optionRoi, Sprite icon, string titleText, string valueText, int textMaxWidth)
    {
        DialogText title = new(assets, titleText, FontType.SmallWhite);
        DialogText name = new(assets, valueText, FontType.SmallWhite);

        // Calculate the text field left border position to horizontally align the text to the icon center.
        int textHorizontalOffset = optionRoi.X + (icon.Width - textMaxWidth) / 2;

        // ui_option_item.cpp:52-53: the title is bottom-aligned above the icon (the wrapped
        // height difference pushes the first line down), the value is drawn below the icon.
        title.Draw(textHorizontalOffset, optionRoi.Y - TextVerticalOffset + title.Height() - title.Height(textMaxWidth), textMaxWidth, display);
        name.Draw(textHorizontalOffset, optionRoi.Y + optionRoi.Height + NameVerticalOffset, textMaxWidth, display);

        ImageOps.Copy(icon, 0, 0, display, optionRoi.X, optionRoi.Y, icon.Width, icon.Height);
        ImageOps.AddGradientShadow(icon, display, new Point(optionRoi.X, optionRoi.Y), new Point(-5, 5));
    }

    /// <summary><c>fheroes2::drawScrollSpeed</c> (ui_option_item.cpp:61-96): the adventure map scroll speed row.</summary>
    public static void DrawScrollSpeed(IcnAssets assets, Sprite display, Rect optionRoi, int speed)
    {
        string scrollSpeedIconIcn = IcnFiles.Spanel;
        int scrollSpeedIconId = 0;
        string scrollSpeedName;

        if (speed == (int)AdventureMapScrollSpeed.None)
        {
            scrollSpeedName = UiText.Translate("Off");
            scrollSpeedIconIcn = IcnFiles.Spanel;
            scrollSpeedIconId = 9;
        }
        else if (speed == (int)AdventureMapScrollSpeed.Slow)
        {
            scrollSpeedName = UiText.Translate("Slow");
            scrollSpeedIconIcn = IcnFiles.CSpanel;
            scrollSpeedIconId = 0;
        }
        else if (speed == (int)AdventureMapScrollSpeed.Normal)
        {
            scrollSpeedName = UiText.Translate("Normal");
            scrollSpeedIconIcn = IcnFiles.CSpanel;
            scrollSpeedIconId = 0;
        }
        else if (speed == (int)AdventureMapScrollSpeed.Fast)
        {
            scrollSpeedName = UiText.Translate("Fast");
            scrollSpeedIconIcn = IcnFiles.CSpanel;
            scrollSpeedIconId = 1;
        }
        else if (speed == (int)AdventureMapScrollSpeed.VeryFast)
        {
            scrollSpeedName = UiText.Translate("Very Fast");
            scrollSpeedIconIcn = IcnFiles.CSpanel;
            scrollSpeedIconId = 2;
        }
        else
        {
            scrollSpeedName = string.Empty;
        }

        Sprite scrollSpeedIcon = assets.GetImage(scrollSpeedIconIcn, scrollSpeedIconId);
        DrawOption(assets, display, optionRoi, scrollSpeedIcon, UiText.Translate("Scroll Speed"), scrollSpeedName, UiOptionTextWidth.TwoElementsRow);
    }

    /// <summary><c>fheroes2::drawInterfaceType</c> (ui_option_item.cpp:98-121).</summary>
    public static void DrawInterfaceType(IcnAssets assets, Sprite display, Rect optionRoi, InterfaceType interfaceType, int textMaxWidth)
    {
        int icnInx = 15;
        string value;
        switch (interfaceType)
        {
            case InterfaceType.Dynamic:
                value = UiText.Translate("Dynamic");
                break;
            case InterfaceType.Good:
                icnInx = 16;
                value = UiText.Translate("Good");
                break;
            case InterfaceType.Evil:
                icnInx = 17;
                value = UiText.Translate("Evil");
                break;
            default:
                value = string.Empty;
                break;
        }

        DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.Spanel, icnInx), UiText.Translate("Interface Type"), value, textMaxWidth);
    }

    /// <summary><c>fheroes2::drawCursorType</c> (ui_option_item.cpp:123-135).</summary>
    public static void DrawCursorType(IcnAssets assets, Sprite display, Rect optionRoi, bool isMonochromeCursor, int textMaxWidth)
    {
        if (isMonochromeCursor)
        {
            DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.Spanel, 20), UiText.Translate("Mouse Cursor"), UiText.Translate("Black & White"), textMaxWidth);
        }
        else
        {
            DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.Spanel, 21), UiText.Translate("Mouse Cursor"), UiText.Translate("Color"), textMaxWidth);
        }
    }

    /// <summary><c>fheroes2::drawHotKeyOptions</c> (ui_option_item.cpp:137-140).</summary>
    public static void DrawHotKeyOptions(IcnAssets assets, Sprite display, Rect optionRoi, int textMaxWidth)
    {
        DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.GameOptionIcon, 0), UiText.Translate("Hot Keys"), UiText.Translate("Configure"), textMaxWidth);
    }

    /// <summary><c>fheroes2::drawAudioOptions</c> (ui_option_item.cpp:142-145).</summary>
    public static void DrawAudioOptions(IcnAssets assets, Sprite display, Rect optionRoi, int textMaxWidth)
    {
        DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.Spanel, 1), UiText.Translate("Audio"), UiText.Translate("Settings"), textMaxWidth);
    }

    /// <summary><c>fheroes2::drawGraphics</c> (ui_option_item.cpp:147-150).</summary>
    public static void DrawGraphics(IcnAssets assets, Sprite display, Rect optionRoi, int textMaxWidth)
    {
        DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.GameOptionIcon, 1), UiText.Translate("Graphics"), UiText.Translate("Settings"), textMaxWidth);
    }

    /// <summary>
    /// <c>fheroes2::drawLanguage</c> (ui_option_item.cpp:152-159): the option shows the language
    /// name, translated in the selected language itself (<c>LanguageSwitcher</c> in the reference).
    /// </summary>
    public static void DrawLanguage(IcnAssets assets, Sprite display, Rect optionRoi, string languageAbbreviation, int textMaxWidth)
    {
        SupportedLanguage currentLanguage = Languages.GetLanguageFromAbbreviation(languageAbbreviation);

        DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.Spanel, 18), UiText.Translate("Language"),
            Languages.GetLanguageName(currentLanguage, UiText.Current), textMaxWidth);
    }

    /// <summary><c>fheroes2::drawTextSupportModeOptions</c> (ui_option_item.cpp:161-175).</summary>
    public static void DrawTextSupportModeOptions(IcnAssets assets, Sprite display, Rect optionRoi, bool isEnabled, int textMaxWidth)
    {
        if (isEnabled)
        {
            DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.CSpanel, 4), UiText.Translate("Text Support"), UiText.Translate("On"), textMaxWidth);
        }
        else
        {
            DrawOption(assets, display, optionRoi, assets.GetImage(IcnFiles.Spanel, 9), UiText.Translate("Text Support"), UiText.Translate("Off"), textMaxWidth);
        }
    }
}

/// <summary>
/// The translation state used by the widgets: a <see cref="GameText"/> catalog whose current
/// language is selected by <c>fheroes2::LanguageSwitcher</c> / <c>Translation::setLanguage</c>
/// in the reference. The game sets <see cref="Current"/> to the active catalog; tests set their own.
/// </summary>
public static class UiText
{
    /// <summary>The catalog used by the tr-calls of the option rows (<c>_()</c> in the reference).</summary>
    public static GameText Current { get; set; } = new();

    /// <summary><c>_( text )</c>: translation through <see cref="Current"/>.</summary>
    public static string Translate(string text) => Current.GetText(text);
}
