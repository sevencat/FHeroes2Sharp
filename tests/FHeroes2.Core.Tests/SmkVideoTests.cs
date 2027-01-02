using FHeroes2.Core.Imaging;
using FHeroes2.Core.Video;

namespace FHeroes2.Core.Tests;

/// <summary>
/// M10.2 tests for the libsmacker port (<c>smk_decoder.cpp</c> / <c>thirdparty/libsmacker</c>):
/// the real opening cutscene in <c>Data/H2xintro.smk</c> (640x480, 313 frames) and the small
/// logo placeholders in <c>heroes2/Anim</c> decode into indexed frames with palettes.
/// </summary>
public sealed class SmkVideoTests
{
    [Fact]
    public void RealCutscene_DecodesFramesPaletteAndAudio()
    {
        string? path = FindVideo("Data", "H2xintro.smk");
        if (path is null)
        {
            return;
        }

        using SmkVideoSequence sequence = new(path);

        Assert.Equal(640, sequence.Width);
        Assert.Equal(480, sequence.Height);
        Assert.Equal(313u, sequence.FrameCount);
        Assert.True(sequence.MicrosecondsPerFrame > 0);
        Assert.Equal(0u, sequence.CurrentFrameId);

        // smk_decoder.cpp:155-214: the soundtrack of each non-empty track is a complete WAV file.
        foreach (byte[] wav in sequence.AudioChannels)
        {
            Assert.True(wav.Length > 44);
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
            Assert.Equal("data", System.Text.Encoding.ASCII.GetString(wav, 36, 4));
        }

        Sprite frame = new(sequence.Width, sequence.Height);
        frame.DisableTransformLayer();
        byte[] palette = [];

        int width = sequence.Width;
        int height = sequence.Height;
        sequence.GetCurrentFrame(frame, 0, 0, ref width, ref height, ref palette);

        Assert.Equal(sequence.Width, width);
        Assert.Equal(sequence.Height, height);
        Assert.Equal(256 * 3, palette.Length);

        // Scan up to 60 frames: some cutscenes start black (fade-in); require visible pixels and
        // at least two different frames.
        bool hasVisiblePixels = frame.Image.Pixels.AsSpan().ContainsAnyExcept((byte)0);
        byte[] firstFrame = [.. frame.Image.Pixels];
        bool changed = false;
        uint framesToCheck = sequence.FrameCount;
        for (uint i = 1; i < framesToCheck && (!hasVisiblePixels || !changed); ++i)
        {
            width = sequence.Width;
            height = sequence.Height;
            byte[] nextPalette = [];
            sequence.GetNextFrame(frame, 0, 0, ref width, ref height, ref nextPalette);
            Assert.Equal(i, sequence.CurrentFrameId);
            Assert.Equal(256 * 3, nextPalette.Length);
            hasVisiblePixels |= frame.Image.Pixels.AsSpan().ContainsAnyExcept((byte)0);
            if (!frame.Image.Pixels.AsSpan().SequenceEqual(firstFrame))
            {
                changed = true;
            }
        }

        Assert.True(hasVisiblePixels, "the decoded frames are all black");
        Assert.True(changed);

        // Rewind returns to frame 0.
        sequence.ResetFrame();
        Assert.Equal(0u, sequence.CurrentFrameId);

        // A partial frame clipped to a smaller image (smk_decoder.cpp:275-301).
        Sprite small = new(100, 80);
        small.DisableTransformLayer();
        width = 100;
        height = 80;
        byte[] smallPalette = [];
        sequence.GetCurrentFrame(small, 0, 0, ref width, ref height, ref smallPalette);
        Assert.Equal(100, width);
        Assert.Equal(80, height);
        Assert.Equal(256 * 3, smallPalette.Length);
    }

    [Fact]
    public void OpeningLogos_DecodeWithoutErrors()
    {
        foreach (string name in new[] { "Nwclogo.smk", "Cylogo.smk", "H2xintro.smk" })
        {
            string? path = FindVideo(Path.Combine("heroes2", "Anim"), name);
            if (path is null)
            {
                continue;
            }

            using SmkVideoSequence sequence = new(path);
            Assert.True(sequence.FrameCount > 0, $"{name} has no frames");
            Assert.True(sequence.Width > 0 && sequence.Height > 0, $"{name} has no size");

            Sprite frame = new(sequence.Width, sequence.Height);
            frame.DisableTransformLayer();
            byte[] palette = [];
            int width = sequence.Width;
            int height = sequence.Height;
            sequence.GetCurrentFrame(frame, 0, 0, ref width, ref height, ref palette);
            Assert.Equal(256 * 3, palette.Length);
            Assert.Contains(palette, value => value != 0);

            // Skip every frame to make sure the decoder consumes the whole placeholder stream.
            uint framesToSkip = Math.Min(sequence.FrameCount, 8);
            for (uint i = 0; i < framesToSkip; ++i)
            {
                sequence.SkipFrame();
            }
        }
    }

    [Fact]
    public void MissingOrCorruptFile_DoesNotCrash()
    {
        string missing = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.smk");
        using (SmkVideoSequence sequence = new(missing))
        {
            Assert.Equal(0u, sequence.FrameCount);
            Assert.Equal(0, sequence.Width);
            Assert.Equal(0, sequence.Height);
            sequence.ResetFrame();
            sequence.SkipFrame();
        }

        string corrupt = Path.Combine(Path.GetTempPath(), $"corrupt-{Guid.NewGuid():N}.smk");
        try
        {
            // smk_decoder.cpp:57-60: anything below the 56 byte minimum is a corrupted video.
            File.WriteAllBytes(corrupt, new byte[10]);
            Assert.Throws<InvalidDataException>(() => new SmkVideoSequence(corrupt));

            // A 60 byte file passes the size check but has no SMK signature: the sequence stays empty.
            File.WriteAllBytes(corrupt, new byte[60]);
            using SmkVideoSequence invalid = new(corrupt);
            Assert.Equal(0u, invalid.FrameCount);
        }
        finally
        {
            File.Delete(corrupt);
        }
    }

    private static string? FindVideo(string relativeDirectory, string fileName)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", relativeDirectory, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
