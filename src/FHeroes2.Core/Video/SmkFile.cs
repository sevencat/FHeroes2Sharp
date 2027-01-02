using System.Diagnostics;
using FHeroes2.Core.Diagnostics;

namespace FHeroes2.Core.Video;

/// <summary>
/// A C# port of the bundled <c>thirdparty/libsmacker</c> Smacker video decoder
/// (fheroes2 <c>src/thirdparty/libsmacker/smacker.c:1-1834</c>, <c>smacker.h:1-103</c>).
/// </summary>
/// <remarks>
/// The reference library reads the file in <c>SMK_MODE_MEMORY</c> mode only for the game videos
/// (<c>smk_decoder.cpp:68</c>): the whole file is loaded into memory and every frame chunk is
/// pre-loaded during <c>smk_open_generic</c>. The port keeps the exact bitstream, Huffman tree,
/// palette, video and DPCM audio reconstruction logic; only the file I/O and the heap objects are
/// replaced by managed arrays.
/// </remarks>
internal sealed class SmkFile
{
    // smacker.h constants.
    public const sbyte SMK_DONE = 0x00;
    public const sbyte SMK_MORE = 0x01;
    public const sbyte SMK_LAST = 0x02;
    public const sbyte SMK_ERROR = -1;

    public const byte SMK_MODE_DISK = 0x00;
    public const byte SMK_MODE_MEMORY = 0x01;

    public const byte SMK_FLAG_Y_NONE = 0x00;
    public const byte SMK_FLAG_Y_INTERLACE = 0x01;
    public const byte SMK_FLAG_Y_DOUBLE = 0x02;

    // smacker.c tree processing order (lines 519-523).
    private const int SMK_TREE_MMAP = 0;
    private const int SMK_TREE_MCLR = 1;
    private const int SMK_TREE_FULL = 2;
    private const int SMK_TREE_TYPE = 3;

    private const ushort SMK_HUFF8_BRANCH = 0x8000;
    private const int SMK_HUFF8_LEAF_MASK = 0x7FFF;
    private const uint SMK_HUFF16_BRANCH = 0x80000000;
    private const uint SMK_HUFF16_CACHE = 0x40000000;
    private const int SMK_HUFF16_LEAF_MASK = 0x3FFFFFFF;

    /// <summary>smacker.c:55-145 <c>smk_bit_t</c> and its bitstream functions.</summary>
    private struct BitStream
    {
        private byte[] _buffer;
        private int _position;
        private int _end;
        private int _bitNumber;

        public readonly bool IsValid => _buffer is not null;

        public static BitStream Create(byte[] buffer, int offset, int size) => new()
        {
            _buffer = buffer,
            _position = offset,
            _end = offset + size,
            _bitNumber = 0,
        };

        /// <summary>smacker.c:72-95 <c>smk_bs_read_1</c>.</summary>
        public int Read1()
        {
            if (_position >= _end)
            {
                GameLog.Warn("libsmacker::smk_bs_read_1(): ERROR: bitstream exhausted.");
                return -1;
            }

            int ret = (_buffer[_position] >> _bitNumber) & 1;

            if (_bitNumber >= 7)
            {
                _position++;
                _bitNumber = 0;
            }
            else
            {
                _bitNumber++;
            }

            return ret;
        }

        /// <summary>smacker.c:97-122 <c>smk_bs_read_8</c>.</summary>
        public int Read8()
        {
            if (_position + (_bitNumber > 0 ? 1 : 0) >= _end)
            {
                GameLog.Warn("libsmacker::smk_bs_read_8(): ERROR: bitstream exhausted.");
                return -1;
            }

            if (_bitNumber != 0)
            {
                int ret = _buffer[_position] >> _bitNumber;
                _position++;
                return ret | ((_buffer[_position] << (8 - _bitNumber)) & 0xFF);
            }

            return _buffer[_position++];
        }
    }

    /// <summary>smacker.c:124-145 <c>smk_huff8_t</c>.</summary>
    private sealed class Huff8
    {
        public int Size;
        public readonly ushort[] Tree = new ushort[511];
    }

    /// <summary>smacker.c:273-283 <c>smk_huff16_t</c>.</summary>
    private sealed class Huff16
    {
        public uint[]? Tree;
        public int Size;
        public readonly ushort[] Cache = new ushort[3];
    }

    /// <summary>smacker.c:531-575 <c>smk_video_t</c>.</summary>
    private sealed class VideoState
    {
        public bool Enable;
        public uint W;
        public uint H;
        public byte YScaleMode;
        public char V;
        public readonly uint[] TreeSize = new uint[4];
        public readonly Huff16[] Trees = [new Huff16(), new Huff16(), new Huff16(), new Huff16()];
        public readonly byte[] Palette = new byte[256 * 3];
        public byte[] Frame = [];
    }

    /// <summary>smacker.c:577-606 <c>smk_audio_t</c>.</summary>
    private sealed class AudioState
    {
        public bool Exists;
        public bool Enable;
        public byte Channels;
        public byte BitDepth;
        public uint Rate;
        public uint MaxBuffer;
        public byte Compress;
        public byte[] Buffer = [];
        public uint BufferSize;
    }

    private readonly VideoState _video = new();
    private readonly AudioState[] _audio = [new AudioState(), new AudioState(), new AudioState(), new AudioState(), new AudioState(), new AudioState(), new AudioState()];

    private double _usf;
    private uint _f;
    private byte _ringFrame;
    private uint _curFrame;
    private uint[] _chunkSize = [];
    private byte[] _keyframe = [];
    private byte[] _frameType = [];
    private byte[][]? _chunkData;

    // smacker.c:417-436 smk_read_file / smk_read_memory helpers.
    private sealed class Reader
    {
        private readonly byte[] _data;
        private int _position;

        public Reader(byte[] data)
        {
            _data = data;
        }

        public int Remaining => _data.Length - _position;

        public bool Read(byte[] destination, int offset, int count)
        {
            if (count < 0 || count > Remaining)
            {
                GameLog.Error($"libsmacker::smk_read_memory(buf,{count}) - ERROR: Short read");
                return false;
            }

            Array.Copy(_data, _position, destination, offset, count);
            _position += count;
            return true;
        }

        public bool ReadByte(out byte value)
        {
            if (Remaining < 1)
            {
                GameLog.Error("libsmacker::smk_read_memory(buf,1) - ERROR: Short read");
                value = 0;
                return false;
            }

            value = _data[_position++];
            return true;
        }

        public bool ReadUInt32(out uint value) => ReadLittleEndian32(out value);

        private bool ReadLittleEndian32(out uint value)
        {
            if (Remaining < 4)
            {
                GameLog.Error("libsmacker::smk_read_memory(buf,4) - ERROR: Short read");
                value = 0;
                return false;
            }

            value = (uint)(_data[_position] | (_data[_position + 1] << 8) | (_data[_position + 2] << 16) | (_data[_position + 3] << 24));
            _position += 4;
            return true;
        }

        public bool ReadUInt32(out int value)
        {
            bool result = ReadLittleEndian32(out uint raw);
            value = unchecked((int)raw);
            return result;
        }
    }

    private SmkFile()
    {
    }

    /// <summary>smacker.c:860-918 <c>smk_open_memory</c> / <c>smk_open_file</c>.</summary>
    public static SmkFile? OpenMemory(byte[] buffer)
    {
        if (buffer is null)
        {
            GameLog.Error("libsmacker::smk_open_memory() - ERROR: buffer pointer is NULL");
            return null;
        }

        return OpenGeneric(buffer, SMK_MODE_MEMORY);
    }

    /// <summary>
    /// smacker.c:920-953 <c>smk_open_file</c>. The reference opens the file as a <c>FILE*</c>;
    /// all game videos use <c>SMK_MODE_MEMORY</c>, so the whole file is read and handed to the
    /// memory opener (the disk streaming chunks are preloaded the same way in the reference).
    /// </summary>
    public static SmkFile? OpenFile(string? filename, byte mode)
    {
        if (filename is null)
        {
            GameLog.Error("libsmacker::smk_open_file() - ERROR: filename is NULL");
            return null;
        }

        byte[] data;
        try
        {
            data = File.ReadAllBytes(filename);
        }
        catch (IOException)
        {
            GameLog.Warn($"libsmacker::smk_open_file({filename},{mode}) - ERROR: could not open file");
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            GameLog.Warn($"libsmacker::smk_open_file({filename},{mode}) - ERROR: could not open file");
            return null;
        }

        return OpenGeneric(data, SMK_MODE_MEMORY);
    }

    /// <summary>smacker.c:476-825 <c>smk_open_generic</c>.</summary>
    private static SmkFile? OpenGeneric(byte[] buffer, byte processMode)
    {
        SmkFile s = new();
        Reader reader = new(buffer);

        byte[] sig = new byte[4];
        if (!reader.Read(sig, 0, 3))
        {
            return null;
        }

        if (sig[0] != 'S' || sig[1] != 'M' || sig[2] != 'K')
        {
            GameLog.Error("libsmacker::smk_open_generic - ERROR: invalid SMKn signature");
            return null;
        }

        // Read .smk file version.
        if (!reader.ReadByte(out byte version))
        {
            return null;
        }

        char v = (char)version;
        if (v != '2' && v != '4')
        {
            GameLog.Warn($"libsmacker::smk_open_generic - Warning: invalid SMK version {(char)version} (expected: 2 or 4)");
            v = v < '4' ? '2' : '4';
        }

        s._video.V = v;

        // width, height, total num frames.
        if (!reader.ReadUInt32(out s._video.W) || !reader.ReadUInt32(out s._video.H) || !reader.ReadUInt32(out s._f))
        {
            return null;
        }

        // Frames per second calculation.
        if (!reader.ReadUInt32(out int tempL))
        {
            return null;
        }

        if (tempL > 0)
        {
            s._usf = tempL * 1000.0;
        }
        else if (tempL < 0)
        {
            s._usf = tempL * -10.0;
        }
        else
        {
            s._usf = 100000;
        }

        // Video flags follow.
        if (!reader.ReadUInt32(out uint tempU))
        {
            return null;
        }

        if ((tempU & 0x01) != 0)
        {
            s._ringFrame = 1;
        }

        if ((tempU & 0x02) != 0)
        {
            s._video.YScaleMode = SMK_FLAG_Y_DOUBLE;
        }

        if ((tempU & 0x04) != 0)
        {
            if (s._video.YScaleMode == SMK_FLAG_Y_DOUBLE)
            {
                GameLog.Warn("libsmacker::smk_open_generic - Warning: SMK file specifies both Y-Double AND Y-Interlace.");
            }

            s._video.YScaleMode = SMK_FLAG_Y_INTERLACE;
        }

        // Max buffer size for each audio track.
        for (int i = 0; i < 7; ++i)
        {
            if (!reader.ReadUInt32(out s._audio[i].MaxBuffer))
            {
                return null;
            }
        }

        // Read size of "hufftree chunk".
        if (!reader.ReadUInt32(out uint treeSize))
        {
            return null;
        }

        // "unpacked" sizes of each huff tree.
        for (int i = 0; i < 4; ++i)
        {
            if (!reader.ReadUInt32(out s._video.TreeSize[i]))
            {
                return null;
            }
        }

        // Read audio rate data.
        for (int i = 0; i < 7; ++i)
        {
            if (!reader.ReadUInt32(out tempU))
            {
                return null;
            }

            if ((tempU & 0x40000000) != 0)
            {
                s._audio[i].Exists = true;
                if (s._audio[i].MaxBuffer > int.MaxValue)
                {
                    GameLog.Error("libsmacker::smk_open_generic - ERROR: audio buffer is too large");
                    return null;
                }

                s._audio[i].Buffer = new byte[s._audio[i].MaxBuffer];

                if ((tempU & 0x80000000) != 0)
                {
                    s._audio[i].Compress = 1;
                }

                s._audio[i].BitDepth = (byte)(((tempU & 0x20000000) != 0) ? 16 : 8);
                s._audio[i].Channels = (byte)(((tempU & 0x10000000) != 0) ? 2 : 1);

                if ((tempU & 0x0C000000) != 0)
                {
                    GameLog.Warn($"libsmacker::smk_open_generic - Warning: audio track {i} is compressed with Bink (perceptual) Audio Codec: this is currently unsupported by libsmacker");
                    s._audio[i].Compress = 2;
                }

                s._audio[i].Rate = tempU & 0x00FFFFFF;
            }
        }

        // Skip over Dummy field.
        if (!reader.ReadUInt32(out tempU))
        {
            return null;
        }

        // FrameSizes and Keyframe marker are stored together.
        uint frameCount = s._f + s._ringFrame;
        if (frameCount > int.MaxValue / 4)
        {
            return null;
        }

        s._keyframe = new byte[frameCount];
        s._chunkSize = new uint[frameCount];

        for (uint i = 0; i < frameCount; ++i)
        {
            if (!reader.ReadUInt32(out s._chunkSize[i]))
            {
                return null;
            }

            if ((s._chunkSize[i] & 0x01) != 0)
            {
                s._keyframe[i] = 1;
            }

            // Bits 1 is used, but the purpose is unknown.
            s._chunkSize[i] &= 0xFFFFFFFC;
        }

        // Read FrameTypes.
        s._frameType = new byte[frameCount];
        for (uint i = 0; i < frameCount; ++i)
        {
            if (!reader.ReadByte(out s._frameType[i]))
            {
                return null;
            }
        }

        // HuffmanTrees: read and assemble into something parse-able at run-time.
        byte[] hufftreeChunk = new byte[treeSize];
        if (!reader.Read(hufftreeChunk, 0, (int)treeSize))
        {
            return null;
        }

        BitStream bs = BitStream.Create(hufftreeChunk, 0, (int)treeSize);

        // Create the four tables.
        for (int i = 0; i < 4; ++i)
        {
            if (!Huff16Build(s._video.Trees[i], ref bs, s._video.TreeSize[i]))
            {
                GameLog.Error($"libsmacker::smk_open_generic - ERROR: failed to create huff16 tree {i}");
                return null;
            }
        }

        // Allocate storage for the video frame.
        long frameSize = (long)s._video.W * s._video.H;
        if (frameSize <= 0 || frameSize > int.MaxValue)
        {
            return null;
        }

        s._video.Frame = new byte[frameSize];

        // MODE_MEMORY: read all chunks and store them.
        if (processMode == SMK_MODE_MEMORY)
        {
            s._chunkData = new byte[frameCount][];
            for (uint i = 0; i < frameCount; ++i)
            {
                if (s._chunkSize[i] > int.MaxValue)
                {
                    return null;
                }

                byte[] chunk = new byte[s._chunkSize[i]];
                if (!reader.Read(chunk, 0, chunk.Length))
                {
                    return null;
                }

                s._chunkData[i] = chunk;
            }
        }
        else
        {
            // The disk mode cannot be represented by the managed stream; the reference
            // pre-computes the chunk offsets and seeks while rendering.
            return null;
        }

        return s;
    }

    /// <summary>smacker.c:148-168 <c>_smk_huff8_build_rec</c>.</summary>
    private static bool Huff8BuildRec(Huff8 t, ref BitStream bs)
    {
        if (t.Size >= 511)
        {
            GameLog.Error("libsmacker::_smk_huff8_build_rec() - ERROR: size exceeded");
            return false;
        }

        int bit = bs.Read1();
        if (bit < 0)
        {
            GameLog.Error("libsmacker::_smk_huff8_build_rec() - ERROR: get_bit returned -1");
            return false;
        }

        if (bit != 0)
        {
            int value = t.Size++;

            if (!Huff8BuildRec(t, ref bs))
            {
                GameLog.Error("libsmacker::_smk_huff8_build_rec() - ERROR: failed to build left sub-tree");
                return false;
            }

            t.Tree[value] = (ushort)(SMK_HUFF8_BRANCH | t.Size);

            if (!Huff8BuildRec(t, ref bs))
            {
                GameLog.Error("libsmacker::_smk_huff8_build_rec() - ERROR: failed to build right sub-tree");
                return false;
            }
        }
        else
        {
            int value = bs.Read8();
            if (value < 0)
            {
                GameLog.Error("libsmacker::_smk_huff8_build_rec() - ERROR: get_byte returned -1");
                return false;
            }

            t.Tree[t.Size++] = (ushort)value;
        }

        return true;
    }

    /// <summary>smacker.c:170-206 <c>smk_huff8_build</c>.</summary>
    private static bool Huff8Build(Huff8 t, ref BitStream bs)
    {
        int bit = bs.Read1();
        if (bit < 0)
        {
            GameLog.Error("libsmacker::smk_huff8_build() - ERROR: initial get_bit returned -1");
            return false;
        }

        t.Size = 0;

        if (bit != 0)
        {
            if (!Huff8BuildRec(t, ref bs))
            {
                GameLog.Error("libsmacker::smk_huff8_build() - ERROR: tree build failed");
                return false;
            }
        }
        else
        {
            t.Tree[0] = 0;
        }

        bit = bs.Read1();
        if (bit < 0)
        {
            GameLog.Error("libsmacker::smk_huff8_build() - ERROR: final get_bit returned -1");
            return false;
        }

        if (bit != 0)
        {
            GameLog.Error("libsmacker::smk_huff8_build() - ERROR: final get_bit returned 1");
            return false;
        }

        return true;
    }

    /// <summary>smacker.c:208-232 <c>smk_huff8_lookup</c>.</summary>
    private static int Huff8Lookup(Huff8 t, ref BitStream bs)
    {
        int index = 0;

        while ((t.Tree[index] & SMK_HUFF8_BRANCH) != 0)
        {
            int bit = bs.Read1();
            if (bit < 0)
            {
                GameLog.Error("libsmacker::smk_huff8_lookup() - ERROR: get_bit returned -1");
                return -1;
            }

            if (bit != 0)
            {
                index = t.Tree[index] & SMK_HUFF8_LEAF_MASK;
            }
            else
            {
                index++;
            }

            if (index < 0 || index >= t.Tree.Length)
            {
                return -1;
            }
        }

        return t.Tree[index];
    }

    /// <summary>smacker.c:287-346 <c>_smk_huff16_build_rec</c>.</summary>
    private static bool Huff16BuildRec(Huff16 t, ref BitStream bs, Huff8 low8, Huff8 hi8, int limit)
    {
        if (t.Size >= limit)
        {
            GameLog.Error("libsmacker::_smk_huff16_build_rec() - ERROR: size exceeded");
            return false;
        }

        int bit = bs.Read1();
        if (bit < 0)
        {
            GameLog.Error("libsmacker::_smk_huff16_build_rec() - ERROR: get_bit returned -1");
            return false;
        }

        if (bit != 0)
        {
            int value = t.Size++;

            if (!Huff16BuildRec(t, ref bs, low8, hi8, limit))
            {
                GameLog.Error("libsmacker::_smk_huff16_build_rec() - ERROR: failed to build left sub-tree");
                return false;
            }

            t.Tree![value] = SMK_HUFF16_BRANCH | (uint)t.Size;

            if (!Huff16BuildRec(t, ref bs, low8, hi8, limit))
            {
                GameLog.Error("libsmacker::_smk_huff16_build_rec() - ERROR: failed to build right sub-tree");
                return false;
            }
        }
        else
        {
            int value = Huff8Lookup(low8, ref bs);
            if (value < 0)
            {
                GameLog.Error("libsmacker::_smk_huff16_build_rec() - ERROR: get LOW value returned -1");
                return false;
            }

            t.Tree![t.Size] = (uint)value;

            value = Huff8Lookup(hi8, ref bs);
            if (value < 0)
            {
                GameLog.Error("libsmacker::_smk_huff16_build_rec() - ERROR: get HIGH value returned -1");
                return false;
            }

            t.Tree[t.Size] |= (uint)(value << 8);

            // Some values may correspond to cache positions.
            if (t.Tree[t.Size] == t.Cache[0])
            {
                t.Tree[t.Size] = SMK_HUFF16_CACHE;
            }
            else if (t.Tree[t.Size] == t.Cache[1])
            {
                t.Tree[t.Size] = SMK_HUFF16_CACHE | 1;
            }
            else if (t.Tree[t.Size] == t.Cache[2])
            {
                t.Tree[t.Size] = SMK_HUFF16_CACHE | 2;
            }

            t.Size++;
        }

        return true;
    }

    /// <summary>smacker.c:348-459 <c>smk_huff16_build</c>.</summary>
    private static bool Huff16Build(Huff16 t, ref BitStream bs, uint allocSize)
    {
        Huff8 low8 = new();
        Huff8 hi8 = new();

        int bit = bs.Read1();
        if (bit < 0)
        {
            GameLog.Error("libsmacker::smk_huff16_build() - ERROR: initial get_bit returned -1");
            return false;
        }

        t.Size = 0;

        if (bit != 0)
        {
            if (!Huff8Build(low8, ref bs))
            {
                GameLog.Error("libsmacker::smk_huff16_build() - ERROR: failed to build LOW tree");
                return false;
            }

            if (!Huff8Build(hi8, ref bs))
            {
                GameLog.Error("libsmacker::smk_huff16_build() - ERROR: failed to build HIGH tree");
                return false;
            }

            // Init the escape code cache.
            for (int i = 0; i < 3; ++i)
            {
                int value = bs.Read8();
                if (value < 0)
                {
                    GameLog.Error($"libsmacker::smk_huff16_build() - ERROR: get LOW value for cache {i} returned -1");
                    t.Tree = null;
                    return false;
                }

                t.Cache[i] = (ushort)value;

                value = bs.Read8();
                if (value < 0)
                {
                    GameLog.Error($"libsmacker::smk_huff16_build() - ERROR: get HIGH value for cache {i} returned -1");
                    t.Tree = null;
                    return false;
                }

                t.Cache[i] |= (ushort)(value << 8);
            }

            if (allocSize < 12 || (allocSize % 4) != 0)
            {
                GameLog.Error($"libsmacker::smk_huff16_build() - ERROR: illegal value {allocSize} for alloc_size");
                t.Tree = null;
                return false;
            }

            int limit = (int)((allocSize - 12) / 4);
            t.Tree = new uint[limit];

            if (!Huff16BuildRec(t, ref bs, low8, hi8, limit))
            {
                GameLog.Error("libsmacker::smk_huff16_build() - ERROR: failed to build huff16 tree");
                t.Tree = null;
                return false;
            }
        }
        else
        {
            t.Tree = new uint[1];
            t.Tree[0] = 0;
            t.Cache[0] = t.Cache[1] = t.Cache[2] = 0;

            // Return immediately if there is no tree.
            return true;
        }

        // Check final end tag.
        bit = bs.Read1();
        if (bit < 0)
        {
            GameLog.Error("libsmacker::smk_huff16_build() - ERROR: final get_bit returned -1");
            t.Tree = null;
            return false;
        }

        if (bit != 0)
        {
            GameLog.Error("libsmacker::smk_huff16_build() - ERROR: final get_bit returned 1");
            t.Tree = null;
            return false;
        }

        return true;
    }

    /// <summary>smacker.c:461-509 <c>smk_huff16_lookup</c>.</summary>
    private static int Huff16Lookup(Huff16 t, ref BitStream bs)
    {
        int index = 0;
        uint[]? tree = t.Tree;
        if (tree is null || tree.Length == 0)
        {
            return -1;
        }

        while ((tree[index] & SMK_HUFF16_BRANCH) != 0)
        {
            int bit = bs.Read1();
            if (bit < 0)
            {
                GameLog.Error("libsmacker::smk_huff16_lookup() - ERROR: get_bit returned -1");
                return -1;
            }

            if (bit != 0)
            {
                index = (int)(tree[index] & SMK_HUFF16_LEAF_MASK);
            }
            else
            {
                index++;
            }

            if (index < 0 || index >= tree.Length)
            {
                return -1;
            }
        }

        int value = (int)tree[index];

        if ((value & SMK_HUFF16_CACHE) != 0)
        {
            // Uses cached value instead of actual value.
            value = t.Cache[value & SMK_HUFF16_LEAF_MASK];
        }

        if (t.Cache[0] != value)
        {
            // Update the cache, moving value to the front if it isn't already there.
            t.Cache[2] = t.Cache[1];
            t.Cache[1] = t.Cache[0];
            t.Cache[0] = (ushort)value;
        }

        return value;
    }

    /// <summary>smacker.c:955-1060 <c>smk_info_all</c> / <c>smk_info_video</c> / <c>smk_info_audio</c>.</summary>
    public sbyte InfoAll(out uint frame, out uint frameCount, out double usf)
    {
        frame = _curFrame % _f;
        frameCount = _f;
        usf = _usf;
        return 0;
    }

    public sbyte InfoVideo(out uint width, out uint height, out byte yScaleMode)
    {
        width = _video.W;
        height = _video.H;
        yScaleMode = _video.YScaleMode;
        return 0;
    }

    public sbyte InfoAudio(out byte trackMask, byte[] channels, byte[] bitdepth, uint[] audioRate)
    {
        trackMask = (byte)((_audio[0].Exists ? 1 : 0)
            | (_audio[1].Exists ? 2 : 0)
            | (_audio[2].Exists ? 4 : 0)
            | (_audio[3].Exists ? 8 : 0)
            | (_audio[4].Exists ? 16 : 0)
            | (_audio[5].Exists ? 32 : 0)
            | (_audio[6].Exists ? 64 : 0));

        for (int i = 0; i < 7; ++i)
        {
            channels[i] = _audio[i].Channels;
            bitdepth[i] = _audio[i].BitDepth;
            audioRate[i] = _audio[i].Rate;
        }

        return 0;
    }

    /// <summary>smacker.c:1062-1077 <c>smk_enable_all</c>.</summary>
    public sbyte EnableAll(byte mask)
    {
        _video.Enable = (mask & 0x80) != 0;

        for (int i = 0; i < 7; ++i)
        {
            if (_audio[i].Exists)
            {
                _audio[i].Enable = (mask & (1 << i)) != 0;
            }
        }

        return 0;
    }

    /// <summary>smacker.c:1079-1090 <c>smk_enable_video</c>.</summary>
    public sbyte EnableVideo(byte enable)
    {
        _video.Enable = enable != 0;
        return 0;
    }

    /// <summary>smacker.c:1092-1104 <c>smk_enable_audio</c>.</summary>
    public sbyte EnableAudio(byte track, byte enable)
    {
        _audio[track].Enable = enable != 0;
        return 0;
    }

    /// <summary>smacker.c:1106-1116 <c>smk_get_palette</c>.</summary>
    public byte[] GetPalette() => _video.Palette;

    /// <summary>smacker.c:1117-1127 <c>smk_get_video</c>.</summary>
    public byte[] GetVideo() => _video.Frame;

    /// <summary>smacker.c:1128-1139 <c>smk_get_audio</c>.</summary>
    public byte[] GetAudio(byte track) => _audio[track].Buffer;

    /// <summary>smacker.c:1140-1151 <c>smk_get_audio_size</c>.</summary>
    public uint GetAudioSize(byte track) => _audio[track].BufferSize;

    private static readonly byte[] PaletteMap =
    [
        0x00, 0x04, 0x08, 0x0C, 0x10, 0x14, 0x18, 0x1C,
        0x20, 0x24, 0x28, 0x2C, 0x30, 0x34, 0x38, 0x3C,
        0x41, 0x45, 0x49, 0x4D, 0x51, 0x55, 0x59, 0x5D,
        0x61, 0x65, 0x69, 0x6D, 0x71, 0x75, 0x79, 0x7D,
        0x82, 0x86, 0x8A, 0x8E, 0x92, 0x96, 0x9A, 0x9E,
        0xA2, 0xA6, 0xAA, 0xAE, 0xB2, 0xB6, 0xBA, 0xBE,
        0xC3, 0xC7, 0xCB, 0xCF, 0xD3, 0xD7, 0xDB, 0xDF,
        0xE3, 0xE7, 0xEB, 0xEF, 0xF3, 0xF7, 0xFB, 0xFF,
    ];

    private static readonly byte[] OldPalette = new byte[256 * 3];

    /// <summary>smacker.c:1153-1256 <c>smk_render_palette</c>.</summary>
    private sbyte RenderPalette(byte[] p, int offset, uint size)
    {
        int i = 0;
        Array.Copy(_video.Palette, OldPalette, 256 * 3);

        while (i < 256 && size > 0)
        {
            byte b = p[offset];

            if ((b & 0x80) != 0)
            {
                // 0x80: Skip block (preserve count entries from previous palette).
                int count = (b & 0x7F) + 1;
                offset++;
                size--;

                if (i + count > 256)
                {
                    GameLog.Warn($"libsmacker::palette_render(s,p,size) - ERROR: overflow, 0x80 attempt to skip {count} entries from {i}");
                    return -1;
                }

                i += count;
            }
            else if ((b & 0x40) != 0)
            {
                // 0x40: Color-shift block.
                if (size < 2)
                {
                    GameLog.Warn("libsmacker::palette_render(s,p,size) - ERROR: 0x40 ran out of bytes for copy");
                    return -1;
                }

                int count = (b & 0x3F) + 1;
                offset++;
                size--;
                int src = p[offset];
                offset++;
                size--;

                if (i + count > 256 || src + count > 256 || (src < i && src + count > i))
                {
                    GameLog.Warn($"libsmacker::palette_render(s,p,size) - ERROR: overflow, 0x40 attempt to copy {count} entries from {src} to {i}");
                    return -1;
                }

                Array.Copy(OldPalette, src * 3, _video.Palette, i * 3, count * 3);
                i += count;
            }
            else
            {
                // 0x00: Set Color block.
                if (size < 3)
                {
                    GameLog.Warn($"libsmacker::palette_render - ERROR: 0x3F ran out of bytes for copy, size={size}");
                    return -1;
                }

                for (int count = 0; count < 3; ++count)
                {
                    if (p[offset] > 0x3F)
                    {
                        GameLog.Warn($"libsmacker::palette_render - ERROR: palette index exceeds 0x3F (entry [{i}][{count}])");
                        return -1;
                    }

                    _video.Palette[(i * 3) + count] = PaletteMap[p[offset]];
                    offset++;
                    size--;
                }

                i++;
            }
        }

        if (i < 256)
        {
            GameLog.Warn($"libsmacker::palette_render - ERROR: did not completely fill palette (idx={i})");
            return -1;
        }

        return 0;
    }

    private static readonly ushort[] SizeTable =
    [
        1, 2, 3, 4, 5, 6, 7, 8,
        9, 10, 11, 12, 13, 14, 15, 16,
        17, 18, 19, 20, 21, 22, 23, 24,
        25, 26, 27, 28, 29, 30, 31, 32,
        33, 34, 35, 36, 37, 38, 39, 40,
        41, 42, 43, 44, 45, 46, 47, 48,
        49, 50, 51, 52, 53, 54, 55, 56,
        57, 58, 59, 128, 256, 512, 1024, 2048,
    ];

    /// <summary>smacker.c:1258-1488 <c>smk_render_video</c>.</summary>
    private sbyte RenderVideo(byte[] p, int offset, uint size)
    {
        byte[] t = _video.Frame;
        int width = (int)_video.W;
        int height = (int)_video.H;

        int row = 0;
        int col = 0;

        BitStream bs = BitStream.Create(p, offset, (int)size);

        // Reset the cache on all bigtrees.
        for (int i = 0; i < 4; ++i)
        {
            _video.Trees[i].Cache[0] = _video.Trees[i].Cache[1] = _video.Trees[i].Cache[2] = 0;
        }

        while (row < height)
        {
            int unpack = Huff16Lookup(_video.Trees[SMK_TREE_TYPE], ref bs);
            if (unpack < 0)
            {
                GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from TYPE tree.");
                return -1;
            }

            int type = unpack & 0x0003;
            int blocklen = (unpack & 0x00FC) >> 2;
            byte typedata = (byte)((unpack & 0xFF00) >> 8);

            // Support for v4 full-blocks.
            if (type == 1 && _video.V == '4')
            {
                int bit = bs.Read1();

                if (bit != 0)
                {
                    type = 4;
                }
                else
                {
                    bit = bs.Read1();

                    if (bit != 0)
                    {
                        type = 5;
                    }
                }
            }

            int blockSize = SizeTable[blocklen];
            for (int j = 0; j < blockSize && row < height; ++j)
            {
                long skipLong = ((long)row * width) + col;

                if (skipLong < 0 || skipLong + (3L * width) + 3 >= t.Length)
                {
                    return -1;
                }

                int skip = (int)skipLong;

                switch (type)
                {
                    case 0:
                    {
                        unpack = Huff16Lookup(_video.Trees[SMK_TREE_MCLR], ref bs);
                        if (unpack < 0)
                        {
                            GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from MCLR tree.");
                            return -1;
                        }

                        byte s1 = (byte)((unpack & 0xFF00) >> 8);
                        byte s2 = (byte)(unpack & 0x00FF);

                        unpack = Huff16Lookup(_video.Trees[SMK_TREE_MMAP], ref bs);
                        if (unpack < 0)
                        {
                            GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from MMAP tree.");
                            return -1;
                        }

                        int temp = 0x01;

                        for (int k = 0; k < 4; ++k)
                        {
                            for (int i = 0; i < 4; ++i)
                            {
                                t[skip + i] = (unpack & temp) != 0 ? s1 : s2;
                                temp <<= 1;
                            }

                            skip += width;
                        }

                        break;
                    }

                    case 1: // FULL BLOCK
                        for (int k = 0; k < 4; ++k)
                        {
                            unpack = Huff16Lookup(_video.Trees[SMK_TREE_FULL], ref bs);
                            if (unpack < 0)
                            {
                                GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from FULL tree.");
                                return -1;
                            }

                            t[skip + 3] = (byte)((unpack & 0xFF00) >> 8);
                            t[skip + 2] = (byte)(unpack & 0x00FF);

                            unpack = Huff16Lookup(_video.Trees[SMK_TREE_FULL], ref bs);
                            if (unpack < 0)
                            {
                                GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from FULL tree.");
                                return -1;
                            }

                            t[skip + 1] = (byte)((unpack & 0xFF00) >> 8);
                            t[skip] = (byte)(unpack & 0x00FF);
                            skip += width;
                        }

                        break;

                    case 2: // VOID BLOCK
                        // The reference keeps the previous frame pixels (the memcpy loop is commented out).
                        break;

                    case 3: // SOLID BLOCK
                        t[skip] = typedata;
                        t[skip + 1] = typedata;
                        t[skip + 2] = typedata;
                        t[skip + 3] = typedata;
                        skip += width;
                        t[skip] = typedata;
                        t[skip + 1] = typedata;
                        t[skip + 2] = typedata;
                        t[skip + 3] = typedata;
                        skip += width;
                        t[skip] = typedata;
                        t[skip + 1] = typedata;
                        t[skip + 2] = typedata;
                        t[skip + 3] = typedata;
                        skip += width;
                        t[skip] = typedata;
                        t[skip + 1] = typedata;
                        t[skip + 2] = typedata;
                        t[skip + 3] = typedata;
                        break;

                    case 4: // V4 DOUBLE BLOCK
                        for (int k = 0; k < 2; ++k)
                        {
                            unpack = Huff16Lookup(_video.Trees[SMK_TREE_FULL], ref bs);
                            if (unpack < 0)
                            {
                                GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from FULL tree.");
                                return -1;
                            }

                            for (int i = 0; i < 2; ++i)
                            {
                                byte high = (byte)((unpack & 0xFF00) >> 8);
                                byte low = (byte)(unpack & 0x00FF);
                                t[skip + 2] = high;
                                t[skip + 3] = high;
                                t[skip] = low;
                                t[skip + 1] = low;
                                skip += width;
                            }
                        }

                        break;

                    case 5: // V4 HALF BLOCK
                        for (int k = 0; k < 2; ++k)
                        {
                            unpack = Huff16Lookup(_video.Trees[SMK_TREE_FULL], ref bs);
                            if (unpack < 0)
                            {
                                GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from FULL tree.");
                                return -1;
                            }

                            t[skip + 3] = (byte)((unpack & 0xFF00) >> 8);
                            t[skip + 2] = (byte)(unpack & 0x00FF);
                            t[skip + width + 3] = (byte)((unpack & 0xFF00) >> 8);
                            t[skip + width + 2] = (byte)(unpack & 0x00FF);

                            unpack = Huff16Lookup(_video.Trees[SMK_TREE_FULL], ref bs);
                            if (unpack < 0)
                            {
                                GameLog.Warn("libsmacker::smk_render_video() - ERROR: failed to lookup from FULL tree.");
                                return -1;
                            }

                            t[skip + 1] = (byte)((unpack & 0xFF00) >> 8);
                            t[skip] = (byte)(unpack & 0x00FF);
                            t[skip + width + 1] = (byte)((unpack & 0xFF00) >> 8);
                            t[skip + width] = (byte)(unpack & 0x00FF);
                            skip += width << 1;
                        }

                        break;
                }

                col += 4;

                if (col >= width)
                {
                    col = 0;
                    row += 4;
                }
            }
        }

        return 0;
    }

    /// <summary>smacker.c:1490-1655 <c>smk_render_audio</c>.</summary>
    private static sbyte RenderAudio(AudioState s, byte[] p, int offset, uint size)
    {
        if (s.Compress == 0)
        {
            // Raw PCM data.
            s.BufferSize = size;
            if (size > s.Buffer.Length)
            {
                s.Buffer = new byte[size];
            }

            Array.Copy(p, offset, s.Buffer, 0, (int)size);
        }
        else if (s.Compress == 1)
        {
            // SMACKER DPCM compression.
            if (size < 4)
            {
                GameLog.Warn("libsmacker::smk_render_audio() - ERROR: need 4 bytes to get unpacked output buffer size.");
                return -1;
            }

            s.BufferSize = (uint)(p[offset] | (p[offset + 1] << 8) | (p[offset + 2] << 16) | (p[offset + 3] << 24));
            offset += 4;
            size -= 4;

            if (s.BufferSize > s.Buffer.Length)
            {
                // A corrupt chunk claims more output than the header allowed; keep the bounds safe.
                s.Buffer = new byte[s.BufferSize];
            }

            BitStream bs = BitStream.Create(p, offset, (int)size);

            int bit = bs.Read1();
            if (bit == 0)
            {
                GameLog.Warn("libsmacker::smk_render_audio() - ERROR: initial get_bit returned 0");
                return -1;
            }

            bit = bs.Read1();
            if (s.Channels != (bit == 1 ? 2 : 1))
            {
                GameLog.Warn("libsmacker::smk_render_audio() - ERROR: mono/stereo mismatch");
            }

            bit = bs.Read1();
            if (s.BitDepth != (bit == 1 ? 16 : 8))
            {
                GameLog.Warn("libsmacker::smk_render_audio() - ERROR: 8-/16-bit mismatch");
            }

            // Build the trees.
            Huff8[] audTree = [new Huff8(), new Huff8(), new Huff8(), new Huff8()];
            if (!Huff8Build(audTree[0], ref bs))
            {
                GameLog.Warn("libsmacker::smk_render_audio() - ERROR: failed to build the trees");
                return -1;
            }

            int j = 1;
            int k = 1;

            if (s.BitDepth == 16)
            {
                if (!Huff8Build(audTree[1], ref bs))
                {
                    GameLog.Warn("libsmacker::smk_render_audio() - ERROR: failed to build the trees");
                    return -1;
                }

                k = 2;
            }

            if (s.Channels == 2)
            {
                if (!Huff8Build(audTree[2], ref bs))
                {
                    GameLog.Warn("libsmacker::smk_render_audio() - ERROR: failed to build the trees");
                    return -1;
                }

                j = 2;
                k = 2;

                if (s.BitDepth == 16)
                {
                    if (!Huff8Build(audTree[3], ref bs))
                    {
                        GameLog.Warn("libsmacker::smk_render_audio() - ERROR: failed to build the trees");
                        return -1;
                    }

                    k = 4;
                }
            }

            byte[] t = s.Buffer;

            // Read initial sound level.
            if (s.Channels == 2)
            {
                int unpack = bs.Read8();
                if (unpack < 0)
                {
                    GameLog.Warn("libsmacker::smk_render_audio() - ERROR: get_byte returned -1");
                    return -1;
                }

                if (s.BitDepth == 16)
                {
                    int low = bs.Read8();
                    if (low < 0)
                    {
                        GameLog.Warn("libsmacker::smk_render_audio() - ERROR: get_byte returned -1");
                        return -1;
                    }

                    short sample = unchecked((short)((low & 0xFF) | (unpack << 8)));
                    WriteInt16(t, 2, sample);
                }
                else if (t.Length > 1)
                {
                    t[1] = (byte)unpack;
                }
            }

            int initial = bs.Read8();
            if (initial < 0)
            {
                GameLog.Warn("libsmacker::smk_render_audio() - ERROR: get_byte returned -1");
                return -1;
            }

            if (s.BitDepth == 16)
            {
                int low = bs.Read8();
                if (low < 0)
                {
                    GameLog.Warn("libsmacker::smk_render_audio() - ERROR: get_byte returned -1");
                    return -1;
                }

                short sample = unchecked((short)((low & 0xFF) | (initial << 8)));
                WriteInt16(t, 0, sample);
            }
            else if (t.Length > 0)
            {
                t[0] = (byte)initial;
            }

            // All set: read some DATA.
            while (k < s.BufferSize)
            {
                if (s.BitDepth == 8)
                {
                    int unpack = Huff8Lookup(audTree[0], ref bs);
                    int index = j - s.Channels;
                    if (j >= t.Length || index < 0)
                    {
                        return -1;
                    }

                    t[j] = unchecked((byte)((sbyte)unpack + t[index]));
                    j++;
                    k++;
                }
                else
                {
                    int unpack = Huff8Lookup(audTree[0], ref bs);
                    int unpack2 = Huff8Lookup(audTree[1], ref bs);
                    int shortIndex = j - s.Channels;
                    if ((j * 2) + 1 >= t.Length || shortIndex < 0)
                    {
                        return -1;
                    }

                    short delta = unchecked((short)(unpack | (unpack2 << 8)));
                    short previous = ReadInt16(t, shortIndex * 2);
                    WriteInt16(t, j * 2, unchecked((short)(delta + previous)));
                    j++;
                    k += 2;
                }

                if (s.Channels == 2)
                {
                    if (s.BitDepth == 8)
                    {
                        int unpack = Huff8Lookup(audTree[2], ref bs);
                        int index = j - 2;
                        if (j >= t.Length || index < 0)
                        {
                            return -1;
                        }

                        t[j] = unchecked((byte)((sbyte)unpack + t[index]));
                        j++;
                        k++;
                    }
                    else
                    {
                        int unpack = Huff8Lookup(audTree[2], ref bs);
                        int unpack2 = Huff8Lookup(audTree[3], ref bs);
                        int shortIndex = j - 2;
                        if ((j * 2) + 1 >= t.Length || shortIndex < 0)
                        {
                            return -1;
                        }

                        short delta = unchecked((short)(unpack | (unpack2 << 8)));
                        short previous = ReadInt16(t, shortIndex * 2);
                        WriteInt16(t, j * 2, unchecked((short)(delta + previous)));
                        j++;
                        k += 2;
                    }
                }
            }
        }

        return 0;
    }

    private static short ReadInt16(byte[] buffer, int offset) => (short)(buffer[offset] | (buffer[offset + 1] << 8));

    private static void WriteInt16(byte[] buffer, int offset, short value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
    }

    /// <summary>smacker.c:1657-1795 <c>smk_render</c>.</summary>
    private sbyte Render()
    {
        if (_chunkData is null || _curFrame >= _chunkSize.Length)
        {
            return -1;
        }

        uint remaining = _chunkSize[_curFrame];
        if (remaining == 0)
        {
            GameLog.Warn($"libsmacker::smk_render(s) - Warning: frame {_curFrame}: chunk_size is 0.");
            return -1;
        }

        byte[]? buffer = _chunkData[_curFrame];
        if (buffer is null)
        {
            GameLog.Warn($"libsmacker::smk_render(s) - ERROR: frame {_curFrame}: memory chunk is a NULL pointer.");
            return -1;
        }

        int p = 0;

        // Palette record first.
        if ((_frameType[_curFrame] & 0x01) != 0)
        {
            if (remaining == 0)
            {
                GameLog.Warn($"libsmacker::smk_render(s) - ERROR: frame {_curFrame}: insufficient data for a palette rec.");
                return -1;
            }

            // Byte 1 in block, times 4, tells how many subsequent bytes are present.
            uint size = 4u * buffer[p];

            if (size < 1u)
            {
                return -1;
            }

            if (_video.Enable)
            {
                RenderPalette(buffer, p + 1, size - 1);
            }

            p += (int)size;
            remaining -= size;
        }

        // Unpack audio chunks.
        for (byte track = 0; track < 7; ++track)
        {
            if ((_frameType[_curFrame] & (0x02 << track)) != 0)
            {
                if (remaining < 4u)
                {
                    GameLog.Warn($"libsmacker::smk_render(s) - ERROR: frame {_curFrame}: insufficient data for audio[{track}] rec.");
                    return -1;
                }

                uint size = (uint)(buffer[p] | (buffer[p + 1] << 8) | (buffer[p + 2] << 16) | (buffer[p + 3] << 24));

                if (_audio[track].Enable && size >= 4u)
                {
                    RenderAudio(_audio[track], buffer, p + 4, size - 4);
                }

                p += (int)size;
                remaining -= size;
            }
            else
            {
                _audio[track].BufferSize = 0;
            }
        }

        // Unpack video chunk.
        if (_video.Enable)
        {
            if (RenderVideo(buffer, p, remaining) < 0)
            {
                GameLog.Warn($"libsmacker::smk_render(s) - ERROR: frame {_curFrame}: failed to render video.");
                return -1;
            }
        }

        return 0;
    }

    /// <summary>smacker.c:1797-1817 <c>smk_first</c>.</summary>
    public sbyte First()
    {
        _curFrame = 0;

        if (Render() < 0)
        {
            GameLog.Warn($"libsmacker::smk_first(s) - Warning: frame {_curFrame}: smk_render returned errors.");
            return -1;
        }

        if (_f == 1)
        {
            return SMK_LAST;
        }

        return SMK_MORE;
    }

    /// <summary>smacker.c:1819-1860 <c>smk_next</c>.</summary>
    public sbyte Next()
    {
        if (_curFrame + 1 < _f + _ringFrame)
        {
            _curFrame++;

            if (Render() < 0)
            {
                GameLog.Warn($"libsmacker::smk_next(s) - Warning: frame {_curFrame}: smk_render returned errors.");
                return -1;
            }

            if (_curFrame + 1 == _f + _ringFrame)
            {
                return SMK_LAST;
            }

            return SMK_MORE;
        }

        if (_ringFrame != 0)
        {
            _curFrame = 1;

            if (Render() < 0)
            {
                GameLog.Warn($"libsmacker::smk_next(s) - Warning: frame {_curFrame}: smk_render returned errors.");
                return -1;
            }

            if (_curFrame + 1 == _f + _ringFrame)
            {
                return SMK_LAST;
            }

            return SMK_MORE;
        }

        return SMK_DONE;
    }

    /// <summary>smacker.c:1862-1887 <c>smk_seek_keyframe</c>.</summary>
    public sbyte SeekKeyframe(uint f)
    {
        _curFrame = f;

        while (_curFrame > 0 && _keyframe[_curFrame] == 0)
        {
            _curFrame--;
        }

        if (Render() < 0)
        {
            GameLog.Warn($"libsmacker::smk_seek_keyframe(s,{f}) - Warning: frame {_curFrame}: smk_render returned errors.");
            return -1;
        }

        return 0;
    }

    /// <summary>smacker.c:955-1060 <c>smk_close</c>.</summary>
    public void Close()
    {
        _chunkData = null;
        _chunkSize = [];
        _keyframe = [];
        _frameType = [];
    }
}
