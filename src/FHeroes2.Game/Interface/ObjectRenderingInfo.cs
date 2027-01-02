using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;

namespace FHeroes2.Game.Interface;

/// <summary>
/// <c>fheroes2::ObjectRenderingInfo</c> (fheroes2 <c>src/fheroes2/gui/ui_object_rendering.h:27-71</c>):
/// one sprite piece of a tile-unfit object to be blitted on the map.
/// </summary>
/// <remarks>
/// The reference type is trivially copyable (interface_gamearea.cpp:70 static_assert), so this is
/// a mutable value type as well. Default member values follow the C++ initializers: the ICN id is
/// the unknown entry and the alpha value is <c>255</c>. The managed port identifies ICN entries
/// by their archived file names (<see cref="IcnFiles"/>) instead of the C++ <c>ICN::</c> enum.
/// </remarks>
public struct ObjectRenderingInfo
{
    public Point TileOffset;

    public Point ImageOffset;

    public Rect Area;

    public string IcnId;

    public uint IcnIndex;

    public bool IsFlipped;

    public byte AlphaValue;

    public ObjectRenderingInfo()
    {
        TileOffset = default;
        ImageOffset = default;
        Area = default;
        IcnId = IcnFiles.Unknown;
        IcnIndex = 0;
        IsFlipped = false;
        AlphaValue = 255;
    }

    public ObjectRenderingInfo(
        Point tileOffset,
        Point imageOffset,
        Rect area,
        string icnId,
        uint icnIndex,
        bool isFlipped,
        byte alphaValue)
    {
        TileOffset = tileOffset;
        ImageOffset = imageOffset;
        Area = area;
        IcnId = icnId;
        IcnIndex = icnIndex;
        IsFlipped = isFlipped;
        AlphaValue = alphaValue;
    }
}
