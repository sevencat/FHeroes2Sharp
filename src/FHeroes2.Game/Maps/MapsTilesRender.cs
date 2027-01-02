using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Til;
using FHeroes2.Core;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Interface;

namespace FHeroes2.Game.Maps;

/// <summary>
/// Map tile rendering helpers, the counterpart of fheroes2
/// <c>src/fheroes2/maps/maps_tiles_render.cpp</c> (lines 56-1000 and 1323-1326).
/// </summary>
/// <remarks>
/// Ported in M4.3b: object part / main object rendering, passability overlay, fog rendering,
/// bottom layer object rendering, <c>drawByObjectIcnType</c>, empty border tiles, flying ghosts,
/// top layer objects and <c>getTileSurface</c>. The monster / boat / hero sprite info generators
/// (maps_tiles_render.cpp:292-624, 1002-1321) belong to M4.3c.
/// </remarks>
public static partial class MapsTilesRender
{
    private static readonly Dictionary<(int Passable, bool IsActionObject), Sprite> PassableViewSurfaces = [];

    /// <summary><c>contains( base, value )</c> (maps_tiles_render.cpp:60-63): <c>( base &amp; value ) == value</c>.</summary>
    private static bool Contains(int baseValue, int value) => (baseValue & value) == value;

    /// <summary><c>isTileDirectRenderingRestricted( icnId, objectType )</c> (maps_tiles_render.cpp:65-82).</summary>
    private static bool IsTileDirectRenderingRestricted(Mp2ObjectIcnType icnType, Mp2ObjectType objectType)
    {
        switch (icnType)
        {
            case Mp2ObjectIcnType.Unknown:
            case Mp2ObjectIcnType.Boat32:
            case Mp2ObjectIcnType.MiniHero:
                // Either an invalid sprite or one that has to be divided into tiles.
                return true;
            case Mp2ObjectIcnType.Mons32:
                // Random monsters must be displayed for the Editor.
                return objectType != Mp2ObjectType.RandomMonster
                    && objectType != Mp2ObjectType.RandomMonsterWeak
                    && objectType != Mp2ObjectType.RandomMonsterMedium
                    && objectType != Mp2ObjectType.RandomMonsterStrong
                    && objectType != Mp2ObjectType.RandomMonsterVeryStrong;
            default:
                return false;
        }
    }

    /// <summary><c>isObjectPartDirectRenderingRestricted( icnId )</c> (maps_tiles_render.cpp:84-98).</summary>
    private static bool IsObjectPartDirectRenderingRestricted(Mp2ObjectIcnType icnType) =>
        icnType is Mp2ObjectIcnType.Unknown or Mp2ObjectIcnType.Boat32 or Mp2ObjectIcnType.MiniHero or Mp2ObjectIcnType.Mons32;

    /// <summary><c>renderObjectPart</c> (maps_tiles_render.cpp:100-140).</summary>
    private static void RenderObjectPart(Sprite output, GameArea area, Point offset, ObjectPart part)
    {
        System.Diagnostics.Debug.Assert(part.IcnType != Mp2ObjectIcnType.Unknown && part.IcnIndex != 255);

        if (IsObjectPartDirectRenderingRestricted(part.IcnType))
        {
            return;
        }

        byte alphaValue = area.GetObjectAlphaValue(part.Uid);
        Sprite sprite = GameAssets.GetImage(part.IcnType, part.IcnIndex);

        area.BlitOnTile(output, sprite, sprite.OffsetX, sprite.OffsetY, offset, false, alphaValue);

        ObjectPartInfo? objectInfo = MapObjectInfo.GetObjectPartByIcn(part.IcnType, part.IcnIndex);
        if (objectInfo is null || objectInfo.AnimationFrames == 0)
        {
            return;
        }

        uint secondaryFrameIndex = part.IcnIndex + (Game.GetAdventureMapAnimationIndex() % objectInfo.AnimationFrames) + 1;
        Sprite animationSprite = GameAssets.GetImage(part.IcnType, (int)secondaryFrameIndex);

        area.BlitOnTile(output, animationSprite, animationSprite.OffsetX, animationSprite.OffsetY, offset, false, alphaValue);
    }

    /// <summary><c>renderMainObject</c> (maps_tiles_render.cpp:142-186).</summary>
    private static void RenderMainObject(Sprite output, GameArea area, Point offset, Tile tile)
    {
        ObjectPart part = tile.MainObjectPart;

        System.Diagnostics.Debug.Assert(part.IcnType != Mp2ObjectIcnType.Unknown && part.IcnIndex != 255);

        if (IsTileDirectRenderingRestricted(part.IcnType, tile.GetMainObjectType()))
        {
            return;
        }

        byte mainObjectAlphaValue = area.GetObjectAlphaValue(part.Uid);
        Sprite mainObjectSprite = GameAssets.GetImage(part.IcnType, part.IcnIndex);

        area.BlitOnTile(output, mainObjectSprite, mainObjectSprite.OffsetX, mainObjectSprite.OffsetY, offset, false, mainObjectAlphaValue);

        ObjectPartInfo? objectInfo = MapObjectInfo.GetObjectPartByIcn(part.IcnType, part.IcnIndex);
        if (objectInfo is null || objectInfo.AnimationFrames == 0)
        {
            return;
        }

        uint secondaryFrameIndex = part.IcnIndex + (Game.GetAdventureMapAnimationIndex() % objectInfo.AnimationFrames) + 1;

        if (objectInfo.ObjectType == Mp2ObjectType.MagicGarden && tile.Metadata[1] == 0)
        {
            // maps_tiles_render.cpp:174-177: special case of the Magic Garden object.
            secondaryFrameIndex = (uint)(part.IcnIndex + objectInfo.AnimationFrames + 1);
        }

        Sprite animationSprite = GameAssets.GetImage(part.IcnType, (int)secondaryFrameIndex);

        area.BlitOnTile(output, animationSprite, animationSprite.OffsetX, animationSprite.OffsetY, offset, false, mainObjectAlphaValue);
    }

    /// <summary><c>PassableViewSurface( passable, isActionObject )</c> (maps_tiles_render.cpp:188-277).</summary>
    private static Sprite PassableViewSurface(int passable, bool isActionObject)
    {
        (int, bool) key = (passable, isActionObject);
        if (PassableViewSurfaces.TryGetValue(key, out Sprite? cached))
        {
            return cached;
        }

        const int size = 31;
        const byte red = 0xBA;
        byte green = (byte)(isActionObject ? 115 : 90);

        Sprite sf = new(size, size);
        sf.Reset();

        if (passable == 0 || passable == Direction.CENTER)
        {
            ImageOps.DrawBorder(sf, red);
        }
        else if (passable == Direction.ALL)
        {
            ImageOps.DrawBorder(sf, green);
        }
        else
        {
            byte topLeftColor = ((passable & Direction.TOP_LEFT) != 0) ? green : red;
            byte bottomRightColor = ((passable & Direction.BOTTOM_RIGHT) != 0) ? green : red;
            byte topRightColor = ((passable & Direction.TOP_RIGHT) != 0) ? green : red;
            byte bottomLeftColor = ((passable & Direction.BOTTOM_LEFT) != 0) ? green : red;
            byte topColor = ((passable & Direction.TOP) != 0) ? green : red;
            byte bottomColor = ((passable & Direction.BOTTOM) != 0) ? green : red;
            byte leftColor = ((passable & Direction.LEFT) != 0) ? green : red;
            byte rightColor = ((passable & Direction.RIGHT) != 0) ? green : red;

            byte[] image = sf.Image.Pixels;
            byte[] transform = sf.Transform!;

            void Set(int index, byte color)
            {
                image[index] = color;
                transform[index] = 0;
            }

            // Horizontal (maps_tiles_render.cpp:226-248)
            for (int i = 0; i < 10; ++i)
            {
                Set(i, topLeftColor);
                Set(i + ((size - 1) * size), bottomLeftColor);
            }

            for (int i = 10; i < 21; ++i)
            {
                Set(i, topColor);
                Set(i + ((size - 1) * size), bottomColor);
            }

            for (int i = 21; i < size; ++i)
            {
                Set(i, topRightColor);
                Set(i + ((size - 1) * size), bottomRightColor);
            }

            // Vertical (maps_tiles_render.cpp:251-273)
            for (int i = 0; i < 10; ++i)
            {
                Set(i * size, topLeftColor);
                Set(size - 1 + (i * size), topRightColor);
            }

            for (int i = 10; i < 21; ++i)
            {
                Set(i * size, leftColor);
                Set(size - 1 + (i * size), rightColor);
            }

            for (int i = 21; i < size; ++i)
            {
                Set(i * size, bottomLeftColor);
                Set(size - 1 + (i * size), bottomRightColor);
            }
        }

        PassableViewSurfaces[key] = sf;
        return sf;
    }

    /// <summary><c>Maps::redrawEmptyTile( dst, mp, area )</c> (maps_tiles_render.cpp:629-646).</summary>
    public static void RedrawEmptyTile(Sprite dst, Point mp, GameArea area)
    {
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(area);

        World world = World.Get();

        if (mp.Y == -1 && mp.X >= 0 && mp.X < world.Width)
        {
            // top first row
            area.DrawTile(dst, GameAssets.GetTileImage(TilFiles.Ston, 20 + (mp.X % 4)), mp);
        }
        else if (mp.X == world.Width && mp.Y >= 0 && mp.Y < world.Height)
        {
            // right first row
            area.DrawTile(dst, GameAssets.GetTileImage(TilFiles.Ston, 24 + (mp.Y % 4)), mp);
        }
        else if (mp.Y == world.Height && mp.X >= 0 && mp.X < world.Width)
        {
            // bottom first row
            area.DrawTile(dst, GameAssets.GetTileImage(TilFiles.Ston, 28 + (mp.X % 4)), mp);
        }
        else if (mp.X == -1 && mp.Y >= 0 && mp.Y < world.Height)
        {
            // left first row
            area.DrawTile(dst, GameAssets.GetTileImage(TilFiles.Ston, 32 + (mp.Y % 4)), mp);
        }
        else
        {
            area.DrawTile(dst, GameAssets.GetTileImage(TilFiles.Ston, ((Math.Abs(mp.Y) % 4) * 4) + (Math.Abs(mp.X) % 4)), mp);
        }
    }

    /// <summary><c>Maps::redrawFlyingGhostsOnMap( dst, pos, area, isEditor )</c> (maps_tiles_render.cpp:648-665).</summary>
    public static void RedrawFlyingGhostsOnMap(Sprite dst, Point pos, GameArea area, bool isEditor)
    {
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(area);

        Sprite image = GameAssets.GetImage(IcnFiles.ObjnHaun, (int)(Game.GetAdventureMapAnimationIndex() % 15));

        // We should not render ghosts over the map top border if the tile near this border is not revealed.
        if (!isEditor
            && pos.Y == 1
            && image.OffsetY < -32
            && (World.Get().GetTile(pos.X, pos.Y - 1).FogDirection & Direction.TOP) == Direction.TOP)
        {
            int cutY = 32 + image.OffsetY;
            Rect roi = new(0, -cutY, image.Width, image.Height + cutY);

            area.BlitOnTile(dst, image, roi, image.OffsetX, -32, pos, false, 255);
        }
        else
        {
            area.BlitOnTile(dst, image, image.OffsetX, image.OffsetY, pos, false, 255);
        }
    }

    /// <summary><c>Maps::redrawTopLayerObject( tile, dst, isPuzzleDraw, pos, area, part )</c> (maps_tiles_render.cpp:667-690).</summary>
    public static void RedrawTopLayerObject(Tile tile, Sprite dst, bool isPuzzleDraw, Point pos, GameArea area, ObjectPart part)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(area);

        if (isPuzzleDraw && Mp2.IsHiddenForPuzzle(tile.GetGround(), part.IcnType, part.IcnIndex))
        {
            return;
        }

        // We should not render flags over the map top border if the tile near this border is not revealed.
        if (pos.Y == 0 && part.IcnType == Mp2ObjectIcnType.Flag32 && (tile.FogDirection & Direction.TOP) == Direction.TOP)
        {
            Sprite image = GameAssets.GetImage(part.IcnType, part.IcnIndex);

            if (image.OffsetY < 0)
            {
                Rect roi = new(0, -image.OffsetY, image.Width, image.Height + image.OffsetY);
                area.BlitOnTile(dst, image, roi, image.OffsetX, 0, pos, false, 255);
            }
            else
            {
                area.BlitOnTile(dst, image, image.OffsetX, image.OffsetY, pos, false, 255);
            }
        }
        else
        {
            RenderObjectPart(dst, area, pos, part);
        }
    }

    /// <summary><c>Maps::drawFog( tile, dst, area )</c> (maps_tiles_render.cpp:692-914).</summary>
    public static void DrawFog(Tile tile, Sprite dst, GameArea area)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(area);

        int fogDirection = tile.FogDirection;

        // This method should not be called for a tile without fog.
        System.Diagnostics.Debug.Assert((fogDirection & Direction.CENTER) != 0);

        Point mp = MapIndex.GetPoint(tile.Index);

        if (fogDirection == Direction.ALL)
        {
            Sprite tileImage = GameAssets.GetTileImage(TilFiles.Clof32, (mp.X + mp.Y) % 4);
            area.DrawTile(dst, tileImage, mp);
            return;
        }

        uint index = 0;
        bool revert = false;

        if ((fogDirection & (Direction.TOP | Direction.BOTTOM | Direction.LEFT | Direction.RIGHT)) == 0)
        {
            index = 10;
        }
        else if (Contains(fogDirection, Direction.TOP) && (fogDirection & (Direction.BOTTOM | Direction.LEFT | Direction.RIGHT)) == 0)
        {
            index = 6;
        }
        else if (Contains(fogDirection, Direction.RIGHT) && (fogDirection & (Direction.TOP | Direction.BOTTOM | Direction.LEFT)) == 0)
        {
            index = 7;
        }
        else if (Contains(fogDirection, Direction.LEFT) && (fogDirection & (Direction.TOP | Direction.BOTTOM | Direction.RIGHT)) == 0)
        {
            index = 7;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.BOTTOM) && (fogDirection & (Direction.TOP | Direction.LEFT | Direction.RIGHT)) == 0)
        {
            index = 8;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL) && (fogDirection & (Direction.LEFT | Direction.RIGHT)) == 0)
        {
            index = 9;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW) && (fogDirection & (Direction.TOP | Direction.BOTTOM)) == 0)
        {
            index = 29;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.TOP_RIGHT))
        {
            index = 15;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.TOP_LEFT))
        {
            index = 15;
            revert = true;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.BOTTOM_RIGHT))
        {
            index = 22;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.BOTTOM_LEFT))
        {
            index = 22;
            revert = true;
        }
        else if (fogDirection == (Direction.ALL & ~(Direction.TOP_RIGHT | Direction.BOTTOM_RIGHT)))
        {
            index = 16;
        }
        else if (fogDirection == (Direction.ALL & ~(Direction.TOP_LEFT | Direction.BOTTOM_LEFT)))
        {
            index = 16;
            revert = true;
        }
        else if (fogDirection == (Direction.ALL & ~(Direction.TOP_RIGHT | Direction.BOTTOM_LEFT)))
        {
            index = 17;
        }
        else if (fogDirection == (Direction.ALL & ~(Direction.TOP_LEFT | Direction.BOTTOM_RIGHT)))
        {
            index = 17;
            revert = true;
        }
        else if (fogDirection == (Direction.ALL & ~(Direction.TOP_LEFT | Direction.TOP_RIGHT)))
        {
            index = 18;
        }
        else if (fogDirection == (Direction.ALL & ~(Direction.BOTTOM_LEFT | Direction.BOTTOM_RIGHT)))
        {
            index = 23;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.TOP_RIGHT_CORNER))
        {
            index = 13;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.TOP_LEFT_CORNER))
        {
            index = 13;
            revert = true;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.BOTTOM_RIGHT_CORNER))
        {
            index = 14;
        }
        else if (fogDirection == (Direction.ALL & ~Direction.BOTTOM_LEFT_CORNER))
        {
            index = 14;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.LEFT | Direction.BOTTOM_LEFT | Direction.BOTTOM)
            && (fogDirection & (Direction.TOP | Direction.RIGHT)) == 0)
        {
            index = 11;
        }
        else if (Contains(fogDirection, Direction.RIGHT | Direction.BOTTOM_RIGHT | Direction.BOTTOM)
            && (fogDirection & (Direction.TOP | Direction.LEFT)) == 0)
        {
            index = 11;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.LEFT | Direction.TOP_LEFT | Direction.TOP)
            && (fogDirection & (Direction.BOTTOM | Direction.RIGHT)) == 0)
        {
            index = 12;
        }
        else if (Contains(fogDirection, Direction.RIGHT | Direction.TOP_RIGHT | Direction.TOP)
            && (fogDirection & (Direction.BOTTOM | Direction.LEFT)) == 0)
        {
            index = 12;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.TOP_LEFT)
            && (fogDirection & (Direction.BOTTOM_LEFT | Direction.BOTTOM_RIGHT | Direction.TOP_RIGHT)) == 0)
        {
            index = 19;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.TOP_RIGHT)
            && (fogDirection & (Direction.BOTTOM_LEFT | Direction.BOTTOM_RIGHT | Direction.TOP_LEFT)) == 0)
        {
            index = 19;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.BOTTOM_LEFT)
            && (fogDirection & (Direction.TOP_RIGHT | Direction.BOTTOM_RIGHT | Direction.TOP_LEFT)) == 0)
        {
            index = 20;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.BOTTOM_RIGHT)
            && (fogDirection & (Direction.TOP_RIGHT | Direction.BOTTOM_LEFT | Direction.TOP_LEFT)) == 0)
        {
            index = 20;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP)
            && (fogDirection & (Direction.TOP_RIGHT | Direction.BOTTOM_RIGHT | Direction.BOTTOM_LEFT | Direction.TOP_LEFT)) == 0)
        {
            index = 21;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.BOTTOM_LEFT)
            && (fogDirection & (Direction.TOP | Direction.BOTTOM_RIGHT)) == 0)
        {
            index = 24;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM | Direction.BOTTOM_RIGHT)
            && (fogDirection & (Direction.TOP | Direction.BOTTOM_LEFT)) == 0)
        {
            index = 24;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.LEFT | Direction.TOP_LEFT)
            && (fogDirection & (Direction.RIGHT | Direction.BOTTOM_LEFT)) == 0)
        {
            index = 25;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.RIGHT | Direction.TOP_RIGHT)
            && (fogDirection & (Direction.LEFT | Direction.BOTTOM_RIGHT)) == 0)
        {
            index = 25;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.BOTTOM_LEFT | Direction.LEFT)
            && (fogDirection & (Direction.RIGHT | Direction.TOP_LEFT)) == 0)
        {
            index = 26;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.BOTTOM_RIGHT | Direction.RIGHT)
            && (fogDirection & (Direction.LEFT | Direction.TOP_RIGHT)) == 0)
        {
            index = 26;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.TOP_LEFT | Direction.TOP)
            && (fogDirection & (Direction.BOTTOM | Direction.TOP_RIGHT)) == 0)
        {
            index = 30;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.TOP_RIGHT | Direction.TOP)
            && (fogDirection & (Direction.BOTTOM | Direction.TOP_LEFT)) == 0)
        {
            index = 30;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.BOTTOM | Direction.LEFT)
            && (fogDirection & (Direction.TOP | Direction.RIGHT | Direction.BOTTOM_LEFT)) == 0)
        {
            index = 27;
        }
        else if (Contains(fogDirection, Direction.BOTTOM | Direction.RIGHT)
            && (fogDirection & (Direction.TOP | Direction.LEFT | Direction.BOTTOM_RIGHT)) == 0)
        {
            index = 27;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.LEFT | Direction.TOP)
            && (fogDirection & (Direction.TOP_LEFT | Direction.RIGHT | Direction.BOTTOM)) == 0)
        {
            index = 28;
        }
        else if (Contains(fogDirection, Direction.RIGHT | Direction.TOP)
            && (fogDirection & (Direction.TOP_RIGHT | Direction.LEFT | Direction.BOTTOM)) == 0)
        {
            index = 28;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.TOP)
            && (fogDirection & (Direction.BOTTOM | Direction.TOP_LEFT | Direction.TOP_RIGHT)) == 0)
        {
            index = 31;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.RIGHT)
            && (fogDirection & (Direction.LEFT | Direction.TOP_RIGHT | Direction.BOTTOM_RIGHT)) == 0)
        {
            index = 32;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.LEFT)
            && (fogDirection & (Direction.RIGHT | Direction.TOP_LEFT | Direction.BOTTOM_LEFT)) == 0)
        {
            index = 32;
            revert = true;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM)
            && (fogDirection & (Direction.TOP | Direction.BOTTOM_LEFT | Direction.BOTTOM_RIGHT)) == 0)
        {
            index = 33;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.BOTTOM_ROW) && (fogDirection & Direction.TOP) == 0)
        {
            index = (tile.Index % 2) != 0 ? 0u : 1u;
        }
        else if (Contains(fogDirection, Direction.CENTER_ROW | Direction.TOP_ROW) && (fogDirection & Direction.BOTTOM) == 0)
        {
            index = (tile.Index % 2) != 0 ? 4u : 5u;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.LEFT_COL) && (fogDirection & Direction.RIGHT) == 0)
        {
            index = (tile.Index % 2) != 0 ? 2u : 3u;
        }
        else if (Contains(fogDirection, Direction.CENTER_COL | Direction.RIGHT_COL) && (fogDirection & Direction.LEFT) == 0)
        {
            index = (tile.Index % 2) != 0 ? 2u : 3u;
            revert = true;
        }
        else
        {
            // maps_tiles_render.cpp:903-909: unknown fog direction, fall back to the full fog tile.
            Sprite tileImage = GameAssets.GetTileImage(TilFiles.Clof32, (mp.X + mp.Y) % 4);
            area.DrawTile(dst, tileImage, mp);
            return;
        }

        Sprite sprite = GameAssets.GetImage(IcnFiles.Clop32, (int)index);
        area.BlitOnTile(
            dst,
            sprite,
            revert ? UiConstants.TileWidthPx - sprite.OffsetX - sprite.Width : sprite.OffsetX,
            sprite.OffsetY,
            mp,
            revert,
            255);
    }

    /// <summary><c>Maps::redrawPassable( tile, dst, friendColors, area, isEditor )</c> (maps_tiles_render.cpp:916-930).</summary>
    public static void RedrawPassable(Tile tile, Sprite dst, int friendColors, GameArea area, bool isEditor)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(area);

        // maps_tiles_render.cpp:918-924: the WITH_DEBUG fog overlay is a debug-only aid and is
        // not part of the release rendering path.

        bool isActionObject = isEditor
            ? Mp2.IsOffGameActionObject(tile.GetMainObjectType())
            : Mp2.IsInGameActionObject(tile.GetMainObjectType());

        if (isActionObject || tile.Passable != Direction.ALL)
        {
            area.BlitOnTile(dst, PassableViewSurface(tile.Passable, isActionObject), 0, 0, MapIndex.GetPoint(tile.Index), false, 255);
        }
    }

    /// <summary><c>Maps::redrawBottomLayerObjects( tile, dst, isPuzzleDraw, area, level )</c> (maps_tiles_render.cpp:932-979).</summary>
    public static void RedrawBottomLayerObjects(Tile tile, Sprite dst, bool isPuzzleDraw, GameArea area, byte level)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(dst);
        ArgumentNullException.ThrowIfNull(area);

        System.Diagnostics.Debug.Assert(level <= 0x03);

        ObjectLayerType layerType = (ObjectLayerType)level;
        Point mp = MapIndex.GetPoint(tile.Index);

        // Some object parts must be rendered after the main object on the tile (flags).
        List<ObjectPart> postRenderingParts = [];

        foreach (ObjectPart part in tile.GroundObjectParts)
        {
            if (part.LayerType != layerType)
            {
                continue;
            }

            if (isPuzzleDraw && Mp2.IsHiddenForPuzzle(tile.GetGround(), part.IcnType, part.IcnIndex))
            {
                continue;
            }

            if (part.IcnType == Mp2ObjectIcnType.Flag32)
            {
                // Based on logically thinking it is impossible to have more than 16 flags on a single tile.
                System.Diagnostics.Debug.Assert(postRenderingParts.Count < 16);

                postRenderingParts.Add(part);
                continue;
            }

            RenderObjectPart(dst, area, mp, part);
        }

        ObjectPart mainPart = tile.MainObjectPart;
        if (mainPart.IcnType != Mp2ObjectIcnType.Unknown
            && mainPart.LayerType == layerType
            && (!isPuzzleDraw || !Mp2.IsHiddenForPuzzle(tile.GetGround(), mainPart.IcnType, mainPart.IcnIndex)))
        {
            RenderMainObject(dst, area, mp, tile);
        }

        foreach (ObjectPart part in postRenderingParts)
        {
            RenderObjectPart(dst, area, mp, part);
        }
    }

    /// <summary><c>Maps::drawByObjectIcnType( tile, output, area, objectIcnType )</c> (maps_tiles_render.cpp:981-1000).</summary>
    public static void DrawByObjectIcnType(Tile tile, Sprite output, GameArea area, Mp2ObjectIcnType objectIcnType)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(area);

        Point tileOffset = MapIndex.GetPoint(tile.Index);

        foreach (ObjectPart part in tile.GroundObjectParts)
        {
            if (part.IcnType == objectIcnType)
            {
                RenderObjectPart(output, area, tileOffset, part);
            }
        }

        if (tile.MainObjectPart.IcnType == objectIcnType)
        {
            RenderMainObject(output, area, tileOffset, tile);
        }

        foreach (ObjectPart part in tile.TopObjectParts)
        {
            if (part.IcnType == objectIcnType)
            {
                RenderObjectPart(output, area, tileOffset, part);
            }
        }
    }

    /// <summary><c>Maps::getTileSurface( tile )</c> (maps_tiles_render.cpp:1323-1326).</summary>
    public static Sprite GetTileSurface(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return GameAssets.GetTileImage(TilFiles.Ground32, tile.TerrainImageIndex, tile.TerrainFlags & 0x3);
    }
}
