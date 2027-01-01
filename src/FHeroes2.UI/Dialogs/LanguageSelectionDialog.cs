using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The language selection dialog, the equivalent of
/// <c>src/fheroes2/dialog/dialog_language_selection.cpp</c>: the constants, <c>LanguageList</c>,
/// <c>redrawDialogInfo</c> and the layout of <c>getLanguage</c> (lines 53-336).
/// </summary>
/// <remarks>
/// Only the drawing part is ported here (the interactive LocalEvent loop is not); the layout
/// arithmetic mirrors <c>getLanguage</c> so the 640x480 frame can be compared byte for byte with
/// the reference exporter (tools/scripts/CompareDialogsWithReference.ps1).
/// </remarks>
public static class LanguageSelectionDialog
{
    /// <summary><c>verticalPaddingAreasHight</c> (dialog_language_selection.cpp:53).</summary>
    public const int VerticalPaddingAreasHeight = 30;

    /// <summary><c>textAreaWidth</c> (dialog_language_selection.cpp:54).</summary>
    public const int TextAreaWidth = 270;

    /// <summary><c>scrollBarAreaWidth</c> (dialog_language_selection.cpp:55).</summary>
    public const int ScrollBarAreaWidth = 48;

    /// <summary><c>paddingLeftSide</c> (dialog_language_selection.cpp:56).</summary>
    public const int PaddingLeftSide = 24;

    /// <summary><c>listHeightDeduction</c> (dialog_language_selection.cpp:205).</summary>
    public const int ListHeightDeduction = 112;

    /// <summary><c>listAreaOffsetY</c> (dialog_language_selection.cpp:206).</summary>
    public const int ListAreaOffsetY = 3;

    /// <summary><c>listAreaHeightDeduction</c> (dialog_language_selection.cpp:207).</summary>
    public const int ListAreaHeightDeduction = 4;

    /// <summary>The layout of the dialog (dialog_language_selection.cpp:218-232).</summary>
    public readonly record struct Layout(Rect ActiveArea, Rect WindowArea, Rect TotalArea, Rect ListRoi, Rect SelectedLanguageRoi);

    /// <summary>The dialog height for <paramref name="languageCount"/> rows (dialog_language_selection.cpp:212-213, 218-219).</summary>
    public static int GetDialogHeight(int displayHeight, int languageCount)
    {
        int count = Math.Clamp(languageCount, 11, 22);
        int maxDialogHeight = DialogText.GetFontHeight(FontSize.Normal) * count + ListAreaOffsetY + ListAreaHeightDeduction + ListHeightDeduction;
        return Math.Min(displayHeight - 100, maxDialogHeight);
    }

    /// <summary>Computes the layout for a display size (dialog_language_selection.cpp:218-225).</summary>
    public static Layout ComputeLayout(int displayWidth, int displayHeight, int languageCount)
    {
        int width = PaddingLeftSide + TextAreaWidth + ScrollBarAreaWidth + 3;
        int height = GetDialogHeight(displayHeight, languageCount);
        int x = (displayWidth - width) / 2;
        int y = (displayHeight - height) / 2;

        Rect activeArea = new(x, y, width, height);
        // ui_window.cpp:111-113: windowArea = activeArea grown by the 16 px border, totalArea =
        // windowArea grown by the border on the left/bottom (and the same on the right).
        Rect windowArea = new(x - StandardWindow.BorderWidthPx, y - StandardWindow.BorderWidthPx, width + (2 * StandardWindow.BorderWidthPx), height + (2 * StandardWindow.BorderWidthPx));
        Rect totalArea = new(windowArea.X - StandardWindow.BorderWidthPx, windowArea.Y, windowArea.Width + StandardWindow.BorderWidthPx, windowArea.Height + StandardWindow.BorderWidthPx);
        Rect listRoi = new(x + PaddingLeftSide, y + 37, TextAreaWidth, height - ListHeightDeduction);
        Rect selectedLanguageRoi = new(listRoi.X, listRoi.Y + listRoi.Height + 12, listRoi.Width, 21);
        return new Layout(activeArea, windowArea, totalArea, listRoi, selectedLanguageRoi);
    }

    /// <summary>
    /// <c>redrawDialogInfo</c> (dialog_language_selection.cpp:183-198): the yellow title above the
    /// list and the selected language name below it.
    /// </summary>
    public static void RedrawDialogInfo(IcnAssets assets, Sprite display, Rect listRoi, SupportedLanguage language, bool isGameLanguage)
    {
        FontType fontType = FontType.NormalYellow;

        DialogText title = new(assets, UiText.Translate(isGameLanguage ? "Select Game Language:" : "Select Language:"), fontType);
        title.Draw(listRoi.X + ((listRoi.Width - title.Width()) / 2), listRoi.Y - ((VerticalPaddingAreasHeight + title.Height() + 2) / 2), display);

        string languageName = Languages.GetLanguageName(language, UiText.Current);
        DialogText selectedLanguage = new(assets, languageName, fontType);
        selectedLanguage.Draw(listRoi.X + ((listRoi.Width - selectedLanguage.Width()) / 2),
            listRoi.Y + listRoi.Height + 12 + ((21 - selectedLanguage.Height()) / 2) + 2, display);
    }

    /// <summary>
    /// One language row of the list: <c>LanguageList::RedrawItem</c> +
    /// <c>LanguageList::Redraw( mainLanguage )</c> (dialog_language_selection.cpp:72-77, 126-155).
    /// The item text is centered within the 270 px text area.
    /// </summary>
    public static void RedrawLanguageItem(IcnAssets assets, Sprite display, SupportedLanguage language, int offsetX, int offsetY, bool isSelected)
    {
        DialogText languageName = new(assets, Languages.GetLanguageName(language, UiText.Current), isSelected ? FontType.NormalYellow : FontType.NormalWhite);
        languageName.Draw(((TextAreaWidth - languageName.Width()) / 2) + offsetX, offsetY, display);
    }

    /// <summary>
    /// Draws the complete dialog on a display (dialog_language_selection.cpp:218-276): the
    /// StandardWindow, the background shading, the OK/CANCEL buttons, the scrollbar background,
    /// the language list with the chosen item selected and <see cref="RedrawDialogInfo"/>.
    /// </summary>
    public static Layout DrawDialog(IcnAssets assets, Sprite display, IReadOnlyList<SupportedLanguage> languages, SupportedLanguage chosenLanguage, bool isGameLanguage, bool isEvilInterface)
    {
        Layout layout = ComputeLayout(display.Width, display.Height, languages.Count);
        Rect roi = layout.ActiveArea;
        Rect listRoi = layout.ListRoi;
        Rect selectedLangRoi = layout.SelectedLanguageRoi;

        StandardWindow background = new(assets, roi.X, roi.Y, roi.Width, roi.Height, true, display);
        background.ApplyTextBackgroundShading(selectedLangRoi);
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

        LanguageList listBox = new(assets, roi.Position);
        listBox.Display = display;
        listBox.SetAreaItems(areaItems);
        listBox.SetScrollButtonUp(listIcn, 0, 1, new Point(scrollbarOffsetX, listRoi.Y + 1));
        listBox.SetScrollButtonDn(listIcn, 2, 3, new Point(scrollbarOffsetX, listRoi.Y + listRoi.Height - 15));
        listBox.SetScrollBarArea(new Rect(scrollbarOffsetX + 2, listRoi.Y + topPartHeight, 10, listRoi.Height - (2 * topPartHeight)));
        listBox.SetScrollBarImage(assets.GetImage(listIcn, 4));
        listBox.SetAreaMaxItems((listRoi.Height - 7) / DialogText.GetFontHeight(FontSize.Normal));

        List<SupportedLanguage> content = [.. languages];
        listBox.SetListContent(content);
        listBox.UpdateScrollBarImage();

        for (int i = 0; i < languages.Count; ++i)
        {
            if (languages[i] == chosenLanguage)
            {
                listBox.SetCurrent(i);
                break;
            }
        }

        // LanguageList::Redraw: the list items are rendered through the base class (which calls
        // RedrawItem for every visible row), the language name centered in the text area.
        listBox.Redraw();

        RedrawDialogInfo(assets, display, listRoi, chosenLanguage, isGameLanguage);
        return layout;
    }

    /// <summary>
    /// <c>LanguageList</c> (dialog_language_selection.cpp:58-181): the list box of the supported
    /// languages. The base <see cref="ListBox{T}"/> draws the items in top-to-bottom order; the
    /// language name is drawn centered within the text area.
    /// </summary>
    private sealed class LanguageList : ListBox<SupportedLanguage>
    {
        private readonly IcnAssets _assets;

        public LanguageList(IcnAssets assets, Point pt)
            : base(assets, pt)
        {
            _assets = assets;
        }

        public override void RedrawItem(SupportedLanguage item, int ox, int oy, bool current) =>
            LanguageSelectionDialog.RedrawLanguageItem(_assets, Display, item, ox, oy, current);

        public override void RedrawBackground(Point position)
        {
            // dialog_language_selection.cpp:79-82: _listBackground->restore(); the list
            // background is the shaded stone rectangle that is already on the display, so the
            // restore would only copy the pixels back. Not needed for a fresh render.
        }

        public override void ActionCurrentUp()
        {
        }

        public override void ActionCurrentDn()
        {
        }

        public override void ActionListDoubleClick(SupportedLanguage item)
        {
        }

        public override void ActionListSingleClick(SupportedLanguage item)
        {
        }

        public override void ActionListPressRight(SupportedLanguage item)
        {
        }
    }
}
