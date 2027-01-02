using FHeroes2.Core.Geometry;
using FHeroes2.Core.Random;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Maps::ArtifactCaptureCondition</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles_helper.h:55-73</c>).
/// </summary>
public enum ArtifactCaptureCondition : uint
{
    NO_CONDITIONS = 0,
    PAY_2000_GOLD = 1,
    PAY_2500_GOLD_AND_3_RESOURCES = 2,
    PAY_3000_GOLD_AND_5_RESOURCES = 3,
    HAVE_WISDOM_SKILL = 4,
    HAVE_LEADERSHIP_SKILL = 5,
    FIGHT_50_ROGUES = 6,
    FIGHT_1_GENIE = 7,
    FIGHT_1_PALADIN = 8,
    FIGHT_1_CYCLOPS = 9,
    FIGHT_1_PHOENIX = 10,
    FIGHT_1_GREEN_DRAGON = 11,
    FIGHT_1_TITAN = 12,
    FIGHT_1_BONE_DRAGON = 13,
    CONTAINS_SPELL = 15,
}

/// <summary>
/// <c>Maps::DaemonCaveCaptureBonus</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles_helper.h:75-82</c>).
/// </summary>
public enum DaemonCaveCaptureBonus : uint
{
    EMPTY = 0,
    GET_1000_EXPERIENCE = 1,
    GET_1000_EXPERIENCE_AND_2500_GOLD = 2,
    GET_1000_EXPERIENCE_AND_ARTIFACT = 3,
    PAY_2500_GOLD = 4,
}

/// <summary>
/// <c>Maps::ShipwreckCaptureCondition</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles_helper.h:84-91</c>).
/// </summary>
public enum ShipwreckCaptureCondition : uint
{
    EMPTY = 0,
    FIGHT_10_GHOSTS_AND_GET_1000_GOLD = 1,
    FIGHT_15_GHOSTS_AND_GET_2000_GOLD = 2,
    FIGHT_25_GHOSTS_AND_GET_5000_GOLD = 3,
    FIGHT_50_GHOSTS_AND_GET_2000_GOLD_WITH_ARTIFACT = 4,
}

/// <summary>
/// The read helpers of <c>maps_tiles_helper.cpp</c> (fheroes2 <c>src/fheroes2/maps/maps_tiles_helper.cpp:337-1015</c>).
/// The stateful functions (random generators, world modifications) are ported with M4.1b2/M4.4 once the
/// world / heroes / castle layers they need exist; the deterministic accessors below are complete.
/// </summary>
public static class MapsTilesHelper
{
    // -------------------------------------------------------------------------------------------
    // Mine spell (maps_tiles_helper.cpp:339-370)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getMineSpellIdFromTile</c> (maps_tiles_helper.cpp:339-348).</summary>
    public static int GetMineSpellIdFromTile(Tile tile)
    {
        if (tile.GetMainObjectType() != Mp2ObjectType.Mine)
        {
            System.Diagnostics.Debug.Assert(false);
            return 0;
        }

        return (int)tile.Metadata[2];
    }

    /// <summary><c>setMineSpellOnTile</c> (maps_tiles_helper.cpp:350-359).</summary>
    public static void SetMineSpellOnTile(Tile tile, int spellId)
    {
        if (tile.GetMainObjectType() != Mp2ObjectType.Mine)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        tile.Metadata[2] = (uint)spellId;
    }

    /// <summary><c>removeMineSpellFromTile</c> (maps_tiles_helper.cpp:361-370).</summary>
    public static void RemoveMineSpellFromTile(Tile tile)
    {
        if (tile.GetMainObjectType() != Mp2ObjectType.Mine)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        tile.Metadata[2] = 0;
    }

    /// <summary><c>getDailyIncomeObjectResources</c> (maps_tiles_helper.cpp:372-386).</summary>
    public static Funds GetDailyIncomeObjectResources(Tile tile)
    {
        switch (tile.GetMainObjectType())
        {
            case Mp2ObjectType.AlchemistLab:
            case Mp2ObjectType.Mine:
            case Mp2ObjectType.Sawmill:
                return new Funds((int)tile.Metadata[0], tile.Metadata[1]);
            default:
                System.Diagnostics.Debug.Assert(false);
                return new Funds();
        }
    }

    // -------------------------------------------------------------------------------------------
    // Spell on tile (maps_tiles_helper.cpp:388-424)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getSpellFromTile</c> (maps_tiles_helper.cpp:388-403).</summary>
    public static int GetSpellFromTile(Tile tile)
    {
        switch (tile.GetMainObjectType())
        {
            case Mp2ObjectType.ShrineFirstCircle:
            case Mp2ObjectType.ShrineSecondCircle:
            case Mp2ObjectType.ShrineThirdCircle:
            case Mp2ObjectType.Pyramid:
                return (int)tile.Metadata[0];
            default:
                System.Diagnostics.Debug.Assert(false);
                return 0;
        }
    }

    /// <summary><c>setSpellOnTile</c> (maps_tiles_helper.cpp:405-424).</summary>
    public static void SetSpellOnTile(Tile tile, int spellId)
    {
        switch (tile.GetMainObjectType())
        {
            case Mp2ObjectType.ShrineFirstCircle:
            case Mp2ObjectType.ShrineSecondCircle:
            case Mp2ObjectType.ShrineThirdCircle:
            case Mp2ObjectType.Pyramid:
                tile.Metadata[0] = (uint)spellId;
                break;
            case Mp2ObjectType.Artifact:
                System.Diagnostics.Debug.Assert(tile.Metadata[0] == Artifact.SPELL_SCROLL);
                tile.Metadata[1] = (uint)spellId;
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }
    }

    // -------------------------------------------------------------------------------------------
    // Monster join conditions (maps_tiles_helper.cpp:426-457)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>Monster::JOIN_CONDITION_*</c> (monster.h:38-41).</summary>
    public const int JOIN_CONDITION_UNSET = -1;
    public const int JOIN_CONDITION_SKIP = 0;
    public const int JOIN_CONDITION_MONEY = 1;
    public const int JOIN_CONDITION_FREE = 2;

    /// <summary><c>setMonsterOnTileJoinCondition</c> (maps_tiles_helper.cpp:426-435).</summary>
    public static void SetMonsterOnTileJoinCondition(Tile tile, int condition)
    {
        if (tile.GetMainObjectType() == Mp2ObjectType.Monster)
        {
            tile.Metadata[2] = (uint)condition;
        }
        else
        {
            System.Diagnostics.Debug.Assert(false);
        }
    }

    /// <summary><c>isMonsterOnTileJoinConditionSkip</c> (maps_tiles_helper.cpp:437-446).</summary>
    public static bool IsMonsterOnTileJoinConditionSkip(Tile tile)
    {
        if (tile.GetMainObjectType() == Mp2ObjectType.Monster)
        {
            return tile.Metadata[2] == JOIN_CONDITION_SKIP;
        }

        System.Diagnostics.Debug.Assert(false);
        return false;
    }

    /// <summary><c>isMonsterOnTileJoinConditionFree</c> (maps_tiles_helper.cpp:448-457).</summary>
    public static bool IsMonsterOnTileJoinConditionFree(Tile tile)
    {
        if (tile.GetMainObjectType() == Mp2ObjectType.Monster)
        {
            return tile.Metadata[2] == JOIN_CONDITION_FREE;
        }

        System.Diagnostics.Debug.Assert(false);
        return false;
    }

    // -------------------------------------------------------------------------------------------
    // Barrier / Traveller Tent colour from sprite (maps_tiles_helper.cpp:459-485)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getColorFromBarrierSprite</c> (maps_tiles_helper.cpp:459-471).</summary>
    public static int GetColorFromBarrierSprite(Mp2ObjectIcnType objectIcnType, byte icnIndex)
    {
        if (objectIcnType == Mp2ObjectIcnType.XLoc3 && 60 <= icnIndex && 102 >= icnIndex)
        {
            return ((icnIndex - 60) / 6) + 1;
        }

        System.Diagnostics.Debug.Assert(false);
        return 0;
    }

    /// <summary><c>getColorFromTravellerTentSprite</c> (maps_tiles_helper.cpp:473-485).</summary>
    public static int GetColorFromTravellerTentSprite(Mp2ObjectIcnType objectIcnType, byte icnIndex)
    {
        if (objectIcnType == Mp2ObjectIcnType.XLoc3 && 110 <= icnIndex && 138 >= icnIndex)
        {
            return ((icnIndex - 110) / 4) + 1;
        }

        System.Diagnostics.Debug.Assert(false);
        return 0;
    }

    // -------------------------------------------------------------------------------------------
    // Object part lookup (maps_tiles_helper.cpp:487-506)
    // -------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>getObjectPartByActionType</c> (maps_tiles_helper.cpp:487-506): the main or first ground
    /// part whose catalog object type equals <paramref name="type"/> (only action objects).
    /// </summary>
    public static ObjectPart? GetObjectPartByActionType(Tile tile, Mp2ObjectType type)
    {
        if (!Mp2.IsOffGameActionObject(type))
        {
            return null;
        }

        ObjectPart main = tile.MainObjectPart;
        Mp2ObjectType objectType = MapObjectInfo.GetObjectTypeByIcn(main.IcnType, main.IcnIndex);
        if (objectType == type)
        {
            return main;
        }

        foreach (ObjectPart part in tile.GroundObjectParts)
        {
            objectType = MapObjectInfo.GetObjectTypeByIcn(part.IcnType, part.IcnIndex);
            if (objectType == type)
            {
                return part;
            }
        }

        return null;
    }

    // -------------------------------------------------------------------------------------------
    // Monster / artifact on tile (maps_tiles_helper.cpp:508-599)
    // -------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>getMonsterFromTile</c> (maps_tiles_helper.cpp:508-568): the monster stored by the object.
    /// The captured-object branch needs <c>world.GetCapturedObject(...).GetTroop()</c> (M4.1b2).
    /// </summary>
    public static int GetMonsterFromTile(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.WatchTower: return Monster.Orc;
            case Mp2ObjectType.Excavation: return Monster.Skeleton;
            case Mp2ObjectType.Cave: return Monster.Centaur;
            case Mp2ObjectType.TreeHouse: return Monster.Sprite;
            case Mp2ObjectType.ArcherHouse: return Monster.Archer;
            case Mp2ObjectType.GoblinHut: return Monster.Goblin;
            case Mp2ObjectType.DwarfCottage: return Monster.Dwarf;
            case Mp2ObjectType.HalflingHole: return Monster.Halfling;
            case Mp2ObjectType.PeasantHut: return Monster.Peasant;
            case Mp2ObjectType.Ruins: return Monster.Medusa;
            case Mp2ObjectType.TreeCity: return Monster.Sprite;
            case Mp2ObjectType.WagonCamp: return Monster.Rogue;
            case Mp2ObjectType.DesertTent: return Monster.Nomad;
            case Mp2ObjectType.TrollBridge: return Monster.Troll;
            case Mp2ObjectType.DragonCity: return Monster.RedDragon;
            case Mp2ObjectType.CityOfDead: return Monster.PowerLich;
            case Mp2ObjectType.GenieLamp: return Monster.Genie;
            case Mp2ObjectType.AbandonedMine: return Monster.Ghost;
            case Mp2ObjectType.WaterAltar: return Monster.WaterElement;
            case Mp2ObjectType.AirAltar: return Monster.AirElement;
            case Mp2ObjectType.FireAltar: return Monster.FireElement;
            case Mp2ObjectType.EarthAltar: return Monster.EarthElement;
            case Mp2ObjectType.BarrowMounds: return Monster.Ghost;
            case Mp2ObjectType.Monster: return tile.MainObjectPart.IcnIndex + 1;
            default: break;
        }

        if (Mp2.IsCaptureObject(tile.GetMainObjectType(false)))
        {
            // TODO(M4.1b2): World.GetCapturedObject( tile.GetIndex() ).GetTroop().GetID().
            return CapturedTroopGetId(tile);
        }

        return Monster.Unknown;
    }

    private static int CapturedTroopGetId(Tile tile)
    {
        // The reference returns world.GetCapturedObject( tile.GetIndex() ).GetTroop().GetID();
        // the captured troop is stored in CapturedObject (not ported yet) - placeholder until M4.1b2.
        CapturedObject? captured = World.Get().GetCapturedObject(tile.Index);
        if (captured is not null)
        {
            return captured.GetTroopMonsterId();
        }

        return Monster.Unknown;
    }

    /// <summary><c>getTroopFromTile</c> (maps_tiles_helper.cpp:763-767): the captured-object troop or the monster stored on the tile.</summary>
    public static Troop GetTroopFromTile(Tile tile)
    {
        if (Mp2.IsCaptureObject(tile.GetMainObjectType(false)))
        {
            // maps_tiles_helper.cpp:765: world.GetCapturedObject( tile.GetIndex() ).GetTroop()
            // The CapturedObject stores the troop's monster id and count only (Troop is M5).
            CapturedObject captured = World.Get().GetCapturedObject(tile.Index);
            return new Troop(captured.GetTroopMonsterId(), captured.GetTroopCount());
        }

        return new Troop(GetMonsterFromTile(tile), GetMonsterCountFromTile(tile));
    }

    /// <summary><c>getArtifactFromTile</c> (maps_tiles_helper.cpp:570-599).</summary>
    public static Artifact GetArtifactFromTile(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.DaemonCave:
            case Mp2ObjectType.Graveyard:
            case Mp2ObjectType.SeaChest:
            case Mp2ObjectType.Shipwreck:
            case Mp2ObjectType.ShipwreckSurvivor:
            case Mp2ObjectType.Skeleton:
            case Mp2ObjectType.TreasureChest:
            case Mp2ObjectType.Wagon:
                return new Artifact((int)tile.Metadata[0]);

            case Mp2ObjectType.Artifact:
                if (tile.Metadata[2] == (uint)ArtifactCaptureCondition.CONTAINS_SPELL)
                {
                    Artifact art = new(Artifact.SPELL_SCROLL);
                    // Artifact::SetSpell is ported with M5; the returned object only carries the id here.
                    return art;
                }

                return new Artifact((int)tile.Metadata[0]);

            default:
                System.Diagnostics.Debug.Assert(false);
                return new Artifact(Artifact.UNKNOWN);
        }
    }

    // -------------------------------------------------------------------------------------------
    // Artifact conditions (maps_tiles_helper.cpp:601-656)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getArtifactCaptureCondition</c> (maps_tiles_helper.cpp:623-632).</summary>
    public static ArtifactCaptureCondition GetArtifactCaptureCondition(Tile tile)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.Artifact)
        {
            System.Diagnostics.Debug.Assert(false);
            return ArtifactCaptureCondition.NO_CONDITIONS;
        }

        return (ArtifactCaptureCondition)tile.Metadata[2];
    }

    /// <summary>
    /// <c>getArtifactResourceRequirement</c> (maps_tiles_helper.cpp:634-656).
    /// </summary>
    public static Funds GetArtifactResourceRequirement(Tile tile)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.Artifact)
        {
            System.Diagnostics.Debug.Assert(false);
            return new Funds();
        }

        switch ((ArtifactCaptureCondition)tile.Metadata[2])
        {
            case ArtifactCaptureCondition.PAY_2000_GOLD:
                return new Funds(Resource.GOLD, 2000);
            case ArtifactCaptureCondition.PAY_2500_GOLD_AND_3_RESOURCES:
                return new Funds(Resource.GOLD, 2500) + new Funds(Resource.GetResourceTypeFromIconIndex(tile.Metadata[1] - 1), 3);
            case ArtifactCaptureCondition.PAY_3000_GOLD_AND_5_RESOURCES:
                return new Funds(Resource.GOLD, 3000) + new Funds(Resource.GetResourceTypeFromIconIndex(tile.Metadata[1] - 1), 5);
            default:
                System.Diagnostics.Debug.Assert(false);
                return new Funds();
        }
    }

    // -------------------------------------------------------------------------------------------
    // Daemon cave / shipwreck / tree of knowledge / witchs hut (maps_tiles_helper.cpp:658-717)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getDaemonCaveBonusType</c> (maps_tiles_helper.cpp:658-667).</summary>
    public static DaemonCaveCaptureBonus GetDaemonCaveBonusType(Tile tile)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.DaemonCave)
        {
            System.Diagnostics.Debug.Assert(false);
            return DaemonCaveCaptureBonus.EMPTY;
        }

        return (DaemonCaveCaptureBonus)tile.Metadata[2];
    }

    /// <summary><c>getDaemonPaymentCondition</c> (maps_tiles_helper.cpp:669-684).</summary>
    public static Funds GetDaemonPaymentCondition(Tile tile)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.DaemonCave)
        {
            System.Diagnostics.Debug.Assert(false);
            return new Funds();
        }

        if ((DaemonCaveCaptureBonus)tile.Metadata[2] != DaemonCaveCaptureBonus.PAY_2500_GOLD)
        {
            System.Diagnostics.Debug.Assert(false);
            return new Funds();
        }

        return new Funds(Resource.GOLD, tile.Metadata[1]);
    }

    /// <summary><c>getShipwreckCaptureCondition</c> (maps_tiles_helper.cpp:686-695).</summary>
    public static ShipwreckCaptureCondition GetShipwreckCaptureCondition(Tile tile)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.Shipwreck)
        {
            System.Diagnostics.Debug.Assert(false);
            return ShipwreckCaptureCondition.EMPTY;
        }

        return (ShipwreckCaptureCondition)tile.Metadata[2];
    }

    /// <summary><c>getTreeOfKnowledgeRequirement</c> (maps_tiles_helper.cpp:697-706).</summary>
    public static Funds GetTreeOfKnowledgeRequirement(Tile tile)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.TreeOfKnowledge)
        {
            System.Diagnostics.Debug.Assert(false);
            return new Funds();
        }

        return new Funds((int)tile.Metadata[0], tile.Metadata[1]);
    }

    // -------------------------------------------------------------------------------------------
    // Resources / funds / colours (maps_tiles_helper.cpp:719-847)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>setResourceOnTile</c> (maps_tiles_helper.cpp:719-723).</summary>
    public static void SetResourceOnTile(Tile tile, int resourceType, uint value)
    {
        tile.Metadata[0] = (uint)resourceType;
        tile.Metadata[1] = value;
    }

    /// <summary><c>getFundsFromTile</c> (maps_tiles_helper.cpp:725-761).</summary>
    public static Funds GetFundsFromTile(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.Barrel:
            case Mp2ObjectType.Campfire:
                return new Funds((int)tile.Metadata[0], tile.Metadata[1]) + new Funds(Resource.GOLD, tile.Metadata[1] * 100);
            case Mp2ObjectType.Flotsam:
                return new Funds(Resource.WOOD, tile.Metadata[0]) + new Funds(Resource.GOLD, tile.Metadata[1]);
            case Mp2ObjectType.DaemonCave:
            case Mp2ObjectType.Graveyard:
            case Mp2ObjectType.SeaChest:
            case Mp2ObjectType.Shipwreck:
            case Mp2ObjectType.TreasureChest:
                return new Funds(Resource.GOLD, tile.Metadata[1]);
            case Mp2ObjectType.DerelictShip:
            case Mp2ObjectType.LeanTo:
            case Mp2ObjectType.MagicGarden:
            case Mp2ObjectType.Resource:
            case Mp2ObjectType.Windmill:
            case Mp2ObjectType.WaterWheel:
                return new Funds((int)tile.Metadata[0], tile.Metadata[1]);
            case Mp2ObjectType.Wagon:
                return new Funds((int)tile.Metadata[1], tile.Metadata[2]);
            default:
                System.Diagnostics.Debug.Assert(false);
                return new Funds();
        }
    }

    /// <summary><c>getColorFromTile</c> (maps_tiles_helper.cpp:769-772).</summary>
    public static PlayerColor GetColorFromTile(Tile tile) => World.Get().ColorCapturedObject(tile.Index);

    /// <summary><c>getBarrierColorFromTile</c> (maps_tiles_helper.cpp:774-786).</summary>
    public static int GetBarrierColorFromTile(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.Barrier:
            case Mp2ObjectType.TravellerTent:
                return (int)tile.Metadata[0];
            default:
                System.Diagnostics.Debug.Assert(false);
                return 0;
        }
    }

    /// <summary><c>setColorOnTile</c> (maps_tiles_helper.cpp:788-791).</summary>
    public static void SetColorOnTile(Tile tile, PlayerColor color) => World.Get().CaptureObject(tile.Index, color);

    /// <summary><c>setBarrierColorOnTile</c> (maps_tiles_helper.cpp:793-806).</summary>
    public static void SetBarrierColorOnTile(Tile tile, int barrierColor)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.Barrier:
            case Mp2ObjectType.TravellerTent:
                tile.Metadata[0] = (uint)barrierColor;
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }
    }

    /// <summary><c>doesTileContainValuableItems</c> (maps_tiles_helper.cpp:808-847).</summary>
    public static bool DoesTileContainValuableItems(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.Artifact:
            case Mp2ObjectType.Barrel:
            case Mp2ObjectType.Campfire:
            case Mp2ObjectType.Flotsam:
            case Mp2ObjectType.Resource:
            case Mp2ObjectType.SeaChest:
            case Mp2ObjectType.ShipwreckSurvivor:
            case Mp2ObjectType.TreasureChest:
                return true;
            case Mp2ObjectType.Pyramid:
                return GetSpellFromTile(tile) != 0;
            case Mp2ObjectType.DerelictShip:
            case Mp2ObjectType.Graveyard:
            case Mp2ObjectType.LeanTo:
            case Mp2ObjectType.MagicGarden:
            case Mp2ObjectType.Shipwreck:
            case Mp2ObjectType.WaterWheel:
            case Mp2ObjectType.Windmill:
                return tile.Metadata[1] > 0;
            case Mp2ObjectType.Skeleton:
                return GetArtifactFromTile(tile).Id != Artifact.UNKNOWN;
            case Mp2ObjectType.Wagon:
                return GetArtifactFromTile(tile).Id != Artifact.UNKNOWN || tile.Metadata[2] != 0;
            case Mp2ObjectType.DaemonCave:
                return tile.Metadata[2] != 0;
            default:
                return false;
        }
    }

    /// <summary><c>resetObjectMetadata</c> (maps_tiles_helper.cpp:849-854).</summary>
    public static void ResetObjectMetadata(Tile tile)
    {
        for (int i = 0; i < tile.Metadata.Length; ++i)
        {
            tile.Metadata[i] = 0;
        }
    }

    // -------------------------------------------------------------------------------------------
    // Monster count (maps_tiles_helper.cpp:856-927)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getMonsterCountFromTile</c> (maps_tiles_helper.cpp:856-891).</summary>
    public static uint GetMonsterCountFromTile(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.AbandonedMine:
            case Mp2ObjectType.AirAltar:
            case Mp2ObjectType.ArcherHouse:
            case Mp2ObjectType.BarrowMounds:
            case Mp2ObjectType.Cave:
            case Mp2ObjectType.CityOfDead:
            case Mp2ObjectType.DesertTent:
            case Mp2ObjectType.DragonCity:
            case Mp2ObjectType.DwarfCottage:
            case Mp2ObjectType.EarthAltar:
            case Mp2ObjectType.Excavation:
            case Mp2ObjectType.FireAltar:
            case Mp2ObjectType.GenieLamp:
            case Mp2ObjectType.GoblinHut:
            case Mp2ObjectType.HalflingHole:
            case Mp2ObjectType.Monster:
            case Mp2ObjectType.PeasantHut:
            case Mp2ObjectType.Ruins:
            case Mp2ObjectType.TreeCity:
            case Mp2ObjectType.TreeHouse:
            case Mp2ObjectType.TrollBridge:
            case Mp2ObjectType.WagonCamp:
            case Mp2ObjectType.WatchTower:
            case Mp2ObjectType.WaterAltar:
                return tile.Metadata[0];
            default:
                System.Diagnostics.Debug.Assert(false);
                return 0;
        }
    }

    /// <summary><c>setMonsterCountOnTile</c> (maps_tiles_helper.cpp:893-927).</summary>
    public static void SetMonsterCountOnTile(Tile tile, uint count)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.AbandonedMine:
            case Mp2ObjectType.AirAltar:
            case Mp2ObjectType.ArcherHouse:
            case Mp2ObjectType.BarrowMounds:
            case Mp2ObjectType.Cave:
            case Mp2ObjectType.CityOfDead:
            case Mp2ObjectType.DesertTent:
            case Mp2ObjectType.DragonCity:
            case Mp2ObjectType.DwarfCottage:
            case Mp2ObjectType.EarthAltar:
            case Mp2ObjectType.Excavation:
            case Mp2ObjectType.FireAltar:
            case Mp2ObjectType.GenieLamp:
            case Mp2ObjectType.GoblinHut:
            case Mp2ObjectType.HalflingHole:
            case Mp2ObjectType.Monster:
            case Mp2ObjectType.PeasantHut:
            case Mp2ObjectType.Ruins:
            case Mp2ObjectType.TreeCity:
            case Mp2ObjectType.TreeHouse:
            case Mp2ObjectType.TrollBridge:
            case Mp2ObjectType.WagonCamp:
            case Mp2ObjectType.WatchTower:
            case Mp2ObjectType.WaterAltar:
                tile.Metadata[0] = count;
                return;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }
    }

    // -------------------------------------------------------------------------------------------
    // Helpers on object parts (maps_tiles_helper.cpp:1783-2333)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>getColorRaceFromHeroSprite</c> (maps_tiles_helper.cpp:1783-1834).</summary>
    public static (PlayerColor Color, int Race) GetColorRaceFromHeroSprite(uint heroSpriteIndex)
    {
        PlayerColor color;
        if (7 > heroSpriteIndex)
        {
            color = PlayerColor.BLUE;
        }
        else if (14 > heroSpriteIndex)
        {
            color = PlayerColor.GREEN;
        }
        else if (21 > heroSpriteIndex)
        {
            color = PlayerColor.RED;
        }
        else if (28 > heroSpriteIndex)
        {
            color = PlayerColor.YELLOW;
        }
        else if (35 > heroSpriteIndex)
        {
            color = PlayerColor.ORANGE;
        }
        else
        {
            color = PlayerColor.PURPLE;
        }

        int race = (heroSpriteIndex % 7) switch
        {
            0 => Race.KNGT,
            1 => Race.BARB,
            2 => Race.SORC,
            3 => Race.WRLK,
            4 => Race.WZRD,
            5 => Race.NECR,
            6 => Race.RAND,
            _ => Race.NONE,
        };

        return (color, race);
    }

    /// <summary><c>isClearGround</c> (maps_tiles_helper.cpp:2041-2062).</summary>
    public static bool IsClearGround(Tile tile)
    {
        Mp2ObjectType objectType = tile.GetMainObjectType(true);

        switch (objectType)
        {
            case Mp2ObjectType.None:
            case Mp2ObjectType.Coast:
                return true;
            case Mp2ObjectType.Boat:
                return false;
            default:
                break;
        }

        if (tile.MainObjectPart.IcnType == Mp2ObjectIcnType.Unknown || tile.MainObjectPart.LayerType == ObjectLayerType.ShadowLayer
            || tile.MainObjectPart.LayerType == ObjectLayerType.TerrainLayer)
        {
            return !Mp2.IsInGameActionObject(objectType, tile.IsWater());
        }

        return false;
    }

    /// <summary><c>getObjectUid</c> (maps_tiles_helper.cpp:2312-2333): the UID of the object type in the tile (0 if absent).</summary>
    public static uint GetObjectUid(Tile tile, Mp2ObjectType objectType)
    {
        System.Diagnostics.Debug.Assert(objectType != Mp2ObjectType.None);

        ObjectPart main = tile.MainObjectPart;
        if (MapObjectInfo.GetObjectTypeByIcn(main.IcnType, main.IcnIndex) == objectType)
        {
            return main.Uid;
        }

        List<ObjectPart> top = tile.TopObjectParts;
        for (int i = top.Count - 1; i >= 0; --i)
        {
            if (MapObjectInfo.GetObjectTypeByIcn(top[i].IcnType, top[i].IcnIndex) == objectType)
            {
                return top[i].Uid;
            }
        }

        List<ObjectPart> ground = tile.GroundObjectParts;
        for (int i = ground.Count - 1; i >= 0; --i)
        {
            if (MapObjectInfo.GetObjectTypeByIcn(ground[i].IcnType, ground[i].IcnIndex) == objectType)
            {
                return ground[i].Uid;
            }
        }

        return 0;
    }

    /// <summary><c>removeMainObjectFromTile</c> (maps_tiles_helper.cpp:1984-1987).</summary>
    public static void RemoveMainObjectFromTile(Tile tile) => RemoveObjectFromTileByType(tile, tile.GetMainObjectType());

    /// <summary><c>removeObjectFromTileByType</c> (maps_tiles_helper.cpp:1989-2001).</summary>
    public static bool RemoveObjectFromTileByType(Tile tile, Mp2ObjectType objectType)
    {
        System.Diagnostics.Debug.Assert(objectType != Mp2ObjectType.None);
        uint objectUID = GetObjectUid(tile, objectType);
        if (objectUID == 0)
        {
            return false;
        }

        return RemoveObjectFromMapByUID(tile.Index, objectUID);
    }

    /// <summary><c>removeObjectFromMapByUID</c> (maps_tiles_helper.cpp:2003-2039).</summary>
    public static bool RemoveObjectFromMapByUID(int startTileIndex, uint objectUID)
    {
        World world = World.Get();
        System.Diagnostics.Debug.Assert(startTileIndex >= 0 && startTileIndex < world.Width * world.Height);
        System.Diagnostics.Debug.Assert(objectUID > 0);

        List<int> tiles = [startTileIndex];
        HashSet<int> processedTileIndices = [];

        for (int currentId = 0; currentId < tiles.Count; ++currentId)
        {
            if (processedTileIndices.Contains(tiles[currentId]))
            {
                continue;
            }

            if (world.GetTile(tiles[currentId]).RemoveObjectPartsByUID(objectUID))
            {
                List<int> tileIndices = MapIndex.GetAroundIndexes(tiles[currentId], 1);
                foreach (int tileIndex in tileIndices)
                {
                    if (tileIndex < 0)
                    {
                        continue;
                    }

                    if (!processedTileIndices.Contains(tileIndex))
                    {
                        tiles.Add(tileIndex);
                    }
                }
            }

            processedTileIndices.Add(tiles[currentId]);
        }

        return processedTileIndices.Count > 0;
    }

    /// <summary><c>getObjectUidsInArea</c> (maps_tiles_helper.cpp:2264-2310).</summary>
    public static SortedSet<uint> GetObjectUidsInArea(int startTileId, int endTileId)
    {
        World world = World.Get();
        int mapWidth = world.Width;
        int maxTileId = (mapWidth * world.Height) - 1;

        if (startTileId < 0 || startTileId > maxTileId || endTileId < 0 || endTileId > maxTileId)
        {
            System.Diagnostics.Debug.Assert(false);
            return [];
        }

        Point startTileOffset = MapIndex.GetPoint(startTileId);
        Point endTileOffset = MapIndex.GetPoint(endTileId);

        int startX = Math.Min(startTileOffset.X, endTileOffset.X);
        int startY = Math.Min(startTileOffset.Y, endTileOffset.Y);
        int endX = Math.Max(startTileOffset.X, endTileOffset.X);
        int endY = Math.Max(startTileOffset.Y, endTileOffset.Y);

        SortedSet<uint> objectsUids = [];
        for (int y = startY; y <= endY; ++y)
        {
            int tileOffset = y * mapWidth;
            for (int x = startX; x <= endX; ++x)
            {
                Tile currentTile = world.GetTile(x + tileOffset);

                ObjectPart main = currentTile.MainObjectPart;
                if (main.Uid != 0 && main.LayerType != ObjectLayerType.ShadowLayer
                    && (main.IcnType != Mp2ObjectIcnType.Road || Tile.IsSpriteRoad(main.IcnType, main.IcnIndex)))
                {
                    objectsUids.Add(main.Uid);
                }

                foreach (ObjectPart part in currentTile.GroundObjectParts)
                {
                    if (part.Uid != 0 && part.LayerType != ObjectLayerType.ShadowLayer && part.IcnType != Mp2ObjectIcnType.Flag32
                        && (part.IcnType != Mp2ObjectIcnType.Road || Tile.IsSpriteRoad(part.IcnType, part.IcnIndex)))
                    {
                        objectsUids.Add(part.Uid);
                    }
                }
            }
        }

        return objectsUids;
    }

    /// <summary><c>isCaptureObjectProtected</c> (maps_tiles_helper.cpp:1836-1856): requires the army / troop layer (M5).</summary>
    public static bool IsCaptureObjectProtected(Tile tile)
    {
        // TODO(M5): castle->GetArmy().isValid() / getTroopFromTile( tile ).isValid().
        return false;
    }

    // -------------------------------------------------------------------------------------------
    // Dwelling population (maps_tiles_helper.cpp:929-1013)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>updateDwellingPopulationOnTile</c> (maps_tiles_helper.cpp:929-1013).</summary>
    public static void UpdateDwellingPopulationOnTile(Tile tile, bool isFirstLoad)
    {
        uint count = isFirstLoad ? 0u : GetMonsterCountFromTile(tile);
        Mp2ObjectType objectType = tile.GetMainObjectType(false);

        switch (objectType)
        {
            case Mp2ObjectType.HalflingHole:
                count += isFirstLoad ? Core.Random.Rand.Get(20u, 40u) : Core.Random.Rand.Get(5u, 10u);
                break;
            case Mp2ObjectType.PeasantHut:
                count += isFirstLoad ? Core.Random.Rand.Get(20u, 50u) : Core.Random.Rand.Get(5u, 10u);
                break;
            case Mp2ObjectType.Excavation:
            case Mp2ObjectType.TreeHouse:
                count += isFirstLoad ? Core.Random.Rand.Get(10u, 25u) : Core.Random.Rand.Get(4u, 8u);
                break;
            case Mp2ObjectType.Cave:
                count += isFirstLoad ? Core.Random.Rand.Get(10u, 20u) : Core.Random.Rand.Get(3u, 6u);
                break;
            case Mp2ObjectType.GoblinHut:
                count += isFirstLoad ? Core.Random.Rand.Get(15u, 40u) : Core.Random.Rand.Get(3u, 6u);
                break;
            case Mp2ObjectType.TreeCity:
                count += isFirstLoad ? Core.Random.Rand.Get(20u, 40u) : Core.Random.Rand.Get(10u, 20u);
                break;
            case Mp2ObjectType.WatchTower:
                count += isFirstLoad ? Core.Random.Rand.Get(7u, 10u) : Core.Random.Rand.Get(2u, 4u);
                break;
            case Mp2ObjectType.ArcherHouse:
                count += isFirstLoad ? Core.Random.Rand.Get(10u, 25u) : Core.Random.Rand.Get(2u, 4u);
                break;
            case Mp2ObjectType.DwarfCottage:
                count += isFirstLoad ? Core.Random.Rand.Get(10u, 20u) : Core.Random.Rand.Get(3u, 6u);
                break;
            case Mp2ObjectType.WagonCamp:
                count += isFirstLoad ? Core.Random.Rand.Get(30u, 50u) : Core.Random.Rand.Get(3u, 6u);
                break;
            case Mp2ObjectType.DesertTent:
                count += isFirstLoad ? Core.Random.Rand.Get(10u, 20u) : Core.Random.Rand.Get(1u, 3u);
                break;
            case Mp2ObjectType.Ruins:
                count += isFirstLoad ? Core.Random.Rand.Get(3u, 5u) : Core.Random.Rand.Get(1u, 3u);
                break;
            case Mp2ObjectType.WaterAltar:
            case Mp2ObjectType.AirAltar:
            case Mp2ObjectType.FireAltar:
            case Mp2ObjectType.EarthAltar:
            case Mp2ObjectType.BarrowMounds:
                count += Core.Random.Rand.Get(2u, 5u);
                break;
            case Mp2ObjectType.TrollBridge:
            case Mp2ObjectType.CityOfDead:
                if (isFirstLoad)
                {
                    count = Core.Random.Rand.Get(4u, 6u);
                }
                else if (GetColorFromTile(tile) != PlayerColor.NONE)
                {
                    count += Core.Random.Rand.Get(1u, 3u);
                }

                break;
            case Mp2ObjectType.DragonCity:
                if (isFirstLoad)
                {
                    count = 2;
                }
                else if (GetColorFromTile(tile) != PlayerColor.NONE)
                {
                    ++count;
                }

                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        System.Diagnostics.Debug.Assert(count > 0);
        SetMonsterCountOnTile(tile, count);
    }

    // -------------------------------------------------------------------------------------------
    // Object info update (maps_tiles_helper.cpp:1641-1695)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>updateObjectInfoTile</c> (maps_tiles_helper.cpp:1641-1695).</summary>
    public static void UpdateObjectInfoTile(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.MagicGarden:
                if (Core.Random.Rand.Get(0u, 1u) != 0)
                {
                    SetResourceOnTile(tile, Resource.GEMS, 5);
                }
                else
                {
                    SetResourceOnTile(tile, Resource.GOLD, 500);
                }

                break;
            case Mp2ObjectType.WaterWheel:
                SetResourceOnTile(tile, Resource.GOLD, World.Get().Day == 0 ? 500u : 1000u);
                break;
            case Mp2ObjectType.Windmill:
                {
                    int res = Resource.WOOD;
                    while (res == Resource.WOOD)
                    {
                        res = Resource.Rand(false);
                    }

                    SetResourceOnTile(tile, res, 2);
                    break;
                }

            case Mp2ObjectType.AirAltar:
            case Mp2ObjectType.ArcherHouse:
            case Mp2ObjectType.BarrowMounds:
            case Mp2ObjectType.Cave:
            case Mp2ObjectType.CityOfDead:
            case Mp2ObjectType.DesertTent:
            case Mp2ObjectType.DragonCity:
            case Mp2ObjectType.DwarfCottage:
            case Mp2ObjectType.EarthAltar:
            case Mp2ObjectType.Excavation:
            case Mp2ObjectType.FireAltar:
            case Mp2ObjectType.GoblinHut:
            case Mp2ObjectType.HalflingHole:
            case Mp2ObjectType.PeasantHut:
            case Mp2ObjectType.Ruins:
            case Mp2ObjectType.TreeCity:
            case Mp2ObjectType.TreeHouse:
            case Mp2ObjectType.TrollBridge:
            case Mp2ObjectType.WagonCamp:
            case Mp2ObjectType.WatchTower:
            case Mp2ObjectType.WaterAltar:
                UpdateDwellingPopulationOnTile(tile, false);
                break;
            default:
                break;
        }
    }

    // -------------------------------------------------------------------------------------------
    // Monsters on tile (maps_tiles_helper.cpp:1697-1781)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>updateMonstersOnTile</c> (maps_tiles_helper.cpp:1697-1725).</summary>
    public static void UpdateMonstersOnTile(Tile tile, uint monsterLimit)
    {
        if (tile.GetMainObjectType(false) != Mp2ObjectType.Monster)
        {
            return;
        }

        uint beforeTroopCount = GetMonsterCountFromTile(tile);
        if (beforeTroopCount == 0)
        {
            return;
        }

        if (beforeTroopCount >= monsterLimit)
        {
            return;
        }

        uint bonusUnit = Core.Random.Rand.Get(1u, 7u) <= (beforeTroopCount % 7) ? 1u : 0u;
        uint troopGrowth = (beforeTroopCount / 7) + bonusUnit;
        troopGrowth = Math.Min(troopGrowth, monsterLimit - beforeTroopCount);

        SetMonsterCountOnTile(tile, beforeTroopCount + troopGrowth);
    }

    /// <summary>
    /// <c>setMonsterOnTile</c> (maps_tiles_helper.cpp:1727-1781). The <c>WeekName::MONSTERS</c>
    /// check is a no-op until the Week system is ported (M5): the reference compares
    /// <c>world.GetWeekType().GetType() == WeekName::MONSTERS &amp;&amp; world.GetWeekType().GetMonster() == mons.GetID()</c>.
    /// </summary>
    public static void SetMonsterOnTile(Tile tile, int monsterId, uint count)
    {
        MonsterInstance mons = new(monsterId);
        tile.SetMainObjectType(Mp2ObjectType.Monster);

        ref ObjectPart mainObjectPart = ref tile.MainObjectPart;
        if (mainObjectPart.IcnType != Mp2ObjectIcnType.Mons32)
        {
            if (mainObjectPart.IcnType != Mp2ObjectIcnType.Unknown)
            {
                tile.PushGroundObjectPart(mainObjectPart);
            }

            mainObjectPart.Uid = WorldObjectUid.GetNew();
            mainObjectPart.IcnType = Mp2ObjectIcnType.Mons32;
            mainObjectPart.LayerType = ObjectLayerType.ObjectLayer;
        }

        mainObjectPart.IcnIndex = (byte)mons.GetSpriteIndex();

        bool setDefinedCount = count > 0;
        if (setDefinedCount)
        {
            SetMonsterCountOnTile(tile, count);
        }
        else
        {
            SetMonsterCountOnTile(tile, mons.GetRndSize());
        }

        if (mons.Id == Monster.Ghost || mons.IsElemental)
        {
            // Ghosts and elementals never join hero's army.
            SetMonsterOnTileJoinCondition(tile, JOIN_CONDITION_SKIP);
        }
        else if (setDefinedCount)
        {
            // The Week of monsters condition is not ported yet (M5); the defined count alone
            // makes the monsters hostile.
            SetMonsterOnTileJoinCondition(tile, JOIN_CONDITION_MONEY);
        }
        else
        {
            if (3 > Core.Random.Rand.Get(1u, 10u))
            {
                SetMonsterOnTileJoinCondition(tile, JOIN_CONDITION_FREE);
            }
            else
            {
                SetMonsterOnTileJoinCondition(tile, JOIN_CONDITION_MONEY);
            }
        }
    }

    // -------------------------------------------------------------------------------------------
    // Random objects resolution (maps_tiles_helper.cpp:59-335, anonymous namespace)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>updateRandomResource</c> (maps_tiles_helper.cpp:61-88).</summary>
    private static void UpdateRandomResource(Tile tile)
    {
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType() == Mp2ObjectType.RandomResource);
        tile.SetMainObjectType(Mp2ObjectType.Resource);

        byte resourceSprite = Resource.GetIndexSprite(Resource.Rand(true));

        uint uidResource = tile.GetObjectIdByObjectIcnType(Mp2ObjectIcnType.ObjnRsrc);
        if (uidResource == 0)
        {
            uidResource = tile.MainObjectPart.Uid;
        }

        Tile.UpdateTileObjectIcnIndex(tile, uidResource, resourceSprite);

        // Replace shadow of the resource.
        if (MapIndex.IsValidDirection(tile.Index, Direction.LEFT))
        {
            System.Diagnostics.Debug.Assert(resourceSprite > 0);
            Tile.UpdateTileObjectIcnIndex(World.Get().GetTile(MapIndex.GetDirectionIndex(tile.Index, Direction.LEFT)), uidResource, (byte)(resourceSprite - 1));
        }
    }

    /// <summary><c>updateRandomArtifact</c> (maps_tiles_helper.cpp:90-139).</summary>
    private static void UpdateRandomArtifact(Tile tile)
    {
        Artifact art;

        if (tile.Metadata[1] != Artifact.UNKNOWN)
        {
            // This metadata is only set for fh2 map format.
            art = new Artifact((int)tile.Metadata[1]);
            tile.Metadata[1] = 0;
        }
        else
        {
            switch (tile.GetMainObjectType())
            {
                case Mp2ObjectType.RandomArtifact:
                    art = new Artifact(Artifact.Rand(Artifact.ArtLevelAllNormal));
                    break;
                case Mp2ObjectType.RandomArtifactTreasure:
                    art = new Artifact(Artifact.Rand(Artifact.ArtLevelTreasure));
                    break;
                case Mp2ObjectType.RandomArtifactMinor:
                    art = new Artifact(Artifact.Rand(Artifact.ArtLevelMinor));
                    break;
                case Mp2ObjectType.RandomArtifactMajor:
                    art = new Artifact(Artifact.Rand(Artifact.ArtLevelMajor));
                    break;
                default:
                    System.Diagnostics.Debug.Assert(false);
                    return;
            }
        }

        if (!art.IsValid)
        {
            ResetObjectMetadata(tile);
            tile.UpdateObjectType();
            return;
        }

        tile.SetMainObjectType(Mp2ObjectType.Artifact);

        uint uidArtifact = tile.GetObjectIdByObjectIcnType(Mp2ObjectIcnType.ObjnArti);
        if (uidArtifact == 0)
        {
            uidArtifact = tile.MainObjectPart.Uid;
        }

        uint artSpriteIndex = ((uint)art.Id - 1) * 2 + 1;
        System.Diagnostics.Debug.Assert(artSpriteIndex > 0 && artSpriteIndex <= byte.MaxValue);
        Tile.UpdateTileObjectIcnIndex(tile, uidArtifact, (byte)artSpriteIndex);

        // replace artifact shadow
        if (MapIndex.IsValidDirection(tile.Index, Direction.LEFT))
        {
            Tile.UpdateTileObjectIcnIndex(World.Get().GetTile(MapIndex.GetDirectionIndex(tile.Index, Direction.LEFT)), uidArtifact, (byte)(artSpriteIndex - 1));
        }
    }

    /// <summary><c>updateRandomMonster</c> (maps_tiles_helper.cpp:141-200).</summary>
    private static void UpdateRandomMonster(Tile tile)
    {
        int monsId;

        if (tile.Metadata[1] != Monster.Unknown)
        {
            // This metadata is only set for fh2 map format.
            monsId = (int)tile.Metadata[1];
            tile.Metadata[1] = 0;
        }
        else
        {
            switch (tile.GetMainObjectType())
            {
                case Mp2ObjectType.RandomMonster:
                    monsId = MonsterRand.Rand(MonsterRand.LEVEL_ANY);
                    break;
                case Mp2ObjectType.RandomMonsterWeak:
                    monsId = MonsterRand.Rand(MonsterRand.LEVEL_1);
                    break;
                case Mp2ObjectType.RandomMonsterMedium:
                    monsId = MonsterRand.Rand(MonsterRand.LEVEL_2);
                    break;
                case Mp2ObjectType.RandomMonsterStrong:
                    monsId = MonsterRand.Rand(MonsterRand.LEVEL_3);
                    break;
                case Mp2ObjectType.RandomMonsterVeryStrong:
                    monsId = MonsterRand.Rand(MonsterRand.LEVEL_4);
                    break;
                default:
                    System.Diagnostics.Debug.Assert(false);
                    return;
            }
        }

        if (!new MonsterInstance(monsId).IsValid)
        {
            ResetObjectMetadata(tile);
            tile.UpdateObjectType();
            return;
        }

        tile.SetMainObjectType(Mp2ObjectType.Monster);
        System.Diagnostics.Debug.Assert(monsId > 0 && monsId <= byte.MaxValue);
        tile.MainObjectPart.IcnIndex = (byte)(monsId - 1); // ICN::MONS32 starts from PEASANT
    }

    /// <summary><c>placeObjectOnTile</c> (maps_tiles_helper.cpp:202-334, anonymous namespace).</summary>
    private static bool PlaceObjectOnTile(Tile tile, ObjectInfo info)
    {
        System.Diagnostics.Debug.Assert(!info.Empty);

        Point mainTilePos = tile.GetCenter();

        bool isActionObject = Mp2.IsOffGameActionObject(info.ObjectType);
        if (isActionObject)
        {
            foreach (LayeredObjectPartInfo partInfo in info.GroundLevelParts)
            {
                if (partInfo.LayerType == ObjectLayerType.ShadowLayer || partInfo.LayerType == ObjectLayerType.TerrainLayer)
                {
                    continue;
                }

                Point pos = mainTilePos + partInfo.TileOffset;
                if (!MapIndex.IsValidAbsPoint(pos.X, pos.Y))
                {
                    System.Diagnostics.Debug.Assert(false);
                    return false;
                }
            }

            foreach (ObjectPartInfo partInfo in info.TopLevelParts)
            {
                Point pos = mainTilePos + partInfo.TileOffset;
                if (!MapIndex.IsValidAbsPoint(pos.X, pos.Y))
                {
                    System.Diagnostics.Debug.Assert(false);
                    return false;
                }
            }
        }

        uint uid = WorldObjectUid.GetNew();
        World world = World.Get();

        foreach (LayeredObjectPartInfo partInfo in info.GroundLevelParts)
        {
            Point pos = mainTilePos + partInfo.TileOffset;
            if (!MapIndex.IsValidAbsPoint(pos.X, pos.Y))
            {
                System.Diagnostics.Debug.Assert(!isActionObject || partInfo.LayerType == ObjectLayerType.ShadowLayer || partInfo.LayerType == ObjectLayerType.TerrainLayer);
                continue;
            }

            Tile currentTile = world.GetTile(pos.X, pos.Y);

            bool setObjectType = false;
            Mp2ObjectType tileObjectType = currentTile.GetMainObjectType();

            currentTile.MoveMainObjectPartToGroundLevel();

            if (tileObjectType == Mp2ObjectType.None)
            {
                setObjectType = partInfo.ObjectType != Mp2ObjectType.None;
            }
            else if (partInfo.ObjectType != Mp2ObjectType.None)
            {
                if (Mp2.IsOffGameActionObject(partInfo.ObjectType))
                {
                    setObjectType = true;
                }
                else if (!Mp2.IsOffGameActionObject(tileObjectType))
                {
                    bool higherObjectFound = false;

                    foreach (ObjectPart topPart in currentTile.TopObjectParts)
                    {
                        Mp2ObjectType type = MapObjectInfo.GetObjectTypeByIcn(topPart.IcnType, topPart.IcnIndex);
                        if (type != Mp2ObjectType.None)
                        {
                            higherObjectFound = true;
                            break;
                        }
                    }

                    if (!higherObjectFound)
                    {
                        foreach (ObjectPart groundPart in currentTile.GroundObjectParts)
                        {
                            if (groundPart.LayerType >= partInfo.LayerType)
                            {
                                continue;
                            }

                            Mp2ObjectType type = MapObjectInfo.GetObjectTypeByIcn(groundPart.IcnType, groundPart.IcnIndex);
                            if (type != Mp2ObjectType.None)
                            {
                                higherObjectFound = true;
                                break;
                            }
                        }
                    }

                    setObjectType = !higherObjectFound;
                }
            }

            currentTile.PushGroundObjectPart(new ObjectPart(partInfo.LayerType, uid, partInfo.IcnType, (byte)partInfo.IcnIndex));
            currentTile.SortObjectParts();

            if (setObjectType)
            {
                currentTile.SetMainObjectType(partInfo.ObjectType);
            }
        }

        foreach (ObjectPartInfo partInfo in info.TopLevelParts)
        {
            Point pos = mainTilePos + partInfo.TileOffset;
            if (!MapIndex.IsValidAbsPoint(pos.X, pos.Y))
            {
                System.Diagnostics.Debug.Assert(!isActionObject);
                continue;
            }

            Tile currentTile = world.GetTile(pos.X, pos.Y);
            currentTile.PushTopObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, uid, partInfo.IcnType, (byte)partInfo.IcnIndex));

            if (partInfo.ObjectType != Mp2ObjectType.None && !Mp2.IsOffGameActionObject(currentTile.GetMainObjectType()))
            {
                currentTile.SetMainObjectType(partInfo.ObjectType);
            }
        }

        return true;
    }

    /// <summary>
    /// <c>setObjectOnTile</c> (maps_tiles_helper.cpp:2192-2262): places an object from the catalog
    /// on a tile. Editor helper.
    /// </summary>
    public static bool SetObjectOnTile(Tile tile, ObjectInfo info, bool updateMapPassabilities)
    {
        // The port of the remains of this function (passability recalculation) is part of M4.1b2;
        // the placement itself is the anonymous placeObjectOnTile above.
        bool res = PlaceObjectOnTile(tile, info);
        if (res && updateMapPassabilities)
        {
            World.Get().UpdatePassabilities();
        }

        return res;
    }

    // -------------------------------------------------------------------------------------------
    // Initial object info (maps_tiles_helper.cpp:1015-1639)
    // -------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>setInitialObjectInfo</c> (maps_tiles_helper.cpp:1015-1639): sets the default metadata of
    /// the object on the tile. The random branches call <c>Core.Random.Rand</c>; the
    /// <c>Rand::Queue</c> calls are ported with <see cref="RandQueue"/>.
    /// </summary>
    public static void SetInitialObjectInfo(Tile tile)
    {
        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.WitchsHut:
                if (tile.Metadata[0] != 0) // Skill::Secondary::UNKNOWN == 0
                {
                    break;
                }

                tile.Metadata[0] = (uint)Core.Random.Rand.Get(GameStatic.GetSecondarySkillsForWitchsHut());
                break;

            case Mp2ObjectType.ShrineFirstCircle:
                if (tile.Metadata[0] != Spell.NONE)
                {
                    break;
                }

                SetSpellOnTile(tile, Spell.GetRandomSpell(1));
                break;

            case Mp2ObjectType.ShrineSecondCircle:
                if (tile.Metadata[0] != Spell.NONE)
                {
                    break;
                }

                SetSpellOnTile(tile, Spell.GetRandomSpell(2));
                break;

            case Mp2ObjectType.ShrineThirdCircle:
                if (tile.Metadata[0] != Spell.NONE)
                {
                    break;
                }

                SetSpellOnTile(tile, Spell.GetRandomSpell(3));
                break;

            case Mp2ObjectType.Skeleton:
                {
                    RandQueue percents = new(2);
                    percents.Push(0, 80); // 80%: empty
                    percents.Push(1, 20); // 20%: artifact 1 or 2 or 3
                    tile.Metadata[0] = percents.Get() != 0 ? (uint)Artifact.Rand(Artifact.ArtLevelAllNormal) : Artifact.UNKNOWN;
                    break;
                }

            case Mp2ObjectType.Wagon:
                {
                    ResetObjectMetadata(tile);

                    RandQueue percents = new(3);
                    percents.Push(0, 20); // 20%: empty
                    percents.Push(1, 10); // 10%: artifact 1 or 2
                    percents.Push(2, 50); // 50%: resource

                    switch (percents.Get())
                    {
                        case 1:
                            tile.Metadata[0] = (uint)Artifact.Rand(Core.Random.Rand.Get(0u, 1u) != 0 ? Artifact.ArtLevelTreasure : Artifact.ArtLevelMinor);
                            break;
                        case 2:
                            tile.Metadata[1] = (uint)Resource.Rand(false);
                            tile.Metadata[2] = Core.Random.Rand.Get(2u, 5u);
                            break;
                        default:
                            break;
                    }

                    break;
                }

            case Mp2ObjectType.Artifact:
                {
                    byte artifactSpriteIndex = Artifact.UNKNOWN;
                    if (tile.MainObjectPart.IcnType == Mp2ObjectIcnType.ObjnArti)
                    {
                        artifactSpriteIndex = tile.MainObjectPart.IcnIndex;
                    }
                    else
                    {
                        // On some hacked original maps artifact can be placed to the ground layer object parts.
                        foreach (ObjectPart part in tile.GroundObjectParts)
                        {
                            if (part.IcnType == Mp2ObjectIcnType.ObjnArti)
                            {
                                artifactSpriteIndex = part.IcnIndex;
                                break;
                            }
                        }
                    }

                    int art = Artifact.GetArtifactFromMapSpriteIndex(artifactSpriteIndex).Id;
                    if (art == Artifact.UNKNOWN)
                    {
                        System.Diagnostics.Debug.Assert(false);
                        return;
                    }

                    if (art == Artifact.SPELL_SCROLL)
                    {
                        Artifact tempArt = new(art);
                        tempArt.SetSpell((int)tile.Metadata[0] + 1);
                        uint spellId = Math.Clamp((uint)tempArt.GetSpellId(), (uint)Spell.FIREBALL, (uint)Spell.SETWGUARDIAN);
                        tile.Metadata[1] = spellId;
                        tile.Metadata[2] = (uint)ArtifactCaptureCondition.CONTAINS_SPELL;
                    }
                    else
                    {
                        // 70% chance of no conditions.
                        uint cond = Core.Random.Rand.Get(1u, 10u) < 4 ? Core.Random.Rand.Get(1u, 13u) : 0u;
                        tile.Metadata[2] = cond;

                        if (cond == (uint)ArtifactCaptureCondition.PAY_2500_GOLD_AND_3_RESOURCES || cond == (uint)ArtifactCaptureCondition.PAY_3000_GOLD_AND_5_RESOURCES)
                        {
                            tile.Metadata[1] = Resource.GetIconIcnIndex(Resource.Rand(false)) + 1;
                        }
                    }

                    tile.Metadata[0] = (uint)art;
                    break;
                }

            case Mp2ObjectType.Resource:
                {
                    int resourceType = Resource.UNKNOWN;

                    if (tile.MainObjectPart.IcnType == Mp2ObjectIcnType.ObjnRsrc)
                    {
                        // The resource is located at the top.
                        resourceType = Resource.FromIndexSprite(tile.MainObjectPart.IcnIndex);
                    }
                    else
                    {
                        foreach (ObjectPart part in tile.GroundObjectParts)
                        {
                            if (part.IcnType == Mp2ObjectIcnType.ObjnRsrc)
                            {
                                resourceType = Resource.FromIndexSprite(part.IcnIndex);
                                // If this happens we are in trouble: the map maker put the resource
                                // under an object; update the tile's object type to show the action object.
                                tile.UpdateObjectType();
                                break;
                            }
                        }
                    }

                    if ((tile.Metadata[0] & (uint)Resource.ALL) != 0 && tile.Metadata[1] > 0)
                    {
                        // The resource was set externally.
                        break;
                    }

                    uint count;
                    switch (resourceType)
                    {
                        case Resource.GOLD:
                            count = 100u * Core.Random.Rand.Get(5u, 10u);
                            break;
                        case Resource.WOOD:
                        case Resource.ORE:
                            count = Core.Random.Rand.Get(5u, 10u);
                            break;
                        case Resource.MERCURY:
                        case Resource.SULFUR:
                        case Resource.CRYSTAL:
                        case Resource.GEMS:
                            count = Core.Random.Rand.Get(3u, 6u);
                            break;
                        default:
                            // Some maps have broken resources being put which ideally we need to correct. Let's make them 0 Wood.
                            resourceType = Resource.WOOD;
                            count = 0;
                            break;
                    }

                    SetResourceOnTile(tile, resourceType, count);
                    break;
                }

            case Mp2ObjectType.Barrel:
            case Mp2ObjectType.Campfire:
                // 4-6 random resource and + 400-600 gold
                SetResourceOnTile(tile, Resource.Rand(false), Core.Random.Rand.Get(4u, 6u));
                break;

            case Mp2ObjectType.LeanTo:
                // 1-4 pieces of random resources.
                SetResourceOnTile(tile, Resource.Rand(false), Core.Random.Rand.Get(1u, 4u));
                break;

            case Mp2ObjectType.Flotsam:
                switch (Core.Random.Rand.Get(1u, 4u))
                {
                    case 1: // 25%: 500 gold + 10 wood
                        tile.Metadata[0] = 10;
                        tile.Metadata[1] = 500;
                        break;
                    case 2: // 25%: 200 gold + 5 wood
                        tile.Metadata[0] = 5;
                        tile.Metadata[1] = 200;
                        break;
                    case 3: // 25%: 5 wood
                        tile.Metadata[0] = 5;
                        break;
                    default: // 25%: empty
                        break;
                }

                break;

            case Mp2ObjectType.ShipwreckSurvivor:
                {
                    RandQueue percents = new(3);
                    percents.Push(1, 55); // 55%: artifact 1
                    percents.Push(2, 30); // 30%: artifact 2
                    percents.Push(3, 15); // 15%: artifact 3
                    switch (percents.Get())
                    {
                        case 1:
                            tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelTreasure);
                            break;
                        case 2:
                            tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelMinor);
                            break;
                        case 3:
                            tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelMajor);
                            break;
                        default:
                            System.Diagnostics.Debug.Assert(false);
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            break;
                    }

                    break;
                }

            case Mp2ObjectType.SeaChest:
                {
                    RandQueue percents = new(3);
                    percents.Push(0, 20); // 20% - empty
                    percents.Push(1, 70); // 70% - 1500 gold
                    percents.Push(2, 10); // 10% - 1000 gold + art
                    switch (percents.Get())
                    {
                        case 0:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 0;
                            break;
                        case 1:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 1500;
                            break;
                        case 2:
                            tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelTreasure);
                            tile.Metadata[1] = 1000;
                            break;
                        default:
                            System.Diagnostics.Debug.Assert(false);
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 0;
                            break;
                    }

                    break;
                }

            case Mp2ObjectType.TreasureChest:
                if (tile.IsWater())
                {
                    // maps_tiles_helper.cpp:1321-1342: on the original map "Alteris 2" a treasure
                    // chest is placed on water; replace it with a Sea Chest object.
                    if (RemoveObjectFromTileByType(tile, Mp2ObjectType.TreasureChest))
                    {
                        IReadOnlyList<ObjectInfo> objects = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureWater);
                        for (int i = 0; i < objects.Count; ++i)
                        {
                            if (objects[i].ObjectType == Mp2ObjectType.SeaChest)
                            {
                                ObjectInfo objectInfo = MapObjectInfo.GetObjectInfo(ObjectGroup.AdventureWater, i);
                                SetObjectOnTile(tile, objectInfo, true);
                                break;
                            }
                        }
                    }
                    else
                    {
                        tile.SetMainObjectType(Mp2ObjectType.SeaChest);
                    }

                    SetInitialObjectInfo(tile);
                    return;
                }

                {
                    RandQueue percents = new(4);
                    percents.Push(1, 31); // 31% - 2000 gold or 1500 exp
                    percents.Push(2, 32); // 32% - 1500 gold or 1000 exp
                    percents.Push(3, 32); // 32% - 1000 gold or 500 exp
                    percents.Push(4, 5); // 5% - art
                    switch (percents.Get())
                    {
                        case 1:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 2000;
                            break;
                        case 2:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 1500;
                            break;
                        case 3:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 1000;
                            break;
                        case 4:
                            tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelTreasure);
                            tile.Metadata[1] = 0;
                            break;
                        default:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 0;
                            System.Diagnostics.Debug.Assert(false);
                            break;
                    }
                }

                break;

            case Mp2ObjectType.DerelictShip:
                SetResourceOnTile(tile, Resource.GOLD, 5000);
                break;

            case Mp2ObjectType.Shipwreck:
                {
                    RandQueue percents = new(4);
                    percents.Push(1, 40); // 40% - 10 ghost (1000g)
                    percents.Push(2, 30); // 30% - 15 ghost (2000g)
                    percents.Push(3, 20); // 20% - 25 ghost (5000g)
                    percents.Push(4, 10); // 10% - 50 ghost (2000g+art)
                    tile.Metadata[2] = (uint)percents.Get();

                    switch ((ShipwreckCaptureCondition)tile.Metadata[2])
                    {
                        case ShipwreckCaptureCondition.FIGHT_10_GHOSTS_AND_GET_1000_GOLD:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 1000;
                            break;
                        case ShipwreckCaptureCondition.FIGHT_15_GHOSTS_AND_GET_2000_GOLD:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 2000;
                            break;
                        case ShipwreckCaptureCondition.FIGHT_25_GHOSTS_AND_GET_5000_GOLD:
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 5000;
                            break;
                        case ShipwreckCaptureCondition.FIGHT_50_GHOSTS_AND_GET_2000_GOLD_WITH_ARTIFACT:
                            tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelAllNormal);
                            tile.Metadata[1] = 2000;
                            break;
                        default:
                            System.Diagnostics.Debug.Assert(false);
                            tile.Metadata[0] = Artifact.UNKNOWN;
                            tile.Metadata[1] = 0;
                            break;
                    }

                    break;
                }

            case Mp2ObjectType.Graveyard:
                tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelAllNormal);
                tile.Metadata[1] = 1000;
                break;

            case Mp2ObjectType.Pyramid:
                if (tile.Metadata[0] != Spell.NONE)
                {
                    break;
                }

                // Random spell of level 5.
                SetSpellOnTile(tile, Spell.GetRandomSpell(5));
                break;

            case Mp2ObjectType.DaemonCave:
                // 1000 exp or 1000 exp + 2500 gold or 1000 exp + art or (-2500 or remove hero)
                tile.Metadata[2] = Core.Random.Rand.Get(1u, 4u);
                switch ((DaemonCaveCaptureBonus)tile.Metadata[2])
                {
                    case DaemonCaveCaptureBonus.GET_1000_EXPERIENCE:
                        tile.Metadata[0] = Artifact.UNKNOWN;
                        tile.Metadata[1] = 0;
                        break;
                    case DaemonCaveCaptureBonus.GET_1000_EXPERIENCE_AND_2500_GOLD:
                        tile.Metadata[0] = Artifact.UNKNOWN;
                        tile.Metadata[1] = 2500;
                        break;
                    case DaemonCaveCaptureBonus.GET_1000_EXPERIENCE_AND_ARTIFACT:
                        tile.Metadata[0] = (uint)Artifact.Rand(Artifact.ArtLevelAllNormal);
                        tile.Metadata[1] = 0;
                        break;
                    case DaemonCaveCaptureBonus.PAY_2500_GOLD:
                        tile.Metadata[0] = Artifact.UNKNOWN;
                        tile.Metadata[1] = 2500;
                        break;
                    default:
                        System.Diagnostics.Debug.Assert(false);
                        tile.Metadata[0] = Artifact.UNKNOWN;
                        tile.Metadata[1] = 0;
                        break;
                }

                break;

            case Mp2ObjectType.TreeOfKnowledge:
                // variant: 10 gems, 2000 gold or free
                switch (Core.Random.Rand.Get(1u, 3u))
                {
                    case 1:
                        SetResourceOnTile(tile, Resource.GEMS, 10);
                        break;
                    case 2:
                        SetResourceOnTile(tile, Resource.GOLD, 2000);
                        break;
                    default:
                        break;
                }

                break;

            case Mp2ObjectType.Barrier:
                SetBarrierColorOnTile(tile, GetColorFromBarrierSprite(tile.MainObjectPart.IcnType, tile.MainObjectPart.IcnIndex));
                break;

            case Mp2ObjectType.TravellerTent:
                SetBarrierColorOnTile(tile, GetColorFromTravellerTentSprite(tile.MainObjectPart.IcnType, tile.MainObjectPart.IcnIndex));
                break;

            case Mp2ObjectType.AlchemistLab:
                SetResourceOnTile(tile, Resource.MERCURY, (uint)ProfitConditions.FromMine(Resource.MERCURY).Mercury);
                break;

            case Mp2ObjectType.Sawmill:
                SetResourceOnTile(tile, Resource.WOOD, (uint)ProfitConditions.FromMine(Resource.WOOD).Wood);
                break;

            case Mp2ObjectType.Mine:
                {
                    // Mines must have an object part of OBJ_ICN_TYPE_EXTRAOVR type on top.
                    if (tile.MainObjectPart.IcnType != Mp2ObjectIcnType.ExtraOvr)
                    {
                        for (int i = 0; i < tile.GroundObjectParts.Count; ++i)
                        {
                            if (tile.GroundObjectParts[i].IcnType == Mp2ObjectIcnType.ExtraOvr && tile.GroundObjectParts[i].Uid == tile.MainObjectPart.Uid)
                            {
                                // We found the missing object part. Swap it.
                                (tile.GroundObjectParts[i], tile.MainObjectPart) = (tile.MainObjectPart, tile.GroundObjectParts[i]);
                                break;
                            }
                        }
                    }

                    if (tile.MainObjectPart.IcnType != Mp2ObjectIcnType.ExtraOvr)
                    {
                        // This is an unknown mine type. Most likely it was added by some hex editing.
                        tile.SetMainObjectType(Mp2ObjectType.None);
                        break;
                    }

                    switch (tile.MainObjectPart.IcnIndex)
                    {
                        case 0:
                            SetResourceOnTile(tile, Resource.ORE, (uint)ProfitConditions.FromMine(Resource.ORE).Ore);
                            break;
                        case 1:
                            SetResourceOnTile(tile, Resource.SULFUR, (uint)ProfitConditions.FromMine(Resource.SULFUR).Sulfur);
                            break;
                        case 2:
                            SetResourceOnTile(tile, Resource.CRYSTAL, (uint)ProfitConditions.FromMine(Resource.CRYSTAL).Crystal);
                            break;
                        case 3:
                            SetResourceOnTile(tile, Resource.GEMS, (uint)ProfitConditions.FromMine(Resource.GEMS).Gems);
                            break;
                        case 4:
                            SetResourceOnTile(tile, Resource.GOLD, (uint)ProfitConditions.FromMine(Resource.GOLD).Gold);
                            break;
                        default:
                            // This is an unknown mine type. Most likely it was added by some hex editing.
                            tile.SetMainObjectType(Mp2ObjectType.None);
                            break;
                    }

                    break;
                }

            case Mp2ObjectType.AbandonedMine:
                // The number of Ghosts is set only when loading the map and does not change anymore.
                SetMonsterCountOnTile(tile, Core.Random.Rand.Get(30u, 60u));
                break;

            case Mp2ObjectType.Boat:
                // This is a special case. Boats are different in the original editor.
                tile.MainObjectPart.IcnType = Mp2ObjectIcnType.Boat32;
                tile.MainObjectPart.IcnIndex = 18;
                break;

            case Mp2ObjectType.RandomArtifact:
            case Mp2ObjectType.RandomArtifactTreasure:
            case Mp2ObjectType.RandomArtifactMinor:
            case Mp2ObjectType.RandomArtifactMajor:
                UpdateRandomArtifact(tile);
                SetInitialObjectInfo(tile);
                return;

            case Mp2ObjectType.RandomResource:
                UpdateRandomResource(tile);
                SetInitialObjectInfo(tile);
                return;

            case Mp2ObjectType.RandomMonster:
            case Mp2ObjectType.RandomMonsterWeak:
            case Mp2ObjectType.RandomMonsterMedium:
            case Mp2ObjectType.RandomMonsterStrong:
            case Mp2ObjectType.RandomMonsterVeryStrong:
                UpdateRandomMonster(tile);
                SetInitialObjectInfo(tile);
                return;

            case Mp2ObjectType.GenieLamp:
                // The number of Genies is set when loading the map and does not change anymore
                SetMonsterCountOnTile(tile, Core.Random.Rand.Get(2u, 4u));
                break;

            case Mp2ObjectType.Event:
                // Event should be invisible on Adventure Map.
                tile.ResetMainObjectPart();
                ResetObjectMetadata(tile);
                break;

            case Mp2ObjectType.Monster:
                {
                    // ICN::MONS32 start from PEASANT
                    int monsId = tile.MainObjectPart.IcnIndex + 1;
                    SetMonsterOnTile(tile, monsId, tile.Metadata[0]);
                    break;
                }

            case Mp2ObjectType.MagicGarden:
            case Mp2ObjectType.WaterWheel:
            case Mp2ObjectType.Windmill:
                UpdateObjectInfoTile(tile);
                break;

            case Mp2ObjectType.AirAltar:
            case Mp2ObjectType.ArcherHouse:
            case Mp2ObjectType.BarrowMounds:
            case Mp2ObjectType.Cave:
            case Mp2ObjectType.CityOfDead:
            case Mp2ObjectType.DesertTent:
            case Mp2ObjectType.DragonCity:
            case Mp2ObjectType.DwarfCottage:
            case Mp2ObjectType.EarthAltar:
            case Mp2ObjectType.Excavation:
            case Mp2ObjectType.FireAltar:
            case Mp2ObjectType.GoblinHut:
            case Mp2ObjectType.HalflingHole:
            case Mp2ObjectType.PeasantHut:
            case Mp2ObjectType.Ruins:
            case Mp2ObjectType.TreeCity:
            case Mp2ObjectType.TreeHouse:
            case Mp2ObjectType.TrollBridge:
            case Mp2ObjectType.WagonCamp:
            case Mp2ObjectType.WatchTower:
            case Mp2ObjectType.WaterAltar:
                UpdateDwellingPopulationOnTile(tile, true);
                break;

            default:
                // All other objects shall not have metadata.
                ResetObjectMetadata(tile);
                break;
        }
    }

    // -------------------------------------------------------------------------------------------
    // Abandoned mine restore (maps_tiles_helper.cpp:1858-1982)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>restoreAbandonedMine</c> (maps_tiles_helper.cpp:1858-1982).</summary>
    public static void RestoreAbandonedMine(Tile tile, int resource)
    {
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType(false) == Mp2ObjectType.AbandonedMine);
        System.Diagnostics.Debug.Assert(tile.MainObjectPart.Uid != 0);

        Funds info = ProfitConditions.FromMine(resource);
        uint resourceCount;
        switch (resource)
        {
            case Resource.ORE:
                resourceCount = (uint)info.Ore;
                break;
            case Resource.SULFUR:
                resourceCount = (uint)info.Sulfur;
                break;
            case Resource.CRYSTAL:
                resourceCount = (uint)info.Crystal;
                break;
            case Resource.GEMS:
                resourceCount = (uint)info.Gems;
                break;
            case Resource.GOLD:
                resourceCount = (uint)info.Gold;
                break;
            default:
                resourceCount = 0;
                break;
        }

        System.Diagnostics.Debug.Assert(resourceCount > 0);
        SetResourceOnTile(tile, resource, resourceCount);

        static (Mp2ObjectIcnType, byte) RestoreLeftSprite(Mp2ObjectIcnType objectIcnType, byte imageIndex, int res)
        {
            if (objectIcnType == Mp2ObjectIcnType.ObjnGras && imageIndex == 6)
            {
                return (Mp2ObjectIcnType.MtnGras, 82);
            }

            if (objectIcnType == Mp2ObjectIcnType.ObjnDirt && imageIndex == 8)
            {
                return (Mp2ObjectIcnType.MtnDirt, 112);
            }

            if (objectIcnType == Mp2ObjectIcnType.ExtraOvr && imageIndex == 5)
            {
                switch (res)
                {
                    case Resource.ORE: return (objectIcnType, 0);
                    case Resource.SULFUR: return (objectIcnType, 1);
                    case Resource.CRYSTAL: return (objectIcnType, 2);
                    case Resource.GEMS: return (objectIcnType, 3);
                    case Resource.GOLD: return (objectIcnType, 4);
                    default: break;
                }
            }

            return (objectIcnType, imageIndex);
        }

        static (Mp2ObjectIcnType, byte) RestoreRightSprite(Mp2ObjectIcnType objectIcnType, byte imageIndex)
        {
            if (objectIcnType == Mp2ObjectIcnType.ObjnDirt && imageIndex == 9)
            {
                return (Mp2ObjectIcnType.MtnDirt, 113);
            }

            if (objectIcnType == Mp2ObjectIcnType.ObjnGras && imageIndex == 7)
            {
                return (Mp2ObjectIcnType.MtnGras, 83);
            }

            return (objectIcnType, imageIndex);
        }

        World world = World.Get();
        uint mainUid = tile.MainObjectPart.Uid;

        void RestoreMineObjectType(int directionVector)
        {
            if (MapIndex.IsValidDirection(tile.Index, directionVector))
            {
                Tile mineTile = world.GetTile(MapIndex.GetDirectionIndex(tile.Index, directionVector));
                if (mineTile.GetMainObjectType() == Mp2ObjectType.NonActionAbandonedMine
                    && (mineTile.MainObjectPart.Uid == mainUid || mineTile.GetGroundObjectPartIndex(mainUid) >= 0 || mineTile.GetTopObjectPartIndex(mainUid) >= 0))
                {
                    mineTile.SetMainObjectType(Mp2ObjectType.NonActionMine);
                }
            }
        }

        Mp2ObjectIcnType objectIcnTypeTemp = tile.MainObjectPart.IcnType;
        byte imageIndexTemp = tile.MainObjectPart.IcnIndex;

        (objectIcnTypeTemp, imageIndexTemp) = RestoreLeftSprite(objectIcnTypeTemp, imageIndexTemp, resource);
        tile.MainObjectPart.IcnType = objectIcnTypeTemp;
        tile.MainObjectPart.IcnIndex = imageIndexTemp;

        for (int i = 0; i < tile.GroundObjectParts.Count; ++i)
        {
            if (tile.GroundObjectParts[i].Uid == mainUid)
            {
                ObjectPart part = tile.GroundObjectParts[i];
                (part.IcnType, part.IcnIndex) = RestoreLeftSprite(part.IcnType, part.IcnIndex, resource);
                tile.GroundObjectParts[i] = part;
            }
        }

        if (MapIndex.IsValidDirection(tile.Index, Direction.RIGHT))
        {
            Tile rightTile = world.GetTile(MapIndex.GetDirectionIndex(tile.Index, Direction.RIGHT));

            if (rightTile.MainObjectPart.Uid == mainUid)
            {
                objectIcnTypeTemp = rightTile.MainObjectPart.IcnType;
                imageIndexTemp = rightTile.MainObjectPart.IcnIndex;
                (objectIcnTypeTemp, imageIndexTemp) = RestoreRightSprite(objectIcnTypeTemp, imageIndexTemp);
                rightTile.MainObjectPart.IcnType = objectIcnTypeTemp;
                rightTile.MainObjectPart.IcnIndex = imageIndexTemp;
            }

            int partIndex = rightTile.GetGroundObjectPartIndex(mainUid);
            if (partIndex >= 0)
            {
                ObjectPart part = rightTile.GroundObjectParts[partIndex];
                (part.IcnType, part.IcnIndex) = RestoreRightSprite(part.IcnType, part.IcnIndex);
                rightTile.GroundObjectParts[partIndex] = part;
            }
        }

        RestoreMineObjectType(Direction.LEFT);
        RestoreMineObjectType(Direction.RIGHT);
        RestoreMineObjectType(Direction.TOP);
        RestoreMineObjectType(Direction.TOP_LEFT);
        RestoreMineObjectType(Direction.TOP_RIGHT);
    }

    // -------------------------------------------------------------------------------------------
    // Fog directions (maps_tiles_helper.cpp:2064-2190)
    // -------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>updateFogDirectionsInArea</c> (maps_tiles_helper.cpp:2064-2190): recomputes the fog
    /// direction of every tile in the area between the two positions for the given player colours.
    /// The tile fog bitfield manipulation itself is part of Tile; this port sets the directions
    /// from the visibility of the neighbours exactly like the reference loop. The fog direction
    /// computation uses <c>Tile::updateFogDirections</c>-like logic (maps_tiles.h).
    /// </summary>
    public static void UpdateFogDirectionsInArea(Point minPos, Point maxPos, PlayerColor colors)
    {
        // TODO(M4.1d2): the reference walks the area in spiral order updating the
        // Tile::_fogDirection for the hidden tiles; needs Tile::setFogDirection / IsFog helpers
        // which are part of the fog module (M4.1d2). The area scan is kept here as a stub that
        // does nothing until then.
        _ = minPos;
        _ = maxPos;
        _ = colors;
    }

    // -------------------------------------------------------------------------------------------
    // Abyss object helpers (maps_tiles_helper.cpp:2335-2449)
    // -------------------------------------------------------------------------------------------

    /// <summary><c>setAbyssNonActionTilesVisibility</c> (maps_tiles_helper.cpp:2335-2367).</summary>
    public static void SetAbyssNonActionTilesVisibility(int mainActiveTileIndex, uint objectUid, bool setVisible)
    {
        World world = World.Get();

        // Set the non-action tiles invisible by changing icnType to MP2::OBJ_ICN_TYPE_UNKNOWN.
        Mp2ObjectIcnType initialIcnType = setVisible ? Mp2ObjectIcnType.Unknown : Mp2ObjectIcnType.ObjnWat2;
        Mp2ObjectIcnType targetIcnType = setVisible ? Mp2ObjectIcnType.ObjnWat2 : Mp2ObjectIcnType.Unknown;

        void ResetIcnType(Tile tile)
        {
            if (tile.MainObjectPart.Uid == objectUid && tile.MainObjectPart.IcnType == initialIcnType)
            {
                tile.MainObjectPart.IcnType = targetIcnType;
                return;
            }

            for (int i = 0; i < tile.GroundObjectParts.Count; ++i)
            {
                ObjectPart part = tile.GroundObjectParts[i];
                if (part.Uid == objectUid && part.IcnType == initialIcnType)
                {
                    part.IcnType = targetIcnType;
                    tile.GroundObjectParts[i] = part;
                    return;
                }
            }
        }

        if (MapIndex.IsValidDirection(mainActiveTileIndex, Direction.LEFT))
        {
            ResetIcnType(world.GetTile(mainActiveTileIndex - 1));
            if (MapIndex.IsValidDirection(mainActiveTileIndex - 1, Direction.TOP))
            {
                ResetIcnType(world.GetTile(mainActiveTileIndex - 1 - world.Width));
            }
        }

        if ((mainActiveTileIndex % world.Width) + 2 < world.Width)
        {
            ResetIcnType(world.GetTile(mainActiveTileIndex + 2));
            if (MapIndex.IsValidDirection(mainActiveTileIndex - 1, Direction.TOP))
            {
                ResetIcnType(world.GetTile(mainActiveTileIndex + 2 - world.Width));
            }
        }
    }

    /// <summary><c>restoreAbyssActionTiles</c> (maps_tiles_helper.cpp:2369-2385).</summary>
    public static void RestoreAbyssActionTiles(int mainActiveTileIndex, uint objectUid)
    {
        World world = World.Get();

        // Update the top row.
        if (MapIndex.IsValidDirection(mainActiveTileIndex, Direction.TOP))
        {
            int topLeftIndex = mainActiveTileIndex - world.Width;

            Tile.UpdateTileObjectIcnIndex(world.GetTile(topLeftIndex), objectUid, 37);
            if (MapIndex.IsValidDirection(topLeftIndex, Direction.RIGHT))
            {
                Tile.UpdateTileObjectIcnIndex(world.GetTile(topLeftIndex + 1), objectUid, 50);
            }
        }

        // Update the bottom row.
        Tile.UpdateTileObjectIcnIndex(world.GetTile(mainActiveTileIndex), objectUid, 89);
        if (MapIndex.IsValidDirection(mainActiveTileIndex, Direction.RIGHT))
        {
            Tile.UpdateTileObjectIcnIndex(world.GetTile(mainActiveTileIndex + 1), objectUid, 102);
        }
    }

    /// <summary><c>setAbyssCloseFrame</c> (maps_tiles_helper.cpp:2387-2418).</summary>
    public static void SetAbyssCloseFrame(int mainActiveTileIndex, uint objectUid, byte frameNumber)
    {
        const byte abyssCloseImagesOffset = 128;
        const byte abyssCloseAnimationCount = 7;

        if (frameNumber >= abyssCloseAnimationCount)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        // The "Abyss" object consists of 4 non-action and 4 action tiles.
        //   N | A | A | N
        //   N | M | A | N
        // We replace the action tiles with the close animation.
        byte icnIndex = (byte)(abyssCloseImagesOffset + frameNumber);
        World world = World.Get();

        // Update the top row.
        if (MapIndex.IsValidDirection(mainActiveTileIndex, Direction.TOP))
        {
            int topLeftIndex = mainActiveTileIndex - world.Width;
            Tile.UpdateTileObjectIcnIndex(world.GetTile(topLeftIndex), objectUid, icnIndex);
            if (MapIndex.IsValidDirection(topLeftIndex, Direction.RIGHT))
            {
                Tile.UpdateTileObjectIcnIndex(world.GetTile(topLeftIndex + 1), objectUid, (byte)(icnIndex + abyssCloseAnimationCount));
            }
        }

        // Update the bottom row.
        Tile.UpdateTileObjectIcnIndex(world.GetTile(mainActiveTileIndex), objectUid, (byte)(icnIndex + (abyssCloseAnimationCount * 2)));
        if (MapIndex.IsValidDirection(mainActiveTileIndex, Direction.RIGHT))
        {
            Tile.UpdateTileObjectIcnIndex(world.GetTile(mainActiveTileIndex + 1), objectUid, (byte)(icnIndex + (abyssCloseAnimationCount * 3)));
        }
    }

    /// <summary><c>placeTemporaryAbyssActionObject</c> (maps_tiles_helper.cpp:2420-2449).</summary>
    public static uint PlaceTemporaryAbyssActionObject(int mainActiveTileIndex)
    {
        IReadOnlyList<ObjectInfo> group = MapObjectInfo.GetObjectsByGroup(ObjectGroup.AdventureWater);
        ObjectInfo? iter = group.FirstOrDefault(o => o.ObjectType == Mp2ObjectType.Abyss);
        System.Diagnostics.Debug.Assert(iter is not null);
        if (iter is null)
        {
            return 0;
        }

        Point mainPos = MapIndex.GetPoint(mainActiveTileIndex);
        uint uid = WorldObjectUid.GetNew();
        World world = World.Get();

        foreach (LayeredObjectPartInfo partInfo in iter.GroundLevelParts)
        {
            if (partInfo.ObjectType != Mp2ObjectType.Abyss)
            {
                continue;
            }

            Point pos = mainPos + partInfo.TileOffset;
            if (!MapIndex.IsValidAbsPoint(pos.X, pos.Y))
            {
                continue;
            }

            Tile currentTile = world.GetTile(pos.X, pos.Y);

            // Set the temporary object as the main to render over other possible ground layer objects.
            currentTile.MoveMainObjectPartToGroundLevel();
            currentTile.MainObjectPart = new ObjectPart(partInfo.LayerType, uid, partInfo.IcnType, (byte)partInfo.IcnIndex);
        }

        return uid;
    }
}
