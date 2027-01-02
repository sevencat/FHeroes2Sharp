using FHeroes2.Assets.Localization;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Maps::Ground::</c> (fheroes2 <c>src/fheroes2/maps/ground.h:32-83</c>,
/// <c>ground.cpp:33-167</c>): the terrain type bits and the GROUND32.TIL image-index ranges.
/// </summary>
public static class Ground
{
    public const int UNKNOWN = 0x0000;
    public const int DESERT = 0x0001;
    public const int SNOW = 0x0002;
    public const int SWAMP = 0x0004;
    public const int WASTELAND = 0x0008;
    public const int BEACH = 0x0010;
    public const int LAVA = 0x0020;
    public const int DIRT = 0x0040;
    public const int GRASS = 0x0080;
    public const int WATER = 0x0100;
    public const int ALL = DESERT | SNOW | SWAMP | WASTELAND | BEACH | LAVA | DIRT | GRASS;

    // GroundImageStartIndex (ground.h:50-62).
    public const ushort WATER_START_IMAGE_INDEX = 0;
    public const ushort GRASS_START_IMAGE_INDEX = 30;
    public const ushort SNOW_START_IMAGE_INDEX = 92;
    public const ushort SWAMP_START_IMAGE_INDEX = 146;
    public const ushort LAVA_START_IMAGE_INDEX = 208;
    public const ushort DESERT_START_IMAGE_INDEX = 262;
    public const ushort DIRT_START_IMAGE_INDEX = 321;
    public const ushort WASTELAND_START_IMAGE_INDEX = 361;
    public const ushort BEACH_START_IMAGE_INDEX = 415;
    public const ushort MAX_IMAGE_INDEX = 432;

    public const uint RoadPenalty = 75;
    public const uint DefaultGroundPenalty = 100;
    public const uint FastestMovePenalty = RoadPenalty;
    public const uint SlowestMovePenalty = 200;

    /// <summary><c>Maps::Ground::getTerrainStartImageIndex</c> (ground.cpp:33-59).</summary>
    public static ushort GetTerrainStartImageIndex(int groundId) => groundId switch
    {
        WATER => WATER_START_IMAGE_INDEX,
        GRASS => GRASS_START_IMAGE_INDEX,
        SNOW => SNOW_START_IMAGE_INDEX,
        SWAMP => SWAMP_START_IMAGE_INDEX,
        LAVA => LAVA_START_IMAGE_INDEX,
        DESERT => DESERT_START_IMAGE_INDEX,
        DIRT => DIRT_START_IMAGE_INDEX,
        WASTELAND => WASTELAND_START_IMAGE_INDEX,
        BEACH => BEACH_START_IMAGE_INDEX,
        _ => 0,
    };

    /// <summary><c>Maps::Ground::getGroundByImageIndex</c> (ground.cpp:61-94).</summary>
    public static int GetGroundByImageIndex(ushort terrainImageIndex)
    {
        if (GRASS_START_IMAGE_INDEX > terrainImageIndex)
        {
            return WATER;
        }

        if (SNOW_START_IMAGE_INDEX > terrainImageIndex)
        {
            return GRASS;
        }

        if (SWAMP_START_IMAGE_INDEX > terrainImageIndex)
        {
            return SNOW;
        }

        if (LAVA_START_IMAGE_INDEX > terrainImageIndex)
        {
            return SWAMP;
        }

        if (DESERT_START_IMAGE_INDEX > terrainImageIndex)
        {
            return LAVA;
        }

        if (DIRT_START_IMAGE_INDEX > terrainImageIndex)
        {
            return DESERT;
        }

        if (WASTELAND_START_IMAGE_INDEX > terrainImageIndex)
        {
            return DIRT;
        }

        if (BEACH_START_IMAGE_INDEX > terrainImageIndex)
        {
            return WASTELAND;
        }

        if (MAX_IMAGE_INDEX > terrainImageIndex)
        {
            return BEACH;
        }

        return UNKNOWN;
    }

    /// <summary><c>Maps::Ground::isTerrainTransitionImage</c> (ground.cpp:96-117).</summary>
    public static bool IsTerrainTransitionImage(ushort terrainImageIndex)
    {
        int groundId = GetGroundByImageIndex(terrainImageIndex);
        switch (groundId)
        {
            case WATER:
            case DIRT:
                return terrainImageIndex < 16U + GetTerrainStartImageIndex(groundId);
            case GRASS:
            case SNOW:
            case SWAMP:
            case LAVA:
            case DESERT:
            case WASTELAND:
                return terrainImageIndex < 38U + GetTerrainStartImageIndex(groundId);
            case BEACH:
                return false;
            default:
                return false;
        }
    }

    /// <summary><c>Maps::Ground::doesTerrainImageIndexContainEmbeddedObjects</c> (ground.cpp:119-141).</summary>
    public static bool DoesTerrainImageIndexContainEmbeddedObjects(ushort terrainImageIndex)
    {
        int groundId = GetGroundByImageIndex(terrainImageIndex);
        switch (groundId)
        {
            case WATER:
                return false;
            case GRASS:
            case SWAMP:
            case SNOW:
            case WASTELAND:
            case LAVA:
            case DESERT:
                return terrainImageIndex > 45U + GetTerrainStartImageIndex(groundId);
            case DIRT:
                return terrainImageIndex > 23U + GetTerrainStartImageIndex(groundId);
            case BEACH:
                return terrainImageIndex > 7U + GetTerrainStartImageIndex(groundId);
            default:
                return false;
        }
    }

    /// <summary><c>Maps::Ground::String</c> (ground.cpp:143-167).</summary>
    public static string String(int groundId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return groundId switch
        {
            DESERT => text.GetText("Desert"),
            SNOW => text.GetText("Snow"),
            SWAMP => text.GetText("Swamp"),
            WASTELAND => text.GetText("Wasteland"),
            BEACH => text.GetText("Beach"),
            LAVA => text.GetText("Lava"),
            DIRT => text.GetText("Dirt"),
            GRASS => text.GetText("Grass"),
            WATER => text.GetText("Ocean"),
            _ => "Unknown",
        };
    }

    /// <summary>
    /// <c>Maps::Ground::GetPenalty( const Tile & tile, const uint32_t pathfindingLevel )</c>
    /// (ground.cpp:169-242). The pathfinding levels are <c>Skill::Level</c> (skill.h:162-168).
    /// </summary>
    /// <summary>
    /// <c>Maps::Ground::getRandomTerrainImageIndex( groundId, allowEmbeddedObjectsAppearOnTerrain )</c>
    /// (ground.cpp:244-294): the random terrain image index of a ground type.
    /// </summary>
    public static ushort GetRandomTerrainImageIndex(int groundId, bool allowEmbeddedObjectsAppearOnTerrain)
    {
        if (groundId == WATER)
        {
            return (ushort)((int)Core.Random.Rand.Get(0u, 3u) + 16 + GetTerrainStartImageIndex(groundId));
        }

        // Terrain images, except Water, can contain extra objects that are a part of the image.
        if (allowEmbeddedObjectsAppearOnTerrain && Core.Random.Rand.Get(0u, 6u) == 0)
        {
            switch (groundId)
            {
                case GRASS:
                case SWAMP:
                    return (ushort)((int)Core.Random.Rand.Get(0u, 15u) + 46 + GetTerrainStartImageIndex(groundId));
                case SNOW:
                case WASTELAND:
                case LAVA:
                    return (ushort)((int)Core.Random.Rand.Get(0u, 7u) + 46 + GetTerrainStartImageIndex(groundId));
                case DESERT:
                    return (ushort)((int)Core.Random.Rand.Get(0u, 12u) + 46 + GetTerrainStartImageIndex(groundId));
                case DIRT:
                    return (ushort)((int)Core.Random.Rand.Get(0u, 15u) + 24 + GetTerrainStartImageIndex(groundId));
                case BEACH:
                    return (ushort)((int)Core.Random.Rand.Get(0u, 8u) + 8 + GetTerrainStartImageIndex(groundId));
                default:
                    System.Diagnostics.Debug.Assert(false);
                    return 0;
            }
        }

        int indexOffset = (int)Core.Random.Rand.Get(0u, 7u);
        switch (groundId)
        {
            case GRASS:
            case SNOW:
            case SWAMP:
            case LAVA:
            case DESERT:
            case WASTELAND:
                return (ushort)(indexOffset + 38 + GetTerrainStartImageIndex(groundId));
            case DIRT:
                return (ushort)(indexOffset + 16 + GetTerrainStartImageIndex(groundId));
            case BEACH:
                return (ushort)(indexOffset + GetTerrainStartImageIndex(groundId));
            default:
                System.Diagnostics.Debug.Assert(false);
                return 0;
        }
    }

    public static uint GetPenalty(Tile tile, uint pathfindingLevel)
    {
        // Skill::Level values (skill.h:162-168): NONE, BASIC, ADVANCED, EXPERT.
        const uint SKILL_NONE = 0;
        const uint SKILL_BASIC = 1;
        const uint SKILL_ADVANCED = 2;
        const uint SKILL_EXPERT = 3;

        uint result = DefaultGroundPenalty;

        switch (tile.GetGround())
        {
            case DESERT:
                switch (pathfindingLevel)
                {
                    case SKILL_EXPERT:
                        break;
                    case SKILL_ADVANCED:
                        result += 50;
                        break;
                    case SKILL_BASIC:
                        result += 75;
                        break;
                    default:
                        result += 100;
                        break;
                }

                break;

            case SWAMP:
                switch (pathfindingLevel)
                {
                    case SKILL_EXPERT:
                        break;
                    case SKILL_ADVANCED:
                        result += 25;
                        break;
                    case SKILL_BASIC:
                        result += 50;
                        break;
                    default:
                        result += 75;
                        break;
                }

                break;

            case SNOW:
                switch (pathfindingLevel)
                {
                    case SKILL_EXPERT:
                    case SKILL_ADVANCED:
                        break;
                    case SKILL_BASIC:
                        result += 25;
                        break;
                    default:
                        result += 50;
                        break;
                }

                break;

            case WASTELAND:
            case BEACH:
                result += SKILL_NONE == pathfindingLevel ? 25u : 0u;
                break;

            default:
                break;
        }

        return result;
    }

}
