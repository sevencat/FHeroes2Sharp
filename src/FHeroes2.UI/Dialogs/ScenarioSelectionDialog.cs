using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FHeroes2.UI.Buttons;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The scenario selection dialog, the equivalent of
/// <c>src/fheroes2/dialog/dialog_selectscenario.cpp</c> + <c>dialog_selectscenario.h</c>:
/// the layout constants (58-91), the icon helpers (421-455), <c>_renderScenarioListItem</c> (304-317),
/// <c>_renderSelectedScenarioInfo</c> (319-349), <c>_renderMapName</c> (351-360),
/// <c>RedrawItem</c>/<c>RedrawBackground</c> (286-302), <c>SelectMapSize</c> (362-384),
/// <c>GetInitialMapId</c> (244-257), <c>GetCenteredTextXCoordinate</c> (259-263) and the first
/// frame of <c>Dialog::SelectScenario</c> (462-620).
/// </summary>
/// <remarks>
/// Only the drawing part is ported here (the interactive LocalEvent loop of lines 622-831 is not);
/// the layout arithmetic mirrors <c>SelectScenario</c> so the 640x480 frame can be compared byte
/// for byte with the reference exporter (tools/scripts/CompareScenarioWithReference.ps1).
/// </remarks>
public static class ScenarioSelectionDialog
{
    // MAP LIST (dialog_selectscenario.cpp:61-70).
    public const int ScenarioListCountPlayersOffsetX = 48;
    public const int ScenarioListMapSizeOffsetX = 67;
    public const int ScenarioListMapTypeOffsetX = 86;
    public const int ScenarioListMapNameOffsetX = 104;
    public const int ScenarioListMapNameWidth = 160;
    public const int ScenarioListVictoryConditionOffsetX = 266;
    public const int ScenarioListLossConditionOffsetX = 285;
    public const int ScenarioListRowOffsetY = 57;
    public const int ScenarioListColumnHeight = 175;
    public const int MapListRowSpacingY = 4;

    // SELECTED (dialog_selectscenario.cpp:72-87).
    public const int SelectedScenarioCountPlayersOffsetX = 45;
    public const int SelectedScenarioMapSizeOffsetX = 64;
    public const int SelectedScenarioMapTypeOffsetX = 83;
    public const int SelectedScenarioMapNameOffsetX = 108;
    public const int SelectedScenarioMapNameWidth = 160;
    public const int SelectedScenarioVictoryConditionOffsetX = 276;
    public const int SelectedScenarioLossConditionOffsetX = 295;
    public const int SelectedScenarioDifficultyOffsetX = 220;
    public const int SelectedScenarioDifficultyOffsetY = 293;
    public const int SelectedScenarioDifficultyWidth = 114;
    public const int SelectedScenarioDifficultyHeight = 20;
    public const int SelectedScenarioDescriptionOffsetX = 42;
    public const int SelectedScenarioDescriptionOffsetY = 318;
    public const int SelectedScenarioDescriptionBoxWidth = 292;
    public const int SelectedScenarioDescriptionHeight = 90;
    public const int SelectedScenarioGeneralOffsetY = 265;

    // COMMON (dialog_selectscenario.cpp:89-90).
    public const int IconSize = 18;
    public const int MapSizeButtonOffsetY = 23;

    /// <summary>The panel rectangle of <c>SelectScenario</c> (dialog_selectscenario.cpp:517-518).</summary>
    public readonly record struct Layout(Rect Panel, Rect ShadowArea);

    /// <summary><c>currentMapFilter</c> (dialog_selectscenario.cpp:93): the selected map size filter.</summary>
    public static MapSize CurrentMapFilter { get; set; } = MapSize.ZERO;

    /// <summary><c>GetCenteredTextXCoordinate</c> (dialog_selectscenario.cpp:259-263).</summary>
    public static int GetCenteredTextXCoordinate(int startCoordX, int areaWidth, int textWidth)
    {
        int centerTransform = areaWidth > textWidth ? (areaWidth - textWidth) / 2 : 0;
        return startCoordX + centerTransform;
    }

    /// <summary>
    /// <c>GetInitialMapId</c> (dialog_selectscenario.cpp:244-257): the index of the map stored in
    /// the settings (<c>Settings::getCurrentMapInfo()</c>) or 0.
    /// </summary>
    public static int GetInitialMapId(IReadOnlyList<FileInfo> lists, FileInfo? currentMapInfo = null)
    {
        currentMapInfo ??= Settings.Get().GetCurrentMapInfo();
        for (int mapId = 0; mapId < lists.Count; ++mapId)
        {
            if (string.Equals(lists[mapId].Name, currentMapInfo.Name, StringComparison.Ordinal)
                && string.Equals(lists[mapId].Filename, currentMapInfo.Filename, StringComparison.Ordinal))
            {
                return mapId;
            }
        }

        return 0;
    }

    /// <summary>
    /// <c>getMapTypeName</c> (dialog_selectscenario.cpp:132-148): the localised name of a map
    /// version.
    /// </summary>
    public static string GetMapTypeName(GameVersion version)
    {
        string key = version switch
        {
            GameVersion.SUCCESSION_WARS => "The Succession Wars",
            GameVersion.PRICE_OF_LOYALTY => "The Price of Loyalty",
            GameVersion.RESURRECTION => "Resurrection",
            _ => string.Empty,
        };

        return key.Length == 0 ? string.Empty : UiText.Translate(key);
    }

    /// <summary>
    /// <c>SelectScenario</c> (dialog_selectscenario.cpp:462-620), first frame only: the panel
    /// shadow, the map size buttons, the scenario list box filled with
    /// <see cref="CurrentMapFilter"/> (falling back to all maps when that size has no maps), the
    /// initially selected map (<see cref="GetInitialMapId"/>) and the pressed map size button.
    /// Returns the dialog layout and the two lists the reference keeps as locals.
    /// </summary>
    public static Layout DrawDialog(IcnAssets assets, Sprite display, List<FileInfo> all, bool isForEditor, FileInfo? currentMapInfo = null)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(all);

        List<FileInfo> small = [];
        List<FileInfo> medium = [];
        List<FileInfo> large = [];
        List<FileInfo> xlarge = [];

        foreach (FileInfo info in all)
        {
            switch (info.Width)
            {
                case (int)MapSize.SMALL:
                    small.Add(info);
                    break;
                case (int)MapSize.MEDIUM:
                    medium.Add(info);
                    break;
                case (int)MapSize.LARGE:
                    large.Add(info);
                    break;
                case (int)MapSize.XLARGE:
                    xlarge.Add(info);
                    break;
                default:
                    continue;
            }
        }

        Sprite panel = assets.GetImage(IcnFiles.ReqSbkg, 0);
        Rect rt = new((display.Width - panel.Width) / 2, (display.Height - panel.Height) / 2, panel.Width, panel.Height);

        // dialog_selectscenario.cpp:520: the restorer captures the shadow area and restores it
        // when the dialog is closed (not part of a single frame).
        Rect shadowArea = new(rt.X - StandardWindow.ShadowWidthPx, rt.Y, rt.Width + StandardWindow.ShadowWidthPx, rt.Height + StandardWindow.ShadowWidthPx);
        _ = shadowArea;

        Sprite shadow = assets.GetImage(IcnFiles.ReqSbkg, 1);
        ImageOps.Blit(shadow, display, rt.X - StandardWindow.ShadowWidthPx, rt.Y + StandardWindow.ShadowWidthPx);

        Button buttonOk = new(assets, rt.X + 140, rt.Y + 410, IcnFiles.ButtonSmallOkayGood, 0, 1);
        Button buttonSelectSmall = new(assets, rt.X + 36, rt.Y + MapSizeButtonOffsetY, IcnFiles.ButtonMapSizeSmall, 0, 1);
        Button buttonSelectMedium = new(assets, rt.X + 98, rt.Y + MapSizeButtonOffsetY, IcnFiles.ButtonMapSizeMedium, 0, 1);
        Button buttonSelectLarge = new(assets, rt.X + 160, rt.Y + MapSizeButtonOffsetY, IcnFiles.ButtonMapSizeLarge, 0, 1);
        Button buttonSelectXLarge = new(assets, rt.X + 222, rt.Y + MapSizeButtonOffsetY, IcnFiles.ButtonMapSizeXLarge, 0, 1);
        Button buttonSelectAll = new(assets, rt.X + 284, rt.Y + MapSizeButtonOffsetY, IcnFiles.ButtonMapSizeAll, 0, 1);

        ScenarioListBox scenarioList = new(assets, display, rt.Position);
        scenarioList.SetScrollButtonUp(IcnFiles.Requests, 5, 6, new Point(rt.X + 327, rt.Y + 55));
        scenarioList.SetScrollButtonDn(IcnFiles.Requests, 7, 8, new Point(rt.X + 327, rt.Y + 217));
        scenarioList.SetScrollBarArea(new Rect(rt.X + 328, rt.Y + 73, 12, 140));
        scenarioList.SetAreaMaxItems(9); // This has impact on displaying selected scenario info
        scenarioList.SetAreaItems(new Rect(rt.X + 55, rt.Y + 55, 270, 175));
        scenarioList.SetForEditorMode(isForEditor);

        ButtonBase currentPressedButton;
        List<FileInfo> currentMapsList;

        // dialog_selectscenario.cpp:573-599: the button/list matching the current filter, falling
        // back to "all maps" when that size has no maps.
        switch (CurrentMapFilter)
        {
            case MapSize.SMALL:
                currentPressedButton = buttonSelectSmall;
                currentMapsList = small;
                break;
            case MapSize.MEDIUM:
                currentPressedButton = buttonSelectMedium;
                currentMapsList = medium;
                break;
            case MapSize.LARGE:
                currentPressedButton = buttonSelectLarge;
                currentMapsList = large;
                break;
            case MapSize.XLARGE:
                currentPressedButton = buttonSelectXLarge;
                currentMapsList = xlarge;
                break;
            default:
                currentPressedButton = buttonSelectAll;
                currentMapsList = all;
                CurrentMapFilter = MapSize.ZERO;
                break;
        }

        if (currentMapsList.Count == 0)
        {
            currentPressedButton = buttonSelectAll;
            currentMapsList = all;
            CurrentMapFilter = MapSize.ZERO;
        }

        scenarioList.SelectMapSize(currentMapsList, (int)CurrentMapFilter);
        scenarioList.SetCurrent(GetInitialMapId(currentMapsList, currentMapInfo));

        currentPressedButton.Press();

        scenarioList.RedrawBackground(rt.Position);
        scenarioList.Redraw();

        buttonOk.Draw(display);
        buttonSelectSmall.Draw(display);
        buttonSelectMedium.Draw(display);
        buttonSelectLarge.Draw(display);
        buttonSelectXLarge.Draw(display);
        buttonSelectAll.Draw(display);

        return new Layout(rt, new Rect(rt.X - StandardWindow.ShadowWidthPx, rt.Y, rt.Width + StandardWindow.ShadowWidthPx, rt.Height + StandardWindow.ShadowWidthPx));
    }

    /// <summary><c>_getPlayersCountIcon</c> (dialog_selectscenario.cpp:421-425): REQUESTS frame 19 + player count.</summary>
    public static Sprite GetPlayersCountIcon(IcnAssets assets, int kingdomColors) =>
        assets.GetImage(IcnFiles.Requests, 19 + PlayerColors.Count(kingdomColors));

    /// <summary><c>_getMapTypeIcon</c> (dialog_selectscenario.cpp:427-443): MAP_TYPE_ICON frame by game version.</summary>
    public static Sprite GetMapTypeIcon(IcnAssets assets, GameVersion version) => version switch
    {
        GameVersion.SUCCESSION_WARS => assets.GetImage(IcnFiles.MapTypeIcon, 0),
        GameVersion.PRICE_OF_LOYALTY => assets.GetImage(IcnFiles.MapTypeIcon, 1),
        GameVersion.RESURRECTION => assets.GetImage(IcnFiles.MapTypeIcon, 2),
        _ => assets.GetImage(string.Empty, 0),
    };

    /// <summary><c>_getWinConditionsIcon</c> (dialog_selectscenario.cpp:445-449): REQUESTS frame 30 + condition.</summary>
    public static Sprite GetWinConditionsIcon(IcnAssets assets, int condition) => assets.GetImage(IcnFiles.Requests, 30 + condition);

    /// <summary><c>_getLossConditionsIcon</c> (dialog_selectscenario.cpp:451-455): REQUESTS frame 36 + condition.</summary>
    public static Sprite GetLossConditionsIcon(IcnAssets assets, int condition) => assets.GetImage(IcnFiles.Requests, 36 + condition);

    /// <summary>
    /// <c>_renderMapIcon</c> (dialog_selectscenario.cpp:386-419): REQUESTS frame 26..29 for the
    /// four map sizes; any other size draws a 17x17 icon: the colour (0x8D, 0x73, 0xFF) filled
    /// inside a 1 pixel border of 0 with a small white "N".
    /// </summary>
    public static void RenderMapIcon(IcnAssets assets, Sprite display, int size, int coordX, int coordY)
    {
        int mapIconIndex = size switch
        {
            (int)MapSize.SMALL => 26,
            (int)MapSize.MEDIUM => 27,
            (int)MapSize.LARGE => 28,
            (int)MapSize.XLARGE => 29,
            _ => -1,
        };

        if (mapIconIndex == -1)
        {
            Sprite icon = new(17, 17);
            icon.Reset();
            ImageOps.Fill(icon, 1, 1, 15, 15, ColorConversionTable.GetColorId(0x8D, 0x73, 0xFF));

            // dialog_selectscenario.cpp:411-412: Text( _( "N" ), smallWhite ) drawn on the icon.
            DialogText text = new(assets, UiText.Translate("N"), FontType.SmallWhite);
            text.Draw((17 - text.Width()) / 2, (17 - text.Height()) / 2, icon);

            ImageOps.Blit(icon, display, coordX, coordY);
        }
        else
        {
            ImageOps.Blit(assets.GetImage(IcnFiles.Requests, mapIconIndex), display, coordX, coordY);
        }
    }

    /// <summary>
    /// <c>renderFileName</c> (dialog_selectscenario.cpp:265-274): the map file name in the editor
    /// mode, yellow when selected.
    /// </summary>
    public static void RenderFileName(IcnAssets assets, Sprite display, FileInfo info, bool selected, int posX, int posY)
    {
        // System::GetFileName (system.cpp:405-408): std::filesystem::path::filename().
        string fileName = Path.GetFileName(info.Filename);
        DialogText text = new(assets, fileName, selected ? FontType.NormalYellow : FontType.NormalWhite);
        string fitted = text.FitToOneRow(ScenarioListMapNameWidth);
        if (!string.Equals(fitted, fileName, StringComparison.Ordinal))
        {
            text = new DialogText(assets, fitted, selected ? FontType.NormalYellow : FontType.NormalWhite);
        }

        text.Draw(posX + ScenarioListMapNameOffsetX, posY + MapListRowSpacingY - 1, display);
    }

    /// <summary>
    /// <c>_renderMapName</c> (dialog_selectscenario.cpp:351-360): the centred map name of a list
    /// row, yellow for the selected one.
    /// </summary>
    public static void RenderMapName(IcnAssets assets, Sprite display, FileInfo info, bool selected, int offsetX, int baseYOffset)
    {
        string name = info.Name;
        FontType fontType = new(FontSize.Normal, selected ? FontColor.Yellow : FontColor.White);
        DialogText mapName = new(assets, name, fontType);
        string fitted = mapName.FitToOneRow(ScenarioListMapNameWidth);
        if (!string.Equals(fitted, name, StringComparison.Ordinal))
        {
            mapName = new DialogText(assets, fitted, fontType);
        }

        int xCoordinate = GetCenteredTextXCoordinate(offsetX + ScenarioListMapNameOffsetX, ScenarioListMapNameWidth, mapName.Width());
        int yCoordinate = baseYOffset + MapListRowSpacingY - 1;
        mapName.Draw(xCoordinate, yCoordinate, display);
    }

    /// <summary>
    /// <c>_renderScenarioListItem</c> (dialog_selectscenario.cpp:304-317): one row of the map
    /// list: player count, map size, map type, name, victory and loss condition icons.
    /// </summary>
    public static void RenderScenarioListItem(IcnAssets assets, Sprite display, FileInfo info, int offsetX, int dsty, bool current, bool isForEditor)
    {
        ImageOps.Blit(GetPlayersCountIcon(assets, info.KingdomColors), display, offsetX + ScenarioListCountPlayersOffsetX, dsty);
        RenderMapIcon(assets, display, info.Width, offsetX + ScenarioListMapSizeOffsetX, dsty);
        ImageOps.Blit(GetMapTypeIcon(assets, info.Version), display, offsetX + ScenarioListMapTypeOffsetX, dsty);
        if (isForEditor)
        {
            RenderFileName(assets, display, info, current, offsetX, dsty);
        }
        else
        {
            RenderMapName(assets, display, info, current, offsetX, dsty);
        }

        ImageOps.Blit(GetWinConditionsIcon(assets, info.VictoryConditionType), display, offsetX + ScenarioListVictoryConditionOffsetX, dsty);
        ImageOps.Blit(GetLossConditionsIcon(assets, info.LossConditionType), display, offsetX + ScenarioListLossConditionOffsetX, dsty);
    }

    /// <summary>
    /// <c>_renderSelectedScenarioInfo</c> (dialog_selectscenario.cpp:319-349): the information
    /// block of the selected map (icons, centred name, difficulty and the wrapped description).
    /// </summary>
    public static void RenderSelectedScenarioInfo(IcnAssets assets, Sprite display, FileInfo info, Point dst)
    {
        int generalY = dst.Y + SelectedScenarioGeneralOffsetY;

        ImageOps.Blit(GetPlayersCountIcon(assets, info.KingdomColors), display, dst.X + SelectedScenarioCountPlayersOffsetX, generalY);
        RenderMapIcon(assets, display, info.Width, dst.X + SelectedScenarioMapSizeOffsetX, generalY);
        ImageOps.Blit(GetMapTypeIcon(assets, info.Version), display, dst.X + SelectedScenarioMapTypeOffsetX, generalY);

        FontType nameFont = new(FontSize.Normal, FontColor.White);
        DialogText mapNameText = new(assets, info.Name, nameFont);
        string fittedName = mapNameText.FitToOneRow(ScenarioListMapNameWidth);
        if (!string.Equals(fittedName, info.Name, StringComparison.Ordinal))
        {
            mapNameText = new DialogText(assets, fittedName, nameFont);
        }

        mapNameText.Draw(
            GetCenteredTextXCoordinate(dst.X + SelectedScenarioMapNameOffsetX, SelectedScenarioMapNameWidth, mapNameText.Width()),
            generalY + 2,
            display);

        ImageOps.Blit(GetWinConditionsIcon(assets, info.VictoryConditionType), display, dst.X + SelectedScenarioVictoryConditionOffsetX, generalY);
        ImageOps.Blit(GetLossConditionsIcon(assets, info.LossConditionType), display, dst.X + SelectedScenarioLossConditionOffsetX, generalY);

        FontType white = new(FontSize.Normal, FontColor.White);
        DialogText difficultyLabelText = new(assets, UiText.Translate("Map difficulty:"), white);
        difficultyLabelText.Draw(dst.X + 210 - difficultyLabelText.Width(), dst.Y + SelectedScenarioDifficultyOffsetY, display);

        DialogText difficultyText = new(assets, Difficulty.String(info.Difficulty), white);
        difficultyText.Draw(
            GetCenteredTextXCoordinate(dst.X + SelectedScenarioDifficultyOffsetX, SelectedScenarioDifficultyWidth, difficultyText.Width()),
            dst.Y + SelectedScenarioDifficultyOffsetY,
            display);

        DialogText descriptionText = new(assets, info.Description, white);
        descriptionText.SetUniformVerticalAlignment(false);
        string fittedDescription = descriptionText.FitToArea(SelectedScenarioDescriptionBoxWidth - 8, SelectedScenarioDescriptionHeight - 3);
        if (!string.Equals(fittedDescription, info.Description, StringComparison.Ordinal))
        {
            descriptionText = new DialogText(assets, fittedDescription, white);
            descriptionText.SetUniformVerticalAlignment(false);
        }

        descriptionText.Draw(
            dst.X + SelectedScenarioDescriptionOffsetX + 4,
            dst.Y + SelectedScenarioDescriptionOffsetY + 3,
            SelectedScenarioDescriptionBoxWidth - 8,
            display);
    }

    /// <summary>
    /// <c>ScenarioListBox</c> (dialog_selectscenario.h:40-101, dialog_selectscenario.cpp:286-460).
    /// </summary>
    private sealed class ScenarioListBox : ListBox<FileInfo>
    {
        private readonly IcnAssets _assets;
        private readonly int _offsetX;
        private int _selectedSize = (int)MapSize.ZERO;
        private bool _isForEditor;

        public ScenarioListBox(IcnAssets assets, Sprite display, Point pt)
            : base(assets, pt)
        {
            _assets = assets;
            Display = display;
            _offsetX = pt.X;
        }

        /// <summary><c>setForEditorMode</c> (dialog_selectscenario.h:82-85).</summary>
        public void SetForEditorMode(bool isForEditor) => _isForEditor = isForEditor;

        /// <summary>
        /// <c>RedrawItem</c> (dialog_selectscenario.cpp:286-292): the whole row is drawn 4 pixels
        /// lower than the list slot.
        /// </summary>
        public override void RedrawItem(FileInfo info, int dstx, int dsty, bool current)
        {
            dsty += MapListRowSpacingY;
            ScenarioSelectionDialog.RenderScenarioListItem(_assets, Display, info, _offsetX, dsty, current, _isForEditor);
        }

        /// <summary>
        /// <c>RedrawBackground</c> (dialog_selectscenario.cpp:294-302): the panel background
        /// (REQSBKG frame 0) and the selected map information when a row is selected.
        /// </summary>
        public override void RedrawBackground(Point dst)
        {
            ImageOps.Blit(_assets.GetImage(IcnFiles.ReqSbkg, 0), Display, dst.X, dst.Y);

            if (IsSelected())
            {
                ScenarioSelectionDialog.RenderSelectedScenarioInfo(_assets, Display, GetCurrent(), dst);
            }
        }

        /// <summary>
        /// <c>SelectMapSize</c> (dialog_selectscenario.cpp:362-384): rebuilds the scrollbar
        /// slider for the new list, replaces the content and keeps the current item selected
        /// when its size matches the new filter (or the filter is ZERO).
        /// </summary>
        public void SelectMapSize(List<FileInfo> mapsList, int selectedSize)
        {
            Sprite originalSlider = _assets.GetImage(IcnFiles.EScroll, 3);
            Sprite updatedScrollbarSlider = Scrollbar.GenerateScrollbarSlider(
                originalSlider,
                false,
                140,
                9,
                mapsList.Count,
                new Rect(0, 0, originalSlider.Width, 8),
                new Rect(0, 7, originalSlider.Width, 8));
            SetScrollBarImage(updatedScrollbarSlider);

            FileInfo currentScenario;
            if (SizeInternal() > 0)
            {
                currentScenario = GetCurrent();
            }
            else
            {
                currentScenario = mapsList[0];
            }

            SetListContent(mapsList);

            if (currentScenario.Width == selectedSize || selectedSize == (int)MapSize.ZERO)
            {
                SetCurrent(currentScenario);
            }

            _selectedSize = selectedSize;
        }

        /// <summary><c>ActionListDoubleClick</c> (dialog_selectscenario.cpp:457-460).</summary>
        public override void ActionListDoubleClick(FileInfo item)
        {
            // The reference sets its own _isDoubleClicked flag; the C# double click state lives in
            // ListBox<T> and is exposed by IsDoubleClicked() (interface_list.h:127-130).
        }

        public override void ActionCurrentUp()
        {
        }

        public override void ActionCurrentDn()
        {
        }

        public override void ActionListSingleClick(FileInfo item)
        {
        }

        public override void ActionListPressRight(FileInfo item)
        {
        }
    }
}
