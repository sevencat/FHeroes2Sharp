using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FHeroes2.UI.Buttons;
using FHeroes2.UI.Menu;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The scenario info dialog (<c>ChooseNewMap</c>, fheroes2
/// <c>src/fheroes2/game/game_scenarioinfo.cpp:173-474</c>): the scenario title, the
/// difficulty icons, the opponents / classes / handicaps of the players and the rating, drawn on
/// the main menu screen.
/// </summary>
/// <remarks>
/// Only the first frame (no interaction) is ported here, with the same arithmetic as
/// <c>ChooseNewMap</c>. The opponent rows use <c>Interface::PlayersInfo::UpdateInfo</c> /
/// <c>RedrawInfo</c> (player_info.cpp:47-276).
/// </remarks>
public static class ScenarioInfoDialog
{
    /// <summary>The layout rectangles of the scenario info dialog (game_scenarioinfo.cpp:187-295).</summary>
    public readonly record struct Layout(Rect ActiveArea, Rect ScenarioBox, Point DifficultyInfoPoint, Rect RatingArea);

    /// <summary>One opponent entry of <c>Interface::PlayersInfo</c> (player_info.h:30-40).</summary>
    public sealed class PlayerInfo
    {
        public Player? Player { get; init; }
        public Rect PlayerTypeRoi { get; init; }
        public Rect ClassRoi { get; init; }
        public Rect NameRoi { get; init; }
        public Rect HandicapRoi { get; init; }
    }

    /// <summary>
    /// <c>PlayersInfo::UpdateInfo</c> (player_info.cpp:47-74): the ROIs of the player type,
    /// class and handicap icons for each player, using <c>Game::GetStep4Player</c>.
    /// </summary>
    public static List<PlayerInfo> BuildPlayersInfo(IcnAssets assets, Players players, Point playerTypeOffset, Point classOffset)
    {
        Sprite playerTypeImage = assets.GetImage(IcnFiles.NgExtra, 3);
        Sprite classImage = assets.GetImage(IcnFiles.NgExtra, 51);
        Sprite handicapImage = assets.GetImage(IcnFiles.NgExtra, 0);

        int playerCount = players.Count;
        List<PlayerInfo> result = new(playerCount);
        for (int i = 0; i < playerCount; ++i)
        {
            Player player = players[i];
            Rect playerTypeRoi = new(playerTypeOffset.X + NewGameFlow.GetStep4Player(i, playerTypeImage.Width, playerCount), playerTypeOffset.Y, playerTypeImage.Width, playerTypeImage.Height);
            Rect nameRoi = new(playerTypeRoi.X, playerTypeRoi.Y + playerTypeRoi.Height, playerTypeRoi.Width, 10);
            Rect classRoi = new(classOffset.X + NewGameFlow.GetStep4Player(i, classImage.Width, playerCount), classOffset.Y, classImage.Width, classImage.Height);
            Rect handicapRoi = new(classOffset.X + NewGameFlow.GetStep4Player(i, handicapImage.Width, playerCount), classOffset.Y + 69, handicapImage.Width, handicapImage.Height);
            result.Add(new PlayerInfo { Player = player, PlayerTypeRoi = playerTypeRoi, ClassRoi = classRoi, NameRoi = nameRoi, HandicapRoi = handicapRoi });
        }

        return result;
    }

    /// <summary><c>DrawScenarioStaticInfo</c> (game_scenarioinfo.cpp:104-125).</summary>
    public static void DrawScenarioStaticInfo(IcnAssets assets, Sprite display, Rect rt)
    {
        FontType normalWhite = new(FontSize.Normal, FontColor.White);
        new DialogText(assets, UiText.Translate("Scenario:"), normalWhite).Draw(rt.X, rt.Y + 9, rt.Width, display);
        new DialogText(assets, UiText.Translate("Game Difficulty:"), normalWhite).Draw(rt.X, rt.Y + 59, rt.Width, display);
        new DialogText(assets, UiText.Translate("Opponents:"), normalWhite).Draw(rt.X, rt.Y + 164, rt.Width, display);
        new DialogText(assets, UiText.Translate("Class:"), normalWhite).Draw(rt.X, rt.Y + 248, rt.Width, display);
    }

    /// <summary><c>RedrawMapTitle</c> (game_scenarioinfo.cpp:127-139).</summary>
    public static void RedrawMapTitle(IcnAssets assets, Sprite display, FileInfo info, Rect maxRoi, Rect centeredRoi)
    {
        FontType normalWhite = new(FontSize.Normal, FontColor.White);
        DialogText text = new(assets, info.Name, normalWhite);
        if (text.Width() > centeredRoi.Width)
        {
            string fitted = text.FitToOneRow(maxRoi.Width);
            DialogText fittedText = new(assets, fitted, normalWhite);
            fittedText.Draw(maxRoi.X + (maxRoi.Width - fittedText.Width()), maxRoi.Y + 3, fittedText.Width(), display);
        }
        else
        {
            text.Draw(centeredRoi.X, centeredRoi.Y + 3, centeredRoi.Width, display);
        }
    }

    /// <summary><c>RedrawDifficultyInfo</c> (game_scenarioinfo.cpp:141-157).</summary>
    public static void RedrawDifficultyInfo(IcnAssets assets, Sprite display, Point dst)
    {
        const int width = 77;
        const int height = 69;

        for (int current = (int)DifficultyLevel.EASY; current <= (int)DifficultyLevel.IMPOSSIBLE; ++current)
        {
            int offset = width * current;
            int normalSpecificOffset = current == (int)DifficultyLevel.NORMAL ? 1 : 0;
            DialogText text = new(assets, Difficulty.String(current), FontType.SmallWhite);
            text.Draw(dst.X + 31 + offset + normalSpecificOffset - (text.Width() / 2), dst.Y + height, display);
        }
    }

    /// <summary><c>RedrawRatingInfo</c> (game_scenarioinfo.cpp:159-171).</summary>
    public static Rect RedrawRatingInfo(IcnAssets assets, Sprite display, Settings settings, Rect offset, int width)
    {
        string text = UiText.Translate("Rating %{rating}%");
        text = text.Replace("%{rating}", NewGameFlow.GetRating(settings).ToString(), StringComparison.Ordinal);

        DialogText ratingText = new(assets, text, new FontType(FontSize.Normal, FontColor.White));
        int y = offset.Y + 372;
        ratingText.Draw(offset.X, y, width, display);

        int textX = width > ratingText.Width() ? offset.X + ((width - ratingText.Width()) / 2) : 0;
        return new Rect(textX, y, ratingText.Width(), ratingText.Height());
    }

    /// <summary>
    /// <c>PlayersInfo::RedrawInfo</c> (player_info.cpp:173-276) with
    /// <c>displayInGameInfo = false</c>: the opponent type icons with shadows and names, the class
    /// icons with race names and the handicap icons.
    /// </summary>
    public static void RedrawPlayersInfo(IcnAssets assets, Sprite display, FileInfo mapInfo, IReadOnlyList<PlayerInfo> infos, Players players)
    {
        int playerCount = players.Count;
        int humanColors = players.GetColors(PlayerControl.Human, true);

        // player_info.cpp:183: right to left so the shadows do not overlap the icons.
        for (int i = infos.Count - 1; i >= 0; --i)
        {
            PlayerInfo info = infos[i];
            Player player = info.Player!;

            uint playerTypeIcnIndex;
            if ((humanColors & (int)player.Color) != 0)
            {
                playerTypeIcnIndex = (uint)(9 + PlayerColors.GetIndex(player.Color));
            }
            else if ((mapInfo.ComputerOnlyColors() & (int)player.Color) != 0)
            {
                playerTypeIcnIndex = (uint)(15 + PlayerColors.GetIndex(player.Color));
            }
            else
            {
                playerTypeIcnIndex = (uint)(3 + PlayerColors.GetIndex(player.Color));
            }

            // player_info.cpp:203: wide sprite offset.
            playerTypeIcnIndex += 24;

            Sprite playerIconShadow = assets.GetImage(IcnFiles.NgExtra, 60);
            Sprite playerIcon = assets.GetImage(IcnFiles.NgExtra, (int)playerTypeIcnIndex);

            ImageOps.Blit(playerIconShadow, display, info.PlayerTypeRoi.X - 5, info.PlayerTypeRoi.Y + 3);
            ImageOps.Blit(playerIcon, display, info.PlayerTypeRoi.X, info.PlayerTypeRoi.Y);

            // player name (player_info.cpp:218-224).
            DialogText name = new(assets, player.GetName(), FontType.SmallWhite);
            int maximumTextWidth = playerIcon.Width - 4;
            string fittedName = name.FitToOneRow(maximumTextWidth);
            if (!string.Equals(fittedName, player.GetName(), StringComparison.Ordinal))
            {
                name = new DialogText(assets, fittedName, FontType.SmallWhite);
            }

            name.Draw(info.PlayerTypeRoi.X + 2 + ((maximumTextWidth - name.Width()) / 2), info.PlayerTypeRoi.Y + info.PlayerTypeRoi.Height + 1, display);

            // class (player_info.cpp:227-244).
            bool isActivePlayer = mapInfo.AllowChangeRace(player.Color);
            Sprite classIcon = assets.GetImage(IcnFiles.NgExtra, (int)Race.GetRaceIcnIndex(player.Race, isActivePlayer));
            Sprite classIconShadow = assets.GetImage(IcnFiles.NgExtra, 61);

            ImageOps.Blit(classIconShadow, display, info.ClassRoi.X - 5, info.ClassRoi.Y + 3);
            ImageOps.Blit(classIcon, display, info.ClassRoi.X, info.ClassRoi.Y);

            string raceName = playerCount > 4 ? Race.DoubleLinedString(player.Race) : Race.String(player.Race);
            int maxClassNameTextWidth = classIcon.Width + 60;
            new DialogText(assets, raceName, FontType.SmallWhite).Draw(info.ClassRoi.X - 31, info.ClassRoi.Y + info.ClassRoi.Height + 4, maxClassNameTextWidth, display);

            // handicap (player_info.cpp:246-275).
            int handicapIcnIndex = (humanColors & (int)player.Color) != 0 ? 0 : 78;
            Sprite handicapIcon = assets.GetImage(IcnFiles.NgExtra, handicapIcnIndex);
            Sprite handicapIconShadow = assets.GetImage(IcnFiles.NgExtra, 59);

            ImageOps.Blit(handicapIconShadow, display, info.HandicapRoi.X - 5, info.HandicapRoi.Y + 3);
            ImageOps.Blit(handicapIcon, display, info.HandicapRoi.X, info.HandicapRoi.Y);
        }
    }

    /// <summary>
    /// The first frame of <c>ChooseNewMap</c> (game_scenarioinfo.cpp:173-331) on a 640x480
    /// display: the main menu background, the scenario window, the title box with the map name,
    /// the difficulty row, the players info and the rating.
    /// </summary>
    public static Layout DrawDialog(IcnAssets assets, Sprite display, Settings settings, Players players, IReadOnlyList<FileInfo> maps, FileInfo mapInfo)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(maps);
        ArgumentNullException.ThrowIfNull(mapInfo);

        NewGameMenuDialog.DrawMainMenuScreen(assets, display);

        bool isEvilInterface = settings.IsEvilInterfaceEnabled();

        StandardWindow background = new(assets, 388, 397, true, display);
        Rect roi = background.ActiveArea;

        Point pointDifficultyInfo = new(roi.X + 8, roi.Y + 79);
        Point pointOpponentInfo = new(roi.X + 8, roi.Y + 181);
        Point pointClassInfo = new(roi.X + 8, roi.Y + 265);

        Sprite scenarioBox = assets.GetImage(isEvilInterface ? IcnFiles.MetallicBorderedTextboxEvil : IcnFiles.MetallicBorderedTextboxGood, 0);
        Rect scenarioBoxRoi = new(roi.X + ((roi.Width - scenarioBox.Width) / 2), roi.Y + 24, scenarioBox.Width, scenarioBox.Height);

        ImageOps.Copy(scenarioBox, 0, 0, display, scenarioBoxRoi.X, scenarioBoxRoi.Y, scenarioBoxRoi.Width, scenarioBoxRoi.Height);
        ImageOps.AddGradientShadow(scenarioBox, display, scenarioBoxRoi.Position, new Point(-5, 5));

        Sprite difficultyCursor = assets.GetImage(IcnFiles.NgExtra, 62);
        int difficultyCursorWidth = difficultyCursor.Width;
        int difficultyCursorHeight = difficultyCursor.Height;

        // game_scenarioinfo.cpp:207-215: the five difficulty click areas.
        Rect[] coordDifficulty =
        [
            new(roi.X + 8, roi.Y + 78, difficultyCursorWidth, difficultyCursorHeight),
            new(roi.X + 85, roi.Y + 78, difficultyCursorWidth, difficultyCursorHeight),
            new(roi.X + 161, roi.Y + 78, difficultyCursorWidth, difficultyCursorHeight),
            new(roi.X + 238, roi.Y + 78, difficultyCursorWidth, difficultyCursorHeight),
            new(roi.X + 315, roi.Y + 78, difficultyCursorWidth, difficultyCursorHeight),
        ];

        int buttonSelectWidth = assets.GetImage(IcnFiles.ButtonMapSelectGood, 0).Width;

        // game_scenarioinfo.cpp:219-221: the SELECT map button, drawn immediately.
        Button buttonSelectMaps = new(assets,
            scenarioBoxRoi.X + scenarioBoxRoi.Width - 6 - buttonSelectWidth,
            scenarioBoxRoi.Y + 5,
            isEvilInterface ? IcnFiles.ButtonMapSelectEvil : IcnFiles.ButtonMapSelectGood, 0, 1);
        buttonSelectMaps.Draw(display);

        Point buttonOffset = new(20, 6);
        Button buttonOk = new(assets);
        Button buttonCancel = new(assets);
        background.RenderButton(buttonOk, isEvilInterface ? IcnFiles.ButtonSmallOkayEvil : IcnFiles.ButtonSmallOkayGood, 0, 1, buttonOffset, StandardWindow.Padding.BottomLeft);
        background.RenderButton(buttonCancel, isEvilInterface ? IcnFiles.ButtonSmallCancelEvil : IcnFiles.ButtonSmallCancelGood, 0, 1, buttonOffset, StandardWindow.Padding.BottomRight);

        // game_scenarioinfo.cpp:234-256: the map info, players and playersInfo.
        List<PlayerInfo> playersInfo = BuildPlayersInfo(assets, players, pointOpponentInfo, pointClassInfo);

        DrawScenarioStaticInfo(assets, display, roi);
        RedrawDifficultyInfo(assets, display, pointDifficultyInfo);

        int icnIndex = isEvilInterface ? 1 : 0;
        string[] difficultyIcons =
        [
            IcnFiles.DifficultyIconEasy, IcnFiles.DifficultyIconNormal, IcnFiles.DifficultyIconHard, IcnFiles.DifficultyIconExpert, IcnFiles.DifficultyIconImpossible,
        ];
        for (int i = 0; i < 5; ++i)
        {
            Sprite icon = assets.GetImage(difficultyIcons[i], icnIndex);
            ImageOps.Copy(icon, 0, 0, display, coordDifficulty[i].X, coordDifficulty[i].Y, icon.Width, icon.Height);
            ImageOps.AddGradientShadow(icon, display, new Point(coordDifficulty[i].X, coordDifficulty[i].Y), new Point(-5, 5));
        }

        // game_scenarioinfo.cpp:277-287: the title text areas.
        const int boxBorder = 6;
        int overallBoxTextAreaWidth = scenarioBoxRoi.Width - (2 * boxBorder);
        int maxTextAreaWidth = overallBoxTextAreaWidth - buttonSelectWidth;

        Rect maxTextRoi = new(scenarioBoxRoi.X + boxBorder, scenarioBoxRoi.Y + 5, maxTextAreaWidth, 19);
        int halfBoxTextAreaWidth = overallBoxTextAreaWidth / 2;
        int rightSideAvailableTextWidth = halfBoxTextAreaWidth > buttonSelectWidth ? halfBoxTextAreaWidth - buttonSelectWidth : buttonSelectWidth - halfBoxTextAreaWidth;
        Rect centeredTextRoi = new(scenarioBoxRoi.X + boxBorder + buttonSelectWidth, scenarioBoxRoi.Y + 5, 2 * rightSideAvailableTextWidth, 19);

        // game_scenarioinfo.cpp:298-302.
        RedrawMapTitle(assets, display, mapInfo, maxTextRoi, centeredTextRoi);
        RedrawPlayersInfo(assets, display, mapInfo, playersInfo, players);

        Rect ratingRoi = RedrawRatingInfo(assets, display, settings, roi, roi.Width);

        // game_scenarioinfo.cpp:304-329: the level cursor on the current difficulty.
        MovableSpriteLevelCursor(assets, display, difficultyCursor, align: 3, coordDifficulty, NewGameFlow.GetDifficulty(settings));

        return new Layout(roi, scenarioBoxRoi, pointDifficultyInfo, ratingRoi);
    }

    private static void MovableSpriteLevelCursor(IcnAssets assets, Sprite display, Sprite difficultyCursor, int align, Rect[] coordDifficulty, int difficulty)
    {
        int index = Math.Clamp(difficulty, 0, 4);
        ImageOps.Blit(difficultyCursor, display, coordDifficulty[index].X - align, coordDifficulty[index].Y - align);
    }
}
