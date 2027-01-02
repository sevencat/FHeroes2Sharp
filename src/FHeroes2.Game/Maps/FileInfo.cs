using System.Text;
using FHeroes2.Assets;
using FHeroes2.Assets.Localization;

namespace FHeroes2.Game.Maps;

/// <summary><c>GameVersion</c> (fheroes2 <c>src/fheroes2/maps/maps_fileinfo.h:42-47</c>).</summary>
public enum GameVersion : int
{
    SUCCESSION_WARS = 0,
    PRICE_OF_LOYALTY = 1,
    RESURRECTION = 2,
}

/// <summary><c>Maps::MapSize</c> (fheroes2 <c>src/fheroes2/maps/maps.h:48-55</c>): the width in tiles of a scenario map.</summary>
public enum MapSize : int
{
    /// <summary>No size filter (all maps).</summary>
    ZERO = 0,
    SMALL = 36,
    MEDIUM = 72,
    LARGE = 108,
    XLARGE = 144,
}

/// <summary>
/// <c>Maps::FileInfo</c> (fheroes2 <c>src/fheroes2/maps/maps_fileinfo.h:55-256</c>): the map
/// metadata used by the scenario list and the new game flow. The MP2 header reader
/// (<c>readMP2Map</c>, maps_fileinfo.cpp:192-360) is ported here; the Resurrection (.fh2m) reader
/// belongs to the map format task.
/// </summary>
public sealed class FileInfo
{
    /// <summary><c>maxNumOfPlayers</c> (players.h:48).</summary>
    public const int MaxNumOfPlayers = 6;

    /// <summary><c>mapNameLength</c> (maps_fileinfo.cpp:58).</summary>
    public const int MapNameLength = 16;

    /// <summary><c>mapDescriptionLength</c> (maps_fileinfo.cpp:59).</summary>
    public const int MapDescriptionLength = 200;

    /// <summary><c>MP2::MP2_MAP_INFO_SIZE</c> (mp2.h:32): bytes of the map info header before the tile grid.</summary>
    public const int Mp2MapInfoSize = 428;

    /// <summary><c>Maps::FileInfo::VictoryCondition</c> (maps_fileinfo.h:160-168).</summary>
    public enum VictoryCondition : byte
    {
        VICTORY_DEFEAT_EVERYONE = 0,
        VICTORY_CAPTURE_TOWN = 1,
        VICTORY_KILL_HERO = 2,
        VICTORY_OBTAIN_ARTIFACT = 3,
        VICTORY_DEFEAT_OTHER_SIDE = 4,
        VICTORY_COLLECT_ENOUGH_GOLD = 5,
    }

    /// <summary><c>Maps::FileInfo::LossCondition</c> (maps_fileinfo.h:170-175).</summary>
    public enum LossCondition : byte
    {
        LOSS_EVERYTHING = 0,
        LOSS_TOWN = 1,
        LOSS_HERO = 2,
        LOSS_OUT_OF_TIME = 3,
    }

    public string Filename { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int Width { get; set; }
    public int Height { get; set; }
    public int Difficulty { get; set; }

    public byte[] Races { get; } = new byte[MaxNumOfPlayers];
    public int[] Unions { get; } = new int[MaxNumOfPlayers];

    public int KingdomColors { get; set; }
    public int ColorsAvailableForHumans { get; set; }
    public int ColorsAvailableForComp { get; set; }
    public int ColorsOfRandomRaces { get; set; }

    public int VictoryConditionType { get; set; }
    public bool CompAlsoWins { get; set; }
    public bool AllowNormalVictory { get; set; }
    public int[] VictoryConditionParams { get; } = new int[2];

    public int LossConditionType { get; set; }
    public int[] LossConditionParams { get; } = new int[2];

    public uint Timestamp { get; set; }
    public bool StartWithHeroInFirstCastle { get; set; }
    public GameVersion Version { get; set; } = GameVersion.SUCCESSION_WARS;

    public uint WorldDay { get; set; }
    public uint WorldWeek { get; set; }
    public uint WorldMonth { get; set; }

    /// <summary><c>Maps::FileInfo::ConditionWins</c> (maps_fileinfo.cpp:602-624): the <c>GameOver::WINS_*</c> mask of the victory condition.</summary>
    public uint ConditionWins()
    {
        switch ((VictoryCondition)VictoryConditionType)
        {
            case VictoryCondition.VICTORY_DEFEAT_EVERYONE:
                return GameOverConst.WINS_ALL;
            case VictoryCondition.VICTORY_CAPTURE_TOWN:
                return AllowNormalVictory ? GameOverConst.WINS_TOWN | GameOverConst.WINS_ALL : GameOverConst.WINS_TOWN;
            case VictoryCondition.VICTORY_KILL_HERO:
                return AllowNormalVictory ? GameOverConst.WINS_HERO | GameOverConst.WINS_ALL : GameOverConst.WINS_HERO;
            case VictoryCondition.VICTORY_OBTAIN_ARTIFACT:
                return AllowNormalVictory ? GameOverConst.WINS_ARTIFACT | GameOverConst.WINS_ALL : GameOverConst.WINS_ARTIFACT;
            case VictoryCondition.VICTORY_DEFEAT_OTHER_SIDE:
                return GameOverConst.WINS_SIDE;
            case VictoryCondition.VICTORY_COLLECT_ENOUGH_GOLD:
                return AllowNormalVictory ? GameOverConst.WINS_GOLD | GameOverConst.WINS_ALL : GameOverConst.WINS_GOLD;
            default:
                // This is an unsupported winning condition! Please add the logic to handle it.
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return GameOverConst.COND_NONE;
    }

    /// <summary><c>Maps::FileInfo::ConditionLoss</c> (maps_fileinfo.cpp:626-644): the <c>GameOver::LOSS_*</c> mask of the loss condition.</summary>
    public uint ConditionLoss()
    {
        switch ((LossCondition)LossConditionType)
        {
            case LossCondition.LOSS_EVERYTHING:
                return GameOverConst.LOSS_ALL;
            case LossCondition.LOSS_TOWN:
                return GameOverConst.LOSS_TOWN;
            case LossCondition.LOSS_HERO:
                return GameOverConst.LOSS_HERO;
            case LossCondition.LOSS_OUT_OF_TIME:
                return GameOverConst.LOSS_TIME;
            default:
                // This is an unsupported loss condition! Please add the logic to handle it.
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return GameOverConst.COND_NONE;
    }

    /// <summary><c>Maps::FileInfo::WinsCompAlsoWins</c> (maps_fileinfo.cpp:646-649).</summary>
    public bool WinsCompAlsoWins() => CompAlsoWins && ((GameOverConst.WINS_TOWN | GameOverConst.WINS_GOLD) & ConditionWins()) != 0;

    public SupportedLanguage MainLanguage { get; set; } = SupportedLanguage.English;
    public List<SupportedLanguage> Translations { get; } = [];
    public string CreatorNotes { get; set; } = string.Empty;

    /// <summary><c>Maps::FileInfo::Reset</c> (maps_fileinfo.cpp:144-190).</summary>
    public void Reset()
    {
        Filename = string.Empty;
        Name = string.Empty;
        Description = string.Empty;

        Width = 0;
        Height = 0;
        Difficulty = (int)DifficultyLevel.NORMAL;

        for (int i = 0; i < MaxNumOfPlayers; ++i)
        {
            Races[i] = Race.NONE;
            Unions[i] = (int)PlayerColors.IndexToColor(i);
        }

        KingdomColors = 0;
        ColorsAvailableForHumans = 0;
        ColorsAvailableForComp = 0;
        ColorsOfRandomRaces = 0;

        VictoryConditionType = (int)VictoryCondition.VICTORY_DEFEAT_EVERYONE;
        CompAlsoWins = false;
        AllowNormalVictory = false;
        Array.Clear(VictoryConditionParams);

        LossConditionType = (int)LossCondition.LOSS_EVERYTHING;
        Array.Clear(LossConditionParams);

        Timestamp = 0;

        StartWithHeroInFirstCastle = false;

        Version = GameVersion.SUCCESSION_WARS;

        WorldDay = 0;
        WorldWeek = 0;
        WorldMonth = 0;

        MainLanguage = SupportedLanguage.English;

        Translations.Clear();

        CreatorNotes = string.Empty;
    }

    /// <summary><c>AllowChangeRace</c> (maps_fileinfo.h:140-143): the colour is in the random race set.</summary>
    public bool AllowChangeRace(PlayerColor color) => (ColorsOfRandomRaces & (int)color) != 0;

    /// <summary><c>Maps::FileInfo::KingdomRace</c> (maps_fileinfo.cpp:581-599): the race of a colour.</summary>
    public int KingdomRace(PlayerColor color) => color switch
    {
        PlayerColor.BLUE => Races[0],
        PlayerColor.GREEN => Races[1],
        PlayerColor.RED => Races[2],
        PlayerColor.YELLOW => Races[3],
        PlayerColor.ORANGE => Races[4],
        PlayerColor.PURPLE => Races[5],
        _ => Race.NONE,
    };

    /// <summary><c>AllowCompHumanColors</c> (maps_fileinfo.h:88-91).</summary>
    public int AllowCompHumanColors() => ColorsAvailableForHumans & ColorsAvailableForComp;

    /// <summary><c>HumanOnlyColors</c> (maps_fileinfo.h:93-96).</summary>
    public int HumanOnlyColors() => ColorsAvailableForHumans & ~ColorsAvailableForComp;

    /// <summary><c>ComputerOnlyColors</c> (maps_fileinfo.h:98-101).</summary>
    public int ComputerOnlyColors() => ColorsAvailableForComp & ~ColorsAvailableForHumans;

    /// <summary><c>FileInfo::operator==</c> (maps_fileinfo.h:72-75): equal file names mean equal maps.</summary>
    public bool SameAs(FileInfo other) => string.Equals(Filename, other.Filename, StringComparison.Ordinal);

    /// <summary><c>getSupportedLanguage</c> (maps_fileinfo.h:148-155): only Resurrection maps carry a language.</summary>
    public SupportedLanguage? GetSupportedLanguage() => Version == GameVersion.RESURRECTION ? MainLanguage : null;

    /// <summary><c>FileInfo::FillUnions</c> (maps_fileinfo.cpp:542-559).</summary>
    private void FillUnions(int side1Colors, int side2Colors)
    {
        for (int i = 0; i < MaxNumOfPlayers; ++i)
        {
            PlayerColor color = PlayerColors.IndexToColor(i);

            if ((side1Colors & (int)color) != 0)
            {
                Unions[i] = side1Colors;
            }
            else if ((side2Colors & (int)color) != 0)
            {
                Unions[i] = side2Colors;
            }
            else
            {
                Unions[i] = (int)color;
            }
        }
    }

    /// <summary>
    /// <c>Maps::FileInfo::readMP2Map( filePath, isForEditor )</c> (maps_fileinfo.cpp:192-360): the
    /// 428 byte map info header of the original Editor MP2/MX2 format.
    /// </summary>
    /// <remarks>
    /// Byte access mirrors <c>StreamFile</c>: reads past the end return 0 (serialize.cpp
    /// <c>getUint</c>), <c>getString( size )</c> returns the bytes up to the first NUL within
    /// <c>size</c> bytes (serialize.cpp:634-639). The reference's early-return paths ("invalid
    /// map") return <see langword="false"/>; debug logs are skipped.
    /// </remarks>
    public bool ReadMp2Map(string filePath, bool isForEditor)
    {
        Reset();

        byte[] data;
        try
        {
            data = File.ReadAllBytes(filePath);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }

        int pos = 0;
        int Get()
        {
            if (pos >= data.Length)
            {
                return 0;
            }

            return data[pos++];
        }

        int GetLE16()
        {
            int lo = Get();
            int hi = Get();
            return lo | (hi << 8);
        }

        uint GetBE32()
        {
            uint b0 = (uint)Get();
            uint b1 = (uint)Get();
            uint b2 = (uint)Get();
            uint b3 = (uint)Get();
            return (b0 << 24) | (b1 << 16) | (b2 << 8) | b3;
        }

        void Seek(int offset) => pos = offset;

        string GetString(int size)
        {
            byte[] buf = new byte[size];
            int available = Math.Min(size, Math.Max(0, data.Length - pos));
            if (available > 0)
            {
                Array.Copy(data, pos, buf, 0, available);
                pos += available;
            }

            if (available < size)
            {
                // fread of fewer bytes fails: StreamFile::getRaw returns an empty buffer.
                return string.Empty;
            }

            int end = Array.IndexOf(buf, (byte)0);
            if (end < 0)
            {
                end = size;
            }

            return Encoding.Latin1.GetString(buf, 0, end);
        }

        // magic byte (maps_fileinfo.cpp:202-206)
        if (GetBE32() != 0x5C000000)
        {
            return false;
        }

        Filename = filePath;

        // Difficulty level (maps_fileinfo.cpp:210-228)
        switch (GetLE16())
        {
            case 0x00:
                Difficulty = (int)DifficultyLevel.EASY;
                break;
            case 0x01:
                Difficulty = (int)DifficultyLevel.NORMAL;
                break;
            case 0x02:
                Difficulty = (int)DifficultyLevel.HARD;
                break;
            case 0x03:
                Difficulty = (int)DifficultyLevel.EXPERT;
                break;
            default:
                return false;
        }

        // Width & height of the map in tiles (maps_fileinfo.cpp:230-232)
        Width = Get();
        Height = Get();

        List<PlayerColor> colors = PlayerColors.ToList(PlayerColors.All);

        // Colors used by kingdoms: blue, green, red, yellow, orange, purple (234-239)
        foreach (PlayerColor color in colors)
        {
            if (Get() != 0)
            {
                KingdomColors |= (int)color;
            }
        }

        // Colors available for human players (241-247)
        foreach (PlayerColor color in colors)
        {
            if (Get() != 0)
            {
                ColorsAvailableForHumans |= (int)color;
            }
        }

        // Colors available for computer players (249-255)
        foreach (PlayerColor color in colors)
        {
            if (Get() != 0)
            {
                ColorsAvailableForComp |= (int)color;
            }
        }

        if (!isForEditor && ColorsAvailableForHumans == 0)
        {
            return false;
        }

        // fs.seek( 29 ) (maps_fileinfo.cpp:265-278)
        Seek(29);
        VictoryConditionType = Get();
        CompAlsoWins = Get() != 0;
        AllowNormalVictory = Get() != 0;
        VictoryConditionParams[0] = GetLE16();
        LossConditionType = Get();
        LossConditionParams[0] = GetLE16();
        StartWithHeroInFirstCastle = Get() == 0;

        // Initial races (maps_fileinfo.cpp:282-296)
        foreach (PlayerColor color in colors)
        {
            int race = Race.IndexToRace(Get());
            int idx = PlayerColors.GetIndex(color);
            Races[idx] = (byte)race;

            if (Race.RAND == race)
            {
                ColorsOfRandomRaces |= (int)color;
            }
        }

        // Additional parameter of victory/loss conditions (298-301)
        VictoryConditionParams[1] = GetLE16();
        LossConditionParams[1] = GetLE16();

        bool skipUnionSetup = false;

        // maps_fileinfo.cpp:303-327: special defeat-everyone + lose-hero handling. The branch
        // inspects the tile at the loss condition coordinates through Maps::Tile; no map of the
        // reference data set reaches it. The full behaviour arrives with the Maps::Tile port
        // (M4.2); the conditions are kept so that the future port only has to add the tile read.
        if (LossConditionType == (int)LossCondition.LOSS_HERO && VictoryConditionType == (int)VictoryCondition.VICTORY_DEFEAT_EVERYONE
            && PlayerColors.Count(ColorsAvailableForHumans) == 1)
        {
            (PlayerColor heroColor, int _) = GetHeroColorRaceFromTile(data, LossConditionParams[0], LossConditionParams[1], Width);
            if ((ColorsAvailableForHumans & (int)heroColor) == 0)
            {
                int side1 = ColorsAvailableForHumans | (int)heroColor;
                int side2 = ColorsAvailableForComp ^ (int)heroColor;

                FillUnions(side1, side2);

                VictoryConditionType = (int)VictoryCondition.VICTORY_DEFEAT_OTHER_SIDE;

                skipUnionSetup = true;
            }
        }

        // Map name (maps_fileinfo.cpp:329-335)
        Seek(58);
        Name = GetString(MapNameLength);
        if (Name.Length == 0)
        {
            return false;
        }

        // Map description (maps_fileinfo.cpp:337-339)
        Seek(118);
        Description = GetString(MapDescriptionLength);

        // Alliances of kingdoms (maps_fileinfo.cpp:341-369)
        if (VictoryConditionType == (int)VictoryCondition.VICTORY_DEFEAT_OTHER_SIDE && !skipUnionSetup)
        {
            int side1 = 0;
            int side2 = 0;

            List<PlayerColor> availableColors = PlayerColors.ToList(KingdomColors);
            if (availableColors.Count == 0)
            {
                return false;
            }

            int numPlayersSide1 = VictoryConditionParams[0];
            if (numPlayersSide1 <= 0 || numPlayersSide1 >= availableColors.Count)
            {
                return false;
            }

            int playerIdx = 0;
            foreach (PlayerColor color in availableColors)
            {
                if (playerIdx < numPlayersSide1)
                {
                    side1 |= (int)color;
                }
                else
                {
                    side2 |= (int)color;
                }

                ++playerIdx;
            }

            FillUnions(side1, side2);
        }

        // Determine the type of the map (maps_fileinfo.cpp:371-379)
        int dot = Filename.LastIndexOf('.');
        if (dot >= 0)
        {
            string fileExtension = Filename.Substring(dot + 1).ToLowerInvariant();
            Version = fileExtension is "mx2" or "hxc" ? GameVersion.PRICE_OF_LOYALTY : GameVersion.SUCCESSION_WARS;
        }

        return true;
    }

    /// <summary>
    /// The <c>Maps::Tile</c> part of the maps_fileinfo.cpp:303-327 branch: reads the 20 byte MP2
    /// tile at (<paramref name="x"/>, <paramref name="y"/>) and returns the colour of the hero
    /// object it carries (<c>getColorRaceFromHeroSprite( getMainObjectPart().icnIndex )</c>,
    /// maps_tiles.cpp:853-887 and maps_tiles_helper.cpp:1783-1820).
    /// </summary>
    private static (PlayerColor Color, int Race) GetHeroColorRaceFromTile(byte[] data, int x, int y, int mapWidth)
    {
        int tileOffset = Mp2MapInfoSize + ((x + (y * mapWidth)) * 20);
        int GetByte(int offset) => offset >= 0 && offset < data.Length ? data[offset] : 0;

        // MP2::MP2TileInfo and MP2::loadTile (mp2_helper.cpp:28-42).
        int quantity1 = GetByte(tileOffset + 4);
        int quantity2 = GetByte(tileOffset + 5);
        int objectName1 = GetByte(tileOffset + 2);
        int bottomIcnImageIndex = GetByte(tileOffset + 3);
        int objectName2 = GetByte(tileOffset + 6);
        int topIcnImageIndex = GetByte(tileOffset + 7);

        const int ObjectIcnTypeUnknown = 0; // MP2::OBJ_ICN_TYPE_UNKNOWN
        const int Flag32ObjectIcnType = 14; // MP2::OBJ_ICN_TYPE_FLAG32 (mp2.h:443)
        const int CrackDesertObjectIcnType = 56; // MP2::OBJ_ICN_TYPE_OBJNCRCK (mp2.h:486)
        const int ObjectLayer = 0;
        const int TerrainLayer = 3;

        // Maps::Tile::Init (maps_tiles.cpp:392-427).
        List<(int LayerType, int IcnType, int IcnIndex)> groundParts = [];
        int bottomObjectIcnType = objectName1 >> 2;
        if (bottomObjectIcnType != ObjectIcnTypeUnknown)
        {
            groundParts.Add((quantity1 & 0x03, bottomObjectIcnType, bottomIcnImageIndex));
        }

        int topObjectIcnType = objectName2 >> 2;
        if (topObjectIcnType != ObjectIcnTypeUnknown)
        {
            if (topObjectIcnType == CrackDesertObjectIcnType && topIcnImageIndex == 226)
            {
                groundParts.Add((TerrainLayer, topObjectIcnType, topIcnImageIndex));
            }
            // Top object parts are not part of _groundObjectPart and never become the main part.
            _ = ObjectLayer;
        }

        // Maps::Tile::sortObjectParts (maps_tiles.cpp:853-887): stable sort from the highest layer
        // (TERRAIN_LAYER) to the lowest, then the first part that is not a flag becomes the main
        // object part. The stack sort in the reference keeps the insertion order of equal layers.
        (int LayerType, int IcnType, int IcnIndex) mainPart = (ObjectLayer, ObjectIcnTypeUnknown, 255);
        for (int layer = TerrainLayer; layer >= ObjectLayer && groundParts.Count > 0; --layer)
        {
            int found = -1;
            for (int i = groundParts.Count - 1; i >= 0; --i)
            {
                if (groundParts[i].LayerType == layer)
                {
                    found = i;
                    break;
                }
            }

            if (found >= 0 && groundParts[found].IcnType != Flag32ObjectIcnType)
            {
                mainPart = groundParts[found];
                break;
            }
        }

        return GetColorRaceFromHeroSprite(mainPart.IcnIndex);
    }

    /// <summary><c>Maps::getColorRaceFromHeroSprite</c> (maps_tiles_helper.cpp:1783-1820).</summary>
    private static (PlayerColor Color, int Race) GetColorRaceFromHeroSprite(int heroSpriteIndex)
    {
        PlayerColor color;
        if (7 > heroSpriteIndex)
        {
            color = PlayerColor.BLUE;
        }
        else if (14 > heroSpriteIndex)
        {
            color = PlayerColor.GREEN;
        }
        else if (21 > heroSpriteIndex)
        {
            color = PlayerColor.RED;
        }
        else if (28 > heroSpriteIndex)
        {
            color = PlayerColor.YELLOW;
        }
        else if (35 > heroSpriteIndex)
        {
            color = PlayerColor.ORANGE;
        }
        else
        {
            color = PlayerColor.PURPLE;
        }

        int race = (heroSpriteIndex % 7) switch
        {
            0 => Race.KNGT,
            1 => Race.BARB,
            2 => Race.SORC,
            3 => Race.WRLK,
            4 => Race.WZRD,
            5 => Race.NECR,
            6 => Race.RAND,
            _ => Race.NONE,
        };

        return (color, race);
    }

    /// <summary>
    /// <c>fheroes2::compareStringsCaseInsensitively</c> (tools.h:105-129): compares the characters
    /// after a C-locale <c>tolower</c> (ASCII letters only), the shorter string first on a tie.
    /// </summary>
    public static bool CompareStringsCaseInsensitively(string lhs, string rhs)
    {
        int length = Math.Min(lhs.Length, rhs.Length);
        for (int i = 0; i < length; ++i)
        {
            // MSVC's CharType is the signed char: bytes >= 0x80 are negative and sort before the
            // ASCII range. The strings hold one byte per char (Latin-1 decode), so compare the
            // low byte as signed.
            sbyte lc = (sbyte)ToLowerAscii(lhs[i]);
            sbyte rc = (sbyte)ToLowerAscii(rhs[i]);

            if (lc < rc)
            {
                return true;
            }

            if (lc > rc)
            {
                return false;
            }
        }

        return lhs.Length == length && rhs.Length != length;
    }

    private static byte ToLowerAscii(char c) => (byte)(c >= 'A' && c <= 'Z' ? c + ('a' - 'A') : c);

    /// <summary><c>Maps::FileInfo::CompareByMapName</c> (maps_fileinfo.cpp:576-579): case-insensitive name order.</summary>
    public static int CompareByMapName(FileInfo lhs, FileInfo rhs)
    {
        if (CompareStringsCaseInsensitively(lhs.Name, rhs.Name))
        {
            return -1;
        }

        if (CompareStringsCaseInsensitively(rhs.Name, lhs.Name))
        {
            return 1;
        }

        return 0;
    }

    /// <summary><c>Maps::FileInfo::CompareByFileName</c> (maps_fileinfo.cpp:561-574) on file names.</summary>
    public static int CompareByFileName(FileInfo lhs, FileInfo rhs)
    {
        if (CompareStringsCaseInsensitively(lhs.Filename, rhs.Filename))
        {
            return -1;
        }

        if (CompareStringsCaseInsensitively(rhs.Filename, lhs.Filename))
        {
            return 1;
        }

        return 0;
    }
}

/// <summary>
/// <c>Maps::getAllMapFileInfos( humanPlayerCount )</c> (maps_fileinfo.cpp:728-750): the maps of the
/// "maps" directories that are valid for the given number of human players, sorted by map name.
/// </summary>
public static class MapFiles
{
    /// <summary>
    /// Lists the valid maps: <c>.mp2</c>, with Price of Loyalty support also <c>.mx2</c> and
    /// <c>.fh2m</c> (maps_fileinfo.cpp:728-750). The Resurrection (.fh2m) maps need the map format
    /// reader (map_format), which is not ported yet; they are skipped until then.
    /// </summary>
    public static List<FileInfo> GetAllMapFileInfos(int humanPlayerCount, string? executablePath = null)
    {
        List<string> maps = AssetLocator.FindFiles("maps", ".mp2", executablePath);

        bool isPolSupported = Settings.Get().IsPriceOfLoyaltySupported();

        if (isPolSupported)
        {
            maps.AddRange(AssetLocator.FindFiles("maps", ".mx2", executablePath));
        }

        List<FileInfo> validMaps = GetValidMaps(maps, humanPlayerCount, isOriginalMapFormat: true);

        // maps_fileinfo.cpp:739-746: Resurrection (.fh2m) maps are added when Price of Loyalty is
        // supported; they need Maps::FileInfo::readResurrectionMap (map format), not ported yet.

        validMaps.Sort(FileInfo.CompareByMapName);

        return validMaps;
    }

    /// <summary>The <c>getValidMaps</c> filter of maps_fileinfo.cpp:64-122 (the MP2/MX2 format only).</summary>
    private static List<FileInfo> GetValidMaps(List<string> mapFiles, int humanPlayerCount, bool isOriginalMapFormat)
    {
        List<FileInfo> result = new(mapFiles.Count);

        foreach (string mapFile in mapFiles)
        {
            FileInfo fi = new();

            if (isOriginalMapFormat)
            {
                if (!fi.ReadMp2Map(mapFile, false))
                {
                    continue;
                }
            }
            else
            {
                // Resurrection maps (readResurrectionMap) need the fh2m format reader.
                continue;
            }

            int humanOnlyColorsCount = PlayerColors.Count(fi.HumanOnlyColors());
            if (humanOnlyColorsCount > humanPlayerCount)
            {
                continue;
            }

            int computerHumanColorsCount = PlayerColors.Count(fi.AllowCompHumanColors());
            if (humanPlayerCount > (humanOnlyColorsCount + computerHumanColorsCount))
            {
                continue;
            }

            if (humanOnlyColorsCount == humanPlayerCount)
            {
                // The map has the exact number of human-only players: no other player may be human.
                fi.ColorsAvailableForHumans &= ~fi.AllowCompHumanColors();
            }

            result.Add(fi);
        }

        return result;
    }

    /// <summary>
    /// The static <c>fileNameToPath</c> map of <c>Maps::tryGetMatchingFile</c>
    /// (maps_fileinfo.cpp:800-823), kept per <c>executablePath</c> so tests can point it at a
    /// dedicated data directory while the shipped client uses the default root list.
    /// </summary>
    private static readonly Dictionary<string, Dictionary<string, string>> MatchingFileCache = [];

    /// <summary>
    /// <c>Maps::tryGetMatchingFile( fileName, matchingFilePath )</c> (maps_fileinfo.cpp:800-823):
    /// finds the map file in the "maps" directories whose lowercased file name equals
    /// <paramref name="fileName"/>.
    /// </summary>
    public static bool TryGetMatchingFile(string fileName, out string matchingFilePath, string? executablePath = null)
    {
        string cacheKey = executablePath ?? string.Empty;
        if (!MatchingFileCache.TryGetValue(cacheKey, out Dictionary<string, string>? fileNameToPath))
        {
            fileNameToPath = [];

            // Settings::FindFiles( "maps", "", false ) (settings.cpp:718-741)
            List<string> files = AssetLocator.FindFiles("maps", "", executablePath);

            foreach (string file in files)
            {
                // StringLower( System::GetFileName( file ) )
                fileNameToPath.TryAdd(Settings.Get().Text.StringLower(Path.GetFileName(file)), file);
            }

            MatchingFileCache[cacheKey] = fileNameToPath;
        }

        if (fileNameToPath.TryGetValue(fileName, out string? found))
        {
            matchingFilePath = found;
            return true;
        }

        matchingFilePath = string.Empty;
        return false;
    }
}
