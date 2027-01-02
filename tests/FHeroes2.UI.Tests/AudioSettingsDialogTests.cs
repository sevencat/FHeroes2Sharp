using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.UI.Dialogs;

namespace FHeroes2.UI.Tests;

/// <summary>
/// dialog_audio.cpp (Dialog::openAudioSettingsDialog) layout, drawing and hit test tests.
/// </summary>
[Collection("GlobalUiState")]
public sealed class AudioSettingsDialogTests
{
    [Fact]
    public void Layout_MatchesTheReferenceGeometry()
    {
        AudioSettingsDialog.AudioDialogLayout layout = AudioSettingsDialog.ComputeLayout(640, 480);

        Assert.Equal(new Rect(175, 104, 289, 272), layout.ActiveArea);
        Assert.Equal(new Rect(159, 88, 321, 304), layout.WindowArea);
        Assert.Equal(new Rect(143, 88, 337, 320), layout.TotalArea);

        Assert.Equal(new Rect(228, 135, 65, 65), layout.MusicVolumeRoi);
        Assert.Equal(new Rect(346, 135, 65, 65), layout.SoundVolumeRoi);
        Assert.Equal(new Rect(228, 245, 65, 65), layout.MusicTypeRoi);
        Assert.Equal(new Rect(346, 245, 65, 65), layout.Audio3DRoi);

        Assert.Equal(AudioSettingsDialog.AudioOption.MusicVolume, AudioSettingsDialog.HitTest(layout, new Point(250, 150)));
        Assert.Equal(AudioSettingsDialog.AudioOption.SoundVolume, AudioSettingsDialog.HitTest(layout, new Point(370, 150)));
        Assert.Equal(AudioSettingsDialog.AudioOption.MusicType, AudioSettingsDialog.HitTest(layout, new Point(250, 260)));
        Assert.Equal(AudioSettingsDialog.AudioOption.Audio3D, AudioSettingsDialog.HitTest(layout, new Point(370, 260)));
        Assert.Equal(AudioSettingsDialog.AudioOption.None, AudioSettingsDialog.HitTest(layout, new Point(180, 110)));

        (string title, string body) = AudioSettingsDialog.GetContextHelp(layout, new Point(250, 150))!.Value;
        Assert.Equal("Music", title);
        Assert.Equal("Toggle ambient music level.", body);
        (title, body) = AudioSettingsDialog.GetContextHelp(layout, new Point(370, 150))!.Value;
        Assert.Equal("Effects", title);
        Assert.Equal("Toggle foreground sounds level.", body);
        (title, body) = AudioSettingsDialog.GetContextHelp(layout, new Point(250, 260))!.Value;
        Assert.Equal("Music Type", title);
        Assert.Equal("Change the type of music.", body);
        (title, body) = AudioSettingsDialog.GetContextHelp(layout, new Point(370, 260))!.Value;
        Assert.Equal("3D Audio", title);
        Assert.Equal("Toggle the 3D effect of foreground sounds.", body);
        Assert.Null(AudioSettingsDialog.GetContextHelp(layout, new Point(180, 110)));
    }

    [Fact]
    public void DrawDialog_RendersTheOptionsAndTheOkButton()
    {
        using AssetBundle? bundle = OpenArchive();
        if (bundle is null)
        {
            return;
        }

        GameText previousText = UiText.Current;
        UiText.Current = new GameText();
        try
        {
            IcnAssets assets = new(bundle);
            Sprite display = new(640, 480);
            display.DisableTransformLayer();
            ImageOps.FillSprite(display, 0);

            Settings settings = new(new GameText());
            settings.SetMusicVolume(4);
            settings.SetSoundVolume(6);
            settings.SetMusicType((int)MusicSource.MidiOriginal);
            settings.Set3DAudio(false);

            AudioSettingsDialog.AudioDialogLayout layout = AudioSettingsDialog.DrawDialog(assets, display, settings);

            Assert.NotNull(layout.ButtonOk);
            Assert.True(layout.ButtonOk!.IsVisible);
            Assert.True(display.Image.Pixels.AsSpan().ContainsAnyExcept((byte)0));
            Assert.Equal(AudioSettingsDialog.AudioOption.Okay, AudioSettingsDialog.HitTest(layout, layout.ButtonOk.Area.Center));

            // game dialog route: SelectedWindow.AudioSettings opens the audio dialog.
            Sprite routedDisplay = new(640, 480);
            routedDisplay.DisableTransformLayer();
            ImageOps.FillSprite(routedDisplay, 0);
            Assert.False(GameSettingsDialog.HandleSelection(settings, GameSettingsDialog.SelectedWindow.AudioSettings, assets, routedDisplay));
            Assert.True(routedDisplay.Image.Pixels.AsSpan().ContainsAnyExcept((byte)0));
        }
        finally
        {
            UiText.Current = previousText;
        }
    }

    private static AssetBundle? OpenArchive()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                AssetBundle? bundle = AssetBundle.OpenFromArchive(candidate);
                if (bundle is not null)
                {
                    byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
                    if (kbPal.Length == 768)
                    {
                        ImageOps.SetRgbGamePalette(kbPal);
                    }

                    return bundle;
                }
            }

            directory = directory.Parent;
        }

        return null;
    }
}
