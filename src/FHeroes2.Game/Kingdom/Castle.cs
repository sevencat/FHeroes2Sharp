using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Castle</c> (fheroes2 <c>src/fheroes2/castle/castle.h:125-</c>, <c>castle.cpp</c>).
/// </summary>
/// <remarks>
/// M4.1c needs the castle only as a map object with a position, race and owner colour to
/// register the MP2 castle table and the captured-object colours; the full castle model
/// (buildings, garrison, LoadFromMP2, ...) is part of M5/M6.
/// </remarks>
public class Castle : MapPosition
{
    /// <summary><c>Castle::maxNumOfDwellings</c> (castle.h:129).</summary>
    public const int MaxNumOfDwellings = 6;

    // castle.h:131-136 BitModes.
    public const uint UNUSED_ALLOW_CASTLE_CONSTRUCTION = 1u << 1;
    public const uint CUSTOM_ARMY = 1u << 2;
    public const uint ALLOW_TO_BUILD_TODAY = 1u << 3;

    private int _race;
    private PlayerColor _color = PlayerColor.NONE;
    private uint _constructedBuildings;
    private uint _disabledBuildings;
    private string _name = string.Empty;
    private Army _army = new();

    public Castle(int posX, int posY, int race)
    {
        SetCenter(new Point(posX, posY));
        _race = race;
    }

    public int GetRace() => _race;

    public PlayerColor GetColor() => _color;

    public void SetColor(PlayerColor color) => _color = color;

    /// <summary><c>Castle::isCastle()</c> (castle.h:178-181): <c>( _constructedBuildings &amp; BUILD_CASTLE ) != 0</c>.</summary>
    public bool IsCastle => (_constructedBuildings & BuildingType.BUILD_CASTLE) != 0;

    /// <summary>The town/castle distinction of <c>Castle::PredicateIsTown</c> (castle.h:355-358).</summary>
    public bool IsTown => !IsCastle;

    /// <summary><c>Castle::isBuild( const uint32_t buildingType )</c> (castle.h:321-324).</summary>
    public bool IsBuild(uint buildingType) => (_constructedBuildings & buildingType) != 0;

    /// <summary><c>Castle::isBuildingDisabled( const uint32_t buildingType )</c> (castle.h:377-380).</summary>
    public bool IsBuildingDisabled(uint buildingType) => (_disabledBuildings & buildingType) != 0;

    /// <summary><c>Castle::isNecromancyShrineBuild()</c> (castle.h:191-194).</summary>
    public bool IsNecromancyShrineBuild() => _race == Race.NECR && (BuildingType.BUILD_SHRINE & _constructedBuildings) != 0;

    /// <summary><c>Castle::HaveLibraryCapability()</c> (castle.h:223-226).</summary>
    public bool HaveLibraryCapability() => _race == Race.WZRD;

    /// <summary><c>Castle::isLibraryBuilt()</c> (castle.h:228-231).</summary>
    public bool IsLibraryBuilt() => _race == Race.WZRD && IsBuild(BuildingType.BUILD_SPEC);

    /// <summary><c>Castle::isFortificationBuilt()</c> (castle.h:238-241).</summary>
    public bool IsFortificationBuilt() => _race == Race.KNGT && IsBuild(BuildingType.BUILD_SPEC);

    /// <summary><c>Castle::GetArmy()</c> (castle.h:243-251).</summary>
    public Army GetArmy() => _army;

    /// <summary><c>Castle::GetControl()</c> (castle.cpp:2187-2192): neutral castles are always AI controlled.</summary>
    public int GetControl() =>
        (PlayerColors.All & (int)GetColor()) != 0 ? GetKingdom().GetControl() : PlayerControl.AI;

    /// <summary><c>Castle::GetKingdom()</c> (color.cpp: GetKingdom) is used by GetControl.</summary>
    private Kingdom GetKingdom() => World.Get().GetKingdom(GetColor());

    /// <summary><c>Castle::GetName()</c> (castle.h:206-209).</summary>
    public string GetName() => _name;

    /// <summary><c>Castle::CountBuildings()</c> (castle.cpp:564-585): counts the constructed buildings.</summary>
    public uint CountBuildings()
    {
        uint tavern = BuildingType.BUILD_TAVERN;
        if (_race == Race.NECR)
        {
            GameVersion version = Settings.Get().GetCurrentMapInfo().Version;
            if (version == GameVersion.PRICE_OF_LOYALTY || version == GameVersion.RESURRECTION)
            {
                tavern = BuildingType.BUILD_SHRINE;
            }
            else
            {
                tavern = BuildingType.BUILD_NOTHING;
            }
        }

        uint mask = BuildingType.BUILD_THIEVESGUILD | tavern | BuildingType.BUILD_SHIPYARD | BuildingType.BUILD_WELL | BuildingType.BUILD_STATUE
            | BuildingType.BUILD_LEFTTURRET | BuildingType.BUILD_RIGHTTURRET | BuildingType.BUILD_MARKETPLACE | BuildingType.BUILD_WEL2 | BuildingType.BUILD_MOAT
            | BuildingType.BUILD_SPEC | BuildingType.BUILD_CAPTAIN | BuildingType.BUILD_CASTLE | BuildingType.BUILD_MAGEGUILD1 | BuildingType.DWELLING_MONSTER1
            | BuildingType.DWELLING_MONSTER2 | BuildingType.DWELLING_MONSTER3 | BuildingType.DWELLING_MONSTER4 | BuildingType.DWELLING_MONSTER5
            | BuildingType.DWELLING_MONSTER6;

        return (uint)System.Numerics.BitOperations.PopCount(_constructedBuildings & mask);
    }

    /// <summary><c>Castle::GetLevelMageGuild()</c> (castle.cpp:955-969).</summary>
    public int GetLevelMageGuild()
    {
        if ((_constructedBuildings & BuildingType.BUILD_MAGEGUILD5) != 0)
        {
            return 5;
        }

        if ((_constructedBuildings & BuildingType.BUILD_MAGEGUILD4) != 0)
        {
            return 4;
        }

        if ((_constructedBuildings & BuildingType.BUILD_MAGEGUILD3) != 0)
        {
            return 3;
        }

        if ((_constructedBuildings & BuildingType.BUILD_MAGEGUILD2) != 0)
        {
            return 2;
        }

        if ((_constructedBuildings & BuildingType.BUILD_MAGEGUILD1) != 0)
        {
            return 1;
        }

        return 0;
    }

    /// <summary><c>Castle::GetActualDwelling( const uint32_t buildId )</c> (castle.cpp:1931-1958).</summary>
    public uint GetActualDwelling(uint buildId)
    {
        switch (buildId)
        {
            case BuildingType.DWELLING_MONSTER1:
            case BuildingType.DWELLING_UPGRADE2:
            case BuildingType.DWELLING_UPGRADE3:
            case BuildingType.DWELLING_UPGRADE4:
            case BuildingType.DWELLING_UPGRADE5:
            case BuildingType.DWELLING_UPGRADE7:
                return buildId;
            case BuildingType.DWELLING_MONSTER2:
                return (_constructedBuildings & BuildingType.DWELLING_UPGRADE2) != 0 ? BuildingType.DWELLING_UPGRADE2 : buildId;
            case BuildingType.DWELLING_MONSTER3:
                return (_constructedBuildings & BuildingType.DWELLING_UPGRADE3) != 0 ? BuildingType.DWELLING_UPGRADE3 : buildId;
            case BuildingType.DWELLING_MONSTER4:
                return (_constructedBuildings & BuildingType.DWELLING_UPGRADE4) != 0 ? BuildingType.DWELLING_UPGRADE4 : buildId;
            case BuildingType.DWELLING_MONSTER5:
                return (_constructedBuildings & BuildingType.DWELLING_UPGRADE5) != 0 ? BuildingType.DWELLING_UPGRADE5 : buildId;
            case BuildingType.DWELLING_MONSTER6:
                return (_constructedBuildings & BuildingType.DWELLING_UPGRADE7) != 0
                    ? BuildingType.DWELLING_UPGRADE7
                    : ((_constructedBuildings & BuildingType.DWELLING_UPGRADE6) != 0 ? BuildingType.DWELLING_UPGRADE6 : buildId);
            case BuildingType.DWELLING_UPGRADE6:
                return (_constructedBuildings & BuildingType.DWELLING_UPGRADE7) != 0 ? BuildingType.DWELLING_UPGRADE7 : buildId;
            default:
                return BuildingType.BUILD_NOTHING;
        }
    }

    /// <summary><c>Castle::ChangeColor( const PlayerColor newColor )</c> (castle.cpp:949-953).</summary>
    public void ChangeColor(PlayerColor newColor)
    {
        SetColor(newColor);
        // castle.cpp:952: _army.SetColor( newColor ) is ported with Army::SetColor (M5.1e).
    }

    /// <summary><c>Castle::GetStringBuilding( const uint32_t buildingType )</c> (castle.h:336-339).</summary>
    public string GetStringBuilding(uint buildingType) => GetStringBuilding(buildingType, _race);

    /// <summary><c>Castle::GetStringBuilding( const uint32_t buildingType, const int race )</c> (castle.cpp:971-974).</summary>
    public static string GetStringBuilding(uint buildingType, int race) => CastleBuildingInfo.GetBuildingName(race, buildingType);

    /// <summary><c>Castle::GetAttackModificator( const std::string * )</c> (castle.h:296-299): always 0.</summary>
    public int GetAttackModificator(ref string? strs) => 0;

    /// <summary><c>Castle::GetDefenseModificator( const std::string * )</c> (castle.h:301-304): always 0.</summary>
    public int GetDefenseModificator(ref string? strs) => 0;

    /// <summary><c>Castle::GetKnowledgeModificator( const std::string * )</c> (castle.h:308-311): always 0.</summary>
    public int GetKnowledgeModificator(ref string? strs) => 0;

    /// <summary><c>Castle::GetPowerModificator( std::string * strs )</c> (castle.cpp:2003-2017).</summary>
    public int GetPowerModificator(ref string? strs)
    {
        int result = 0;

        if (Race.NECR == _race && IsBuild(BuildingType.BUILD_SPEC))
        {
            const int mod = 2;
            result += mod;
            if (strs is not null)
            {
                strs += GetStringBuilding(BuildingType.BUILD_SPEC, _race);
                FHeroes2.Core.Tools.AppendModifierToString(ref strs, mod);
            }
        }

        return result;
    }

    /// <summary><c>Castle::GetMoraleModificator( std::string * strs )</c> (castle.cpp:2019-2046).</summary>
    public int GetMoraleModificator(ref string? strs)
    {
        int result = Morale.NORMAL;

        // and tavern
        if (IsBuild(BuildingType.BUILD_TAVERN))
        {
            const int mod = 1;
            result += mod;
            if (strs is not null)
            {
                strs += GetStringBuilding(BuildingType.BUILD_TAVERN, _race);
                FHeroes2.Core.Tools.AppendModifierToString(ref strs, mod);
                strs += '\n';
            }
        }

        // and barbarian coliseum
        if (Race.BARB == _race && IsBuild(BuildingType.BUILD_SPEC))
        {
            const int mod = 2;
            result += mod;
            if (strs is not null)
            {
                strs += GetStringBuilding(BuildingType.BUILD_SPEC, _race);
                FHeroes2.Core.Tools.AppendModifierToString(ref strs, mod);
                strs += '\n';
            }
        }

        return result;
    }

    /// <summary><c>Castle::GetLuckModificator( std::string * strs )</c> (castle.cpp:2048-2063).</summary>
    public int GetLuckModificator(ref string? strs)
    {
        int result = Luck.NORMAL;

        if (Race.SORC == _race && IsBuild(BuildingType.BUILD_SPEC))
        {
            const int mod = 2;
            result += mod;
            if (strs is not null)
            {
                strs += GetStringBuilding(BuildingType.BUILD_SPEC, _race);
                FHeroes2.Core.Tools.AppendModifierToString(ref strs, mod);
                strs += '\n';
            }
        }

        return result;
    }

    // Nullable-string convenience overloads (reference default strs = nullptr).
    public int GetAttackModificator() => 0;

    public int GetDefenseModificator() => 0;

    public int GetKnowledgeModificator() => 0;

    public int GetPowerModificator()
    {
        string? unused = null;
        return GetPowerModificator(ref unused);
    }

    public int GetMoraleModificator()
    {
        string? unused = null;
        return GetMoraleModificator(ref unused);
    }

    public int GetLuckModificator()
    {
        string? unused = null;
        return GetLuckModificator(ref unused);
    }

    /// <summary><c>Castle::PredicateIsCastle( const Castle * castle )</c> (castle.h:350-353).</summary>
    public static bool PredicateIsCastle(Castle? castle) => castle is not null && castle.IsCastle;

    /// <summary><c>Castle::PredicateIsTown( const Castle * castle )</c> (castle.h:355-358).</summary>
    public static bool PredicateIsTown(Castle? castle) => castle is not null && !castle.IsCastle;

    /// <summary><c>Castle::PredicateIsBuildBuilding( const Castle * castle, uint32_t buildingType )</c> (castle.h:360-363).</summary>
    public static bool PredicateIsBuildBuilding(Castle? castle, uint buildingType) => castle is not null && castle.IsBuild(buildingType);

    /// <summary>Test/loader hook for setting the constructed building mask (castle.h:431).</summary>
    internal void SetConstructedBuildings(uint buildings) => _constructedBuildings = buildings;

    /// <summary>Test/loader hook for setting the disabled building mask (castle.h:432).</summary>
    internal void SetDisabledBuildings(uint buildings) => _disabledBuildings = buildings;

    /// <summary>
    /// <c>Castle::LoadFromMP2</c> (castle.cpp:102-...). The structure is
    /// <c>MP2::MP2_CASTLE_STRUCTURE_SIZE</c> bytes; the full reader belongs to M5. Until then
    /// only the owner colour byte (offset 0: 0..5 = BLUE..PURPLE, 255 = none) is recorded so
    /// that the captured-object colour table matches the reference.
    /// </summary>
    public void LoadFromMP2(byte[] data)
    {
        if (data.Length > 0)
        {
            _color = data[0] switch
            {
                0 => PlayerColor.BLUE,
                1 => PlayerColor.GREEN,
                2 => PlayerColor.RED,
                3 => PlayerColor.YELLOW,
                4 => PlayerColor.ORANGE,
                5 => PlayerColor.PURPLE,
                _ => PlayerColor.NONE,
            };
        }
    }

    private object? _hero;

    /// <summary><c>Castle::GetHero</c> (castle.h:282-285): the hero inside the castle, or null. The Heroes layer is M5.</summary>
    public object? GetHeroObject() => _hero;

    /// <summary><c>Castle::GetHero() == nullptr</c> check shared by the Town Gate / Town Portal AI code.</summary>
    public bool HasHero() => _hero is not null;

    /// <summary>Sets the hero of the castle (the <c>Castle::SetHero</c> / <c>heroes.Heroes::SetMapsObject</c> side, M5).</summary>
    public void SetHeroObject(object? hero) => _hero = hero;
}

/// <summary>
/// <c>AllCastles</c> (fheroes2 <c>src/fheroes2/castle/castle.h:534-593</c>,
/// <c>castle.cpp:2293-2378</c>): the castles of the map and the tile → castle lookup.
/// </summary>
public sealed class AllCastles
{
    private readonly List<Castle> _castles = [];
    private readonly Dictionary<Point, int> _castleTiles = [];

    public void Init() => Clear();

    public void Clear()
    {
        _castles.Clear();
        _castleTiles.Clear();
    }

    public int Size() => _castles.Count;

    public Castle this[int index] => _castles[index];

    public IEnumerable<Castle> All => _castles;

    /// <summary><c>AllCastles::AddCastle</c> (castle.cpp:2293-2335).</summary>
    public void AddCastle(Castle castle)
    {
        _castles.Add(castle);

        int id = _castles.Count - 1;
        Point center = castle.GetCenter();

        // Castle element positions:
        //          +
        //        +++++
        //        +++++
        //        ++X++
        //        ++ ++
        for (int y = -2; y <= 1; ++y)
        {
            for (int x = -2; x <= 2; ++x)
            {
                if (y == 1 && x == 0)
                {
                    // Do not mark a tile below the castle entrance.
                    continue;
                }

                _castleTiles.TryAdd(new Point(center.X + x, center.Y + y), id);
            }
        }

        _castleTiles.TryAdd(new Point(center.X, center.Y - 3), id);
    }

    /// <summary><c>AllCastles::Get</c> (castle.cpp:2337-2347).</summary>
    public Castle? Get(Point position) => _castleTiles.TryGetValue(position, out int id) ? _castles[id] : null;
}
