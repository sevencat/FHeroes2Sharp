using FHeroes2.Assets;
using FHeroes2.Assets.Fonts;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M10.2 tests for <c>Video::ShowVideo</c> and <c>Video::Subtitle</c> (game_video.cpp): playback
/// pacing, skip input, palette updates and subtitle contour drawing with a headless video host.
/// </summary>
public sealed class VideoPlaybackTests
{
    private sealed class RecordingHost : IVideoHost
    {
        private readonly string[] _roots;
        public readonly List<byte[]> Palettes = [];
        public readonly List<int> FrameSizes = [];
        public byte[]? LastFrame;
        public bool BeginCalled;
        public bool EndCalled;
        public int HandleEventsCalls;
        public int SkipAfterPresents = int.MaxValue;

        public RecordingHost(params string[] roots)
        {
            _roots = roots;
        }

        public Size DisplaySize => new(640, 480);

        public IReadOnlyList<string>? GetRootDirectories() => _roots;

        public void BeginVideo() => BeginCalled = true;

        public void PresentFrame(Sprite display, byte[] palette, Rect dirtyRoi)
        {
            _ = dirtyRoi;
            Palettes.Add((byte[])palette.Clone());
            FrameSizes.Add(display.Width * display.Height);
            LastFrame = (byte[])display.Image.Pixels.Clone();
        }

        public bool HandleEvents(out bool skipRequested, out bool quitRequested)
        {
            ++HandleEventsCalls;
            quitRequested = false;
            skipRequested = Palettes.Count >= SkipAfterPresents;
            return true;
        }

        public void Sleep(int milliseconds) => _ = milliseconds;

        public void EndVideo() => EndCalled = true;
    }

    [Fact]
    public void ShowVideo_PlaysSmallLogoToCompletion()
    {
        string? root = FindGameRoot();
        if (root is null)
        {
            return;
        }

        RecordingHost host = new(root);

        bool result = Video.ShowVideo([new Video.VideoInfo("Nwclogo.smk", Video.VideoControl.PLAY_CUTSCENE)], host: host);

        Assert.True(result);
        Assert.True(host.BeginCalled);
        Assert.True(host.EndCalled);
        Assert.True(host.Palettes.Count >= 1);
        Assert.All(host.Palettes, palette => Assert.Equal(256 * 3, palette.Length));
        Assert.NotNull(host.LastFrame);
        Assert.Equal(640 * 480, host.LastFrame!.Length);
    }

    [Fact]
    public void ShowVideo_CanBeSkippedByInput()
    {
        string? source = FindDataVideo("Ivypol.smk");
        if (source is null)
        {
            return;
        }

        string tempRoot = Path.Combine(Path.GetTempPath(), $"fh2-video-{Guid.NewGuid():N}");
        string dataDir = Path.Combine(tempRoot, "data");
        Directory.CreateDirectory(dataDir);
        File.Copy(source, Path.Combine(dataDir, "Ivypol.smk"));
        try
        {
            RecordingHost host = new(tempRoot) { SkipAfterPresents = 3 };

            bool result = Video.ShowVideo([new Video.VideoInfo("Ivypol.smk", Video.VideoControl.PLAY_CUTSCENE)], host: host);

            Assert.True(result);
            Assert.True(host.BeginCalled);
            Assert.True(host.EndCalled);
            Assert.Equal(3, host.Palettes.Count);
            Assert.All(host.Palettes, palette => Assert.Equal(256 * 3, palette.Length));
            Assert.NotNull(host.LastFrame);
            Assert.True(host.LastFrame!.AsSpan().ContainsAnyExcept((byte)0));
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void ShowVideo_ReturnsFalseForMissingVideoAndEmptyInput()
    {
        RecordingHost host = new(Path.GetTempPath());

        Assert.False(Video.ShowVideo([], host: host));
        Assert.False(Video.ShowVideo([new Video.VideoInfo("NOPE.SMK", Video.VideoControl.PLAY_CUTSCENE)], host: host));
        Assert.False(Video.ShowVideo([new Video.VideoInfo(string.Empty, Video.VideoControl.PLAY_CUTSCENE)], host: host));
        Assert.False(Video.ShowVideo([new Video.VideoInfo("NOPE.SMK", Video.VideoControl.PLAY_NONE)], host: host));
        Assert.False(Video.ShowVideo([new Video.VideoInfo("NWCLOGO.SMK", Video.VideoControl.PLAY_CUTSCENE)]));
    }

    [Fact]
    public void Subtitle_GeneratesContourImageAndRendersIntoTheFrame()
    {
        string? archive = FindArchive();
        if (archive is null)
        {
            return;
        }

        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
        if (bundle is null)
        {
            return;
        }

        IcnAssets assets = new(bundle);
        DialogText text = new(assets, "Congratulations!", FontType.NormalWhite);

        Subtitle subtitle = new(text, 5000, uint.MaxValue, new Point(475, 110), 140);

        Assert.True(subtitle.Image.Width > 1);
        Assert.True(subtitle.Image.Height > 1);
        Assert.Equal(475 - (subtitle.Image.Width / 2), subtitle.Position.X);
        Assert.Equal(110, subtitle.Position.Y);
        Assert.False(subtitle.NeedRender(4999));
        Assert.True(subtitle.NeedRender(5000));
        Assert.True(subtitle.NeedRender(uint.MaxValue - 1));

        // Default position: bottom center of the 640x480 screen.
        Subtitle bottom = new(text, 0, 100);
        Assert.Equal((640 - bottom.Image.Width) / 2, bottom.Position.X);
        Assert.Equal(480 - bottom.Image.Height, bottom.Position.Y);
        Assert.True(bottom.NeedRender(0));
        Assert.False(bottom.NeedRender(100));

        Sprite display = new(640, 480);
        display.DisableTransformLayer();
        ImageOps.FillSprite(display, 0);
        subtitle.Render(display, new Rect(0, 0, 640, 480));
        Assert.True(display.Image.Pixels.AsSpan().ContainsAnyExcept((byte)0));
    }

    private static string? FindGameRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static string? FindDataVideo(string fileName)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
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
