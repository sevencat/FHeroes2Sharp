using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Til;
using FHeroes2.Core;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Interface;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.3b tests for <c>maps_tiles_render.cpp</c> (maps_tiles_render.cpp:56-1000, 1323-1326)
/// against the real Heroes2.agg resources.
/// </summary>
[Collection("WorldState")]
public sealed class MapsTilesRenderTests
{
    private sealed class TestHost : IGameAreaHost
    {
        public bool IsEditor() => false;
    }

    private sealed class AssetScope : IDisposable
    {
        public AssetScope()
        {
            string? archive = FindArchive();
            Assert.NotNull(archive);
            AssetBundle? bundle = AssetBundle.OpenFromArchive(archive!);
            Assert.NotNull(bundle);
            Bundle = bundle!;
            Assets = new IcnAssets(Bundle);
            GameAssets.Current = Assets;
        }

        public AssetBundle Bundle { get; }

        public IcnAssets Assets { get; }

        public void Dispose()
        {
            GameAssets.Current = null;
            Bundle.Dispose();
        }
    }

    private static string? FindArchive()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static World PrepareWorld(int size)
    {
        World world = World.Get();
        world.GenerateUninitializedMap(size);
        for (int i = 0; i < world.Tiles.Count; ++i)
        {
            world.Tiles[i].Index = i;
        }

        return world;
    }

    private static void SetGrass(Tile tile) =>
        tile.SetTerrain(Ground.GetTerrainStartImageIndex(Ground.GRASS), 0);

    [Fact]
    public void GetTileSurface_UsesGround32TilAndTheRequestedFlipShape()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(4);
            Tile tile = world.GetTile(0, 0);
            tile.SetTerrain(Ground.GRASS_START_IMAGE_INDEX, 2);

            Sprite surface = MapsTilesRender.GetTileSurface(tile);
            Sprite expected = scope.Assets.GetTileImage(TilFiles.Ground32, Ground.GRASS_START_IMAGE_INDEX, 2);
            Assert.Equal(expected.Image.Pixels, surface.Image.Pixels);

            // Shape 2 is the horizontal flip of shape 0 (game_assets.cpp:5855-5867).
            Sprite original = scope.Assets.GetTileImage(TilFiles.Ground32, Ground.GRASS_START_IMAGE_INDEX, 0);
            Assert.Equal(32, surface.Width);
            Assert.Equal(32, surface.Height);
            for (int y = 0; y < 32; ++y)
            {
                for (int x = 0; x < 32; ++x)
                {
                    Assert.Equal(original.Image[31 - x, y], surface.Image[x, y]);
                }
            }
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void RedrawEmptyTile_DrawsStonBorderTiles()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(36);
            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 128, 128);
            area.SetCenterInPixels(Point.Zero);

            // Top-left offset is clamped to -64: relative position of tile (0,-1) is (64,32).
            Sprite dst = new(128, 128);
            dst.DisableTransformLayer();
            MapsTilesRender.RedrawEmptyTile(dst, new Point(0, -1), area);

            Sprite topTile = scope.Assets.GetTileImage(TilFiles.Ston, 20);
            Point topPos = area.GetRelativeTilePosition(new Point(0, -1));
            Assert.Equal(new Point(64, 32), topPos);
            for (int y = 0; y < 32; ++y)
            {
                for (int x = 0; x < 32; ++x)
                {
                    Assert.Equal(topTile.Image[x, y], dst.Image[topPos.X + x, topPos.Y + y]);
                }
            }

            // Left border tile (-1,0): STON index 32 + (0 % 4) = 32.
            Sprite leftDst = new(128, 128);
            leftDst.DisableTransformLayer();
            MapsTilesRender.RedrawEmptyTile(leftDst, new Point(-1, 0), area);
            Sprite leftTile = scope.Assets.GetTileImage(TilFiles.Ston, 32);
            Point leftPos = area.GetRelativeTilePosition(new Point(-1, 0));
            Assert.Equal(new Point(32, 64), leftPos);
            Assert.Equal(leftTile.Image[0, 0], leftDst.Image[leftPos.X, leftPos.Y]);
            Assert.Equal(leftTile.Image[31, 31], leftDst.Image[leftPos.X + 31, leftPos.Y + 31]);

            // Interior tile (0,0): STON index ((0 % 4) * 4) + (0 % 4) = 0.
            Sprite interiorDst = new(128, 128);
            interiorDst.DisableTransformLayer();
            MapsTilesRender.RedrawEmptyTile(interiorDst, new Point(0, 0), area);
            Sprite interiorTile = scope.Assets.GetTileImage(TilFiles.Ston, 0);
            Point interiorPos = area.GetRelativeTilePosition(new Point(0, 0));
            Assert.Equal(new Point(64, 64), interiorPos);
            Assert.Equal(interiorTile.Image[5, 7], interiorDst.Image[interiorPos.X + 5, interiorPos.Y + 7]);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void DrawFog_FullFog_DrawsTheClof32Tile()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(36);
            int tileId = 2 + (3 * 36);
            Tile tile = world.Tiles[tileId];
            tile.FogDirection = Direction.ALL;

            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 128, 128);
            area.SetCenter(new Point(2, 3));

            Sprite dst = new(128, 128);
            dst.DisableTransformLayer();
            MapsTilesRender.DrawFog(tile, dst, area);

            // maps_tiles_render.cpp:703-706: TIL::CLOF32 at ( mp.x + mp.y ) % 4 = 1.
            Sprite fogTile = scope.Assets.GetTileImage(TilFiles.Clof32, 1);
            Point pos = area.GetRelativeTilePosition(new Point(2, 3));
            Assert.Equal(new Point(48, 48), pos);
            for (int y = 0; y < 32; ++y)
            {
                for (int x = 0; x < 32; ++x)
                {
                    Assert.Equal(fogTile.Image[x, y], dst.Image[pos.X + x, pos.Y + y]);
                }
            }
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void DrawFog_PartialDirections_UseTheReferenceClop32IndexAndFlip()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(36);
            int tileId = 2 + (3 * 36); // even index, mp = (2, 3)
            Tile tile = world.Tiles[tileId];
            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 128, 128);
            area.SetCenter(new Point(2, 3));
            Point mp = new(2, 3);

            (int Direction, uint Index, bool Revert)[] cases =
            [
                (Direction.CENTER, 10, false),
                (Direction.CENTER | Direction.TOP, 6, false),
                (Direction.CENTER | Direction.RIGHT, 7, false),
                (Direction.CENTER | Direction.LEFT, 7, true),
                (Direction.CENTER | Direction.BOTTOM, 8, false),
                (Direction.TOP | Direction.CENTER | Direction.BOTTOM, 9, false),
                (Direction.LEFT | Direction.CENTER | Direction.RIGHT, 29, false),
                (Direction.ALL & ~Direction.TOP_RIGHT, 15, false),
                (Direction.ALL & ~Direction.TOP_LEFT, 15, true),
                (Direction.ALL & ~Direction.BOTTOM_RIGHT, 22, false),
                (Direction.ALL & ~Direction.BOTTOM_LEFT, 22, true),
                (Direction.ALL & ~(Direction.TOP_RIGHT | Direction.BOTTOM_RIGHT), 16, false),
                (Direction.ALL & ~(Direction.TOP_LEFT | Direction.BOTTOM_LEFT), 16, true),
                (Direction.ALL & ~(Direction.TOP_RIGHT | Direction.BOTTOM_LEFT), 17, false),
                (Direction.ALL & ~(Direction.TOP_LEFT | Direction.BOTTOM_RIGHT), 17, true),
                (Direction.ALL & ~(Direction.TOP_LEFT | Direction.TOP_RIGHT), 18, false),
                (Direction.ALL & ~(Direction.BOTTOM_LEFT | Direction.BOTTOM_RIGHT), 23, false),
                (Direction.ALL & ~Direction.TOP_RIGHT_CORNER, 13, false),
                (Direction.ALL & ~Direction.TOP_LEFT_CORNER, 13, true),
                (Direction.ALL & ~Direction.BOTTOM_RIGHT_CORNER, 14, false),
                (Direction.ALL & ~Direction.BOTTOM_LEFT_CORNER, 14, true),
                (Direction.LEFT | Direction.BOTTOM_LEFT | Direction.BOTTOM | Direction.CENTER, 11, false),
                (Direction.RIGHT | Direction.BOTTOM_RIGHT | Direction.BOTTOM | Direction.CENTER, 11, true),
                (Direction.LEFT | Direction.TOP_LEFT | Direction.TOP | Direction.CENTER, 12, false),
                (Direction.RIGHT | Direction.TOP_RIGHT | Direction.TOP | Direction.CENTER, 12, true),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.TOP_LEFT, 19, false),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.TOP_RIGHT, 19, true),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.BOTTOM_LEFT, 20, false),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP | Direction.BOTTOM_RIGHT, 20, true),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.TOP, 21, false),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.BOTTOM_LEFT, 24, false),
                (Direction.CENTER_ROW | Direction.BOTTOM | Direction.BOTTOM_RIGHT, 24, true),
                (Direction.CENTER_COL | Direction.LEFT | Direction.TOP_LEFT, 25, false),
                (Direction.CENTER_COL | Direction.RIGHT | Direction.TOP_RIGHT, 25, true),
                (Direction.CENTER_COL | Direction.BOTTOM_LEFT | Direction.LEFT, 26, false),
                (Direction.CENTER_COL | Direction.BOTTOM_RIGHT | Direction.RIGHT, 26, true),
                (Direction.CENTER_ROW | Direction.TOP_LEFT | Direction.TOP, 30, false),
                (Direction.CENTER_ROW | Direction.TOP_RIGHT | Direction.TOP, 30, true),
                (Direction.BOTTOM | Direction.LEFT | Direction.CENTER, 27, false),
                (Direction.RIGHT | Direction.BOTTOM | Direction.CENTER, 27, true),
                (Direction.LEFT | Direction.TOP | Direction.CENTER, 28, false),
                (Direction.RIGHT | Direction.TOP | Direction.CENTER, 28, true),
                (Direction.CENTER_ROW | Direction.TOP, 31, false),
                (Direction.CENTER_COL | Direction.RIGHT, 32, false),
                (Direction.CENTER_COL | Direction.LEFT, 32, true),
                (Direction.CENTER_ROW | Direction.BOTTOM, 33, false),
                (Direction.CENTER_ROW | Direction.BOTTOM_ROW, 1, false),
                (Direction.CENTER_ROW | Direction.TOP_ROW, 5, false),
                (Direction.CENTER_COL | Direction.LEFT_COL, 3, false),
                (Direction.CENTER_COL | Direction.RIGHT_COL, 3, true),
            ];

            foreach ((int direction, uint index, bool revert) in cases)
            {
                tile.FogDirection = (ushort)direction;

                Sprite expected = new(128, 128);
                expected.DisableTransformLayer();
                Sprite sprite = scope.Assets.GetImage(IcnFiles.Clop32, (int)index);
                Point pos = area.GetRelativeTilePosition(mp);
                int destX = pos.X + (revert ? UiConstants.TileWidthPx - sprite.OffsetX - sprite.Width : sprite.OffsetX);
                int destY = pos.Y + sprite.OffsetY;
                ImageOps.Blit(sprite, 0, 0, expected, destX, destY, sprite.Width, sprite.Height, revert);

                Sprite actual = new(128, 128);
                actual.DisableTransformLayer();
                MapsTilesRender.DrawFog(tile, actual, area);

                Assert.True(
                    expected.Image.Pixels.AsSpan().SequenceEqual(actual.Image.Pixels),
                    $"Fog direction 0x{direction:X3} should use CLOP32 index {index} (revert {revert}).");
            }
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void RedrawBottomLayerObjects_RespectsLayerAndDrawsRealObjects()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            Tile tile = world.GetTile(4, 4);
            SetGrass(tile);
            tile.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
            tile.Index = 4 + (4 * 8);
            tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 7, Mp2ObjectIcnType.ObjnGras, 33));
            tile.SortObjectParts();

            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 64, 64);
            area.SetCenter(new Point(4, 4));
            Point mp = new(4, 4);
            Point pos = area.GetRelativeTilePosition(mp);
            Assert.Equal(new Point(16, 16), pos);

            // SortObjectParts moves the highest non-flag part into the main object part.
            Assert.Empty(tile.GroundObjectParts);
            Assert.Equal(Mp2ObjectIcnType.ObjnGras, tile.MainObjectPart.IcnType);
            Assert.Equal((byte)33, tile.MainObjectPart.IcnIndex);

            Sprite expected = new(64, 64);
            expected.DisableTransformLayer();
            RenderObjectPartInto(expected, area, scope.Assets, mp, tile.MainObjectPart);

            Sprite actual = new(64, 64);
            actual.DisableTransformLayer();
            MapsTilesRender.RedrawBottomLayerObjects(tile, actual, false, area, (byte)ObjectLayerType.ObjectLayer);
            Assert.Equal(expected.Image.Pixels, actual.Image.Pixels);
            Assert.False(actual.Image.Pixels.AsSpan().SequenceEqual(new byte[64 * 64]));

            // A different layer does not render this part.
            Sprite otherLayer = new(64, 64);
            otherLayer.DisableTransformLayer();
            MapsTilesRender.RedrawBottomLayerObjects(tile, otherLayer, false, area, (byte)ObjectLayerType.ShadowLayer);
            Assert.True(otherLayer.Image.Pixels.AsSpan().SequenceEqual(new byte[64 * 64]));

            // drawByObjectIcnType renders only the matching ICN parts.
            Sprite matching = new(64, 64);
            matching.DisableTransformLayer();
            MapsTilesRender.DrawByObjectIcnType(tile, matching, area, Mp2ObjectIcnType.ObjnGras);
            Assert.Equal(expected.Image.Pixels, matching.Image.Pixels);

            Sprite nonMatching = new(64, 64);
            nonMatching.DisableTransformLayer();
            MapsTilesRender.DrawByObjectIcnType(tile, nonMatching, area, Mp2ObjectIcnType.MtnGras);
            Assert.True(nonMatching.Image.Pixels.AsSpan().SequenceEqual(new byte[64 * 64]));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void RedrawPassable_DrawsThePassabilityBorderForABlockedTile()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            Tile tile = world.GetTile(4, 4);
            SetGrass(tile);
            tile.Init(new Mp2TileInfo { TerrainImageIndex = Ground.GetTerrainStartImageIndex(Ground.GRASS) });
            tile.Index = 4 + (4 * 8);
            tile.PushGroundObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, 7, Mp2ObjectIcnType.ObjnGras, 33));
            tile.SortObjectParts();
            tile.SetInitialPassability();

            int expectedPassable = Direction.CENTER_ROW | Direction.BOTTOM_ROW;
            Assert.Equal((ushort)expectedPassable, tile.Passable);
            Assert.False(Mp2.IsInGameActionObject(tile.GetMainObjectType()));

            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 64, 64);
            area.SetCenter(new Point(4, 4));
            Point pos = area.GetRelativeTilePosition(new Point(4, 4));
            Assert.Equal(new Point(16, 16), pos);

            Sprite dst = new(64, 64);
            dst.DisableTransformLayer();
            MapsTilesRender.RedrawPassable(tile, dst, 0, area, false);

            // The 31x31 PassableViewSurface is blitted at the tile position:
            // TOP (not set) -> red 0xBA, BOTTOM/LEFT/RIGHT (set) -> green 90 for a non action object.
            Assert.Equal((byte)0xBA, dst.Image[pos.X + 15, pos.Y + 0]);
            Assert.Equal((byte)0xBA, dst.Image[pos.X + 0, pos.Y + 0]);
            Assert.Equal((byte)90, dst.Image[pos.X + 15, pos.Y + 30]);
            Assert.Equal((byte)90, dst.Image[pos.X + 0, pos.Y + 15]);
            Assert.Equal((byte)90, dst.Image[pos.X + 30, pos.Y + 15]);
            // Interior pixels stay transparent.
            Assert.Equal((byte)0, dst.Image[pos.X + 15, pos.Y + 15]);
            Assert.Equal((byte)0, dst.Image[0, 0]);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    private static void RenderObjectPartInto(Sprite expected, GameArea area, IcnAssets assets, Point mp, ObjectPart part)
    {
        Point pos = area.GetRelativeTilePosition(mp);
        Sprite sprite = assets.GetImage(Mp2.GetIcnFileName(part.IcnType), part.IcnIndex);
        ImageOps.Blit(sprite, 0, 0, expected, pos.X + sprite.OffsetX, pos.Y + sprite.OffsetY, sprite.Width, sprite.Height, false);

        ObjectPartInfo? objectInfo = MapObjectInfo.GetObjectPartByIcn(part.IcnType, part.IcnIndex);
        if (objectInfo is null || objectInfo.AnimationFrames == 0)
        {
            return;
        }

        uint secondaryFrameIndex = part.IcnIndex + (Game.GetAdventureMapAnimationIndex() % objectInfo.AnimationFrames) + 1;
        Sprite animationSprite = assets.GetImage(Mp2.GetIcnFileName(part.IcnType), (int)secondaryFrameIndex);
        ImageOps.Blit(
            animationSprite,
            0,
            0,
            expected,
            pos.X + animationSprite.OffsetX,
            pos.Y + animationSprite.OffsetY,
            animationSprite.Width,
            animationSprite.Height,
            false);
    }
}
