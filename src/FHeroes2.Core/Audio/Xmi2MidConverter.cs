using FHeroes2.Core.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// The conversion from the XMI music format stored in the game archives to standard MIDI files
/// (<c>Music::Xmi2Mid</c>, fheroes2 <c>src/engine/audio_xmi2mid.cpp:672-692</c>, with the
/// anonymous-namespace helpers at lines 50-670).
/// </summary>
/// <remarks>
/// XMI is the Miles Sound System IFF container around a single MIDI sequence; SDL_mixer cannot
/// read it directly. The port keeps the exact reader/writer behaviour of the reference, including
/// the variable-length-quantity quirks and the fixed 120 Hz XMI clock conversion.
/// </remarks>
internal static class Xmi2MidConverter
{
    private enum Tag : uint
    {
        FORM = 0x464F524D, // audio_xmi2mid.cpp:132
        XDIR = 0x58444952, // 133
        INFO = 0x494E464F, // 134
        CAT0 = 0x43415420, // 135
        XMID = 0x584D4944, // 136
        TIMB = 0x54494D42, // 137
        EVNT = 0x45564E54, // 138
        RBRN = 0x5242524E, // 139
        MTHD = 0x4D546864, // 140
        MTRK = 0x4D54726B, // 141
    }

    /// <summary>audio_xmi2mid.cpp:145-149 <c>VariableLengthQuantity</c>.</summary>
    private struct VariableLengthQuantity
    {
        public uint Value;
        public uint LengthInBytes;
    }

    /// <summary>audio_xmi2mid.cpp:151-177 <c>readVariableLengthQuantity</c>.</summary>
    private static bool ReadVariableLengthQuantity(byte[] data, int start, int dataEnd, out VariableLengthQuantity quantity)
    {
        quantity = default;

        int iter = start;
        while (iter < dataEnd && data[iter] > 127)
        {
            if ((iter - start) >= 4)
            {
                // The largest number to read is 4 bytes.
                GameLog.Error("XMI parse error: the field size exceeds 4 bytes");
                return false;
            }

            quantity.Value |= 0x0000007Fu & data[iter];
            quantity.Value <<= 7;
            ++iter;
        }

        if (iter < dataEnd)
        {
            quantity.Value += data[iter];
        }

        quantity.LengthInBytes = (uint)(iter - start) + 1;
        return true;
    }

    /// <summary>audio_xmi2mid.cpp:179-205 <c>packVariableLengthQuantity</c>.</summary>
    private static byte[] PackVariableLengthQuantity(uint delta)
    {
        byte c1 = (byte)(delta & 0x0000007F);
        byte c2 = (byte)((delta & 0x00003F80) >> 7);
        byte c3 = (byte)((delta & 0x001FC000) >> 14);
        byte c4 = (byte)((delta & 0x0FE00000) >> 21);

        if (c4 != 0)
        {
            c4 |= 0x80;
            c3 |= 0x80;
            c2 |= 0x80;
            return [c4, c3, c2, c1];
        }

        if (c3 != 0)
        {
            c3 |= 0x80;
            c2 |= 0x80;
            return [c3, c2, c1];
        }

        if (c2 != 0)
        {
            c2 |= 0x80;
            return [c2, c1];
        }

        return [c1];
    }

    /// <summary>audio_xmi2mid.cpp:207-229 <c>IFFChunkHeader</c>.</summary>
    private struct IFFChunkHeader
    {
        public Tag Id;
        public uint Length;

        public IFFChunkHeader(Tag id, uint length)
        {
            Id = id;
            Length = length;
        }

        /// <summary>audio_xmi2mid.cpp:224-228 <c>sizeInBytes()</c>.</summary>
        public readonly int SizeInBytes => 8;
    }

    /// <summary>audio_xmi2mid.cpp:247-255 <c>GroupChunkHeader</c>.</summary>
    private struct GroupChunkHeader
    {
        public Tag Id;
        public uint Length;
        public Tag Type;
    }

    /// <summary>The read-only byte stream of <c>ROStreamBuf</c> (serialize.h:622-650, 496-573).</summary>
    private sealed class Reader
    {
        private readonly byte[] _data;
        private int _position;
        private bool _fail;

        public Reader(byte[] data)
        {
            _data = data;
        }

        public int Position => _position;

        public int Remaining => _data.Length - _position;

        public bool Fail => _fail;

        public void Skip(uint size)
        {
            int remaining = Remaining;
            _position += (int)(size < (uint)remaining ? size : (uint)remaining);
        }

        private byte Get8()
        {
            if (_position < _data.Length)
            {
                return _data[_position++];
            }

            _fail = true;
            return 0;
        }

        public ushort GetLE16()
        {
            ushort v = Get8();
            v |= (ushort)(Get8() << 8);
            return v;
        }

        public uint GetBE32()
        {
            uint v = (uint)Get8() << 24;
            v |= (uint)Get8() << 16;
            v |= (uint)Get8() << 8;
            v |= Get8();
            return v;
        }

        public IFFChunkHeader ReadIffChunkHeader() => new((Tag)GetBE32(), GetBE32());

        public GroupChunkHeader ReadGroupChunkHeader() => new() { Id = (Tag)GetBE32(), Length = GetBE32(), Type = (Tag)GetBE32() };
    }

    /// <summary>audio_xmi2mid.cpp:266-355 <c>XMIData</c>: the EVNT payload range of an XMI file.</summary>
    private sealed class XmiData
    {
        public int TrackEventsStart;
        public int TrackEventsEnd;
        public bool IsValid;

        public XmiData(byte[] buf)
        {
            TrackEventsStart = buf.Length;
            TrackEventsEnd = buf.Length;

            Reader reader = new(buf);

            GroupChunkHeader group = reader.ReadGroupChunkHeader();
            if (group.Id != Tag.FORM || group.Type != Tag.XDIR)
            {
                GameLog.Error("XMI parse error: invalid IFF root chunk 1 (FORM:XDIR)");
                return;
            }

            IFFChunkHeader iff = reader.ReadIffChunkHeader();
            if (iff.Id != Tag.INFO || iff.Length != 2)
            {
                GameLog.Error("XMI parse error: invalid TAG_INFO");
                return;
            }

            ushort numTracks = reader.GetLE16();
            if (numTracks != 1)
            {
                GameLog.Error("XMI parse error: the number of sequences should be 1 to be properly converted to MID format 0");
                return;
            }

            // CAT XMID
            group = reader.ReadGroupChunkHeader();
            if (group.Id != Tag.CAT0 || group.Type != Tag.XMID)
            {
                GameLog.Error("XMI parse error: invalid IFF root chunk 2 (CAT:XMID)");
                return;
            }

            // FORM XMID
            group = reader.ReadGroupChunkHeader();
            if (group.Id != Tag.FORM || group.Type != Tag.XMID)
            {
                GameLog.Error("XMI parse error: invalid form type (FORM:XMID)");
                return;
            }

            iff = reader.ReadIffChunkHeader();

            // TIMB is not used in MIDI files.
            if (iff.Id == Tag.TIMB)
            {
                reader.Skip(iff.Length);
                iff = reader.ReadIffChunkHeader();
            }

            // [RBRN]
            if (iff.Id == Tag.RBRN)
            {
                reader.Skip(iff.Length);
                iff = reader.ReadIffChunkHeader();
            }

            // EVNT chunk
            if (iff.Id != Tag.EVNT)
            {
                GameLog.Error("XMI parse error: ID is not EVNT");
                return;
            }

            if (reader.Fail)
            {
                GameLog.Error("XMI parse error: I/O error");
                return;
            }

            // The single track XMI files does not have any data after the EVNT data.
            if ((uint)reader.Remaining != iff.Length)
            {
                GameLog.Error("XMI parse error: EVNT data is out of range");
                return;
            }

            TrackEventsStart = reader.Position;
            TrackEventsEnd = buf.Length;
            IsValid = TrackEventsStart != TrackEventsEnd;
        }
    }

    /// <summary>audio_xmi2mid.cpp:358-422 <c>MidiChunk</c>.</summary>
    private sealed class MidiChunk
    {
        public readonly uint Time;
        public readonly byte Type;
        public byte[] BinaryTime = [];
        public readonly List<byte> Data;

        public MidiChunk(uint time, byte type, byte data1)
        {
            Time = time;
            Type = type;
            Data = [data1];
        }

        public MidiChunk(uint time, byte type, byte data1, byte data2)
        {
            Time = time;
            Type = type;
            Data = [data1, data2];
        }

        public MidiChunk(uint time, byte meta, byte subType, byte[] trackEvents, int iter, byte metaLength)
        {
            Time = time;
            Type = meta;
            Data = new List<byte>(2 + metaLength) { subType, metaLength };
            for (int i = 0; i < metaLength; ++i)
            {
                Data.Add(trackEvents[iter + i]);
            }
        }

        /// <summary>audio_xmi2mid.cpp:397-402 <c>sizeInBytes()</c>.</summary>
        public int SizeInBytes => BinaryTime.Length + 1 + Data.Count;
    }

    /// <summary>audio_xmi2mid.cpp:424-602 <c>MidiEvents</c>: the parsed and sorted MIDI events of one track.</summary>
    private sealed class MidiEvents
    {
        public readonly List<MidiChunk> Chunks = [];
        public uint TrackTempo;

        public MidiEvents(byte[] data, int trackStart, int trackEnd)
        {
            int iter = trackStart;

            // audio_xmi2mid.cpp:436-445 checkDataPresence.
            bool CheckDataPresence(int requiredLength)
            {
                if (trackEnd - iter < requiredLength)
                {
                    Chunks.Add(new MidiChunk(0, 0xFF, 0x2F, 0x00));
                    GameLog.Error("MIDI track: the data is truncated");
                    return false;
                }

                return true;
            }

            uint time = 0;

            while (iter < trackEnd)
            {
                // XMI delay is 7 bit values summed together.
                if (data[iter] < 128)
                {
                    time += data[iter];
                    ++iter;
                    continue;
                }

                if (data[iter] == 0xFF)
                {
                    if (!CheckDataPresence(3))
                    {
                        break;
                    }

                    // Meta-Event, always starts from 0xFF. We skip it.
                    ++iter;

                    if (data[iter] == 0x2F)
                    {
                        ++iter;
                        if (data[iter] != 0x00)
                        {
                            GameLog.Error("MIDI track: End of Track sequence is incorrect");
                        }

                        Chunks.Add(new MidiChunk(time, 0xFF, 0x2F, 0x00));
                        break;
                    }

                    byte metaType = data[iter++];
                    byte metaLength = data[iter++];

                    if (!CheckDataPresence(metaLength))
                    {
                        break;
                    }

                    Chunks.Add(new MidiChunk(time, 0xFF, metaType, data, iter, metaLength));
                    // Tempo switch.
                    if (metaType == 0x51 && metaLength == 3)
                    {
                        // 24-bit big endian.
                        TrackTempo = (((uint)data[iter] << 8) | data[iter + 1]) << 8 | data[iter + 2];
                    }

                    iter += metaLength;
                    continue;
                }

                switch (data[iter] >> 4)
                {
                    // Polyphonic Key Pressure (Aftertouch).
                    case 0x0A:
                    // Control Change.
                    case 0x0B:
                    // Pitch Wheel Change.
                    case 0x0E:
                        if (!CheckDataPresence(3))
                        {
                            // The reference performs a 'break' inside the switch, which would
                            // loop forever on truncated data; aborting the track is the same
                            // recovery with the End-of-Track event already appended.
                            return;
                        }

                        Chunks.Add(new MidiChunk(time, data[iter], data[iter + 1], data[iter + 2]));
                        iter += 3;
                        break;

                    // XMI events do not have note off events. Note On event.
                    case 0x09:
                    {
                        if (!CheckDataPresence(4))
                        {
                            return;
                        }

                        Chunks.Add(new MidiChunk(time, data[iter], data[iter + 1], data[iter + 2]));

                        if (!ReadVariableLengthQuantity(data, iter + 3, trackEnd, out VariableLengthQuantity quantity))
                        {
                            return;
                        }

                        // Note off.
                        Chunks.Add(new MidiChunk(time + quantity.Value, (byte)(data[iter] - 0x10), data[iter + 1], 0x7F));
                        iter += 3 + (int)quantity.LengthInBytes;
                        break;
                    }

                    // Program Change: in other words which instrument is going to be played.
                    case 0x0C:
                        if (!CheckDataPresence(2))
                        {
                            return;
                        }

                        Chunks.Add(new MidiChunk(time, data[iter], data[iter + 1]));
                        iter += 2;
                        break;

                    // Channel Pressure (After-touch).
                    case 0x0D:
                        if (!CheckDataPresence(2))
                        {
                            return;
                        }

                        Chunks.Add(new MidiChunk(time, data[iter], data[iter + 1]));
                        iter += 2;
                        break;

                    // Unknown command.
                    default:
                        Chunks.Add(new MidiChunk(0, 0xFF, 0x2F, 0x00));
                        GameLog.Error($"MIDI track: unknown command: {data[iter]:X2}, byte: {iter - trackStart}");
                        return;
                }
            }

            // std::stable_sort( begin(), end() ) (audio_xmi2mid.cpp:587).
            List<MidiChunk> sorted = [.. Chunks.OrderBy(chunk => chunk.Time)];
            Chunks.Clear();
            Chunks.AddRange(sorted);

            // Set binary time according to the sorted chunks order.
            time = 0;
            foreach (MidiChunk chunk in Chunks)
            {
                chunk.BinaryTime = PackVariableLengthQuantity(chunk.Time - time);
                time = chunk.Time;
            }
        }

        /// <summary>audio_xmi2mid.cpp:597-601 <c>sizeInBytes()</c>.</summary>
        public int SizeInBytes()
        {
            int total = 0;
            foreach (MidiChunk chunk in Chunks)
            {
                total += chunk.SizeInBytes;
            }

            return total;
        }
    }

    /// <summary>audio_xmi2mid.cpp:613-632 <c>MidTrack</c>.</summary>
    private sealed class MidTrack
    {
        public readonly MidiEvents Events;
        public IFFChunkHeader Mtrk;

        public MidTrack(byte[] data, int trackStart, int trackEnd)
        {
            Events = new MidiEvents(data, trackStart, trackEnd);
            Mtrk = new IFFChunkHeader(Tag.MTRK, (uint)Events.SizeInBytes());
        }
    }

    /// <summary>audio_xmi2mid.cpp:634-669 <c>MidData</c>.</summary>
    private sealed class MidData
    {
        public readonly IFFChunkHeader Mthd = new(Tag.MTHD, 6);
        public readonly ushort Format = 0;
        public readonly ushort Ppqn = 60;
        public readonly MidTrack Track;

        public MidData(byte[] data, int trackStart, int trackEnd)
        {
            Track = new MidTrack(data, trackStart, trackEnd);

            // XMI files play MIDI at a fixed clock rate of 120 Hz.
            if (Track.Events.TrackTempo > 0)
            {
                Ppqn = (ushort)(Track.Events.TrackTempo * 3 / 25000);
            }
        }

        /// <summary>audio_xmi2mid.cpp:651-656 <c>sizeInBytes()</c>.</summary>
        public int SizeInBytes() => Mthd.SizeInBytes + (int)Mthd.Length + Track.Mtrk.SizeInBytes + (int)Track.Mtrk.Length;
    }

    /// <summary><c>Music::Xmi2Mid</c> (audio_xmi2mid.cpp:672-692).</summary>
    public static byte[] Convert(byte[] buf)
    {
        if (buf is null || buf.Length == 0)
        {
            return [];
        }

        XmiData xmi = new(buf);
        if (!xmi.IsValid)
        {
            return [];
        }

        MidData mid = new(buf, xmi.TrackEventsStart, xmi.TrackEventsEnd);

        List<byte> output = new(mid.SizeInBytes());

        // MidData operator<< (audio_xmi2mid.cpp:659-671).
        PutBE32(output, (uint)mid.Mthd.Id);
        PutBE32(output, mid.Mthd.Length);
        PutBE16(output, mid.Format);
        PutBE16(output, 1);
        PutBE16(output, mid.Ppqn);

        // MidTrack operator<< (audio_xmi2mid.cpp:626-632) and MidiChunk operator<< (409-422).
        PutBE32(output, (uint)mid.Track.Mtrk.Id);
        PutBE32(output, mid.Track.Mtrk.Length);
        foreach (MidiChunk chunk in mid.Track.Events.Chunks)
        {
            foreach (byte binaryTimeByte in chunk.BinaryTime)
            {
                output.Add(binaryTimeByte);
            }

            output.Add(chunk.Type);
            foreach (byte dataByte in chunk.Data)
            {
                output.Add(dataByte);
            }
        }

        // audio_xmi2mid.cpp:686-689: a failed write returns an empty buffer.
        if (output.Count != mid.SizeInBytes())
        {
            GameLog.Error("Error writing MIDI data to the buffer: I/O error");
            return [];
        }

        return [.. output];
    }

    private static void PutBE16(List<byte> output, ushort value)
    {
        output.Add((byte)(value >> 8));
        output.Add((byte)value);
    }

    private static void PutBE32(List<byte> output, uint value)
    {
        output.Add((byte)(value >> 24));
        output.Add((byte)(value >> 16));
        output.Add((byte)(value >> 8));
        output.Add((byte)value);
    }
}
