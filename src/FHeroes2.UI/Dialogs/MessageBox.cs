using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.UI.Buttons;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The dialog message box of the reference engine, the equivalent of <c>fheroes2::showMessage</c>,
/// <c>showStandardTextMessage</c> and <c>getDialogHeight</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_dialog.cpp:148-426</c>).
/// </summary>
/// <remarks>
/// <para>
/// <c>showStandardTextMessage</c> draws a yellow normal header, a white normal body wrapped to
/// the 244 pixel column (<see cref="StandardWindow.BoxAreaWidthPx"/>) and the buttons of the
/// requested type inside a <see cref="FrameBox"/> (<c>Dialog::FrameBox</c>). The text layout
/// uses <c>Text::height( boxAreaWidthPx )</c> and <c>Text::draw( x, y, boxAreaWidthPx, output )</c>
/// of <see cref="DialogText"/>.
/// </para>
/// <para>
/// Interactive event processing (the <c>LocalEvent</c> loop) is not ported here; the render
/// entry points mirror the reference drawing so the BMP can be compared with the reference
/// exporter.
/// </para>
/// </remarks>
public static class MessageBox
{
    /// <summary><c>Dialog::ZERO</c> (dialog.h:66).</summary>
    public const int Zero = 0x0000;

    /// <summary><c>Dialog::YES</c>.</summary>
    public const int Yes = 0x0001;

    /// <summary><c>Dialog::OK</c>.</summary>
    public const int Ok = 0x0002;

    /// <summary><c>Dialog::NO</c>.</summary>
    public const int No = 0x0004;

    /// <summary><c>Dialog::CANCEL</c>.</summary>
    public const int Cancel = 0x0008;

    /// <summary><c>textOffsetY</c> (ui_dialog.cpp:61).</summary>
    public const int TextOffsetY = 10;

    /// <summary><c>fheroes2::getDialogHeight</c> (ui_dialog.cpp:398-419) for a text-only dialog.</summary>
    public static int GetDialogHeight(IcnAssets assets, string headerText, string bodyText, int buttons)
    {
        var header = new DialogText(assets, headerText, FontType.NormalYellow);
        var body = new DialogText(assets, bodyText, FontType.NormalWhite);
        return GetDialogHeight(header, body, buttons);
    }

    /// <summary><c>fheroes2::getDialogHeight</c> (ui_dialog.cpp:398-419) without elements.</summary>
    public static int GetDialogHeight(DialogText header, DialogText body, int buttons)
    {
        int headerHeight = header.Empty ? 0 : header.Height(StandardWindow.BoxAreaWidthPx) + TextOffsetY;
        int overallTextHeight = headerHeight;

        int bodyTextHeight = body.Height(StandardWindow.BoxAreaWidthPx);
        if (bodyTextHeight > 0)
        {
            overallTextHeight += bodyTextHeight + TextOffsetY;
        }

        return overallTextHeight + (buttons != 0 ? FrameBox.GetButtonAreaHeight() : 0) + (StandardWindow.BorderWidthPx * 4);
    }

    /// <summary>
    /// Header/body heights and the frame height of <c>showMessage</c> (ui_dialog.cpp:159-177).
    /// </summary>
    public static (int HeaderHeight, int BodyTextHeight, int OverallTextHeight) Measure(DialogText header, DialogText body)
    {
        int headerHeight = header.Empty ? 0 : header.Height(StandardWindow.BoxAreaWidthPx) + TextOffsetY;
        int overallTextHeight = headerHeight;
        int bodyTextHeight = body.Height(StandardWindow.BoxAreaWidthPx);
        if (bodyTextHeight > 0)
        {
            overallTextHeight += bodyTextHeight + TextOffsetY;
        }

        return (headerHeight, bodyTextHeight, overallTextHeight);
    }

    /// <summary>
    /// Draws a standard message box (header in normal yellow, body in normal white) into
    /// <paramref name="output"/>, the equivalent of the drawing part of
    /// <c>showStandardTextMessage</c> (ui_dialog.cpp:421-426) and <c>showMessage</c>
    /// (ui_dialog.cpp:148-224).
    /// </summary>
    /// <returns>The button value chosen by the caller in an interactive loop; <see cref="Zero"/> for a display-only render.</returns>
    public static void Draw(
        IcnAssets assets,
        Sprite output,
        string headerText,
        string bodyText,
        int buttons,
        bool isEvilInterface = false)
    {
        var header = new DialogText(assets, headerText, FontType.NormalYellow);
        var body = new DialogText(assets, bodyText, FontType.NormalWhite);
        Draw(assets, output, header, body, buttons, isEvilInterface);
    }

    /// <summary><c>showMessage</c> drawing part (ui_dialog.cpp:159-224) with explicit texts.</summary>
    public static void Draw(
        IcnAssets assets,
        Sprite output,
        DialogText header,
        DialogText body,
        int buttons,
        bool isEvilInterface = false)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(output);

        (int headerHeight, int _, int overallTextHeight) = Measure(header, body);

        bool isProperDialog = buttons != 0;

        // ui_dialog.cpp:177: FrameBox( overallTextHeight + elementHeight, isProperDialog ).
        var box = new FrameBox(assets, overallTextHeight, isProperDialog, output, isEvilInterface);
        Rect pos = box.Area;

        header.Draw(pos.X, pos.Y + TextOffsetY, StandardWindow.BoxAreaWidthPx, output);
        body.Draw(pos.X, pos.Y + TextOffsetY + headerHeight, StandardWindow.BoxAreaWidthPx, output);

        // ui_dialog.cpp:221-222: ButtonGroup group( pos, buttons ); group.draw().
        if (isProperDialog)
        {
            var group = new ButtonGroup(assets, pos, buttons, isEvilInterface);
            group.Draw(output);
        }
    }
}
