using System.Runtime.InteropServices;
using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Audio;
using FHeroes2.Game.Maps;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;
using CoreAudio = FHeroes2.Core.Audio.Audio;
using CoreAudioState = FHeroes2.Core.Audio.AudioState;

namespace FHeroes2.Game.Tests;

/// <summary>
/// dialog_audio.cpp interaction tests: changing music/sound volume, music type and 3D audio
/// updates the Settings and applies the volume immediately to SDL_mixer / SDL_music.
/// </summary>
[Collection("GlobalGameState")]
public sealed class AudioDialogTests
{
    private const uint SdlInitAudio = 0x00000010;

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_InitSubSystem(uint flags);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_QuitSubSystem(uint flags);

    [DllImport("SDL2_mixer", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Mix_Volume(int channel, int volume);

    [DllImport("SDL2_mixer", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Mix_VolumeMusic(int volume);

    [Fact]
    public void ClickOption_WithoutAudioDevice_DoesNotChangeVolumes()
    {
        Settings settings = Settings.Get();
        int previousSoundVolume = settings.SoundVolume();
        int previousMusicVolume = settings.MusicVolume();
        bool previous3D = settings.Is3DAudioEnabled();
        bool previousPol = settings.IsPriceOfLoyaltySupported();
        MusicSource previousMusicType = settings.MusicType();
        settings.SetMusicVolume(4);
        settings.SetSoundVolume(6);

        try
        {
            Assert.False(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicVolume));
            Assert.False(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.SoundVolume));
            Assert.Equal(4, settings.MusicVolume());
            Assert.Equal(6, settings.SoundVolume());

            // Music type and 3D audio do not require a valid audio device.
            settings.SetMusicType((int)MusicSource.MidiOriginal);
            settings.EnablePriceOfLoyaltySupport(false);
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicType));
            Assert.Equal(MusicSource.External, settings.MusicType()); // expansion skipped without PoL

            bool previous3DToggle = settings.Is3DAudioEnabled();
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.Audio3D));
            Assert.Equal(!previous3DToggle, settings.Is3DAudioEnabled());
            settings.Set3DAudio(previous3DToggle);
        }
        finally
        {
            settings.SetMusicVolume(previousMusicVolume);
            settings.SetSoundVolume(previousSoundVolume);
            settings.SetMusicType((int)previousMusicType);
            settings.Set3DAudio(previous3D);
            settings.EnablePriceOfLoyaltySupport(previousPol);
        }
    }

    [Fact]
    public void ClickOption_WithAudioDevice_AppliesVolumeImmediately()
    {
        string? archive = FindArchive();
        if (archive is null)
        {
            return;
        }

        if (SDL_InitSubSystem(SdlInitAudio) != 0)
        {
            return;
        }

        Settings settings = Settings.Get();
        int previousSoundVolume = settings.SoundVolume();
        int previousMusicVolume = settings.MusicVolume();
        MusicSource previousMusicType = settings.MusicType();
        bool previous3D = settings.Is3DAudioEnabled();
        bool previousPol = settings.IsPriceOfLoyaltySupported();
        try
        {
            settings.SetSoundVolume(5);
            settings.SetMusicVolume(5);
            settings.SetMusicType((int)MusicSource.MidiOriginal);
            settings.EnablePriceOfLoyaltySupport(false);

            CoreAudio.Init();
            if (!CoreAudio.IsValid())
            {
                return;
            }

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            using AudioManager.AudioInitializer initializer = new(bundle!.BaseArchivePath, bundle.ExpansionArchivePath ?? string.Empty, [], string.Empty);

            Assert.Equal(27, Mix_Volume(-1, -1));
            Assert.Equal(27, Mix_VolumeMusic(-1));

            // Left click wraps: 5 -> 6 (60% -> 38).
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicVolume));
            Assert.Equal(6, settings.MusicVolume());
            Assert.Equal(38, Mix_VolumeMusic(-1));

            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.SoundVolume));
            Assert.Equal(6, settings.SoundVolume());
            Assert.Equal(38, Mix_Volume(-1, -1));

            // Wheel up/down steps 6 -> 7 (100*7/10=70%) and 6 -> 5 (50%).
            Assert.True(AudioSettingsDialog.AdjustMusicVolume(settings, 1));
            Assert.Equal(7, settings.MusicVolume());
            Assert.Equal(CoreAudioState.NormalizeToSdlVolume(70), Mix_VolumeMusic(-1));

            Assert.True(AudioSettingsDialog.AdjustSoundVolume(settings, -1));
            Assert.Equal(5, settings.SoundVolume());
            Assert.Equal(CoreAudioState.NormalizeToSdlVolume(50), Mix_Volume(-1, -1));

            // Click wrap from 10 back to 0.
            settings.SetMusicVolume(10);
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicVolume));
            Assert.Equal(0, settings.MusicVolume());
            Assert.Equal(0, Mix_VolumeMusic(-1));

            // Music type cycle without expansion: MidiOriginal -> External -> MidiOriginal.
            settings.SetMusicType((int)MusicSource.MidiOriginal);
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicType));
            Assert.Equal(MusicSource.External, settings.MusicType());
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicType));
            Assert.Equal(MusicSource.MidiOriginal, settings.MusicType());

            // With expansion support: MidiOriginal -> MidiExpansion -> External -> MidiOriginal.
            settings.EnablePriceOfLoyaltySupport(true);
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicType));
            Assert.Equal(MusicSource.MidiExpansion, settings.MusicType());
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicType));
            Assert.Equal(MusicSource.External, settings.MusicType());
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.MusicType));
            Assert.Equal(MusicSource.MidiOriginal, settings.MusicType());

            // 3D audio toggle.
            settings.Set3DAudio(false);
            Assert.True(AudioSettingsDialog.ClickOption(settings, AudioSettingsDialog.AudioOption.Audio3D));
            Assert.True(settings.Is3DAudioEnabled());
        }
        finally
        {
            CoreAudio.Quit();
            SDL_QuitSubSystem(SdlInitAudio);
            settings.SetSoundVolume(previousSoundVolume);
            settings.SetMusicVolume(previousMusicVolume);
            settings.SetMusicType((int)previousMusicType);
            settings.Set3DAudio(previous3D);
            settings.EnablePriceOfLoyaltySupport(previousPol);
        }
    }

    private static string? FindArchive()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
