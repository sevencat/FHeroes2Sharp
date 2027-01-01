using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Game;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;

namespace FHeroes2.UI.Tests;

/// <summary>
/// Unit tests for <see cref="GameSettingsDialog"/> (fheroes2
/// <c>src/fheroes2/dialog/dialog_game_settings.cpp</c>): the configuration window layout, the
/// option ROIs, the <c>SelectedWindow</c> state transitions and the right-click help texts.
/// </summary>
public sealed class GameSettingsDialogTests
{
    [Fact]
    public void ComputeLayout_CentersTheStandardWindowOn640x480()
    {
        // StandardWindow( 289, optionsStepY * 3 + 52, true ) on a 640x480 display:
        // x = (640 - 289) / 2 = 175, y = (480 - 382) / 2 = 49.
        GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(640, 480);

        Assert.Equal(new Rect(175, 49, 289, 382), layout.ActiveArea);
        Assert.Equal(new Rect(159, 33, 321, 414), layout.WindowArea);
        // ui_window.cpp:111: totalArea = ( windowArea.x - 16, windowArea.y, windowArea.width + 16, windowArea.height + 16 ).
        Assert.Equal(new Rect(143, 33, 337, 430), layout.TotalArea);
    }

    [Fact]
    public void OptionRois_AreTheReferenceOffsetsShiftedByTheActiveArea()
    {
        GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(640, 480);

        // dialog_game_settings.cpp:65-78: the ref ROIs + windowRoi.getPosition() (175, 49).
        Assert.Equal(new Rect(195, 80, 65, 65), layout.WindowLanguageRoi);
        Assert.Equal(new Rect(287, 80, 65, 65), layout.WindowGraphicsRoi);
        Assert.Equal(new Rect(379, 80, 65, 65), layout.WindowAudioRoi);
        Assert.Equal(new Rect(228, 190, 65, 65), layout.WindowHotKeyRoi);
        Assert.Equal(new Rect(346, 190, 65, 65), layout.WindowCursorTypeRoi);
        Assert.Equal(new Rect(228, 300, 65, 65), layout.WindowInterfaceTypeRoi);
        Assert.Equal(new Rect(346, 300, 65, 65), layout.WindowTextSupportModeRoi);
    }

    [Fact]
    public void HitTest_MapsTheOptionAreasToTheSelectedWindowStates()
    {
        GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(640, 480);

        Assert.Equal(GameSettingsDialog.SelectedWindow.Language, GameSettingsDialog.HitTest(layout, layout.WindowLanguageRoi.Center));
        Assert.Equal(GameSettingsDialog.SelectedWindow.Graphics, GameSettingsDialog.HitTest(layout, layout.WindowGraphicsRoi.Center));
        Assert.Equal(GameSettingsDialog.SelectedWindow.AudioSettings, GameSettingsDialog.HitTest(layout, layout.WindowAudioRoi.Center));
        Assert.Equal(GameSettingsDialog.SelectedWindow.HotKeys, GameSettingsDialog.HitTest(layout, layout.WindowHotKeyRoi.Center));
        Assert.Equal(GameSettingsDialog.SelectedWindow.CursorType, GameSettingsDialog.HitTest(layout, layout.WindowCursorTypeRoi.Center));
        Assert.Equal(GameSettingsDialog.SelectedWindow.InterfaceType, GameSettingsDialog.HitTest(layout, layout.WindowInterfaceTypeRoi.Center));
        Assert.Equal(GameSettingsDialog.SelectedWindow.TextSupportMode, GameSettingsDialog.HitTest(layout, layout.WindowTextSupportModeRoi.Center));

        // A point outside every ROI is not an option click.
        Assert.Equal(GameSettingsDialog.SelectedWindow.Configuration, GameSettingsDialog.HitTest(layout, new Point(5, 5)));
        Assert.Equal(GameSettingsDialog.SelectedWindow.Configuration, GameSettingsDialog.HitTest(layout, layout.ActiveArea.Center));
    }

    [Fact]
    public void HitTest_RespectsTheHalfOpenRightBottomEdges()
    {
        GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(640, 480);
        Rect roi = layout.WindowLanguageRoi;

        Assert.Equal(GameSettingsDialog.SelectedWindow.Language, GameSettingsDialog.HitTest(layout, new Point(roi.X, roi.Y)));
        Assert.Equal(GameSettingsDialog.SelectedWindow.Language, GameSettingsDialog.HitTest(layout, new Point(roi.Right - 1, roi.Bottom - 1)));
        Assert.Equal(GameSettingsDialog.SelectedWindow.Configuration, GameSettingsDialog.HitTest(layout, new Point(roi.Right, roi.Y)));
        Assert.Equal(GameSettingsDialog.SelectedWindow.Configuration, GameSettingsDialog.HitTest(layout, new Point(roi.X, roi.Bottom)));
    }

    [Fact]
    public void ApplyState_TogglesCursorAndTextSupportAndCyclesTheInterfaceType()
    {
        Settings settings = new();
        Assert.False(settings.IsMonochromeCursorEnabled());
        Assert.False(settings.IsTextSupportModeEnabled());
        Assert.Equal(InterfaceType.Good, settings.GetInterfaceType());

        // dialog_game_settings.cpp:242-256: CursorType toggles the monochrome cursor.
        Assert.True(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.CursorType));
        Assert.True(settings.IsMonochromeCursorEnabled());
        Assert.True(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.CursorType));
        Assert.False(settings.IsMonochromeCursorEnabled());

        // TextSupportMode toggles the text support mode.
        Assert.True(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.TextSupportMode));
        Assert.True(settings.IsTextSupportModeEnabled());

        // InterfaceType switches to the next interface type (Good -> Evil -> Dynamic -> Good).
        Assert.True(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.InterfaceType));
        Assert.Equal(InterfaceType.Evil, settings.GetInterfaceType());

        // The dialog-opening states do not change the settings directly.
        Assert.False(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.Language));
        Assert.False(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.Graphics));
        Assert.False(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.AudioSettings));
        Assert.False(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.HotKeys));
        Assert.False(GameSettingsDialog.ApplyState(settings, GameSettingsDialog.SelectedWindow.Configuration));
    }

    [Fact]
    public void GetContextHelp_ReturnsTheReferenceTexts()
    {
        GameSettingsDialog.ConfigurationLayout layout = GameSettingsDialog.ComputeLayout(640, 480);
        GameText previous = UiText.Current;
        UiText.Current = new();
        try
        {
            Assert.Equal(("Select Game Language", "Change the language of the game."), GameSettingsDialog.GetContextHelp(layout, layout.WindowLanguageRoi.Center));
            Assert.Equal(("Graphics", "Change the graphics settings of the game."), GameSettingsDialog.GetContextHelp(layout, layout.WindowGraphicsRoi.Center));
            Assert.Equal(("Audio", "Change the audio settings of the game."), GameSettingsDialog.GetContextHelp(layout, layout.WindowAudioRoi.Center));
            Assert.Equal(("Hot Keys", "Check and configure all the hot keys present in the game."), GameSettingsDialog.GetContextHelp(layout, layout.WindowHotKeyRoi.Center));
            Assert.Equal(("Mouse Cursor", "Toggle colored cursor on or off. This is only an aesthetic choice."), GameSettingsDialog.GetContextHelp(layout, layout.WindowCursorTypeRoi.Center));
            Assert.Equal(("Interface Type", "Toggle the type of interface you want to use."), GameSettingsDialog.GetContextHelp(layout, layout.WindowInterfaceTypeRoi.Center));
            Assert.Equal(("Text Support", "Toggle text support mode to output extra information about windows and events in the game."), GameSettingsDialog.GetContextHelp(layout, layout.WindowTextSupportModeRoi.Center));
            Assert.Null(GameSettingsDialog.GetContextHelp(layout, new Point(0, 0)));
        }
        finally
        {
            UiText.Current = previous;
        }
    }

    [Fact]
    public void WindowSize_ConstantsMatchTheReference()
    {
        Assert.Equal(289, GameSettingsDialog.WindowWidth);
        Assert.Equal((110 * 3) + 52, GameSettingsDialog.WindowHeight);
    }
}
