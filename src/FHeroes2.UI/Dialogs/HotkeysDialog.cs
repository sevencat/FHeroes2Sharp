using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The hot keys dialog, the equivalent of <c>src/fheroes2/dialog/dialog_hotkeys.cpp</c>:
/// the constants and <c>CategorySelection</c>/<c>getCategoryName</c>/<c>drawHotKeyCategories</c>
/// (54-109), <c>HotKeyElement</c> (111-177), <c>HotKeyList</c> (179-302) and the layout of
/// <c>openHotkeysDialog</c> (307-483).
/// </summary>
/// <remarks>
/// Only the drawing part is ported here (the interactive LocalEvent loop is not); the width
/// arithmetic mirrors <c>openHotkeysDialog</c> so the 640x480 frame can be compared byte for
/// byte with the reference exporter.
/// </remarks>
public static class HotkeysDialog
{
    /// <summary><c>minKeyDescriptionWidth</c> (dialog_hotkeys.cpp:54).</summary>
    public const int MinKeyDescriptionWidth = 280;

    /// <summary><c>minHotKeyWidth</c> (dialog_hotkeys.cpp:55).</summary>
    public const int MinHotKeyWidth = 120;

    /// <summary><c>minCategoryWidth</c> (dialog_hotkeys.cpp:56).</summary>
    public const int MinCategoryWidth = 150;

    /// <summary><c>dialogExtraWidth</c> (dialog_hotkeys.cpp:57).</summary>
    public const int DialogExtraWidth = 90;

    /// <summary><c>CategorySelection</c> (dialog_hotkeys.cpp:59-63).</summary>
    public readonly record struct CategorySelection(HotKeyCategory? Category, Rect Roi);

    /// <summary>The computed widths and ROIs of the dialog (dialog_hotkeys.cpp:349-376).</summary>
    public readonly record struct Layout(Rect ActiveArea, Rect WindowArea, Rect ListRoi, Rect CategoryRoi, Rect HotKeyRoi, int CategoryWidth, int KeyDescriptionWidth, int HotKeyWidth);

    /// <summary><c>getCategoryName</c> (dialog_hotkeys.cpp:65-68): the translatable name of a category or "All Categories".</summary>
    public static string GetCategoryName(HotKeyCategory? category) =>
        category is null ? UiText.Translate("hotkeys|All Categories") : UiText.Translate(HotKeys.GetHotKeyCategoryName(category.Value));

    /// <summary>
    /// <c>drawHotKeyCategories</c> (dialog_hotkeys.cpp:70-109): draws the "All Categories" row and
    /// the category rows (Editor is skipped unless Price of Loyalty is supported) and records the
    /// selection ROIs on first call.
    /// </summary>
    public static void DrawHotKeyCategories(IcnAssets assets, Sprite display, Settings settings, Rect categoryRoi, HotKeyCategory? selectedCategory, int categoryWidth,
        List<CategorySelection> categorySelections)
    {
        bool needInitCategories = categorySelections.Count == 0;

        int offsetY = categoryRoi.Y + 4;

        void RenderCategoryText(HotKeyCategory? category)
        {
            bool isSelected = category == selectedCategory;
            FontType fontType = isSelected ? FontType.NormalYellow : FontType.NormalWhite;

            string categoryName = GetCategoryName(category);
            DialogText categoryText = new(assets, categoryName, fontType);
            string fitted = categoryText.FitToOneRow(categoryWidth);
            if (!string.Equals(fitted, categoryName, StringComparison.Ordinal))
            {
                categoryText = new DialogText(assets, fitted, fontType);
            }

            categoryText.DrawInRoi(categoryRoi.X + 4, offsetY, display, categoryRoi);

            int stepY = categoryText.Height() + 4;
            if (needInitCategories)
            {
                categorySelections.Add(new CategorySelection(category, new Rect(categoryRoi.X, offsetY, categoryRoi.Width, stepY)));
            }

            offsetY += stepY;
        }

        RenderCategoryText(null);

        for (byte i = (byte)HotKeyCategory.DEFAULT; i <= (byte)HotKeyCategory.EDITOR; ++i)
        {
            HotKeyCategory category = (HotKeyCategory)i;
            if (category == HotKeyCategory.EDITOR && !settings.IsPriceOfLoyaltySupported())
            {
                continue;
            }

            RenderCategoryText(category);
        }
    }

    /// <summary>
    /// <c>HotKeyList::RedrawItem</c> (dialog_hotkeys.cpp:188-203): the event name at the left of
    /// the key description column and the hot key name at the right, both fitted to their width.
    /// </summary>
    public static void RedrawItem(IcnAssets assets, Sprite display, HotKeyEvent eventId, int offsetX, int offsetY, bool current, int keyDescriptionWidth, int hotKeyWidth)
    {
        FontType fontType = current ? FontType.NormalYellow : FontType.NormalWhite;

        offsetY += 2;

        string eventName = UiText.Translate(HotKeys.GetHotKeyEventNameByEventId(eventId));
        DialogText name = new(assets, eventName, fontType);
        string fittedName = name.FitToOneRow(keyDescriptionWidth);
        if (!string.Equals(fittedName, eventName, StringComparison.Ordinal))
        {
            name = new DialogText(assets, fittedName, fontType);
        }

        name.Draw(offsetX + 4, offsetY, display);

        string hotKeyName = HotKeys.GetHotKeyNameByEventId(eventId);
        DialogText hotkey = new(assets, hotKeyName, fontType);
        string fittedHotKey = hotkey.FitToOneRow(hotKeyWidth);
        if (!string.Equals(fittedHotKey, hotKeyName, StringComparison.Ordinal))
        {
            hotkey = new DialogText(assets, fittedHotKey, fontType);
        }

        hotkey.Draw(offsetX + keyDescriptionWidth + 9, offsetY, hotKeyWidth, display);
    }

    /// <summary>
    /// Computes the dialog layout for a 640x480 display with the given hot key list
    /// (dialog_hotkeys.cpp:316-376).
    /// </summary>
    public static Layout ComputeLayout(Settings settings, IReadOnlyList<(HotKeyEvent Event, HotKeyCategory Category)> events, int displayWidth = 640, int displayHeight = 480)
    {
        int maxCategoryWidth = MinCategoryWidth;
        for (int i = (int)HotKeyCategory.DEFAULT; i <= (int)HotKeyCategory.EDITOR; ++i)
        {
            HotKeyCategory category = (HotKeyCategory)i;
            if (category == HotKeyCategory.EDITOR && !settings.IsPriceOfLoyaltySupported())
            {
                continue;
            }

            DialogText name = new(null, GetCategoryName(category), FontType.NormalWhite);
            maxCategoryWidth = Math.Max(maxCategoryWidth, name.Width());
        }

        int maxKeyDescriptionWidth = MinKeyDescriptionWidth;
        foreach ((HotKeyEvent eventId, HotKeyCategory _) in events)
        {
            DialogText name = new(null, UiText.Translate(HotKeys.GetHotKeyEventNameByEventId(eventId)), FontType.NormalWhite);
            maxKeyDescriptionWidth = Math.Max(maxKeyDescriptionWidth, name.Width());
        }

        int maxHotKeyWidth = MinHotKeyWidth;
        for (int k = 0; k < (int)Core.Input.Keys.LAST_KEY; ++k)
        {
            string text = Core.Input.KeySym.GetName((Core.Input.Keys)k);
            if (text.Length != 0)
            {
                DialogText name = new(null, text, FontType.NormalWhite);
                maxHotKeyWidth = Math.Max(maxHotKeyWidth, name.Width());
            }
        }

        // dialog_hotkeys.cpp:349-364: the dialog width is capped with the screen width - 150 and
        // the lists are proportionally widened up to the maximum needed width.
        int maxDialogWidth = Math.Max(displayWidth - 150, 640);
        int listsAllowedWidening = maxDialogWidth - 640;
        int categoryMaxWidening = maxCategoryWidth - MinCategoryWidth;
        int keyDescriptionMaxWidening = maxKeyDescriptionWidth - MinKeyDescriptionWidth;
        int hotKeyMaxWidening = maxHotKeyWidth - MinHotKeyWidth;
        int totalListsMaxWidening = categoryMaxWidening + keyDescriptionMaxWidening + hotKeyMaxWidening;
        float wideningCoefficient = Math.Min(1.0f, (float)listsAllowedWidening / (float)totalListsMaxWidening);
        int categoryWidth = MinCategoryWidth + (int)((float)categoryMaxWidening * wideningCoefficient);
        int keyDescriptionWidth = MinKeyDescriptionWidth + (int)((float)keyDescriptionMaxWidening * wideningCoefficient);
        int hotKeyWidth = MinHotKeyWidth + (int)((float)hotKeyMaxWidening * wideningCoefficient);

        int width = categoryWidth + keyDescriptionWidth + hotKeyWidth + DialogExtraWidth;
        int height = Math.Max(displayHeight - 100, 480);

        // ui_window.cpp:107-116: StandardWindow( width, height, renderBackground, output ) centres the
        // active area and rounds up; 640x480 with a 640x480 dialog gives active area (0, 0, 640, 480).
        int x = ((displayWidth - width) / 2) + (((displayWidth - width) & 1) != 0 ? 1 : 0);
        int y = ((displayHeight - height) / 2) + (((displayHeight - height) & 1) != 0 ? 1 : 0);

        Rect activeArea = new(x, y, width, height);
        Rect windowArea = new(x - StandardWindow.BorderWidthPx, y - StandardWindow.BorderWidthPx, width + (2 * StandardWindow.BorderWidthPx), height + (2 * StandardWindow.BorderWidthPx));
        Rect listRoi = new(x + 24, y + 37, categoryWidth + keyDescriptionWidth + hotKeyWidth + 16, height - 75);
        Rect categoryRoi = new(listRoi.X, listRoi.Y, categoryWidth + 8, listRoi.Height);
        Rect hotKeyRoi = new(listRoi.X + categoryWidth + 8, listRoi.Y, keyDescriptionWidth + hotKeyWidth + 8, listRoi.Height);

        return new Layout(activeArea, windowArea, listRoi, categoryRoi, hotKeyRoi, categoryWidth, keyDescriptionWidth, hotKeyWidth);
    }

    /// <summary>
    /// Draws the complete hot keys dialog on a display (dialog_hotkeys.cpp:363-413): the title,
    /// the three shaded columns, the OK button, the category list and the hot key list.
    /// </summary>
    public static Layout DrawDialog(IcnAssets assets, Sprite display, Settings settings, IReadOnlyList<(HotKeyEvent Event, HotKeyCategory Category)> events,
        HotKeyCategory? selectedCategory, int selectedIndex, bool isEvilInterface)
    {
        Layout layout = ComputeLayout(settings, events, display.Width, display.Height);
        Rect roi = layout.ActiveArea;
        Rect categoryRoi = layout.CategoryRoi;
        Rect hotKeyRoi = layout.HotKeyRoi;

        StandardWindow background = new(assets, roi.X, roi.Y, roi.Width, roi.Height, true, display);

        // Title (dialog_hotkeys.cpp:371-372).
        DialogText title = new(assets, UiText.Translate("Hot Keys:"), FontType.NormalYellow);
        title.Draw(roi.X + ((roi.Width - title.Width()) / 2), roi.Y + 16, display);

        background.ApplyTextBackgroundShading(categoryRoi);
        background.ApplyTextBackgroundShading(new Rect(hotKeyRoi.X, hotKeyRoi.Y, layout.KeyDescriptionWidth + 8, hotKeyRoi.Height));
        background.ApplyTextBackgroundShading(new Rect(hotKeyRoi.X + layout.KeyDescriptionWidth + 8, hotKeyRoi.Y, layout.HotKeyWidth, hotKeyRoi.Height));

        // OK button (dialog_hotkeys.cpp:381-383).
        Buttons.Button buttonOk = new(assets);
        string buttonOkIcn = isEvilInterface ? IcnFiles.ButtonSmallOkayEvil : IcnFiles.ButtonSmallOkayGood;
        background.RenderButton(buttonOk, buttonOkIcn, 0, 1, new Point(0, 7), StandardWindow.Padding.BottomCenter);

        HotKeyList listbox = new(assets, settings, roi.Position);
        listbox.Display = display;
        listbox.SetKeyDescriptionWidth(layout.KeyDescriptionWidth);
        listbox.SetHotKeyWidth(layout.HotKeyWidth);
        listbox.SetAreaItems(new Rect(hotKeyRoi.X, hotKeyRoi.Y + 3, hotKeyRoi.Width - 3, hotKeyRoi.Height - 4));

        int scrollbarOffsetX = roi.X + roi.Width - 35;
        background.RenderScrollbarBackground(new Rect(scrollbarOffsetX, hotKeyRoi.Y, hotKeyRoi.Width, hotKeyRoi.Height), isEvilInterface);

        int topPartHeight = 19;
        string listIcnId = isEvilInterface ? IcnFiles.ScrollEvil : IcnFiles.Scroll;
        ++scrollbarOffsetX;

        listbox.SetScrollButtonUp(listIcnId, 0, 1, new Point(scrollbarOffsetX, hotKeyRoi.Y + 1));
        listbox.SetScrollButtonDn(listIcnId, 2, 3, new Point(scrollbarOffsetX, hotKeyRoi.Y + hotKeyRoi.Height - 15));
        listbox.SetScrollBarArea(new Rect(scrollbarOffsetX + 2, hotKeyRoi.Y + topPartHeight, 10, hotKeyRoi.Height - (2 * topPartHeight)));
        listbox.SetScrollBarImage(assets.GetImage(listIcnId, 4));
        listbox.SetAreaMaxItems((hotKeyRoi.Height - 7) / DialogText.GetFontHeight(FontSize.Normal));

        List<CategorySelection> categorySelections = [];
        DrawHotKeyCategories(assets, display, settings, categoryRoi, selectedCategory, layout.CategoryWidth, categorySelections);

        List<(HotKeyEvent Event, HotKeyCategory Category)> content = [.. events];
        listbox.SetListContent(content);
        if (selectedIndex >= 0 && selectedIndex < content.Count)
        {
            listbox.SetCurrent(selectedIndex);
        }

        listbox.UpdateScrollBarImage();
        listbox.Redraw();

        return layout;
    }

    /// <summary><c>HotKeyList</c> (dialog_hotkeys.cpp:179-302).</summary>
    private sealed class HotKeyList : ListBox<(HotKeyEvent Event, HotKeyCategory Category)>
    {
        private readonly IcnAssets _assets;
        private int _keyDescriptionWidth;
        private int _hotKeyWidth;

        public HotKeyList(IcnAssets assets, Settings settings, Point pt)
            : base(assets, pt)
        {
            _assets = assets;
            _ = settings;
        }

        public void SetKeyDescriptionWidth(int width) => _keyDescriptionWidth = width;

        public void SetHotKeyWidth(int width) => _hotKeyWidth = width;

        public override void RedrawItem((HotKeyEvent Event, HotKeyCategory Category) item, int ox, int oy, bool current) =>
            HotkeysDialog.RedrawItem(_assets, Display, item.Event, ox, oy, current, _keyDescriptionWidth, _hotKeyWidth);

        public override void RedrawBackground(Point position)
        {
        }

        public override void ActionCurrentUp()
        {
        }

        public override void ActionCurrentDn()
        {
        }

        public override void ActionListDoubleClick((HotKeyEvent Event, HotKeyCategory Category) item)
        {
        }

        public override void ActionListSingleClick((HotKeyEvent Event, HotKeyCategory Category) item)
        {
        }

        public override void ActionListPressRight((HotKeyEvent Event, HotKeyCategory Category) item)
        {
        }
    }
}
