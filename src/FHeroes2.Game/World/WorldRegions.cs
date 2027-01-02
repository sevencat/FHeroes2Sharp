using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>REGION_NODE_*</c> values and <c>MapRegionNode</c> (fheroes2 <c>src/fheroes2/world/world_regions.h:29-57</c>).
/// </summary>
public static class RegionNode
{
    public const uint BLOCKED = 0;
    public const uint OPEN = 1;
    public const uint BORDER = 2;
    public const uint FOUND = 3;
}

/// <summary><c>MapRegionNode</c> (world_regions.h:37-57).</summary>
public struct MapRegionNode
{
    public int Index;
    public uint Type;
    public ushort MapObject;
    public ushort Passable;
    public bool IsWater;

    public MapRegionNode(int index)
    {
        Index = index;
        Type = RegionNode.OPEN;
        MapObject = 0;
        Passable = 0;
        IsWater = false;
    }
}

/// <summary><c>MapRegion</c> (world_regions.h:59-79, world_regions.cpp:149-161).</summary>
public sealed class MapRegion
{
    public uint Id = RegionNode.FOUND;
    public bool IsWater;
    public SortedSet<uint> Neighbours = [];
    public List<MapRegionNode> Nodes = [];
    public int LastProcessedNode;

    public MapRegion()
    {
    }

    /// <summary><c>MapRegion::MapRegion( int regionIndex, int mapIndex, bool water, size_t expectedSize )</c> (world_regions.cpp:149-156).</summary>
    public MapRegion(int regionIndex, int mapIndex, bool water, int expectedSize)
    {
        Id = (uint)regionIndex;
        IsWater = water;
        Nodes.Capacity = expectedSize;
        MapRegionNode node = new(mapIndex);
        node.Type = (uint)regionIndex;
        Nodes.Add(node);
    }

    /// <summary><c>MapRegion::getNeighboursCount()</c> (world_regions.cpp:158-161).</summary>
    public int GetNeighboursCount() => Neighbours.Count;
}

/// <summary>
/// <c>world_regions.cpp</c> (fheroes2 <c>src/fheroes2/world/world_regions.cpp:28-398</c>):
/// the AI region analysis <c>World::ComputeStaticAnalysis</c> plus the teleport / whirlpool
/// endpoint helpers used while merging the regions (<c>World::GetTeleportEndPoints</c> /
/// <c>World::GetWhirlpoolEndPoints</c>, world.cpp:705-793).
/// </summary>
public sealed partial class World
{
    // world_regions.h:29-35: the regions are stored in the World.
    private readonly List<MapRegion> _regions = [];

    /// <summary><c>World::getRegionCount</c> (world_regions.cpp:163-166).</summary>
    public int GetRegionCount() => _regions.Count;

    /// <summary><c>World::getRegion</c> (world_regions.cpp:168-176): an out of range id returns an empty region.</summary>
    public MapRegion GetRegion(int id) => id >= 0 && id < _regions.Count ? _regions[id] : new MapRegion();

    // --- world_regions.cpp:28-147 anonymous namespace -----------------------------------------

    // Values in Direction namespace can't be used as an index; the local enum is converted to a
    // bitmask (world_regions.cpp:40-47).
    private const int R_TOP_LEFT = 0;
    private const int R_TOP = 1;
    private const int R_TOP_RIGHT = 2;
    private const int R_RIGHT = 3;
    private const int R_BOTTOM_RIGHT = 4;
    private const int R_BOTTOM = 5;
    private const int R_BOTTOM_LEFT = 6;
    private const int R_LEFT = 7;

    /// <summary><c>GetDirectionBitmask</c> (world_regions.cpp:49-52).</summary>
    private static ushort GetDirectionBitmask(byte direction, bool reflect = false) =>
        (ushort)(1 << (reflect ? (direction + 4) % 8 : direction));

    /// <summary><c>GetDirectionOffsets</c> (world_regions.cpp:54-66).</summary>
    private static int[] GetDirectionOffsets(int width)
    {
        int[] offsets = new int[8];
        offsets[R_TOP_LEFT] = -width - 1;
        offsets[R_TOP] = -width;
        offsets[R_TOP_RIGHT] = -width + 1;
        offsets[R_RIGHT] = 1;
        offsets[R_BOTTOM_RIGHT] = width + 1;
        offsets[R_BOTTOM] = width;
        offsets[R_BOTTOM_LEFT] = width - 1;
        offsets[R_LEFT] = -1;
        return offsets;
    }

    /// <summary><c>ConvertExtendedIndex</c> (world_regions.cpp:68-72).</summary>
    private static int ConvertExtendedIndex(int index, uint width)
    {
        int originalWidth = (int)(width - 2);
        return ((index / originalWidth) + 1) * (int)width + (index % originalWidth) + 1;
    }

    /// <summary><c>AppendIfFarEnough</c> (world_regions.cpp:74-84).</summary>
    private static bool AppendIfFarEnough(List<int> dataSet, int value, uint distance)
    {
        foreach (int current in dataSet)
        {
            if (GetStraightLineDistance(current, value) < distance)
            {
                return false;
            }
        }

        dataSet.Add(value);
        return true;
    }

    /// <summary><c>Maps::GetStraightLineDistance</c> (maps.cpp:704-715).</summary>
    private static uint GetStraightLineDistance(int pos1, int pos2)
    {
        Point point1 = MapIndex.GetPoint(pos1);
        Point point2 = MapIndex.GetPoint(pos2);

        int diffX = Math.Abs(point1.X - point2.X);
        int diffY = Math.Abs(point1.Y - point2.Y);

        return (uint)Math.Sqrt((diffX * diffX) + (diffY * diffY));
    }

    /// <summary><c>CheckAdjacentTiles</c> (world_regions.cpp:86-105).</summary>
    private static void CheckAdjacentTiles(List<MapRegionNode> rawData, MapRegion region, uint rawDataWidth, int[] offsets)
    {
        int nodeIndex = region.Nodes[region.LastProcessedNode].Index;

        for (byte direction = 0; direction < 8; ++direction)
        {
            int newIndex = ConvertExtendedIndex(nodeIndex, rawDataWidth) + offsets[direction];
            MapRegionNode newTile = rawData[newIndex];
            if ((newTile.Passable & GetDirectionBitmask(direction, true)) != 0 && newTile.IsWater == region.IsWater)
            {
                if (newTile.Type == RegionNode.OPEN)
                {
                    newTile.Type = region.Id;
                    rawData[newIndex] = newTile;
                    region.Nodes.Add(newTile);
                }
                else if (newTile.Type > RegionNode.FOUND && newTile.Type != region.Id)
                {
                    region.Neighbours.Add(newTile.Type);
                }
            }
        }
    }

    /// <summary><c>RegionExpansion</c> (world_regions.cpp:107-117).</summary>
    private static void RegionExpansion(List<MapRegionNode> rawData, uint rawDataWidth, MapRegion region, int[] offsets)
    {
        // Process only "open" nodes that exist at the start of the loop and ignore what's added.
        int nodesEnd = region.Nodes.Count;

        while (region.LastProcessedNode < nodesEnd)
        {
            CheckAdjacentTiles(rawData, region, rawDataWidth, offsets);
            ++region.LastProcessedNode;
        }
    }

    /// <summary><c>FindMissingRegions</c> (world_regions.cpp:119-147).</summary>
    private static void FindMissingRegions(List<MapRegionNode> rawData, Size mapSize, List<MapRegion> regions)
    {
        uint extendedWidth = (uint)(mapSize.Width + 2);

        int currentTile = (int)extendedWidth + 1;
        int mapEnd = (int)(extendedWidth * (mapSize.Height + 1));
        int[] offsets = GetDirectionOffsets((int)extendedWidth);

        for (; currentTile < mapEnd; ++currentTile)
        {
            if (rawData[currentTile].Type == RegionNode.OPEN)
            {
                regions.Add(new MapRegion(regions.Count, rawData[currentTile].Index, rawData[currentTile].IsWater, (int)extendedWidth));

                MapRegion region = regions[^1];
                do
                {
                    CheckAdjacentTiles(rawData, region, extendedWidth, offsets);
                    ++region.LastProcessedNode;
                } while (region.LastProcessedNode != region.Nodes.Count);
            }
        }
    }

    /// <summary>
    /// <c>World::ComputeStaticAnalysis</c> (world_regions.cpp:178-398): splits the map into AI
    /// regions grown from castle / empty-line centers and connects the regions through the
    /// teleports and whirlpools.
    /// </summary>
    public void ComputeStaticAnalysis()
    {
        // Parameters that control region generation: size and spacing between initial points.
        const uint castleRegionSize = 17;
        const uint extraRegionSize = 18;
        const uint emptyLineFrequency = 7;

        int width = Width;
        int height = Height;

        try
        {
            // Reset the region information for all tiles.
            foreach (Tile tile in Tiles)
            {
                tile.Region = (uint)Tile.RegionNodeBlocked;
            }

            // Step 1. Split map into terrain, water and ground points.
            List<(int Index, int Payload)>[] obstacles = [new List<(int, int)>(), new List<(int, int)>(), new List<(int, int)>(), new List<(int, int)>()];

            obstacles[0].Capacity = width;
            obstacles[2].Capacity = width;
            for (int x = 0; x < width; ++x)
            {
                obstacles[0].Add((x, 0)); // water, columns
                obstacles[2].Add((x, 0)); // ground, columns
            }

            obstacles[1].Capacity = height;
            obstacles[3].Capacity = height;
            for (int y = 0; y < height; ++y)
            {
                obstacles[1].Add((y, 0)); // water, rows
                obstacles[3].Add((y, 0)); // ground, rows
            }

            void AddObstacle(int i, int line)
            {
                (int Index, int Payload) item = obstacles[i][line];
                obstacles[i][line] = (item.Index, item.Payload + 1);
            }

            int obstacleCount = 0;
            int waterCount = 0;
            uint terrainPenalty = 0;

            // Find the terrain.
            for (int y = 0; y < height; ++y)
            {
                int rowIndex = y * width;
                for (int x = 0; x < width; ++x)
                {
                    int index = rowIndex + x;
                    Tile tile = Tiles[index];

                    // If tile is blocked (mountain, trees, etc) then it's applied to both.
                    if (tile.Passable == 0)
                    {
                        ++obstacleCount;
                        AddObstacle(0, x);
                        AddObstacle(1, y);
                        AddObstacle(2, x);
                        AddObstacle(3, y);
                    }
                    else if (tile.IsWater())
                    {
                        ++waterCount;
                        // if it's water then ground tiles consider it an obstacle
                        AddObstacle(2, x);
                        AddObstacle(3, y);
                    }
                    else
                    {
                        terrainPenalty += Ground.GetPenalty(tile, 0);
                        // else then ground is an obstacle for water navigation
                        AddObstacle(0, x);
                        AddObstacle(1, y);
                    }
                }
            }

            int passableTileCount = (width * height) - obstacleCount;
            System.Diagnostics.Debug.Assert(passableTileCount > 0);

            WaterPercentage = (byte)(waterCount * 100 / passableTileCount);

            int landTiles = passableTileCount - waterCount;
            System.Diagnostics.Debug.Assert(landTiles > 0);

            LandRoughness = (double)terrainPenalty / (landTiles * Ground.DefaultGroundPenalty);

            // sort the map rows and columns based on amount of obstacles
            for (int i = 0; i < 4; ++i)
            {
                // std::sort is not stable; std::stable_sort keeps the index order for equal payloads.
                List<(int Index, int Payload)> sorted = [.. obstacles[i].OrderBy(v => v.Payload)];
                obstacles[i] = sorted;
            }

            // Step 2. Find lines (rows and columns) with most amount of usable space, use it for region centers later.
            List<int>[] emptyLines = [new List<int>(), new List<int>(), new List<int>(), new List<int>()];
            int maxDimension = Math.Max(width, height);
            for (int i = 0; i < 4; ++i)
            {
                emptyLines[i].Capacity = maxDimension / (int)emptyLineFrequency;
                foreach ((int lineIndex, int _) in obstacles[i])
                {
                    AppendIfFarEnough(emptyLines[i], lineIndex, emptyLineFrequency);
                }
            }

            // Step 3. Check all castles on the map and create region centers based on them.
            List<int> regionCenters = [];
            List<(int Index, int Color)> castleCenters = [];
            foreach (Castle castle in Castles.All)
            {
                castleCenters.Add((castle.GetIndex(), (int)castle.GetColor()));
            }

            // Sort castles by color primarily (NONE is last); if same color then compare map index.
            castleCenters.Sort((left, right) =>
            {
                if (left.Color == right.Color)
                {
                    return left.Index.CompareTo(right.Index);
                }

                return right.Color.CompareTo(left.Color);
            });

            int totalMapTiles = Tiles.Count;
            foreach ((int castleTile, int _) in castleCenters)
            {
                int castleIndex = castleTile + width;
                AppendIfFarEnough(regionCenters, castleIndex >= 0 && castleIndex > totalMapTiles ? castleTile : castleIndex, castleRegionSize);
            }

            // Step 4. Add missing region centers based on distance (for water or if there's big chunks of space without castles).
            int[] directionOffsets = GetDirectionOffsets(width);
            for (int waterOrGround = 0; waterOrGround < 4; waterOrGround += 2)
            {
                foreach (int rowID in emptyLines[waterOrGround])
                {
                    int rowIndex = rowID * width;
                    foreach (int colID in emptyLines[waterOrGround + 1])
                    {
                        int centerIndex = -1;

                        int tileIndex = rowIndex + colID;
                        Tile tile = Tiles[tileIndex];
                        if (tile.Passable != 0 && tile.IsWater())
                        {
                            centerIndex = tileIndex;
                        }
                        else
                        {
                            for (byte direction = 0; direction < 8; ++direction)
                            {
                                int newIndex = tileIndex + directionOffsets[direction];
                                if (newIndex >= 0 && newIndex < totalMapTiles)
                                {
                                    Tile newTile = Tiles[newIndex];
                                    if (newTile.Passable != 0 && tile.IsWater() == (waterOrGround != 0))
                                    {
                                        centerIndex = newIndex;
                                        break;
                                    }
                                }
                            }
                        }

                        if (centerIndex >= 0)
                        {
                            AppendIfFarEnough(regionCenters, centerIndex, extraRegionSize);
                        }
                    }
                }
            }

            // Step 5. Initialize extended (by 2 tiles) map data used for region growing based on actual Maps::Tiles.
            int extendedWidth = width + 2;
            List<MapRegionNode> data = new(extendedWidth * (height + 2));
            for (int i = 0; i < extendedWidth * (height + 2); ++i)
            {
                data.Add(default);
            }

            for (int y = 0; y < height; ++y)
            {
                int rowIndex = y * width;
                for (int x = 0; x < width; ++x)
                {
                    int index = rowIndex + x;
                    Tile tile = Tiles[index];
                    MapRegionNode node = data[ConvertExtendedIndex(index, (uint)extendedWidth)];

                    node.Index = index;
                    node.Passable = tile.Passable;
                    node.IsWater = tile.IsWater();

                    Mp2ObjectType objectType = tile.GetMainObjectType();
                    node.MapObject = (ushort)(Mp2.IsInGameActionObject(objectType, node.IsWater) ? (int)objectType : 0);
                    if (node.Passable != 0)
                    {
                        node.Type = RegionNode.OPEN;
                    }

                    data[ConvertExtendedIndex(index, (uint)extendedWidth)] = node;
                }
            }

            // Step 6. Initialize regions.
            int averageRegionSize = regionCenters.Count > 0 ? (int)((long)width * height * 2 / regionCenters.Count) : 0;
            _regions.Clear();
            for (int baseIDX = 0; baseIDX < RegionNode.FOUND; ++baseIDX)
            {
                _regions.Add(new MapRegion(baseIDX, 0, false, 0));
            }

            foreach (int tileIndex in regionCenters)
            {
                int regionID = _regions.Count;
                _regions.Add(new MapRegion(regionID, tileIndex, Tiles[tileIndex].IsWater(), averageRegionSize));

                int extendedIndex = ConvertExtendedIndex(tileIndex, (uint)extendedWidth);
                MapRegionNode node = data[extendedIndex];
                node.Type = (uint)regionID;
                data[extendedIndex] = node;
            }

            // Step 7. Grow all regions one step at the time so they would compete for space.
            int[] offsets = GetDirectionOffsets(extendedWidth);
            bool stillRoomToExpand = true;
            while (stillRoomToExpand)
            {
                stillRoomToExpand = false;
                for (int regionID = (int)RegionNode.FOUND; regionID < _regions.Count; ++regionID)
                {
                    MapRegion region = _regions[regionID];
                    RegionExpansion(data, (uint)extendedWidth, region, offsets);
                    if (region.LastProcessedNode != region.Nodes.Count)
                    {
                        stillRoomToExpand = true;
                    }
                }
            }

            // Step 8. Fill missing data (if there's a small island/lake or unreachable terrain).
            FindMissingRegions(data, new Size { Width = width, Height = height }, _regions);

            // Step 9. Assign regions to the map tiles and finalize the data.
            foreach (MapRegion reg in _regions)
            {
                if (reg.Id < RegionNode.FOUND)
                {
                    continue;
                }

                foreach (MapRegionNode node in reg.Nodes)
                {
                    Tiles[node.Index].Region = node.Type;

                    // connect regions through teleports
                    if (node.MapObject == (ushort)Mp2ObjectType.StoneLiths)
                    {
                        foreach (int exitIndex in GetTeleportEndPoints(node.Index))
                        {
                            reg.Neighbours.Add(Tiles[exitIndex].Region);
                        }
                    }
                    else if (node.MapObject == (ushort)Mp2ObjectType.Whirlpool)
                    {
                        foreach (int exitIndex in GetWhirlpoolEndPoints(node.Index))
                        {
                            reg.Neighbours.Add(Tiles[exitIndex].Region);
                        }
                    }
                }

                // Fix missing references
                foreach (uint adjacent in reg.Neighbours)
                {
                    // Adjacent region ids come from tile regions; a tile outside every region
                    // keeps REGION_NODE_BLOCKED and cannot be a neighbour (asserted in debug).
                    // A teleport exit whose region has not been assigned yet yields REGION_NODE_BLOCKED
                    // (the reference indexes _regions with it, which is undefined behaviour; the
                    // neighbour reference is simply skipped here).
                    if (adjacent >= RegionNode.FOUND && adjacent < (uint)_regions.Count)
                    {
                        _regions[(int)adjacent].Neighbours.Add(reg.Id);
                    }
                }
            }
        }
        finally
        {
            // The original method is called once; keep the state consistent even on a debug assert.
        }
    }

    /// <summary><c>World::GetTeleportEndPoints</c> (world.cpp:705-735).</summary>
    public List<int> GetTeleportEndPoints(int index)
    {
        List<int> result = [];

        Tile entranceTile = GetTile(index);
        if (entranceTile.GetMainObjectType(false) != Mp2ObjectType.StoneLiths)
        {
            return result;
        }

        ObjectPart? entrancePart = MapsTilesHelper.GetObjectPartByActionType(entranceTile, Mp2ObjectType.StoneLiths);
        if (entrancePart is null)
        {
            System.Diagnostics.Debug.Assert(false);
            return result;
        }

        // The type of destination stone liths must match the type of the source stone liths.
        if (!AllTeleports.TryGetValue((byte)entrancePart.Value.IcnIndex, out List<int>? endpoints))
        {
            return result;
        }

        foreach (int teleportIndex in endpoints)
        {
            Tile teleportTile = GetTile(teleportIndex);

            if (teleportIndex == index || teleportTile.GetMainObjectType() != Mp2ObjectType.StoneLiths || teleportTile.IsWater() != entranceTile.IsWater())
            {
                continue;
            }

            result.Add(teleportIndex);
        }

        return result;
    }

    /// <summary><c>World::GetWhirlpoolEndPoints</c> (world.cpp:749-797).</summary>
    public List<int> GetWhirlpoolEndPoints(int index)
    {
        List<int> result = [];

        Tile entranceTile = GetTile(index);
        if (entranceTile.GetMainObjectType(false) != Mp2ObjectType.Whirlpool)
        {
            return result;
        }

        ObjectPart? entrancePart = MapsTilesHelper.GetObjectPartByActionType(entranceTile, Mp2ObjectType.Whirlpool);
        if (entrancePart is null)
        {
            System.Diagnostics.Debug.Assert(false);
            return result;
        }

        if (!AllWhirlpools.TryGetValue((byte)entrancePart.Value.IcnIndex, out List<int>? endpoints))
        {
            return result;
        }

        foreach (int whirlpoolIndex in endpoints)
        {
            Tile whirlpoolTile = GetTile(whirlpoolIndex);
            if (whirlpoolTile.GetMainObjectType() != Mp2ObjectType.Whirlpool)
            {
                continue;
            }

            ObjectPart? destinationPart = MapsTilesHelper.GetObjectPartByActionType(whirlpoolTile, Mp2ObjectType.Whirlpool);
            if (destinationPart is null)
            {
                System.Diagnostics.Debug.Assert(false);
                continue;
            }

            if (destinationPart.Value.Uid == entrancePart.Value.Uid)
            {
                continue;
            }

            result.Add(whirlpoolIndex);
        }

        return result;
    }
}
