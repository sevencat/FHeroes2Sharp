using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Battle;
using FHeroes2.Game.Maps;
using FHeroes2.UI.Buttons;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The widgets and areas produced by the first frame of <c>Battle::Only::setup</c>
/// (fheroes2 <c>src/fheroes2/battle/battle_only.cpp:284-672</c>).
/// </summary>
public sealed class BattleOnlyDialogLayout
{
    public Point WindowOffset { get; init; }

    public StandardWindow Window { get; init; } = null!;

    public Button ButtonReset { get; init; } = null!;

    public Button ButtonStart { get; init; } = null!;

    public Button ButtonExit { get; init; } = null!;

    public Rect TerrainArea { get; init; }

    public Rect DefendingHeroTypeRoi { get; init; }

    public Rect[] PortraitRois { get; init; } = [];

    public int Terrain { get; init; }

    public int HeroTypeAreaWidth { get; init; }

    public Only Only { get; init; } = null!;
}

/// <summary>
/// The drawing part of the Battle-Only setup dialog, a port of the helpers in
/// <c>src/fheroes2/battle/battle_only.cpp</c>: <c>prepareBackround</c> (95-124),
/// <c>getMaxDefendingHeroAreaWidth</c> (126-134), <c>renderDefendingHeroTypeUI</c> (136-157),
/// <c>renderTerrain</c> (159-184), <c>Battle::Only::redrawOpponents</c> (687-732) and the first
/// frame of <c>Battle::Only::setup</c> (284-477).
/// </summary>
/// <remarks>
/// The interactive <c>LocalEvent</c> loop (battle_only.cpp:482-672) and the hero widgets
/// (<c>MoraleIndicator</c>, <c>PrimarySkillsBar</c>, <c>ArmyBar</c>, ... which belong to M5/M8)
/// are not ported here; the layout object carries the buttons and areas the loop will use.
/// </remarks>
public static class BattleOnlyDialog
{
    /// <summary><c>Display::DEFAULT_WIDTH</c> / <c>DEFAULT_HEIGHT</c> (screen.h).</summary>
    public const int DefaultWidth = 640;
    public const int DefaultHeight = 480;

    /// <summary>Terrain tile file name, <c>TIL::GROUND32</c> (game_assets.cpp:63).</summary>
    public const string Ground32Til = "GROUND32.TIL";

    /// <summary><c>Battle::Only::setup( allowBackup, resetBattleSetup )</c> first frame (battle_only.cpp:284-477).</summary>
    public static BattleOnlyDialogLayout Setup(IcnAssets assets, Sprite display, Only only, bool allowBackup)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(only);

        StandardWindow frameborder = new(assets, DefaultWidth, DefaultHeight, true, display);
        Point windowOffset = new(frameborder.ActiveArea.X, frameborder.ActiveArea.Y);

        DialogText dialogTitle = new(assets, Settings.Get().Text.GetText("Battle Only"), FontType.NormalYellow);
        dialogTitle.DrawInRoi(
            windowOffset.X + ((frameborder.ActiveArea.Width - dialogTitle.Width()) / 2),
            windowOffset.Y + 7,
            display,
            frameborder.ActiveArea);

        for (int i = 0; i < only.ArmyInfo.Length; ++i)
        {
            Rect internalArea = Only.HeroPortraitInternalArea[i];
            only.ArmyInfo[i].PortraitRoi = new Rect(
                windowOffset.X + internalArea.X,
                windowOffset.Y + internalArea.Y,
                internalArea.Width,
                internalArea.Height);
        }

        only.ArmyInfo[0].Player.SetControl(only.ArmyInfo[0].ControlType);
        only.ArmyInfo[1].Player.SetControl(only.ArmyInfo[1].ControlType);

        World world = World.Get();

        foreach (BattleOnlyArmyInfo info in only.ArmyInfo)
        {
            info.Hero = null;
            info.Monster.Reset();
            info.Monster.GetTroop(0).Set(Only.DefaultMonster);

            if (!only.BackupCompleted || !allowBackup)
            {
                continue;
            }

            if (info.IsHeroPresent)
            {
                info.Hero = info.HeroBackup is null ? null : world.GetHeroes(info.HeroBackup.GetID());
                // battle_only.cpp:327: info.hero->GetSecondarySkills().FillMax( Skill::Secondary() );
                // The secondary skill collection is not ported yet (M5).

                if (info.Hero is not null && info.HeroBackup is not null)
                {
                    Only.CopyHero(info.HeroBackup, info.Hero);
                }
            }
            else
            {
                info.Monster.Assign(info.MonsterBackup);
            }
        }

        if (!only.BackupCompleted || !allowBackup)
        {
            only.ArmyInfo[0].Hero = world.GetHeroes(Heroes.LORDKILBURN);
            only.ArmyInfo[0].IsHeroPresent = true;

            only.SetTerrain(Ground.UNKNOWN);
        }
        else
        {
            only.SetTerrain(only.BackupTerrainType);
        }

        bool isEvilInterface = Settings.Get().IsEvilInterfaceEnabled();
        PrepareBackground(assets, display, windowOffset, isEvilInterface);

        ImageRestorer primaryTextRoiRestorer = new(
            display,
            windowOffset.X + Only.PrimarySkillTextRoi.X,
            windowOffset.Y + Only.PrimarySkillTextRoi.Y,
            Only.PrimarySkillTextRoi.Width,
            Only.PrimarySkillTextRoi.Height);
        ImageRestorer titleRoiRestorer = new(
            display,
            windowOffset.X + Only.TitleTextRoi.X,
            windowOffset.Y + Only.TitleTextRoi.Y,
            Only.TitleTextRoi.Width,
            Only.TitleTextRoi.Height);

        RedrawOpponents(assets, display, only, windowOffset);

        // battle_only.cpp:439: redrawOpponentsStats( windowOffset ) calls
        // RedrawPrimarySkillInfo( top, primarySkill[0], primarySkill[1] ); the primary skill bars
        // belong to the hero UI milestone (M5).

        foreach (BattleOnlyArmyInfo info in only.ArmyInfo)
        {
            if (info.Hero is not null)
            {
                // battle_only.cpp:443: info.hero->GetSecondarySkills().FillMax( Skill::Secondary() );
                Only.UpdateHero(info);
            }
            else
            {
                // battle_only.cpp:472-476: ArmyBar( &info.monster, true, false, true ) at
                // ( windowOffset.x + armyOffsetX[armyId], windowOffset.y + 267 ), table 5x1,
                // item spacing ( 2, 0 ) belongs to the battle UI milestone (M8).
                info.Ui.HasArmyWidget = true;
            }

            info.Ui.Redraw(display);
        }

        int heroTypeAreaWidth = GetMaxDefendingHeroAreaWidth(assets);
        Rect defendingHeroTypeRoi = new(
            Only.DefendingHeroTypeCheckboxAreaX + windowOffset.X - heroTypeAreaWidth,
            Only.DefendingHeroTypeCheckboxAreaY + windowOffset.Y,
            heroTypeAreaWidth,
            Only.DefendingHeroTypeCheckboxAreaHeight);

        if (only.ArmyInfo[1].Hero is not null)
        {
            RenderDefendingHeroTypeUI(assets, only.ArmyInfo[1].Player.GetControl(), defendingHeroTypeRoi.Position, isEvilInterface, display);
        }

        string buttonResetIcn = isEvilInterface ? IcnFiles.ButtonResetEvil : IcnFiles.ButtonResetGood;
        string buttonStartIcn = isEvilInterface ? IcnFiles.ButtonStartEvil : IcnFiles.ButtonStartGood;
        string buttonExitIcn = isEvilInterface ? IcnFiles.ButtonSmallExitEvil : IcnFiles.ButtonSmallExitGood;

        const int buttonYOffset = 446;
        Button buttonReset = new(assets, windowOffset.X + 30, windowOffset.Y + buttonYOffset, buttonResetIcn, 0, 1);
        Button buttonStart = new(assets, windowOffset.X + 178, windowOffset.Y + buttonYOffset, buttonStartIcn, 0, 1);
        Button buttonExit = new(assets, windowOffset.X + 366, windowOffset.Y + buttonYOffset, buttonExitIcn, 0, 1);

        ImageOps.AddGradientShadow(assets.GetImage(buttonResetIcn, 0), display, buttonReset.Area.Position, Only.ShadowOffset);
        ImageOps.AddGradientShadow(assets.GetImage(buttonStartIcn, 0), display, buttonStart.Area.Position, Only.ShadowOffset);
        ImageOps.AddGradientShadow(assets.GetImage(buttonExitIcn, 0), display, buttonExit.Area.Position, Only.ShadowOffset);

        buttonStart.Draw(display);
        buttonExit.Draw(display);
        buttonReset.Draw(display);

        Rect terrainArea = new(
            windowOffset.X + 306,
            windowOffset.Y + 272,
            Only.TerrainIconSize.Width,
            Only.TerrainIconSize.Height);
        RenderTerrain(assets, terrainArea.Position, only.Terrain, display);

        // The restorers live for the whole setup() loop in the reference; they are kept alive
        // through the returned layout only as no-op state here (their backup is already taken).
        _ = primaryTextRoiRestorer;
        _ = titleRoiRestorer;

        return new BattleOnlyDialogLayout
        {
            WindowOffset = windowOffset,
            Window = frameborder,
            ButtonReset = buttonReset,
            ButtonStart = buttonStart,
            ButtonExit = buttonExit,
            TerrainArea = terrainArea,
            DefendingHeroTypeRoi = defendingHeroTypeRoi,
            PortraitRois = [only.ArmyInfo[0].PortraitRoi, only.ArmyInfo[1].PortraitRoi],
            Terrain = only.Terrain,
            HeroTypeAreaWidth = heroTypeAreaWidth,
            Only = only,
        };
    }

    /// <summary><c>prepareBackround</c> (battle_only.cpp:95-124).</summary>
    public static void PrepareBackground(IcnAssets assets, Sprite output, Point offset, bool isEvilInterface)
    {
        Sprite heroMeetingImage = assets.GetImage(IcnFiles.SwapWin, 0);

        // Render hero portrait area.
        foreach (Rect area in Only.HeroPortraitArea)
        {
            ImageOps.Blit(heroMeetingImage, area.X, area.Y, output, area.X + offset.X, area.Y + offset.Y, area.Width, area.Height);
        }

        // Render dialog's title.
        Rect titleTextRoi = Only.TitleTextRoi;
        ImageOps.Blit(
            heroMeetingImage,
            titleTextRoi.X,
            titleTextRoi.Y,
            output,
            titleTextRoi.X + offset.X,
            titleTextRoi.Y + offset.Y,
            titleTextRoi.Width,
            titleTextRoi.Height);
        if (isEvilInterface)
        {
            ImageOps.ApplyPalette(
                output,
                titleTextRoi.X + offset.X,
                titleTextRoi.Y + offset.Y,
                output,
                titleTextRoi.X + offset.X,
                titleTextRoi.Y + offset.Y,
                titleTextRoi.Width,
                titleTextRoi.Height,
                PaletteId.GoodToEvilInterface);
        }

        // Shadow generation requires an input image. We know that the image has no transparent
        // pixels, so instead of cropping an image we just create 'fake' black images.
        Sprite tempImage = new(Only.HeroPortraitArea[0].Width, Only.HeroPortraitArea[0].Height);
        ImageOps.FillSprite(tempImage, 0);

        foreach (Rect area in Only.HeroPortraitArea)
        {
            ImageOps.AddGradientShadow(tempImage, output, new Point(area.X + offset.X, area.Y + offset.Y), Only.ShadowOffset);
        }

        tempImage.Resize(titleTextRoi.Width, titleTextRoi.Height);
        ImageOps.FillSprite(tempImage, 0);

        ImageOps.AddGradientShadow(tempImage, output, new Point(titleTextRoi.X + offset.X, titleTextRoi.Y + offset.Y), Only.ShadowOffset);
    }

    /// <summary><c>getMaxDefendingHeroAreaWidth</c> (battle_only.cpp:126-134).</summary>
    public static int GetMaxDefendingHeroAreaWidth(IcnAssets assets)
    {
        Sprite cell = assets.GetImage(IcnFiles.CellWin, 1);
        DialogText human = new(assets, Settings.Get().Text.GetText("Human"), FontType.SmallWhite);
        string fitted = human.FitToOneRow(Only.DefendingHeroTypeNameMaxWidth);
        DialogText text = new(assets, fitted, FontType.SmallWhite);

        return cell.Width + 5 + text.Width();
    }

    /// <summary><c>renderDefendingHeroTypeUI</c> (battle_only.cpp:136-157).</summary>
    public static void RenderDefendingHeroTypeUI(IcnAssets assets, int heroType, Point offset, bool isEvilInterface, Sprite output)
    {
        Sprite cell = assets.GetImage(IcnFiles.CellWin, 1);

        ImageOps.Blit(cell, output, offset.X, offset.Y);
        if ((heroType & PlayerControl.Human) == PlayerControl.Human)
        {
            Sprite mark = assets.GetImage(IcnFiles.CellWin, 2);
            ImageOps.Blit(mark, output, offset.X + mark.OffsetX, offset.Y + mark.OffsetY);
        }

        if (isEvilInterface)
        {
            ImageOps.ApplyPalette(
                output,
                offset.X,
                offset.Y,
                output,
                offset.X,
                offset.Y,
                cell.Width,
                cell.Height,
                PaletteId.GoodToEvilInterface);
        }

        string humanText = Settings.Get().Text.GetText("Human");
        DialogText human = new(assets, humanText, FontType.SmallWhite);
        string fitted = human.FitToOneRow(Only.DefendingHeroTypeNameMaxWidth);
        DialogText text = new(assets, fitted, FontType.SmallWhite);
        text.Draw(offset.X + cell.Width + 5, offset.Y + 5, output);
    }

    /// <summary><c>renderTerrain</c> (battle_only.cpp:159-184).</summary>
    public static void RenderTerrain(IcnAssets assets, Point offset, int terrainType, Sprite output)
    {
        DialogText title = new(assets, Settings.Get().Text.GetText("Terrain"), FontType.SmallWhite);
        title.Draw(offset.X + ((Only.TerrainIconSize.Width + 2 - title.Width()) / 2), offset.Y - 10, output);

        int imageIndex = terrainType == Ground.UNKNOWN
            ? Ground.GetRandomTerrainImageIndex(Ground.SWAMP, false)
            : Ground.GetRandomTerrainImageIndex(terrainType, false);

        ImageOps.DrawRect(output, new Rect(offset.X, offset.Y, Only.TerrainIconSize.Width + 2, Only.TerrainIconSize.Height + 2), 113);

        Sprite terrainSelectionSprite = assets.GetTileImage(Ground32Til, imageIndex);

        ImageOps.Copy(terrainSelectionSprite, 0, 0, output, offset.X + 1, offset.Y + 1, Only.TerrainIconSize.Width, Only.TerrainIconSize.Height);
        if (terrainType == Ground.UNKNOWN)
        {
            ImageOps.ApplyPalette(
                output,
                offset.X + 1,
                offset.Y + 1,
                output,
                offset.X + 1,
                offset.Y + 1,
                Only.TerrainIconSize.Width,
                Only.TerrainIconSize.Height,
                PaletteId.Purple);

            DialogText unknownTerrainText = new(assets, "?", FontType.NormalYellow);
            unknownTerrainText.Draw(
                offset.X + (Only.TerrainIconSize.Width / 2) - 4,
                offset.Y + (Only.TerrainIconSize.Height / 2) - 5,
                output);
        }
    }

    /// <summary><c>Battle::Only::redrawOpponents</c> (battle_only.cpp:687-732).</summary>
    public static void RedrawOpponents(IcnAssets assets, Sprite display, Only only, Point offset)
    {
        GameText text = Settings.Get().Text;
        string message = text.GetText("%{race1} %{name1} vs %{race2} %{name2}");

        if (only.ArmyInfo[0].Hero is not null)
        {
            message = message.Replace("%{name1}", only.ArmyInfo[0].Hero!.GetName());
            message = message.Replace("%{race1}", Race.String(only.ArmyInfo[0].Hero!.GetRace()));
        }
        else
        {
            message = message.Replace("%{race1}", string.Empty);
            message = message.Replace(" %{name1}", text.GetText("Monsters"));
        }

        if (only.ArmyInfo[1].Hero is not null)
        {
            message = message.Replace("%{name2}", only.ArmyInfo[1].Hero!.GetName());
            message = message.Replace("%{race2}", Race.String(only.ArmyInfo[1].Hero!.GetRace()));
        }
        else
        {
            message = message.Replace("%{race2}", string.Empty);
            message = message.Replace(" %{name2}", text.GetText("Monsters"));
        }

        Rect textRoi = new(offset.X + 89, offset.Y + 27, 462, 17);

        DialogText opponentText = new(assets, message, FontType.NormalWhite);
        opponentText.DrawInRoi(offset.X + 320 - (opponentText.Width() / 2), offset.Y + 29, display, textRoi);

        for (int idx = 0; idx < 2; ++idx)
        {
            if (only.ArmyInfo[idx].Hero is not null)
            {
                // battle_only.cpp:719-725: the big hero portrait ( Heroes::GetPortrait( PORT_BIG ) )
                // is not ported yet (M5).
            }
            else
            {
                Rect portraitRoi = only.ArmyInfo[idx].PortraitRoi;
                ImageOps.Fill(display, portraitRoi.X, portraitRoi.Y, portraitRoi.Width, portraitRoi.Height, 0);
                DialogText na = new(assets, text.GetText("N/A"), FontType.NormalWhite);
                na.Draw(
                    portraitRoi.X + ((portraitRoi.Width - na.Width()) / 2),
                    portraitRoi.Y + (portraitRoi.Height / 2) - 8,
                    display);
            }
        }
    }

    /// <summary>
    /// The <c>updateStartButton</c> lambda of <c>Battle::Only::setup</c>
    /// (battle_only.cpp:399-415): enables the START button only when both armies are valid.
    /// </summary>
    public static bool UpdateStartButton(Button buttonStart, Army first, Army second, Sprite display)
    {
        bool isArmyValid = first.IsValid() && second.IsValid();
        if (isArmyValid && !buttonStart.IsEnabled)
        {
            buttonStart.Enable();
            buttonStart.Draw(display);
            return true;
        }

        if (!isArmyValid && buttonStart.IsEnabled)
        {
            buttonStart.Disable();
            buttonStart.Draw(display);
            return true;
        }

        return false;
    }
}
