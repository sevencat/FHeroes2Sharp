namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Maps::</c> object UID counter (fheroes2 <c>src/fheroes2/world/world_object_uid.cpp:26-51</c>,
/// <c>world_object_uid.h</c>).
/// </summary>
public static class WorldObjectUid
{
    private static uint _objectCounter;

    /// <summary><c>Maps::resetObjectUID</c> (world_object_uid.cpp:29-32).</summary>
    public static void Reset() => _objectCounter = 0;

    /// <summary><c>Maps::getNewObjectUID</c> (world_object_uid.cpp:34-39).</summary>
    public static uint GetNew()
    {
        ++_objectCounter;
        return _objectCounter;
    }

    /// <summary><c>Maps::getLastObjectUID</c> (world_object_uid.cpp:41-44).</summary>
    public static uint GetLast() => _objectCounter;

    /// <summary><c>Maps::setLastObjectUID</c> (world_object_uid.cpp:46-49).</summary>
    public static void SetLast(uint uid) => _objectCounter = uid;
}
