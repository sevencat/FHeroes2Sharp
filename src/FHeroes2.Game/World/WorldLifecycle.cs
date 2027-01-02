using FHeroes2.Core.Random;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// The <c>World</c> lifecycle and post-load functions (fheroes2
/// <c>src/fheroes2/world/world.cpp:285-404, 1178-1337</c>).
/// </summary>
public sealed partial class World
{
    /// <summary><c>World::Defaults</c> (world.cpp:285-298).</summary>
    private void Defaults()
    {
        // vec_kingdoms.Init(): kingdoms are created in M5 (Heroes/Kingdom).

        // Map seed is random and persisted on saves.
        Seed = new Pcg32().NextInclusive(0, uint.MaxValue);

        // vec_heroes.Init(): heroes are created in M5.

        Castles.Init();
    }

    /// <summary><c>World::Reset</c> (world.cpp:300-337).</summary>
    private void Reset()
    {
        Width = 0;
        Height = 0;

        // maps tiles
        Tiles.Clear();

        // event day
        EventsDate.Clear();

        // rumors
        CustomRumors.Clear();

        // castles
        Castles.Clear();

        // heroes: vec_heroes.Clear() (M5)

        // extra
        CapturedObjects.Clear();
        MapObjects.Clear();

        // _ultimateArtifact.Reset() (M4.1d2: needs Artifact)

        Day = 0;
        Week = 0;
        Month = 0;

        // heroIdAsWinCondition / heroIdAsLossCondition (Heroes::UNKNOWN = 0).
        HeroIdAsWinCondition = 0;
        HeroIdAsLossCondition = 0;

        Seed = 0;
    }

    /// <summary><c>World::generateUninitializedMap</c> (world.cpp:359-404): a map of
    /// <paramref name="size"/> x <paramref name="size"/> tiles without tile initialization.</summary>
    public void GenerateUninitializedMap(int size)
    {
        if (size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        Reset();

        Width = size;
        Height = size;

        Maps.FileInfo fi = new()
        {
            Width = (byte)Width,
            Height = (byte)Height,
        };

        Settings conf = Settings.Get();

        // world.cpp:380-382.
        if (conf.IsPriceOfLoyaltySupported())
        {
            fi.Version = GameVersion.PRICE_OF_LOYALTY;
        }

        conf.SetCurrentMapInfo(fi);

        Defaults();

        // world.cpp:391-392: resizing the tile vector initializes tiles with the default values.
        Tiles.Clear();
        for (int i = 0; i < Width * Height; ++i)
        {
            Tiles.Add(new Tile());
        }
    }

    /// <summary><c>World::setUniformTerrain</c> (world.cpp:350-357).</summary>
    public void SetUniformTerrain(int groundType)
    {
        ushort terrainImageIndex = Ground.GetTerrainStartImageIndex(groundType);

        foreach (Tile tile in Tiles)
        {
            tile.SetTerrain(terrainImageIndex, 0);
        }
    }

    /// <summary><c>World::generateBattleOnlyMap</c> (world.cpp:339-348): a 2x2 map with a uniform terrain.</summary>
    public void GenerateBattleOnlyMap(int groundType)
    {
        GenerateUninitializedMap(2);

        for (int i = 0; i < Tiles.Count; ++i)
        {
            Tiles[i].Index = i;
        }

        SetUniformTerrain(groundType);
    }

    /// <summary>
    /// <c>World::PostLoad( setTilePassabilities, updateUidCounterToMaximum )</c>
    /// (world.cpp:1270-1337): caches the teleport / whirlpool / Eye of Magi tiles, runs the
    /// static analysis and fixes the object UID counter against the maximum tile UID.
    /// </summary>
    public void PostLoad(bool setTilePassabilities, bool updateUidCounterToMaximum)
    {
        if (setTilePassabilities)
        {
            UpdatePassabilities();
        }

        // world.cpp:1277-1285: the stone liths of a given sprite index become the teleports.
        // getObjectPartByActionType / getObjectTypeByIcn are part of the object catalog
        // (M4.1b2, fheroes2sharp-3443e9.5.1.5); the cache is filled there.
        AllTeleports.Clear();

        // world.cpp:1288-1297: the whirlpool parts per sprite index; the lookup of the whirlpool
        // parts also needs the object catalog (M4.1b2).
        AllWhirlpools.Clear();

        // world.cpp:1300-1303: the positions of the Eye of Magi objects.
        AllEyeOfMagi.Clear();
        foreach (int index in MapIndex.GetObjectPositions(Mp2ObjectType.EyeOfMagi))
        {
            AllEyeOfMagi.Add(index);
        }

        ResetPathfinder();
        ComputeStaticAnalysis();

        // world.cpp:1308-1337: the maximum UID of the tiles' object parts.
        uint maxUid = 0;

        foreach (Tile tile in Tiles)
        {
            maxUid = Math.Max(tile.MainObjectPart.Uid, maxUid);

            foreach (ObjectPart part in tile.GroundObjectParts)
            {
                maxUid = Math.Max(part.Uid, maxUid);
            }

            foreach (ObjectPart part in tile.TopObjectParts)
            {
                maxUid = Math.Max(part.Uid, maxUid);
            }
        }

        if (updateUidCounterToMaximum)
        {
            // world.cpp:1327-1330: set the UID counter to the found maximum.
            WorldObjectUid.SetLast(maxUid);
        }
        else if (WorldObjectUid.GetLast() < maxUid)
        {
            // world.cpp:1331-1336: some (even official) maps have an incorrect UID counter.
            WorldObjectUid.SetLast(maxUid);
        }
    }
}
