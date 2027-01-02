using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Interface;

/// <summary>
/// <c>Interface::BaseObjectAnimationInfo</c> (fheroes2 <c>src/fheroes2/gui/interface_gamearea.h:64-88</c>):
/// base of the temporary fade-in / fade-out animations of map objects.
/// </summary>
public abstract class BaseObjectAnimationInfo
{
    protected BaseObjectAnimationInfo()
    {
    }

    protected BaseObjectAnimationInfo(uint uid, int tileId, Mp2ObjectType type)
    {
        Uid = uid;
        TileId = tileId;
        Type = type;
    }

    /// <summary><c>uid</c> (interface_gamearea.h:86).</summary>
    public uint Uid { get; set; }

    /// <summary><c>tileId</c> (interface_gamearea.h:88): <c>-1</c> when not bound to a tile.</summary>
    public int TileId { get; set; } = -1;

    /// <summary><c>type</c> (interface_gamearea.h:90).</summary>
    public Mp2ObjectType Type { get; set; } = Mp2ObjectType.None;

    /// <summary><c>alphaValue</c> (interface_gamearea.h:92).</summary>
    public byte AlphaValue { get; set; } = 255;

    /// <summary><c>update()</c> (interface_gamearea.h:94): advances the animation, returns true when it is finished.</summary>
    public abstract bool Update();

    /// <summary><c>isAnimationCompleted()</c> (interface_gamearea.h:96).</summary>
    public abstract bool IsAnimationCompleted();
}

/// <summary>
/// <c>Interface::ObjectFadingOutInfo</c> (fheroes2 <c>src/fheroes2/gui/interface_gamearea.h:90-113</c>
/// and interface_gamearea.cpp:1278-1285): fades an object out in 20-unit steps and removes it from
/// the map when the animation is completed.
/// </summary>
public sealed class ObjectFadingOutInfo : BaseObjectAnimationInfo, IDisposable
{
    /// <summary><c>ObjectFadingOutInfo::alphaStep</c> (interface_gamearea.h:112).</summary>
    public const byte AlphaStep = 20;

    public ObjectFadingOutInfo(uint uid, int tileId, Mp2ObjectType type)
        : base(uid, tileId, type)
    {
    }

    /// <summary><c>ObjectFadingOutInfo::update()</c> (interface_gamearea.h:99-107).</summary>
    public override bool Update()
    {
        if (AlphaValue >= AlphaStep)
        {
            AlphaValue -= AlphaStep;
        }
        else
        {
            AlphaValue = 0;
        }

        return AlphaValue == 0;
    }

    /// <summary><c>ObjectFadingOutInfo::isAnimationCompleted()</c> (interface_gamearea.h:109-112).</summary>
    public override bool IsAnimationCompleted() => AlphaValue == 0;

    /// <summary>
    /// <c>ObjectFadingOutInfo::~ObjectFadingOutInfo()</c> (interface_gamearea.cpp:1278-1285):
    /// removes the main object from the tile when the tile still contains this object type.
    /// The C++ destructor runs when the shared pointer is erased from the animation list; the C#
    /// owner calls <see cref="Dispose"/> at that moment.
    /// </summary>
    public void Dispose()
    {
        Maps.Tile tile = World.Get().GetTile(TileId);

        if (tile.GetMainObjectType() == Type)
        {
            MapsTilesHelper.RemoveMainObjectFromTile(tile);
        }
    }
}

/// <summary>
/// <c>Interface::ObjectFadingInInfo</c> (fheroes2 <c>src/fheroes2/gui/interface_gamearea.h:115-139</c>).
/// </summary>
public sealed class ObjectFadingInInfo : BaseObjectAnimationInfo
{
    /// <summary><c>ObjectFadingInInfo::alphaStep</c> (interface_gamearea.h:138).</summary>
    public const byte AlphaStep = 20;

    public ObjectFadingInInfo(uint uid, int tileId, Mp2ObjectType type)
        : base(uid, tileId, type)
    {
        AlphaValue = 0;
    }

    /// <summary><c>ObjectFadingInInfo::update()</c> (interface_gamearea.h:123-134).</summary>
    public override bool Update()
    {
        if (255 - AlphaValue >= AlphaStep)
        {
            AlphaValue += AlphaStep;
        }
        else
        {
            AlphaValue = 255;
        }

        return AlphaValue == 255;
    }

    /// <summary><c>ObjectFadingInInfo::isAnimationCompleted()</c> (interface_gamearea.h:136-139).</summary>
    public override bool IsAnimationCompleted() => AlphaValue == 255;
}
