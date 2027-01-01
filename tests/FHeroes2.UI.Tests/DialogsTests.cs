using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Game;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Unit tests for the three settings list dialogs (M2.6d): <see cref="LanguageSelectionDialog"/>
/// (dialog_language_selection.cpp getLanguage), <see cref="ResolutionDialog"/>
/// (dialog_resolution.cpp getNewResolution) and <see cref="HotkeysDialog"/>
/// (dialog_hotkeys.cpp openHotkeysDialog). The pixel comparisons live in
/// <see cref="DialogsReferenceTests"/>; these tests pin the layout arithmetic.
/// </summary>
[Collection("GlobalUiState")]
public sealed class DialogsTests
{
    [Fact]
    public void LanguageSelectionDialog_LayoutOn640x480WithSixLanguages()
    {
        // maxDialogHeight = 17 * clamp(6, 11, 22) + 3 + 4 + 112 = 306; width = 24 + 270 + 48 + 3 = 345.
        Assert.Equal(306, LanguageSelectionDialog.GetDialogHeight(480, 6));
        LanguageSelectionDialog.Layout layout = LanguageSelectionDialog.ComputeLayout(640, 480, 6);
        Assert.Equal(new Rect(147, 87, 345, 306), layout.ActiveArea);
        Assert.Equal(new Rect(131, 71, 377, 338), layout.WindowArea);
        Assert.Equal(new Rect(115, 71, 393, 354), layout.TotalArea);
        // listRoi = ( roi.x + 24, roi.y + 37, 270, roi.height - 112 ).
        Assert.Equal(new Rect(171, 124, 270, 194), layout.ListRoi);
        // selectedLangRoi = ( listRoi.x, listRoi.y + listRoi.height + 12, 270, 21 ).
        Assert.Equal(new Rect(171, 330, 270, 21), layout.SelectedLanguageRoi);
    }

    [Fact]
    public void LanguageSelectionDialog_HeightIsClampedToElevenTwelveRowsAndScreenMinus100()
    {
        // 11 rows: 17*11 + 3 + 4 + 112 = 306 (the clamp minimum).
        Assert.Equal(306, LanguageSelectionDialog.GetDialogHeight(480, 2));
        // 22 rows: 17*22 + 3 + 4 + 112 = 493 > 480 - 100 = 380 -> 380.
        Assert.Equal(380, LanguageSelectionDialog.GetDialogHeight(480, 22));
        Assert.Equal(380, LanguageSelectionDialog.GetDialogHeight(480, 40));
        // 12 rows: 17*12 + 119 = 323 <= 380.
        Assert.Equal(323, LanguageSelectionDialog.GetDialogHeight(480, 12));
    }

    [Fact]
    public void ResolutionDialog_LayoutAndStrings()
    {
        Assert.Equal(306, ResolutionDialog.GetDialogHeight(480, 3));
        ResolutionDialog.Layout layout = ResolutionDialog.ComputeLayout(640, 480, 3);
        Assert.Equal(new Rect(147, 87, 345, 306), layout.ActiveArea);
        Assert.Equal(new Rect(131, 71, 377, 338), layout.WindowArea);
        Assert.Equal(new Rect(171, 124, 270, 194), layout.ListRoi);
        Assert.Equal(new Rect(171, 330, 270, 21), layout.SelectedResolutionRoi);

        // dialog_resolution.cpp:61-72 getResolutionStrings.
        Assert.Equal(("640", "480"), ResolutionDialog.GetResolutionStrings(new ResolutionInfo(640, 480)));
        // A non-4:3 screen adds the scale factor: 1000 / 640 = 1.5625 -> "x1.5".
        Assert.Equal(("640", "480 (x1.5)"), ResolutionDialog.GetResolutionStrings(new ResolutionInfo(640, 480, 1000, 750)));
    }

    [Fact]
    public void ResolutionDialog_MiddleTextAndItemHeightMatchTheReference()
    {
        Assert.Equal(" x ", ResolutionDialog.MiddleText);
        Assert.Equal(19, ResolutionDialog.ResolutionItemHeight);
        Assert.Equal(6, ResolutionDialog.TextOffsetYCorrection);
        Assert.Equal(270, ResolutionDialog.TextAreaWidth);
        Assert.Equal(48, ResolutionDialog.ScrollBarAreaWidth);
        Assert.Equal(24, ResolutionDialog.PaddingLeftSide);
    }

    [Fact]
    public void HotkeysDialog_LayoutOn640x480UsesTheMinimumWidths()
    {
        Settings settings = new(new GameText());
        List<(HotKeyEvent Event, HotKeyCategory Category)> events = HotKeys.GetAllHotKeyEvents(settings);
        Assert.NotEmpty(events);

        // At 640x480 the dialog width is capped at 640: listsAllowedWidening = 0,
        // wideningCoefficient = 0, so the lists keep the minimum widths 150/280/120.
        HotkeysDialog.Layout layout = HotkeysDialog.ComputeLayout(settings, events, 640, 480);
        Assert.Equal(new Rect(0, 0, 640, 480), layout.ActiveArea);
        Assert.Equal(new Rect(-16, -16, 672, 512), layout.WindowArea);
        // listRoi = ( roi.x + 24, roi.y + 37, 150 + 280 + 120 + 16, 480 - 75 ).
        Assert.Equal(new Rect(24, 37, 566, 405), layout.ListRoi);
        // categoryRoi = ( listRoi.x, listRoi.y, categoryWidth + 8, listRoi.height ).
        Assert.Equal(new Rect(24, 37, 158, 405), layout.CategoryRoi);
        // hotKeyRoi = ( listRoi.x + categoryWidth + 8, listRoi.y, keyDescriptionWidth + hotKeyWidth + 8, listRoi.height ).
        Assert.Equal(new Rect(182, 37, 408, 405), layout.HotKeyRoi);
        Assert.Equal(150, layout.CategoryWidth);
        Assert.Equal(280, layout.KeyDescriptionWidth);
        Assert.Equal(120, layout.HotKeyWidth);
    }

    [Fact]
    public void HotkeysDialog_LayoutWidensTheListsOnAWiderScreen()
    {
        Settings settings = new(new GameText());
        List<(HotKeyEvent Event, HotKeyCategory Category)> events = HotKeys.GetAllHotKeyEvents(settings);

        // 1024x768: maxDialogWidth = max(1024 - 150, 640) = 874, listsAllowedWidening = 234.
        HotkeysDialog.Layout layout = HotkeysDialog.ComputeLayout(settings, events, 1024, 768);
        Assert.True(layout.CategoryWidth >= 150);
        Assert.True(layout.KeyDescriptionWidth >= 280);
        Assert.True(layout.HotKeyWidth >= 120);
        Assert.True(layout.CategoryWidth + layout.KeyDescriptionWidth + layout.HotKeyWidth + HotkeysDialog.DialogExtraWidth <= 874);
        // The dialog is centred: StandardWindow( width, height, ... ) rounds the position up.
        int width = layout.ActiveArea.Width;
        int expectedX = ((1024 - width) / 2) + (((1024 - width) & 1) != 0 ? 1 : 0);
        Assert.Equal(expectedX, layout.ActiveArea.X);
        Assert.Equal((768 - 668) / 2, layout.ActiveArea.Y); // height = max(768 - 100, 480) = 668
        Assert.Equal(668, layout.ActiveArea.Height);
    }

    [Fact]
    public void HotkeysDialog_ConstantsMatchTheReference()
    {
        Assert.Equal(280, HotkeysDialog.MinKeyDescriptionWidth);
        Assert.Equal(120, HotkeysDialog.MinHotKeyWidth);
        Assert.Equal(150, HotkeysDialog.MinCategoryWidth);
        Assert.Equal(90, HotkeysDialog.DialogExtraWidth);
    }

    [Fact]
    public void HotkeysDialog_GetCategoryNameUsesTheTranslatedNames()
    {
        Assert.Equal("All Categories", HotkeysDialog.GetCategoryName(null));
        Assert.Equal(HotKeys.GetHotKeyCategoryName(HotKeyCategory.GLOBAL), HotkeysDialog.GetCategoryName(HotKeyCategory.GLOBAL));
    }
}
