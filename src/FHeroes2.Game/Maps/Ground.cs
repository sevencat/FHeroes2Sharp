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
}
