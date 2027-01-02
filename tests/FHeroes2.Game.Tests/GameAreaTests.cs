using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Interface;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.3a tests for the ported geometry and drawing primitives of
/// <c>Interface::GameArea</c> (interface_gamearea.cpp:328-406, 837-863, 1169-1221, 1223-1255).
/// </summary>
[Collection("WorldState")]
public sealed class GameAreaTests
{
    private sealed class TestHost : IGameAreaHost
    {
        public bool IsEditor() => false;
    }

    private static World PrepareWorld(int size)
    {
        World world = World.Get();
        world.GenerateUninitializedMap(size);
        return world;
    }

    private static void SetSyntheticPalette()
    {
        byte[] rawPalette = new byte[768];
        for (int i = 0; i < 256; ++i)
        {
            rawPalette[(i * 3) + 0] = (byte)(i & 63);
            rawPalette[(i * 3) + 1] = (byte)((i >> 2) & 63);
            rawPalette[(i * 3) + 2] = (byte)((i * 5) & 63);
        }

        ImageOps.SetRgbGamePalette(rawPalette);
    }

    [Fact]
    public void Generate_MatchesTheReferenceViewportFor640x480()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(36);
            GameArea area = new(new TestHost());

            // interface_gamearea.cpp:334-343 and 345-372 with a 640x480 screen and borders.
            area.Generate(new Size(640, 480), false);

            // windowROI = (16, 16, 448, 448); visible tile count = (15, 15).
            Assert.Equal(new Rect(16, 16, 448, 448), area.GetROI());
            Assert.Equal(new Rect(11, 11, 15, 15), area.GetVisibleTileROI());

            // Center is set to tile (18, 18) of the 36x36 map: top-left offset (368, 368).
            Assert.Equal(new Point(592, 592), area.GetCurrentCenterInPixels());
            Assert.Equal(new Point(224, 224), area.GetRelativeTilePosition(new Point(18, 18)));
            Assert.Equal(666, area.GetValidTileIdFromPoint(new Point(224, 224)));
            Assert.Equal(-1, area.GetValidTileIdFromPoint(new Point(-400, -400)));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void SetCenterInPixels_ClampsToTheWorldBounds()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(36);
            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 448, 448);

            // World 1152x1152: min offset = -(448/2)-16 = -240, max = 1152-224 = 928.
            area.SetCenterInPixels(new Point(-1000, -1000));
            Point topLeftAtMin = area.GetInternalPosition(new Point(0, 0));
            Assert.Equal(new Point(-240, -240), topLeftAtMin);
            // Start tile of a top-left offset of -240: (-240 - 32 - 1) / 32 = -8 (C++ truncation).
            Assert.Equal(new Rect(-8, -8, 15, 15), area.GetVisibleTileROI());

            area.SetCenterInPixels(new Point(100000, 100000));
            Point topLeftAtMax = area.GetInternalPosition(new Point(0, 0));
            Assert.Equal(new Point(928, 928), topLeftAtMax);

            // ShiftCenter moves by the requested delta within the same limits.
            area.SetCenterInPixels(new Point(592, 592));
            area.ShiftCenter(new Point(32, -32));
            Assert.Equal(new Point(368 + 32, 368 - 32), area.GetInternalPosition(Point.Zero));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void DrawTile_CopiesTheVisiblePartOfATile()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(36);
            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 64, 64);

            // Tile (18, 18) is at (16, 16); tile (17, 17) is at (-16, -16) and only its
            // bottom-right 16x16 part is visible (interface_gamearea.cpp:398-406).
            Sprite tile = new(32, 32);
            tile.DisableTransformLayer();
            for (int y = 0; y < 32; ++y)
            {
                for (int x = 0; x < 32; ++x)
                {
                    tile.Image[x, y] = (byte)((x + (y * 32)) & 0xFF);
                }
            }

            Sprite dst = new(64, 64);
            dst.DisableTransformLayer();

            area.DrawTile(dst, tile, new Point(17, 17));

            // The visible part starts at source (16, 16) and lands on destination (0, 0).
            Assert.Equal(tile.Image[16, 16], dst.Image[0, 0]);
            Assert.Equal(tile.Image[31, 31], dst.Image[15, 15]);
            Assert.Equal((byte)0, dst.Image[16, 0]);
            Assert.Equal((byte)0, dst.Image[0, 16]);

            area.DrawTile(dst, tile, new Point(18, 18));
            Assert.Equal(tile.Image[0, 0], dst.Image[16, 16]);
            Assert.Equal(tile.Image[31, 31], dst.Image[47, 47]);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void BlitOnTile_UsesTheSourceRegionAndClipping()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            SetSyntheticPalette();
            PrepareWorld(36);
            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 64, 64);

            Sprite src = new(32, 32);
            src.DisableTransformLayer();
            for (int y = 0; y < 32; ++y)
            {
                for (int x = 0; x < 32; ++x)
                {
                    src.Image[x, y] = (byte)((x * 2) + (y * 3));
                }
            }

            Sprite dst = new(64, 64);
            dst.DisableTransformLayer();

            // interface_gamearea.cpp:386-396: region (4,4,8,8) goes to tile (18,18) at (16,16).
            area.BlitOnTile(dst, src, new Rect(4, 4, 8, 8), 0, 0, new Point(18, 18), false, 255);
            Assert.Equal(src.Image[4, 4], dst.Image[16, 16]);
            Assert.Equal(src.Image[11, 11], dst.Image[23, 23]);
            Assert.Equal((byte)0, dst.Image[24, 16]);

            // Clipped blit: tile (17,17) is at (-16,-16); an offset of (0,0) with a 32x32
            // source overlaps the window from (0,0) to (16,16), taking source (16,16) onwards
            // (interface_gamearea.cpp:374-384).
            Sprite clipped = new(64, 64);
            clipped.DisableTransformLayer();
            area.BlitOnTile(clipped, src, 0, 0, new Point(17, 17), false, 255);
            Assert.Equal(src.Image[16, 16], clipped.Image[0, 0]);
            Assert.Equal(src.Image[31, 31], clipped.Image[15, 15]);
            Assert.Equal((byte)0, clipped.Image[16, 16]);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void RenderTileAreaSelect_DrawsTheColoredBorder()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(36);
            GameArea area = new(new TestHost());
            area.SetAreaPosition(0, 0, 64, 64);

            Sprite dst = new(64, 64);
            dst.DisableTransformLayer();

            // Tiles (18,18) -> (16,16) and (19,18) -> (48,16): image ROI (16,16,64,32)
            // clipped to the window (16,16,48,32) (interface_gamearea.cpp:837-863).
            area.RenderTileAreaSelect(dst, 18 + (18 * 36), 19 + (18 * 36), true);

            const byte actionColor = 115;
            Assert.Equal(actionColor, dst.Image[16, 16]);
            Assert.Equal(actionColor, dst.Image[63, 16]);
            Assert.Equal(actionColor, dst.Image[16, 47]);
            Assert.Equal(actionColor, dst.Image[63, 47]);
            Assert.Equal(actionColor, dst.Image[17, 30]);
            Assert.Equal(actionColor, dst.Image[62, 30]);
            Assert.Equal((byte)0, dst.Image[30, 30]);
            Assert.Equal((byte)0, dst.Image[0, 0]);

            Sprite nonAction = new(64, 64);
            nonAction.DisableTransformLayer();
            area.RenderTileAreaSelect(nonAction, 18 + (18 * 36), 19 + (18 * 36), false);
            Assert.Equal((byte)181, nonAction.Image[16, 16]);

            // Invalid tiles do nothing.
            Sprite untouched = new(64, 64);
            untouched.DisableTransformLayer();
            area.RenderTileAreaSelect(untouched, -1, 100, true);
            Assert.Equal((byte)0, untouched.Image[16, 16]);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void ObjectAnimationInfo_FadesAndUpdatesTheAlphaQuery()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(8);
            GameArea area = new(new TestHost());

            ObjectFadingInInfo fadeIn = new(77, 10, Mp2ObjectType.Mine);
            Assert.Equal((byte)0, fadeIn.AlphaValue); // interface_gamearea.h:121-124
            Assert.False(fadeIn.IsAnimationCompleted());
            area.AddObjectAnimationInfo(fadeIn);

            Assert.Equal((byte)0, area.GetObjectAlphaValue((uint)77));
            Assert.Equal((byte)0, area.GetObjectAlphaValue(10, Mp2ObjectType.Mine));
            Assert.Equal((byte)255, area.GetObjectAlphaValue(10, Mp2ObjectType.Castle));
            Assert.Equal((byte)255, area.GetObjectAlphaValue((uint)78));

            // Fading in in steps of 20 (interface_gamearea.h:123-134): 0,20,...,240,255.
            for (int i = 1; i <= 12; ++i)
            {
                area.UpdateObjectAnimationInfo();
                Assert.Equal((byte)(i * 20), fadeIn.AlphaValue);
                Assert.Equal((byte)(i * 20), area.GetObjectAlphaValue((uint)77));
            }

            area.UpdateObjectAnimationInfo();
            Assert.Equal((byte)255, fadeIn.AlphaValue);
            Assert.True(fadeIn.IsAnimationCompleted());

            // Completed animations are removed from the list (interface_gamearea.cpp:1223-1233).
            area.UpdateObjectAnimationInfo();
            Assert.Equal((byte)255, area.GetObjectAlphaValue((uint)77));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void ObjectFadingOutInfo_StepsDownAndCompletes()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            world.GetTile(0).SetMainObjectType(Mp2ObjectType.Mine);
            GameArea area = new(new TestHost());

            ObjectFadingOutInfo fadeOut = new(5, 0, Mp2ObjectType.Mine);
            Assert.Equal((byte)255, fadeOut.AlphaValue);
            Assert.False(fadeOut.IsAnimationCompleted());
            area.AddObjectAnimationInfo(fadeOut);

            // interface_gamearea.h:99-107: 255, 235, ..., 15 -> 0.
            for (int i = 1; i <= 12; ++i)
            {
                Assert.False(fadeOut.Update());
                Assert.Equal((byte)(255 - (i * 20)), fadeOut.AlphaValue);
            }

            Assert.True(fadeOut.Update());
            Assert.Equal((byte)0, fadeOut.AlphaValue);
            Assert.True(fadeOut.IsAnimationCompleted());
            Assert.Equal((byte)0, area.GetObjectAlphaValue((uint)5));

            area.UpdateObjectAnimationInfo();
            Assert.Equal((byte)255, area.GetObjectAlphaValue((uint)5));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }
}
