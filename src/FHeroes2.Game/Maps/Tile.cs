using FHeroes2.Core.Geometry;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Maps::ObjectLayerType</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles.h:41-48</c>): the
/// layer type of an object part; it affects passability and the rendering order.
/// </summary>
public enum ObjectLayerType : byte
{
    ObjectLayer = 0,
    BackgroundLayer = 1,
    ShadowLayer = 2,
    TerrainLayer = 3,
}

/// <summary>
/// <c>Maps::ObjectPart</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles.h:51-90</c>): one part of
/// a map object on a tile. A multi-tile object shares its UID among the parts.
/// </summary>
public struct ObjectPart : IEquatable<ObjectPart>
{
    public ObjectPart(ObjectLayerType layerType, uint uid, Mp2ObjectIcnType icnType, byte icnIndex)
    {
        Uid = uid;
        LayerType = layerType;
        IcnType = icnType;
        IcnIndex = icnIndex;
    }

    /// <summary><c>_uid</c> (maps_tiles.h:78).</summary>
    public uint Uid;

    /// <summary><c>layerType</c> (maps_tiles.h:82).</summary>
    public ObjectLayerType LayerType;

    /// <summary><c>icnType</c> (maps_tiles.h:86).</summary>
    public Mp2ObjectIcnType IcnType;

    /// <summary><c>icnIndex</c> (maps_tiles.h:89).</summary>
    public byte IcnIndex;

    /// <summary><c>isPassabilityTransparent()</c> (maps_tiles.h:67-70).</summary>
    public readonly bool IsPassabilityTransparent() => LayerType is ObjectLayerType.ShadowLayer or ObjectLayerType.TerrainLayer;

    public readonly bool Equals(ObjectPart other) => Uid == other.Uid && LayerType == other.LayerType && IcnType == other.IcnType && IcnIndex == other.IcnIndex;

    public override readonly bool Equals(object? obj) => obj is ObjectPart other && Equals(other);

    public override readonly int GetHashCode() => HashCode.Combine(Uid, LayerType, IcnType, IcnIndex);

    public static bool operator ==(ObjectPart left, ObjectPart right) => left.Equals(right);

    public static bool operator !=(ObjectPart left, ObjectPart right) => !left.Equals(right);
}

/// <summary>
/// <c>Maps::Tile</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles.h:92-431</c>,
/// <c>maps_tiles.cpp</c>): one map cell with its terrain, object parts and metadata.
/// </summary>
/// <remarks>
/// M4.1b ports the tile core: the object part storage, <c>Init( MP2TileInfo )</c>, the part
/// management (sort, push, remove, replace), the flags, the shadow / stream checks and the
/// tile-independent queries. The members that need the object catalog (map_object_info.cpp,
/// M4.2) or Heroes/Castle (M5) are tracked by fheroes2sharp-3443e9.5.1.5.
/// </remarks>
public sealed class Tile
{
    private ObjectPart _mainObjectPart;
    private List<ObjectPart> _groundObjectPart = [];
    private List<ObjectPart> _topObjectPart = [];
    private int _index;
    private ushort _terrainImageIndex;
    private Mp2ObjectType _mainObjectType = Mp2ObjectType.None;
    private readonly uint[] _metadata = [0, 0, 0];
    private ushort _tilePassabilityDirections = Direction.ALL;
    private byte _terrainFlags;
    private bool _isTileMarkedAsRoad;
    private byte _occupantHeroId = UnknownHeroId;
    private int _fogColors = PlayerColors.All;
    private PlayerColor _boatOwnerColor = PlayerColor.NONE;
    private ushort _fogDirection = Direction.ALL;
    private uint _region = RegionNodeBlocked;

    /// <summary><c>REGION_NODE_BLOCKED</c> (world_regions.h).</summary>
    public const uint RegionNodeBlocked = 0xFFFFFFFF;

    /// <summary><c>Heroes::UNKNOWN</c> (heroes.h:90): the unset occupant hero id.</summary>
    public const byte UnknownHeroId = 0;

    public bool Equals(Tile? tile)
    {
        if (tile is null)
        {
            return false;
        }

        return _groundObjectPart.SequenceEqual(tile._groundObjectPart) && _topObjectPart.SequenceEqual(tile._topObjectPart) && _index == tile._index
            && _terrainImageIndex == tile._terrainImageIndex && _terrainFlags == tile._terrainFlags && _mainObjectPart == tile._mainObjectPart
            && _mainObjectType == tile._mainObjectType && _metadata.SequenceEqual(tile._metadata)
            && _tilePassabilityDirections == tile._tilePassabilityDirections && _isTileMarkedAsRoad == tile._isTileMarkedAsRoad
            && _occupantHeroId == tile._occupantHeroId;
    }

    // --- Object part accessors (maps_tiles.h:114-300) -----------------------------------------

    /// <summary><c>Maps::Tile::Init( const MP2::MP2TileInfo &amp; mp2 )</c> (maps_tiles.cpp:392-427).</summary>
    public void Init(Mp2TileInfo mp2)
    {
        _metadata[0] = (uint)(((mp2.Quantity2 << 8) + mp2.Quantity1) >> 3);

        SetMainObjectType((Mp2ObjectType)mp2.MapObjectType);

        // maps_tiles.cpp:398-403: metadata on non-action objects is a map error that the loader
        // resets later; nothing to do here.

        // maps_tiles.cpp:405-406: the original Editor sets the road bit even without a road.

        Mp2ObjectIcnType bottomObjectIcnType = (Mp2ObjectIcnType)(mp2.ObjectName1 >> 2);
        if (bottomObjectIcnType != Mp2ObjectIcnType.Unknown)
        {
            PushGroundObjectPart(new ObjectPart((ObjectLayerType)(mp2.Quantity1 & 0x03), mp2.Level1ObjectUid, bottomObjectIcnType, mp2.BottomIcnImageIndex));
        }

        Mp2ObjectIcnType topObjectIcnType = (Mp2ObjectIcnType)(mp2.ObjectName2 >> 2);
        if (topObjectIcnType != Mp2ObjectIcnType.Unknown)
        {
            // maps_tiles.cpp:418-425: one object part for a crack object has an invalid layer.
            if (topObjectIcnType == Mp2ObjectIcnType.ObjnCrck && mp2.TopIcnImageIndex == 226)
            {
                PushGroundObjectPart(new ObjectPart(ObjectLayerType.TerrainLayer, mp2.Level2ObjectUid, topObjectIcnType, mp2.TopIcnImageIndex));
            }
            else
            {
                PushTopObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, mp2.Level2ObjectUid, topObjectIcnType, mp2.TopIcnImageIndex));
            }
        }
    }

    /// <summary><c>Maps::Tile::GetCenter()</c> (maps_tiles.cpp:462-465).</summary>
    public Point GetCenter() => MapIndex.GetPoint(_index);

    /// <summary><c>Maps::Tile::setMainObjectType</c> (maps_tiles.cpp:477-482).</summary>
    public void SetMainObjectType(Mp2ObjectType objectType)
    {
        _mainObjectType = objectType;

        // maps_tiles.cpp:481: world.resetPathfinder() – the pathfinder is M4.4.
        World.Get().ResetPathfinder();
    }

    /// <summary><c>Maps::Tile::getMainObjectType()</c> (maps_tiles.h:131-134).</summary>
    public Mp2ObjectType GetMainObjectType() => _mainObjectType;

    /// <summary><c>Maps::Tile::getMainObjectType( const bool ignoreObjectUnderHero )</c> (maps_tiles.h:136-139).</summary>
    public Mp2ObjectType GetMainObjectType(bool ignoreObjectUnderHero) => ignoreObjectUnderHero ? _mainObjectType : _GetMainObjectTypeUnderHero();

    /// <summary><c>Maps::Tile::_getMainObjectTypeUnderHero</c> (maps_tiles.cpp:467-475).</summary>
    private Mp2ObjectType _GetMainObjectTypeUnderHero()
    {
        if (_mainObjectType != Mp2ObjectType.Hero)
        {
            return _mainObjectType;
        }

        Heroes? hero = GetHero();
        return hero is not null ? hero.GetObjectTypeUnderHero() : Mp2ObjectType.None;
    }

    /// <summary><c>Maps::Tile::getHero</c> (maps_tiles.cpp:429-432).</summary>
    public Heroes? GetHero()
    {
        if (_mainObjectType != Mp2ObjectType.Hero || !Heroes.IsValidId(_occupantHeroId))
        {
            return null;
        }

        return World.Get().GetHeroes(_occupantHeroId);
    }

    /// <summary><c>Maps::Tile::setHero</c> (maps_tiles.cpp:434-461).</summary>
    public void SetHero(Heroes? hero)
    {
        if (hero is not null)
        {
            hero.SetObjectTypeUnderHero(_mainObjectType);

            System.Diagnostics.Debug.Assert(hero.GetID() >= 0 && hero.GetID() < byte.MaxValue);
            _occupantHeroId = (byte)hero.GetID();

            SetMainObjectType(Mp2ObjectType.Hero);
        }
        else
        {
            Heroes? current = GetHero();
            if (current is not null)
            {
                SetMainObjectType(current.GetObjectTypeUnderHero());
                current.SetObjectTypeUnderHero(Mp2ObjectType.None);
            }
            else
            {
                UpdateObjectType();
            }

            _occupantHeroId = UnknownHeroId;
        }
    }

    /// <summary><c>Maps::Tile::getMainObjectPart()</c> (maps_tiles.h:141-149).</summary>
    public ref ObjectPart MainObjectPart => ref _mainObjectPart;

    /// <summary><c>Maps::Tile::resetMainObjectPart()</c> (maps_tiles.h:228-231).</summary>
    public void ResetMainObjectPart() => _mainObjectPart = default;

    /// <summary>
    /// <c>Maps::Tile::updateObjectType()</c> (maps_tiles.cpp:1619-1706): recalculates the tile main
    /// object type from its object parts (an action part wins, otherwise the first part type, a
    /// potential coast when nothing is left on land, events keep their type).
    /// </summary>
    public void UpdateObjectType()
    {
        if (_mainObjectType == Mp2ObjectType.Event)
        {
            // world.cpp: GetMapEvent( Maps::GetPoint( _index ) ) == nullptr: an event without data
            // is removed (hacked maps); the event keeps its type otherwise.
            if (World.Get().GetMapEvent(MapIndex.GetPoint(_index)) is null)
            {
                SetMainObjectType(Mp2ObjectType.None);
            }

            return;
        }

        Mp2ObjectType objectType = MapObjectInfo.GetObjectTypeByIcn(_mainObjectPart.IcnType, _mainObjectPart.IcnIndex);
        if (Mp2.IsOffGameActionObject(objectType))
        {
            SetMainObjectType(objectType);
            return;
        }

        for (int i = _groundObjectPart.Count - 1; i >= 0; --i)
        {
            ObjectPart part = _groundObjectPart[i];
            Mp2ObjectType type = MapObjectInfo.GetObjectTypeByIcn(part.IcnType, part.IcnIndex);
            if (type == Mp2ObjectType.None)
            {
                continue;
            }

            if (Mp2.IsOffGameActionObject(type))
            {
                SetMainObjectType(type);
                return;
            }

            if (objectType == Mp2ObjectType.None)
            {
                objectType = type;
            }
        }

        for (int i = _topObjectPart.Count - 1; i >= 0; --i)
        {
            ObjectPart part = _topObjectPart[i];
            Mp2ObjectType type = MapObjectInfo.GetObjectTypeByIcn(part.IcnType, part.IcnIndex);
            if (type != Mp2ObjectType.None)
            {
                SetMainObjectType(type);
                return;
            }
        }

        if (objectType != Mp2ObjectType.None)
        {
            SetMainObjectType(objectType);
            return;
        }

        if (IsWater())
        {
            System.Diagnostics.Debug.Assert(objectType == Mp2ObjectType.None);
            SetMainObjectType(objectType);
            return;
        }

        List<int> tileIndices = MapIndex.GetAroundIndexes(_index, 1);
        foreach (int tileIndex in tileIndices)
        {
            if (tileIndex < 0)
            {
                continue;
            }

            if (World.Get().GetTile(tileIndex).IsWater())
            {
                SetMainObjectType(Mp2ObjectType.Coast);
                return;
            }
        }

        System.Diagnostics.Debug.Assert(objectType == Mp2ObjectType.None);
        SetMainObjectType(objectType);
    }

    /// <summary><c>Maps::Tile::getGroundObjectParts()</c> (maps_tiles.h:264-272).</summary>
    public List<ObjectPart> GroundObjectParts => _groundObjectPart;

    /// <summary><c>Maps::Tile::getTopObjectParts()</c> (maps_tiles.h:274-277).</summary>
    public List<ObjectPart> TopObjectParts => _topObjectPart;

    /// <summary><c>Maps::Tile::setIndex</c> / <c>GetIndex</c> (maps_tiles.h:120-127).</summary>
    public int Index
    {
        get => _index;
        set => _index = value;
    }

    /// <summary><c>Maps::Tile::GetPassable()</c> (maps_tiles.h:151-154).</summary>
    public ushort Passable => _tilePassabilityDirections;

    /// <summary><c>Maps::Tile::GetGround()</c> (maps_tiles.h:156-159).</summary>
    public int GetGround() => Ground.GetGroundByImageIndex(_terrainImageIndex);

    /// <summary><c>Maps::Tile::isWater()</c> (maps_tiles.h:161-166).</summary>
    public bool IsWater() => _terrainImageIndex < Ground.GRASS_START_IMAGE_INDEX;

    /// <summary><c>Maps::Tile::getTerrainFlags()</c> / <c>getTerrainImageIndex()</c> / <c>setTerrain</c> (maps_tiles.h:324-338).</summary>
    public byte TerrainFlags => _terrainFlags;

    public ushort TerrainImageIndex => _terrainImageIndex;

    public void SetTerrain(ushort terrainImageIndex, byte terrainFlags)
    {
        _terrainFlags = terrainFlags;
        _terrainImageIndex = terrainImageIndex;
    }

    /// <summary><c>Maps::Tile::metadata()</c> (maps_tiles.h:314-322).</summary>
    public uint[] Metadata => _metadata;

    /// <summary><c>Maps::Tile::isPassabilityTransparent()</c> (maps_tiles.cpp:1111-1120).</summary>
    public bool IsPassabilityTransparent()
    {
        foreach (ObjectPart part in _groundObjectPart)
        {
            if (!part.IsPassabilityTransparent())
            {
                return false;
            }
        }

        return _mainObjectPart.IsPassabilityTransparent();
    }

    /// <summary><c>Maps::Tile::isPassableFrom( direction )</c> (maps_tiles.h:172-175).</summary>
    public bool IsPassableFrom(int direction) => (direction & _tilePassabilityDirections) != 0;

    /// <summary>
    /// <c>Maps::Tile::isPassableFrom( direction, fromWater, ignoreFog, heroColor )</c>
    /// (maps_tiles.cpp:1122-1167). The allied hero / allied castle entrance checks
    /// (<c>OBJ_HERO</c> / <c>OBJ_CASTLE</c>) are evaluated once Heroes and Castle exist (M5);
    /// the probe tiles that need this function do not have heroes or castles yet.
    /// </summary>
    public bool IsPassableFrom(int direction, bool fromWater, bool ignoreFog, PlayerColor heroColor)
    {
        if (!ignoreFog && IsFog(heroColor))
        {
            return false;
        }

        bool tileIsWater = IsWater();

        // maps_tiles.cpp:1132-1148.
        if (fromWater)
        {
            if (tileIsWater)
            {
                if (_mainObjectType == Mp2ObjectType.Boat)
                {
                    return false;
                }
            }
            else if (!IsSuitableForDisembarkation())
            {
                return false;
            }
        }
        else if (tileIsWater && _mainObjectType != Mp2ObjectType.Shipwreck && _mainObjectType != Mp2ObjectType.Hero && _mainObjectType != Mp2ObjectType.Boat)
        {
            return false;
        }

        // maps_tiles.cpp:1151-1165: allied heroes and allied castle entrances are unreachable (M5).

        return (direction & _tilePassabilityDirections) != 0;
    }

    /// <summary><c>Maps::Tile::isPassableTo( direction )</c> (maps_tiles.h:181-184).</summary>
    public bool IsPassableTo(int direction) => (direction & _tilePassabilityDirections) != 0;

    /// <summary><c>Maps::Tile::isRoad()</c> (maps_tiles.h:190-193).</summary>
    public bool IsRoad() => _isTileMarkedAsRoad;

    /// <summary><c>Maps::Tile::isStream()</c> (maps_tiles.cpp:1169-1181).</summary>
    public bool IsStream()
    {
        foreach (ObjectPart part in _groundObjectPart)
        {
            if (IsStreamPart(part))
            {
                return true;
            }
        }

        return IsStreamPart(_mainObjectPart);
    }

    private static bool IsStreamPart(in ObjectPart part) =>
        part.IcnType == Mp2ObjectIcnType.Stream
        || (part.IcnType == Mp2ObjectIcnType.ObjnMul2 && (part.IcnIndex < 14 || (part.IcnIndex > 217 && part.IcnIndex < 218 + 14)));

    /// <summary><c>Maps::Tile::isShadow()</c> (maps_tiles.cpp:1183-1186).</summary>
    public bool IsShadow() => TileShadow.IsObjectPartShadow(_mainObjectPart) && _groundObjectPart.All(p => TileShadow.IsObjectPartShadow(p));

    /// <summary><c>Maps::Tile::isSuitableForUltimateArtifact()</c> (maps_tiles.cpp:1027-1046).</summary>
    public bool IsSuitableForUltimateArtifact()
    {
        if (IsWater() || !IsPassableFrom(Direction.CENTER, false, true, PlayerColor.NONE))
        {
            return false;
        }

        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown && !TileShadow.IsObjectPartShadow(_mainObjectPart))
        {
            return false;
        }

        if (_groundObjectPart.Count(p => TileShadow.IsObjectPartShadow(p)) != _groundObjectPart.Count)
        {
            return false;
        }

        if (_topObjectPart.Count(p => TileShadow.IsObjectPartShadow(p)) != _topObjectPart.Count)
        {
            return false;
        }

        return true;
    }

    /// <summary><c>Maps::Tile::isSuitableForDisembarkation()</c> (maps_tiles.cpp:1048-1082).</summary>
    public bool IsSuitableForDisembarkation()
    {
        // Tiles with OBJ_COAST are always suitable for disembarkation.
        if (_mainObjectType == Mp2ObjectType.Coast)
        {
            return true;
        }

        if (_mainObjectType == Mp2ObjectType.Hero)
        {
            return false;
        }

        if (_mainObjectType == Mp2ObjectType.Event)
        {
            return false;
        }

        if (IsWater())
        {
            return false;
        }

        static bool IsObjectPartPassable(in ObjectPart part)
        {
            // Roads, streams and flags are completely passable.
            if (part.IcnType == Mp2ObjectIcnType.Road || part.IcnType == Mp2ObjectIcnType.Stream || part.IcnType == Mp2ObjectIcnType.Flag32)
            {
                return true;
            }

            return part.IsPassabilityTransparent() || TileShadow.IsObjectPartShadow(part);
        }

        return (_mainObjectPart.IcnType == Mp2ObjectIcnType.Unknown || IsObjectPartPassable(_mainObjectPart))
            && _groundObjectPart.All(p => IsObjectPartPassable(p));
    }

    /// <summary><c>Maps::Tile::isSuitableForSummoningBoat()</c> (maps_tiles.cpp:1084-1109).</summary>
    public bool IsSuitableForSummoningBoat()
    {
        if (_mainObjectType == Mp2ObjectType.Hero)
        {
            return false;
        }

        if (_mainObjectType == Mp2ObjectType.Event)
        {
            return false;
        }

        if (!IsWater())
        {
            return false;
        }

        static bool IsObjectPartPassable(in ObjectPart part) =>
            part.IcnType == Mp2ObjectIcnType.Flag32 || part.IsPassabilityTransparent() || TileShadow.IsObjectPartShadow(part);

        return (_mainObjectPart.IcnType == Mp2ObjectIcnType.Unknown || IsObjectPartPassable(_mainObjectPart))
            && _groundObjectPart.All(p => IsObjectPartPassable(p));
    }

    // --- Passability (maps_tiles.cpp:210-340, 583-812, 1122-1167) ------------------------------

    // maps_tiles.cpp:225-262 isShortObject (the switch lists action and non-action spellings).
    private static bool IsShortObject(Mp2ObjectType objectType)
    {
        switch (objectType)
        {
            case Mp2ObjectType.HalflingHole:
            case Mp2ObjectType.NonActionHalflingHole:
            case Mp2ObjectType.LeanTo:
            case Mp2ObjectType.WaterLake:
            case Mp2ObjectType.TarPit:
            case Mp2ObjectType.MercenaryCamp:
            case Mp2ObjectType.NonActionMercenaryCamp:
            case Mp2ObjectType.StandingStones:
            case Mp2ObjectType.ShrineFirstCircle:
            case Mp2ObjectType.ShrineSecondCircle:
            case Mp2ObjectType.ShrineThirdCircle:
            case Mp2ObjectType.MagicGarden:
            case Mp2ObjectType.Ruins:
            case Mp2ObjectType.NonActionRuins:
            case Mp2ObjectType.Sign:
            case Mp2ObjectType.Idol:
            case Mp2ObjectType.StoneLiths:
            case Mp2ObjectType.NonActionStoneLiths:
            case Mp2ObjectType.Wagon:
            case Mp2ObjectType.WagonCamp:
            case Mp2ObjectType.NonActionWagonCamp:
            case Mp2ObjectType.GoblinHut:
            case Mp2ObjectType.FaerieRing:
            case Mp2ObjectType.NonActionFaerieRing:
            case Mp2ObjectType.Barrier:
            case Mp2ObjectType.MagicWell:
            case Mp2ObjectType.NothingSpecial:
                return true;
            default:
                return false;
        }
    }

    // maps_tiles.cpp:265-283 isDetachedObjectType.
    private static bool IsDetachedObjectType(Mp2ObjectType objectType)
    {
        switch (objectType)
        {
            case Mp2ObjectType.Castle:
            case Mp2ObjectType.WagonCamp:
            case Mp2ObjectType.FaerieRing:
            case Mp2ObjectType.Mine:
            case Mp2ObjectType.Sawmill:
            case Mp2ObjectType.WaterAltar:
            case Mp2ObjectType.AirAltar:
            case Mp2ObjectType.FireAltar:
            case Mp2ObjectType.EarthAltar:
                return true;
            default:
                return false;
        }
    }

    // maps_tiles.cpp:286-298 isCombinedObject.
    private static bool IsCombinedObject(Mp2ObjectType objectType)
    {
        switch (objectType)
        {
            case Mp2ObjectType.Trees:
            case Mp2ObjectType.Crater:
                return true;
            default:
                return false;
        }
    }

    /// <summary><c>Maps::Tile::getTileIndependentPassability()</c> (maps_tiles.cpp:583-664).</summary>
    public int GetTileIndependentPassability()
    {
        int passability = Direction.ALL;

        static int GetObjectPartPassability(in ObjectPart part, ref bool isActionObject)
        {
            if (part.IcnType == Mp2ObjectIcnType.Road || part.IcnType == Mp2ObjectIcnType.Stream || part.IcnType == Mp2ObjectIcnType.Flag32)
            {
                // Rivers, streams and flags are completely passable.
                return Direction.ALL;
            }

            Mp2ObjectType type = MapObjectInfo.GetObjectTypeByIcn(part.IcnType, part.IcnIndex);

            if (type == Mp2ObjectType.Abyss && part.IcnType == Mp2ObjectIcnType.ObjnWat2)
            {
                // This object consists of 4 action tiles and a hero cannot move between them.
                if (part.IcnIndex == 89)
                {
                    return Direction.ALL ^ Direction.TOP_RIGHT_CORNER;
                }

                if (part.IcnIndex == 102)
                {
                    return Direction.ALL ^ Direction.TOP_LEFT_CORNER;
                }

                if (part.IcnIndex == 37)
                {
                    return Direction.ALL ^ Direction.BOTTOM_RIGHT_CORNER;
                }

                if (part.IcnIndex == 50)
                {
                    return Direction.ALL ^ Direction.BOTTOM_LEFT_CORNER;
                }

                System.Diagnostics.Debug.Assert(false);
            }

            if (Mp2.IsOffGameActionObject(type))
            {
                isActionObject = true;
                return Mp2.GetActionObjectDirection(type);
            }

            if (type == Mp2ObjectType.Reefs)
            {
                // Reefs are inaccessible.
                return 0;
            }

            if (!part.IsPassabilityTransparent() && !TileShadow.IsObjectPartShadow(part))
            {
                // This is a ground object part which is not a shadow or a part of terrain.
                return Direction.CENTER_ROW | Direction.BOTTOM_ROW;
            }

            return Direction.ALL;
        }

        bool isActionObject = false;
        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown)
        {
            passability &= GetObjectPartPassability(_mainObjectPart, ref isActionObject);
            if (isActionObject)
            {
                return passability;
            }
        }

        for (int i = _groundObjectPart.Count - 1; i >= 0; --i)
        {
            passability &= GetObjectPartPassability(_groundObjectPart[i], ref isActionObject);
            if (isActionObject)
            {
                return passability;
            }
        }

        return passability;
    }

    /// <summary><c>Maps::Tile::setInitialPassability()</c> (maps_tiles.cpp:666-675).</summary>
    public void SetInitialPassability()
    {
        int passability = GetTileIndependentPassability();
        System.Diagnostics.Debug.Assert(passability >= short.MinValue && passability <= ushort.MaxValue);
        _tilePassabilityDirections = (ushort)passability;
    }

    /// <summary><c>Maps::Tile::isDetachedObject()</c> (maps_tiles.cpp:1874-1901).</summary>
    private bool IsDetachedObject()
    {
        Mp2ObjectType objectType = GetMainObjectType(false);
        if (IsDetachedObjectType(objectType))
        {
            return true;
        }

        Mp2ObjectType correctedObjectType = Mp2.GetBaseActionObjectType(objectType);
        if (!IsDetachedObjectType(correctedObjectType))
        {
            return false;
        }

        int mainTileIndex = GetIndexOfMainTile(this);
        if (mainTileIndex == -1)
        {
            return false;
        }

        uint objectUID = World.Get().GetTile(mainTileIndex).MainObjectPart.Uid;
        if (_mainObjectPart.Uid == objectUID)
        {
            return !_mainObjectPart.IsPassabilityTransparent();
        }

        foreach (ObjectPart part in _groundObjectPart)
        {
            if (part.Uid == objectUID)
            {
                return !part.IsPassabilityTransparent();
            }
        }

        return false;
    }

    /// <summary><c>Maps::Tile::getIndexOfMainTile( const Tile & )</c> (maps_tiles.cpp:1820-1872).</summary>
    private static int GetIndexOfMainTile(Tile tile)
    {
        Mp2ObjectType objectType = tile.GetMainObjectType(false);
        Mp2ObjectType correctedObjectType = Mp2.GetBaseActionObjectType(objectType);

        if (correctedObjectType == objectType)
        {
            return tile._index;
        }

        System.Diagnostics.Debug.Assert(correctedObjectType > objectType);

        // A list of UIDs starting from the bottom layer.
        SortedSet<uint> uids = [tile.MainObjectPart.Uid];
        foreach (ObjectPart part in tile.GroundObjectParts)
        {
            uids.Add(part.Uid);
        }

        foreach (ObjectPart part in tile.TopObjectParts)
        {
            uids.Add(part.Uid);
        }

        int tileIndex = tile.Index;
        World world = World.Get();
        int mapWidth = world.Width;
        const int radiusOfSearch = 3;

        // Main tile is usually at the bottom of the object.
        for (int y = radiusOfSearch; y >= -1; --y)
        {
            int offsetX = tileIndex + (y * mapWidth);
            for (int x = -radiusOfSearch; x <= radiusOfSearch; ++x)
            {
                int index = offsetX + x;
                if (MapIndex.IsValidAbsIndex(index))
                {
                    Tile foundTile = world.GetTile(index);
                    if (foundTile.GetMainObjectType(false) != correctedObjectType)
                    {
                        continue;
                    }

                    if (foundTile.MainObjectPart.Uid != 0 && uids.Contains(foundTile.MainObjectPart.Uid))
                    {
                        return foundTile._index;
                    }
                }
            }
        }

        // Most likely we have a broken object put by an editor.
        return -1;
    }

    /// <summary><c>Maps::Tile::updatePassability()</c> (maps_tiles.cpp:677-809).</summary>
    public void UpdatePassability()
    {
        // If the passability is already 0 nothing we need to do.
        if (_tilePassabilityDirections == 0)
        {
            return;
        }

        // This assertion blows up if this method is called more than once!
        System.Diagnostics.Debug.Assert(_tilePassabilityDirections == GetTileIndependentPassability());

        World world = World.Get();

        // Tall objects on the neighbouring tiles affect the diagonal moves to the top.
        if ((_tilePassabilityDirections & Direction.TOP_LEFT) != 0 && MapIndex.IsValidDirection(_index, Direction.LEFT))
        {
            Tile leftTile = world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.LEFT));
            if (leftTile.IsAnyTallObjectOnTile() && (leftTile.GetTileIndependentPassability() & Direction.TOP) == 0)
            {
                _tilePassabilityDirections = (ushort)(_tilePassabilityDirections & ~Direction.TOP_LEFT);
            }
        }

        if ((_tilePassabilityDirections & Direction.TOP_RIGHT) != 0 && MapIndex.IsValidDirection(_index, Direction.RIGHT))
        {
            Tile rightTile = world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.RIGHT));
            if (rightTile.IsAnyTallObjectOnTile() && (rightTile.GetTileIndependentPassability() & Direction.TOP) == 0)
            {
                _tilePassabilityDirections = (ushort)(_tilePassabilityDirections & ~Direction.TOP_RIGHT);
            }
        }

        // Get object type but ignore heroes as they are "temporary" objects.
        Mp2ObjectType objectType = GetMainObjectType(false);
        if (Mp2.IsOffGameActionObject(objectType))
        {
            return;
        }

        if (IsShadow())
        {
            return;
        }

        if (_mainObjectPart.IcnType == Mp2ObjectIcnType.Unknown)
        {
            return;
        }

        if (_mainObjectPart.IsPassabilityTransparent())
        {
            return;
        }

        // Check the tile located below the object, which may affect the passability.
        if (!MapIndex.IsValidDirection(_index, Direction.BOTTOM))
        {
            _tilePassabilityDirections = 0;
            return;
        }

        Tile bottomTile = world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.BOTTOM));

        // An object on land with a water tile below is impassable (no disembarkation).
        if (!IsWater() && bottomTile.IsWater())
        {
            _tilePassabilityDirections = 0;
            return;
        }

        // If a bottom tile has the same object ID then this tile is a continuation of the same object.
        List<uint> tileUIDs = [];
        System.Diagnostics.Debug.Assert(_mainObjectPart.Uid != 0);
        tileUIDs.Add(_mainObjectPart.Uid);

        foreach (ObjectPart part in _groundObjectPart)
        {
            if (!part.IsPassabilityTransparent())
            {
                System.Diagnostics.Debug.Assert(part.Uid != 0);
                tileUIDs.Add(part.Uid);
            }
        }

        foreach (uint objectId in tileUIDs)
        {
            if (bottomTile.DoesObjectExist(objectId))
            {
                _tilePassabilityDirections = 0;
                return;
            }
        }

        Mp2ObjectType bottomTileObjectType = bottomTile.GetMainObjectType(false);
        if (Mp2.IsOffGameActionObject(bottomTileObjectType) && (bottomTile.GetTileIndependentPassability() & Direction.TOP) != 0)
        {
            return;
        }

        // Count objects excluding shadows, roads, river streams and flags.
        int validBottomLayerObjects = 0;
        foreach (ObjectPart part in _groundObjectPart)
        {
            if (TileShadow.IsObjectPartShadow(part))
            {
                continue;
            }

            if (part.IcnType != Mp2ObjectIcnType.Road && part.IcnType != Mp2ObjectIcnType.Stream && part.IcnType != Mp2ObjectIcnType.Flag32)
            {
                ++validBottomLayerObjects;
            }
        }

        bool singleObjectTile = validBottomLayerObjects == 0 && _topObjectPart.Count == 0 && bottomTile._mainObjectPart.IcnType != _mainObjectPart.IcnType;

        if (!singleObjectTile && !IsDetachedObject() && bottomTile._mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown
            && !bottomTile._mainObjectPart.IsPassabilityTransparent())
        {
            Mp2ObjectType correctedObjectType = Mp2.GetBaseActionObjectType(bottomTileObjectType);

            if (Mp2.IsOffGameActionObject(bottomTileObjectType) || Mp2.IsOffGameActionObject(correctedObjectType))
            {
                if (!IsShortObject(bottomTileObjectType) && !IsShortObject(correctedObjectType))
                {
                    // The object on the tile below is considered tall: this tile is marked impassable.
                    _tilePassabilityDirections = 0;
                }

                return;
            }

            if (IsShortObject(bottomTileObjectType)
                || (!bottomTile.ContainsAnyObjectIcnType(GetValidObjectIcnTypes()) && (IsCombinedObject(objectType) || IsCombinedObject(bottomTileObjectType))))
            {
                // Allow access.
            }
            else
            {
                _tilePassabilityDirections = 0;
            }
        }
    }

    /// <summary><c>Maps::Tile::updatePriceOfLoyaltyObjectType</c> (maps_tiles.cpp:325-347, anonymous namespace).</summary>
    private static bool UpdatePriceOfLoyaltyObjectType(in ObjectPart part, Tile tile)
    {
        // The Price of Loyalty object should belong to a certain ICN type.
        switch (part.IcnType)
        {
            case Mp2ObjectIcnType.XLoc1:
            case Mp2ObjectIcnType.XLoc2:
            case Mp2ObjectIcnType.XLoc3:
                break;
            default:
                return false;
        }

        ObjectPartInfo? objectPart = MapObjectInfo.GetObjectPartByIcn(part.IcnType, part.IcnIndex);
        if (objectPart is null)
        {
            return false;
        }

        if (objectPart.ObjectType == Mp2ObjectType.None)
        {
            tile.UpdateObjectType();
            return true;
        }

        tile.SetMainObjectType(objectPart.ObjectType);
        return true;
    }

    // maps_tiles.cpp:211-218 isValidReefsSprite.
    private static bool IsValidReefsSprite(Mp2ObjectIcnType objectIcnType, byte icnIndex) =>
        objectIcnType == Mp2ObjectIcnType.XLoc2 && icnIndex >= 111 && icnIndex <= 135;

    /// <summary><c>Maps::Tile::fixMP2MapTileObjectType( Tile & )</c> (maps_tiles.cpp:1341-1468).</summary>
    public static void FixMP2MapTileObjectType(Tile tile)
    {
        Mp2ObjectType originalObjectType = tile.GetMainObjectType(false);

        // Left tile of a skeleton on Desert should be marked as non-action tile.
        if (originalObjectType == Mp2ObjectType.Skeleton && tile._mainObjectPart.IcnType == Mp2ObjectIcnType.ObjnDsrt && tile._mainObjectPart.IcnIndex == 83)
        {
            tile.SetMainObjectType(Mp2ObjectType.NonActionSkeleton);
            return;
        }

        // Oasis object has 2 top tiles being marked as part of bottom object layer.
        if (originalObjectType == Mp2ObjectType.NonActionOasis && tile._mainObjectPart.IcnType == Mp2ObjectIcnType.ObjnDsrt
            && (tile._mainObjectPart.IcnIndex == 105 || tile._mainObjectPart.IcnIndex == 106))
        {
            tile._topObjectPart.Add(default);
            (tile._topObjectPart[^1], tile._mainObjectPart) = (tile._mainObjectPart, tile._topObjectPart[^1]);
            return;
        }

        // Original Editor marks Reefs as Stones.
        if (originalObjectType == Mp2ObjectType.Rock && IsValidReefsSprite(tile._mainObjectPart.IcnType, tile._mainObjectPart.IcnIndex))
        {
            tile.SetMainObjectType(Mp2ObjectType.Reefs);
            return;
        }

        // Some maps have water tiles with OBJ_COAST, replace it with OBJ_NONE.
        if (originalObjectType == Mp2ObjectType.Coast && tile.IsWater())
        {
            tile.SetMainObjectType(Mp2ObjectType.None);
            return;
        }

        // Random monster placeholder sprites must match the tile object type.
        if (tile._mainObjectPart.IcnType == Mp2ObjectIcnType.Mons32)
        {
            Mp2ObjectType monsterObjectType = originalObjectType;
            byte originalObjectSpriteIndex = tile.MainObjectPart.IcnIndex;
            switch (originalObjectSpriteIndex)
            {
                case 66:
                    monsterObjectType = Mp2ObjectType.RandomMonster;
                    break;
                case 67:
                    monsterObjectType = Mp2ObjectType.RandomMonsterWeak;
                    break;
                case 68:
                    monsterObjectType = Mp2ObjectType.RandomMonsterMedium;
                    break;
                case 69:
                    monsterObjectType = Mp2ObjectType.RandomMonsterStrong;
                    break;
                case 70:
                    monsterObjectType = Mp2ObjectType.RandomMonsterVeryStrong;
                    break;
                default:
                    break;
            }

            if (monsterObjectType != originalObjectType)
            {
                tile.SetMainObjectType(monsterObjectType);
                return;
            }
        }

        // The original maps do not have proper object type for the Price of Loyalty objects.
        switch (originalObjectType)
        {
            case Mp2ObjectType.NonActionExpansionDwelling:
            case Mp2ObjectType.NonActionExpansionObject:
            case Mp2ObjectType.ExpansionDwelling:
            case Mp2ObjectType.ExpansionObject:
                {
                    if (UpdatePriceOfLoyaltyObjectType(tile._mainObjectPart, tile))
                    {
                        return;
                    }

                    foreach (ObjectPart part in tile._groundObjectPart)
                    {
                        if (UpdatePriceOfLoyaltyObjectType(part, tile))
                        {
                            return;
                        }
                    }

                    foreach (ObjectPart part in tile._topObjectPart)
                    {
                        if (UpdatePriceOfLoyaltyObjectType(part, tile))
                        {
                            return;
                        }
                    }

                    break;
                }

            default:
                break;
        }
    }

    // --- Object part management (maps_tiles.cpp:811-903, 1470-1617) -----------------------------

    /// <summary><c>Maps::Tile::doesObjectExist</c> (maps_tiles.cpp:811-819).</summary>
    public bool DoesObjectExist(uint uid)
    {
        if (_mainObjectPart.Uid == uid && !_mainObjectPart.IsPassabilityTransparent())
        {
            return true;
        }

        return _groundObjectPart.Any(part => part.Uid == uid && !part.IsPassabilityTransparent());
    }

    /// <summary><c>Maps::Tile::isSpriteRoad</c> (maps_tiles.cpp:821-842).</summary>
    public static bool IsSpriteRoad(Mp2ObjectIcnType objectIcnType, byte imageIndex)
    {
        switch (objectIcnType)
        {
            case Mp2ObjectIcnType.Road:
                return imageIndex is 0 or 2 or 3 or 4 or 5 or 6 or 7 or 9 or 12 or 13 or 14 or 16 or 17 or 18 or 19 or 20 or 21 or 26 or 28 or 29
                    or 30 or 31 or 32 or 33 or 34 or 35 or 36 or 37 or 38 or 39 or 40 or 41 or 42 or 43 or 44 or 45 or 46 or 47 or 48;
            case Mp2ObjectIcnType.ObjnTown:
                return imageIndex is 13 or 29 or 45 or 61 or 77 or 93 or 109 or 125 or 141 or 157 or 173 or 189;
            case Mp2ObjectIcnType.ObjnTwrd:
                return imageIndex is 13 or 29;
            default:
                return false;
        }
    }

    /// <summary><c>Maps::Tile::pushGroundObjectPart</c> (maps_tiles.cpp:844-851).</summary>
    public void PushGroundObjectPart(ObjectPart part)
    {
        if (IsSpriteRoad(part.IcnType, part.IcnIndex))
        {
            _isTileMarkedAsRoad = true;
        }

        _groundObjectPart.Add(part);
    }

    /// <summary><c>Maps::Tile::pushTopObjectPart</c> (maps_tiles.h:259-262).</summary>
    public void PushTopObjectPart(ObjectPart part) => _topObjectPart.Add(part);

    /// <summary><c>Maps::Tile::moveMainObjectPartToGroundLevel</c> (maps_tiles.h:279-285).</summary>
    public void MoveMainObjectPartToGroundLevel()
    {
        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown)
        {
            _groundObjectPart.Add(_mainObjectPart);
            _mainObjectPart = default;
        }
    }

    /// <summary><c>Maps::Tile::sortObjectParts</c> (maps_tiles.cpp:853-889).</summary>
    public void SortObjectParts()
    {
        if (_groundObjectPart.Count == 0)
        {
            return;
        }

        // maps_tiles.cpp:861-863: push the main part back into the container.
        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown)
        {
            _groundObjectPart.Insert(0, _mainObjectPart);
        }

        // maps_tiles.cpp:866: sort by internal layers (std::list::sort is stable, descending layer).
        StableSortDescending(_groundObjectPart);

        // maps_tiles.cpp:868-886: the last element that is not a flag becomes the main object part.
        if (_groundObjectPart.Count > 0)
        {
            for (int i = _groundObjectPart.Count - 1; i >= 0; --i)
            {
                if (_groundObjectPart[i].IcnType != Mp2ObjectIcnType.Flag32)
                {
                    ObjectPart highest = _groundObjectPart[i];
                    _groundObjectPart[i] = _mainObjectPart;
                    _mainObjectPart = highest;
                    _groundObjectPart.RemoveAt(i);
                    break;
                }
            }
        }
    }

    private static void StableSortDescending(List<ObjectPart> list)
    {
        // std::list::sort is stable: use an insertion sort to keep the same order for equal keys.
        for (int i = 1; i < list.Count; ++i)
        {
            ObjectPart current = list[i];
            int j = i - 1;
            while (j >= 0 && list[j].LayerType < current.LayerType)
            {
                list[j + 1] = list[j];
                --j;
            }

            list[j + 1] = current;
        }
    }

    /// <summary><c>Maps::Tile::getGroundObjectPart( uid )</c> / <c>getTopObjectPart( uid )</c> (maps_tiles.cpp:891-903).</summary>
    public int GetGroundObjectPartIndex(uint uid)
    {
        for (int i = 0; i < _groundObjectPart.Count; ++i)
        {
            if (_groundObjectPart[i].Uid == uid)
            {
                return i;
            }
        }

        return -1;
    }

    public int GetTopObjectPartIndex(uint uid)
    {
        for (int i = 0; i < _topObjectPart.Count; ++i)
        {
            if (_topObjectPart[i].Uid == uid)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary><c>Maps::Tile::removeObjects</c> (maps_tiles.cpp:1531-1543).</summary>
    public void RemoveObjects(Mp2ObjectIcnType objectIcnType)
    {
        _groundObjectPart.RemoveAll(part => part.IcnType == objectIcnType);
        _topObjectPart.RemoveAll(part => part.IcnType == objectIcnType);

        if (_mainObjectPart.IcnType == objectIcnType)
        {
            _mainObjectPart = default;
        }

        UpdateRoadFlag();
    }

    /// <summary><c>Maps::Tile::replaceObject</c> (maps_tiles.cpp:1545-1569).</summary>
    public void ReplaceObject(uint objectUid, Mp2ObjectIcnType originalObjectIcnType, Mp2ObjectIcnType newObjectIcnType, byte originalImageIndex, byte newImageIndex)
    {
        for (int i = 0; i < _groundObjectPart.Count; ++i)
        {
            ObjectPart part = _groundObjectPart[i];
            if (part.Uid == objectUid && part.IcnType == originalObjectIcnType && part.IcnIndex == originalImageIndex)
            {
                part.IcnType = newObjectIcnType;
                part.IcnIndex = newImageIndex;
                _groundObjectPart[i] = part;
                return;
            }
        }

        for (int i = 0; i < _topObjectPart.Count; ++i)
        {
            ObjectPart part = _topObjectPart[i];
            if (part.Uid == objectUid && part.IcnType == originalObjectIcnType && part.IcnIndex == originalImageIndex)
            {
                part.IcnType = newObjectIcnType;
                part.IcnIndex = newImageIndex;
                _topObjectPart[i] = part;
                return;
            }
        }

        if (_mainObjectPart.Uid == objectUid && _mainObjectPart.IcnType == originalObjectIcnType && _mainObjectPart.IcnIndex == originalImageIndex)
        {
            _mainObjectPart.IcnType = newObjectIcnType;
            _mainObjectPart.IcnIndex = newImageIndex;
        }
    }

    /// <summary><c>Maps::Tile::updateObjectImageIndex</c> (maps_tiles.cpp:1571-1594).</summary>
    public void UpdateObjectImageIndex(uint objectUid, Mp2ObjectIcnType objectIcnType, int imageIndexOffset)
    {
        for (int i = 0; i < _groundObjectPart.Count; ++i)
        {
            ObjectPart part = _groundObjectPart[i];
            if (part.Uid == objectUid && part.IcnType == objectIcnType)
            {
                part.IcnIndex = unchecked((byte)(part.IcnIndex + imageIndexOffset));
                _groundObjectPart[i] = part;
                return;
            }
        }

        for (int i = 0; i < _topObjectPart.Count; ++i)
        {
            ObjectPart part = _topObjectPart[i];
            if (part.Uid == objectUid && part.IcnType == objectIcnType)
            {
                part.IcnIndex = unchecked((byte)(part.IcnIndex + imageIndexOffset));
                _topObjectPart[i] = part;
                return;
            }
        }

        if (_mainObjectPart.Uid == objectUid && _mainObjectPart.IcnType == objectIcnType)
        {
            _mainObjectPart.IcnIndex = unchecked((byte)(_mainObjectPart.IcnIndex + imageIndexOffset));
        }
    }

    /// <summary><c>Maps::Tile::updateTileObjectIcnIndex</c> (maps_tiles.cpp:1606-1617).</summary>
    public static void UpdateTileObjectIcnIndex(Tile tile, uint uid, byte newIndex)
    {
        int index = tile.GetGroundObjectPartIndex(uid);
        if (index >= 0)
        {
            ObjectPart part = tile._groundObjectPart[index];
            part.IcnIndex = newIndex;
            tile._groundObjectPart[index] = part;
        }
        else if (tile._mainObjectPart.Uid == uid)
        {
            tile._mainObjectPart.IcnIndex = newIndex;
        }

        tile.UpdateRoadFlag();
    }

    /// <summary><c>Maps::Tile::removeObjectPartsByUID</c> (maps_tiles.cpp:1470-1529).</summary>
    public bool RemoveObjectPartsByUID(uint objectUID)
    {
        bool isObjectPartRemoved = false;

        if (_groundObjectPart.RemoveAll(v => v.Uid == objectUID) > 0)
        {
            isObjectPartRemoved = true;
        }

        if (_topObjectPart.RemoveAll(v => v.Uid == objectUID) > 0)
        {
            isObjectPartRemoved = true;
        }

        if (_mainObjectPart.Uid == objectUID)
        {
            _mainObjectPart = default;

            // maps_tiles.cpp:1489-1491: re-sort so the remaining part with the highest priority becomes the main part.
            SortObjectParts();

            isObjectPartRemoved = true;
        }

        if (isObjectPartRemoved)
        {
            // Since an object part was removed we have to update main object type.
            UpdateObjectType();

            SetInitialPassability();

            // The remove of the object part may also affect passability on the surrounding tiles.
            World world = World.Get();
            List<int> tilesAround = MapIndex.GetAroundIndexes(_index, 1);
            foreach (int tileIndex in tilesAround)
            {
                world.GetTile(tileIndex).SetInitialPassability();
            }

            UpdatePassability();
            foreach (int tileIndex in tilesAround)
            {
                world.GetTile(tileIndex).UpdatePassability();
            }

            // maps_tiles.cpp:1515-1522: the hero under the object is re-attached in M5.
        }

        return isObjectPartRemoved;
    }

    /// <summary><c>Maps::Tile::getObjectPartWithFlag</c> (maps_tiles.cpp:1188-1203).</summary>
    private int GetObjectPartWithFlagIndex(uint uid, bool ground)
    {
        List<ObjectPart> list = ground ? _groundObjectPart : _topObjectPart;
        for (int i = 0; i < list.Count; ++i)
        {
            if (list[i].Uid == uid && list[i].IcnType == Mp2ObjectIcnType.Flag32)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary><c>Maps::Tile::updateFlag</c> (maps_tiles.cpp:1302-1323).</summary>
    private void UpdateFlag(PlayerColor color, byte objectSpriteIndex, uint uid, bool setOnUpperLayer)
    {
        if (color == PlayerColor.NONE)
        {
            _groundObjectPart.RemoveAll(part => part.Uid == uid && part.IcnType == Mp2ObjectIcnType.Flag32);
            _topObjectPart.RemoveAll(part => part.Uid == uid && part.IcnType == Mp2ObjectIcnType.Flag32);
            return;
        }

        int groundIndex = GetObjectPartWithFlagIndex(uid, true);
        if (groundIndex >= 0)
        {
            ObjectPart part = _groundObjectPart[groundIndex];
            part.IcnIndex = objectSpriteIndex;
            _groundObjectPart[groundIndex] = part;
            return;
        }

        int topIndex = GetObjectPartWithFlagIndex(uid, false);
        if (topIndex >= 0)
        {
            ObjectPart part = _topObjectPart[topIndex];
            part.IcnIndex = objectSpriteIndex;
            _topObjectPart[topIndex] = part;
            return;
        }

        if (setOnUpperLayer)
        {
            _topObjectPart.Add(new ObjectPart(ObjectLayerType.ObjectLayer, uid, Mp2ObjectIcnType.Flag32, objectSpriteIndex));
        }
        else
        {
            _groundObjectPart.Add(new ObjectPart(ObjectLayerType.ObjectLayer, uid, Mp2ObjectIcnType.Flag32, objectSpriteIndex));
        }
    }

    /// <summary><c>Maps::Tile::setOwnershipFlag</c> (maps_tiles.cpp:1205-1300).</summary>
    public void SetOwnershipFlag(Mp2ObjectType objectType, PlayerColor color)
    {
        // All flags in FLAG32.ICN are the same except for their offset.
        byte objectSpriteIndex = 6;

        switch (color)
        {
            case PlayerColor.NONE:
                break;
            case PlayerColor.BLUE:
                objectSpriteIndex = 0;
                break;
            case PlayerColor.GREEN:
                objectSpriteIndex = 1;
                break;
            case PlayerColor.RED:
                objectSpriteIndex = 2;
                break;
            case PlayerColor.YELLOW:
                objectSpriteIndex = 3;
                break;
            case PlayerColor.ORANGE:
                objectSpriteIndex = 4;
                break;
            case PlayerColor.PURPLE:
                objectSpriteIndex = 5;
                break;
            default:
                break;
        }

        World world = World.Get();
        switch (objectType)
        {
            case Mp2ObjectType.Mine:
                objectSpriteIndex += 14;
                world.GetTile(_index).UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, true);
                break;

            case Mp2ObjectType.Lighthouse:
                objectSpriteIndex += 49;
                if (MapIndex.IsValidDirection(_index, Direction.LEFT))
                {
                    world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.LEFT)).UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, false);
                }

                objectSpriteIndex += 7;
                UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, false);
                break;

            case Mp2ObjectType.AlchemistLab:
                objectSpriteIndex += 21;
                if (MapIndex.IsValidDirection(_index, Direction.TOP))
                {
                    world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.TOP)).UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, true);
                }

                break;

            case Mp2ObjectType.Sawmill:
                objectSpriteIndex += 28;
                if (MapIndex.IsValidDirection(_index, Direction.TOP_RIGHT))
                {
                    world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.TOP_RIGHT)).UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, true);
                }

                break;

            case Mp2ObjectType.Castle:
                // Neutral castles always have flags on both sides of the gate.
                if (color == PlayerColor.NONE)
                {
                    color = PlayerColor.UNUSED;
                }

                objectSpriteIndex *= 2;
                if (MapIndex.IsValidDirection(_index, Direction.LEFT))
                {
                    world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.LEFT)).UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, true);
                }

                objectSpriteIndex += 1;
                if (MapIndex.IsValidDirection(_index, Direction.RIGHT))
                {
                    world.GetTile(MapIndex.GetDirectionIndex(_index, Direction.RIGHT)).UpdateFlag(color, objectSpriteIndex, _mainObjectPart.Uid, true);
                }

                break;

            default:
                break;
        }
    }

    /// <summary><c>Maps::Tile::updateRoadFlag</c> (maps_tiles.cpp:1325-1339).</summary>
    public void UpdateRoadFlag()
    {
        _isTileMarkedAsRoad = IsSpriteRoad(_mainObjectPart.IcnType, _mainObjectPart.IcnIndex);

        if (_isTileMarkedAsRoad)
        {
            return;
        }

        foreach (ObjectPart part in _groundObjectPart)
        {
            if (IsSpriteRoad(part.IcnType, part.IcnIndex))
            {
                _isTileMarkedAsRoad = true;
                return;
            }
        }
    }

    // --- Flags, fog and ownership (maps_tiles.h:215-256) ---------------------------------------

    public PlayerColor BoatOwnerColor => _boatOwnerColor;

    /// <summary><c>Maps::Tile::resetBoatOwnerColor</c> (maps_tiles.h:215-218).</summary>
    public void ResetBoatOwnerColor() => _boatOwnerColor = PlayerColor.NONE;

    /// <summary><c>Maps::Tile::setBoat</c> (maps_tiles.cpp:484-550).</summary>
    public void SetBoat(int direction, PlayerColor color)
    {
        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown)
        {
            // maps_tiles.cpp:486-489: preserve the rendering order, the main object goes to the front.
            _groundObjectPart.Insert(0, _mainObjectPart);
        }

        SetMainObjectType(Mp2ObjectType.Boat);

        _mainObjectPart = default;
        _mainObjectPart.LayerType = ObjectLayerType.ObjectLayer;
        _mainObjectPart.IcnType = Mp2ObjectIcnType.Boat32;

        // maps_tiles.cpp:503-532: left-side sprites have to be flipped, add 128 to the index.
        _mainObjectPart.IcnIndex = direction switch
        {
            Direction.TOP => 0,
            Direction.TOP_RIGHT => 9,
            Direction.RIGHT => 18,
            Direction.BOTTOM_RIGHT => 27,
            Direction.BOTTOM => 36,
            Direction.BOTTOM_LEFT => 27 + 128,
            Direction.LEFT => 18 + 128,
            Direction.TOP_LEFT => 9 + 128,
            _ => 18,
        };

        _mainObjectPart.Uid = WorldObjectUid.GetNew();
        _boatOwnerColor = color;
    }

    /// <summary><c>Maps::Tile::getBoatDirection</c> (maps_tiles.cpp:552-581).</summary>
    public int GetBoatDirection()
    {
        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Boat32)
        {
            return Direction.UNKNOWN;
        }

        return _mainObjectPart.IcnIndex switch
        {
            0 => Direction.TOP,
            9 => Direction.TOP_RIGHT,
            18 => Direction.RIGHT,
            27 => Direction.BOTTOM_RIGHT,
            36 => Direction.BOTTOM,
            27 + 128 => Direction.BOTTOM_LEFT,
            18 + 128 => Direction.LEFT,
            9 + 128 => Direction.TOP_LEFT,
            _ => Direction.UNKNOWN,
        };
    }

    /// <summary><c>Maps::Tile::ClearFog</c> (maps_tiles.cpp:1596-1604).</summary>
    public void ClearFog(int colors)
    {
        _fogColors &= ~colors;

        // maps_tiles.cpp:1600-1603: reset the pathfinder(s) – the pathfinder is M4.4.
        World.Get().ResetPathfinder();
    }

    /// <summary><c>Maps::Tile::isFog( const PlayerColor color )</c> (maps_tiles.h:301-304).</summary>
    public bool IsFog(PlayerColor color) => (_fogColors & (int)color) != 0;

    /// <summary><c>Maps::Tile::isFog( const PlayerColorsSet colors )</c> (maps_tiles.h:306-310).</summary>
    public bool IsFog(int colors) => (_fogColors & colors) == colors;

    public int FogColors => _fogColors;

    /// <summary><c>Maps::Tile::getFogDirection</c> / <c>setFogDirection</c> (maps_tiles.h:252-255, 356-359).</summary>
    public ushort FogDirection
    {
        get => _fogDirection;
        set => _fogDirection = value;
    }

    /// <summary><c>Maps::Tile::GetRegion</c> / <c>UpdateRegion</c> (maps_tiles.h:233-241).</summary>
    public uint Region
    {
        get => _region;
        set => _region = _tilePassabilityDirections != Direction.UNKNOWN ? value : RegionNodeBlocked;
    }

    // --- Queries (maps_tiles.cpp:1703-1903) ----------------------------------------------------

    /// <summary><c>Maps::Tile::getObjectIdByObjectIcnType</c> (maps_tiles.cpp:1703-1722).</summary>
    public uint GetObjectIdByObjectIcnType(Mp2ObjectIcnType objectIcnType)
    {
        if (_mainObjectPart.IcnType == objectIcnType)
        {
            return _mainObjectPart.Uid;
        }

        foreach (ObjectPart part in _groundObjectPart)
        {
            if (part.IcnType == objectIcnType)
            {
                return part.Uid;
            }
        }

        foreach (ObjectPart part in _topObjectPart)
        {
            if (part.IcnType == objectIcnType)
            {
                return part.Uid;
            }
        }

        return 0;
    }

    /// <summary><c>Maps::Tile::getValidObjectIcnTypes</c> (maps_tiles.cpp:1724-1747).</summary>
    internal List<Mp2ObjectIcnType> GetValidObjectIcnTypes()
    {
        List<Mp2ObjectIcnType> objectIcnTypes = [];

        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown)
        {
            objectIcnTypes.Add(_mainObjectPart.IcnType);
        }

        foreach (ObjectPart part in _groundObjectPart)
        {
            objectIcnTypes.Add(part.IcnType);
        }

        foreach (ObjectPart part in _topObjectPart)
        {
            objectIcnTypes.Add(part.IcnType);
        }

        return objectIcnTypes;
    }

    /// <summary><c>Maps::Tile::containsAnyObjectIcnType</c> (maps_tiles.cpp:1749-1770).</summary>
    public bool ContainsAnyObjectIcnType(IReadOnlyList<Mp2ObjectIcnType> objectIcnTypes)
    {
        foreach (Mp2ObjectIcnType objectIcnType in objectIcnTypes)
        {
            if (_mainObjectPart.IcnType == objectIcnType)
            {
                return true;
            }

            foreach (ObjectPart part in _groundObjectPart)
            {
                if (part.IcnType == objectIcnType)
                {
                    return true;
                }
            }

            foreach (ObjectPart part in _topObjectPart)
            {
                if (part.IcnType == objectIcnType)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary><c>Maps::Tile::containsSprite</c> (maps_tiles.cpp:1772-1785).</summary>
    public bool ContainsSprite(Mp2ObjectIcnType objectIcnType, uint imageIdx)
    {
        if (_mainObjectPart.IcnType == objectIcnType && imageIdx == _mainObjectPart.IcnIndex)
        {
            return true;
        }

        if (_groundObjectPart.Any(part => part.IcnType == objectIcnType && imageIdx == part.IcnIndex))
        {
            return true;
        }

        return _topObjectPart.Any(part => part.IcnType == objectIcnType && imageIdx == part.IcnIndex);
    }

    /// <summary><c>Maps::Tile::isAnyTallObjectOnTile</c> (maps_tiles.cpp:1787-1818).</summary>
    public bool IsAnyTallObjectOnTile()
    {
        if (!MapIndex.IsValidDirection(_index, Direction.TOP))
        {
            // This tile is on the first row: any object on this tile cannot be tall.
            return false;
        }

        List<uint> objectUids = [];
        if (_mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown && !_mainObjectPart.IsPassabilityTransparent())
        {
            objectUids.Add(_mainObjectPart.Uid);
        }

        foreach (ObjectPart part in _groundObjectPart)
        {
            if (!part.IsPassabilityTransparent())
            {
                objectUids.Add(part.Uid);
            }
        }

        Tile topTile = World.Get().GetTile(MapIndex.GetDirectionIndex(_index, Direction.TOP));
        foreach (uint uid in objectUids)
        {
            foreach (ObjectPart part in topTile._topObjectPart)
            {
                if (part.Uid == uid)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // --- Deserialization helpers ---------------------------------------------------------------

    /// <summary>The <c>Heroes::UNKNOWN</c> occupant id default (maps_tiles.h:417).</summary>
    public byte OccupantHeroId => _occupantHeroId;

    /// <summary><c>Maps::Tile::getIndex( ... )</c> – see <see cref="Index"/>.</summary>
    public override string ToString() => $"Tile {_index} type={(ushort)_mainObjectType}";
}
