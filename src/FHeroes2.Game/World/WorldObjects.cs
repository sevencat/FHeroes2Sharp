using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>MapObjects</c> (fheroes2 <c>src/fheroes2/world/world.h:73-115</c>,
/// <c>world.cpp:150-167</c>): the map objects (signs, events, sphinxes) stored by UID.
/// </summary>
public sealed class WorldMapObjects
{
    private readonly SortedDictionary<uint, MapBaseObject> _objects = [];

    public void Clear() => _objects.Clear();

    /// <summary><c>MapObjects::add</c> (world.h:90-100): a null object is ignored, an existing UID is replaced.</summary>
    public void Add(MapBaseObject? obj)
    {
        if (obj is null)
        {
            return;
        }

        _objects[obj.GetUID()] = obj;
    }

    /// <summary><c>MapObjects::remove</c> (world.h:102-105).</summary>
    public void Remove(uint uid) => _objects.Remove(uid);

    /// <summary><c>MapObjects::get( uid )</c> (world.cpp:143-151).</summary>
    public MapBaseObject? Get(uint uid) => _objects.TryGetValue(uid, out MapBaseObject? obj) ? obj : null;

    /// <summary><c>MapObjects::get( pos )</c> (world.cpp:153-167): every object whose centre is the point.</summary>
    public List<MapBaseObject> Get(Point pos)
    {
        List<MapBaseObject> result = [];
        foreach (MapBaseObject obj in _objects.Values)
        {
            if (!obj.IsPosition(pos))
            {
                continue;
            }

            result.Add(obj);
        }

        return result;
    }

    public int Count => _objects.Count;

    public IEnumerable<MapBaseObject> All => _objects.Values;
}

/// <summary>
/// <c>EventDate</c> (fheroes2 <c>src/fheroes2/world/world.h:171-195</c>,
/// <c>world.cpp:1593-1766</c>): a timed global event.
/// </summary>
public sealed class EventDate
{
    public Funds Resource;
    public uint FirstOccurrenceDay;
    public uint RepeatPeriodInDays;
    public int Colors;
    public bool IsApplicableForAIPlayers;
    public string Message = string.Empty;
    public string Title = string.Empty;

    /// <summary><c>EventDate::isDeprecated</c> (world.h:177-180).</summary>
    public bool IsDeprecated(uint date) => date > FirstOccurrenceDay && RepeatPeriodInDays == 0;

    /// <summary><c>EventDate::LoadFromMP2</c> (world.cpp:1593-1721).</summary>
    public void LoadFromMP2(byte[] data)
    {
        int pos = 1;

        Resource = default;
        Resource.Wood = MapEvent.ReadInt32(data, ref pos);
        Resource.Mercury = MapEvent.ReadInt32(data, ref pos);
        Resource.Ore = MapEvent.ReadInt32(data, ref pos);
        Resource.Sulfur = MapEvent.ReadInt32(data, ref pos);
        Resource.Crystal = MapEvent.ReadInt32(data, ref pos);
        Resource.Gems = MapEvent.ReadInt32(data, ref pos);
        Resource.Gold = MapEvent.ReadInt32(data, ref pos);

        pos += 2;

        // world.cpp:1662-1669.
        IsApplicableForAIPlayers = MapEvent.ReadUInt16(data, ref pos) != 0;
        FirstOccurrenceDay = (uint)MapEvent.ReadUInt16(data, ref pos);
        RepeatPeriodInDays = (uint)MapEvent.ReadUInt16(data, ref pos);

        pos += 6;

        // world.cpp:1673-1698.
        Colors = 0;
        if (MapEvent.ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.BLUE;
        }

        if (MapEvent.ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.GREEN;
        }

        if (MapEvent.ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.RED;
        }

        if (MapEvent.ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.YELLOW;
        }

        if (MapEvent.ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.ORANGE;
        }

        if (MapEvent.ReadByte(data, ref pos) != 0)
        {
            Colors |= (int)PlayerColor.PURPLE;
        }

        Message = MapEvent.ReadCString(data, ref pos, 0);
    }

    /// <summary><c>EventDate::isAllow( color, date )</c> (world.cpp:1723-1749).</summary>
    public bool IsAllow(PlayerColor color, uint date)
    {
        if ((Colors & (int)color) == 0)
        {
            return false;
        }

        if (FirstOccurrenceDay > date)
        {
            return false;
        }

        if (FirstOccurrenceDay == date)
        {
            return true;
        }

        if (RepeatPeriodInDays == 0)
        {
            return false;
        }

        return ((date - FirstOccurrenceDay) % RepeatPeriodInDays) == 0;
    }
}

/// <summary>
/// <c>CapturedObject</c> (fheroes2 <c>src/fheroes2/world/world.h:117-143</c>): a capturable
/// map object with its object type, owner colour and guards.
/// </summary>
public sealed class CapturedObject
{
    /// <summary><c>objCol</c> (world.h:119): the object type and the owner colour.</summary>
    public Mp2ObjectType ObjectType = Mp2ObjectType.None;

    public PlayerColor Color = PlayerColor.NONE;

    /// <summary><c>guardians</c> (world.h:120) – the <c>Troop</c> class is M5.</summary>
    public bool HasGuardians;

    /// <summary>
    /// The guardians troop (<c>guardians.GetID()</c>, world.h:120). The Troop class is ported in
    /// M5; until then the monster id of the troop is stored as a plain value (0 = none).
    /// </summary>
    public int GuardiansMonsterId;

    /// <summary>The guardians troop count (<c>guardians.GetCount()</c>, world.h:120).</summary>
    public uint GuardiansCount;

    /// <summary><c>CapturedObject::GetTroop().GetID()</c> placeholder until M5.</summary>
    public int GetTroopMonsterId() => GuardiansMonsterId;

    /// <summary><c>CapturedObject::GetTroop().GetCount()</c> placeholder until M5.</summary>
    public uint GetTroopCount() => GuardiansCount;

    /// <summary>Sets the guardians troop (the <c>guardians</c> Troop of world.h:120).</summary>
    public void SetGuardians(int monsterId, uint count)
    {
        GuardiansMonsterId = monsterId;
        GuardiansCount = count;
        HasGuardians = monsterId != Monster.Unknown && count != 0;
    }

    public PlayerColor GetColor() => Color;

    public void Set(Mp2ObjectType obj, PlayerColor color)
    {
        ObjectType = obj;
        Color = color;
    }

    public void SetColor(PlayerColor color) => Color = color;
}

/// <summary>
/// <c>CapturedObjects</c> (fheroes2 <c>src/fheroes2/world/world.h:145-169</c>,
/// <c>world.cpp:172-273</c>): the capturable object table keyed by tile index.
/// </summary>
public sealed class CapturedObjects : SortedDictionary<int, CapturedObject>
{
    /// <summary><c>CapturedObjects::Set</c> (world.cpp:172-180).</summary>
    public void Set(int index, Mp2ObjectType obj, PlayerColor color)
    {
        CapturedObject capturedObj = Get(index);

        if (capturedObj.GetColor() != color && capturedObj.HasGuardians)
        {
            capturedObj.HasGuardians = false;
        }

        capturedObj.Set(obj, color);
    }

    /// <summary><c>CapturedObjects::SetColor</c> (world.h:151-154).</summary>
    public void SetColor(int index, PlayerColor color) => Get(index).SetColor(color);

    /// <summary><c>CapturedObjects::Get</c> (world.h:160-163).</summary>
    public CapturedObject Get(int index)
    {
        if (!TryGetValue(index, out CapturedObject? captured))
        {
            captured = new CapturedObject();
            this[index] = captured;
        }

        return captured;
    }

    /// <summary><c>CapturedObjects::GetColor</c> (world.cpp:221-229).</summary>
    public PlayerColor GetColor(int index) => TryGetValue(index, out CapturedObject? captured) ? captured.GetColor() : PlayerColor.NONE;

    /// <summary><c>CapturedObjects::GetCount</c> (world.cpp:183-198).</summary>
    public uint GetCount(Mp2ObjectType objectType, PlayerColor ownerColor)
    {
        uint result = 0;
        foreach (CapturedObject captured in Values)
        {
            if (captured.ObjectType == objectType && captured.Color == ownerColor)
            {
                ++result;
            }
        }

        return result;
    }

    /// <summary><c>CapturedObjects::GetCountMines( const int resourceType, const PlayerColor ownerColor )</c> (world.cpp:200-219).</summary>
    public uint GetCountMines(int resourceType, PlayerColor ownerColor)
    {
        uint count = 0;
        World world = World.Get();

        foreach (KeyValuePair<int, CapturedObject> pair in this)
        {
            CapturedObject captured = pair.Value;
            if (captured.ObjectType != Mp2ObjectType.Mine || captured.Color != ownerColor)
            {
                continue;
            }

            if (resourceType != MapsTilesHelper.GetDailyIncomeObjectResources(world.GetTile(pair.Key)).GetFirstValidResource().Type)
            {
                continue;
            }

            ++count;
        }

        return count;
    }

    /// <summary><c>CapturedObjects::ResetColor</c> (world.cpp:262-273).</summary>
    public void ResetColor(PlayerColor color)
    {
        World world = World.Get();
        foreach (KeyValuePair<int, CapturedObject> pair in this)
        {
            if (pair.Value.Color != color)
            {
                continue;
            }

            pair.Value.Color = PlayerColor.NONE;
            world.GetTile(pair.Key).SetOwnershipFlag(pair.Value.ObjectType, PlayerColor.NONE);
        }
    }
}
