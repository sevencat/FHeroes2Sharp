using System.Diagnostics;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Core.Video;

/// <summary>
/// An Smacker video sequence decoded through libsmacker, the counterpart of
/// <c>SMKVideoSequence</c> (fheroes2 <c>src/engine/smk_decoder.h:35-102</c>,
/// <c>smk_decoder.cpp:64-325</c>).
/// </summary>
/// <remarks>
/// The constructor extracts the soundtrack of every audio track into complete WAV buffers
/// (8-bit/16-bit mono/stereo, raw or DPCM) and then rewinds the video to frame 0.
/// </remarks>
public sealed class SmkVideoSequence : IDisposable
{
    private const int AudioHeaderSize = 44;

    private readonly List<byte[]> _audioChannel = [];
    private readonly int _width;
    private readonly int _height;
    private readonly int _heightScaleFactor = 1;
    private readonly double _microsecondsPerFrame;
    private readonly uint _frameCount;
    private uint _currentFrameId;
    private SmkFile? _videoFile;

    /// <summary>smk_decoder.cpp:40-61 <c>verifyVideoFile</c>.</summary>
    private static void VerifyVideoFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            // Why are you trying to even play a file from an empty path?
            Debug.Assert(false);
            return;
        }

        if (!File.Exists(filePath))
        {
            return;
        }

        long fileSize = new FileInfo(filePath).Length;

        // According to https://wiki.multimedia.cx/index.php/Smacker the minimum size of a file
        // must be 56 bytes.
        if (fileSize < 56)
        {
            throw new InvalidDataException($"Video file {filePath} is being corrupted. Make sure that you own an official version of the game.");
        }
    }

    /// <summary><c>SMKVideoSequence::SMKVideoSequence</c> (smk_decoder.cpp:64-224).</summary>
    public SmkVideoSequence(string filePath)
    {
        VerifyVideoFile(filePath);

        _videoFile = SmkFile.OpenFile(filePath, SmkFile.SMK_MODE_MEMORY);
        if (_videoFile is null)
        {
            return;
        }

        const byte audioChannelCount = 7;

        byte trackMask = 0;
        byte[] channelsPerTrack = new byte[audioChannelCount];
        byte[] audioBitDepth = new byte[audioChannelCount];
        uint[] audioRate = new uint[audioChannelCount];
        List<byte>?[] soundBuffer = new List<byte>?[audioChannelCount];

        SmkFile videoFile = _videoFile;

        sbyte returnValue = videoFile.InfoAll(out _, out _frameCount, out _microsecondsPerFrame);
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_info_all() failed with error code: {(int)returnValue}");
        }

        returnValue = videoFile.InfoVideo(out uint width, out uint height, out byte scaledYMode);
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_info_video() failed with error code: {(int)returnValue}");
        }

        _heightScaleFactor = scaledYMode;

        if (_heightScaleFactor < 1)
        {
            // This is some corrupted video file. Let's still proceed with it.
            _heightScaleFactor = 1;
        }
        else if (_heightScaleFactor > 2)
        {
            // None of formats supports scaling more than 2.
            _heightScaleFactor = 2;
        }

        _width = (int)width;
        _height = (int)height * _heightScaleFactor;

        returnValue = videoFile.InfoAudio(out trackMask, channelsPerTrack, audioBitDepth, audioRate);
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_info_audio() failed with error code: {(int)returnValue}");
        }

        if (_microsecondsPerFrame < 1)
        {
            // Since the value is not set let's set a default value for 15 FPS.
            _microsecondsPerFrame = 1000000.0 / 15.0;
        }

        for (byte i = 0; i < audioChannelCount; ++i)
        {
            if ((trackMask & (1 << i)) != 0)
            {
                returnValue = videoFile.EnableAudio(i, 1);
                if (returnValue < 0)
                {
                    Diagnostics.GameLog.Error($"smk_enable_audio() failed with error code: {(int)returnValue}");
                }
            }
        }

        // Disable video reading.
        returnValue = videoFile.EnableVideo(0);
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_enable_video() failed with error code: {(int)returnValue}");
        }

        returnValue = videoFile.First();
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_first() failed with error code: {(int)returnValue}");
        }

        // Collect the audio of the first frame.
        CollectAudioFrame(videoFile, trackMask, soundBuffer);

        for (uint currentFrame = 1; currentFrame < _frameCount; ++currentFrame)
        {
            returnValue = videoFile.Next();
            if (returnValue < 0)
            {
                Diagnostics.GameLog.Error($"smk_next() failed with error code: {(int)returnValue}");
            }

            CollectAudioFrame(videoFile, trackMask, soundBuffer);
        }

        int channelCount = 0;
        for (int i = 0; i < soundBuffer.Length; ++i)
        {
            if (soundBuffer[i] is { Count: > 0 })
            {
                ++channelCount;
            }
        }

        // Compose the soundtrack.
        for (int i = 0; i < soundBuffer.Length; ++i)
        {
            List<byte>? buffer = soundBuffer[i];
            if (buffer is null || buffer.Count == 0)
            {
                continue;
            }

            byte[] wavData = [.. buffer];
            _audioChannel.Add(wavData);

            uint originalSize = (uint)(wavData.Length - AudioHeaderSize);

            // smk_decoder.cpp:197-212: the WAV header is written over the first 44 placeholder bytes.
            WriteLE32(wavData, 0, 0x46464952u); // RIFF marker ("RIFF")
            WriteLE32(wavData, 4, originalSize + 0x24u); // Total size minus the size of this and previous fields
            WriteLE32(wavData, 8, 0x45564157u); // File type header ("WAVE")
            WriteLE32(wavData, 12, 0x20746D66u); // Format sub-chunk marker ("fmt ")
            WriteLE32(wavData, 16, 0x10u); // Size of the format sub-chunk
            WriteLE16(wavData, 20, 0x01); // Audio format (1 for PCM)
            WriteLE16(wavData, 22, channelsPerTrack[i]); // Number of channels
            WriteLE32(wavData, 24, audioRate[i]); // Sample rate
            WriteLE32(wavData, 28, audioRate[i] * audioBitDepth[i] * channelsPerTrack[i] / 8); // Byte rate
            WriteLE16(wavData, 32, (ushort)(audioBitDepth[i] * channelsPerTrack[i] / 8)); // Block align
            WriteLE16(wavData, 34, audioBitDepth[i]); // Bits per sample
            WriteLE32(wavData, 36, 0x61746164u); // Data sub-chunk marker ("data")
            WriteLE32(wavData, 40, originalSize); // Size of the data sub-chunk
        }

        // Enable video reading.
        returnValue = videoFile.EnableVideo(1);
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_enable_video() failed with error code: {(int)returnValue}");
        }

        returnValue = videoFile.First();
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_first() failed with error code: {(int)returnValue}");
        }
    }

    private static void CollectAudioFrame(SmkFile videoFile, byte trackMask, List<byte>?[] soundBuffer)
    {
        for (byte i = 0; i < 7; ++i)
        {
            if ((trackMask & (1 << i)) != 0)
            {
                uint length = videoFile.GetAudioSize(i);
                if (length == 0)
                {
                    continue;
                }

                soundBuffer[i] ??= new List<byte>(AudioHeaderSize + (int)length);
                if (soundBuffer[i]!.Count == 0)
                {
                    for (int k = 0; k < AudioHeaderSize; ++k)
                    {
                        soundBuffer[i]!.Add(0);
                    }
                }

                byte[] data = videoFile.GetAudio(i);
                for (int k = 0; k < length; ++k)
                {
                    soundBuffer[i]!.Add(data[k]);
                }
            }
        }
    }

    private static void WriteLE16(byte[] buffer, int offset, ushort value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
    }

    private static void WriteLE32(byte[] buffer, int offset, uint value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
        buffer[offset + 2] = (byte)(value >> 16);
        buffer[offset + 3] = (byte)(value >> 24);
    }

    /// <summary><c>SMKVideoSequence::resetFrame</c> (smk_decoder.cpp:226-237).</summary>
    public void ResetFrame()
    {
        if (_videoFile is null)
        {
            return;
        }

        sbyte returnValue = _videoFile.First();
        if (returnValue < 0)
        {
            Diagnostics.GameLog.Error($"smk_first() failed with error code: {(int)returnValue}");
        }

        _currentFrameId = 0;
    }

    /// <summary>
    /// <c>SMKVideoSequence::getCurrentFrame</c> (smk_decoder.cpp:239-305). The input image must be
    /// resized to accommodate the frame, and it must be a single layer image as video frames
    /// shouldn't have any transform-related information. If the image is smaller than the frame
    /// then only a part of the frame will be drawn.
    /// </summary>
    public void GetCurrentFrame(Sprite image, int x, int y, ref int width, ref int height, ref byte[] palette)
    {
        if (_videoFile is null || image.Width <= 0 || image.Height <= 0 || x < 0 || y < 0 || x >= image.Width || y >= image.Height || !image.IsSingleLayer)
        {
            width = 0;
            height = 0;
            return;
        }

        byte[] data = _videoFile.GetVideo();
        byte[] paletteData = _videoFile.GetPalette();

        width = _width;
        height = _height;

        Debug.Assert(_heightScaleFactor == 1 || _heightScaleFactor == 2);
        Debug.Assert((_height % _heightScaleFactor) == 0);

        byte[] pixels = image.Image.Pixels;

        if (image.Width == _width && image.Height == _height && x == 0 && y == 0)
        {
            int size = _width * _height;

            if (_heightScaleFactor == 2)
            {
                Debug.Assert((height % _heightScaleFactor) == 0);

                int inY = 0;
                int outY = 0;
                int outYEnd = outY + (height * _width);

                for (; outY != outYEnd; outY += _heightScaleFactor * _width, inY += _width)
                {
                    Array.Copy(data, inY, pixels, outY, width);
                }
            }
            else
            {
                Array.Copy(data, 0, pixels, 0, size);
            }
        }
        else
        {
            if (x + width > image.Width)
            {
                width = image.Width - x;
            }

            if (y + height > image.Height)
            {
                height = image.Height - y;
            }

            int inY = 0;
            int imageWidth = image.Width;
            int outY = x + (y * imageWidth);
            int outYEnd = outY + ((height / _heightScaleFactor) * _heightScaleFactor * imageWidth);

            if (_heightScaleFactor == 2)
            {
                Debug.Assert((height % _heightScaleFactor) == 0);

                for (; outY != outYEnd; outY += _heightScaleFactor * imageWidth, inY += _width)
                {
                    Array.Copy(data, inY, pixels, outY, width);
                }
            }
            else
            {
                for (; outY != outYEnd; outY += imageWidth, inY += _width)
                {
                    Array.Copy(data, inY, pixels, outY, width);
                }
            }
        }

        if (palette is null || palette.Length != 256 * 3)
        {
            palette = new byte[256 * 3];
        }

        Array.Copy(paletteData, palette, 256 * 3);
    }

    /// <summary><c>SMKVideoSequence::getNextFrame</c> (smk_decoder.h:52-56).</summary>
    public void GetNextFrame(Sprite image, int x, int y, ref int width, ref int height, ref byte[] palette)
    {
        GetCurrentFrame(image, x, y, ref width, ref height, ref palette);
        SkipFrame();
    }

    /// <summary><c>SMKVideoSequence::skipFrame</c> (smk_decoder.cpp:307-315).</summary>
    public void SkipFrame()
    {
        ++_currentFrameId;
        if (_currentFrameId < _frameCount && _videoFile is not null)
        {
            sbyte returnValue = _videoFile.Next();
            if (returnValue < 0)
            {
                Diagnostics.GameLog.Error($"smk_next() failed with error code: {(int)returnValue}");
            }
        }
    }

    /// <summary><c>SMKVideoSequence::getCurrentPalette</c> (smk_decoder.cpp:317-325).</summary>
    public byte[] GetCurrentPalette()
    {
        Debug.Assert(_videoFile is not null);
        if (_videoFile is null)
        {
            return new byte[256 * 3];
        }

        byte[] paletteData = _videoFile.GetPalette();
        byte[] result = new byte[256 * 3];
        Array.Copy(paletteData, result, 256 * 3);
        return result;
    }

    /// <summary><c>getAudioChannels()</c> (smk_decoder.h:62-65).</summary>
    public IReadOnlyList<byte[]> AudioChannels => _audioChannel;

    /// <summary><c>width()</c> (smk_decoder.h:67-70).</summary>
    public int Width => _width;

    /// <summary><c>height()</c> (smk_decoder.h:72-75).</summary>
    public int Height => _height;

    /// <summary><c>microsecondsPerFrame()</c> (smk_decoder.h:77-80).</summary>
    public double MicrosecondsPerFrame => _microsecondsPerFrame;

    /// <summary><c>frameCount()</c> (smk_decoder.h:82-85).</summary>
    public uint FrameCount => _frameCount;

    /// <summary><c>getCurrentFrameId()</c> (smk_decoder.h:87-90).</summary>
    public uint CurrentFrameId => _currentFrameId;

    public void Dispose()
    {
        _videoFile?.Close();
        _videoFile = null;
    }
}
