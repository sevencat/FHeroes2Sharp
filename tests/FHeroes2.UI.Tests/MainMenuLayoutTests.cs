using FHeroes2.UI.Menu;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Layout constants and frame arithmetic of the main menu
/// (game_mainmenu.cpp:86-93, 299-322, 445-454; icn.cpp:345-349; game_delays.cpp:99).
/// </summary>
public sealed class MainMenuLayoutTests
{
    [Fact]
    public void DefaultSignFrames_MatchGameMainMenu()
    {
        Assert.Equal(1, MainMenuLayout.NewGameDefaultFrame);
        Assert.Equal(5, MainMenuLayout.LoadGameDefaultFrame);
        Assert.Equal(9, MainMenuLayout.HighScoresDefaultFrame);
        Assert.Equal(13, MainMenuLayout.CreditsDefaultFrame);
        Assert.Equal(17, MainMenuLayout.QuitDefaultFrame);
        Assert.Equal(20, MainMenuLayout.EditorDefaultFrame);
    }

    [Fact]
    public void SettingsArea_IsTheDoorRectangleFromGameMainMenu()
    {
        Assert.Equal(63, MainMenuLayout.SettingsArea.X);
        Assert.Equal(202, MainMenuLayout.SettingsArea.Y);
        Assert.Equal(108, MainMenuLayout.SettingsArea.Width);
        Assert.Equal(160, MainMenuLayout.SettingsArea.Height);
        Assert.Equal(55, MainMenuLayout.DoorHighlightTopOffset);
        Assert.Equal(18, MainMenuLayout.DoorFrame);
        Assert.Equal(8, MainMenuLayout.DoorPaletteTransform);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(38, 39)]
    [InlineData(39, 1)]
    [InlineData(40, 2)]
    public void AnimatedLanternIndex_IsOnePlusFrameModulo39(int frame, int expected)
    {
        // icn.cpp:345-348: case SHNGANIM: return 1 + currentFrameNumber % 39.
        Assert.Equal(expected, MainMenuLayout.AnimatedLanternIndex(frame));
    }

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 2)]
    [InlineData(1, 4, 1)]
    [InlineData(20, 3, 23)]
    public void AnimatedSignIndex_IsStartPlusFrameModulo4(int start, int frame, int expected)
    {
        // icn.cpp:348-349: case BTNSHNGL: return startIndex + currentFrameNumber % 4.
        Assert.Equal(expected, MainMenuLayout.AnimatedSignIndex(start, frame));
    }

    [Theory]
    [InlineData(1, true, false, 2)]
    [InlineData(1, false, true, 1)]
    [InlineData(17, true, true, 17)]
    [InlineData(17, false, false, 17)]
    public void SignHoverFrame_AddsOneOnlyWhenEntering(int defaultFrame, bool isOver, bool wasOver, int expected)
    {
        // game_mainmenu.cpp:374-384: if ( button.isOver && !button.wasOver ) ++frame.
        Assert.Equal(expected, MainMenuLayout.SignHoverFrame(defaultFrame, isOver, wasOver));
    }

    [Fact]
    public void SignPressedFrame_IsReleasedPlusTwo()
    {
        // game_mainmenu.cpp:299-304: Button( ..., NEWGAME_DEFAULT, NEWGAME_DEFAULT + 2 ).
        Assert.Equal(3, MainMenuLayout.SignPressedFrame(MainMenuLayout.NewGameDefaultFrame));
        Assert.Equal(19, MainMenuLayout.SignPressedFrame(MainMenuLayout.QuitDefaultFrame));
    }

    [Fact]
    public void DoorHighlight_CopiesTheLower55To160Rows()
    {
        // game_mainmenu.cpp:449-454: Blit( highlightDoor, 0, 55, display, x, y + 55, width, height - 55 ).
        (int sourceX, int sourceY, int width, int height) = MainMenuLayout.DoorHighlightSource(100, 160);
        Assert.Equal(0, sourceX);
        Assert.Equal(55, sourceY);
        Assert.Equal(100, width);
        Assert.Equal(105, height);
    }

    [Fact]
    public void LanternDelay_Is250Milliseconds()
    {
        // game_delays.cpp:99: setDelay( DelayType::MAIN_MENU_DELAY, 250 ).
        Assert.Equal(250, MainMenuLayout.LanternDelayMs);
        Assert.Equal(39, MainMenuLayout.LanternFrameCount);
        Assert.Equal(4, MainMenuLayout.SignFrameCount);
    }
}
