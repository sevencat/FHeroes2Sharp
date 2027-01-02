namespace FHeroes2.Game;

/// <summary>
/// <c>enum BuildingType : uint32_t</c> (fheroes2 <c>src/fheroes2/castle/castle.h:65-100</c>):
/// the building bit flags of a castle.
/// </summary>
public static class BuildingType
{
    public const uint BUILD_NOTHING = 0x00000000;
    public const uint BUILD_THIEVESGUILD = 0x00000001;
    public const uint BUILD_TAVERN = 0x00000002;
    public const uint BUILD_SHIPYARD = 0x00000004;
    public const uint BUILD_WELL = 0x00000008;
    public const uint BUILD_STATUE = 0x00000010;
    public const uint BUILD_LEFTTURRET = 0x00000020;
    public const uint BUILD_RIGHTTURRET = 0x00000040;
    public const uint BUILD_MARKETPLACE = 0x00000080;
    // Farm, Garbage Heap, Crystal Garden, Waterfall, Orchard, Skull Pile
    public const uint BUILD_WEL2 = 0x00000100;
    public const uint BUILD_MOAT = 0x00000200;
    // Fortifications, Coliseum, Rainbow, Dungeon, Library, Storm
    public const uint BUILD_SPEC = 0x00000400;
    public const uint BUILD_CASTLE = 0x00000800;
    public const uint BUILD_CAPTAIN = 0x00001000;
    public const uint BUILD_SHRINE = 0x00002000;
    public const uint BUILD_MAGEGUILD1 = 0x00004000;
    public const uint BUILD_MAGEGUILD2 = 0x00008000;
    public const uint BUILD_MAGEGUILD3 = 0x00010000;
    public const uint BUILD_MAGEGUILD4 = 0x00020000;
    public const uint BUILD_MAGEGUILD5 = 0x00040000;
    public const uint BUILD_MAGEGUILD = BUILD_MAGEGUILD1 | BUILD_MAGEGUILD2 | BUILD_MAGEGUILD3 | BUILD_MAGEGUILD4 | BUILD_MAGEGUILD5;
    public const uint BUILD_TENT = 0x00080000;
    public const uint DWELLING_MONSTER1 = 0x00100000;
    public const uint DWELLING_MONSTER2 = 0x00200000;
    public const uint DWELLING_MONSTER3 = 0x00400000;
    public const uint DWELLING_MONSTER4 = 0x00800000;
    public const uint DWELLING_MONSTER5 = 0x01000000;
    public const uint DWELLING_MONSTER6 = 0x02000000;
    public const uint DWELLING_MONSTERS = DWELLING_MONSTER1 | DWELLING_MONSTER2 | DWELLING_MONSTER3 | DWELLING_MONSTER4 | DWELLING_MONSTER5 | DWELLING_MONSTER6;
    public const uint DWELLING_UPGRADE2 = 0x04000000;
    public const uint DWELLING_UPGRADE3 = 0x08000000;
    public const uint DWELLING_UPGRADE4 = 0x10000000;
    public const uint DWELLING_UPGRADE5 = 0x20000000;
    public const uint DWELLING_UPGRADE6 = 0x40000000;
    // Black Dragons
    public const uint DWELLING_UPGRADE7 = 0x80000000;
    public const uint DWELLING_UPGRADES = DWELLING_UPGRADE2 | DWELLING_UPGRADE3 | DWELLING_UPGRADE4 | DWELLING_UPGRADE5 | DWELLING_UPGRADE6 | DWELLING_UPGRADE7;
}

/// <summary><c>enum class BuildingStatus : int32_t</c> (fheroes2 <c>src/fheroes2/castle/castle.h:102-113</c>).</summary>
public enum BuildingStatus
{
    UNKNOWN_COND = 0,
    ALLOW_BUILD,
    NOT_TODAY,
    ALREADY_BUILT,
    NEED_CASTLE,
    BUILD_DISABLE,
    SHIPYARD_NOT_ALLOWED,
    UNKNOWN_UPGRADE,
    REQUIRES_BUILD,
    LACK_RESOURCES,
}
