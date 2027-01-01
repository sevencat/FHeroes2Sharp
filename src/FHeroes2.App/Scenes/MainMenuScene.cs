using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Core.Timing;
using FHeroes2.UI.Menu;

namespace FHeroes2.App.Scenes;

/// <summary>
/// The main menu, the equivalent of <c>fheroes2::drawMainMenuScreen</c>
/// (<c>src/fheroes2/game/game_mainmenu_ui.cpp:92-106</c>) and <c>Game::MainMenu</c>
/// (<c>src/fheroes2/game/game_mainmenu.cpp:247-459</c>).
/// </summary>
/// <remarks>
/// <para>
/// The scene draws the HEROES.ICN background, the five BTNSHNGL.ICN signs (frames 1/5/9/13/17,
/// hover +1, pressed +2), the SHNGANIM.ICN lantern animation (frame 0 and frames 1..39 at 250 ms
/// per step) and the settings door (SHNGANIM frame 18 with palette transform 8, lower part only,
/// the clickable area at 63,202 of size 108x160 in logical pixels). The coordinates are the ones of
/// the reference; the display is the 640x480 logical frame in <see cref="ScreenBuffer"/>.
/// </para>
/// <para>
/// Main-menu hot keys (game_hotkeys.cpp:116-134): N new game, L load game, H high scores,
/// C credits, T settings, Q quit, Escape cancel. The right button held over a control shows the
/// help text (Dialog::ZERO semantics); the popup itself is the M2.5 dialog framework.
/// </para>
/// </remarks>
public sealed class MainMenuScene
{
    private readonly ScreenBuffer _frame;
    private readonly IcnAssets _assets;
    private readonly GameText _text;
    private readonly TimeDelay _lanternDelay = new(MainMenuLayout.LanternDelayMs);

    private readonly MenuButton[] _buttons;
    private readonly Sprite _frameSprite;
    private int _lanternFrame;

    // game_mainmenu.cpp:368-372: the initial hover frame sweep only runs when the mouse has moved.
    private bool _hoverSweepDone;

    /// <summary>Creates the menu scene over the logical frame buffer and the decoded archive.</summary>
    public MainMenuScene(ScreenBuffer frame, IcnAssets assets, GameText? text = null, bool priceOfLoyaltySupported = false)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(assets);

        _frame = frame;
        _assets = assets;
        _text = text ?? new GameText();
        _frameSprite = new Sprite(frame.Pixels);
        _frameSprite.DisableTransformLayer();
        _lanternFrame = 0;

        _buttons =
        [
            new MenuButton("New Game", MainMenuLayout.NewGameDefaultFrame, MenuAction.NewGame),
            new MenuButton("Load Game", MainMenuLayout.LoadGameDefaultFrame, MenuAction.LoadGame),
            new MenuButton("High Scores", MainMenuLayout.HighScoresDefaultFrame, MenuAction.HighScores),
            new MenuButton("Credits", MainMenuLayout.CreditsDefaultFrame, MenuAction.Credits),
            new MenuButton("Quit", MainMenuLayout.QuitDefaultFrame, MenuAction.Quit),
        ];

        if (priceOfLoyaltySupported)
        {
            // game_mainmenu.cpp:340-342: the editor sign is only present with Price of Loyalty.
            _buttons = [.. _buttons, new MenuButton("Editor", MainMenuLayout.EditorDefaultFrame, MenuAction.Editor)];
        }

        foreach (MenuButton button in _buttons)
        {
            button.UpdateArea(assets);
        }
    }

    /// <summary>Action chosen by the last click or hot key, <see cref="MenuAction.None"/> when idle.</summary>
    public MenuAction LastAction { get; private set; }

    /// <summary>Help text of the control under the mouse, or <c>null</c> when over nothing.</summary>
    public (string Header, string Body)? HoverHelp { get; private set; }

    /// <summary>
    /// Draws the full main menu screen: <c>drawMainMenuScreen</c> (game_mainmenu_ui.cpp:92-106)
    /// plus the lantern sprites <c>lantern10</c>/<c>lantern11</c> (game_mainmenu.cpp:307-310).
    /// </summary>
    public void DrawMainMenuScreen()
    {
        _frame.InvalidateAll();

        // game_mainmenu.cpp:259: fheroes2::drawMainMenuScreen(); then the lantern sprites
        // (game_mainmenu.cpp:307-310) and the five button draws (game_mainmenu.cpp:312-316).
        MainMenuRenderer.DrawMainMenuScreen(_frame, _assets);

        _lanternFrame = 0;
        _frame.InvalidateAll();
    }

    /// <summary>
    /// Advances the hover state and draws the pressed/over frame when the mouse moved onto or off
    /// a button, the <c>ButtonInfo</c> loop of game_mainmenu.cpp:351-388. Returns true when the
    /// frame changed.
    /// </summary>
    public bool UpdateMouse(Point mouse, bool leftPressed)
    {
        bool redraw = false;

        foreach (MenuButton button in _buttons)
        {
            button.WasOver = button.IsOver;
            button.Pressed = leftPressed && button.Area.Contains(mouse);
            button.IsOver = button.Area.Contains(mouse);

            if (button.IsOver != button.WasOver)
            {
                int frame = button.DefaultFrame;

                if (button.IsOver && !button.WasOver)
                {
                    ++frame;
                }

                Sprite sprite = _assets.GetImage(IcnFiles.BtnShngl, frame);
                ImageOps.Blit(sprite, FramePixels, sprite.OffsetX, sprite.OffsetY);
                redraw = true;
            }
            else if (leftPressed && button.Area.Contains(mouse))
            {
                // drawOnState( true ): released + 2 (ui_button.cpp:376-393, Button::_getPressed).
                Sprite sprite = _assets.GetImage(IcnFiles.BtnShngl, button.DefaultFrame + 2);
                ImageOps.Blit(sprite, FramePixels, sprite.OffsetX, sprite.OffsetY);
                redraw = true;
            }
        }

        if (redraw)
        {
            _frame.InvalidateAll();
        }

        return redraw;
    }

    /// <summary>
    /// The initial hover sweep of game_mainmenu.cpp:344-348: blits the default sprites of the
    /// buttons once (after the first mouse move), which is a no-op pixel-wise unless the mouse is
    /// over something.
    /// </summary>
    public void CompleteHoverSweep()
    {
        if (_hoverSweepDone)
        {
            return;
        }

        _hoverSweepDone = true;
        foreach (MenuButton button in _buttons)
        {
            Sprite sprite = _assets.GetImage(IcnFiles.BtnShngl, button.DefaultFrame);
            ImageOps.Blit(sprite, FramePixels, sprite.OffsetX, sprite.OffsetY);
        }

        _frame.InvalidateAll();
    }

    /// <summary>
    /// Evaluates a left click at <paramref name="mouse"/>: the <c>MouseClickLeft( area )</c> chain of
    /// game_mainmenu.cpp:382-420. The settings door has no dedicated button, its area is the
    /// <see cref="MainMenuLayout.SettingsArea"/>; the hover help texts are the <c>Dialog::ZERO</c> messages of
    /// lines 422-444. Returns the action (and records it in <see cref="LastAction"/>), or
    /// <see cref="MenuAction.None"/> for a click on empty ground.
    /// </summary>
    public MenuAction Click(Point mouse, bool rightButton)
    {
        foreach (MenuButton button in _buttons)
        {
            if (button.Area.Contains(mouse))
            {
                if (rightButton)
                {
                    HoverHelp = helpText(button.Action);
                    return MenuAction.None;
                }

                HoverHelp = null;
                LastAction = button.Action;
                return button.Action;
            }
        }

        if (MainMenuLayout.SettingsArea.Contains(mouse))
        {
            if (rightButton)
            {
                HoverHelp = helpText(MenuAction.Settings);
                return MenuAction.None;
            }

            HoverHelp = null;
            LastAction = MenuAction.Settings;
            return MenuAction.Settings;
        }

        HoverHelp = null;
        return MenuAction.None;
    }

    /// <summary>
    /// Hot key handler: game_mainmenu.cpp:382-420 (<c>HotKeyPressEvent</c>). Returns the action
    /// for N, L, H, C, T, Q or Escape (cancel quits through the exit handler, game_mainmenu.cpp:397).
    /// </summary>
    public MenuAction HotKey(string key)
    {
        MenuAction action = key switch
        {
            "N" => MenuAction.NewGame,
            "L" => MenuAction.LoadGame,
            "H" => MenuAction.HighScores,
            "C" => MenuAction.Credits,
            "T" => MenuAction.Settings,
            "Q" or "Escape" => MenuAction.Quit,
            _ => MenuAction.None,
        };

        if (action != MenuAction.None)
        {
            LastAction = action;
        }

        return action;
    }

    /// <summary>
    /// game_mainmenu.cpp:445-457: the lantern animation step, the door highlight when the mouse is
    /// over <see cref="MainMenuLayout.SettingsArea"/> and the render flag. Returns true when a frame was drawn.
    /// </summary>
    public bool UpdateAnimation(Point mouse)
    {
        if (!_lanternDelay.Validate())
        {
            return false;
        }

        Sprite lantern = _assets.GetImage(IcnFiles.ShngAnim, MainMenuLayout.AnimatedLanternIndex(_lanternFrame));
        ImageOps.Blit(lantern, FramePixels, lantern.OffsetX, lantern.OffsetY);

        if (MainMenuLayout.SettingsArea.Contains(mouse))
        {
            Sprite highlightDoor = CreateHighlightDoor();
            int doorOffsetY = MainMenuLayout.DoorHighlightTopOffset;
            // game_mainmenu.cpp:449-454: Blit( highlightDoor, 0, doorOffsetY, display, x, y + doorOffsetY, w, h - doorOffsetY ).
            ImageOps.Blit(
                highlightDoor,
                0,
                doorOffsetY,
                FramePixels,
                highlightDoor.OffsetX,
                highlightDoor.OffsetY + doorOffsetY,
                highlightDoor.Width,
                highlightDoor.Height - doorOffsetY);
        }

        _lanternFrame = (_lanternFrame + 1) % MainMenuLayout.LanternFrameCount;
        _frame.InvalidateAll();
        return true;
    }

    /// <summary>
    /// <c>ICN::getAnimatedIcnIndex( SHNGANIM, 0, frame )</c> (icn.cpp:345-348):
    /// <c>1 + frame % 39</c>. <c>BTNSHNGL</c> uses <c>startIndex + frame % 4</c> (icn.cpp:348-349).
    /// </summary>
    public static int AnimatedIcnIndex(int frame) => 1 + (frame % MainMenuLayout.LanternFrameCount);

    private static string HelpHeader(MenuAction action) => action switch
    {
        MenuAction.NewGame => "New Game",
        MenuAction.LoadGame => "Load Game",
        MenuAction.HighScores => "High Scores",
        MenuAction.Credits => "Credits",
        MenuAction.Quit => "Quit",
        MenuAction.Settings => "Game Settings",
        MenuAction.Editor => "Editor",
        _ => string.Empty,
    };

    private static string HelpBody(MenuAction action) => action switch
    {
        MenuAction.NewGame => "Start a single or multi-player game.",
        MenuAction.LoadGame => "Load a previously saved game.",
        MenuAction.HighScores => "View the high scores screen.",
        MenuAction.Credits => "View the credits screen.",
        MenuAction.Quit => "Quit Heroes of Might and Magic II and return to the operating system.",
        MenuAction.Settings => "Change language, resolution and settings of the game.",
        MenuAction.Editor => "Create new or modify existing maps.",
        _ => string.Empty,
    };

    private (string Header, string Body) helpText(MenuAction action)
    {
        return (Header: _text.GetText(HelpHeader(action)), Body: _text.GetText(HelpBody(action)));
    }

    private Sprite FramePixels => _frameSprite;

    /// <summary>
    /// The <c>highlightDoor</c> sprite of game_mainmenu.cpp:310-311: SHNGANIM frame 18 with
    /// <c>ApplyPalette( highlightDoor, 8 )</c> (the NO_CYCLE palette).
    /// </summary>
    private Sprite CreateHighlightDoor()
    {
        Sprite door = _assets.GetImage(IcnFiles.ShngAnim, MainMenuLayout.DoorFrame);
        Sprite highlight = door.Clone();
        ImageOps.ApplyPalette(highlight, (PaletteId)MainMenuLayout.DoorPaletteTransform);
        return highlight;
    }

    /// <summary>
    /// <c>fheroes2::Button::draw()</c> (ui_button.cpp:376-393) for the default state: blits the
    /// released sprite at its screen position. The BTNSHNGL sprites carry their own position
    /// (offsetX/offsetY), the button offset (0, 0) adds nothing.
    /// </summary>
    private void DrawButton(MenuButton button)
    {
        Sprite sprite = _assets.GetImage(IcnFiles.BtnShngl, button.DefaultFrame);
        ImageOps.Blit(sprite, 0, 0, FramePixels, sprite.OffsetX, sprite.OffsetY, sprite.Width, sprite.Height);
    }

    /// <summary>One main-menu sign; <c>ButtonInfo</c> + <c>fheroes2::Button</c> state.</summary>
    private sealed class MenuButton
    {
        public MenuButton(string name, int defaultFrame, MenuAction action)
        {
            Name = name;
            DefaultFrame = defaultFrame;
            Action = action;
        }

        /// <summary>
        /// Area from the released sprite position: <c>ButtonBase::_updateButtonAreas</c>
        /// (ui_button.h:196-218) with button offset (0, 0).
        /// </summary>
        public void UpdateArea(IcnAssets assets)
        {
            Sprite released = assets.GetImage(IcnFiles.BtnShngl, DefaultFrame);
            Area = new Rect(released.OffsetX, released.OffsetY, released.Width, released.Height);
        }

        public string Name { get; }

        public int DefaultFrame { get; }

        public MenuAction Action { get; }

        public bool IsOver { get; set; }

        public bool WasOver { get; set; }

        public bool Pressed { get; set; }

        /// <summary>The button area in logical pixels: the sprite position and size.</summary>
        public Rect Area { get; set; }
    }
}

/// <summary>Actions leaving the main menu, the <c>GameMode</c> values game_mainmenu.cpp:382-420 returns.</summary>
public enum MenuAction
{
    None,
    NewGame,
    LoadGame,
    HighScores,
    Credits,
    Quit,
    Settings,
    Editor,
}
