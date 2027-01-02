using FHeroes2.Core.Audio;

namespace FHeroes2.Core.Tests;

/// <summary>
/// M10.1 tests for the pure parts of the audio engine: the SDL volume normalization
/// (<c>normalizeToSDLVolume</c>, audio.cpp:568-583) and the XMI to MIDI converter
/// (audio_xmi2mid.cpp:672-692).
/// </summary>
public sealed class AudioTests
{
    [Fact]
    public void NormalizeToSdlVolume_MatchesTheExponentialLaw()
    {
        Assert.Equal(0, AudioState.NormalizeToSdlVolume(0));
        Assert.Equal(3, AudioState.NormalizeToSdlVolume(10));
        Assert.Equal(7, AudioState.NormalizeToSdlVolume(20));
        Assert.Equal(9, AudioState.NormalizeToSdlVolume(25));
        Assert.Equal(27, AudioState.NormalizeToSdlVolume(50));
        Assert.Equal(60, AudioState.NormalizeToSdlVolume(75));

        // 100% and above is MIX_MAX_VOLUME * 50 / 53 = 120 (audio.cpp:576-579).
        Assert.Equal(120, AudioState.NormalizeToSdlVolume(100));
        Assert.Equal(120, AudioState.NormalizeToSdlVolume(150));
    }

    [Fact]
    public void Xmi2Mid_ConvertsADelayProgramChangeAndNoteSequence()
    {
        // delay 1, program change C0 05, delay 2, note on 90 3C 40 with duration 0x10, end of track.
        byte[] evnt = [0x01, 0xC0, 0x05, 0x02, 0x90, 0x3C, 0x40, 0x10, 0xFF, 0x2F, 0x00];
        byte[] xmi = BuildSingleTrackXmi(evnt);

        byte[] midi = Music.Xmi2Mid(xmi);

        // Expected: MThd(6) format 0 tracks 1 ppqn 60 + MTrk(15) with the note-off synthesized
        // by the XMI converter (audio_xmi2mid.cpp:509-525) and packed variable-length delays.
        // The converter does not advance the current time past the note duration, so the
        // end-of-track event (time 3) sorts before the synthesized note-off (time 19).
        byte[] expected =
        [
            0x4D, 0x54, 0x68, 0x64, 0x00, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00, 0x01, 0x00, 0x3C,
            0x4D, 0x54, 0x72, 0x6B, 0x00, 0x00, 0x00, 0x0F,
            0x01, 0xC0, 0x05,
            0x02, 0x90, 0x3C, 0x40,
            0x00, 0xFF, 0x2F, 0x00,
            0x10, 0x80, 0x3C, 0x7F,
        ];
        Assert.Equal(expected, midi);
    }

    [Fact]
    public void Xmi2Mid_ConvertsTempoMetaEventAndPpqn()
    {
        // delay 0, tempo meta FF 51 03 03 D0 90 (250000 us), delay 0, end of track.
        byte[] evnt = [0x00, 0xFF, 0x51, 0x03, 0x03, 0xD0, 0x90, 0x00, 0xFF, 0x2F, 0x00];
        byte[] xmi = BuildSingleTrackXmi(evnt);

        byte[] midi = Music.Xmi2Mid(xmi);

        // ppqn = trackTempo * 3 / 25000 = 250000 * 3 / 25000 = 30 (0x1E).
        byte[] expected =
        [
            0x4D, 0x54, 0x68, 0x64, 0x00, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00, 0x01, 0x00, 0x1E,
            0x4D, 0x54, 0x72, 0x6B, 0x00, 0x00, 0x00, 0x0B,
            0x00, 0xFF, 0x51, 0x03, 0x03, 0xD0, 0x90,
            0x00, 0xFF, 0x2F, 0x00,
        ];
        Assert.Equal(expected, midi);
    }

    [Fact]
    public void Xmi2Mid_RejectsMalformedInput()
    {
        Assert.Empty(Music.Xmi2Mid([]));
        Assert.Empty(Music.Xmi2Mid([0x00, 0x01, 0x02, 0x03]));
        Assert.Empty(Music.Xmi2Mid(BuildSingleTrackXmi([0x01, 0xC0, 0x05], trackCount: 2)));
    }

    private static byte[] BuildSingleTrackXmi(byte[] evnt, ushort trackCount = 1)
    {
        List<byte> data = [];
        // FORM:XDIR
        WriteTag(data, "FORM");
        WriteBE32(data, 0);
        WriteTag(data, "XDIR");
        // INFO chunk with the single sequence declaration.
        WriteTag(data, "INFO");
        WriteBE32(data, 2);
        data.Add((byte)trackCount);
        data.Add((byte)(trackCount >> 8));
        // CAT:XMID
        WriteTag(data, "CAT ");
        WriteBE32(data, 0);
        WriteTag(data, "XMID");
        // FORM:XMID
        WriteTag(data, "FORM");
        WriteBE32(data, 0);
        WriteTag(data, "XMID");
        // EVNT chunk is the last chunk and fills the rest of the file.
        WriteTag(data, "EVNT");
        WriteBE32(data, (uint)evnt.Length);
        data.AddRange(evnt);
        return [.. data];
    }

    private static void WriteTag(List<byte> output, string tag)
    {
        foreach (char c in tag)
        {
            output.Add((byte)c);
        }
    }

    private static void WriteBE32(List<byte> output, uint value)
    {
        output.Add((byte)(value >> 24));
        output.Add((byte)(value >> 16));
        output.Add((byte)(value >> 8));
        output.Add((byte)value);
    }
}
