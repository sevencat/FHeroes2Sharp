using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.UI.Buttons;
using FHeroes2.UI.Menu;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The New Game menu of the main menu, the equivalent of
/// <c>src/fheroes2/game/game_newgame.cpp:416-648</c> (<c>Game::NewGame</c>): the inactive buttons
/// of the standard / campaign / multi-player / battle-only / settings menu, the cancel button,
/// the hot seat and player count buttons over the main menu screen.
/// </summary>
/// <remarks>
/// Only the first frame (the default state with the standard menu buttons enabled) is ported
/// here. The button sprites are the generated <see cref="IcnFiles.ButtonsNewGameMenuGood"/> pair
/// list (game_assets.cpp:1658-1725). The layout arithmetic mirrors game_newgame.cpp:416-498.
/// </remarks>
public static class NewGameMenuDialog
{
    /// <summary><c>spaceBetweenButtons</c> (game_newgame.cpp:448).</summary>
    public const int SpaceBetweenButtons = 10;

    /// <summary>Number of main menu buttons (game_newgame.cpp:437).</summary>
    public const int MainModeButtonCount = 5;

    /// <summary>Number of player count buttons (game_newgame.cpp:70).</summary>
    public const int PlayerCountOptions = 5;

    /// <summary>The layout of <c>Game::NewGame</c> (game_newgame.cpp:434-496).</summary>
    public readonly record struct Layout(Rect ActiveArea, Rect WindowArea, Rect CancelButtonArea, Rect StandardButtonArea, Rect EmptyDialogArea);

    /// <summary>
    /// <c>drawMainMenuScreen</c> (game_mainmenu_ui.cpp:31-106) drawn onto an arbitrary display
    /// sprite, the same arithmetic as <see cref="MainMenuRenderer.DrawMainMenuScreen"/>.
    /// </summary>
    public static void DrawMainMenuScreen(IcnAssets assets, Sprite output)
    {
        Sprite background = assets.GetImage(IcnFiles.Heroes, 0);
        ImageOps.Copy(background, 0, 0, output, background.OffsetX, background.OffsetY, background.Width, background.Height);

        MainMenuRenderer.DrawSprite(output, assets, IcnFiles.BtnShngl, MainMenuLayout.NewGameDefaultFrame);
        MainMenuRenderer.DrawSprite(output, assets, IcnFiles.BtnShngl, MainMenuLayout.LoadGameDefaultFrame);
        MainMenuRenderer.DrawSprite(output, assets, IcnFiles.BtnShngl, MainMenuLayout.HighScoresDefaultFrame);
        MainMenuRenderer.DrawSprite(output, assets, IcnFiles.BtnShngl, MainMenuLayout.CreditsDefaultFrame);
        MainMenuRenderer.DrawSprite(output, assets, IcnFiles.BtnShngl, MainMenuLayout.QuitDefaultFrame);

        MainMenuRenderer.FillScreenBorders(output, assets, new Rect(background.OffsetX, background.OffsetY, background.Width, background.Height));

        // game_mainmenu.cpp:307-310: lantern10 = SHNGANIM[0], lantern11 = getAnimatedIcnIndex( SHNGANIM, 0, 0 ).
        Sprite lantern10 = assets.GetImage(IcnFiles.ShngAnim, 0);
        ImageOps.Blit(lantern10, output, lantern10.OffsetX, lantern10.OffsetY);
        Sprite lantern11 = assets.GetImage(IcnFiles.ShngAnim, MainMenuLayout.AnimatedLanternIndex(0));
        ImageOps.Blit(lantern11, output, lantern11.OffsetX, lantern11.OffsetY);
    }

    /// <summary>
    /// <c>Game::NewGame</c> (game_newgame.cpp:416-498): draws the main menu background with the
    /// New Game dialog on a 640x480 display. Returns the layout of the first frame.
    /// </summary>
    public static Layout DrawDialog(IcnAssets assets, Sprite display, Settings settings, bool isSuccessionWarsCampaignPresent)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(settings);

        // game_mainmenu_ui.cpp:31-106 drawMainMenuScreen(): HEROES background, the five sign
        // buttons, the screen borders and the two lantern sprites.
        DrawMainMenuScreen(assets, display);

        bool isEvilInterface = settings.IsEvilInterfaceEnabled();
        string menuButtonsIcnIndex = isEvilInterface ? IcnFiles.ButtonsNewGameMenuEvil : IcnFiles.ButtonsNewGameMenuGood;

        // game_newgame.cpp:434-439: only the buttons needed for the initial state are created.
        ButtonGroup mainModeButtons = new(assets);
        for (int i = 0; i < MainModeButtonCount; ++i)
        {
            mainModeButtons.CreateButton(0, 0, menuButtonsIcnIndex, i * 2, (i * 2) + 1, i);
        }

        ButtonBase buttonStandardGame = mainModeButtons.Button(0);
        ButtonBase buttonCampaignGame = mainModeButtons.Button(1);
        ButtonBase buttonMultiGame = mainModeButtons.Button(2);
        ButtonBase buttonBattleGame = mainModeButtons.Button(3);
        ButtonBase buttonSettings = mainModeButtons.Button(4);
        _ = buttonMultiGame;
        _ = buttonBattleGame;
        _ = buttonSettings;

        // game_newgame.cpp:447-452: the dialog background with extra space for the cancel button.
        StandardWindow background = new(assets, mainModeButtons, true, buttonStandardGame.Area.Height + SpaceBetweenButtons, display);
        background.ApplyGemDecoratedCorners(isEvilInterface);

        Rect activeArea = background.ActiveArea;

        if (!isSuccessionWarsCampaignPresent)
        {
            // game_newgame.cpp:459-461: the campaign button is disabled without the original campaign.
            buttonCampaignGame.Disable();
        }

        // game_newgame.cpp:463: the symmetric buttons (the odd count puts them in one column).
        background.RenderSymmetricButtons(mainModeButtons, 0, true);

        // game_newgame.cpp:465-470: the cancel button at the bottom of the dialog.
        Button buttonCancel = new(assets,
            buttonStandardGame.Area.X,
            (activeArea.Y * 2) + activeArea.Height - buttonStandardGame.Area.Y - buttonStandardGame.Area.Height,
            menuButtonsIcnIndex, 10, 11);
        buttonCancel.Draw(display);
        buttonCancel.DrawShadow(display);

        // game_newgame.cpp:472-474: the hot seat button prepared in the disabled state.
        Button buttonHotSeat = new(assets, buttonStandardGame.Area.X, buttonStandardGame.Area.Y, menuButtonsIcnIndex, 12, 13);
        buttonHotSeat.Disable();

        // game_newgame.cpp:476-482: the player count buttons prepared in the disabled state.
        ButtonGroup playerCountButtons = new(assets);
        for (int i = 0; i < PlayerCountOptions; ++i)
        {
            playerCountButtons.CreateButton(
                buttonStandardGame.Area.X,
                buttonStandardGame.Area.Y + (i * (buttonStandardGame.Area.Height + SpaceBetweenButtons)),
                menuButtonsIcnIndex, (i + 7) * 2, ((i + 7) * 2) + 1, i);
            playerCountButtons.Button(i).Disable();
        }

        // game_newgame.cpp:456-457: the empty dialog area restorer (restored when switching to
        // the multi-player state; not part of the first frame).
        Rect emptyDialogArea = new(activeArea.X, activeArea.Y, activeArea.Width,
            activeArea.Height - buttonStandardGame.Area.Height - (SpaceBetweenButtons * 2) - 2);

        return new Layout(activeArea, background.WindowArea, buttonCancel.Area, buttonStandardGame.Area, emptyDialogArea);
    }
}
