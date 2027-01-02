using FHeroes2.Core;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Interface;

/// <summary>
/// The part of <c>Interface::BaseInterface</c> used by <see cref="GameArea"/>
/// (fheroes2 <c>src/fheroes2/gui/interface_base.h</c>). Later interface tasks extend this
/// contract; the adventure map implementation will implement it.
/// </summary>
public interface IGameAreaHost
{
    /// <summary><c>BaseInterface::isEditor()</c> (interface_base.h).</summary>
    bool IsEditor();
}

/// <summary>
/// <c>Interface::GameArea</c> (fheroes2 <c>src/fheroes2/gui/interface_gamearea.h:155-330</c>,
/// interface_gamearea.cpp): the adventure map viewport, its tile coordinate conversions and the
/// tile blitting primitives.
/// </summary>
/// <remarks>
/// Ported in this task (M4.3a): geometry and drawing primitives
/// (interface_gamearea.cpp:328-406, 837-863, 1169-1221) and the object animation list
/// (interface_gamearea.cpp:1223-1255) including the fade-in / fade-out info types. Redraw, fog
/// updates, scrolling and event processing are ported in M4.3d.
/// </remarks>
public sealed class GameArea
{
    /// <summary><c>Interface::ScrollingType::SCROLL_NONE</c> (interface_gamearea.h:49).</summary>
    public const int SCROLL_NONE = 0x00;

    /// <summary><c>Interface::ScrollingType::SCROLL_LEFT</c> (interface_gamearea.h:50).</summary>
    public const int SCROLL_LEFT = 0x01;

    /// <summary><c>Interface::ScrollingType::SCROLL_RIGHT</c> (interface_gamearea.h:51).</summary>
    public const int SCROLL_RIGHT = 0x02;

    /// <summary><c>Interface::ScrollingType::SCROLL_TOP</c> (interface_gamearea.h:52).</summary>
    public const int SCROLL_TOP = 0x04;

    /// <summary><c>Interface::ScrollingType::SCROLL_BOTTOM</c> (interface_gamearea.h:53).</summary>
    public const int SCROLL_BOTTOM = 0x08;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_OBJECTS</c> (interface_gamearea.h:58).</summary>
    public const int LEVEL_OBJECTS = 0x00;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_HEROES</c> (interface_gamearea.h:59).</summary>
    public const int LEVEL_HEROES = 0x01;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_FOG</c> (interface_gamearea.h:60).</summary>
    public const int LEVEL_FOG = 0x02;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_ROUTES</c> (interface_gamearea.h:61).</summary>
    public const int LEVEL_ROUTES = 0x04;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_TOWNS</c> (interface_gamearea.h:62).</summary>
    public const int LEVEL_TOWNS = 0x08;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_PASSABILITIES</c> (interface_gamearea.h:64).</summary>
    public const int LEVEL_PASSABILITIES = 0x10;

    /// <summary><c>Interface::RedrawLevelType::LEVEL_ALL</c> (interface_gamearea.h:66).</summary>
    public const int LEVEL_ALL = LEVEL_OBJECTS | LEVEL_HEROES | LEVEL_FOG | LEVEL_ROUTES;

    private readonly IGameAreaHost _interface;

    private Rect _windowROI; // visible to draw area of World Map in pixels (interface_gamearea.h:284)

    private Point _topLeftTileOffset; // offset of tiles to be drawn (interface_gamearea.h:285)

    // boundaries for World Map (interface_gamearea.h:288-291)
    private int _minLeftOffset;
    private int _maxLeftOffset;
    private int _minTopOffset;
    private int _maxTopOffset;

    private Size _visibleTileCount; // number of tiles to be drawn on screen (interface_gamearea.h:293)

    // This member needs to be mutable because it is modified during rendering (interface_gamearea.h:302).
    private readonly List<BaseObjectAnimationInfo> _animationInfo = [];

    /// <summary><c>GameArea( BaseInterface &amp; interface )</c> (interface_gamearea.cpp:328-332).</summary>
    public GameArea(IGameAreaHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _interface = host;
    }

    /// <summary>The host interface, kept for the Redraw and event processing parts (M4.3d).</summary>
    internal IGameAreaHost Host => _interface;

    /// <summary><c>GetROI()</c> (interface_gamearea.h:161-164): visible Game Area ROI in pixels.</summary>
    public Rect GetROI() => _windowROI;

    /// <summary>
    /// <c>GetVisibleTileROI()</c> (interface_gamearea.h:167-170): the tile rectangle covering the
    /// viewport.
    /// </summary>
    public Rect GetVisibleTileROI() => new(_getStartTileId(), _visibleTileCount);

    /// <summary><c>generate( screenSize, withoutBorders )</c> (interface_gamearea.cpp:334-343).</summary>
    public void Generate(Size screenSize, bool withoutBorders)
    {
        if (withoutBorders)
        {
            SetAreaPosition(0, 0, screenSize.Width, screenSize.Height);
        }
        else
        {
            SetAreaPosition(
                UiConstants.BorderWidthPx,
                UiConstants.BorderWidthPx,
                screenSize.Width - UiConstants.RadarWidthPx - (3 * UiConstants.BorderWidthPx),
                screenSize.Height - (2 * UiConstants.BorderWidthPx));
        }
    }

    /// <summary><c>SetAreaPosition( x, y, w, h )</c> (interface_gamearea.cpp:345-372).</summary>
    public void SetAreaPosition(int x, int y, int w, int h)
    {
        _windowROI = new Rect(x, y, w, h);
        World world = World.Get();
        Size worldSize = new(world.Width * UiConstants.TileWidthPx, world.Height * UiConstants.TileWidthPx);

        if (worldSize.Width > w)
        {
            _minLeftOffset = -(w / 2) - (UiConstants.TileWidthPx / 2);
            _maxLeftOffset = worldSize.Width - (w / 2);
        }
        else
        {
            _minLeftOffset = -(w - worldSize.Width) / 2;
            _maxLeftOffset = _minLeftOffset;
        }

        if (worldSize.Height > h)
        {
            _minTopOffset = -(h / 2) - (UiConstants.TileWidthPx / 2);
            _maxTopOffset = worldSize.Height - (h / 2);
        }
        else
        {
            _minTopOffset = -(h - worldSize.Height) / 2;
            _maxTopOffset = _minTopOffset;
        }

        // adding 1 extra tile for both axes in case of drawing tiles partially near sides
        _visibleTileCount = new Size(
            ((w + UiConstants.TileWidthPx - 1) / UiConstants.TileWidthPx) + 1,
            ((h + UiConstants.TileWidthPx - 1) / UiConstants.TileWidthPx) + 1);

        _setCenterToTile(new Point(world.Width / 2, world.Height / 2));
    }

    /// <summary><c>SetCenter( point )</c> (interface_gamearea.h:181-186), the tile center is set by <c>SetCenterInPixels</c>.</summary>
    public void SetCenter(Point point) => _setCenterToTile(point);

    /// <summary><c>ShiftCenter( offset )</c> (interface_gamearea.h:172-175).</summary>
    public void ShiftCenter(Point offset) => SetCenterInPixels(_topLeftTileOffset + _middlePoint() + offset);

    /// <summary><c>SetCenterInPixels( point )</c> (interface_gamearea.cpp:1184-1201).</summary>
    public void SetCenterInPixels(Point point)
    {
        Point middlePos = _middlePoint();

        int offsetX = point.X - middlePos.X;
        int offsetY = point.Y - middlePos.Y;
        if (offsetX < _minLeftOffset)
        {
            offsetX = _minLeftOffset;
        }
        else if (offsetX > _maxLeftOffset)
        {
            offsetX = _maxLeftOffset;
        }

        if (offsetY < _minTopOffset)
        {
            offsetY = _minTopOffset;
        }
        else if (offsetY > _maxTopOffset)
        {
            offsetY = _maxTopOffset;
        }

        _topLeftTileOffset = new Point(offsetX, offsetY);
    }

    /// <summary><c>getCurrentCenterInPixels()</c> (interface_gamearea.h:252-255).</summary>
    public Point GetCurrentCenterInPixels() => _topLeftTileOffset + _middlePoint();

    /// <summary><c>BlitOnTile( dst, src, ox, oy, mp, flip, alpha )</c> (interface_gamearea.cpp:374-384).</summary>
    public void BlitOnTile(Sprite dst, Sprite src, int ox, int oy, Point mp, bool flip, byte alpha)
    {
        ArgumentNullException.ThrowIfNull(src);
        ArgumentNullException.ThrowIfNull(dst);

        Point tileOffset = GetRelativeTilePosition(mp);

        Rect imageRoi = new(tileOffset.X + ox, tileOffset.Y + oy, src.Width, src.Height);
        Rect overlappedRoi = _windowROI.Intersect(imageRoi);

        ImageOps.AlphaBlit(
            src,
            overlappedRoi.X - imageRoi.X,
            overlappedRoi.Y - imageRoi.Y,
            dst,
            overlappedRoi.X,
            overlappedRoi.Y,
            overlappedRoi.Width,
            overlappedRoi.Height,
            alpha,
            flip);
    }

    /// <summary><c>BlitOnTile( dst, src, srcRoi, ox, oy, mp, flip, alpha )</c> (interface_gamearea.cpp:386-396).</summary>
    public void BlitOnTile(Sprite dst, Sprite src, Rect srcRoi, int ox, int oy, Point mp, bool flip, byte alpha)
    {
        ArgumentNullException.ThrowIfNull(src);
        ArgumentNullException.ThrowIfNull(dst);

        Point tileOffset = GetRelativeTilePosition(mp);

        Rect imageRoi = new(tileOffset.X + ox, tileOffset.Y + oy, srcRoi.Width, srcRoi.Height);
        Rect overlappedRoi = _windowROI.Intersect(imageRoi);

        ImageOps.AlphaBlit(
            src,
            srcRoi.X + overlappedRoi.X - imageRoi.X,
            srcRoi.Y + overlappedRoi.Y - imageRoi.Y,
            dst,
            overlappedRoi.X,
            overlappedRoi.Y,
            overlappedRoi.Width,
            overlappedRoi.Height,
            alpha,
            flip);
    }

    /// <summary><c>DrawTile( dst, src, mp )</c> (interface_gamearea.cpp:398-406): copies a TIL image without alpha.</summary>
    public void DrawTile(Sprite dst, Sprite src, Point mp)
    {
        ArgumentNullException.ThrowIfNull(src);
        ArgumentNullException.ThrowIfNull(dst);

        Point tileOffset = GetRelativeTilePosition(mp);

        Rect imageRoi = new(tileOffset.X, tileOffset.Y, src.Width, src.Height);
        Rect overlappedRoi = _windowROI.Intersect(imageRoi);

        ImageOps.Copy(
            src,
            overlappedRoi.X - imageRoi.X,
            overlappedRoi.Y - imageRoi.Y,
            dst,
            overlappedRoi.X,
            overlappedRoi.Y,
            overlappedRoi.Width,
            overlappedRoi.Height);
    }

    /// <summary><c>renderTileAreaSelect( dst, startTile, endTile, isActionObject )</c> (interface_gamearea.cpp:837-863).</summary>
    public void RenderTileAreaSelect(Sprite dst, int startTile, int endTile, bool isActionObject)
    {
        ArgumentNullException.ThrowIfNull(dst);

        if (startTile < 0 || endTile < 0)
        {
            return;
        }

        Point startTileOffset = GetRelativeTilePosition(MapIndex.GetPoint(startTile));
        Point endTileOffset = GetRelativeTilePosition(MapIndex.GetPoint(endTile));

        int startX = Math.Min(startTileOffset.X, endTileOffset.X);
        int startY = Math.Min(startTileOffset.Y, endTileOffset.Y);
        int sizeX = UiConstants.TileWidthPx + Math.Abs(startTileOffset.X - endTileOffset.X);
        int sizeY = UiConstants.TileWidthPx + Math.Abs(startTileOffset.Y - endTileOffset.Y);

        Rect imageRoi = new(startX, startY, sizeX, sizeY);
        Rect overlappedRoi = _windowROI.Intersect(imageRoi);

        int limitedLineWidth = Math.Min(2, overlappedRoi.Width);
        int limitedLineHeight = Math.Min(2, overlappedRoi.Height);

        byte color = isActionObject ? (byte)115 : (byte)181;

        ImageOps.Fill(dst, overlappedRoi.X, overlappedRoi.Y, overlappedRoi.Width, limitedLineHeight, color);
        ImageOps.Fill(dst, overlappedRoi.X, overlappedRoi.Y + 2, limitedLineWidth, overlappedRoi.Height - 4, color);
        ImageOps.Fill(dst, overlappedRoi.X, overlappedRoi.Y + overlappedRoi.Height - limitedLineHeight, overlappedRoi.Width, limitedLineHeight, color);
        ImageOps.Fill(dst, overlappedRoi.X + overlappedRoi.Width - limitedLineWidth, overlappedRoi.Y + 2, limitedLineWidth, overlappedRoi.Height - 4, color);
    }

    /// <summary><c>GetValidTileIdFromPoint( point )</c> (interface_gamearea.cpp:1203-1216).</summary>
    public int GetValidTileIdFromPoint(Point point)
    {
        Point offset = GetInternalPosition(point);
        if (offset.X < 0 || offset.Y < 0)
        {
            return -1;
        }

        int x = offset.X / UiConstants.TileWidthPx;
        int y = offset.Y / UiConstants.TileWidthPx;
        World world = World.Get();

        if (x >= world.Width || y >= world.Height)
        {
            return -1;
        }

        return (y * world.Width) + x;
    }

    /// <summary><c>GetRelativeTilePosition( tileId )</c> (interface_gamearea.cpp:1218-1221).</summary>
    public Point GetRelativeTilePosition(Point tileId) =>
        new(
            (tileId.X * UiConstants.TileWidthPx) - _topLeftTileOffset.X + _windowROI.X,
            (tileId.Y * UiConstants.TileWidthPx) - _topLeftTileOffset.Y + _windowROI.Y);

    /// <summary><c>getInternalPosition( position )</c> (interface_gamearea.h:274-277).</summary>
    public Point GetInternalPosition(Point position) => _topLeftTileOffset + position - _windowROI.Position;

    /// <summary><c>addObjectAnimationInfo( info )</c> (interface_gamearea.h:257-260).</summary>
    public void AddObjectAnimationInfo(BaseObjectAnimationInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        _animationInfo.Add(info);
    }

    /// <summary><c>updateObjectAnimationInfo()</c> (interface_gamearea.cpp:1223-1233).</summary>
    internal void UpdateObjectAnimationInfo()
    {
        for (int i = 0; i < _animationInfo.Count;)
        {
            BaseObjectAnimationInfo info = _animationInfo[i];
            if (info.Update())
            {
                // interface_gamearea.cpp:1227 erases the shared pointer; the C++ destructor of
                // ObjectFadingOutInfo (interface_gamearea.cpp:1278-1285) removes the object.
                if (info is IDisposable disposable)
                {
                    disposable.Dispose();
                }

                _animationInfo.RemoveAt(i);
            }
            else
            {
                ++i;
            }
        }
    }

    /// <summary><c>getObjectAlphaValue( tileId, type )</c> (interface_gamearea.cpp:1235-1244).</summary>
    public byte GetObjectAlphaValue(int tileId, Mp2ObjectType type)
    {
        foreach (BaseObjectAnimationInfo info in _animationInfo)
        {
            if (info.TileId == tileId && info.Type == type)
            {
                return info.AlphaValue;
            }
        }

        return 255;
    }

    /// <summary><c>getObjectAlphaValue( uid )</c> (interface_gamearea.cpp:1246-1255).</summary>
    public byte GetObjectAlphaValue(uint uid)
    {
        foreach (BaseObjectAnimationInfo info in _animationInfo)
        {
            if (info.Uid == uid)
            {
                return info.AlphaValue;
            }
        }

        return 255;
    }

    // Returns middle point of window ROI (interface_gamearea.h:310-313).
    private Point _middlePoint() => new(_windowROI.Width / 2, _windowROI.Height / 2);

    /// <summary><c>_getStartTileId()</c> (interface_gamearea.cpp:1169-1177).</summary>
    private Point _getStartTileId()
    {
        int x = _topLeftTileOffset.X < 0
            ? (_topLeftTileOffset.X - UiConstants.TileWidthPx - 1) / UiConstants.TileWidthPx
            : _topLeftTileOffset.X / UiConstants.TileWidthPx;
        int y = _topLeftTileOffset.Y < 0
            ? (_topLeftTileOffset.Y - UiConstants.TileWidthPx - 1) / UiConstants.TileWidthPx
            : _topLeftTileOffset.Y / UiConstants.TileWidthPx;

        return new Point(x, y);
    }

    /// <summary><c>_setCenterToTile( tile )</c> (interface_gamearea.cpp:1179-1182).</summary>
    private void _setCenterToTile(Point tile) =>
        SetCenterInPixels(new Point(
            (tile.X * UiConstants.TileWidthPx) + (UiConstants.TileWidthPx / 2),
            (tile.Y * UiConstants.TileWidthPx) + (UiConstants.TileWidthPx / 2)));
}
