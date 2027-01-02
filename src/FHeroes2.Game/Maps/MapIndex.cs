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

    /// <summary><c>Maps::GetObjectPositions( objectType )</c> (maps.cpp:613-616): the tiles whose
    /// main object type is <paramref name="objectType"/> (heroes ignored).</summary>
    public static List<int> GetObjectPositions(Mp2ObjectType objectType)
    {
        // maps.cpp:65-74 MapsIndexesObject( objectType, ignoreHeroes = true ).
        List<int> result = [];
        int size = World.Get().Size;
        for (int idx = 0; idx < size; ++idx)
        {
            if (World.Get().GetTile(idx).GetMainObjectType(true) == objectType)
            {
                result.Add(idx);
            }
        }

        return result;
    }
}
