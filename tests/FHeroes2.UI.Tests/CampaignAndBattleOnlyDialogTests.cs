using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Battle;
using FHeroes2.Game.Campaign;
using FHeroes2.Game.Maps;
using FHeroes2.UI.Dialogs;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M3.3 acceptance tests for the campaign scenario selection dialog and the Battle-Only setup
/// dialog: the generated campaign button resources (game_assets.cpp) and the first frame of
/// <c>Game::SelectCampaignScenario</c> / <c>setCampaignDifficulty</c> / <c>Battle::Only::setup</c>.
/// The archive-dependent tests return silently when the game data is not present.
/// </summary>
[Collection("GlobalUiState")]
public sealed class CampaignAndBattleOnlyDialogTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    [Fact]
    public void GeneratedCampaignResources_AreBuiltFromTheArchiveAssets()
    {
        using AssetBundle? bundle = OpenArchive();
        if (bundle is null)
        {
            return;
        }

        IcnAssets assets = new(bundle);

        // game_assets.cpp:1772-1866: five pairs of campaign buttons.
        Assert.Equal(10, assets.GetImageCount(IcnFiles.GoodCampaignButtons));
        Assert.Equal(10, assets.GetImageCount(IcnFiles.EvilCampaignButtons));
        Assert.Equal(10, assets.GetImageCount(IcnFiles.PolCampaignButtons));
        for (int i = 0; i < 10; ++i)
        {
            Assert.True(assets.GetImage(IcnFiles.GoodCampaignButtons, i).Width > 0);
            Assert.True(assets.GetImage(IcnFiles.EvilCampaignButtons, i).Height > 0);
            Assert.True(assets.GetImage(IcnFiles.PolCampaignButtons, i).Width > 0);
        }

        // game_assets.cpp:4619-4635: STONEBAK_EVIL and STONEBAK_SMALL_POL.
        Sprite stoneEvil = assets.GetImage(IcnFiles.StoneBakEvil, 0);
        Assert.Equal(assets.GetImage(IcnFiles.StoneBak, 0).Width, stoneEvil.Width);
        Sprite stoneSmallPol = assets.GetImage(IcnFiles.StoneBakSmallPol, 0);
        Assert.Equal(244, stoneSmallPol.Width);
        Assert.Equal(28, stoneSmallPol.Height);

        // game_assets.cpp:3310-3326: CELLWIN_EVIL holds the first 19 frames.
        Assert.Equal(19, assets.GetImageCount(IcnFiles.CellWinEvil));

        // game_assets.cpp:1886-1909: RESET / START buttons.
        Assert.Equal(2, assets.GetImageCount(IcnFiles.ButtonResetGood));
        Assert.Equal(2, assets.GetImageCount(IcnFiles.ButtonStartGood));
        Assert.Equal(2, assets.GetImageCount(IcnFiles.ButtonResetEvil));
        Assert.Equal(2, assets.GetImageCount(IcnFiles.ButtonStartEvil));
        Assert.True(assets.GetImage(IcnFiles.ButtonResetGood, 0).Width > 0);
        Assert.True(assets.GetImage(IcnFiles.ButtonStartEvil, 0).Width > 0);

        // game_assets.cpp:1181-1231: BUTTON_SMALL_EXIT_GOOD/EVIL.
        Assert.Equal(2, assets.GetImageCount(IcnFiles.ButtonSmallExitGood));
        Assert.Equal(2, assets.GetImageCount(IcnFiles.ButtonSmallExitEvil));
        Assert.True(assets.GetImage(IcnFiles.ButtonSmallExitGood, 0).Width > 0);
        Assert.True(assets.GetImage(IcnFiles.ButtonSmallExitEvil, 1).Width > 0);

        // game_assets.cpp:5198-5205: SWAPWIN frame 0 has no transform layer.
        Assert.True(assets.GetImage(IcnFiles.SwapWin, 0).IsSingleLayer);

        // game_assets.cpp:5950-5970: the GROUND32 tile lookup.
        Sprite tile = assets.GetTileImage("GROUND32.TIL", 0);
        Assert.Equal(32, tile.Width);
        Assert.Equal(32, tile.Height);
    }

    [Fact]
    public void CampaignScenarioDialog_DrawsTheFirstFrameForEveryCampaign()
    {
        using AssetBundle? bundle = OpenArchive();
        if (bundle is null)
        {
            return;
        }

        IcnAssets assets = new(bundle);
        Sprite display = NewCanvas();
        Settings settings = Settings.Get();
        InterfaceType previousInterface = settings.GetInterfaceType();
        CampaignSaveData save = CampaignSaveData.Get();
        save.Reset();
        try
        {
            for (int campaignId = CampaignID.ROLAND_CAMPAIGN; campaignId <= CampaignID.VOYAGE_HOME_CAMPAIGN; ++campaignId)
            {
                save.Reset();
                ScenarioInfoId scenarioInfo = new(campaignId, 0);
                save.SetCurrentScenarioInfo(scenarioInfo);

                CampaignScenarioDialogLayout layout = CampaignScenarioDialog.DrawDialog(assets, display, GameMode.MainMenu, allowToRestart: false);

                CampaignData data = CampaignData.GetCampaignData(campaignId);
                Assert.Equal(data.GetStartingScenarios(), layout.SelectableScenarios);
                Assert.Equal(layout.SelectableScenarios.Count, layout.SelectableScenarioButtons.ButtonsCount);
                Assert.NotEmpty(layout.SelectableScenarios);
                Assert.False(layout.AllowToRestart);
                Assert.True(layout.ButtonOk.IsVisible);
                Assert.True(layout.ButtonRestart.IsHidden);
                Assert.True(layout.ButtonCancel.IsVisible);
                Assert.True(layout.ButtonDifficulty.IsVisible);

                List<ScenarioBonusData> bonuses = data.GetAllScenarios()[0].Bonuses;
                Assert.Equal(bonuses.Count, layout.ButtonChoices.ButtonsCount);
                Assert.Equal(bonuses.Count, layout.ChoiceAreas.Count);

                // A new campaign scenario selects the first bonus automatically (game_campaign.cpp:1538-1545).
                if (bonuses.Count > 0)
                {
                    Assert.Equal(0, layout.ScenarioBonusId);
                    Assert.True(layout.ButtonChoices.Button(0).IsPressed);
                }

                // The interface is restored after the dialog drawing (GameInterfaceTypeRestorer).
                Assert.Equal(previousInterface, settings.GetInterfaceType());
            }
        }
        finally
        {
            save.Reset();
            settings.SetInterfaceType(previousInterface);
        }
    }

    [Fact]
    public void CampaignScenarioDialog_AllowsSelectingAnotherScenarioAndRestarting()
    {
        using AssetBundle? bundle = OpenArchive();
        if (bundle is null)
        {
            return;
        }

        IcnAssets assets = new(bundle);
        Sprite display = NewCanvas();
        Settings settings = Settings.Get();
        InterfaceType previousInterface = settings.GetInterfaceType();
        CampaignSaveData save = CampaignSaveData.Get();
        save.Reset();
        try
        {
            // Roland scenario 0 is finished with days passed: the next selectable scenarios are 1.
            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0), 1);
            save.AddCurrentMapToFinished();
            save.AddDaysPassed(42);
            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 1));

            CampaignScenarioDialogLayout layout = CampaignScenarioDialog.DrawDialog(assets, display, GameMode.MainMenu, allowToRestart: false);
            List<ScenarioInfoId> expectedNext = CampaignData.GetScenariosAfter(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 0));
            Assert.Equal(expectedNext, layout.SelectableScenarios);
            Assert.Equal(new Rect(layout.Top.X + 413, layout.Top.Y + 27, 201, 25), layout.AreaDaysSpent);
            Assert.Equal(new Rect(layout.Top.X + 198, layout.Top.Y + 84, 200, 25), layout.ScenarioTitleArea);

            // Selecting another selectable scenario changes the saved current scenario.
            if (layout.SelectableScenarios.Count > 1)
            {
                ScenarioInfoId selected = layout.SelectableScenarios[1];
                save.SetCurrentScenarioInfo(selected);
                CampaignScenarioDialogLayout selectedLayout = CampaignScenarioDialog.DrawDialog(assets, display, GameMode.MainMenu, allowToRestart: false);
                Assert.True(selectedLayout.SelectableScenarioButtons.Button(1).IsPressed);
                Assert.False(selectedLayout.SelectableScenarioButtons.Button(0).IsPressed);
            }

            // Restart mode: the OK button is hidden and the RESTART button is shown.
            save.SetCurrentScenarioInfo(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 1), 1);
            CampaignScenarioDialogLayout restartLayout = CampaignScenarioDialog.DrawDialog(assets, display, GameMode.MainMenu, allowToRestart: true);
            Assert.True(restartLayout.AllowToRestart);
            Assert.True(restartLayout.ButtonOk.IsHidden);
            Assert.True(restartLayout.ButtonRestart.IsVisible);
            Assert.Equal(1, restartLayout.ScenarioBonusId);
            Assert.Equal(new ScenarioInfoId(CampaignID.ROLAND_CAMPAIGN, 1), restartLayout.SelectableScenarios[0]);
            Assert.Single(restartLayout.SelectableScenarios);
            Assert.True(restartLayout.ButtonChoices.Button(1).IsPressed);
            Assert.False(restartLayout.ButtonChoices.Button(0).IsPressed);
        }
        finally
        {
            save.Reset();
            settings.SetInterfaceType(previousInterface);
        }
    }

    [Fact]
    public void CampaignDifficultyDialog_DrawsAllThreeDifficultyFrames()
    {
        using AssetBundle? bundle = OpenArchive();
        if (bundle is null)
        {
            return;
        }

        IcnAssets assets = new(bundle);
        Sprite display = NewCanvas();
        Settings settings = Settings.Get();
        InterfaceType previousInterface = settings.GetInterfaceType();
        settings.SetInterfaceType(InterfaceType.Good);
        try
        {
            foreach (int difficulty in new[] { CampaignDifficulty.Decreased, CampaignDifficulty.Default, CampaignDifficulty.Increased })
            {
                ImageOps.FillSprite(display, 0);
                int result = CampaignScenarioDialog.DrawCampaignDifficulty(assets, display, difficulty);
                Assert.Equal(difficulty, result);

                // The window interior is drawn: at least one non-zero pixel exists.
                bool hasContent = false;
                foreach (byte pixel in display.Image.Pixels)
                {
                    if (pixel != 0)
                    {
                        hasContent = true;
                        break;
                    }
                }

                Assert.True(hasContent);
            }
        }
        finally
        {
            settings.SetInterfaceType(previousInterface);
        }
    }

    [Fact]
    public void BattleOnlyDialog_DrawsTheSetupFirstFrame()
    {
        using AssetBundle? bundle = OpenArchive();
        if (bundle is null)
        {
            return;
        }

        IcnAssets assets = new(bundle);
        Sprite display = NewCanvas();
        Settings settings = Settings.Get();
        InterfaceType previousInterface = settings.GetInterfaceType();
        settings.SetInterfaceType(InterfaceType.Good);
        World world = World.Get();
        world.VecHeroes.Init();
        try
        {
            Only only = new();
            BattleOnlyDialogLayout layout = BattleOnlyDialog.Setup(assets, display, only, allowBackup: false);

            // battle_only.cpp:303-312: the first frame always starts with Lord Kilburn on side 0.
            Assert.NotNull(only.ArmyInfo[0].Hero);
            Assert.Equal(FHeroes2.Game.Heroes.LORDKILBURN, only.ArmyInfo[0].Hero!.GetID());
            Assert.True(only.ArmyInfo[0].IsHeroPresent);
            Assert.Null(only.ArmyInfo[1].Hero);
            Assert.Equal(Ground.UNKNOWN, only.Terrain);

            // Portrait areas (battle_only.cpp:301-306).
            Rect expectedPortrait0 = new(layout.WindowOffset.X + Only.HeroPortraitInternalArea[0].X, layout.WindowOffset.Y + Only.HeroPortraitInternalArea[0].Y, 101, 93);
            Rect expectedPortrait1 = new(layout.WindowOffset.X + Only.HeroPortraitInternalArea[1].X, layout.WindowOffset.Y + Only.HeroPortraitInternalArea[1].Y, 101, 93);
            Assert.Equal(expectedPortrait0, only.ArmyInfo[0].PortraitRoi);
            Assert.Equal(expectedPortrait1, only.ArmyInfo[1].PortraitRoi);

            // The terrain area is at (306, 272) relative to the active area (battle_only.cpp:472-473).
            Assert.Equal(new Rect(layout.WindowOffset.X + 306, layout.WindowOffset.Y + 272, 32, 32), layout.TerrainArea);

            // The three buttons are enabled and visible; START is enabled because both default
            // armies (100 peasants) are valid.
            Assert.True(layout.ButtonStart.IsEnabled);
            Assert.True(layout.ButtonExit.IsVisible);
            Assert.True(layout.ButtonReset.IsVisible);
            Assert.Equal(layout.ButtonStart.Area.Width, assets.GetImage(IcnFiles.ButtonStartGood, 0).Width);

            // Rendered frame has content (window borders, SWAPWIN background, buttons).
            bool hasContent = false;
            foreach (byte pixel in display.Image.Pixels)
            {
                if (pixel != 0)
                {
                    hasContent = true;
                    break;
                }
            }

            Assert.True(hasContent);

            // updateStartButton: disabling when one army becomes invalid.
            Army empty = new();
            Assert.True(BattleOnlyDialog.UpdateStartButton(layout.ButtonStart, only.ArmyInfo[0].Monster, empty, display));
            Assert.True(layout.ButtonStart.IsDisabled);
            Assert.True(BattleOnlyDialog.UpdateStartButton(layout.ButtonStart, only.ArmyInfo[0].Monster, only.ArmyInfo[1].Monster, display));
            Assert.True(layout.ButtonStart.IsEnabled);
        }
        finally
        {
            settings.SetInterfaceType(previousInterface);
            world.VecHeroes.Clear();
        }
    }

    private static Sprite NewCanvas()
    {
        PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
        Sprite display = new(canvas);
        display.DisableTransformLayer();
        return display;
    }

    private static AssetBundle? OpenArchive()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                AssetBundle? bundle = AssetBundle.OpenFromArchive(candidate);
                if (bundle is not null)
                {
                    byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
                    if (kbPal.Length == 768)
                    {
                        ImageOps.SetRgbGamePalette(kbPal);
                    }

                    return bundle;
                }
            }

            directory = directory.Parent;
        }

        return null;
    }
}
