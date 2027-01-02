using FHeroes2.Core.Geometry;

namespace FHeroes2.Game.Maps;

/// <summary>
/// The <c>Maps::</c> namespace index helpers (fheroes2 <c>src/fheroes2/maps/maps.h:48-79</c>,
/// <c>maps.cpp:246-451</c>): tile index / point conversions, the direction helpers and the
/// neighbour indexes. The tile-index helpers of <c>maps.cpp</c> read the dimensions of the
/// global <see cref="World"/> (<c>world.w()</c> / <c>world.h()</c>). <c>Maps::MapSize</c>
/// (maps.h:48-55) is the <see cref="MapSize"/> enum of FileInfo.cs.
/// </summary>
/// <remarks>
/// The C# type cannot be called <c>Maps</c> because the <c>FHeroes2.Game.Maps</c> namespace
/// already uses that name; the members keep the reference names.
/// </remarks>
public static class MapIndex
{
    /// <summary><c>Maps::GetDirection</c> (maps.cpp:246-280): the direction from one tile index to another.</summary>
    public static int GetDirection(int from, int to)
    {
        if (from == to)
        {
            return Direction.CENTER;
        }

        int diff = to - from;
        int width = World.Get().Width;

        if (diff == -width - 1)
        {
            return Direction.TOP_LEFT;
        }

        if (diff == -width)
        {
            return Direction.TOP;
        }

        if (diff == -width + 1)
        {
            return Direction.TOP_RIGHT;
        }

        if (diff == -1)
        {
            return Direction.LEFT;
        }

        if (diff == 1)
        {
            return Direction.RIGHT;
        }

        if (diff == width - 1)
        {
            return Direction.BOTTOM_LEFT;
        }

        if (diff == width)
        {
            return Direction.BOTTOM;
        }

        if (diff == width + 1)
        {
            return Direction.BOTTOM_RIGHT;
        }

        return Direction.UNKNOWN;
    }

    /// <summary><c>Maps::GetDirectionIndex</c> (maps.cpp:282-306).</summary>
    public static int GetDirectionIndex(int from, int direction)
    {
        int width = World.Get().Width;
        return direction switch
        {
            Direction.TOP => from - width,
            Direction.TOP_RIGHT => from - width + 1,
            Direction.RIGHT => from + 1,
            Direction.BOTTOM_RIGHT => from + width + 1,
            Direction.BOTTOM => from + width,
            Direction.BOTTOM_LEFT => from + width - 1,
            Direction.LEFT => from - 1,
            Direction.TOP_LEFT => from - width - 1,
            _ => -1,
        };
    }

    /// <summary><c>Maps::getDirectionPoint</c> (maps.cpp:308-337).</summary>
    public static Point GetDirectionPoint(Point from, int direction) => direction switch
    {
        Direction.TOP => new Point(from.X, from.Y - 1),
        Direction.TOP_RIGHT => new Point(from.X + 1, from.Y - 1),
        Direction.RIGHT => new Point(from.X + 1, from.Y),
        Direction.BOTTOM_RIGHT => new Point(from.X + 1, from.Y + 1),
        Direction.BOTTOM => new Point(from.X, from.Y + 1),
        Direction.BOTTOM_LEFT => new Point(from.X - 1, from.Y + 1),
        Direction.LEFT => new Point(from.X - 1, from.Y),
        Direction.TOP_LEFT => new Point(from.X - 1, from.Y - 1),
        Direction.CENTER => from,
        _ => new Point(-1, 0),
    };

    /// <summary><c>Maps::isValidDirection</c> (maps.cpp:339-370).</summary>
    public static bool IsValidDirection(int from, int vector)
    {
        World world = World.Get();
        int width = world.Width;

        return vector switch
        {
            Direction.TOP => from >= width,
            Direction.RIGHT => (from % width) < (width - 1),
            Direction.BOTTOM => from < width * (world.Height - 1),
            Direction.LEFT => (from % width) != 0,
            Direction.TOP_RIGHT => from >= width && (from % width) < (width - 1),
            Direction.BOTTOM_RIGHT => from < width * (world.Height - 1) && (from % width) < (width - 1),
            Direction.BOTTOM_LEFT => from < width * (world.Height - 1) && (from % width) != 0,
            Direction.TOP_LEFT => from >= width && (from % width) != 0,
            _ => false,
        };
    }

    /// <summary><c>Maps::GetPoint</c> (maps.cpp:372-375).</summary>
    public static Point GetPoint(int index) => new(index % World.Get().Width, index / World.Get().Width);

    /// <summary><c>Maps::isValidAbsIndex</c> (maps.cpp:377-380).</summary>
    public static bool IsValidAbsIndex(int index) => 0 <= index && index < World.Get().Width * World.Get().Height;

    /// <summary><c>Maps::isValidAbsPoint</c> (maps.cpp:382-385).</summary>
    public static bool IsValidAbsPoint(int x, int y) => 0 <= x && World.Get().Width > x && 0 <= y && World.Get().Height > y;

    /// <summary><c>Maps::GetIndexFromAbsPoint( const fheroes2::Point &amp; )</c> (maps.cpp:387-394).</summary>
    public static int GetIndexFromAbsPoint(Point mp)
    {
        if (mp.X < 0 || mp.Y < 0)
        {
            return -1;
        }

        return mp.Y * World.Get().Width + mp.X;
    }

    /// <summary><c>Maps::GetIndexFromAbsPoint( x, y )</c> (maps.cpp:396-403).</summary>
    public static int GetIndexFromAbsPoint(int x, int y)
    {
        if (x < 0 || y < 0)
        {
            return -1;
        }

        return y * World.Get().Width + x;
    }

    /// <summary><c>Maps::getAroundIndexes( tileIndex, maxDistanceFromTile )</c> (maps.cpp:405-408).</summary>
    public static List<int> GetAroundIndexes(int tileIndex, int maxDistanceFromTile = 1) =>
        GetAroundIndexes(tileIndex, World.Get().Width, World.Get().Height, maxDistanceFromTile);

    /// <summary><c>Maps::getAroundIndexes( tileIndex, width, height, maxDistanceFromTile )</c> (maps.cpp:410-451).</summary>
    public static List<int> GetAroundIndexes(int tileIndex, int width, int height, int maxDistanceFromTile)
    {
        if (width <= 0 || height <= 0 || tileIndex < 0 || tileIndex > width * height || maxDistanceFromTile < 1)
        {
            return [];
        }

        List<int> results = new();
        int areaSideSize = maxDistanceFromTile * 2 + 1;
        results.Capacity = areaSideSize * areaSideSize - 1;

        int centerX = tileIndex % width;
        int centerY = tileIndex / width;

        int minTileX = Math.Max(centerX - maxDistanceFromTile, 0);
        int minTileY = Math.Max(centerY - maxDistanceFromTile, 0);
        int maxTileX = Math.Min(centerX + maxDistanceFromTile + 1, width);
        int maxTileY = Math.Min(centerY + maxDistanceFromTile + 1, height);

        for (int tileY = minTileY; tileY < maxTileY; ++tileY)
        {
            int indexOffsetY = tileY * width;
            bool isCenterY = tileY == centerY;

            for (int tileX = minTileX; tileX < maxTileX; ++tileX)
            {
                if (isCenterY && tileX == centerX)
                {
                    continue;
                }

                results.Add(indexOffsetY + tileX);
            }
        }

        return results;
    }

    /// <summary><c>Maps::doesObjectExistOnMap</c> (maps.cpp:601-611).</summary>
    public static bool DoesObjectExistOnMap(Mp2ObjectType objectType)
    {
        int size = World.Get().Size;
        for (int idx = 0; idx < size; ++idx)
        {
            if (World.Get().GetTile(idx).GetMainObjectType(false) == objectType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>MapsIndexesObject( objectType, ignoreHeroes )</c> (maps.cpp:65-74, anonymous namespace).</summary>
    private static List<int> MapsIndexesObject(Mp2ObjectType objectType, bool ignoreHeroes)
    {
        List<int> result = [];
        int size = World.Get().Size;

        for (int idx = 0; idx < size; ++idx)
        {
            // maps.cpp:69: world.getTile( idx ).getMainObjectType( !ignoreHeroes ) == objectType
            if (World.Get().GetTile(idx).GetMainObjectType(!ignoreHeroes) == objectType)
            {
                result.Add(idx);
            }
        }

        return result;
    }

    /// <summary><c>Maps::GetObjectPositions( objectType )</c> (maps.cpp:613-616): the tiles whose
    /// main object type is <paramref name="objectType"/> (heroes ignored).</summary>
    public static List<int> GetObjectPositions(Mp2ObjectType objectType) => MapsIndexesObject(objectType, true);

    /// <summary>
    /// <c>Maps::GetObjectPositions( center, objectType, ignoreHeroes )</c> (maps.cpp:632-638):
    /// the tiles with the given main object type sorted by the distance to
    /// <paramref name="center"/> (<c>ComparisonDistance</c>, maps.cpp:184-206).
    /// </summary>
    public static List<int> GetObjectPositions(int center, Mp2ObjectType objectType, bool ignoreHeroes)
    {
        List<int> results = MapsIndexesObject(objectType, ignoreHeroes);
        Point centerPoint = GetPoint(center);
        results.Sort((left, right) => CompareDistance(centerPoint, left, right));
        return results;
    }

    /// <summary><c>ComparisonDistance::operator()</c> (maps.cpp:192-203): squared distance comparison.</summary>
    private static int CompareDistance(Point centerPoint, int index1, int index2)
    {
        Point point1 = GetPoint(index1);
        Point point2 = GetPoint(index2);

        int diffX1 = Math.Abs(centerPoint.X - point1.X);
        int diffY1 = Math.Abs(centerPoint.Y - point1.Y);
        int diffX2 = Math.Abs(centerPoint.X - point2.X);
        int diffY2 = Math.Abs(centerPoint.Y - point2.Y);

        int distance1 = (diffX1 * diffX1) + (diffY1 * diffY1);
        int distance2 = (diffX2 * diffX2) + (diffY2 * diffY2);

        return distance1.CompareTo(distance2);
    }

    /// <summary><c>Maps::GetApproximateDistance</c> (maps.cpp:691-702): Chebyshev distance plus half of the smaller difference.</summary>
    public static uint GetApproximateDistance(int pos1, int pos2)
    {
        Point point1 = GetPoint(pos1);
        Point point2 = GetPoint(pos2);

        uint diffX = (uint)Math.Abs(point1.X - point2.X);
        uint diffY = (uint)Math.Abs(point1.Y - point2.Y);

        return Math.Max(diffX, diffY) + (Math.Min(diffX, diffY) / 2);
    }

    /// <summary>
    /// <c>Maps::GetStraightLineDistance( pos1, pos2 )</c> (maps.cpp:704-716): Euclidean distance
    /// between two tile points truncated to <c>uint32_t</c>.
    /// </summary>
    public static uint GetStraightLineDistance(int pos1, int pos2)
    {
        Point point1 = GetPoint(pos1);
        Point point2 = GetPoint(pos2);

        uint diffX = (uint)Math.Abs(point1.X - point2.X);
        uint diffY = (uint)Math.Abs(point1.Y - point2.Y);

        // maps.h:48-55: Maps::XLARGE = 144.
        System.Diagnostics.Debug.Assert(diffX < 144 && diffY < 144);

        return (uint)Math.Sqrt((double)diffX * diffX + ((double)diffY * diffY));
    }

    /// <summary><c>Maps::ScanAroundObject</c> (maps.cpp:568-574): the neighbours of <paramref name="center"/> with the given object type.</summary>
    public static List<int> ScanAroundObject(int center, Mp2ObjectType objectType, bool ignoreHeroes = true)
    {
        // maps.cpp:54-63 MapsIndexesFilteredObject( getAroundIndexes( center ), objectType, ignoreHeroes ).
        List<int> results = GetAroundIndexes(center);
        List<int> filtered = [];
        foreach (int idx in results)
        {
            if (World.Get().GetTile(idx).GetMainObjectType(!ignoreHeroes) == objectType)
            {
                filtered.Add(idx);
            }
        }

        return filtered;
    }

    /// <summary><c>Maps::isValidForDimensionDoor</c> (maps.cpp:582-587).</summary>
    public static bool IsValidForDimensionDoor(int targetIndex, bool isWater)
    {
        Tile tile = World.Get().GetTile(targetIndex);
        return (tile.Passable & Direction.CENTER) != 0 && isWater == tile.IsWater()
            && !Mp2.IsInGameActionObject(tile.GetMainObjectType(true));
    }

    /// <summary><c>getSquaredScoutingRadiusLimit</c> (maps.cpp:77-99, anonymous namespace).</summary>
    private static int GetSquaredScoutingRadiusLimit(int scoutingDistance)
    {
        // To match the original game's behavior the distances 7 and 8 use hardcoded values.
        if (scoutingDistance == 7)
        {
            return 66;
        }

        if (scoutingDistance == 8)
        {
            return 90;
        }

        int distanceLimit = scoutingDistance + 1;
        int squaredDistanceLimit = distanceLimit * distanceLimit;

        // maps.cpp:93-96: to match the original game's behavior the squared radius limit is
        // reduced for small distances.
        if (scoutingDistance < 6)
        {
            return squaredDistanceLimit - scoutingDistance;
        }

        return squaredDistanceLimit;
    }

    /// <summary><c>Maps::getFogTileCountToBeRevealed</c> (maps.cpp:531-565).</summary>
    public static int GetFogTileCountToBeRevealed(int tileIndex, int scoutingDistance, PlayerColor playerColor)
    {
        if (scoutingDistance <= 0 || !IsValidAbsIndex(tileIndex))
        {
            return 0;
        }

        Point center = GetPoint(tileIndex);
        int squaredScoutingRadiusLimit = GetSquaredScoutingRadiusLimit(scoutingDistance);
        World world = World.Get();

        int minY = Math.Max(center.Y - scoutingDistance, 0);
        int maxY = Math.Min(center.Y + scoutingDistance, world.Height - 1);
        System.Diagnostics.Debug.Assert(minY < maxY);

        int worldWidth = world.Width;
        int minX = Math.Max(center.X - scoutingDistance, 0);
        int maxX = Math.Min(center.X + scoutingDistance, worldWidth - 1);
        System.Diagnostics.Debug.Assert(minX < maxX);

        int tileCount = 0;
        for (int y = minY; y <= maxY; ++y)
        {
            int dy = y - center.Y;
            int dySquared = dy * dy;
            int offset = y * worldWidth;

            for (int x = minX; x <= maxX; ++x)
            {
                int dx = x - center.X;
                if ((dx * dx) + dySquared < squaredScoutingRadiusLimit)
                {
                    if (world.GetTile(x + offset).IsFog(playerColor))
                    {
                        ++tileCount;
                    }
                }
            }
        }

        return tileCount;
    }
}
