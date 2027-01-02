using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>World</c> (fheroes2 <c>src/fheroes2/world/world.h:197-594</c>, <c>world.cpp</c>).
/// </summary>
/// <remarks>
/// M4.1a establishes the singleton and the map dimensions that the <c>Maps::</c> index helpers
/// (<c>maps.cpp:372-410</c>) read through <c>world.w()</c> / <c>world.h()</c>.
/// M4.1b adds the tile storage (<c>vec_tiles</c>, world.h:556) so the <c>Maps::Tile</c> methods
/// can read neighbouring tiles the same way <c>world.getTile( index )</c> does.
/// M4.1c adds the map object / captured object / event containers and
/// <see cref="WorldLoadMap.LoadMapMP2"/>.
/// </remarks>
public sealed partial class World
{
    /// <summary><c>numOfDaysPerWeek</c> (world.h:69).</summary>
    public const uint NumOfDaysPerWeek = 7;

    /// <summary><c>numOfWeeksPerMonth</c> (world.h:71).</summary>
    public const uint NumOfWeeksPerMonth = 4;

    private static readonly Lazy<World> Instance = new(() => new World());

    /// <summary><c>World::Get()</c> (world.cpp:278-283).</summary>
    public static World Get() => Instance.Value;

    /// <summary><c>World::w()</c> (world.h:226-229).</summary>
    public int Width { get; internal set; }

    /// <summary><c>World::h()</c> (world.h:231-234).</summary>
    public int Height { get; internal set; }

    /// <summary><c>vec_tiles</c> (world.h:556): the map tiles in row-major order.</summary>
    public List<Tile> Tiles { get; } = [];

    /// <summary><c>vec_castles</c> (world.h:558).</summary>
    public AllCastles Castles { get; } = new();

    /// <summary><c>_customRumors</c> (world.h:560): the rumors of the map.</summary>
    public List<string> CustomRumors { get; } = [];

    /// <summary><c>vec_eventsday</c> (world.h:561): the timed events of the map.</summary>
    public List<EventDate> EventsDate { get; } = [];

    /// <summary><c>map_captureobj</c> (world.h:564): the capturable objects (index, object type, colour).</summary>
    public CapturedObjects CapturedObjects { get; } = new();

    /// <summary><c>map_objects</c> (world.h:575): the sign / event / sphinx objects by UID.</summary>
    public WorldMapObjects MapObjects { get; } = new();

    /// <summary><c>_day</c> / <c>_week</c> / <c>_month</c> (world.h:568-570).</summary>
    public uint Day { get; internal set; }

    public uint Week { get; internal set; }

    public uint Month { get; internal set; }

    /// <summary><c>_seed</c> (world.h:577): the map seed.</summary>
    public uint Seed { get; internal set; }

    /// <summary><c>World::GetMapSeed()</c> (world.h:504-507).</summary>
    public uint GetMapSeed() => Seed;

    /// <summary><c>World::getSize()</c> (world.h:366-369): overall number of cells of the world map.</summary>
    public int Size => Tiles.Count;

    /// <summary><c>World::getTile( const int32_t tileId )</c> (world.h:254-270).</summary>
    public Tile GetTile(int tileId) => Tiles[tileId];

    /// <summary><c>World::getTile( x, y )</c> (world.h:236-252).</summary>
    public Tile GetTile(int x, int y) => Tiles[(y * Width) + x];

    /// <summary><c>World::getCastle( tilePosition )</c> (world.h:296-309).</summary>
    public Castle? GetCastle(Point tilePosition) => Castles.Get(tilePosition);

    /// <summary><c>World::getCastleCount</c> (world.h:306-309).</summary>
    public int GetCastleCount() => Castles.Size();

    /// <summary><c>World::GetCapturedObject</c> (world.h:456-459).</summary>
    public CapturedObject GetCapturedObject(int index) => CapturedObjects.Get(index);

    /// <summary><c>World::CountCapturedObject</c> (world.h:438-441).</summary>
    public uint CountCapturedObject(Mp2ObjectType obj, PlayerColor color) => CapturedObjects.GetCount(obj, color);

    /// <summary><c>World::CountCapturedMines( const int type, const PlayerColor color )</c> (world.cpp:802-814).</summary>
    public uint CountCapturedMines(int type, PlayerColor color)
    {
        switch (type)
        {
            case Resource.WOOD:
                return CountCapturedObject(Mp2ObjectType.Sawmill, color);
            case Resource.MERCURY:
                return CountCapturedObject(Mp2ObjectType.AlchemistLab, color);
            default:
                break;
        }

        return CapturedObjects.GetCountMines(type, color);
    }

    /// <summary><c>World::ColorCapturedObject</c> (world.h:446-449).</summary>
    public PlayerColor ColorCapturedObject(int index) => CapturedObjects.GetColor(index);

    /// <summary><c>World::CaptureObject</c> (world.cpp:816-829): sets the owner colour of the tile object.</summary>
    public void CaptureObject(int index, PlayerColor color)
    {
        // world.cpp:818: assert( Color::Count( color ) <= 1 ) - the colour is a single bit.
        System.Diagnostics.Debug.Assert(((int)color & ((int)color - 1)) == 0 || color == PlayerColor.NONE);
        Mp2ObjectType objectType = GetTile(index).GetMainObjectType(false);
        CapturedObjects.Set(index, objectType, color);
    }

    /// <summary><c>World::GetMapObject</c> (world.h:479-482).</summary>
    public MapBaseObject? GetMapObject(uint uid) => uid != 0 ? MapObjects.Get(uid) : null;

    /// <summary><c>World::GetMapEvent</c> (world.h:477): the ground event object at the point.</summary>
    public MapEvent? GetMapEvent(Point pos)
    {
        foreach (MapBaseObject obj in MapObjects.Get(pos))
        {
            if (obj is MapEvent mapEvent)
            {
                return mapEvent;
            }
        }

        return null;
    }

    /// <summary><c>World::AddEventDate</c> (world.h:470-473).</summary>
    public void AddEventDate(EventDate eventDate) => EventsDate.Add(eventDate);

    /// <summary><c>heroIdAsWinCondition</c> / <c>heroIdAsLossCondition</c> (world.h:572-573): default Heroes::UNKNOWN = 0.</summary>
    public int HeroIdAsWinCondition { get; internal set; }

    public int HeroIdAsLossCondition { get; internal set; }

    /// <summary><c>_allTeleports</c> (world.h:581): tile indexes of the stone liths per sprite index.</summary>
    public SortedDictionary<byte, List<int>> AllTeleports { get; } = [];

    /// <summary><c>_allWhirlpools</c> (world.h:582): tile indexes of the whirlpool parts per sprite index.</summary>
    public SortedDictionary<byte, List<int>> AllWhirlpools { get; } = [];

    /// <summary><c>_allEyeOfMagi</c> (world.h:583).</summary>
    public List<int> AllEyeOfMagi { get; } = [];

    /// <summary><c>World::getAllEyeOfMagiPositions()</c> (world.h:517-520).</summary>
    public IReadOnlyList<int> GetAllEyeOfMagiPositions() => AllEyeOfMagi;

    /// <summary><c>_waterPercentage</c> / <c>_landRoughness</c> (world.h:585-586), filled by ComputeStaticAnalysis.</summary>
    public byte WaterPercentage { get; internal set; }

    public double LandRoughness { get; internal set; } = 1.0;

    /// <summary><c>_pathfinder</c> (world.h:588): the player's pathfinder.</summary>
    public PlayerWorldPathfinder Pathfinder { get; } = new();

    /// <summary><c>vec_kingdoms</c> (world.h:559): the seven kingdoms of the map.</summary>
    public Kingdoms Kingdoms { get; } = new();

    /// <summary><c>vec_heroes</c> (world.h:557): the heroes of the map. The minimal M4.4d container; the full <c>AllHeroes::Init</c> comes with M5.1.</summary>
    public AllHeroes VecHeroes { get; } = new();

    /// <summary><c>World::InitKingdoms()</c> (world.h:272-275): <c>vec_kingdoms.Init()</c>.</summary>
    public void InitKingdoms() => Kingdoms.Init();

    /// <summary><c>World::GetKingdom( PlayerColor color )</c> (world.h:277-285).</summary>
    public Kingdom GetKingdom(PlayerColor color) => Kingdoms.GetKingdom(color);

    /// <summary><c>World::CountDay</c> (world.h:386-389).</summary>
    public uint CountDay() => Day;

    /// <summary><c>World::CountWeek</c> (world.h:391-394).</summary>
    public uint CountWeek() => Week;

    /// <summary>
    /// <c>World::GetHeroes( const int heroId )</c> (world.h:319-322, <c>vec_heroes.Get( heroId )</c>):
    /// the hero of the map by id. The hero objects are stored in <see cref="VecHeroes"/>; the
    /// full hero creation (<c>AllHeroes::Init</c>) is ported in M5.1.
    /// </summary>
    public Heroes? GetHeroes(int heroId) => VecHeroes.Get(heroId);

    /// <summary><c>World::GetHeroes( const fheroes2::Point &amp; center )</c> (world.h:330-337, <c>vec_heroes.Get( center )</c>).</summary>
    public Heroes? GetHeroes(Point center) => VecHeroes.Get(center);

    /// <summary><c>World::GetHeroesCondWins</c> (world.cpp:942-945): the WINS_HERO condition hero, or null.</summary>
    public Heroes? GetHeroesCondWins() =>
        (Settings.Get().GetCurrentMapInfo().ConditionWins() & GameOverConst.WINS_HERO) != 0 ? GetHeroes(HeroIdAsWinCondition) : null;

    /// <summary><c>World::GetHeroesCondLoss</c> (world.cpp:947-950): the LOSS_HERO condition hero, or null.</summary>
    public Heroes? GetHeroesCondLoss() =>
        (Settings.Get().GetCurrentMapInfo().ConditionLoss() & GameOverConst.LOSS_HERO) != 0 ? GetHeroes(HeroIdAsLossCondition) : null;

    /// <summary><c>World::GetHeroesCondWins</c> as the hero id (helper kept for the M4.4e tests).</summary>
    public int GetHeroesCondWinsId() =>
        (Settings.Get().GetCurrentMapInfo().ConditionWins() & GameOverConst.WINS_HERO) != 0 ? HeroIdAsWinCondition : -1;

    /// <summary><c>World::GetHeroesCondLoss</c> as the hero id (helper kept for the M4.4e tests).</summary>
    public int GetHeroesCondLossId() =>
        (Settings.Get().GetCurrentMapInfo().ConditionLoss() & GameOverConst.LOSS_HERO) != 0 ? HeroIdAsLossCondition : -1;

    /// <summary>
    /// <c>World::resetPathfinder()</c> (world.h:500, world.cpp:1172-1176): resets the player
    /// pathfinder and the AI pathfinder cache (AI::Planner is ported in M8).
    /// </summary>
    public void ResetPathfinder()
    {
        Pathfinder.Reset();

        // world.cpp:1175: AI::Planner::Get().resetPathfinder() - ported with the AI planner (M8).
    }

    /// <summary>
    /// <c>World::updatePassabilities()</c> (world.cpp:1178-1193): sets the object types of empty
    /// tiles and recomputes the tile passability from the neighbours.
    /// </summary>
    public void UpdatePassabilities()
    {
        foreach (Tile tile in Tiles)
        {
            // If tile is empty then update tile's object type if needed.
            if (tile.GetMainObjectType() == Mp2ObjectType.None)
            {
                tile.UpdateObjectType();
            }

            tile.SetInitialPassability();
        }

        // Once the original passabilities are set we know all neighbours. Now we have to update
        // passabilities based on neighbours.
        foreach (Tile tile in Tiles)
        {
            tile.UpdatePassability();
        }
    }

}
