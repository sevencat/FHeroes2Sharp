namespace FHeroes2.Game.Audio;

/// <summary>
/// The <c>MUS::</c> music track identifiers and the external music file naming helpers
/// (fheroes2 <c>src/fheroes2/agg/mus.h:30-94</c>, <c>mus.cpp:30-209</c>).
/// </summary>
public static class Mus
{
    // MusicTrack enum values (mus.h:30-80).
    public const int UNUSED = 0;
    public const int DATATRACK = 1;
    public const int BATTLE1 = 2;
    public const int BATTLE2 = 3;
    public const int BATTLE3 = 4;
    public const int SORCERESS_CASTLE = 5;
    public const int WARLOCK_CASTLE = 6;
    public const int NECROMANCER_CASTLE = 7;
    public const int KNIGHT_CASTLE = 8;
    public const int BARBARIAN_CASTLE = 9;
    public const int WIZARD_CASTLE = 10;
    public const int LAVA = 11;
    public const int WASTELAND = 12;
    public const int DESERT = 13;
    public const int SNOW = 14;
    public const int SWAMP = 15;
    public const int OCEAN = 16;
    public const int DIRT = 17;
    public const int GRASS = 18;
    public const int LOSTGAME = 19;
    public const int NEW_WEEK = 20;
    public const int NEW_MONTH = 21;
    public const int ARCHIBALD_CAMPAIGN_SCREEN = 22;
    public const int PUZZLE = 23;
    public const int ROLAND_CAMPAIGN_SCREEN = 24;
    public const int CARAVANS = 25;
    public const int CARAVANS_2 = 26;
    public const int CARAVANS_3 = 27;
    public const int COMPUTER_TURN = 28;
    public const int BATTLEWIN = 29;
    public const int BATTLELOSE = 30;
    public const int DUNGEON = 31;
    public const int WATERSPRING = 32;
    public const int ARABIAN = 33;
    public const int HILLFORT = 34;
    public const int TREEHOUSE = 35;
    public const int DEMONCAVE = 36;
    public const int EXPERIENCE = 37;
    public const int SKILL = 38;
    public const int WATCHTOWER = 39;
    public const int XANADU = 40;
    public const int ULTIMATE_ARTIFACT = 41;
    public const int MAINMENU = 42;
    public const int VICTORY = 43;
    public const int UNKNOWN = 44;

    /// <summary><c>MUS::ExternalMusicNamingScheme</c> (mus.h:82-87).</summary>
    public enum ExternalMusicNamingScheme
    {
        MAPPED = 0,
        DOS_VERSION = 1,
        WIN_VERSION = 2,
    }

    /// <summary><c>musmap</c> (mus.cpp:39-80): the human readable track name.</summary>
    private static readonly string[] TrackNames =
    [
        "", // UNUSED
        "", // DATATRACK
        "Battle 1", // BATTLE1
        "Battle 2", // BATTLE2
        "Battle 3", // BATTLE3
        "Sorceress Castle", // SORCERESS_CASTLE
        "Warlock Castle", // WARLOCK_CASTLE
        "Necromancer Castle", // NECROMANCER_CASTLE
        "Knight Castle", // KNIGHT_CASTLE
        "Barbarian Castle", // BARBARIAN_CASTLE
        "Wizard Castle", // WIZARD_CASTLE
        "Lava Theme", // LAVA
        "Wasteland Theme", // WASTELAND
        "Desert Theme", // DESERT
        "Snow Theme", // SNOW
        "Swamp Theme", // SWAMP
        "Ocean Theme", // OCEAN
        "Dirt Theme", // DIRT
        "Grass Theme", // GRASS
        "Lost Game", // LOSTGAME
        "New Week", // NEW_WEEK
        "New Month", // NEW_MONTH
        "Archibald Campaign", // ARCHIBALD_CAMPAIGN_SCREEN
        "Map Puzzle", // PUZZLE
        "Roland Campaign", // ROLAND_CAMPAIGN_SCREEN
        "25", // CARAVANS
        "26", // CARAVANS_2
        "27", // CARAVANS_3
        "AI Turn", // COMPUTER_TURN
        "Battle Won", // BATTLEWIN
        "Battle Lost", // BATTLELOSE
        "Dungeon", // DUNGEON
        "Waterspring", // WATERSPRING
        "Arabian", // ARABIAN
        "Hillfort", // HILLFORT
        "Treehouse", // TREEHOUSE
        "Demoncave", // DEMONCAVE
        "Experience", // EXPERIENCE
        "Skill", // SKILL
        "Watchtower", // WATCHTOWER
        "Xanadu", // XANADU
        "Ultimate Artifact", // ULTIMATE_ARTIFACT
        "Main Menu", // MAINMENU
        "Scenario Victory", // VICTORY
        "UNKNOWN", // UNKNOWN
    ];

    /// <summary><c>addTrackId</c> (mus.cpp:43-50).</summary>
    private static void AddTrackId(System.Text.StringBuilder output, int musicTrackId)
    {
        if (musicTrackId < 10)
        {
            output.Append('0');
        }

        output.Append(musicTrackId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary><c>MUS::getFileName</c> (mus.cpp:82-127).</summary>
    public static string GetFileName(int musicTrackId, ExternalMusicNamingScheme namingScheme, string fileExtension)
    {
        System.Diagnostics.Debug.Assert(fileExtension is not null);

        if (musicTrackId <= UNUSED || musicTrackId > UNKNOWN)
        {
            // You are passing an invalid music track ID!
            System.Diagnostics.Debug.Assert(false);
            return string.Empty;
        }

        if (namingScheme == ExternalMusicNamingScheme.MAPPED)
        {
            System.Text.StringBuilder output = new();
            AddTrackId(output, musicTrackId);
            output.Append(' ');
            output.Append(TrackNames[musicTrackId]);
            output.Append(fileExtension);
            return output.ToString();
        }

        if (namingScheme == ExternalMusicNamingScheme.DOS_VERSION)
        {
            System.Text.StringBuilder output = new("homm2_");

            // GOG version format, data track was ignored there so 02 becomes 01.
            AddTrackId(output, musicTrackId - 1);
            output.Append(fileExtension);
            return output.ToString();
        }

        if (namingScheme == ExternalMusicNamingScheme.WIN_VERSION)
        {
            System.Text.StringBuilder output = new("Track");
            AddTrackId(output, musicTrackId);
            output.Append(fileExtension);
            return output.ToString();
        }

        // Did you add a new type of music?
        System.Diagnostics.Debug.Assert(false);
        return string.Empty;
    }

    /// <summary><c>MUS::FromGround</c> (mus.cpp:129-162).</summary>
    public static int FromGround(int groundType) => groundType switch
    {
        Maps.Ground.DESERT => DESERT,
        Maps.Ground.SNOW => SNOW,
        Maps.Ground.SWAMP => SWAMP,
        Maps.Ground.WASTELAND => WASTELAND,
        Maps.Ground.BEACH => OCEAN,
        Maps.Ground.LAVA => LAVA,
        Maps.Ground.DIRT => DIRT,
        Maps.Ground.GRASS => GRASS,
        Maps.Ground.WATER => OCEAN,
        _ => UnknownGround(groundType),
    };

    private static int UnknownGround(int groundType)
    {
        // Did you add a new ground type? Add the track for it!
        _ = groundType;
        System.Diagnostics.Debug.Assert(false);
        return UNKNOWN;
    }

    /// <summary><c>MUS::FromRace</c> (mus.cpp:164-188).</summary>
    public static int FromRace(int race) => race switch
    {
        Maps.Race.KNGT => KNIGHT_CASTLE,
        Maps.Race.BARB => BARBARIAN_CASTLE,
        Maps.Race.SORC => SORCERESS_CASTLE,
        Maps.Race.WRLK => WARLOCK_CASTLE,
        Maps.Race.WZRD => WIZARD_CASTLE,
        Maps.Race.NECR => NECROMANCER_CASTLE,
        _ => UnknownRace(race),
    };

    private static int UnknownRace(int race)
    {
        // Did you add a new race? Add an appropriate music theme for it!
        _ = race;
        System.Diagnostics.Debug.Assert(false);
        return UNKNOWN;
    }

    /// <summary><c>MUS::GetBattleRandom</c> (mus.cpp:190-209).</summary>
    public static int GetBattleRandom() => Core.Random.Rand.Get(1, 3) switch
    {
        1 => BATTLE1,
        2 => BATTLE2,
        3 => BATTLE3,
        _ => UnknownBattle(),
    };

    private static int UnknownBattle()
    {
        // How is it even possible?
        System.Diagnostics.Debug.Assert(false);
        return UNKNOWN;
    }
}
