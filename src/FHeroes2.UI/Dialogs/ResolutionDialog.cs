using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The resolution selection dialog, the equivalent of
/// <c>src/fheroes2/dialog/dialog_resolution.cpp</c>: the constants and
/// <c>getResolutionStrings</c> (53-72), <c>ResolutionList</c> (74-165), <c>RedrawInfo</c> (167-181)
/// and the layout of <c>getNewResolution</c> (183-313).
/// </summary>
/// <remarks>
/// Only the drawing part is ported here (the interactive LocalEvent loop is not); the layout
/// arithmetic mirrors <c>getNewResolution</c> so the 640x480 frame can be compared byte for byte
/// with the reference exporter.
/// </remarks>
public static class ResolutionDialog
{
    /// <summary><c>textAreaWidth</c> (dialog_resolution.cpp:53).</summary>
    public const int TextAreaWidth = 270;

    /// <summary><c>scrollBarAreaWidth</c> (dialog_resolution.cpp:54).</summary>
    public const int ScrollBarAreaWidth = 48;

    /// <summary><c>paddingLeftSide</c> (dialog_resolution.cpp:55).</summary>
    public const int PaddingLeftSide = 24;

    /// <summary><c>resolutionItemHeight</c> (dialog_resolution.cpp:56).</summary>
    public const int ResolutionItemHeight = 19;

    /// <summary><c>textOffsetYCorrection</c> (dialog_resolution.cpp:58).</summary>
    public const int TextOffsetYCorrection = 6;

    /// <summary><c>middleText</c> (dialog_resolution.cpp:59).</summary>
    public const string MiddleText = " x ";

    /// <summary><c>listHeightDeduction</c> (dialog_resolution.cpp:188).</summary>
    public const int ListHeightDeduction = 112;

    /// <summary><c>listAreaOffsetY</c> (dialog_resolution.cpp:189).</summary>
    public const int ListAreaOffsetY = 3;

    /// <summary><c>listAreaHeightDeduction</c> (dialog_resolution.cpp:190).</summary>
    public const int ListAreaHeightDeduction = 4;

    /// <summary>The layout of the dialog (dialog_resolution.cpp:203-210).</summary>
    public readonly record struct Layout(Rect ActiveArea, Rect WindowArea, Rect TotalArea, Rect ListRoi, Rect SelectedResolutionRoi);

    /// <summary><c>getResolutionStrings</c> (dialog_resolution.cpp:61-72): the left and right text parts of a resolution row.</summary>
    public static (string LeftText, string RightText) GetResolutionStrings(ResolutionInfo resolution)
    {
        if (resolution.ScreenWidth != resolution.GameWidth && resolution.ScreenHeight != resolution.GameHeight)
        {
            int integer = resolution.ScreenWidth / resolution.GameWidth;
            int fraction = (resolution.ScreenWidth * 10 / resolution.GameWidth) - (10 * integer);

            return (resolution.GameWidth.ToString(), $"{resolution.GameHeight} (x{integer}.{fraction})");
        }

        return (resolution.GameWidth.ToString(), resolution.GameHeight.ToString());
    }

    /// <summary>The dialog height for <paramref name="resolutionCount"/> rows (dialog_resolution.cpp:197-198, 203-204).</summary>
    public static int GetDialogHeight(int displayHeight, int resolutionCount)
    {
        int count = Math.Clamp(resolutionCount, 11, 22);
        int maxDialogHeight = DialogText.GetFontHeight(FontSize.Normal) * count + ListAreaOffsetY + ListAreaHeightDeduction + ListHeightDeduction;
        return Math.Min(displayHeight - 100, maxDialogHeight);
    }

    /// <summary>Computes the layout for a display size (dialog_resolution.cpp:203-210).</summary>
    public static Layout ComputeLayout(int displayWidth, int displayHeight, int resolutionCount)
    {
        int width = PaddingLeftSide + TextAreaWidth + ScrollBarAreaWidth + 3;
        int height = GetDialogHeight(displayHeight, resolutionCount);
        int x = (displayWidth - width) / 2;
        int y = (displayHeight - height) / 2;

        Rect activeArea = new(x, y, width, height);
        Rect windowArea = new(x - StandardWindow.BorderWidthPx, y - StandardWindow.BorderWidthPx, width + (2 * StandardWindow.BorderWidthPx), height + (2 * StandardWindow.BorderWidthPx));
        Rect totalArea = new(windowArea.X - StandardWindow.BorderWidthPx, windowArea.Y, windowArea.Width + StandardWindow.BorderWidthPx, windowArea.Height + StandardWindow.BorderWidthPx);
        Rect listRoi = new(x + PaddingLeftSide, y + 37, TextAreaWidth, height - ListHeightDeduction);
        Rect selectedResRoi = new(listRoi.X, listRoi.Y + listRoi.Height + 12, listRoi.Width, 21);
        return new Layout(activeArea, windowArea, totalArea, listRoi, selectedResRoi);
    }

    /// <summary><c>RedrawInfo</c> (dialog_resolution.cpp:167-181): the selected resolution below the list.</summary>
    public static void RedrawInfo(IcnAssets assets, Sprite output, Point dst, ResolutionInfo resolution)
    {
        if (resolution.GameWidth > 0 && resolution.GameHeight > 0)
        {
            FontType fontType = FontType.NormalYellow;

            (string leftText, string rightText) = GetResolutionStrings(resolution);
            int middleTextSize = new DialogText(assets, MiddleText, fontType).Width();
            int leftTextSize = new DialogText(assets, leftText, fontType).Width();

            int textOffsetX = dst.X + (TextAreaWidth / 2) - leftTextSize - (middleTextSize / 2);

            DialogText resolutionText = new(assets, leftText + MiddleText + rightText, fontType);
            resolutionText.Draw(textOffsetX, dst.Y + ((ResolutionItemHeight - resolutionText.Height() + TextOffsetYCorrection) / 2), output);
        }
    }

    /// <summary><c>ResolutionList::RedrawItem</c> (dialog_resolution.cpp:88-102).</summary>
    public static void RedrawItem(IcnAssets assets, Sprite display, ResolutionInfo resolution, int offsetX, int offsetY, bool current)
    {
        FontType fontType = current ? FontType.NormalYellow : FontType.NormalWhite;

        (string leftText, string rightText) = GetResolutionStrings(resolution);
        int middleTextSize = new DialogText(assets, MiddleText, fontType).Width();
        int leftTextSize = new DialogText(assets, leftText, fontType).Width();

        DialogText resolutionText = new(assets, leftText + MiddleText + rightText, fontType);

        int textOffsetX = offsetX + (TextAreaWidth / 2) - leftTextSize - (middleTextSize / 2);
        int textOffsetY = offsetY + ((ResolutionItemHeight - resolutionText.Height() + TextOffsetYCorrection) / 2);

        resolutionText.Draw(textOffsetX, textOffsetY, display);
    }

    /// <summary>
    /// Draws the complete dialog on a display (dialog_resolution.cpp:203-267): the
    /// StandardWindow, the background shading, the OK/CANCEL buttons, the scrollbar background,
    /// the resolution list with the selected row and the title.
    /// </summary>
    public static Layout DrawDialog(IcnAssets assets, Sprite display, IReadOnlyList<ResolutionInfo> resolutions, ResolutionInfo selectedResolution, bool isEvilInterface)
    {
        Layout layout = ComputeLayout(display.Width, display.Height, resolutions.Count);
        Rect roi = layout.ActiveArea;
        Rect listRoi = layout.ListRoi;
        Rect selectedResRoi = layout.SelectedResolutionRoi;

        StandardWindow background = new(assets, roi.X, roi.Y, roi.Width, roi.Height, true, display);
        background.ApplyTextBackgroundShading(selectedResRoi);
        background.ApplyTextBackgroundShading(new Rect(listRoi.X, listRoi.Y, listRoi.Width, listRoi.Height));

        Buttons.Button buttonOk = new(assets);
        Buttons.Button buttonCancel = new(assets);
        background.RenderOkayCancelButtons(buttonOk, buttonCancel, isEvilInterface);

        Rect areaItems = new(listRoi.X, listRoi.Y + 3, listRoi.Width - 3, listRoi.Height - 4);

        int scrollbarOffsetX = roi.X + roi.Width - 35;
        background.RenderScrollbarBackground(new Rect(scrollbarOffsetX, listRoi.Y, listRoi.Width, listRoi.Height), isEvilInterface);

        string listIcn = isEvilInterface ? IcnFiles.ScrollEvil : IcnFiles.Scroll;
        int topPartHeight = 19;
        ++scrollbarOffsetX;

        ResolutionList listBox = new(assets, roi.Position);
        listBox.Display = display;
        listBox.SetAreaItems(areaItems);
        listBox.SetScrollButtonUp(listIcn, 0, 1, new Point(scrollbarOffsetX, listRoi.Y + 1));
        listBox.SetScrollButtonDn(listIcn, 2, 3, new Point(scrollbarOffsetX, listRoi.Y + listRoi.Height - 15));
        listBox.SetScrollBarArea(new Rect(scrollbarOffsetX + 2, listRoi.Y + topPartHeight, 10, listRoi.Height - (2 * topPartHeight)));
        listBox.SetScrollBarImage(assets.GetImage(listIcn, 4));
        listBox.SetAreaMaxItems((listRoi.Height - 7) / DialogText.GetFontHeight(FontSize.Normal));

        List<ResolutionInfo> content = [.. resolutions];
        listBox.SetListContent(content);
        listBox.UpdateScrollBarImage();

        for (int i = 0; i < resolutions.Count; ++i)
        {
            if (resolutions[i] == selectedResolution)
            {
                listBox.SetCurrent(i);
                break;
            }
        }

        listBox.Redraw();
        RedrawInfo(assets, display, selectedResRoi.Position, selectedResolution);

        // dialog_resolution.cpp:259-267: the title; it is drawn at roi.x / roi.width when it fits.
        DialogText title = new(assets, UiText.Translate("Select Game Resolution:"), FontType.NormalYellow);
        if (title.Width() > listRoi.Width)
        {
            DialogText fitted = new(assets, new DialogText(assets, UiText.Translate("Select Game Resolution:"), FontType.NormalYellow).FitToOneRow(roi.Width - 10), FontType.NormalYellow);
            fitted.Draw(roi.X, roi.Y + 16, roi.Width, display);
        }
        else
        {
            title.Draw(listRoi.X, roi.Y + 16, listRoi.Width, display);
        }

        return layout;
    }

    /// <summary><c>ResolutionList</c> (dialog_resolution.cpp:74-165): the list box of the available resolutions.</summary>
    private sealed class ResolutionList : ListBox<ResolutionInfo>
    {
        private readonly IcnAssets _assets;

        public ResolutionList(IcnAssets assets, Point pt)
            : base(assets, pt)
        {
            _assets = assets;
        }

        public override void RedrawItem(ResolutionInfo item, int ox, int oy, bool current) =>
            ResolutionDialog.RedrawItem(_assets, Display, item, ox, oy, current);

        public override void RedrawBackground(Point position)
        {
        }

        public override void ActionCurrentUp()
        {
        }

        public override void ActionCurrentDn()
        {
        }

        public override void ActionListDoubleClick(ResolutionInfo item)
        {
        }

        public override void ActionListSingleClick(ResolutionInfo item)
        {
        }

        public override void ActionListPressRight(ResolutionInfo item)
        {
        }
    }
}
