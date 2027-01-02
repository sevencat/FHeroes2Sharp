using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Core;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Interface;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.3c tests for the tile-unfit dynamic sprite generators of
/// <c>maps_tiles_render.cpp</c> (monster, boat, mine guardian, hero, flag, shadow, froth and
/// editor hero rendering info at lines 292-624 and 1002-1321).
/// </summary>
[Collection("WorldState")]
public sealed class MapsTilesRenderDynamicTests
{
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

    private static List<ObjectRenderingInfo> ExpectedDivided(
        IcnAssets assets,
        string icnId,
        uint icnIndex,
        Point spriteOffset,
        bool isFlipped)
    {
        Sprite sprite = assets.GetImage(icnId, (int)icnIndex);
        List<Point> squareIds = [];
        List<ImageOps.DividedImageInfo> imageInfos = [];
        ImageOps.DivideImageBySquares(spriteOffset, sprite, UiConstants.TileWidthPx, squareIds, imageInfos);

        List<ObjectRenderingInfo> result = new(squareIds.Count);
        for (int i = 0; i < squareIds.Count; ++i)
        {
            result.Add(new ObjectRenderingInfo(
                squareIds[i],
                imageInfos[i].ImageOffset,
                imageInfos[i].Area,
                icnId,
                icnIndex,
                isFlipped,
                255));
        }

        return result;
    }

    private static void AssertRenderingInfoEqual(IReadOnlyList<ObjectRenderingInfo> expected, IReadOnlyList<ObjectRenderingInfo> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; ++i)
        {
            Assert.Equal(expected[i].TileOffset, actual[i].TileOffset);
            Assert.Equal(expected[i].ImageOffset, actual[i].ImageOffset);
            Assert.Equal(expected[i].Area, actual[i].Area);
            Assert.Equal(expected[i].IcnId, actual[i].IcnId);
            Assert.Equal(expected[i].IcnIndex, actual[i].IcnIndex);
            Assert.Equal(expected[i].IsFlipped, actual[i].IsFlipped);
            Assert.Equal(expected[i].AlphaValue, actual[i].AlphaValue);
        }
    }

    [Fact]
    public void GetMonsterSpritesPerTile_AndShadow_UseMiniMonsterSprites()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            Tile tile = world.GetTile(4, 4);
            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 7, Mp2ObjectIcnType.Mons32, (byte)(Monster.Peasant - 1));
            tile.SetMainObjectType(Mp2ObjectType.Monster);

            // maps_tiles_render.cpp:311-332: no attacker, animation sequence at
            // (animationIndex + x * y) % 15, first = monsterSpriteIndex * 9, second = first + 1 + seq.
            byte[] sequence = [0, 0, 1, 2, 1, 0, 0, 0, 3, 4, 5, 4, 3, 0, 0];
            uint monsterSpriteIndex = new MonsterInstance(Monster.Peasant).GetSpriteIndex();
            Assert.Equal(0u, monsterSpriteIndex);
            uint first = monsterSpriteIndex * 9;
            uint second = (monsterSpriteIndex * 9) + 1 + sequence[(Game.GetAdventureMapAnimationIndex() + (4 * 4)) % 15];

            Sprite imageSprite = scope.Assets.GetImage(IcnFiles.MiniMonsterImage, (int)first);
            List<ObjectRenderingInfo> expectedImages = ExpectedDivided(
                scope.Assets,
                IcnFiles.MiniMonsterImage,
                first,
                new Point(imageSprite.OffsetX + 16, imageSprite.OffsetY + 30),
                false);
            Sprite secondarySprite = scope.Assets.GetImage(IcnFiles.MiniMonsterImage, (int)second);
            expectedImages.AddRange(ExpectedDivided(
                scope.Assets,
                IcnFiles.MiniMonsterImage,
                second,
                new Point(secondarySprite.OffsetX + 16, secondarySprite.OffsetY + 30),
                false));

            List<ObjectRenderingInfo> images = MapsTilesRender.GetMonsterSpritesPerTile(tile, false);
            AssertRenderingInfoEqual(expectedImages, images);
            Assert.NotEmpty(images);

            Sprite shadowSprite = scope.Assets.GetImage(IcnFiles.MiniMonsterShadow, (int)first);
            List<ObjectRenderingInfo> expectedShadows = ExpectedDivided(
                scope.Assets,
                IcnFiles.MiniMonsterShadow,
                first,
                new Point(shadowSprite.OffsetX + 16, shadowSprite.OffsetY + 30),
                false);
            Sprite secondaryShadow = scope.Assets.GetImage(IcnFiles.MiniMonsterShadow, (int)second);
            expectedShadows.AddRange(ExpectedDivided(
                scope.Assets,
                IcnFiles.MiniMonsterShadow,
                second,
                new Point(secondaryShadow.OffsetX + 16, secondaryShadow.OffsetY + 30),
                false));

            List<ObjectRenderingInfo> shadows = MapsTilesRender.GetMonsterShadowSpritesPerTile(tile, false);
            AssertRenderingInfoEqual(expectedShadows, shadows);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetBoatSpritesPerTile_DividesNormalAndReflectedBoats()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            Tile tile = world.GetTile(2, 2);
            tile.SetMainObjectType(Mp2ObjectType.Boat);

            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 9, Mp2ObjectIcnType.Boat32, 5);
            Sprite boat = scope.Assets.GetImage(IcnFiles.Boat32, 5);
            List<ObjectRenderingInfo> expected = ExpectedDivided(
                scope.Assets,
                IcnFiles.Boat32,
                5,
                new Point(boat.OffsetX, boat.OffsetY + UiConstants.TileWidthPx - 11),
                false);
            AssertRenderingInfoEqual(expected, MapsTilesRender.GetBoatSpritesPerTile(tile));
            Assert.NotEmpty(expected);

            // icnIndex > 128 wraps modulo 128 and the image is reflected horizontally by 1 pixel.
            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 9, Mp2ObjectIcnType.Boat32, 130);
            Sprite reflected = scope.Assets.GetImage(IcnFiles.Boat32, 2);
            List<ObjectRenderingInfo> expectedReflected = ExpectedDivided(
                scope.Assets,
                IcnFiles.Boat32,
                2,
                new Point(UiConstants.TileWidthPx + 1 - reflected.OffsetX - reflected.Width, reflected.OffsetY + UiConstants.TileWidthPx - 11),
                true);
            AssertRenderingInfoEqual(expectedReflected, MapsTilesRender.GetBoatSpritesPerTile(tile));

            // 255 falls back to frame 18 (maps_tiles_render.cpp:1093).
            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 9, Mp2ObjectIcnType.Boat32, 255);
            Sprite fallback = scope.Assets.GetImage(IcnFiles.Boat32, 18);
            List<ObjectRenderingInfo> expectedFallback = ExpectedDivided(
                scope.Assets,
                IcnFiles.Boat32,
                18,
                new Point(fallback.OffsetX, fallback.OffsetY + UiConstants.TileWidthPx - 11),
                false);
            AssertRenderingInfoEqual(expectedFallback, MapsTilesRender.GetBoatSpritesPerTile(tile));

            // Boat shadow.
            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 9, Mp2ObjectIcnType.Boat32, 5);
            Sprite boatShadow = scope.Assets.GetImage(IcnFiles.BoatShad, 5);
            List<ObjectRenderingInfo> expectedShadow = ExpectedDivided(
                scope.Assets,
                IcnFiles.BoatShad,
                5,
                new Point(boatShadow.OffsetX, UiConstants.TileWidthPx + boatShadow.OffsetY - 11),
                false);
            AssertRenderingInfoEqual(expectedShadow, MapsTilesRender.GetBoatShadowSpritesPerTile(tile));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetMineGuardianSpritesPerTile_UsesObjnXtraForGuardianSpells()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            Tile tile = world.GetTile(3, 3);
            tile.SetMainObjectType(Mp2ObjectType.Mine);

            // No guardian spell -> no sprites.
            Assert.Empty(MapsTilesRender.GetMineGuardianSpritesPerTile(tile));

            MapsTilesHelper.SetMineSpellOnTile(tile, Spell.SETFGUARDIAN);
            uint icnIndex = (uint)(Spell.SETFGUARDIAN - Spell.SETEGUARDIAN);
            Assert.Equal(2u, icnIndex);
            Sprite image = scope.Assets.GetImage("OBJNXTRA.ICN", (int)icnIndex);
            List<ObjectRenderingInfo> expected = ExpectedDivided(
                scope.Assets,
                "OBJNXTRA.ICN",
                icnIndex,
                new Point(image.OffsetX, image.OffsetY),
                false);

            AssertRenderingInfoEqual(expected, MapsTilesRender.GetMineGuardianSpritesPerTile(tile));
            Assert.NotEmpty(expected);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetEditorHeroSpritesPerTile_UsesMiniHeroWithFixedOffset()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            World world = PrepareWorld(8);
            Tile tile = world.GetTile(1, 1);
            tile.MainObjectPart = new ObjectPart(ObjectLayerType.ObjectLayer, 3, Mp2ObjectIcnType.MiniHero, 3);
            tile.SetMainObjectType(Mp2ObjectType.Hero);

            List<ObjectRenderingInfo> expected = ExpectedDivided(
                scope.Assets,
                IcnFiles.MiniHero,
                3,
                new Point(0, 32 - 50),
                false);
            AssertRenderingInfoEqual(expected, MapsTilesRender.GetEditorHeroSpritesPerTile(tile));
            Assert.NotEmpty(expected);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void HeroRenderingAccessors_MatchTheReferenceState()
    {
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(8);
            Heroes hero = new(Heroes.ROLAND, Race.KNGT);
            hero.SetColor(PlayerColor.BLUE);

            // heroes.h:792-794 defaults: direction RIGHT, sprite index 18.
            Assert.Equal(Direction.RIGHT, hero.GetDirection());
            Assert.Equal(18, hero.GetSpriteIndex());

            hero.SetDirection(Direction.UNKNOWN);
            Assert.Equal(Direction.RIGHT, hero.GetDirection());
            hero.SetDirection(Direction.TOP_LEFT);
            Assert.Equal(Direction.TOP_LEFT, hero.GetDirection());

            hero.SetSpriteIndex(9);
            Assert.Equal(9, hero.GetSpriteIndex());
            Assert.False(hero.IsMoveEnabled());

            // heroes_move.cpp:479-510: sprite index 11 -> frame 1 (11 % 9 = 2 -> 1), moving 4 px.
            hero.SetSpriteIndex(11);
            hero.SetOffset(new Point(2, 3));
            hero.SetDirection(Direction.RIGHT);
            Assert.Equal(new Point(6, 3), hero.GetCurrentPixelOffset());
            hero.SetDirection(Direction.TOP);
            Assert.Equal(new Point(2, -1), hero.GetCurrentPixelOffset());
            // Sprite index >= 45 means "changing direction": no pixel offset.
            hero.SetSpriteIndex(45);
            Assert.Equal(Point.Zero, hero.GetCurrentPixelOffset());

            hero.SetSpriteIndex(18);
            // frame = 18 % 9 = 0 returns the base offset unchanged (heroes_move.cpp:488-491).
            Assert.Equal(new Point(2, 3), hero.GetCurrentPixelOffset());

            hero.SetAttackedMonsterTileIndex(42);
            Assert.Equal(42, hero.GetAttackedMonsterTileIndex());
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetHeroSpritesPerTile_DividesHeroFlagAndReflectsLeftDirections()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(8);
            Heroes hero = new(Heroes.ROLAND, Race.KNGT);
            hero.SetColor(PlayerColor.BLUE);
            hero.SetSpriteIndex(18);

            // Direction RIGHT (default), not moving: hero sprite KNGT32 #18, flag
            // B-FLAG32 with the animation frame and the sideways offset table
            // (maps_tiles_render.cpp:508-543).
            hero.SetDirection(Direction.RIGHT);
            Point[] sideOffsets =
            [
                new(0, 0), new(-1, 0), new(0, 0), new(1, 0), new(1, -1), new(2, -1), new(1, 0), new(0, 0), new(1, 0),
            ];
            Point offset = new(0, -1);
            Sprite heroSprite = scope.Assets.GetImage(IcnFiles.Kngt32, 18);
            List<ObjectRenderingInfo> expected = ExpectedDivided(
                scope.Assets,
                IcnFiles.Kngt32,
                18,
                new Point(offset.X + heroSprite.OffsetX, offset.Y + heroSprite.OffsetY + 32),
                false);

            int flagFrameId = (int)Game.GetAdventureMapAnimationIndex();
            Point flagOffset = sideOffsets[flagFrameId % Heroes.HeroFrameCountPerTile];
            uint flagIndex = (uint)(18 + (flagFrameId % Heroes.HeroFrameCountPerTile));
            Sprite flagSprite = scope.Assets.GetImage(IcnFiles.BFlag32, (int)flagIndex);
            expected.AddRange(ExpectedDivided(
                scope.Assets,
                IcnFiles.BFlag32,
                flagIndex,
                new Point(
                    offset.X + flagSprite.OffsetX + flagOffset.X,
                    offset.Y + flagSprite.OffsetY + flagOffset.Y + 32),
                false));

            AssertRenderingInfoEqual(expected, MapsTilesRender.GetHeroSpritesPerTile(hero));

            // Direction LEFT needs a reflected hero sprite shifted by 1 pixel
            // (maps_tiles_render.cpp:1186-1187, 1211-1212, 1232-1235).
            hero.SetDirection(Direction.LEFT);
            Point offsetLeft = new(0, -1);
            Sprite heroSpriteLeft = scope.Assets.GetImage(IcnFiles.Kngt32, 18);
            Point heroOffsetLeft = new(
                offsetLeft.X + UiConstants.TileWidthPx + 1 - heroSpriteLeft.OffsetX - heroSpriteLeft.Width,
                offsetLeft.Y + heroSpriteLeft.OffsetY + 32);
            List<ObjectRenderingInfo> expectedLeft = ExpectedDivided(
                scope.Assets,
                IcnFiles.Kngt32,
                18,
                heroOffsetLeft,
                true);
            uint flagIndexLeft = (uint)(18 + (flagFrameId % Heroes.HeroFrameCountPerTile));
            Sprite flagSpriteLeft = scope.Assets.GetImage(IcnFiles.BFlag32, (int)flagIndexLeft);
            Point flagOffsetLeft = sideOffsets[flagFrameId % Heroes.HeroFrameCountPerTile];
            Point flagSpriteOffsetLeft = new(
                offsetLeft.X + UiConstants.TileWidthPx + 1 - flagSpriteLeft.OffsetX - flagOffsetLeft.X - flagSpriteLeft.Width,
                offsetLeft.Y + flagSpriteLeft.OffsetY + flagOffsetLeft.Y + 32);
            expectedLeft.AddRange(ExpectedDivided(
                scope.Assets,
                IcnFiles.BFlag32,
                flagIndexLeft,
                flagSpriteOffsetLeft,
                true));

            List<ObjectRenderingInfo> actualLeft = MapsTilesRender.GetHeroSpritesPerTile(hero);
            AssertRenderingInfoEqual(expectedLeft, actualLeft);
            Assert.All(actualLeft, info => Assert.True(info.IsFlipped));
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }

    [Fact]
    public void GetHeroShadowSpritesPerTile_UsesTheShiftedShadow32Sprites()
    {
        using AssetScope scope = new();
        Settings settings = Settings.Get();
        FileInfo savedMapInfo = settings.GetCurrentMapInfo();
        try
        {
            PrepareWorld(8);
            Heroes hero = new(Heroes.ROLAND, Race.KNGT);
            hero.SetColor(PlayerColor.BLUE);
            hero.SetDirection(Direction.RIGHT);
            hero.SetSpriteIndex(18);

            Sprite shadow = scope.Assets.GetImage(IcnFiles.Shadow32, 18);
            List<ObjectRenderingInfo> expected = ExpectedDivided(
                scope.Assets,
                IcnFiles.Shadow32,
                18,
                new Point(shadow.OffsetX, shadow.OffsetY + 32),
                false);

            AssertRenderingInfoEqual(expected, MapsTilesRender.GetHeroShadowSpritesPerTile(hero));
            Assert.NotEmpty(expected);
        }
        finally
        {
            settings.SetCurrentMapInfo(savedMapInfo);
        }
    }
}
