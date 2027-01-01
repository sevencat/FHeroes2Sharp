using FHeroes2.Assets;
using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Imaging;
using FHeroes2.UI.Dialogs;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Metrics and layout of <see cref="DialogText"/> (ui_text.cpp:326-704), the button fonts
/// (<see cref="ButtonFonts"/>, ui_font.cpp:4948-5602) and the dialog height arithmetic of
/// <see cref="MessageBox"/> (ui_dialog.cpp:398-419).
/// </summary>
public sealed class DialogTextTests
{
    private static IcnAssets? TryLoadAssets()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                AssetBundle? bundle = AssetBundle.OpenFromArchive(candidate);
                return bundle is null ? null : new IcnAssets(bundle);
            }

            directory = directory.Parent;
        }

        return null;
    }

    [Fact]
    public void FontHeights_MatchGetFontHeight()
    {
        // ui_text.cpp:326-344.
        Assert.Equal(11, DialogText.GetFontHeight(FontSize.Small));
        Assert.Equal(17, DialogText.GetFontHeight(FontSize.Normal));
        Assert.Equal(33, DialogText.GetFontHeight(FontSize.Large));
        Assert.Equal(15, DialogText.GetFontHeight(FontSize.ButtonReleased));
        Assert.Equal(15, DialogText.GetFontHeight(FontSize.ButtonPressed));
    }

    [Fact]
    public void EmptyText_HasZeroSize()
    {
        var text = new DialogText(null, string.Empty, FontType.NormalWhite);
        Assert.True(text.Empty);
        Assert.Equal(0, text.Width());
        // Text::height() returns getFontHeight() regardless of the content (ui_text.cpp:360-364);
        // the callers test empty() before using the height.
        Assert.Equal(DialogText.GetFontHeight(FontSize.Normal), text.Height());
        Assert.Equal(0, text.Width(StandardWindow.BoxAreaWidthPx));
        Assert.Equal(0, text.Height(StandardWindow.BoxAreaWidthPx));
        Assert.Equal(0, text.Rows(StandardWindow.BoxAreaWidthPx));
    }

    [Fact]
    public void ButtonFonts_Have128GlyphsAndCapitalLetters()
    {
        ButtonFontSet set = ButtonFonts.Get();
        Assert.Equal(128, set.GoodReleased.Length);
        Assert.Equal(128, set.GoodPressed.Length);
        Assert.Equal(128, set.EvilReleased.Length);
        Assert.Equal(128, set.EvilPressed.Length);

        // Button glyphs are generated: 'O' of "OKAY" has a visible image layer.
        Sprite o = set.GoodReleased['O'];
        Assert.True(o.Width > 4 && o.Height > 4);
        bool hasContent = false;
        foreach (byte pixel in o.Image.Pixels)
        {
            if (pixel != 0)
            {
                hasContent = true;
                break;
            }
        }

        Assert.True(hasContent);
    }

    [Fact]
    public void SingleLineWidth_UsesButtonSpacing()
    {
        // Button coordinates are -1 pixel to the left: the advance of 'O' is sprite.Width + sprite.OffsetX.
        ButtonFontSet set = ButtonFonts.Get();
        Sprite o = set.GoodReleased['O'];
        var font = new DialogFont(null, FontType.ButtonReleasedWhite);
        Assert.Equal(o.OffsetX + o.Width, font.GetWidth('O'));
        Assert.Equal(8, font.SpaceCharWidth);
        Assert.Equal(0, font.GetWidth('\n'));
    }

    [Fact]
    public void TextHeight_WrapsLongBodyToTheBoxWidth()
    {
        IcnAssets? assets = TryLoadAssets();
        if (assets is null)
        {
            return;
        }

        var body = new DialogText(assets, "This is a long message that should wrap across several lines of the dialog body text.", FontType.NormalWhite);
        int rows = body.Rows(StandardWindow.BoxAreaWidthPx);
        Assert.True(rows > 1);

        // height( maxWidth ) = last line offsetY + fontHeight = rows * lineHeight.
        Assert.Equal(rows * DialogText.GetFontHeight(FontSize.Normal), body.Height(StandardWindow.BoxAreaWidthPx));
    }

    [Fact]
    public void Measure_MatchesShowMessageTextOffsets()
    {
        // ui_dialog.cpp:159-177: headerHeight = header.height(244) + 10; body adds body.height(244) + 10.
        IcnAssets? assets = TryLoadAssets();
        if (assets is null)
        {
            return;
        }

        var header = new DialogText(assets, "Message", FontType.NormalYellow);
        var body = new DialogText(assets, "Hello", FontType.NormalWhite);
        (int headerHeight, int bodyTextHeight, int overall) = MessageBox.Measure(header, body);
        Assert.Equal(DialogText.GetFontHeight(FontSize.Normal) + MessageBox.TextOffsetY, headerHeight);
        Assert.Equal(DialogText.GetFontHeight(FontSize.Normal), bodyTextHeight);
        Assert.Equal(headerHeight + bodyTextHeight + MessageBox.TextOffsetY, overall);
    }

    [Fact]
    public void DialogHeight_AddsButtonAreaAndBorders()
    {
        // ui_dialog.cpp:418: overallTextHeight + ( buttons != 0 ? 40 : 0 ) + 16 * 4.
        IcnAssets? assets = TryLoadAssets();
        if (assets is null)
        {
            return;
        }

        var header = new DialogText(assets, "Message", FontType.NormalYellow);
        var body = new DialogText(assets, "Hello", FontType.NormalWhite);
        int textHeight = MessageBox.Measure(header, body).OverallTextHeight;

        Assert.Equal(textHeight + FrameBox.ButtonHeight + (StandardWindow.BorderWidthPx * 4), MessageBox.GetDialogHeight(header, body, MessageBox.Ok));
        Assert.Equal(textHeight + (StandardWindow.BorderWidthPx * 4), MessageBox.GetDialogHeight(header, body, MessageBox.Zero));
    }
}
