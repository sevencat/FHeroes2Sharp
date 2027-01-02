using FHeroes2.Assets.Icn;
using FHeroes2.Core;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;
using FHeroes2.Game.Interface;

namespace FHeroes2.Game.Maps;

/// <summary>
/// The tile-unfit dynamic object sprite generators of fheroes2
/// <c>src/fheroes2/maps/maps_tiles_render.cpp:292-624 and 1002-1321</c>: monsters, boats,
/// mine guardians, heroes, flags, shadows and water froth.
/// </summary>
public static partial class MapsTilesRender
{
    /// <summary><c>monsterImageOffset</c> (maps_tiles_render.cpp:58).</summary>
    private static readonly Point MonsterImageOffset = new(16, 30);

    private static readonly Point[] FlagOffsetTop =
    [
        new(0, 0), new(0, 2), new(0, 3), new(0, 2), new(0, 0), new(0, 1), new(0, 3), new(0, 2), new(0, 1),
    ];

    private static readonly Point[] FlagOffsetBottom =
    [
        new(0, 0), new(0, -1), new(0, -2), new(0, 0), new(0, -1), new(0, -2), new(0, -3), new(0, 0), new(0, -1),
    ];

    private static readonly Point[] FlagOffsetSideways =
    [
        new(0, 0), new(-1, 0), new(0, 0), new(1, 0), new(1, -1), new(2, -1), new(1, 0), new(0, 0), new(1, 0),
    ];

    private static readonly Point[] FlagOffsetTopSideways =
    [
        new(0, 0), new(-1, 0), new(0, 0), new(-1, -1), new(-2, -1), new(-2, 0), new(-1, 0), new(0, 0), new(1, 0),
    ];

    private static readonly Point[] FlagOffsetBottomSideways =
    [
        new(0, 0), new(-1, 0), new(0, -1), new(2, -2), new(0, -2), new(-1, -3), new(-1, -2), new(-1, -1), new(1, 0),
    ];

    private static void AppendDividedSprites(
        List<ObjectRenderingInfo> objectInfo,
        Point spriteOffset,
        Sprite sprite,
        string icnId,
        uint icnIndex,
        bool isFlipped)
    {
        List<Point> outputSquareInfo = [];
        List<ImageOps.DividedImageInfo> outputImageInfo = [];

        ImageOps.DivideImageBySquares(spriteOffset, sprite, UiConstants.TileWidthPx, outputSquareInfo, outputImageInfo);

        System.Diagnostics.Debug.Assert(outputSquareInfo.Count == outputImageInfo.Count);
        for (int i = 0; i < outputSquareInfo.Count; ++i)
        {
            objectInfo.Add(new ObjectRenderingInfo(
                outputSquareInfo[i],
                outputImageInfo[i].ImageOffset,
                outputImageInfo[i].Area,
                icnId,
                icnIndex,
                isFlipped,
                255));
        }
    }

    /// <summary><c>GetMonsterSpriteIndices</c> (maps_tiles_render.cpp:292-334).</summary>
    private static (uint First, uint Second) GetMonsterSpriteIndices(Tile tile, uint monsterIndex, bool isEditorMode)
    {
        int tileIndex = tile.Index;
        int attackerIndex = -1;

        // scan for a hero around
        if (!isEditorMode)
        {
            foreach (int idx in MapIndex.ScanAroundObject(tileIndex, Mp2ObjectType.Hero, false))
            {
                Heroes? hero = World.Get().GetTile(idx).GetHero();
                System.Diagnostics.Debug.Assert(hero is not null);

                // hero is going to attack monsters on this tile
                if (hero is not null && hero.GetAttackedMonsterTileIndex() == tileIndex)
                {
                    attackerIndex = idx;
                    break;
                }
            }
        }

        uint first = monsterIndex * 9;
        uint second = 0;

        // draw an attacking sprite if there is an attacking hero nearby
        if (attackerIndex != -1)
        {
            first += 7;

            switch (MapIndex.GetDirection(tileIndex, attackerIndex))
            {
                case Direction.TOP_LEFT:
                case Direction.LEFT:
                case Direction.BOTTOM_LEFT:
                    first += 1;
                    break;
                default:
                    break;
            }
        }
        else
        {
            Point mp = MapIndex.GetPoint(tileIndex);
            byte[] monsterAnimationSequence = MonsterAnim.GetMonsterAnimationSequence();
            uint frame = (Game.GetAdventureMapAnimationIndex() + (uint)(mp.X * mp.Y)) % (uint)monsterAnimationSequence.Length;
            second = monsterIndex * 9 + 1 + monsterAnimationSequence[frame];
        }

        return (first, second);
    }

    /// <summary><c>doesHeroImageNeedToBeReflected</c> (maps_tiles_render.cpp:336-349).</summary>
    private static bool DoesHeroImageNeedToBeReflected(int directionFrom) =>
        directionFrom is Direction.TOP_LEFT or Direction.LEFT or Direction.BOTTOM_LEFT;

    private static int HeroDirectionBaseIndex(int direction) => direction switch
    {
        Direction.TOP => 0,
        Direction.TOP_RIGHT => 9,
        Direction.RIGHT => 18,
        Direction.BOTTOM_RIGHT => 27,
        Direction.BOTTOM => 36,
        Direction.BOTTOM_LEFT => 27,
        Direction.LEFT => 18,
        Direction.TOP_LEFT => 9,
        _ => 0,
    };

    /// <summary><c>getHeroSpriteInfo</c> (maps_tiles_render.cpp:351-428).</summary>
    private static void GetHeroSpriteInfo(Heroes hero, int heroMovementIndex, bool isHeroChangingDirection, out string icnId, out uint icnIndex)
    {
        icnId = IcnFiles.Unknown;

        if (hero.IsShipMaster())
        {
            icnId = IcnFiles.Boat32;
        }
        else
        {
            int raceId = hero.GetRace();
            icnId = raceId switch
            {
                Race.KNGT => IcnFiles.Kngt32,
                Race.BARB => IcnFiles.Barb32,
                Race.SORC => IcnFiles.Sorc32,
                Race.WRLK => IcnFiles.Wrlk32,
                Race.WZRD => IcnFiles.Wzrd32,
                Race.NECR => IcnFiles.Necr32,
                _ => IcnFiles.Unknown,
            };
        }

        int icnIndexBase = 0;

        if (isHeroChangingDirection)
        {
            icnIndexBase = 45;
        }
        else
        {
            icnIndexBase = HeroDirectionBaseIndex(hero.GetDirection());
        }

        icnIndex = (uint)(icnIndexBase + (heroMovementIndex % Heroes.HeroFrameCountPerTile));
    }

    /// <summary><c>getFlagSpriteInfo</c> (maps_tiles_render.cpp:430-544).</summary>
    private static void GetFlagSpriteInfo(
        Heroes hero,
        int heroMovementIndex,
        bool isHeroChangingDirection,
        out Point flagOffset,
        out string icnId,
        out uint icnIndex)
    {
        icnId = IcnFiles.Unknown;
        bool isShipMaster = hero.IsShipMaster();

        icnId = hero.GetColor() switch
        {
            PlayerColor.BLUE => isShipMaster ? IcnFiles.BBflg32 : IcnFiles.BFlag32,
            PlayerColor.GREEN => isShipMaster ? IcnFiles.GBflg32 : IcnFiles.GFlag32,
            PlayerColor.RED => isShipMaster ? IcnFiles.RBflg32 : IcnFiles.RFlag32,
            PlayerColor.YELLOW => isShipMaster ? IcnFiles.YBflg32 : IcnFiles.YFlag32,
            PlayerColor.ORANGE => isShipMaster ? IcnFiles.OBflg32 : IcnFiles.OFlag32,
            PlayerColor.PURPLE => isShipMaster ? IcnFiles.PBflg32 : IcnFiles.PFlag32,
            _ => IcnFiles.Unknown,
        };

        int icnIndexBase = isHeroChangingDirection ? 45 : HeroDirectionBaseIndex(hero.GetDirection());
        int frameId = heroMovementIndex % Heroes.HeroFrameCountPerTile;
        icnIndex = (uint)(icnIndexBase + frameId);

        if (hero.IsMoveEnabled() || hero.IsShipMaster())
        {
            flagOffset = default;
            return;
        }

        int heroDirection = hero.GetDirection();
        flagOffset = heroDirection switch
        {
            Direction.TOP => FlagOffsetTop[frameId],
            Direction.BOTTOM => FlagOffsetBottom[frameId],
            Direction.RIGHT or Direction.LEFT => FlagOffsetSideways[frameId],
            Direction.TOP_RIGHT or Direction.TOP_LEFT => FlagOffsetTopSideways[frameId],
            Direction.BOTTOM_RIGHT or Direction.BOTTOM_LEFT => FlagOffsetBottomSideways[frameId],
            _ => default,
        };
    }

    /// <summary><c>getShadowSpriteInfo</c> (maps_tiles_render.cpp:546-584).</summary>
    private static void GetShadowSpriteInfo(Heroes hero, int heroMovementIndex, out string icnId, out uint icnIndex)
    {
        int heroDirection = hero.GetDirection();
        bool isOnBoat = hero.IsShipMaster();
        int icnIndexBase;

        switch (heroDirection)
        {
            case Direction.TOP:
                icnIndexBase = 0;
                break;
            case Direction.TOP_RIGHT:
                icnIndexBase = 9;
                break;
            case Direction.RIGHT:
                icnIndexBase = 18;
                break;
            case Direction.BOTTOM_RIGHT:
                icnIndexBase = 27;
                break;
            case Direction.BOTTOM:
                icnIndexBase = 36;
                break;
            case Direction.BOTTOM_LEFT:
                icnIndexBase = isOnBoat ? 45 : 77;
                break;
            case Direction.LEFT:
                icnIndexBase = isOnBoat ? 54 : 68;
                break;
            case Direction.TOP_LEFT:
                icnIndexBase = isOnBoat ? 63 : 59;
                break;
            default:
                icnIndexBase = 0;
                break;
        }

        icnId = isOnBoat ? IcnFiles.BoatShad : IcnFiles.Shadow32;
        icnIndex = (uint)(icnIndexBase + (heroMovementIndex % Heroes.HeroFrameCountPerTile));
    }

    /// <summary><c>getFrothSpriteInfo</c> (maps_tiles_render.cpp:586-624).</summary>
    private static void GetFrothSpriteInfo(Heroes hero, int heroMovementIndex, out string icnId, out uint icnIndex)
    {
        int icnIndexBase = HeroDirectionBaseIndex(hero.GetDirection());
        icnId = IcnFiles.Froth;
        icnIndex = (uint)(icnIndexBase + (heroMovementIndex % Heroes.HeroFrameCountPerTile));
    }

    private static List<ObjectRenderingInfo> GetMonsterSpriteInfos(Tile tile, bool isEditorMode, string icnId)
    {
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType() == Mp2ObjectType.Monster);

        int monsterId = MapsTilesHelper.GetMonsterFromTile(tile);
        MonsterInstance monster = new(monsterId);
        (uint first, uint second) = GetMonsterSpriteIndices(tile, monster.GetSpriteIndex(), isEditorMode);

        List<ObjectRenderingInfo> objectInfo = [];

        Sprite monsterSprite = GameAssets.GetImage(icnId, (int)first);
        Point monsterSpriteOffset = new(monsterSprite.OffsetX + MonsterImageOffset.X, monsterSprite.OffsetY + MonsterImageOffset.Y);
        AppendDividedSprites(objectInfo, monsterSpriteOffset, monsterSprite, icnId, first, false);

        if (second > 0)
        {
            Sprite secondaryMonsterSprite = GameAssets.GetImage(icnId, (int)second);
            Point secondaryMonsterSpriteOffset = new(
                secondaryMonsterSprite.OffsetX + MonsterImageOffset.X,
                secondaryMonsterSprite.OffsetY + MonsterImageOffset.Y);
            AppendDividedSprites(objectInfo, secondaryMonsterSpriteOffset, secondaryMonsterSprite, icnId, second, false);
        }

        return objectInfo;
    }

    /// <summary><c>Maps::getMonsterSpritesPerTile( tile, isEditorMode )</c> (maps_tiles_render.cpp:1002-1043).</summary>
    public static List<ObjectRenderingInfo> GetMonsterSpritesPerTile(Tile tile, bool isEditorMode)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return GetMonsterSpriteInfos(tile, isEditorMode, IcnFiles.MiniMonsterImage);
    }

    /// <summary><c>Maps::getMonsterShadowSpritesPerTile( tile, isEditorMode )</c> (maps_tiles_render.cpp:1045-1086).</summary>
    public static List<ObjectRenderingInfo> GetMonsterShadowSpritesPerTile(Tile tile, bool isEditorMode)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return GetMonsterSpriteInfos(tile, isEditorMode, IcnFiles.MiniMonsterShadow);
    }

    /// <summary><c>Maps::getBoatSpritesPerTile( tile )</c> (maps_tiles_render.cpp:1088-1117).</summary>
    public static List<ObjectRenderingInfo> GetBoatSpritesPerTile(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType() == Mp2ObjectType.Boat);

        uint spriteIndex = tile.MainObjectPart.IcnIndex == 255 ? 18u : tile.MainObjectPart.IcnIndex;
        bool isReflected = spriteIndex > 128;

        const string icnId = IcnFiles.Boat32;
        uint icnIndex = spriteIndex % 128;
        Sprite boatSprite = GameAssets.GetImage(icnId, (int)icnIndex);

        Point boatSpriteOffset = new(
            isReflected ? UiConstants.TileWidthPx + 1 - boatSprite.OffsetX - boatSprite.Width : boatSprite.OffsetX,
            boatSprite.OffsetY + UiConstants.TileWidthPx - 11);

        List<ObjectRenderingInfo> objectInfo = [];
        AppendDividedSprites(objectInfo, boatSpriteOffset, boatSprite, icnId, icnIndex, isReflected);
        return objectInfo;
    }

    /// <summary><c>Maps::getBoatShadowSpritesPerTile( tile )</c> (maps_tiles_render.cpp:1119-1144).</summary>
    public static List<ObjectRenderingInfo> GetBoatShadowSpritesPerTile(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType() == Mp2ObjectType.Boat);

        uint spriteIndex = tile.MainObjectPart.IcnIndex == 255 ? 18u : tile.MainObjectPart.IcnIndex;

        const string icnId = IcnFiles.BoatShad;
        uint icnIndex = spriteIndex % 128;
        Sprite boatShadowSprite = GameAssets.GetImage(icnId, (int)icnIndex);
        Point boatShadowSpriteOffset = new(boatShadowSprite.OffsetX, UiConstants.TileWidthPx + boatShadowSprite.OffsetY - 11);

        // Shadows cannot be flipped so flip flag is always false.
        List<ObjectRenderingInfo> objectInfo = [];
        AppendDividedSprites(objectInfo, boatShadowSpriteOffset, boatShadowSprite, icnId, icnIndex, false);
        return objectInfo;
    }

    /// <summary><c>Maps::getMineGuardianSpritesPerTile( tile )</c> (maps_tiles_render.cpp:1146-1182).</summary>
    public static List<ObjectRenderingInfo> GetMineGuardianSpritesPerTile(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType(false) == Mp2ObjectType.Mine);

        List<ObjectRenderingInfo> objectInfo = [];

        int spellID = MapsTilesHelper.GetMineSpellIdFromTile(tile);
        switch (spellID)
        {
            case Spell.SETEGUARDIAN:
            case Spell.SETAGUARDIAN:
            case Spell.SETFGUARDIAN:
            case Spell.SETWGUARDIAN:
                {
                    string icnId = Mp2.GetIcnFileName(Mp2ObjectIcnType.ObjnXtra);
                    uint icnIndex = (uint)(spellID - Spell.SETEGUARDIAN);
                    Sprite image = GameAssets.GetImage(icnId, (int)icnIndex);
                    AppendDividedSprites(objectInfo, new Point(image.OffsetX, image.OffsetY), image, icnId, icnIndex, false);
                    break;
                }
            default:
                break;
        }

        return objectInfo;
    }

    /// <summary><c>Maps::getHeroSpritesPerTile( hero )</c> (maps_tiles_render.cpp:1184-1264).</summary>
    public static List<ObjectRenderingInfo> GetHeroSpritesPerTile(Heroes hero)
    {
        ArgumentNullException.ThrowIfNull(hero);

        // Reflected hero sprite should be shifted by 1 pixel to right.
        bool reflect = DoesHeroImageNeedToBeReflected(hero.GetDirection());

        int flagFrameID = hero.GetSpriteIndex();
        if (!hero.IsMoveEnabled())
        {
            flagFrameID = hero.IsShipMaster() ? 0 : (int)Game.GetAdventureMapAnimationIndex();
        }

        Point offset = default;
        // Boat sprite has to be shifted so it matches other boats.
        if (hero.IsShipMaster())
        {
            offset = new Point(offset.X, offset.Y - 11);
        }
        else
        {
            offset = new Point(offset.X, offset.Y - 1);
        }

        // Apply hero offset when he moves from one tile to another.
        offset += hero.GetCurrentPixelOffset();

        List<ObjectRenderingInfo> objectInfo = [];

        GetHeroSpriteInfo(hero, hero.GetSpriteIndex(), false, out string icnId, out uint icnIndex);
        Sprite spriteHero = GameAssets.GetImage(icnId, (int)icnIndex);
        Point heroSpriteOffset = new(
            offset.X + (reflect ? UiConstants.TileWidthPx + 1 - spriteHero.OffsetX - spriteHero.Width : spriteHero.OffsetX),
            offset.Y + spriteHero.OffsetY + UiConstants.TileWidthPx);
        AppendDividedSprites(objectInfo, heroSpriteOffset, spriteHero, icnId, icnIndex, reflect);

        GetFlagSpriteInfo(hero, flagFrameID, false, out Point flagOffset, out icnId, out icnIndex);
        Sprite spriteFlag = GameAssets.GetImage(icnId, (int)icnIndex);
        Point flagSpriteOffset = new(
            offset.X + (reflect
                ? UiConstants.TileWidthPx + 1 - spriteFlag.OffsetX - flagOffset.X - spriteFlag.Width
                : spriteFlag.OffsetX + flagOffset.X),
            offset.Y + spriteFlag.OffsetY + flagOffset.Y + UiConstants.TileWidthPx);
        AppendDividedSprites(objectInfo, flagSpriteOffset, spriteFlag, icnId, icnIndex, reflect);

        if (hero.IsShipMaster() && hero.IsMoveEnabled() && hero.IsInDeepOcean())
        {
            // TODO: draw froth for all boats in deep water, not only for a moving boat.
            GetFrothSpriteInfo(hero, hero.GetSpriteIndex(), out icnId, out icnIndex);
            Sprite spriteFroth = GameAssets.GetImage(icnId, (int)icnIndex);
            Point frothSpriteOffset = new(
                offset.X + (reflect ? UiConstants.TileWidthPx - spriteFroth.OffsetX - spriteFroth.Width : spriteFroth.OffsetX),
                offset.Y + spriteFroth.OffsetY + UiConstants.TileWidthPx);
            AppendDividedSprites(objectInfo, frothSpriteOffset, spriteFroth, icnId, icnIndex, reflect);
        }

        return objectInfo;
    }

    /// <summary><c>Maps::getHeroShadowSpritesPerTile( hero )</c> (maps_tiles_render.cpp:1266-1296).</summary>
    public static List<ObjectRenderingInfo> GetHeroShadowSpritesPerTile(Heroes hero)
    {
        ArgumentNullException.ThrowIfNull(hero);

        Point offset = default;
        // Boat sprite has to be shifted so it matches other boats.
        if (hero.IsShipMaster())
        {
            offset = new Point(offset.X, offset.Y - 11);
        }

        // Apply hero offset when he moves from one tile to another.
        offset += hero.GetCurrentPixelOffset();

        GetShadowSpriteInfo(hero, hero.GetSpriteIndex(), out string icnId, out uint icnIndex);
        Sprite spriteShadow = GameAssets.GetImage(icnId, (int)icnIndex);
        Point shadowSpriteOffset = new(offset.X + spriteShadow.OffsetX, offset.Y + spriteShadow.OffsetY + UiConstants.TileWidthPx);

        List<ObjectRenderingInfo> objectInfo = [];
        AppendDividedSprites(objectInfo, shadowSpriteOffset, spriteShadow, icnId, icnIndex, false);
        return objectInfo;
    }

    /// <summary><c>Maps::getEditorHeroSpritesPerTile( tile )</c> (maps_tiles_render.cpp:1298-1321).</summary>
    public static List<ObjectRenderingInfo> GetEditorHeroSpritesPerTile(Tile tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        System.Diagnostics.Debug.Assert(tile.GetMainObjectType() == Mp2ObjectType.Hero);

        uint icnIndex = tile.MainObjectPart.IcnIndex;
        const string icnId = IcnFiles.MiniHero;

        Sprite miniHeroSprite = GameAssets.GetImage(icnId, (int)icnIndex);
        Point miniHeroSpriteOffset = new(0, 32 - 50);

        List<ObjectRenderingInfo> objectInfo = [];
        AppendDividedSprites(objectInfo, miniHeroSpriteOffset, miniHeroSprite, icnId, icnIndex, false);
        return objectInfo;
    }
}
