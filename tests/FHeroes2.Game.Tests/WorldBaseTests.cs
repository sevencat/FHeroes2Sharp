using FHeroes2.Core.Geometry;
using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.1a tests: the world base types (<c>world_object_uid.cpp</c>, <c>direction.h/.cpp</c>,
/// <c>ground.cpp</c>, <c>maps.cpp</c> index helpers and the <c>World</c> day/week constants).
/// </summary>
[Collection("WorldState")]
public sealed class WorldBaseTests
{
    [Fact]
    public void ObjectUidCounter_IncrementsAndCanBeRestored()
    {
        WorldObjectUid.Reset();
        Assert.Equal(0u, WorldObjectUid.GetLast());
        Assert.Equal(1u, WorldObjectUid.GetNew());
        Assert.Equal(2u, WorldObjectUid.GetNew());
        Assert.Equal(2u, WorldObjectUid.GetLast());
        WorldObjectUid.SetLast(100);
        Assert.Equal(100u, WorldObjectUid.GetLast());
        Assert.Equal(101u, WorldObjectUid.GetNew());
        WorldObjectUid.Reset();
        Assert.Equal(0u, WorldObjectUid.GetLast());
    }

    [Fact]
    public void DirectionBitsAndMacrosMatchDirectionH()
    {
        Assert.Equal(0x0001, Direction.TOP_LEFT);
        Assert.Equal(0x0002, Direction.TOP);
        Assert.Equal(0x0004, Direction.TOP_RIGHT);
        Assert.Equal(0x0008, Direction.RIGHT);
        Assert.Equal(0x0010, Direction.BOTTOM_RIGHT);
        Assert.Equal(0x0020, Direction.BOTTOM);
        Assert.Equal(0x0040, Direction.BOTTOM_LEFT);
        Assert.Equal(0x0080, Direction.LEFT);
        Assert.Equal(0x0100, Direction.CENTER);
        Assert.Equal(0x01FF, Direction.ALL);
        Assert.Equal(255, Direction.AROUND);
        Assert.Equal(Direction.TOP_LEFT | Direction.TOP | Direction.TOP_RIGHT, Direction.TOP_ROW);
        Assert.Equal([Direction.TOP_LEFT, Direction.TOP, Direction.TOP_RIGHT, Direction.RIGHT, Direction.BOTTOM_RIGHT, Direction.BOTTOM, Direction.BOTTOM_LEFT, Direction.LEFT], Direction.AllNeighboringDirections);
    }

    [Fact]
    public void DirectionString_MatchesTheReferenceOrder()
    {
        Assert.Equal("unknown", Direction.String(0));
        Assert.Equal("center", Direction.String(Direction.CENTER));
        Assert.Equal("top, right", Direction.String(Direction.TOP | Direction.RIGHT));
        Assert.Equal("center, top, top-right, right, bottom-right, bottom, bottom-left, left, top-left", Direction.String(Direction.ALL));
    }

    [Fact]
    public void DirectionHelpers_MatchTheReference()
    {
        Assert.False(Direction.IsDiagonal(Direction.TOP));
        Assert.True(Direction.IsDiagonal(Direction.TOP_LEFT));
        Assert.True(Direction.IsDiagonal(Direction.BOTTOM_RIGHT | Direction.TOP));

        Assert.Equal(Direction.BOTTOM_RIGHT, Direction.Reflect(Direction.TOP_LEFT));
        Assert.Equal(Direction.LEFT, Direction.Reflect(Direction.RIGHT));
        Assert.Equal(Direction.CENTER, Direction.Reflect(Direction.CENTER));
        Assert.Equal(Direction.UNKNOWN, Direction.Reflect(0));

        Assert.True(Direction.ShortDistanceClockWise(Direction.TOP, Direction.RIGHT));
        Assert.True(Direction.ShortDistanceClockWise(Direction.TOP, Direction.BOTTOM));
        Assert.False(Direction.ShortDistanceClockWise(Direction.TOP, Direction.TOP_LEFT));
        Assert.True(Direction.ShortDistanceClockWise(Direction.LEFT, Direction.TOP_LEFT));
        Assert.True(Direction.ShortDistanceClockWise(Direction.TOP_LEFT, Direction.BOTTOM_RIGHT));
        Assert.True(Direction.ShortDistanceClockWise(Direction.TOP_LEFT, Direction.TOP));
        Assert.False(Direction.ShortDistanceClockWise(Direction.TOP_LEFT, Direction.BOTTOM));
    }

    [Fact]
    public void GroundImageRanges_MatchGroundCpp()
    {
        Assert.Equal(0, Ground.WATER_START_IMAGE_INDEX);
        Assert.Equal(30, Ground.GRASS_START_IMAGE_INDEX);
        Assert.Equal(92, Ground.SNOW_START_IMAGE_INDEX);
        Assert.Equal(146, Ground.SWAMP_START_IMAGE_INDEX);
        Assert.Equal(208, Ground.LAVA_START_IMAGE_INDEX);
        Assert.Equal(262, Ground.DESERT_START_IMAGE_INDEX);
        Assert.Equal(321, Ground.DIRT_START_IMAGE_INDEX);
        Assert.Equal(361, Ground.WASTELAND_START_IMAGE_INDEX);
        Assert.Equal(415, Ground.BEACH_START_IMAGE_INDEX);
        Assert.Equal(432, Ground.MAX_IMAGE_INDEX);

        Assert.Equal(Ground.DESERT_START_IMAGE_INDEX, Ground.GetTerrainStartImageIndex(Ground.DESERT));
        Assert.Equal(Ground.GRASS_START_IMAGE_INDEX, Ground.GetTerrainStartImageIndex(Ground.GRASS));
        Assert.Equal(Ground.BEACH_START_IMAGE_INDEX, Ground.GetTerrainStartImageIndex(Ground.BEACH));

        Assert.Equal(Ground.WATER, Ground.GetGroundByImageIndex(0));
        Assert.Equal(Ground.WATER, Ground.GetGroundByImageIndex(29));
        Assert.Equal(Ground.GRASS, Ground.GetGroundByImageIndex(30));
        Assert.Equal(Ground.GRASS, Ground.GetGroundByImageIndex(91));
        Assert.Equal(Ground.SNOW, Ground.GetGroundByImageIndex(92));
        Assert.Equal(Ground.DIRT, Ground.GetGroundByImageIndex(321));
        Assert.Equal(Ground.BEACH, Ground.GetGroundByImageIndex(431));
        Assert.Equal(Ground.UNKNOWN, Ground.GetGroundByImageIndex(432));

        Assert.True(Ground.IsTerrainTransitionImage(5));
        Assert.False(Ground.IsTerrainTransitionImage(16));
        Assert.True(Ground.IsTerrainTransitionImage(30));
        Assert.False(Ground.IsTerrainTransitionImage(30 + 38));
        Assert.False(Ground.IsTerrainTransitionImage(415));

        Assert.False(Ground.DoesTerrainImageIndexContainEmbeddedObjects(0));
        Assert.False(Ground.DoesTerrainImageIndexContainEmbeddedObjects(30 + 45));
        Assert.True(Ground.DoesTerrainImageIndexContainEmbeddedObjects(30 + 46));
        Assert.True(Ground.DoesTerrainImageIndexContainEmbeddedObjects(321 + 24));
        Assert.False(Ground.DoesTerrainImageIndexContainEmbeddedObjects(321 + 23));
        Assert.True(Ground.DoesTerrainImageIndexContainEmbeddedObjects(415 + 8));
    }

    [Fact]
    public void MapsIndexHelpers_MatchMapsCpp()
    {
        World world = World.Get();
        int savedWidth = world.Width;
        int savedHeight = world.Height;
        try
        {
            world.Width = 36;
            world.Height = 36;

            Assert.Equal(new Point(5, 7), MapIndex.GetPoint(7 * 36 + 5));
            Assert.Equal(7 * 36 + 5, MapIndex.GetIndexFromAbsPoint(5, 7));
            Assert.Equal(7 * 36 + 5, MapIndex.GetIndexFromAbsPoint(new Point(5, 7)));
            Assert.Equal(-1, MapIndex.GetIndexFromAbsPoint(-1, 0));
            Assert.Equal(-1, MapIndex.GetIndexFromAbsPoint(0, -1));
            Assert.True(MapIndex.IsValidAbsPoint(0, 0));
            Assert.True(MapIndex.IsValidAbsPoint(35, 35));
            Assert.False(MapIndex.IsValidAbsPoint(36, 0));
            Assert.True(MapIndex.IsValidAbsIndex(0));
            Assert.True(MapIndex.IsValidAbsIndex(36 * 36 - 1));
            Assert.False(MapIndex.IsValidAbsIndex(36 * 36));

            // Neighbours of the centre tile (1, 1): 9 tiles around minus the centre.
            Assert.Equal([0, 1, 2, 36, 38, 72, 73, 74], MapIndex.GetAroundIndexes(37, 1));
            // (1,1) with distance 2 is clipped by the map border to (0..3, 0..3): 16 - 1 tiles.
            Assert.Equal(15, MapIndex.GetAroundIndexes(37, 2).Count);
            Assert.Equal(8, MapIndex.GetAroundIndexes(37, 1).Count);
            Assert.Empty(MapIndex.GetAroundIndexes(-1, 1));

            Assert.Equal(Direction.CENTER, MapIndex.GetDirection(37, 37));
            Assert.Equal(Direction.RIGHT, MapIndex.GetDirection(37, 38));
            Assert.Equal(Direction.TOP, MapIndex.GetDirection(37, 1));
            Assert.Equal(Direction.TOP_LEFT, MapIndex.GetDirection(37, 0));
            Assert.Equal(Direction.BOTTOM_RIGHT, MapIndex.GetDirection(37, 74));
            Assert.Equal(Direction.UNKNOWN, MapIndex.GetDirection(37, 75));

            Assert.Equal(38, MapIndex.GetDirectionIndex(37, Direction.RIGHT));
            Assert.Equal(1, MapIndex.GetDirectionIndex(37, Direction.TOP));
            Assert.Equal(0, MapIndex.GetDirectionIndex(37, Direction.TOP_LEFT));
            Assert.Equal(-1, MapIndex.GetDirectionIndex(37, Direction.CENTER));

            Assert.Equal(new Point(6, 7), MapIndex.GetDirectionPoint(new Point(5, 7), Direction.RIGHT));
            Assert.Equal(new Point(4, 6), MapIndex.GetDirectionPoint(new Point(5, 7), Direction.TOP_LEFT));
            Assert.Equal(new Point(5, 7), MapIndex.GetDirectionPoint(new Point(5, 7), Direction.CENTER));
            Assert.Equal(new Point(-1, 0), MapIndex.GetDirectionPoint(new Point(5, 7), 0));

            Assert.True(MapIndex.IsValidDirection(37, Direction.RIGHT));
            Assert.True(MapIndex.IsValidDirection(37, Direction.TOP));
            Assert.False(MapIndex.IsValidDirection(0, Direction.TOP));
            Assert.False(MapIndex.IsValidDirection(0, Direction.LEFT));
            Assert.False(MapIndex.IsValidDirection(35, Direction.RIGHT));
            Assert.False(MapIndex.IsValidDirection(36 * 35, Direction.BOTTOM));
            Assert.True(MapIndex.IsValidDirection(36 * 35, Direction.TOP));
        }
        finally
        {
            world.Width = savedWidth;
            world.Height = savedHeight;
        }
    }

    [Fact]
    public void WorldDayWeekConstants_MatchWorldH()
    {
        Assert.Equal(7u, World.NumOfDaysPerWeek);
        Assert.Equal(4u, World.NumOfWeeksPerMonth);
    }
}
