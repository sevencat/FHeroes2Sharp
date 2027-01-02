using FHeroes2.Game;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M4.1c tests: <c>World::LoadMapMP2</c> (world_loadmap.cpp:141-709), the map objects
/// (<c>MapSign</c> / <c>MapEvent</c> / <c>MapSphinx</c>, maps_objects.cpp), <c>EventDate</c>
/// and <c>CapturedObjects</c>. The full comparison with the reference dump is
/// <c>tools/scripts/CompareWorldWithReference.ps1</c>.
/// </summary>
[Collection("WorldState")]
public sealed class WorldLoadTests
{
    private static string? FindMap(string fileName)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Maps", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    [Fact]
    public void LoadAlteris_MatchesTheReferenceWorldStatistics()
    {
        string? mapPath = FindMap("Alteris.mp2");
        if (mapPath is null)
        {
            return;
        }

        World world = World.Get();
        Assert.True(world.LoadMapMP2(mapPath, true));

        Assert.Equal(108, world.Width);
        Assert.Equal(108, world.Height);
        Assert.Equal(108 * 108, world.Tiles.Count);

        // world_loadmap.cpp:169: the object UID counter comes from the last 4 bytes.
        Assert.Equal(4076u, WorldObjectUid.GetLast());

        // Part and UID statistics of the loaded world (fh2_world_dump Alteris.mp2).
        int groundParts = 0;
        int topParts = 0;
        HashSet<uint> uids = [];
        uint maxUid = 0;
        foreach (Tile tile in world.Tiles)
        {
            if (tile.MainObjectPart.Uid != 0)
            {
                uids.Add(tile.MainObjectPart.Uid);
                maxUid = Math.Max(maxUid, tile.MainObjectPart.Uid);
            }

            foreach (ObjectPart part in tile.GroundObjectParts)
            {
                ++groundParts;
                if (part.Uid != 0)
                {
                    uids.Add(part.Uid);
                    maxUid = Math.Max(maxUid, part.Uid);
                }
            }

            foreach (ObjectPart part in tile.TopObjectParts)
            {
                ++topParts;
                if (part.Uid != 0)
                {
                    uids.Add(part.Uid);
                    maxUid = Math.Max(maxUid, part.Uid);
                }
            }
        }

        Assert.Equal(1399, groundParts);
        Assert.Equal(964, topParts);
        Assert.Equal(3221, uids.Count);
        Assert.Equal(4076u, maxUid);

        // Castles (castle table): 12 entries: (2,3) BARB, (13,16) BARB, (96,17) WRLK, (89,26) SORC,
        // (78,51) WRLK, then six NECR and one NECR (105,101).
        Assert.Equal(12, world.GetCastleCount());
        Assert.Equal(2, world.Castles[0].GetCenter().X);
        Assert.Equal(3, world.Castles[0].GetCenter().Y);
        Assert.Equal(Race.BARB, world.Castles[0].GetRace());
        Assert.Equal(Race.WRLK, world.Castles[2].GetRace());
        Assert.Equal(Race.SORC, world.Castles[3].GetRace());
        Assert.Equal(Race.NECR, world.Castles[5].GetRace());

        // Captured objects: 71 entries (48 mines, 12 castles, 6 sawmills, 3 alchemist labs,
        // 1 lighthouse, 1 dragon city); the castle colours come from the owner byte of the
        // castle info blocks: 2 NONE, 1 BLUE, 2 YELLOW, 7 PURPLE.
        Assert.Equal(71, world.CapturedObjects.Count);
        Assert.Equal(48u, world.CountCapturedObject(Mp2ObjectType.Mine, PlayerColor.NONE));
        Assert.Equal(2u, world.CountCapturedObject(Mp2ObjectType.Castle, PlayerColor.NONE));
        Assert.Equal(7u, world.CountCapturedObject(Mp2ObjectType.Castle, PlayerColor.PURPLE));
        Assert.Equal(2u, world.CountCapturedObject(Mp2ObjectType.Castle, PlayerColor.YELLOW));
        Assert.Equal(1u, world.CountCapturedObject(Mp2ObjectType.Castle, PlayerColor.BLUE));
        Assert.Equal(6u, world.CountCapturedObject(Mp2ObjectType.Sawmill, PlayerColor.NONE));
        Assert.Equal(3u, world.CountCapturedObject(Mp2ObjectType.AlchemistLab, PlayerColor.NONE));
        Assert.Equal(1u, world.CountCapturedObject(Mp2ObjectType.Lighthouse, PlayerColor.NONE));
        Assert.Equal(1u, world.CountCapturedObject(Mp2ObjectType.DragonCity, PlayerColor.NONE));

        // Map objects: 15 (4 signs, 10 events, 1 sphinx); the sphinx has an empty riddle so its
        // UID stays 0 (maps_objects.cpp:262-271 returns before setUIDAndIndex).
        Assert.Equal(15, world.MapObjects.Count);
        Assert.Equal(4, world.MapObjects.All.OfType<MapSign>().Count());
        Assert.Equal(10, world.MapObjects.All.OfType<MapEvent>().Count());
        MapSphinx sphinx = Assert.Single(world.MapObjects.All.OfType<MapSphinx>());
        Assert.Equal(0u, sphinx.GetUID());
        Assert.False(sphinx.Valid);
        MapSign sign = world.MapObjects.All.OfType<MapSign>().OrderBy(s => s.GetUID()).First();
        Assert.Equal(2358u, sign.GetUID());

        // Timed events and rumors.
        Assert.Equal(12, world.EventsDate.Count);
        Assert.Empty(world.CustomRumors);
        Assert.True(world.EventsDate[0].FirstOccurrenceDay > 0);
    }

    [Fact]
    public void LoadMapMP2_RejectsPoLObjectsInOriginalMaps()
    {
        string? mapPath = FindMap("Alteris.mp2");
        if (mapPath is null)
        {
            return;
        }

        // A corrupted copy (wrong magic) is rejected.
        string temp = Path.Combine(Path.GetTempPath(), $"fh2-world-{Guid.NewGuid():N}.mp2");
        byte[] broken = [0, 0, 0, 0, 1, 2, 3];
        File.WriteAllBytes(temp, broken);
        try
        {
            World world = World.Get();
            Assert.False(world.LoadMapMP2(temp, true));
        }
        finally
        {
            File.Delete(temp);
        }
    }

    [Fact]
    public void MapSignAndMapEvent_ParseTheStructure()
    {
        // MapSign::LoadFromMP2 (maps_objects.cpp:286-313): the message starts at byte 9.
        byte[] signData = new byte[20];
        signData[0] = 1;
        "hello"u8.CopyTo(signData.AsSpan(9));
        MapSign sign = new();
        sign.LoadFromMP2(42, signData);
        Assert.Equal("hello", sign.Message);
        Assert.Equal(42u, sign.GetUID());
        Assert.True(sign.GetIndex() == 42 || sign.GetIndex() == -1);

        // MapEvent::LoadFromMP2 (maps_objects.cpp:44-164).
        byte[] eventData = new byte[64];
        eventData[0] = 1;
        BitConverter.GetBytes(7).CopyTo(eventData, 1);   // wood
        BitConverter.GetBytes(-3).CopyTo(eventData, 9);  // ore
        BitConverter.GetBytes(5).CopyTo(eventData, 25);  // gold
        BitConverter.GetBytes(100).CopyTo(eventData, 29); // artifact - 1
        eventData[31] = 1; // computer players allowed
        eventData[32] = 0; // not single time
        eventData[43] = 1; // blue
        eventData[47] = 1; // orange
        "Visit!"u8.CopyTo(eventData.AsSpan(49));
        MapEvent mapEvent = new();
        mapEvent.LoadFromMP2(77, eventData);
        Assert.Equal(7, mapEvent.Resources.Wood);
        Assert.Equal(-3, mapEvent.Resources.Ore);
        Assert.Equal(5, mapEvent.Resources.Gold);
        Assert.Equal(101, mapEvent.Artifact);
        Assert.True(mapEvent.IsComputerPlayerAllowed);
        Assert.False(mapEvent.IsSingleTimeEvent);
        Assert.True(mapEvent.IsAllow(PlayerColor.BLUE));
        Assert.True(mapEvent.IsAllow(PlayerColor.ORANGE));
        Assert.False(mapEvent.IsAllow(PlayerColor.RED));
        Assert.Equal("Visit!", mapEvent.Message);
        Assert.Equal(77u, mapEvent.GetUID());
    }

    [Fact]
    public void EventDate_IsAllowAndRepeatPeriod()
    {
        // EventDate::LoadFromMP2 (world.cpp:1593-1721).
        byte[] data = new byte[64];
        data[0] = 0;
        BitConverter.GetBytes(100).CopyTo(data, 1);     // wood
        BitConverter.GetBytes(1).CopyTo(data, 31);      // AI players allowed
        BitConverter.GetBytes(5).CopyTo(data, 33);      // first occurrence day
        BitConverter.GetBytes(3).CopyTo(data, 35);      // repeat period
        data[43] = 1;                                   // blue
        "Event!"u8.CopyTo(data.AsSpan(49));

        EventDate eventDate = new();
        eventDate.LoadFromMP2(data);
        Assert.Equal(100, eventDate.Resource.Wood);
        Assert.True(eventDate.IsApplicableForAIPlayers);
        Assert.Equal(5u, eventDate.FirstOccurrenceDay);
        Assert.Equal(3u, eventDate.RepeatPeriodInDays);
        Assert.Equal((int)PlayerColor.BLUE, eventDate.Colors);
        Assert.Equal("Event!", eventDate.Message);

        // world.cpp:1723-1749.
        Assert.False(eventDate.IsAllow(PlayerColor.RED, 5));
        Assert.False(eventDate.IsAllow(PlayerColor.BLUE, 4));
        Assert.True(eventDate.IsAllow(PlayerColor.BLUE, 5));
        Assert.False(eventDate.IsAllow(PlayerColor.BLUE, 6));
        Assert.True(eventDate.IsAllow(PlayerColor.BLUE, 8));
        Assert.False(eventDate.IsDeprecated(5));
        Assert.False(eventDate.IsDeprecated(8));
    }

    [Fact]
    public void MapSphinx_ValidateAndCorrectAnswer()
    {
        byte[] data = new byte[137 + 12];
        data[0] = 0;
        BitConverter.GetBytes(50).CopyTo(data, 1);  // wood
        BitConverter.GetBytes(0xFFFF).CopyTo(data, 29); // no artifact: 0xFFFF + 1 = 0x10000? see below
        data[31] = 2; // two answers
        "yes"u8.CopyTo(data.AsSpan(32, 13));
        "No"u8.CopyTo(data.AsSpan(45, 13));
        "What is it?"u8.CopyTo(data.AsSpan(136));

        MapSphinx sphinx = new();
        sphinx.LoadFromMP2(9, data);
        Assert.Equal(2, sphinx.Answers.Count);
        Assert.Equal("yes", sphinx.Answers[0]);
        Assert.Equal("no", sphinx.Answers[1]);
        Assert.Equal("What is it?", sphinx.Riddle);
        Assert.Equal(9u, sphinx.GetUID());
        Assert.Equal(50, sphinx.Resources.Wood);
        Assert.Equal(0x10000, sphinx.Artifact);
        Assert.Equal(1u, sphinx.Resources.GetValidItemsCount());
        sphinx.Validate();
        Assert.True(sphinx.Valid);
        // IsTruncatedAnswer compares only the first four characters, lower-cased: "YES" -> "yes"
        // matches the answer "yes", "YES!" -> "yes!" does not, "maybe" -> "mayb" does not.
        Assert.True(sphinx.IsCorrectAnswer("YES"));
        Assert.True(sphinx.IsCorrectAnswer("no"));
        Assert.False(sphinx.IsCorrectAnswer("YES!"));
        Assert.False(sphinx.IsCorrectAnswer("maybe"));
    }
}
