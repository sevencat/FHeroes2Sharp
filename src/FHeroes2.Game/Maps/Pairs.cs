namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>IndexObject</c> (fheroes2 <c>src/fheroes2/maps/pairs.h:34-56</c>): a tile index with the
/// main object type stored on that tile. Returned by <c>AIWorldPathfinder::getObjectsOnTheWay</c>
/// (world_pathfinding.cpp:1162-1214).
/// </summary>
public sealed class IndexObject
{
    public IndexObject()
        : this(-1, Mp2ObjectType.None)
    {
    }

    public IndexObject(int index, Mp2ObjectType obj)
    {
        Index = index;
        ObjectType = obj;
    }

    /// <summary>The <c>first</c> member of the pair: the tile index.</summary>
    public int Index { get; }

    /// <summary>The <c>second</c> member of the pair: the main object type.</summary>
    public Mp2ObjectType ObjectType { get; }

    /// <summary><c>IndexObject::isIndex</c> (pairs.h:47-50).</summary>
    public bool IsIndex(int index) => index == Index;

    /// <summary><c>IndexObject::isObject</c> (pairs.h:52-55).</summary>
    public bool IsObject(Mp2ObjectType obj) => obj == ObjectType;
}
