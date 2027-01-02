using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The game settings dialog of the main menu, the equivalent of
/// <c>src/fheroes2/dialog/dialog_game_settings.cpp</c> (showConfigurationWindow 51-190 and
/// openGameSettings 192-267).
/// </summary>
/// <remarks>
/// <para>
/// The window is a <see cref="StandardWindow"/> of width 289 and height
/// <c>optionsStepY * 3 + 52</c> (optionsStepY is <see cref="UiOptionLayout.OptionsStepY"/>); the OK
/// button sits at the bottom centre with offset {0, 11} (dialog_game_settings.cpp:84-93). The
/// seven option rows are placed at the ROIs of dialog_game_settings.cpp:65-78 and drawn by the
/// <see cref="UiOptionItem"/> functions in the order of <c>drawOptions</c>
/// (dialog_game_settings.cpp:105-114).
/// </para>
/// <para>
/// The interactive loop (LocalEvent) is not ported here; <see cref="ShowConfigurationWindowState"/>
/// provides the same layout arithmetic as a pure function so that tests can compare the rendered
/// 640x480 frame with the reference exporter (tools/scripts/CompareSettingsWithReference.ps1).
/// </para>
/// </remarks>
public static class GameSettingsDialog
{
    /// <summary>The width of the configuration window (dialog_game_settings.cpp:84).</summary>
    public const int WindowWidth = 289;

    /// <summary>The height of the configuration window: <c>optionsStepY * 3 + 52</c> (dialog_game_settings.cpp:84).</summary>
    public const int WindowHeight = (UiOptionLayout.OptionsStepY * 3) + 52;

    /// <summary>The OK button offset (dialog_game_settings.cpp:93): <c>{ 0, 11 }</c> at BOTTOM_CENTER.</summary>
    public static readonly Point OkButtonOffset = new(0, 11);

    /// <summary><c>languageRoi</c> (dialog_game_settings.cpp:65).</summary>
    public static readonly Rect LanguageRoi = new(UiOptionLayout.ThreeOptionsOffsetX, UiOptionLayout.OptionsOffsetY, UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary><c>graphicsRoi</c> (dialog_game_settings.cpp:66-67).</summary>
    public static readonly Rect GraphicsRoi = new(UiOptionLayout.ThreeOptionsOffsetX + UiOptionLayout.ThreeOptionsStepX, UiOptionLayout.OptionsOffsetY, UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary><c>audioRoi</c> (dialog_game_settings.cpp:68-69).</summary>
    public static readonly Rect AudioRoi = new(UiOptionLayout.ThreeOptionsOffsetX + (UiOptionLayout.ThreeOptionsStepX * 2), UiOptionLayout.OptionsOffsetY, UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary><c>hotKeyRoi</c> (dialog_game_settings.cpp:71).</summary>
    public static readonly Rect HotKeyRoi = new(UiOptionLayout.TwoOptionsOffsetX, UiOptionLayout.OptionsOffsetY + UiOptionLayout.OptionsStepY, UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary><c>cursorTypeRoi</c> (dialog_game_settings.cpp:72-73).</summary>
    public static readonly Rect CursorTypeRoi = new(UiOptionLayout.TwoOptionsOffsetX + UiOptionLayout.TwoOptionsStepX, UiOptionLayout.OptionsOffsetY + UiOptionLayout.OptionsStepY, UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary><c>interfaceTypeRoi</c> (dialog_game_settings.cpp:75-76).</summary>
    public static readonly Rect InterfaceTypeRoi = new(UiOptionLayout.TwoOptionsOffsetX, UiOptionLayout.OptionsOffsetY + (UiOptionLayout.OptionsStepY * 2), UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary><c>textSupportModeRoi</c> (dialog_game_settings.cpp:77-78).</summary>
    public static readonly Rect TextSupportModeRoi = new(UiOptionLayout.TwoOptionsOffsetX + UiOptionLayout.TwoOptionsStepX, UiOptionLayout.OptionsOffsetY + (UiOptionLayout.OptionsStepY * 2), UiOptionLayout.OptionIconSize, UiOptionLayout.OptionIconSize);

    /// <summary>
    /// The <c>SelectedWindow</c> states of the settings dialog (dialog_game_settings.cpp:51-63).
    /// </summary>
    public enum SelectedWindow
    {
        Configuration,
        Language,
        Graphics,
        AudioSettings,
        HotKeys,
        CursorType,
        InterfaceType,
        TextSupportMode,
        UpdateSettings,
        Exit,
    }

    /// <summary>
    /// The geometry of the configuration window placed on the screen: the active area (the
    /// window interior the options are drawn in) and the window areas of the 7 option rows,
    /// obtained by adding the active area position to the ROIs (dialog_game_settings.cpp:97-103).
    /// </summary>
    public readonly record struct ConfigurationLayout(Rect ActiveArea, Rect WindowArea, Rect TotalArea, Rect WindowLanguageRoi, Rect WindowGraphicsRoi, Rect WindowAudioRoi,
        Rect WindowHotKeyRoi, Rect WindowCursorTypeRoi, Rect WindowInterfaceTypeRoi, Rect WindowTextSupportModeRoi);

    /// <summary>
    /// <c>showConfigurationWindow()</c> layout part (dialog_game_settings.cpp:84-114): builds the
    /// StandardWindow for the given display size and computes the option ROIs from its active
    /// area.
    /// </summary>
    public static ConfigurationLayout ComputeLayout(int displayWidth, int displayHeight)
    {
        // StandardWindow( 289, optionsStepY * 3 + 52, true ) is centred on the display
        // (ui_window.cpp:107-120): x = ( width - 289 ) / 2, y = ( height - h ) / 2.
        int x = (displayWidth - WindowWidth) / 2;
        int y = (displayHeight - WindowHeight) / 2;
        return ComputeLayoutAt(x, y);
    }

    /// <summary>The same layout for an explicit active-area position (fh2_reference callback).</summary>
    public static ConfigurationLayout ComputeLayoutAt(int x, int y)
    {
        Rect activeArea = new(x, y, WindowWidth, WindowHeight);
        Rect windowArea = new(x - StandardWindow.BorderWidthPx, y - StandardWindow.BorderWidthPx, WindowWidth + (2 * StandardWindow.BorderWidthPx), WindowHeight + (2 * StandardWindow.BorderWidthPx));
        Rect totalArea = new(windowArea.X - StandardWindow.BorderWidthPx, windowArea.Y, windowArea.Width + StandardWindow.BorderWidthPx, windowArea.Height + StandardWindow.BorderWidthPx);
        Point pos = activeArea.Position;
        return new ConfigurationLayout(activeArea, windowArea, totalArea,
            LanguageRoi.Offset(pos.X, pos.Y), GraphicsRoi.Offset(pos.X, pos.Y), AudioRoi.Offset(pos.X, pos.Y), HotKeyRoi.Offset(pos.X, pos.Y),
            CursorTypeRoi.Offset(pos.X, pos.Y), InterfaceTypeRoi.Offset(pos.X, pos.Y), TextSupportModeRoi.Offset(pos.X, pos.Y));
    }

    /// <summary>
    /// Draws the configuration window content on <paramref name="display"/>:
    /// StandardWindow (289, optionsStepY*3+52, true), the OK button (BOTTOM_CENTER {0,11},
    /// BUTTON_SMALL_OKAY_GOOD/EVIL) and the 7 option rows in the order of <c>drawOptions</c>
    /// (dialog_game_settings.cpp:84-116). The window is the last thing drawn, so the whole canvas
    /// equals the reference export.
    /// </summary>
    public static ConfigurationLayout DrawConfigurationWindow(IcnAssets assets, Sprite display, Settings settings)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(settings);

        ConfigurationLayout layout = ComputeLayout(display.Width, display.Height);

        bool isEvilInterface = settings.IsEvilInterfaceEnabled();
        StandardWindow background = new(assets, layout.ActiveArea.X, layout.ActiveArea.Y, WindowWidth, WindowHeight, true, display);

        // dialog_game_settings.cpp:91-93: renderButton( buttonOk, BUTTON_SMALL_OKAY_GOOD/EVIL,
        // 0, 1, { 0, 11 }, BottomCenter ).
        Buttons.Button buttonOk = new(assets);
        string buttonOkIcnId = isEvilInterface ? IcnFiles.ButtonSmallOkayEvil : IcnFiles.ButtonSmallOkayGood;
        background.RenderButton(buttonOk, buttonOkIcnId, 0, 1, OkButtonOffset, StandardWindow.Padding.BottomCenter);

        DrawOptions(assets, display, settings, layout);

        return layout;
    }

    /// <summary>
    /// <c>drawOptions</c> (dialog_game_settings.cpp:105-114): the seven option rows in reference
    /// order with their text widths (three-elements rows for language/graphics/audio/text support,
    /// two-elements rows for hot keys/cursor/interface).
    /// </summary>
    public static void DrawOptions(IcnAssets assets, Sprite display, Settings settings, ConfigurationLayout layout)
    {
        UiOptionItem.DrawLanguage(assets, display, layout.WindowLanguageRoi, settings.GetGameLanguage(), UiOptionTextWidth.ThreeElementsRow);
        UiOptionItem.DrawGraphics(assets, display, layout.WindowGraphicsRoi, UiOptionTextWidth.ThreeElementsRow);
        UiOptionItem.DrawAudioOptions(assets, display, layout.WindowAudioRoi, UiOptionTextWidth.ThreeElementsRow);
        UiOptionItem.DrawHotKeyOptions(assets, display, layout.WindowHotKeyRoi, UiOptionTextWidth.TwoElementsRow);
        UiOptionItem.DrawCursorType(assets, display, layout.WindowCursorTypeRoi, settings.IsMonochromeCursorEnabled(), UiOptionTextWidth.TwoElementsRow);
        UiOptionItem.DrawInterfaceType(assets, display, layout.WindowInterfaceTypeRoi, settings.GetInterfaceType(), UiOptionTextWidth.TwoElementsRow);
        UiOptionItem.DrawTextSupportModeOptions(assets, display, layout.WindowTextSupportModeRoi, settings.IsTextSupportModeEnabled(), UiOptionTextWidth.ThreeElementsRow);
    }

    /// <summary>
    /// The state transition of <c>openGameSettings()</c> for a click on the option at
    /// <paramref name="clicked"/> (dialog_game_settings.cpp:129-149 and 207-260): maps the window
    /// ROI to the <see cref="SelectedWindow"/> state. Returns <see cref="SelectedWindow.Configuration"/>
    /// (no option was hit) when the point is not inside any of the seven ROIs.
    /// </summary>
    public static SelectedWindow HitTest(ConfigurationLayout layout, Point point)
    {
        if (layout.WindowLanguageRoi.Contains(point))
        {
            return SelectedWindow.Language;
        }

        if (layout.WindowGraphicsRoi.Contains(point))
        {
            return SelectedWindow.Graphics;
        }

        if (layout.WindowAudioRoi.Contains(point))
        {
            return SelectedWindow.AudioSettings;
        }

        if (layout.WindowHotKeyRoi.Contains(point))
        {
            return SelectedWindow.HotKeys;
        }

        if (layout.WindowCursorTypeRoi.Contains(point))
        {
            return SelectedWindow.CursorType;
        }

        if (layout.WindowInterfaceTypeRoi.Contains(point))
        {
            return SelectedWindow.InterfaceType;
        }

        if (layout.WindowTextSupportModeRoi.Contains(point))
        {
            return SelectedWindow.TextSupportMode;
        }

        return SelectedWindow.Configuration;
    }

    /// <summary>
    /// Applies the state transition to the settings (dialog_game_settings.cpp:242-256) for the
    /// non-dialog states. Returns true when the configuration must be saved.
    /// </summary>
    public static bool ApplyState(Settings settings, SelectedWindow state)
    {
        switch (state)
        {
            case SelectedWindow.CursorType:
                settings.SetMonochromeCursor(!settings.IsMonochromeCursorEnabled());
                return true;
            case SelectedWindow.TextSupportMode:
                settings.SetTextSupportMode(!settings.IsTextSupportModeEnabled());
                return true;
            case SelectedWindow.InterfaceType:
                settings.SwitchToNextInterfaceType();
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Routes a <see cref="SelectedWindow"/> value: <see cref="SelectedWindow.AudioSettings"/>
    /// opens <see cref="AudioSettingsDialog"/> (dialog_game_settings.cpp:235
    /// <c>saveConfiguration |= Dialog::openAudioSettingsDialog( false )</c>); the other states use
    /// <see cref="ApplyState"/>.
    /// </summary>
    public static bool HandleSelection(Settings settings, SelectedWindow state, IcnAssets? assets = null, Sprite? display = null, bool fromAdventureMap = false)
    {
        if (state == SelectedWindow.AudioSettings && assets is not null && display is not null)
        {
            AudioSettingsDialog.DrawDialog(assets, display, settings);
            _ = fromAdventureMap;
            return false;
        }

        return ApplyState(settings, state);
    }

    /// <summary>
    /// The right-click help overlay texts per option (dialog_game_settings.cpp:151-175):
    /// returns (title, body) or null when the point hits no option.
    /// </summary>
    public static (string Title, string Body)? GetContextHelp(ConfigurationLayout layout, Point point)
    {
        if (layout.WindowLanguageRoi.Contains(point))
        {
            return (UiText.Translate("Select Game Language"), UiText.Translate("Change the language of the game."));
        }

        if (layout.WindowGraphicsRoi.Contains(point))
        {
            return (UiText.Translate("Graphics"), UiText.Translate("Change the graphics settings of the game."));
        }

        if (layout.WindowAudioRoi.Contains(point))
        {
            return (UiText.Translate("Audio"), UiText.Translate("Change the audio settings of the game."));
        }

        if (layout.WindowHotKeyRoi.Contains(point))
        {
            return (UiText.Translate("Hot Keys"), UiText.Translate("Check and configure all the hot keys present in the game."));
        }

        if (layout.WindowCursorTypeRoi.Contains(point))
        {
            return (UiText.Translate("Mouse Cursor"), UiText.Translate("Toggle colored cursor on or off. This is only an aesthetic choice."));
        }

        if (layout.WindowInterfaceTypeRoi.Contains(point))
        {
            return (UiText.Translate("Interface Type"), UiText.Translate("Toggle the type of interface you want to use."));
        }

        if (layout.WindowTextSupportModeRoi.Contains(point))
        {
            return (UiText.Translate("Text Support"), UiText.Translate("Toggle text support mode to output extra information about windows and events in the game."));
        }

        return null;
    }
}
