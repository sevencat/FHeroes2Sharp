using System.Globalization;
using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Audio;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Audio;
using FHeroes2.Game.Campaign;
using FHeroes2.UI.Buttons;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The layout produced by the first frame of <c>Game::SelectCampaignScenario</c>
/// (fheroes2 <c>src/fheroes2/game/game_campaign.cpp:1373-1731</c>): the widgets and areas the
/// interactive loop (not ported yet) operates on.
/// </summary>
public sealed class CampaignScenarioDialogLayout
{
    public Point Top { get; init; }

    public Size BackgroundSize { get; init; }

    public Button ButtonViewIntro { get; init; } = null!;

    public Button ButtonRestart { get; init; } = null!;

    public Button ButtonOk { get; init; } = null!;

    public Button ButtonCancel { get; init; } = null!;

    public Button ButtonDifficulty { get; init; } = null!;

    public ButtonGroup ButtonChoices { get; init; } = null!;

    public int? ScenarioBonusId { get; init; }

    public ButtonGroup SelectableScenarioButtons { get; init; } = null!;

    public List<ScenarioInfoId> SelectableScenarios { get; init; } = [];

    public List<Rect> ChoiceAreas { get; init; } = [];

    public Rect AreaDaysSpent { get; init; }

    public Rect ScenarioTitleArea { get; init; }

    public bool IsMapPresent { get; init; }

    public bool AllowToRestart { get; init; }

    public int Difficulty { get; init; }
}

/// <summary>
/// The campaign scenario selection screen, a port of
/// <c>src/fheroes2/game/game_campaign.cpp</c>:
/// <c>drawCampaignNameHeader</c> (872-897), <c>addScenarioButton</c> (205-279),
/// <c>DrawCampaignScenarioIcons</c> (281-419), <c>DrawCampaignScenarioDescription</c> (421-458),
/// <c>drawObtainedCampaignAwards</c> (434-479), <c>setCampaignDifficulty</c> (913-1060) and the
/// first frame of <c>Game::SelectCampaignScenario</c> (1373-1731).
/// </summary>
/// <remarks>
/// Only the drawing of the first frame is ported here; the interactive <c>LocalEvent</c> loop
/// (1733-1874) and the popups are left for the input milestone.
/// </remarks>
public static class CampaignScenarioDialog
{
    /// <summary>
    /// First frame of <c>Game::SelectCampaignScenario</c> (game_campaign.cpp:1373-1731).
    /// <paramref name="prevMode"/> is unused by the first frame (only the loop uses it) and is
    /// kept for signature parity with the reference.
    /// </summary>
    public static CampaignScenarioDialogLayout DrawDialog(IcnAssets assets, Sprite display, GameMode prevMode, bool allowToRestart)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);

        ImageOps.FillSprite(display, 0);

        CampaignSaveData campaignSaveData = CampaignSaveData.Get();
        int chosenCampaignID = campaignSaveData.GetCampaignID();
        CampaignData campaignData = CampaignData.GetCampaignData(chosenCampaignID);
        ScenarioInfoId currentScenarioInfoId = campaignSaveData.GetCurrentScenarioInfoId();
        List<ScenarioData> scenarios = campaignData.GetAllScenarios();
        ScenarioData scenario = scenarios[currentScenarioInfoId.ScenarioId];

        // fheroes2::GameInterfaceTypeRestorer (game_campaign.cpp:1388): the Roland campaign uses
        // the GOOD interface, all other campaigns the EVIL one. The restorer restores the previous
        // value in its destructor; here that happens when the function returns.
        Settings settings = Settings.Get();
        InterfaceType previousInterface = settings.GetInterfaceType();
        settings.SetInterfaceType(chosenCampaignID == CampaignID.ROLAND_CAMPAIGN ? InterfaceType.Good : InterfaceType.Evil);
        try
        {
            if (!allowToRestart)
            {
                GameCampaign.PlayCurrentScenarioVideo();
            }

            GameCampaign.OutputCampaignScenarioInfoInTextSupportMode(allowToRestart);

            PlayCampaignMusic(chosenCampaignID);

            string backgroundIconID = chosenCampaignID switch
            {
                CampaignID.ROLAND_CAMPAIGN => IcnFiles.CampBkgGood,
                CampaignID.ARCHIBALD_CAMPAIGN => IcnFiles.CampBkgEvil,
                CampaignID.PRICE_OF_LOYALTY_CAMPAIGN or CampaignID.DESCENDANTS_CAMPAIGN or CampaignID.WIZARDS_ISLE_CAMPAIGN or CampaignID.VOYAGE_HOME_CAMPAIGN
                    => IcnFiles.XCmpBkg,
                _ => IcnFiles.Unknown,
            };

            Sprite backgroundImage = assets.GetImage(backgroundIconID, 0);
            int backgroundImageWidth = backgroundImage.Width;
            Point top = new((display.Width - backgroundImageWidth) / 2, (display.Height - backgroundImage.Height) / 2);

            ImageOps.Blit(backgroundImage, display, top.X, top.Y);
            DrawCampaignNameHeader(assets, chosenCampaignID, display, top);

            string buttonIconID = GameCampaign.GetCampaignButtonId(chosenCampaignID);

            // The space between VIEW INTRO and CANCEL is divided by 3 for the 3 interbutton
            // spaces. The OKAY and RESTART buttons never appear together.
            const int backgroundMargin = 30;
            int viewIntroPlacement = top.X + backgroundMargin;
            int endOfViewIntroPlacement = viewIntroPlacement + assets.GetImage(buttonIconID, 0).Width;
            int cancelPlacement = top.X + backgroundImageWidth - backgroundMargin - assets.GetImage(buttonIconID, 6).Width;
            int spaceBetweenViewIntroAndCancel = cancelPlacement - endOfViewIntroPlacement;
            int difficultyButtonWidth = assets.GetImage(buttonIconID, 8).Width;
            int okayRestartIndex = allowToRestart ? 2 : 4;
            int middleButtonsMargin = (spaceBetweenViewIntroAndCancel - difficultyButtonWidth - assets.GetImage(buttonIconID, okayRestartIndex).Width) / 3;
            int difficultyPlacement = endOfViewIntroPlacement + middleButtonsMargin;
            int okRestartPlacement = difficultyPlacement + difficultyButtonWidth + middleButtonsMargin;

            int buttonOffsetY = top.Y + 431;

            Button buttonViewIntro = new(assets, viewIntroPlacement, buttonOffsetY, buttonIconID, 0, 1);
            Button buttonRestart = new(assets, okRestartPlacement, buttonOffsetY, buttonIconID, 2, 3);
            Button buttonOk = new(assets, okRestartPlacement, buttonOffsetY, buttonIconID, 4, 5);
            Button buttonCancel = new(assets, cancelPlacement, buttonOffsetY, buttonIconID, 6, 7);
            Button buttonDifficulty = new(assets, difficultyPlacement, buttonOffsetY, buttonIconID, 8, 9);

            ImageOps.AddGradientShadow(assets.GetImage(buttonIconID, 0), display, new Point(viewIntroPlacement, buttonOffsetY), new Point(-5, 5));
            ImageOps.AddGradientShadow(assets.GetImage(buttonIconID, okayRestartIndex), display, new Point(okRestartPlacement, buttonOffsetY), new Point(-5, 5));
            ImageOps.AddGradientShadow(assets.GetImage(buttonIconID, 6), display, new Point(cancelPlacement, buttonOffsetY), new Point(-5, 5));
            ImageOps.AddGradientShadow(assets.GetImage(buttonIconID, 8), display, new Point(difficultyPlacement, buttonOffsetY), new Point(-5, 5));

            // Create scenario bonus choice buttons (game_campaign.cpp:1499-1552).
            ButtonGroup buttonChoices = new(assets);
            int? scenarioBonusId = null;
            List<ScenarioBonusData> bonusChoices = scenario.Bonuses;

            Point optionButtonOffset = new(590, 199);
            const int optionButtonStep = 22;

            Sprite pressedButton = assets.GetImage(IcnFiles.CampXtRg, 8);
            Sprite releaseButton = new(pressedButton.Width, pressedButton.Height, pressedButton.OffsetX, pressedButton.OffsetY);
            ImageOps.Copy(
                backgroundImage,
                optionButtonOffset.X + pressedButton.OffsetX,
                optionButtonOffset.Y + pressedButton.OffsetY,
                releaseButton,
                0,
                0,
                releaseButton.Width,
                releaseButton.Height);

            int bonusChoiceCount = bonusChoices.Count;
            int saveDataBonusId = campaignSaveData.GetCurrentScenarioBonusId();

            for (int i = 0; i < bonusChoiceCount; ++i)
            {
                buttonChoices.CreateButton(optionButtonOffset.X + top.X, optionButtonOffset.Y + (optionButtonStep * i) + top.Y, releaseButton, pressedButton, i);

                if (allowToRestart && saveDataBonusId >= 0 && saveDataBonusId == i)
                {
                    scenarioBonusId = saveDataBonusId;
                    PressOption(buttonChoices, i);
                }
            }

            if (bonusChoiceCount > 0)
            {
                if (allowToRestart)
                {
                    // If the campaign scenario is already in progress, then one of the bonuses
                    // should be selected.
                    System.Diagnostics.Debug.Assert(scenarioBonusId.HasValue);
                }
                else
                {
                    // If this is the beginning of a new campaign scenario, then just select the
                    // first bonus.
                    scenarioBonusId = 0;
                    PressOption(buttonChoices, 0);
                }
            }

            // OptionButtonGroup::draw (ui_button.h:418-423).
            buttonChoices.Draw(display);

            buttonViewIntro.Draw(display);
            buttonDifficulty.Draw(display);

            bool isMapPresent = scenario.IsMapFilePresent();

            if (allowToRestart)
            {
                buttonOk.Disable();
                buttonOk.Hide();

                if (!isMapPresent)
                {
                    buttonRestart.Disable();
                }

                buttonRestart.Draw(display);
            }
            else
            {
                buttonRestart.Disable();
                buttonRestart.Hide();

                if (!isMapPresent)
                {
                    buttonOk.Disable();
                }

                buttonOk.Draw(display);
            }

            // Only one button can be enabled at the time.
            System.Diagnostics.Debug.Assert(buttonRestart.IsHidden != buttonOk.IsHidden);

            buttonCancel.Draw(display);

            DialogText textDaysSpent = new(assets, campaignSaveData.GetDaysPassed().ToString(CultureInfo.InvariantCulture), FontType.NormalWhite);
            textDaysSpent.Draw(top.X + 582 - (textDaysSpent.Width() / 2), top.Y + 33, display);

            DrawCampaignScenarioDescription(assets, display, scenario, top);

            Rect scenarioTitleArea = chosenCampaignID switch
            {
                CampaignID.ARCHIBALD_CAMPAIGN or CampaignID.ROLAND_CAMPAIGN => new Rect(top.X + 198, top.Y + 84, 200, 25),
                _ => new Rect(top.X + 198, top.Y + 84, 200, 22),
            };

            DrawObtainedCampaignAwards(assets, display, campaignSaveData, top);

            List<ScenarioInfoId> selectableScenarios = allowToRestart
                ? [currentScenarioInfoId]
                : (campaignSaveData.IsStarting() ? campaignData.GetStartingScenarios() : CampaignData.GetScenariosAfter(campaignSaveData.GetLastCompletedScenarioInfoId()));

            int selectableScenariosCount = selectableScenarios.Count;

            ButtonGroup selectableScenarioButtons = new(assets);

            int highlightedScenarioId = allowToRestart ? currentScenarioInfoId.ScenarioId : -1;
            DrawCampaignScenarioIcons(assets, display, selectableScenarioButtons, campaignData, top, highlightedScenarioId);

            for (int i = 0; i < selectableScenariosCount; ++i)
            {
                if (currentScenarioInfoId == selectableScenarios[i])
                {
                    selectableScenarioButtons.Button(i).Press();
                }

                selectableScenarioButtons.Button(i).Draw(display);
            }

            List<Rect> choiceArea = new(bonusChoiceCount);
            for (int i = 0; i < bonusChoiceCount; ++i)
            {
                Rect area = buttonChoices.Button(i).Area;
                choiceArea.Add(area with { X = area.X - 170, Width = area.Width + 170 });
            }

            Rect areaDaysSpent = new(top.X + 413, top.Y + 27, 201, 25);

            return new CampaignScenarioDialogLayout
            {
                Top = top,
                BackgroundSize = new Size(backgroundImage.Width, backgroundImage.Height),
                ButtonViewIntro = buttonViewIntro,
                ButtonRestart = buttonRestart,
                ButtonOk = buttonOk,
                ButtonCancel = buttonCancel,
                ButtonDifficulty = buttonDifficulty,
                ButtonChoices = buttonChoices,
                ScenarioBonusId = scenarioBonusId,
                SelectableScenarioButtons = selectableScenarioButtons,
                SelectableScenarios = selectableScenarios,
                ChoiceAreas = choiceArea,
                AreaDaysSpent = areaDaysSpent,
                ScenarioTitleArea = scenarioTitleArea,
                IsMapPresent = isMapPresent,
                AllowToRestart = allowToRestart,
                Difficulty = campaignSaveData.GetDifficulty(),
            };
        }
        finally
        {
            settings.SetInterfaceType(previousInterface);
        }
    }

    /// <summary>
    /// <c>OptionButtonGroup::senderUpdate</c> (ui_button.cpp:677-702): pressing one option
    /// releases all the others.
    /// </summary>
    public static void PressOption(ButtonGroup group, int index)
    {
        for (int i = 0; i < group.ButtonsCount; ++i)
        {
            if (i != index)
            {
                group.Button(i).Release();
            }
        }

        group.Button(index).Press();
    }

    /// <summary><c>drawCampaignNameHeader</c> (game_campaign.cpp:872-897).</summary>
    public static void DrawCampaignNameHeader(IcnAssets assets, int campaignId, Sprite display, Point top)
    {
        int campaignNameHeader = campaignId switch
        {
            CampaignID.PRICE_OF_LOYALTY_CAMPAIGN => 15,
            CampaignID.DESCENDANTS_CAMPAIGN => 16,
            CampaignID.WIZARDS_ISLE_CAMPAIGN => 17,
            CampaignID.VOYAGE_HOME_CAMPAIGN => 18,
            _ => -1,
        };

        if (campaignNameHeader < 0)
        {
            return;
        }

        Sprite header = assets.GetImage(IcnFiles.XCmpExt, campaignNameHeader);
        ImageOps.Blit(header, display, top.X + 24, top.Y + 25);
    }

    /// <summary><c>DrawCampaignScenarioDescription</c> (game_campaign.cpp:421-458).</summary>
    public static void DrawCampaignScenarioDescription(IcnAssets assets, Sprite display, ScenarioData scenario, Point top)
    {
        List<ScenarioBonusData> bonuses = scenario.Bonuses;

        DialogText mapNameTitle = new(assets, scenario.GetScenarioName(), FontType.NormalWhite);
        string fittedMapName = mapNameTitle.FitToOneRow(200);
        DialogText mapName = new(assets, fittedMapName, FontType.NormalWhite);
        mapName.Draw(top.X + 197 + ((200 - mapName.Width()) / 2), top.Y + 99 - (mapName.Height() / 2), display);

        int scenarioId = scenario.GetScenarioID() + 1;
        if (GameCampaign.IsBetrayalScenario(scenario.GetScenarioInfoId()))
        {
            scenarioId = GameCampaign.BetrayalScenarioId + 1;
        }

        DialogText campaignMapId = new(assets, scenarioId.ToString(CultureInfo.InvariantCulture), FontType.NormalWhite);
        campaignMapId.Draw(top.X + 172 - (campaignMapId.Width() / 2), top.Y + 99 - (campaignMapId.Height() / 2), display);

        DialogText mapDescription = new(assets, scenario.GetDescription(), FontType.NormalWhite);
        mapDescription.SetUniformVerticalAlignment(false);
        mapDescription.Draw(top.X + 34, top.Y + 134, 356, display);

        const int textChoiceWidth = 160;
        Point initialOffset = new(top.X + 425, top.Y + 211);

        for (int i = 0; i < bonuses.Count; ++i)
        {
            DialogText choiceTitle = new(assets, bonuses[i].GetName(), FontType.NormalWhite);
            string fittedChoice = choiceTitle.FitToOneRow(textChoiceWidth);
            DialogText choice = new(assets, fittedChoice, FontType.NormalWhite);
            choice.Draw(initialOffset.X, initialOffset.Y + (22 * i) - (choice.Height() / 2), display);
        }
    }

    /// <summary><c>drawObtainedCampaignAwards</c> (game_campaign.cpp:434-479).</summary>
    public static void DrawObtainedCampaignAwards(IcnAssets assets, Sprite display, CampaignSaveData campaignSaveData, Point top)
    {
        if (GameCampaign.IsBetrayalScenario(campaignSaveData.GetCurrentScenarioInfoId()))
        {
            return;
        }

        const int textAwardWidth = 180;

        // If there are more than 3 awards, we need to reduce the offset between text so that it
        // doesn't overflow out of the text box.
        List<CampaignAwardData> obtainedAwards = campaignSaveData.GetObtainedCampaignAwards();
        int awardCount = obtainedAwards.Count;
        int indexEnd = awardCount <= 4 ? awardCount : 4;
        int yOffset = awardCount > 3 ? 16 : 22;
        const int initialOffsetY = 102;

        if (awardCount == 0)
        {
            DialogText none = new(assets, Settings.Get().Text.GetText("None"), FontType.NormalWhite);
            none.Draw(top.X + 425, top.Y + initialOffsetY - (none.Height() / 2), textAwardWidth, display);
            return;
        }

        for (int i = 0; i < indexEnd; ++i)
        {
            string awardText;
            if (i < 3)
            {
                awardText = obtainedAwards[i].GetName();
            }
            else
            {
                // If we have exactly 4 obtained awards, display the fourth award, otherwise show
                // "and more...".
                awardText = awardCount == 4 ? obtainedAwards[i].GetName() : Settings.Get().Text.GetText("and more...");
            }

            DialogText awardTitle = new(assets, awardText, FontType.NormalWhite);
            string fittedAward = awardTitle.FitToOneRow(textAwardWidth);
            DialogText award = new(assets, fittedAward, FontType.NormalWhite);
            award.Draw(top.X + 425 + ((textAwardWidth - award.Width()) / 2), top.Y + initialOffsetY + (yOffset * i) - (award.Height() / 2), display);
        }
    }

    /// <summary><c>DrawCampaignScenarioIcons</c> (game_campaign.cpp:281-419).</summary>
    public static void DrawCampaignScenarioIcons(IcnAssets assets, Sprite display, ButtonGroup buttonGroup, CampaignData campaignData, Point top, int chosenScenarioId)
    {
        CampaignSaveData saveData = CampaignSaveData.Get();
        IReadOnlyList<ScenarioInfoId> clearedMaps = saveData.GetFinishedMaps();

        List<ScenarioInfoId> availableMaps;
        if (chosenScenarioId >= 0)
        {
            availableMaps = [new ScenarioInfoId(saveData.GetCampaignID(), chosenScenarioId)];
        }
        else
        {
            availableMaps = saveData.IsStarting() ? campaignData.GetStartingScenarios() : CampaignData.GetScenariosAfter(saveData.GetLastCompletedScenarioInfoId());
        }

        bool isBetrayalScenarioNext = false;
        foreach (ScenarioInfoId scenarioInfo in availableMaps)
        {
            if (GameCampaign.IsBetrayalScenario(scenarioInfo))
            {
                isBetrayalScenarioNext = true;
                break;
            }
        }

        bool isBetrayalScenarioCompleted = false;
        if (!isBetrayalScenarioNext)
        {
            foreach (ScenarioInfoId scenarioInfo in clearedMaps)
            {
                if (GameCampaign.IsBetrayalScenario(scenarioInfo))
                {
                    isBetrayalScenarioCompleted = true;
                    break;
                }
            }
        }

        string campaignTrack;
        bool archibaldLowerBetrayalBranch = false;

        switch (campaignData.GetCampaignID())
        {
            case CampaignID.ROLAND_CAMPAIGN:
                if (isBetrayalScenarioNext)
                {
                    campaignTrack = IcnFiles.CTrack04;
                }
                else if (isBetrayalScenarioCompleted)
                {
                    campaignTrack = IcnFiles.CTrack02;
                }
                else
                {
                    campaignTrack = IcnFiles.CTrack00;
                }

                break;
            case CampaignID.ARCHIBALD_CAMPAIGN:
                if (isBetrayalScenarioNext)
                {
                    // Archibald campaign is unique in terms of scenario branching so this is the
                    // only way to make it work.
                    System.Diagnostics.Debug.Assert(clearedMaps.Count > 0);
                    if (clearedMaps[^1].ScenarioId == 2)
                    {
                        campaignTrack = IcnFiles.CTrack05;
                    }
                    else
                    {
                        System.Diagnostics.Debug.Assert(clearedMaps[^1].ScenarioId == 3);
                        campaignTrack = IcnFiles.CTrack06;
                        archibaldLowerBetrayalBranch = true;
                    }
                }
                else if (isBetrayalScenarioCompleted)
                {
                    campaignTrack = IcnFiles.CTrack01;
                }
                else
                {
                    campaignTrack = IcnFiles.CTrack03;
                }

                break;
            case CampaignID.PRICE_OF_LOYALTY_CAMPAIGN:
                campaignTrack = IcnFiles.XTrack1;
                break;
            case CampaignID.DESCENDANTS_CAMPAIGN:
                campaignTrack = IcnFiles.XTrack2;
                break;
            case CampaignID.WIZARDS_ISLE_CAMPAIGN:
                campaignTrack = IcnFiles.XTrack3;
                break;
            case CampaignID.VOYAGE_HOME_CAMPAIGN:
                campaignTrack = IcnFiles.XTrack4;
                break;
            default:
                return;
        }

        Sprite track = assets.GetImage(campaignTrack, 0);
        Point trackOffset = new(top.X + track.OffsetX, top.Y + track.OffsetY);
        ImageOps.Blit(track, display, trackOffset.X, trackOffset.Y);

        if (isBetrayalScenarioCompleted)
        {
            System.Diagnostics.Debug.Assert(
                campaignData.GetCampaignID() == CampaignID.ROLAND_CAMPAIGN || campaignData.GetCampaignID() == CampaignID.ARCHIBALD_CAMPAIGN);

            bool isRolandCurrentCampaign = campaignData.GetCampaignID() == CampaignID.ROLAND_CAMPAIGN;

            CampaignData beforeCampaignData = CampaignData.GetCampaignData(isRolandCurrentCampaign ? CampaignID.ARCHIBALD_CAMPAIGN : CampaignID.ROLAND_CAMPAIGN);
            CampaignData currentCampaignData = CampaignData.GetCampaignData(isRolandCurrentCampaign ? CampaignID.ROLAND_CAMPAIGN : CampaignID.ARCHIBALD_CAMPAIGN);

            int scenarioCounter = 0;

            foreach (ScenarioData scenarioData in beforeCampaignData.GetAllScenarios())
            {
                if (scenarioData.GetScenarioID() <= GameCampaign.BetrayalScenarioId || GameCampaign.IsBetrayalScenario(scenarioData.GetScenarioInfoId()))
                {
                    ScenarioInfoId scenarioInfo = new(scenarioData.GetCampaignId(), scenarioData.GetScenarioID());
                    AddScenarioButton(assets, display, buttonGroup, scenarioCounter, scenarioInfo, availableMaps, clearedMaps, trackOffset, archibaldLowerBetrayalBranch);
                    ++scenarioCounter;
                }
            }

            foreach (ScenarioData scenarioData in currentCampaignData.GetAllScenarios())
            {
                if (scenarioData.GetScenarioID() > GameCampaign.BetrayalScenarioId)
                {
                    ScenarioInfoId scenarioInfo = new(scenarioData.GetCampaignId(), scenarioData.GetScenarioID());
                    AddScenarioButton(assets, display, buttonGroup, scenarioCounter, scenarioInfo, availableMaps, clearedMaps, trackOffset, archibaldLowerBetrayalBranch);
                    ++scenarioCounter;
                }
            }
        }
        else
        {
            List<ScenarioData> scenarios = campaignData.GetAllScenarios();
            for (int i = 0; i < scenarios.Count; ++i)
            {
                ScenarioInfoId scenarioInfo = new(scenarios[i].GetCampaignId(), scenarios[i].GetScenarioID());
                AddScenarioButton(assets, display, buttonGroup, i, scenarioInfo, availableMaps, clearedMaps, trackOffset, archibaldLowerBetrayalBranch);
            }
        }
    }

    /// <summary><c>addScenarioButton</c> (game_campaign.cpp:205-279).</summary>
    public static void AddScenarioButton(
        IcnAssets assets,
        Sprite display,
        ButtonGroup buttonGroup,
        int buttonId,
        ScenarioInfoId scenarioInfo,
        IReadOnlyList<ScenarioInfoId> availableMaps,
        IReadOnlyList<ScenarioInfoId> clearedMaps,
        Point trackOffset,
        bool archibaldLowerBetrayalBranch)
    {
        const int deltaY = 42;
        const int deltaX = 37;

        List<Point> iconOffsets = GameCampaign.GetCampaignIconOffsets(scenarioInfo.CampaignId, archibaldLowerBetrayalBranch);

        System.Diagnostics.Debug.Assert(scenarioInfo.ScenarioId >= 0 && scenarioInfo.ScenarioId < iconOffsets.Count);
        if (scenarioInfo.ScenarioId < 0 || scenarioInfo.ScenarioId >= iconOffsets.Count)
        {
            return;
        }

        Point offset = iconOffsets[scenarioInfo.ScenarioId];
        offset = new Point(offset.X * deltaX, offset.Y * deltaY);

        // Price of loyalty's track doesn't respect the standard offset between icons.
        if (scenarioInfo.CampaignId == CampaignID.PRICE_OF_LOYALTY_CAMPAIGN && scenarioInfo.ScenarioId >= 5)
        {
            switch (scenarioInfo.ScenarioId)
            {
                case 5:
                    offset = offset with { X = offset.X - 2 };
                    break;
                case 6:
                    offset = offset with { X = offset.X - 1 };
                    break;
                case 7:
                    offset = offset with { X = offset.X - 4 };
                    break;
                default:
                    break;
            }
        }

        offset = offset with { X = offset.X - 2, Y = offset.Y - 2 };

        GameCampaign.GetScenarioIconId(scenarioInfo, out string iconsId, out int iconStatusOffset, out int selectedIconIdx);

        // Available scenario (one of which should be selected).
        if (Contains(availableMaps, scenarioInfo))
        {
            Sprite availableIcon = assets.GetImage(iconsId, iconStatusOffset + GameCampaign.SCENARIO_ICON_AVAILABLE);
            Sprite selectedIcon = assets.GetImage(iconsId, selectedIconIdx);
            buttonGroup.CreateButton(trackOffset.X + offset.X, trackOffset.Y + offset.Y, availableIcon, selectedIcon, buttonId);
        }

        // Cleared scenario.
        else if (Contains(clearedMaps, scenarioInfo))
        {
            if (GameCampaign.IsBetrayalScenario(scenarioInfo))
            {
                System.Diagnostics.Debug.Assert(GameCampaign.BetrayalScenarioId < iconOffsets.Count);
                offset = iconOffsets[GameCampaign.BetrayalScenarioId];
                offset = new Point(offset.X * deltaX, offset.Y * deltaY);
                offset = offset with { X = offset.X - 2, Y = offset.Y - 2 };
            }

            GameCampaign.DrawCampaignScenarioIcon(assets, display, iconsId, iconStatusOffset + GameCampaign.SCENARIO_ICON_CLEARED, trackOffset, offset.X, offset.Y);
        }
        else if (!GameCampaign.IsBetrayalScenario(scenarioInfo))
        {
            GameCampaign.DrawCampaignScenarioIcon(assets, display, iconsId, iconStatusOffset + GameCampaign.SCENARIO_ICON_UNAVAILABLE, trackOffset, offset.X, offset.Y);
        }
    }

    private static bool Contains(IReadOnlyList<ScenarioInfoId> list, ScenarioInfoId item)
    {
        for (int i = 0; i < list.Count; ++i)
        {
            if (list[i] == item)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// First frame of <c>setCampaignDifficulty</c> (game_campaign.cpp:913-1060): draws the dialog
    /// for <paramref name="currentDifficulty"/> and returns it. The interactive loop (1062-1122)
    /// is left for the input milestone.
    /// </summary>
    public static int DrawCampaignDifficulty(IcnAssets assets, Sprite display, int currentDifficulty)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);

        GameText text = Settings.Get().Text;

        // Adapt dialog width to translation.
        DialogText decreasedDifficultyName = new(assets, GameCampaign.GetCampaignDifficultyText(CampaignDifficulty.Decreased), FontType.NormalWhite);
        DialogText defaultDifficultyName = new(assets, GameCampaign.GetCampaignDifficultyText(CampaignDifficulty.Default), FontType.NormalWhite);
        DialogText increasedDifficultyName = new(assets, GameCampaign.GetCampaignDifficultyText(CampaignDifficulty.Increased), FontType.NormalWhite);

        int widestWordWidth = Math.Max(decreasedDifficultyName.Width(), Math.Max(defaultDifficultyName.Width(), increasedDifficultyName.Width()));
        const int iconSize = 65;
        const int iconLateralMarginWidth = 10;
        const int iconAndBordersWidth = iconSize + (iconLateralMarginWidth * 2);

        int compensationForWideWord = 0;
        if (widestWordWidth > iconAndBordersWidth)
        {
            compensationForWideWord = widestWordWidth - iconAndBordersWidth;
        }

        int dialogWidth = 300 + (compensationForWideWord * 3);

        // Adapt dialog height to translation.
        string decreasedDifficultyDescription = text.GetText(
            "Choose this difficulty to experience the game's story with decreased challenge. The AI will be weaker than at the default difficulty.");
        string defaultDifficultyDescription = text.GetText(
            "Choose this difficulty to experience the campaign as close to the original design as possible with the fheroes2 AI.");
        string increasedDifficultyDescription = text.GetText(
            "Choose this difficulty if you want more of a challenge. The AI will be stronger than at the default difficulty.");

        DialogText descriptionDecreased = new(assets, decreasedDifficultyDescription, FontType.NormalWhite);
        DialogText descriptionDefault = new(assets, defaultDifficultyDescription, FontType.NormalWhite);
        DialogText descriptionIncreased = new(assets, increasedDifficultyDescription, FontType.NormalWhite);

        descriptionDecreased.SetUniformVerticalAlignment(false);
        descriptionDefault.SetUniformVerticalAlignment(false);
        descriptionIncreased.SetUniformVerticalAlignment(false);

        const int descriptionOffsetX = 8;
        int descriptionAreaWidth = dialogWidth - (descriptionOffsetX * 2);
        int tallestDescriptionHeight = Math.Max(
            descriptionDecreased.Height(descriptionAreaWidth),
            Math.Max(descriptionDefault.Height(descriptionAreaWidth), descriptionIncreased.Height(descriptionAreaWidth)));

        const int descriptionOffsetY = 140;
        const int areaAboveAndBelowDescription = descriptionOffsetY + 40;

        StandardWindow frameborder = new(assets, dialogWidth, tallestDescriptionHeight + areaAboveAndBelowDescription, true, display);
        Rect windowRoi = frameborder.ActiveArea;

        bool isEvilInterface = Settings.Get().IsEvilInterfaceEnabled();
        string buttonIcnId = isEvilInterface ? IcnFiles.ButtonSmallOkayEvil : IcnFiles.ButtonSmallOkayGood;
        Button buttonOk = new(assets);
        frameborder.RenderButton(buttonOk, buttonIcnId, 0, 1, new Point(0, 5), StandardWindow.Padding.BottomCenter);

        DialogText caption = new(assets, text.GetText("Campaign Difficulty"), FontType.NormalYellow);
        caption.Draw(windowRoi.X + ((windowRoi.Width - caption.Width()) / 2), windowRoi.Y + 10, display);

        int pawnIconOffsetX = windowRoi.X + ((windowRoi.Width - iconSize) / 2) - (windowRoi.Width / 3);
        int horseIconOffsetX = windowRoi.X + ((windowRoi.Width - iconSize) / 2);
        int rookIconOffsetX = windowRoi.X + ((windowRoi.Width - iconSize) / 2) + (windowRoi.Width / 3);

        Point[] difficultyIconOffsets =
        [
            new Point(pawnIconOffsetX, windowRoi.Y + 40),
            new Point(horseIconOffsetX, windowRoi.Y + 40),
            new Point(rookIconOffsetX, windowRoi.Y + 40),
        ];

        int icnIndex = isEvilInterface ? 1 : 0;

        string[] difficultyIconIcnIds = [IcnFiles.DifficultyIconEasy, IcnFiles.DifficultyIconNormal, IcnFiles.DifficultyIconHard];
        for (int i = 0; i < 3; ++i)
        {
            Sprite icon = assets.GetImage(difficultyIconIcnIds[i], icnIndex);
            ImageOps.Copy(icon, 0, 0, display, difficultyIconOffsets[i].X, difficultyIconOffsets[i].Y, iconSize, iconSize);
            ImageOps.AddGradientShadow(icon, display, new Point(difficultyIconOffsets[i].X, difficultyIconOffsets[i].Y), new Point(-5, 5));
        }

        Sprite selectionImage = assets.GetImage(IcnFiles.NgExtra, 62);

        Rect[] difficultyArea =
        [
            new Rect(difficultyIconOffsets[0].X - 3, difficultyIconOffsets[0].Y - 3, selectionImage.Width, selectionImage.Height),
            new Rect(difficultyIconOffsets[1].X - 3, difficultyIconOffsets[1].Y - 3, selectionImage.Width, selectionImage.Height),
            new Rect(difficultyIconOffsets[2].X - 3, difficultyIconOffsets[2].Y - 3, selectionImage.Width, selectionImage.Height),
        ];

        Point textOffset = new(windowRoi.X + descriptionOffsetX, windowRoi.Y + descriptionOffsetY);
        ImageRestorer restorer = new(display, textOffset.X, textOffset.Y, descriptionAreaWidth, tallestDescriptionHeight);

        Point selectionPosition;
        switch (currentDifficulty)
        {
            case CampaignDifficulty.Decreased:
                descriptionDecreased.Draw(textOffset.X, textOffset.Y, descriptionAreaWidth, display);
                selectionPosition = new Point(difficultyArea[0].X, difficultyArea[0].Y);
                break;
            case CampaignDifficulty.Default:
                descriptionDefault.Draw(textOffset.X, textOffset.Y, descriptionAreaWidth, display);
                selectionPosition = new Point(difficultyArea[1].X, difficultyArea[1].Y);
                break;
            case CampaignDifficulty.Increased:
                descriptionIncreased.Draw(textOffset.X, textOffset.Y, descriptionAreaWidth, display);
                selectionPosition = new Point(difficultyArea[2].X, difficultyArea[2].Y);
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                selectionPosition = new Point(difficultyArea[1].X, difficultyArea[1].Y);
                break;
        }

        ImageOps.Blit(selectionImage, display, selectionPosition.X, selectionPosition.Y);

        decreasedDifficultyName.Draw(
            difficultyArea[0].X + ((difficultyArea[0].Width - decreasedDifficultyName.Width()) / 2),
            difficultyArea[0].Y + difficultyArea[0].Height + 5,
            display);
        defaultDifficultyName.Draw(
            difficultyArea[1].X + ((difficultyArea[1].Width - defaultDifficultyName.Width()) / 2),
            difficultyArea[1].Y + difficultyArea[1].Height + 5,
            display);
        increasedDifficultyName.Draw(
            difficultyArea[2].X + ((difficultyArea[2].Width - increasedDifficultyName.Width()) / 2),
            difficultyArea[2].Y + difficultyArea[2].Height + 5,
            display);

        // NOTE: the reference ImageRestorer restores the description area when setCampaignDifficulty
        // returns, i.e. after the interactive loop; this first-frame port leaves it visible.
        _ = restorer;
        return currentDifficulty;
    }

    /// <summary><c>playCampaignMusic</c> (game_campaign.cpp:899-925).</summary>
    private static void PlayCampaignMusic(int campaignId)
    {
        switch (campaignId)
        {
            case CampaignID.ROLAND_CAMPAIGN:
            case CampaignID.PRICE_OF_LOYALTY_CAMPAIGN:
            case CampaignID.DESCENDANTS_CAMPAIGN:
            case CampaignID.WIZARDS_ISLE_CAMPAIGN:
            case CampaignID.VOYAGE_HOME_CAMPAIGN:
                AudioManager.PlayMusicAsync(Mus.ROLAND_CAMPAIGN_SCREEN, Music.PlaybackMode.RewindAndPlayInfinite);
                break;
            case CampaignID.ARCHIBALD_CAMPAIGN:
                AudioManager.PlayMusicAsync(Mus.ARCHIBALD_CAMPAIGN_SCREEN, Music.PlaybackMode.RewindAndPlayInfinite);
                break;
            default:
                // Implementing a new campaign? Add a new case!
                System.Diagnostics.Debug.Assert(false);
                break;
        }
    }
}
