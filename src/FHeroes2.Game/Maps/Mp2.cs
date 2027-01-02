using FHeroes2.Assets.Localization;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Localization;

namespace FHeroes2.Game.Maps;

/// <summary>
/// The <c>MP2::</c> namespace helpers (fheroes2 <c>src/fheroes2/maps/mp2.cpp:38-1054</c>):
/// object type classification, the object display names (<c>StringObject</c>) and the
/// terrain digging hole sprites. Object ICN types (<see cref="Mp2ObjectIcnType"/>) map to the
/// ICN file names here.
/// </summary>
public static class Mp2
{
    /// <summary>
    /// <c>OBJ_ICN_TYPE_OBJNHAUN</c> etc. do not exist as separate game flags: the ICN name of a
    /// tile set is the lower-case of the enum name without the <c>Objn</c>/<c>Mtn</c>/<c>Tre</c>
    /// prefix pattern of the archive (<c>OBJNARTI.ICN</c>, <c>MTNSNOW.ICN</c>, <c>TRESNOW.ICN</c>).
    /// The table mirrors the switch of <c>MP2::getIcnIdFromObjectIcnType</c> (mp2.cpp:74-184)
    /// and <c>ICN::icnMap</c> (icn.cpp:36-222).
    /// </summary>
    public static string GetIcnFileName(Mp2ObjectIcnType objectIcnType) => objectIcnType switch
    {
        Mp2ObjectIcnType.Boat32 => "BOAT32.ICN",
        Mp2ObjectIcnType.ObjnArti => "OBJNARTI.ICN",
        Mp2ObjectIcnType.Mons32 => "MONS32.ICN",
        Mp2ObjectIcnType.Flag32 => "FLAG32.ICN",
        Mp2ObjectIcnType.MiniHero => "MINIHERO.ICN",
        Mp2ObjectIcnType.MtnSnow => "MTNSNOW.ICN",
        Mp2ObjectIcnType.MtnSwmp => "MTNSWMP.ICN",
        Mp2ObjectIcnType.MtnLava => "MTNLAVA.ICN",
        Mp2ObjectIcnType.MtnDsrt => "MTNDSRT.ICN",
        Mp2ObjectIcnType.MtnDirt => "MTNDIRT.ICN",
        Mp2ObjectIcnType.MtnMult => "MTNMULT.ICN",
        Mp2ObjectIcnType.ExtraOvr => "EXTRAOVR.ICN",
        Mp2ObjectIcnType.Road => "ROAD.ICN",
        Mp2ObjectIcnType.MtnCrck => "MTNCRCK.ICN",
        Mp2ObjectIcnType.MtnGras => "MTNGRAS.ICN",
        Mp2ObjectIcnType.TreJngl => "TREJNGL.ICN",
        Mp2ObjectIcnType.TreeVil => "TREEVIL.ICN",
        Mp2ObjectIcnType.ObjnTown => "OBJNTOWN.ICN",
        Mp2ObjectIcnType.ObjnTwba => "OBJNTWBA.ICN",
        Mp2ObjectIcnType.ObjnTwsh => "OBJNTWSH.ICN",
        Mp2ObjectIcnType.ObjnTwrd => "OBJNTWRD.ICN",
        Mp2ObjectIcnType.ObjnXtra => "OBJNXTRA.ICN",
        Mp2ObjectIcnType.ObjnWat2 => "OBJNWAT2.ICN",
        Mp2ObjectIcnType.ObjnMul2 => "OBJNMUL2.ICN",
        Mp2ObjectIcnType.TreSnow => "TRESNOW.ICN",
        Mp2ObjectIcnType.TreFir => "TREFIR.ICN",
        Mp2ObjectIcnType.TreFall => "TREFALL.ICN",
        Mp2ObjectIcnType.Stream => "STREAM.ICN",
        Mp2ObjectIcnType.ObjnRsrc => "OBJNRSRC.ICN",
        Mp2ObjectIcnType.ObjnGra2 => "OBJNGRA2.ICN",
        Mp2ObjectIcnType.TreDeci => "TREDECI.ICN",
        Mp2ObjectIcnType.ObjnWatr => "OBJNWATR.ICN",
        Mp2ObjectIcnType.ObjnGras => "OBJNGRAS.ICN",
        Mp2ObjectIcnType.ObjnSnow => "OBJNSNOW.ICN",
        Mp2ObjectIcnType.ObjnSwmp => "OBJNSWMP.ICN",
        Mp2ObjectIcnType.ObjnLava => "OBJNLAVA.ICN",
        Mp2ObjectIcnType.ObjnDsrt => "OBJNDSRT.ICN",
        Mp2ObjectIcnType.ObjnDirt => "OBJNDIRT.ICN",
        Mp2ObjectIcnType.ObjnCrck => "OBJNCRCK.ICN",
        Mp2ObjectIcnType.ObjnLav3 => "OBJNLAV3.ICN",
        Mp2ObjectIcnType.ObjnMult => "OBJNMULT.ICN",
        Mp2ObjectIcnType.ObjnLav2 => "OBJNLAV2.ICN",
        // mp2.cpp:163-177: the expansion location tilesets fall back to ICN::UNKNOWN unless
        // Price of Loyalty support is enabled.
        Mp2ObjectIcnType.XLoc1 => Settings.Get().IsPriceOfLoyaltySupported() ? "X_LOC1.ICN" : IcnFiles.Unknown,
        Mp2ObjectIcnType.XLoc2 => Settings.Get().IsPriceOfLoyaltySupported() ? "X_LOC2.ICN" : IcnFiles.Unknown,
        Mp2ObjectIcnType.XLoc3 => Settings.Get().IsPriceOfLoyaltySupported() ? "X_LOC3.ICN" : IcnFiles.Unknown,
        _ => IcnFiles.Unknown,
    };

    /// <summary><c>getIcnIdFromObjectIcnType</c> (mp2.cpp:74-184): the ICN file of a tile set.</summary>
    public static string GetIcnIdFromObjectIcnType(Mp2ObjectIcnType objectIcnType) => GetIcnFileName(objectIcnType);

    private static bool IsObjectCanBeAction(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.None or Mp2ObjectType.Coast or Mp2ObjectType.NothingSpecial or Mp2ObjectType.MossyRock
            or Mp2ObjectType.TarPit or Mp2ObjectType.Reefs or Mp2ObjectType.Trees or Mp2ObjectType.Mountains or Mp2ObjectType.Volcano
            or Mp2ObjectType.Flowers or Mp2ObjectType.Rock or Mp2ObjectType.WaterLake or Mp2ObjectType.Mandrake or Mp2ObjectType.DeadTree
            or Mp2ObjectType.Stump or Mp2ObjectType.Crater or Mp2ObjectType.Cactus or Mp2ObjectType.Mound or Mp2ObjectType.Dune
            or Mp2ObjectType.Lavapool or Mp2ObjectType.Shrub or Mp2ObjectType.SwampyLake or Mp2ObjectType.FrozenLake => false,
        _ => true,
    };

    /// <summary><c>isHiddenForPuzzle</c> (mp2.cpp:186-222).</summary>
    public static bool IsHiddenForPuzzle(int terrainType, Mp2ObjectIcnType objectIcnType, byte index)
    {
        switch (objectIcnType)
        {
            case Mp2ObjectIcnType.Unknown or Mp2ObjectIcnType.Unused1 or Mp2ObjectIcnType.Unused2 or Mp2ObjectIcnType.Unused3
                or Mp2ObjectIcnType.Unused4 or Mp2ObjectIcnType.Unused5 or Mp2ObjectIcnType.Boat32 or Mp2ObjectIcnType.Unused7
                or Mp2ObjectIcnType.Unused8 or Mp2ObjectIcnType.Unused9 or Mp2ObjectIcnType.ObjnHaun or Mp2ObjectIcnType.ObjnArti
                or Mp2ObjectIcnType.Mons32 or Mp2ObjectIcnType.Unused13 or Mp2ObjectIcnType.Flag32 or Mp2ObjectIcnType.Unused15
                or Mp2ObjectIcnType.Unused16 or Mp2ObjectIcnType.Unused17 or Mp2ObjectIcnType.Unused18 or Mp2ObjectIcnType.Unused19
                or Mp2ObjectIcnType.MiniMon or Mp2ObjectIcnType.MiniHero or Mp2ObjectIcnType.ObjnRsrc:
                return true;
            case Mp2ObjectIcnType.ObjnMult:
                return index >= 124 && index <= 137;
            default:
                break;
        }

        return IsDiggingHoleSprite(terrainType, objectIcnType, index);
    }

    /// <summary><c>StringObject</c> (mp2.cpp:224-505): the translated name of an object type; null for an unknown type.</summary>
    public static string? StringObject(Mp2ObjectType objectType, int count = 1)
    {
        if (((int)objectType & (int)Mp2ObjectType.ActionObjectType) == (int)Mp2ObjectType.ActionObjectType)
        {
            objectType = (Mp2ObjectType)((int)objectType & ~(int)Mp2ObjectType.ActionObjectType);
        }

        GameText text = Settings.Get().Text;

        string? Plural(string singular, string plural) => count == 1 ? text.GetText(singular) : text.GetText(plural);

        return objectType switch
        {
            Mp2ObjectType.None => text.GetText("No object"),
            Mp2ObjectType.NonActionAlchemistLab => text.GetText("Alchemist Lab"),
            Mp2ObjectType.NonActionSign => text.GetText("Sign"),
            Mp2ObjectType.NonActionBuoy => text.GetText("Buoy"),
            Mp2ObjectType.NonActionSkeleton => text.GetText("Skeleton"),
            Mp2ObjectType.NonActionDaemonCave => text.GetText("Daemon Cave"),
            Mp2ObjectType.NonActionTreasureChest => text.GetText("Treasure Chest"),
            Mp2ObjectType.NonActionFaerieRing => text.GetText("Faerie Ring"),
            Mp2ObjectType.NonActionCampfire => text.GetText("Campfire"),
            Mp2ObjectType.NonActionFountain => text.GetText("Fountain"),
            Mp2ObjectType.NonActionGazebo => text.GetText("Gazebo"),
            Mp2ObjectType.NonActionGenieLamp => text.GetText("Genie Lamp"),
            Mp2ObjectType.NonActionGraveyard => text.GetText("Graveyard"),
            Mp2ObjectType.NonActionArcherHouse => text.GetText("Archer's House"),
            Mp2ObjectType.NonActionGoblinHut => text.GetText("Goblin Hut"),
            Mp2ObjectType.NonActionDwarfCottage => text.GetText("Dwarf Cottage"),
            Mp2ObjectType.NonActionPeasantHut => text.GetText("Peasant Hut"),
            Mp2ObjectType.NonActionStables => text.GetText("Stables"),
            Mp2ObjectType.NonActionAlchemistTower => text.GetText("Alchemist's Tower"),
            Mp2ObjectType.NonActionEvent => text.GetText("Event"),
            Mp2ObjectType.NonActionDragonCity => text.GetText("Dragon City"),
            Mp2ObjectType.NonActionLighthouse => Plural("Lighthouse", "Lighthouses"),
            Mp2ObjectType.NonActionWaterWheel => Plural("Water Wheel", "Water Wheels"),
            Mp2ObjectType.NonActionMine => text.GetText("Mine"),
            Mp2ObjectType.NonActionMonster => text.GetText("Monster"),
            Mp2ObjectType.NonActionObelisk => text.GetText("Obelisk"),
            Mp2ObjectType.NonActionOasis => text.GetText("Oasis"),
            Mp2ObjectType.NonActionResource => text.GetText("Resource"),
            Mp2ObjectType.Coast => text.GetText("Beach"),
            Mp2ObjectType.NonActionSawmill => text.GetText("Sawmill"),
            Mp2ObjectType.NonActionOracle => text.GetText("Oracle"),
            Mp2ObjectType.NonActionShrineFirstCircle => text.GetText("Shrine of the First Circle"),
            Mp2ObjectType.NonActionShipwreck => text.GetText("Shipwreck"),
            Mp2ObjectType.NonActionSeaChest => text.GetText("Sea Chest"),
            Mp2ObjectType.NonActionDesertTent => text.GetText("Desert Tent"),
            Mp2ObjectType.NonActionCastle => text.GetText("Castle"),
            Mp2ObjectType.NonActionStoneLiths => text.GetText("Stone Liths"),
            Mp2ObjectType.NonActionWagonCamp => text.GetText("Wagon Camp"),
            Mp2ObjectType.NonActionHutOfMagi => text.GetText("Hut of the Magi"),
            Mp2ObjectType.NonActionWhirlpool => text.GetText("Whirlpool"),
            Mp2ObjectType.NonActionWindmill => Plural("Windmill", "Windmills"),
            Mp2ObjectType.NonActionArtifact => text.GetText("Artifact"),
            Mp2ObjectType.NonActionMermaid => text.GetText("Mermaid"),
            Mp2ObjectType.NonActionBoat => text.GetText("Boat"),
            Mp2ObjectType.NonActionRandomUltimateArtifact => text.GetText("Random Ultimate Artifact"),
            Mp2ObjectType.NonActionRandomArtifact => text.GetText("Random Artifact"),
            Mp2ObjectType.NonActionRandomResource => text.GetText("Random Resource"),
            Mp2ObjectType.NonActionRandomMonster => text.GetText("Random Monster"),
            Mp2ObjectType.NonActionRandomTown => text.GetText("Random Town"),
            Mp2ObjectType.NonActionRandomCastle => text.GetText("Random Castle"),
            Mp2ObjectType.NonActionEyeOfMagi => text.GetText("Eye of the Magi"),
            Mp2ObjectType.NonActionRandomMonsterWeak => text.GetText("Random Monster - weak"),
            Mp2ObjectType.NonActionRandomMonsterMedium => text.GetText("Random Monster - medium"),
            Mp2ObjectType.NonActionRandomMonsterStrong => text.GetText("Random Monster - strong"),
            Mp2ObjectType.NonActionRandomMonsterVeryStrong => text.GetText("Random Monster - very strong"),
            Mp2ObjectType.NonActionHero => text.GetText("Hero"),
            Mp2ObjectType.NothingSpecial => text.GetText("Nothing Special"),
            Mp2ObjectType.MossyRock => text.GetText("Mossy Rock"),
            Mp2ObjectType.NonActionWatchTower => text.GetText("Watch Tower"),
            Mp2ObjectType.NonActionTreeHouse => text.GetText("Tree House"),
            Mp2ObjectType.NonActionTreeCity => text.GetText("Tree City"),
            Mp2ObjectType.NonActionRuins => text.GetText("Ruins"),
            Mp2ObjectType.NonActionFort => text.GetText("Fort"),
            Mp2ObjectType.NonActionTradingPost => text.GetText("Trading Post"),
            Mp2ObjectType.NonActionAbandonedMine => text.GetText("Abandoned Mine"),
            Mp2ObjectType.NonActionSirens => text.GetText("Sirens"),
            Mp2ObjectType.NonActionStandingStones => text.GetText("Standing Stones"),
            Mp2ObjectType.NonActionIdol => text.GetText("Idol"),
            Mp2ObjectType.NonActionTreeOfKnowledge => text.GetText("Tree of Knowledge"),
            Mp2ObjectType.NonActionWitchDoctorsHut => text.GetText("Witch Doctor's Hut"),
            Mp2ObjectType.NonActionTemple => text.GetText("Temple"),
            Mp2ObjectType.NonActionHillFort => text.GetText("Hill Fort"),
            Mp2ObjectType.NonActionHalflingHole => text.GetText("Halfling Hole"),
            Mp2ObjectType.NonActionMercenaryCamp => text.GetText("Mercenary Camp"),
            Mp2ObjectType.NonActionShrineSecondCircle => text.GetText("Shrine of the Second Circle"),
            Mp2ObjectType.NonActionShrineThirdCircle => text.GetText("Shrine of the Third Circle"),
            Mp2ObjectType.NonActionPyramid => text.GetText("Pyramid"),
            Mp2ObjectType.NonActionCityOfDead => text.GetText("City of the Dead"),
            Mp2ObjectType.NonActionExcavation => text.GetText("Excavation"),
            Mp2ObjectType.NonActionSphinx => text.GetText("Sphinx"),
            Mp2ObjectType.NonActionWagon => text.GetText("Wagon"),
            Mp2ObjectType.TarPit => text.GetText("Tar Pit"),
            Mp2ObjectType.NonActionArtesianSpring => text.GetText("Artesian Spring"),
            Mp2ObjectType.NonActionTrollBridge => text.GetText("Troll Bridge"),
            Mp2ObjectType.NonActionWateringHole => text.GetText("Watering Hole"),
            Mp2ObjectType.NonActionWitchsHut => text.GetText("Witch's Hut"),
            Mp2ObjectType.NonActionXanadu => text.GetText("Xanadu"),
            Mp2ObjectType.NonActionCave => text.GetText("Cave"),
            Mp2ObjectType.NonActionLeanTo => text.GetText("Lean-To"),
            Mp2ObjectType.NonActionMagellansMaps => text.GetText("Magellan's Maps"),
            Mp2ObjectType.NonActionFlotsam => text.GetText("Flotsam"),
            Mp2ObjectType.NonActionDerelictShip => text.GetText("Derelict Ship"),
            Mp2ObjectType.NonActionShipwreckSurvivor => text.GetText("Shipwreck Survivor"),
            Mp2ObjectType.NonActionBottle => text.GetText("Bottle"),
            Mp2ObjectType.NonActionMagicWell => text.GetText("Magic Well"),
            Mp2ObjectType.NonActionMagicGarden => Plural("Magic Garden", "Magic Gardens"),
            Mp2ObjectType.NonActionObservationTower => text.GetText("Observation Tower"),
            Mp2ObjectType.NonActionFreemansFoundry => text.GetText("Freeman's Foundry"),
            Mp2ObjectType.Reefs => text.GetText("Reefs"),
            Mp2ObjectType.Trees => text.GetText("Trees"),
            Mp2ObjectType.Mountains => text.GetText("Mountains"),
            Mp2ObjectType.Volcano => text.GetText("Volcano"),
            Mp2ObjectType.Flowers => text.GetText("Flowers"),
            Mp2ObjectType.Rock => text.GetText("Rock"),
            Mp2ObjectType.WaterLake => text.GetText("Water Lake"),
            Mp2ObjectType.Mandrake => text.GetText("Mandrake"),
            Mp2ObjectType.DeadTree => text.GetText("Dead Tree"),
            Mp2ObjectType.Stump => text.GetText("Stump"),
            Mp2ObjectType.Crater => text.GetText("Crater"),
            Mp2ObjectType.Cactus => text.GetText("Cactus"),
            Mp2ObjectType.Mound => text.GetText("Mound"),
            Mp2ObjectType.Dune => text.GetText("Dune"),
            Mp2ObjectType.Lavapool => text.GetText("Lava Pool"),
            Mp2ObjectType.Shrub => text.GetText("Shrub"),
            Mp2ObjectType.NonActionArena => text.GetText("Arena"),
            Mp2ObjectType.NonActionBarrowMounds => text.GetText("Barrow Mounds"),
            Mp2ObjectType.NonActionRandomArtifactTreasure => text.GetText("Random Artifact - Treasure"),
            Mp2ObjectType.NonActionRandomArtifactMinor => text.GetText("Random Artifact - Minor"),
            Mp2ObjectType.NonActionRandomArtifactMajor => text.GetText("Random Artifact - Major"),
            Mp2ObjectType.NonActionBarrier => text.GetText("Barrier"),
            Mp2ObjectType.NonActionTravellerTent => text.GetText("Traveller's Tent"),
            Mp2ObjectType.NonActionExpansionDwelling => "Expansion Dwelling",
            Mp2ObjectType.NonActionExpansionObject => "Expansion Object",
            Mp2ObjectType.NonActionJail => text.GetText("Jail"),
            Mp2ObjectType.NonActionFireAltar => text.GetText("Fire Summoning Altar"),
            Mp2ObjectType.NonActionAirAltar => text.GetText("Air Summoning Altar"),
            Mp2ObjectType.NonActionEarthAltar => text.GetText("Earth Summoning Altar"),
            Mp2ObjectType.NonActionWaterAltar => text.GetText("Water Summoning Altar"),
            Mp2ObjectType.SwampyLake => text.GetText("Swampy Lake"),
            Mp2ObjectType.FrozenLake => text.GetText("Frozen Lake"),
            Mp2ObjectType.NonActionBlackCat => text.GetText("Black Cat"),
            Mp2ObjectType.NonActionBarrel => text.GetText("Barrel"),
            Mp2ObjectType.NonActionAbyss => text.GetText("Abyss"),
            _ => null,
        };
    }

    /// <summary><c>isDayLife</c> (mp2.cpp:507-511): only the Magic Well restores daily.</summary>
    public static bool IsDayLife(Mp2ObjectType objectType) => objectType == Mp2ObjectType.MagicWell;

    /// <summary><c>isWeekLife</c> (mp2.cpp:513-551).</summary>
    public static bool IsWeekLife(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.ArtesianSpring or Mp2ObjectType.MagicGarden or Mp2ObjectType.Stables or Mp2ObjectType.WaterWheel or Mp2ObjectType.Windmill
            or Mp2ObjectType.AirAltar or Mp2ObjectType.ArcherHouse or Mp2ObjectType.BarrowMounds or Mp2ObjectType.Cave or Mp2ObjectType.CityOfDead
            or Mp2ObjectType.DesertTent or Mp2ObjectType.DragonCity or Mp2ObjectType.DwarfCottage or Mp2ObjectType.EarthAltar or Mp2ObjectType.Excavation
            or Mp2ObjectType.FireAltar or Mp2ObjectType.GoblinHut or Mp2ObjectType.HalflingHole or Mp2ObjectType.PeasantHut or Mp2ObjectType.Ruins
            or Mp2ObjectType.TreeCity or Mp2ObjectType.TreeHouse or Mp2ObjectType.TrollBridge or Mp2ObjectType.WagonCamp or Mp2ObjectType.WatchTower
            or Mp2ObjectType.WaterAltar or Mp2ObjectType.Hero => true,
        _ => false,
    };

    /// <summary><c>isBattleLife</c> (mp2.cpp:553-578).</summary>
    public static bool IsBattleLife(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.FaerieRing or Mp2ObjectType.Fountain or Mp2ObjectType.Idol or Mp2ObjectType.Pyramid
            or Mp2ObjectType.Buoy or Mp2ObjectType.DerelictShip or Mp2ObjectType.Graveyard or Mp2ObjectType.Mermaid or Mp2ObjectType.Oasis
            or Mp2ObjectType.Shipwreck or Mp2ObjectType.Temple or Mp2ObjectType.WateringHole or Mp2ObjectType.BlackCat => true,
        _ => false,
    };

    /// <summary><c>isRevisitAllowedForObject</c> (mp2.cpp:580-590).</summary>
    public static bool IsRevisitAllowedForObject(Mp2ObjectType objectType, bool accessedFromWater) => objectType switch
    {
        Mp2ObjectType.Whirlpool => false,
        _ => IsInGameActionObject(objectType, accessedFromWater),
    };

    /// <summary><c>isInGameActionObject( objectType, accessedFromWater )</c> (mp2.cpp:592-599).</summary>
    public static bool IsInGameActionObject(Mp2ObjectType objectType, bool accessedFromWater) =>
        accessedFromWater ? IsWaterActionObject(objectType) : IsInGameActionObject(objectType);

    /// <summary><c>isWaterActionObject</c> (mp2.cpp:601-636).</summary>
    public static bool IsWaterActionObject(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Abyss or Mp2ObjectType.Artifact or Mp2ObjectType.Barrel or Mp2ObjectType.Bottle or Mp2ObjectType.Buoy or Mp2ObjectType.Coast
            or Mp2ObjectType.DerelictShip or Mp2ObjectType.Flotsam or Mp2ObjectType.Hero or Mp2ObjectType.MagellansMaps or Mp2ObjectType.Mermaid
            or Mp2ObjectType.SeaChest or Mp2ObjectType.Shipwreck or Mp2ObjectType.ShipwreckSurvivor or Mp2ObjectType.Sirens or Mp2ObjectType.Whirlpool => true,
        Mp2ObjectType.Boat or Mp2ObjectType.Castle => false,
        _ => IsInGameActionObject(objectType),
    };

    /// <summary><c>isInGameActionObject</c> (mp2.cpp:638-651).</summary>
    public static bool IsInGameActionObject(Mp2ObjectType objectType)
    {
        if (((int)objectType & (int)Mp2ObjectType.ActionObjectType) != (int)Mp2ObjectType.ActionObjectType)
        {
            return false;
        }

        if (objectType == Mp2ObjectType.Event)
        {
            return false;
        }

        return IsObjectCanBeAction((Mp2ObjectType)((int)objectType & ~(int)Mp2ObjectType.ActionObjectType));
    }

    /// <summary><c>isOffGameActionObject</c> (mp2.cpp:653-656).</summary>
    public static bool IsOffGameActionObject(Mp2ObjectType objectType) =>
        ((int)objectType & (int)Mp2ObjectType.ActionObjectType) == (int)Mp2ObjectType.ActionObjectType;

    /// <summary><c>getBaseActionObjectType</c> (mp2.cpp:658-670).</summary>
    public static Mp2ObjectType GetBaseActionObjectType(Mp2ObjectType objectType)
    {
        if (((int)objectType & (int)Mp2ObjectType.ActionObjectType) == (int)Mp2ObjectType.ActionObjectType)
        {
            return objectType;
        }

        if (!IsObjectCanBeAction(objectType))
        {
            return objectType;
        }

        return (Mp2ObjectType)((int)objectType | (int)Mp2ObjectType.ActionObjectType);
    }

    /// <summary><c>isValuableResourceObject</c> (mp2.cpp:672-701).</summary>
    public static bool IsValuableResourceObject(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Barrel or Mp2ObjectType.Campfire or Mp2ObjectType.DaemonCave or Mp2ObjectType.DerelictShip or Mp2ObjectType.Flotsam
            or Mp2ObjectType.Graveyard or Mp2ObjectType.LeanTo or Mp2ObjectType.MagicGarden or Mp2ObjectType.Pyramid or Mp2ObjectType.SeaChest
            or Mp2ObjectType.Shipwreck or Mp2ObjectType.ShipwreckSurvivor or Mp2ObjectType.Skeleton or Mp2ObjectType.Wagon
            or Mp2ObjectType.WaterWheel or Mp2ObjectType.Windmill => true,
        _ => IsPickupObject(objectType),
    };

    /// <summary><c>isCaptureObject</c> (mp2.cpp:703-718).</summary>
    public static bool IsCaptureObject(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.AlchemistLab or Mp2ObjectType.Castle or Mp2ObjectType.Lighthouse or Mp2ObjectType.Mine or Mp2ObjectType.Sawmill => true,
        _ => false,
    };

    /// <summary><c>isPickupObject</c> (mp2.cpp:720-740).</summary>
    public static bool IsPickupObject(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Artifact or Mp2ObjectType.Barrel or Mp2ObjectType.Bottle or Mp2ObjectType.Campfire or Mp2ObjectType.Flotsam
            or Mp2ObjectType.GenieLamp or Mp2ObjectType.Resource or Mp2ObjectType.SeaChest or Mp2ObjectType.ShipwreckSurvivor
            or Mp2ObjectType.TreasureChest => true,
        _ => false,
    };

    /// <summary><c>isArtifactObject</c> (mp2.cpp:742-761).</summary>
    public static bool IsArtifactObject(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Artifact or Mp2ObjectType.DaemonCave or Mp2ObjectType.Graveyard or Mp2ObjectType.SeaChest or Mp2ObjectType.Shipwreck
            or Mp2ObjectType.ShipwreckSurvivor or Mp2ObjectType.Skeleton or Mp2ObjectType.TreasureChest or Mp2ObjectType.Wagon => true,
        _ => false,
    };

    /// <summary><c>isBattleMandatoryifObjectIsProtected</c> (mp2.cpp:763-776).</summary>
    public static bool IsBattleMandatoryIfObjectIsProtected(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Artifact or Mp2ObjectType.Monster => true,
        _ => IsCaptureObject(objectType),
    };

    /// <summary><c>isSafeForFogDiscoveryObject</c> (mp2.cpp:778-794).</summary>
    public static bool IsSafeForFogDiscoveryObject(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.StoneLiths or Mp2ObjectType.Whirlpool or Mp2ObjectType.Sign => true,
        _ => !IsInGameActionObject(objectType),
    };

    /// <summary><c>isNeedStayFront</c> (mp2.cpp:796-816).</summary>
    public static bool IsNeedStayFront(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Barrier or Mp2ObjectType.Boat or Mp2ObjectType.Buoy or Mp2ObjectType.Hero or Mp2ObjectType.Jail or Mp2ObjectType.Mermaid
            or Mp2ObjectType.Monster or Mp2ObjectType.Shipwreck or Mp2ObjectType.Sirens or Mp2ObjectType.Skeleton => true,
        _ => IsPickupObject(objectType),
    };

    /// <summary><c>DIRECTION_ALL</c> (direction.h:65): 0x1FF.</summary>
    public const int DirectionAll = 0x1FF;

    /// <summary><c>DIRECTION_CENTER_ROW | DIRECTION_BOTTOM_ROW</c> (direction.h:60-61): RIGHT|BOTTOM_RIGHT|BOTTOM|BOTTOM_LEFT|LEFT|CENTER = 0x1B8.</summary>
    public const int DirectionCenterRowBottomRow = 0x1B8;

    /// <summary><c>Direction::UNKNOWN</c> (direction.h:37): 0.</summary>
    public const int DirectionUnknown = 0;

    /// <summary><c>getActionObjectDirection</c> (mp2.cpp:818-939).</summary>
    public static int GetActionObjectDirection(Mp2ObjectType objectType) => objectType switch
    {
        Mp2ObjectType.Abyss or Mp2ObjectType.Artifact or Mp2ObjectType.Barrel or Mp2ObjectType.Barrier or Mp2ObjectType.BlackCat or Mp2ObjectType.Boat
            or Mp2ObjectType.Bottle or Mp2ObjectType.Buoy or Mp2ObjectType.Campfire or Mp2ObjectType.Coast or Mp2ObjectType.Event or Mp2ObjectType.Flotsam
            or Mp2ObjectType.GenieLamp or Mp2ObjectType.Hero or Mp2ObjectType.Jail or Mp2ObjectType.Monster or Mp2ObjectType.RandomArtifact
            or Mp2ObjectType.RandomArtifactMajor or Mp2ObjectType.RandomArtifactMinor or Mp2ObjectType.RandomArtifactTreasure
            or Mp2ObjectType.RandomCastle or Mp2ObjectType.RandomMonster or Mp2ObjectType.RandomMonsterMedium or Mp2ObjectType.RandomMonsterStrong
            or Mp2ObjectType.RandomMonsterVeryStrong or Mp2ObjectType.RandomMonsterWeak or Mp2ObjectType.RandomResource or Mp2ObjectType.RandomTown
            or Mp2ObjectType.RandomUltimateArtifact or Mp2ObjectType.Resource or Mp2ObjectType.SeaChest or Mp2ObjectType.ShipwreckSurvivor
            or Mp2ObjectType.Skeleton or Mp2ObjectType.TreasureChest or Mp2ObjectType.Whirlpool => DirectionAll,
        Mp2ObjectType.AbandonedMine or Mp2ObjectType.AirAltar or Mp2ObjectType.AlchemistLab or Mp2ObjectType.AlchemistTower or Mp2ObjectType.ArcherHouse
            or Mp2ObjectType.Arena or Mp2ObjectType.ArtesianSpring or Mp2ObjectType.BarrowMounds or Mp2ObjectType.Castle or Mp2ObjectType.Cave
            or Mp2ObjectType.CityOfDead or Mp2ObjectType.DaemonCave or Mp2ObjectType.DerelictShip or Mp2ObjectType.DesertTent or Mp2ObjectType.DragonCity
            or Mp2ObjectType.DwarfCottage or Mp2ObjectType.EarthAltar or Mp2ObjectType.Excavation or Mp2ObjectType.EyeOfMagi
            or Mp2ObjectType.FaerieRing or Mp2ObjectType.FireAltar or Mp2ObjectType.Fort or Mp2ObjectType.Fountain or Mp2ObjectType.FreemansFoundry
            or Mp2ObjectType.Gazebo or Mp2ObjectType.GoblinHut or Mp2ObjectType.Graveyard or Mp2ObjectType.HalflingHole or Mp2ObjectType.HillFort
            or Mp2ObjectType.HutOfMagi or Mp2ObjectType.Idol or Mp2ObjectType.LeanTo or Mp2ObjectType.Lighthouse or Mp2ObjectType.MagellansMaps
            or Mp2ObjectType.MagicGarden or Mp2ObjectType.MagicWell or Mp2ObjectType.MercenaryCamp or Mp2ObjectType.Mermaid or Mp2ObjectType.Mine
            or Mp2ObjectType.Oasis or Mp2ObjectType.Obelisk or Mp2ObjectType.ObservationTower or Mp2ObjectType.Oracle or Mp2ObjectType.PeasantHut
            or Mp2ObjectType.Pyramid or Mp2ObjectType.Ruins or Mp2ObjectType.Sawmill or Mp2ObjectType.Shipwreck or Mp2ObjectType.ShrineFirstCircle
            or Mp2ObjectType.ShrineSecondCircle or Mp2ObjectType.ShrineThirdCircle or Mp2ObjectType.Sign or Mp2ObjectType.Sirens
            or Mp2ObjectType.Sphinx or Mp2ObjectType.Stables or Mp2ObjectType.StandingStones or Mp2ObjectType.StoneLiths or Mp2ObjectType.Temple
            or Mp2ObjectType.TradingPost or Mp2ObjectType.TravellerTent or Mp2ObjectType.TreeCity or Mp2ObjectType.TreeHouse
            or Mp2ObjectType.TreeOfKnowledge or Mp2ObjectType.TrollBridge or Mp2ObjectType.Wagon or Mp2ObjectType.WagonCamp
            or Mp2ObjectType.WatchTower or Mp2ObjectType.WaterAltar or Mp2ObjectType.WaterWheel or Mp2ObjectType.WateringHole
            or Mp2ObjectType.Windmill or Mp2ObjectType.WitchDoctorsHut or Mp2ObjectType.WitchsHut or Mp2ObjectType.Xanadu => DirectionCenterRowBottomRow,
        _ => DirectionUnknown,
    };

    /// <summary>
    /// <c>getDiggingHoleSprite</c> (mp2.cpp:941-989): the object tile set and index of the digging
    /// hole sprite of a terrain (<c>Maps::Ground::*</c>, ground.h). Water has no digging hole.
    /// </summary>
    public static bool GetDiggingHoleSprite(int terrainType, out Mp2ObjectIcnType objectIcnType, out byte index)
    {
        // Maps::Ground::* bit values (ground.h:37-46).
        switch (terrainType)
        {
            case 0x0001: // DESERT
                objectIcnType = Mp2ObjectIcnType.ObjnDsrt;
                index = 68;
                return true;
            case 0x0002: // SNOW
                objectIcnType = Mp2ObjectIcnType.ObjnSnow;
                index = 11;
                return true;
            case 0x0004: // SWAMP
                objectIcnType = Mp2ObjectIcnType.ObjnSwmp;
                index = 86;
                return true;
            case 0x0008: // WASTELAND
                objectIcnType = Mp2ObjectIcnType.ObjnCrck;
                index = 70;
                return true;
            case 0x0020: // LAVA
                objectIcnType = Mp2ObjectIcnType.ObjnLava;
                index = 26;
                return true;
            case 0x0040: // DIRT
                objectIcnType = Mp2ObjectIcnType.ObjnDirt;
                index = 140;
                return true;
            case 0x0010: // BEACH
            case 0x0080: // GRASS
                objectIcnType = Mp2ObjectIcnType.ObjnGra2;
                index = 9;
                return true;
            case 0x0100: // WATER
                objectIcnType = Mp2ObjectIcnType.Unknown;
                index = 255;
                return false;
            default:
                objectIcnType = Mp2ObjectIcnType.Unknown;
                index = 255;
                return false;
        }
    }

    /// <summary><c>isDiggingHoleSprite</c> (mp2.cpp:991-1001).</summary>
    public static bool IsDiggingHoleSprite(int terrainType, Mp2ObjectIcnType objectIcnType, byte index) =>
        GetDiggingHoleSprite(terrainType, out Mp2ObjectIcnType terrainObjectIcnType, out byte correctIndex)
        && objectIcnType == terrainObjectIcnType && index == correctIndex;

    /// <summary><c>doesObjectNeedExtendedMetadata</c> (mp2.cpp:1003-1021).</summary>
    public static bool DoesObjectNeedExtendedMetadata(Mp2ObjectType type) => type switch
    {
        Mp2ObjectType.Bottle or Mp2ObjectType.Castle or Mp2ObjectType.Event or Mp2ObjectType.Hero or Mp2ObjectType.Jail
            or Mp2ObjectType.RandomCastle or Mp2ObjectType.RandomTown or Mp2ObjectType.Sign or Mp2ObjectType.Sphinx => true,
        _ => false,
    };

    /// <summary><c>doesObjectContainMetadata</c> (mp2.cpp:1023-1054).</summary>
    public static bool DoesObjectContainMetadata(Mp2ObjectType type)
    {
        if (DoesObjectNeedExtendedMetadata(type))
        {
            return true;
        }

        return type switch
        {
            Mp2ObjectType.Artifact or Mp2ObjectType.Barrier or Mp2ObjectType.TravellerTent or Mp2ObjectType.ExpansionDwelling
                or Mp2ObjectType.ExpansionObject or Mp2ObjectType.Monster or Mp2ObjectType.RandomMonster or Mp2ObjectType.RandomMonsterMedium
                or Mp2ObjectType.RandomMonsterStrong or Mp2ObjectType.RandomMonsterVeryStrong or Mp2ObjectType.RandomMonsterWeak
                or Mp2ObjectType.RandomUltimateArtifact => true,
            _ => false,
        };
    }
}
