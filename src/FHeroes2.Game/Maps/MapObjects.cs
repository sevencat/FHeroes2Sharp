using FHeroes2.Core.Geometry;
using System.Buffers.Binary;
using System.Text;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>MapPosition</c> (fheroes2 <c>src/fheroes2/maps/position.h:33-74</c>,
/// <c>position.cpp:29-37</c>): a map object with its centre tile.
/// </summary>
public class MapPosition
{
    /// <summary><c>center</c> (position.h:73), default (-1, -1).</summary>
    protected Point Center = new(-1, -1);

    public Point GetCenter() => Center;

    /// <summary><c>MapPosition::GetIndex</c> (position.cpp:29-32).</summary>
    public int GetIndex() => MapIndex.GetIndexFromAbsPoint(Center);

    /// <summary><c>MapPosition::SetIndex</c> (position.cpp:34-37).</summary>
    public void SetIndex(int index) => Center = MapIndex.IsValidAbsIndex(index) ? MapIndex.GetPoint(index) : new Point(-1, -1);

    public void SetCenter(Point pos) => Center = pos;

    /// <summary><c>MapPosition::isPosition</c> (position.h:64-67).</summary>
    public virtual bool IsPosition(Point pt) => pt == Center;
}

/// <summary>
/// <c>MapBaseObject</c> (fheroes2 <c>src/fheroes2/maps/maps_objects.h:39-64</c>): a map object
/// with a unique id.
/// </summary>
public class MapBaseObject : MapPosition
{
    /// <summary><c>uid</c> (maps_objects.h:63).</summary>
    public uint Uid { get; protected set; }

    public uint GetUID() => Uid;

    public void SetUID(uint v) => Uid = v;

    /// <summary><c>setUIDAndIndex</c> (maps_objects.h:51-55).</summary>
    public void SetUIDAndIndex(int mapIndex)
    {
        SetUID((uint)mapIndex);
        SetIndex(mapIndex);
    }
}

/// <summary>
/// <c>MapEvent</c> (fheroes2 <c>src/fheroes2/maps/maps_objects.h:66-99</c>,
/// <c>maps_objects.cpp:44-164</c>): a ground event object.
/// </summary>
public sealed class MapEvent : MapBaseObject
{
    public Funds Resources;

    /// <summary><c>artifact</c> (<c>Artifact</c> id in the reference, artifact.h is M5).</summary>
    public int Artifact;

    public bool IsComputerPlayerAllowed;
    public bool IsSingleTimeEvent = true;
    public int Colors;
    public string Message = string.Empty;

    /// <summary><c>isAllow( const PlayerColor color )</c> (maps_objects.h:74-77).</summary>
    public bool IsAllow(PlayerColor color) => (Colors & (int)color) != 0;

    /// <summary><c>SetVisited()</c> (maps_objects.h:82-87).</summary>
    public void SetVisited()
    {
        if (IsSingleTimeEvent)
        {
            Colors = 0;
        }
    }

    /// <summary><c>MapEvent::LoadFromMP2</c> (maps_objects.cpp:44-164).</summary>
    public void LoadFromMP2(int index, byte[] data)
    {
        // maps_objects.cpp:109-161: ROStreamBuf reads the event structure.
        int pos = 1;

        Resources = default;
        Resources.Wood = ReadInt32(data, ref pos);
        Resources.Mercury = ReadInt32(data, ref pos);
        Resources.Ore = ReadInt32(data, ref pos);
        Resources.Sulfur = ReadInt32(data, ref pos);
        Resources.Crystal = ReadInt32(data, ref pos);
        Resources.Gems = ReadInt32(data, ref pos);
        Resources.Gold = ReadInt32(data, ref pos);

        // maps_objects.cpp:123: artifact = dataStream.getLE16() + 1.
        Artifact = ReadUInt16(data, ref pos) + 1;

        // maps_objects.cpp:126-131.
        IsComputerPlayerAllowed = ReadByte(data, ref pos) != 0;
        IsSingleTimeEvent = ReadByte(data, ref pos) != 0;
        pos += 10;

        // maps_objects.cpp:133-157: the six player colour flags.
        Colors = 0;
        if (ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.BLUE;
        }

        if (ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.GREEN;
        }

        if (ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.RED;
        }

        if (ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.YELLOW;
        }

        if (ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.ORANGE;
        }

        if (ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.PURPLE;
        }

        Message = ReadCString(data, ref pos, 0);

        SetUIDAndIndex(index);
    }

    internal static int ReadInt32(byte[] data, ref int pos)
    {
        int value = 0;
        if (pos < data.Length)
        {
            Span<byte> buffer = stackalloc byte[4];
            int count = Math.Min(4, data.Length - pos);
            data.AsSpan(pos, count).CopyTo(buffer);
            value = BinaryPrimitives.ReadInt32LittleEndian(buffer);
        }

        pos += 4;
        return value;
    }

    internal static int ReadUInt16(byte[] data, ref int pos)
    {
        int value = 0;
        if (pos < data.Length)
        {
            int low = data[pos];
            int high = pos + 1 < data.Length ? data[pos + 1] : 0;
            value = low | (high << 8);
        }

        pos += 2;
        return value;
    }

    internal static int ReadByte(byte[] data, ref int pos) => pos < data.Length ? data[pos++] : 0;

    /// <summary>
    /// <c>StreamBuf::getString( size )</c> (serialize.h:535-544): reads up to <paramref name="size"/>
    /// bytes (0 = the rest of the buffer) and stops at the first NUL.
    /// </summary>
    internal static string ReadCString(byte[] data, ref int pos, int size)
    {
        int remain = Math.Max(0, data.Length - pos);
        int toSkip = size > 0 ? Math.Min(size, remain) : remain;
        int end = pos;
        int limit = pos + toSkip;
        while (end < limit && data[end] != 0)
        {
            ++end;
        }

        string result = Encoding.Latin1.GetString(data, pos, end - pos);
        pos += toSkip;
        return result;
    }
}

/// <summary>
/// <c>MapSphinx</c> (fheroes2 <c>src/fheroes2/maps/maps_objects.h:101-145</c>,
/// <c>maps_objects.cpp:166-284</c>): the sphinx riddle object.
/// </summary>
public sealed class MapSphinx : MapBaseObject
{
    public Funds Resources;

    /// <summary><c>artifact</c> (<c>Artifact</c> id in the reference, artifact.h is M5).</summary>
    public int Artifact;

    public List<string> Answers = [];
    public string Riddle = string.Empty;
    public bool Valid;

    /// <summary><c>isTruncatedAnswer</c> (maps_objects.h:144).</summary>
    public bool IsTruncatedAnswer = true;

    /// <summary><c>MapSphinx::reset()</c> (maps_objects.h:109-117).</summary>
    public void Reset()
    {
        Riddle = string.Empty;
        Answers = [];
        Valid = false;
        Artifact = 0;
        Resources.Reset();
    }

    /// <summary><c>MapSphinx::validate()</c> (maps_objects.h:119-134).</summary>
    public void Validate()
    {
        if (Artifact == 0 && Resources.GetValidItemsCount() == 0)
        {
            // No reward so nothing to ask.
            Valid = false;
            return;
        }

        if (Riddle.Length == 0 || Answers.Count == 0)
        {
            // No question or no answers then nothing to do.
            Valid = false;
            return;
        }

        Valid = true;
    }

    /// <summary><c>MapSphinx::LoadFromMP2</c> (maps_objects.cpp:166-271).</summary>
    public void LoadFromMP2(int tileIndex, byte[] data)
    {
        int pos = 0;
        byte magicNumber = (byte)MapEvent.ReadByte(data, ref pos);
        if (magicNumber != 0)
        {
            return;
        }

        Resources = default;
        Resources.Wood = MapEvent.ReadInt32(data, ref pos);
        Resources.Mercury = MapEvent.ReadInt32(data, ref pos);
        Resources.Ore = MapEvent.ReadInt32(data, ref pos);
        Resources.Sulfur = MapEvent.ReadInt32(data, ref pos);
        Resources.Crystal = MapEvent.ReadInt32(data, ref pos);
        Resources.Gems = MapEvent.ReadInt32(data, ref pos);
        Resources.Gold = MapEvent.ReadInt32(data, ref pos);

        Artifact = MapEvent.ReadUInt16(data, ref pos) + 1;

        int answerCount = MapEvent.ReadByte(data, ref pos);

        // maps_objects.cpp:251-260: up to 8 answers of 13 bytes each; only the first
        // answerCount non-empty answers are kept, lower-cased.
        for (uint i = 0; i < 8; ++i)
        {
            string answer = MapEvent.ReadCString(data, ref pos, 13);

            if (answerCount > 0)
            {
                --answerCount;
                if (answer.Length > 0)
                {
                    Answers.Add(Lower(answer));
                }
            }
        }

        Riddle = MapEvent.ReadCString(data, ref pos, 0);
        if (Riddle.Length == 0)
        {
            return;
        }

        SetUIDAndIndex(tileIndex);
    }

    /// <summary><c>MapSphinx::isCorrectAnswer</c> (maps_objects.cpp:273-284).</summary>
    public bool IsCorrectAnswer(string answer)
    {
        if (IsTruncatedAnswer)
        {
            string truncated = Lower(answer);
            truncated = truncated.Length > 4 ? truncated[..4] : truncated;
            return Answers.Any(str => FirstFour(Lower(str)) == truncated);
        }

        string lower = Lower(answer);
        return Answers.Any(str => Lower(str) == lower);
    }

    private static string FirstFour(string value) => value.Length > 4 ? value[..4] : value;

    /// <summary><c>StringLower</c> (tools.cpp:69-73): byte-wise lower-case via tolower.</summary>
    internal static string Lower(string value)
    {
        char[] chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; ++i)
        {
            if (chars[i] < 128 && char.IsUpper(chars[i]))
            {
                chars[i] = char.ToLowerInvariant(chars[i]);
            }
        }

        return new string(chars);
    }
}

/// <summary>
/// <c>MapSign</c> (fheroes2 <c>src/fheroes2/maps/maps_objects.h:147-156</c>,
/// <c>maps_objects.cpp:286-322</c>): a sign or a bottle with a message.
/// </summary>
public sealed class MapSign : MapBaseObject
{
    public string Message = string.Empty;

    /// <summary><c>MapSign::LoadFromMP2</c> (maps_objects.cpp:286-313).</summary>
    public void LoadFromMP2(int mapIndex, byte[] data)
    {
        int pos = 9;
        Message = MapEvent.ReadCString(data, ref pos, 0);

        if (Message.Length == 0)
        {
            SetDefaultMessage();
        }

        SetUIDAndIndex(mapIndex);
    }

    /// <summary><c>MapSign::setDefaultMessage</c> (maps_objects.cpp:315-322).</summary>
    public void SetDefaultMessage()
    {
        // The reference picks one of the four translated messages at random (Rand::Get).
        string[] randomMessage =
        [
            Settings.Get().Text.GetText("Next sign 50 miles."),
            Settings.Get().Text.GetText("Burma shave."),
            Settings.Get().Text.GetText("See Rock City."),
            Settings.Get().Text.GetText("This space for rent."),
        ];
        Message = randomMessage[Random.Shared.Next(randomMessage.Length)];
    }
}
