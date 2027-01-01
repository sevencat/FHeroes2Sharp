using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Fonts;

/// <summary>
/// The base font fix-ups of <c>processICN()</c> for <c>FONT.ICN</c> / <c>SMALFONT.ICN</c>, the
/// equivalent of <c>modifyBaseNormalFont</c> (fheroes2 <c>src/fheroes2/gui/ui_font.cpp:6852-7044</c>)
/// and <c>modifyBaseSmallFont</c> (7046-7149), plus the letter shadow helpers
/// (<c>updateNormalFontLetterShadow</c>, ui_font.cpp:54-62).
/// </summary>
/// <remarks>
/// Only the English (resource language) branch is ported: the French/language-specific
/// replacements inside the original functions exist for localized assets. The tables passed in
/// are the raw ICN arrays indexed from the space character (index = char - 0x20).
/// </remarks>
public static class BaseFontModifier
{
    /// <summary><c>updateNormalFontLetterShadow</c> (ui_font.cpp:54-57): <c>updateShadow( letter, {-1,2}, 2, false )</c>.</summary>
    private static void UpdateNormalFontLetterShadow(Sprite letter) =>
        ImageOps.UpdateShadow(letter, new Point(-1, 2), 2, false);

    /// <summary><c>updateSmallFontLetterShadow</c> (ui_font.cpp:59-62): <c>updateShadow( letter, {-1,1}, 2, true )</c>.</summary>
    private static void UpdateSmallFontLetterShadow(Sprite letter) =>
        ImageOps.UpdateShadow(letter, new Point(-1, 1), 2, true);

    private static Sprite G(List<Sprite> icnVsSprite, int charCode) => icnVsSprite[charCode - 32];

    /// <summary><c>modifyBaseNormalFont</c> (ui_font.cpp:6852-7044), English branch.</summary>
    public static void ModifyBaseNormalFont(List<Sprite> icnVsSprite)
    {
        if (icnVsSprite.Count < 96)
        {
            return;
        }

        // $ (dollar sign). Fix position.
        G(icnVsSprite, 36).SetPosition(0, 2);

        // Remove white line from % symbol
        ImageOps.FillTransform(G(icnVsSprite, 37), 5, 0, 5, 1, 1);
        ImageOps.FillTransform(G(icnVsSprite, 37), 6, 2, 2, 1, 1);
        UpdateNormalFontLetterShadow(G(icnVsSprite, 37));

        // & (ampersand). Fix position.
        G(icnVsSprite, 38).SetPosition(0, 1);

        // Move "-" further down
        Sprite dash = G(icnVsSprite, 45);
        dash.SetPosition(dash.OffsetX, dash.OffsetY + 1);
        UpdateNormalFontLetterShadow(dash);

        // Add the '\' character.
        Sprite backslash = G(icnVsSprite, 92);
        backslash.Resize(8, 14);
        backslash.Reset();
        ImageOps.Blit(G(icnVsSprite, 47), 0, 0, backslash, 1, 0, 7, 12, true);
        backslash.SetPosition(G(icnVsSprite, 47).OffsetX, G(icnVsSprite, 47).OffsetY);
        UpdateNormalFontLetterShadow(backslash);

        // Proper lowercase k.
        Sprite lowerK = G(icnVsSprite, 107);
        Sprite lowerKSource = G(icnVsSprite, 75);
        ImageOps.FillTransform(lowerK, 4, 1, 5, 8, 1);
        ImageOps.Copy(lowerKSource, 6, 5, lowerK, 4, 7, 3, 1);
        ImageOps.Copy(lowerKSource, 6, 4, lowerK, 4, 6, 4, 1);
        ImageOps.Copy(lowerKSource, 7, 4, lowerK, 6, 5, 3, 1);
        ImageOps.Copy(lowerKSource, 7, 4, lowerK, 7, 4, 2, 1);
        ImageOps.Copy(lowerKSource, 6, 6, lowerK, 4, 8, 4, 1);
        lowerK.SetPosition(lowerK.OffsetX, lowerK.OffsetY);
        UpdateNormalFontLetterShadow(lowerK);

        // Add the vertical bar '|' character. It is also used for the text input cursor.
        Sprite bracket = G(icnVsSprite, 91);
        Sprite bar = G(icnVsSprite, 124);
        bar.Resize(3, bracket.Height + 3);
        ImageOps.Copy(bracket, 0, 0, bar, 0, 0, 3, bracket.Height - 4);
        ImageOps.Copy(bracket, 0, bracket.Height - 7, bar, 0, bracket.Height - 4, 3, 7);
        bar.SetPosition(bracket.OffsetX, bracket.OffsetY);
    }

    /// <summary><c>modifyBaseSmallFont</c> (ui_font.cpp:7046-7149), English branch.</summary>
    public static void ModifyBaseSmallFont(List<Sprite> icnVsSprite)
    {
        if (icnVsSprite.Count < 96)
        {
            return;
        }

        // $ (dollar sign). Fix position.
        G(icnVsSprite, 36).SetPosition(0, -1);

        // Remove white line from % symbol
        ImageOps.FillTransform(G(icnVsSprite, 37), 3, 0, 4, 1, 1);
        ImageOps.FillTransform(G(icnVsSprite, 37), 4, 1, 2, 1, 1);
        UpdateNormalFontLetterShadow(G(icnVsSprite, 37));

        // Add the '*' (asterisk) character.
        Sprite asterisk = G(icnVsSprite, 42);
        asterisk.Resize(6, 8);
        asterisk.Reset();
        asterisk.SetPosition(0, 0);
        ImageOps.DrawLine(asterisk, new Point(3, 0), new Point(3, 6), 10);
        ImageOps.DrawLine(asterisk, new Point(1, 1), new Point(5, 5), 10);
        ImageOps.DrawLine(asterisk, new Point(5, 1), new Point(1, 5), 10);
        UpdateSmallFontLetterShadow(asterisk);

        // Add the '\' character.
        Sprite backslash = G(icnVsSprite, 92);
        Sprite slash = G(icnVsSprite, 47);
        backslash.Resize(5, 9);
        backslash.Reset();
        ImageOps.Copy(slash, 4, 0, backslash, 1, 0, 1, 2);
        ImageOps.Copy(slash, 4, 0, backslash, 2, 2, 1, 2);
        ImageOps.Copy(slash, 4, 0, backslash, 3, 4, 1, 2);
        ImageOps.Copy(slash, 4, 0, backslash, 4, 6, 1, 2);
        backslash.SetPosition(slash.OffsetX, slash.OffsetY);
        UpdateSmallFontLetterShadow(backslash);

        // Proper lowercase k.
        Sprite lowerK = G(icnVsSprite, 107);
        Sprite l = G(icnVsSprite, 108);
        Sprite backslashSource = G(icnVsSprite, 88);
        Sprite a = G(icnVsSprite, 97);
        lowerK.Resize(6, 8);
        lowerK.Reset();
        ImageOps.Copy(l, 1, 0, lowerK, 1, 0, 2, 7);
        ImageOps.Copy(l, 1, 0, lowerK, 1, 6, 1, 1);
        ImageOps.Copy(backslashSource, 6, 0, lowerK, 3, 2, 3, 3);
        ImageOps.Copy(a, 2, a.Height - 2, lowerK, 5, 6, 2, 1);
        ImageOps.Copy(a, 2, 0, lowerK, 4, 5, 1, 1);
        lowerK.SetPosition(lowerK.OffsetX, lowerK.OffsetY);
        UpdateSmallFontLetterShadow(lowerK);
    }
}
