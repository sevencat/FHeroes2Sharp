using System.Globalization;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Audio;
using FHeroes2.UI.Buttons;
using CoreAudio = FHeroes2.Core.Audio.Audio;
using CoreMusic = FHeroes2.Core.Audio.Music;
using CoreMixer = FHeroes2.Core.Audio.Mixer;

namespace FHeroes2.UI.Dialogs;

/// <summary>
/// The audio settings dialog, a port of fheroes2 <c>src/fheroes2/dialog/dialog_audio.cpp</c>:
/// <c>drawDialog</c> (lines 52-108), <c>Dialog::openAudioSettingsDialog</c> layout (110-191) and
/// the option state transitions (193-258).
/// </summary>
/// <remarks>
/// Only the drawing and the state-change functions are ported here (like the other dialog ports
/// of the port); <c>LocalEvent</c>'s interactive loop is driven by the caller.
/// </remarks>
public static class AudioSettingsDialog
{
    /// <summary>dialog_audio.cpp:118: <c>StandardWindow background( 289, 272, true, display )</c>.</summary>
    public const int WindowWidth = 289;
    public const int WindowHeight = 272;

    /// <summary>dialog_audio.cpp:128: <c>buttonOk</c> offset <c>{ 0, 11 }</c> at BOTTOM_CENTER.</summary>
    public static readonly Point OkButtonOffset = new(0, 11);

    /// <summary>dialog_audio.cpp:133-135: <c>optionOffset( windowRoi.x + 53, windowRoi.y + 31 )</c>, step <c>(118, 110)</c>.</summary>
    public const int OptionOffsetX = 53;
    public const int OptionOffsetY = 31;
    public const int OptionStepX = 118;
    public const int OptionStepY = 110;

    /// <summary>The option rows of <c>drawDialog</c> (dialog_audio.cpp:52-108).</summary>
    public enum AudioOption
    {
        None,
        MusicVolume,
        SoundVolume,
        MusicType,
        Audio3D,
        Okay,
    }

    /// <summary>The geometry produced by <see cref="ComputeLayout(int, int)"/>.</summary>
    public sealed class AudioDialogLayout
    {
        public Rect ActiveArea { get; init; }

        public Rect WindowArea { get; init; }

        public Rect TotalArea { get; init; }

        public Rect MusicVolumeRoi { get; init; }

        public Rect SoundVolumeRoi { get; init; }

        public Rect MusicTypeRoi { get; init; }

        public Rect Audio3DRoi { get; init; }

        public Button? ButtonOk { get; init; }
    }

    /// <summary>
    /// dialog_audio.cpp:118-146: the standard window (289x272) centered on the display and the
    /// four option rectangles at (53,31), (171,31), (53,141) and (171,141) inside its active area.
    /// </summary>
    public static AudioDialogLayout ComputeLayout(int displayWidth, int displayHeight)
    {
        int x = (displayWidth - WindowWidth) / 2;
        int y = (displayHeight - WindowHeight) / 2;
        return ComputeLayoutAt(x, y);
    }

    public static AudioDialogLayout ComputeLayoutAt(int x, int y)
    {
        Rect activeArea = new(x, y, WindowWidth, WindowHeight);
        Rect windowArea = new(x - StandardWindow.BorderWidthPx, y - StandardWindow.BorderWidthPx, WindowWidth + (2 * StandardWindow.BorderWidthPx), WindowHeight + (2 * StandardWindow.BorderWidthPx));
        Rect totalArea = new(windowArea.X - StandardWindow.BorderWidthPx, windowArea.Y, windowArea.Width + StandardWindow.BorderWidthPx, windowArea.Height + StandardWindow.BorderWidthPx);

        int optionX = x + OptionOffsetX;
        int optionY = y + OptionOffsetY;
        int size = UiOptionLayout.OptionIconSize;

        return new AudioDialogLayout
        {
            ActiveArea = activeArea,
            WindowArea = windowArea,
            TotalArea = totalArea,
            MusicVolumeRoi = new Rect(optionX, optionY, size, size),
            SoundVolumeRoi = new Rect(optionX + OptionStepX, optionY, size, size),
            MusicTypeRoi = new Rect(optionX, optionY + OptionStepY, size, size),
            Audio3DRoi = new Rect(optionX + OptionStepX, optionY + OptionStepY, size, size),
        };
    }

    /// <summary>
    /// First frame of <c>Dialog::openAudioSettingsDialog</c> (dialog_audio.cpp:110-191): the
    /// StandardWindow, the OK button and <c>drawDialog</c>.
    /// </summary>
    public static AudioDialogLayout DrawDialog(IcnAssets assets, Sprite display, Settings settings)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(settings);

        AudioDialogLayout layout = ComputeLayout(display.Width, display.Height);

        StandardWindow background = new(assets, layout.ActiveArea.X, layout.ActiveArea.Y, WindowWidth, WindowHeight, true, display);

        bool isEvilInterface = settings.IsEvilInterfaceEnabled();
        Button buttonOk = new(assets);
        string buttonOkIcnId = isEvilInterface ? IcnFiles.ButtonSmallOkayEvil : IcnFiles.ButtonSmallOkayGood;
        background.RenderButton(buttonOk, buttonOkIcnId, 0, 1, OkButtonOffset, StandardWindow.Padding.BottomCenter);

        DrawOptions(assets, display, settings, layout);

        return new AudioDialogLayout
        {
            ActiveArea = layout.ActiveArea,
            WindowArea = layout.WindowArea,
            TotalArea = layout.TotalArea,
            MusicVolumeRoi = layout.MusicVolumeRoi,
            SoundVolumeRoi = layout.SoundVolumeRoi,
            MusicTypeRoi = layout.MusicTypeRoi,
            Audio3DRoi = layout.Audio3DRoi,
            ButtonOk = buttonOk,
        };
    }

    /// <summary>dialog_audio.cpp:52-108 <c>drawDialog</c>.</summary>
    public static void DrawOptions(IcnAssets assets, Sprite display, Settings settings, AudioDialogLayout layout)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(settings);

        // Music volume.
        bool isMusicOn = CoreAudio.IsValid() && settings.MusicVolume() > 0;
        Sprite musicVolumeIcon = assets.GetImage(IcnFiles.Spanel, isMusicOn ? 1 : 0);
        string value = isMusicOn ? settings.MusicVolume().ToString(CultureInfo.InvariantCulture) : UiText.Translate("off");
        UiOptionItem.DrawOption(assets, display, layout.MusicVolumeRoi, musicVolumeIcon, UiText.Translate("Music"), value, UiOptionTextWidth.TwoElementsRow);

        // Sound volume.
        bool isAudioOn = CoreAudio.IsValid() && settings.SoundVolume() > 0;
        Sprite soundVolumeOption = assets.GetImage(IcnFiles.Spanel, isAudioOn ? 3 : 2);
        value = isAudioOn ? settings.SoundVolume().ToString(CultureInfo.InvariantCulture) : UiText.Translate("off");
        UiOptionItem.DrawOption(assets, display, layout.SoundVolumeRoi, soundVolumeOption, UiText.Translate("Effects"), value, UiOptionTextWidth.TwoElementsRow);

        // Music Type.
        MusicSource musicType = settings.MusicType();
        Sprite musicTypeIcon = assets.GetImage(IcnFiles.Spanel, musicType == MusicSource.External ? 11 : 10);
        value = musicType switch
        {
            MusicSource.MidiOriginal => UiText.Translate("MIDI"),
            MusicSource.MidiExpansion => UiText.Translate("MIDI Expansion"),
            MusicSource.External => UiText.Translate("External"),
            _ => string.Empty,
        };
        UiOptionItem.DrawOption(assets, display, layout.MusicTypeRoi, musicTypeIcon, UiText.Translate("Music Type"), value, UiOptionTextWidth.TwoElementsRow);

        // 3D Audio.
        bool is3DAudioEnabled = settings.Is3DAudioEnabled();
        Sprite interfaceStateIcon = assets.GetImage(IcnFiles.Spanel, is3DAudioEnabled ? 11 : 10);
        value = is3DAudioEnabled ? UiText.Translate("On") : UiText.Translate("Off");
        UiOptionItem.DrawOption(assets, display, layout.Audio3DRoi, interfaceStateIcon, UiText.Translate("3D Audio"), value, UiOptionTextWidth.TwoElementsRow);
    }

    /// <summary>The ROI hit test of the four option rows and the OK button (dialog_audio.cpp:193-258).</summary>
    public static AudioOption HitTest(AudioDialogLayout layout, Point point)
    {
        if (layout.MusicVolumeRoi.Contains(point))
        {
            return AudioOption.MusicVolume;
        }

        if (layout.SoundVolumeRoi.Contains(point))
        {
            return AudioOption.SoundVolume;
        }

        if (layout.MusicTypeRoi.Contains(point))
        {
            return AudioOption.MusicType;
        }

        if (layout.Audio3DRoi.Contains(point))
        {
            return AudioOption.Audio3D;
        }

        if (layout.ButtonOk is not null && layout.ButtonOk.Area.Contains(point))
        {
            return AudioOption.Okay;
        }

        return AudioOption.None;
    }

    /// <summary>
    /// The left-click state transition of <c>openAudioSettingsDialog</c> (dialog_audio.cpp:193-235).
    /// Returns true when the settings changed (the caller has to save the configuration / redraw).
    /// </summary>
    public static bool ClickOption(Settings settings, AudioOption option, bool fromAdventureMap = false)
    {
        ArgumentNullException.ThrowIfNull(settings);

        switch (option)
        {
            case AudioOption.MusicVolume:
                if (!CoreAudio.IsValid())
                {
                    return false;
                }

                settings.SetMusicVolume((settings.MusicVolume() + 1) % 11);
                CoreMusic.SetVolume(100 * settings.MusicVolume() / 10);
                return true;

            case AudioOption.SoundVolume:
                if (!CoreAudio.IsValid())
                {
                    return false;
                }

                settings.SetSoundVolume((settings.SoundVolume() + 1) % 11);
                CoreMixer.SetVolume(100 * settings.SoundVolume() / 10);
                return true;

            case AudioOption.MusicType:
            {
                int type = (int)settings.MusicType() + 1;

                // If there's no expansion files we skip this option.
                if (type == (int)MusicSource.MidiExpansion && !settings.IsPriceOfLoyaltySupported())
                {
                    ++type;
                }

                settings.SetMusicType(type > (int)MusicSource.External ? 0 : type);

                AudioManager.PlayCurrentMusic();
                return true;
            }

            case AudioOption.Audio3D:
                settings.Set3DAudio(!settings.Is3DAudioEnabled());

                if (fromAdventureMap)
                {
                    // TODO(M4): Game::EnvironmentSoundMixer() updates the adventure map ambient loop
                    // sounds; the adventure map audio mixer is not ported yet.
                }

                return true;

            default:
                return false;
        }
    }

    /// <summary>Left-click at a screen position (HitTest + ClickOption).</summary>
    public static bool ClickAt(AudioDialogLayout layout, Settings settings, Point point, bool fromAdventureMap = false) =>
        ClickOption(settings, HitTest(layout, point), fromAdventureMap);

    /// <summary>dialog_audio.cpp:197-222: mouse wheel on the music volume ROI (up = +1, down = -1).</summary>
    public static bool AdjustMusicVolume(Settings settings, int delta)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!CoreAudio.IsValid() || delta == 0)
        {
            return false;
        }

        settings.SetMusicVolume(settings.MusicVolume() + delta);
        CoreMusic.SetVolume(100 * settings.MusicVolume() / 10);
        return true;
    }

    /// <summary>dialog_audio.cpp:224-247: mouse wheel on the sound volume ROI (up = +1, down = -1).</summary>
    public static bool AdjustSoundVolume(Settings settings, int delta)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!CoreAudio.IsValid() || delta == 0)
        {
            return false;
        }

        settings.SetSoundVolume(settings.SoundVolume() + delta);
        CoreMixer.SetVolume(100 * settings.SoundVolume() / 10);
        return true;
    }

    /// <summary>dialog_audio.cpp:249-277: right-click help text per option (title, body).</summary>
    public static (string Title, string Body)? GetContextHelp(AudioDialogLayout layout, Point point)
    {
        AudioOption option = HitTest(layout, point);
        return option switch
        {
            AudioOption.MusicVolume => (UiText.Translate("Music"), UiText.Translate("Toggle ambient music level.")),
            AudioOption.SoundVolume => (UiText.Translate("Effects"), UiText.Translate("Toggle foreground sounds level.")),
            AudioOption.MusicType => (UiText.Translate("Music Type"), UiText.Translate("Change the type of music.")),
            AudioOption.Audio3D => (UiText.Translate("3D Audio"), UiText.Translate("Toggle the 3D effect of foreground sounds.")),
            AudioOption.Okay => (UiText.Translate("Okay"), UiText.Translate("Exit this menu.")),
            _ => null,
        };
    }
}
