using FHeroes2.Core.Geometry;

namespace FHeroes2.UI.Menu;

/// <summary>
/// Pure layout constants and frame arithmetic of the main menu, ported from
/// fheroes2 <c>src/fheroes2/game/game_mainmenu.cpp</c>, <c>game_mainmenu_ui.cpp</c>,
/// <c>src/fheroes2/agg/icn.cpp</c> (<c>ICN::getAnimatedIcnIndex</c>) and
/// <c>src/fheroes2/game/game_delays.cpp</c>.
/// </summary>
/// <remarks>
/// C#-only separation so the arithmetic can be tested without a display or game data. Every
/// member carries the reference source location in its comment.
/// </remarks>
public static class MainMenuLayout
{
    // game_mainmenu.cpp:86-93: default frames of the BTNSHNGL sprites.
    public const int NewGameDefaultFrame = 1;
    public const int LoadGameDefaultFrame = 5;
    public const int HighScoresDefaultFrame = 9;
    public const int CreditsDefaultFrame = 13;
    public const int QuitDefaultFrame = 17;
    public const int EditorDefaultFrame = 20;

    /// <summary>game_mainmenu.cpp:310-313: door highlight frame and palette transform.</summary>
    public const int DoorFrame = 18;
    public const byte DoorPaletteTransform = 8;

    /// <summary>game_mainmenu.cpp:318-322: the settings door clickable area in logical pixels.</summary>
    public static readonly Rect SettingsArea = new(63, 202, 108, 160);

    /// <summary>game_mainmenu.cpp:445-448: only the lower part of the door (y &gt;= 55) is highlighted.</summary>
    public const int DoorHighlightTopOffset = 55;

    /// <summary>game_delays.cpp:99: the lantern animation delay in milliseconds.</summary>
    public const int LanternDelayMs = 250;

    /// <summary>icn.cpp:345-348: SHNGANIM has 39 animation frames (1..39), BTNSHNGL 4 (start+0..3).</summary>
    public const int LanternFrameCount = 39;
    public const int SignFrameCount = 4;


    /// <summary>
    /// <c>ICN::getAnimatedIcnIndex( SHNGANIM, 0, currentFrameNumber )</c>
    /// (icn.cpp:345-348): <c>1 + currentFrameNumber % 39</c>.
    /// </summary>
    public static int AnimatedLanternIndex(int frameNumber) => 1 + (frameNumber % LanternFrameCount);

    /// <summary>
    /// <c>ICN::getAnimatedIcnIndex( BTNSHNGL, startIndex, currentFrameNumber )</c>
    /// (icn.cpp:348-349): <c>startIndex + currentFrameNumber % 4</c>.
    /// </summary>
    public static int AnimatedSignIndex(int startIndex, int frameNumber) => startIndex + (frameNumber % SignFrameCount);

    /// <summary>
    /// Frame of a BTNSHNGL sign when the mouse enters or leaves it, the <c>ButtonInfo</c> loop of
    /// game_mainmenu.cpp:374-384: default frame, +1 while hovered, default frame again when the
    /// hover ends.
    /// </summary>
    public static int SignHoverFrame(int defaultFrame, bool isOver, bool wasOver)
    {
        int frame = defaultFrame;
        if (isOver && !wasOver)
        {
            ++frame;
        }

        return frame;
    }

    /// <summary>
    /// The pressed frame of a sign, game_mainmenu.cpp:368-372 / <c>Button( icn, released, released + 2 )</c>
    /// (game_mainmenu.cpp:299-304).
    /// </summary>
    public static int SignPressedFrame(int defaultFrame) => defaultFrame + 2;

    /// <summary>
    /// Source rectangle of the door highlight blit of game_mainmenu.cpp:449-454:
    /// <c>Blit( highlightDoor, 0, doorOffsetY, display, x, y + doorOffsetY, width, height )</c>
    /// with <c>doorOffsetY = 55</c> and the source height <c>height</c> = sprite height, so the
    /// copied strip is <c>height - doorOffsetY</c> rows tall.
    /// </summary>
    public static (int SourceX, int SourceY, int Width, int Height) DoorHighlightSource(int spriteWidth, int spriteHeight)
    {
        const int top = DoorHighlightTopOffset;
        return (0, top, spriteWidth, Math.Max(0, spriteHeight - top));
    }
}
