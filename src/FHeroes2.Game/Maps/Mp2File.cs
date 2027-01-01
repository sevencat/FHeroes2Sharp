using System.Buffers.Binary;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Maps;

/// <summary>
/// One tile of the scenario map: the 20 byte record of the original MP2 format together with
/// the parsed higher level data exposed by <c>MP2::</c> (mp2.h:52-130,
/// <c>World::LoadMapMP2</c> world_loadmap.cpp:248-314).
/// </summary>
public sealed class Mp2Tile
{
    /// <summary>The raw 20 byte record (<see cref="Mp2TileInfo"/>).</summary>
    public Mp2TileInfo Info { get; set; }

    /// <summary>All add-on records of this tile (the <see cref="Mp2TileInfo.NextAddonIndex"/> chain).</summary>
    public List<Mp2AddonInfo> Addons { get; } = [];

    /// <summary>Tile coordinates.</summary>
    public int X { get; set; }

    /// <summary>Tile coordinates.</summary>
    public int Y { get; set; }

    /// <summary>The object type of the tile (<see cref="Mp2TileInfo.MapObjectType"/>).</summary>
    public Mp2ObjectType ObjectType => (Mp2ObjectType)Info.MapObjectType;
}

/// <summary>
/// One of the fixed tables that follow the add-on records: the 72 castle positions and the 144
/// capturable object positions (world_loadmap.cpp:328-430).
/// </summary>
public readonly record struct Mp2Position(byte X, byte Y, byte Type)
{
    /// <summary>An empty slot, marked with 0xFF 0xFF (world_loadmap.cpp:333, 395).</summary>
    public bool IsEmpty => X == 0xFF && Y == 0xFF;
}

/// <summary>
/// The variable-length blocks after the castle/capture tables (world_loadmap.cpp:439-680): the
/// obelisk count, the info block count and the blocks themselves (castles, heroes, signs, events,
/// rumors).
/// </summary>
public sealed class Mp2InfoBlock
{
    /// <summary>Index of the block (0-based, the file lists <c>i = 0 .. count - 1</c>).</summary>
    public int Index { get; init; }

    /// <summary>The raw block bytes (<c>pblock</c>).</summary>
    public byte[] Data { get; init; } = [];

    /// <summary>The first byte of the block (the block kind, world_loadmap.cpp:626-657).</summary>
    public byte Kind => Data.Length > 0 ? Data[0] : (byte)0;

    /// <summary>Decoded null-terminated message of a sign/event/rumor block or null when there is none.</summary>
    public string? Message
    {
        get
        {
            int start = Kind == 0x01
                ? (Data.Length >= Mp2Info.EventStructureMinSize && Data[42] == 1 ? 43 : 8)
                : 8;
            if (Data.Length <= start)
            {
                return null;
            }

            int end = start;
            while (end < Data.Length && Data[end] != 0)
            {
                ++end;
            }

            return end == start ? null : System.Text.Encoding.Latin1.GetString(Data, start, end - start);
        }
    }
}

/// <summary>
/// The parsed scenario map file (<c>.mp2</c> / <c>.mx2</c>) following the layout of
/// <c>World::LoadMapMP2</c> (world_loadmap.cpp:141-680) and <c>MP2::loadTile</c>/<c>loadAddon</c>
/// (mp2_helper.cpp:29-54):
/// <list type="bullet">
/// <item>4 byte BE magic <c>0x5C000000</c></item>
/// <item>424 bytes of map info (the 428 byte <c>MP2_MAP_INFO_SIZE</c> block minus the magic; the
/// width and height LE32 sit at the end of the info section, world_loadmap.cpp:172-206);
/// maps_fileinfo.cpp's <see cref="FileInfo.ReadMp2Map"/> reads the same block with its own
/// offsets</item>
/// <item><c>width * height</c> tiles of 20 bytes (<see cref="Mp2TileInfo"/>)</item>
/// <item>LE32 add-on count and count × 15 byte add-ons (<see cref="Mp2AddonInfo"/>)</item>
/// <item>72 × 3 byte castle positions, 144 × 3 byte capture positions, 1 byte obelisk count,
/// the info block count (LE16 pairs until 0) and the sized info blocks</item>
/// <item>LE32 last object UID stored in the last 4 bytes of the file (world_loadmap.cpp:165-169)</item>
/// </list>
/// </summary>
public sealed class Mp2File
{
    /// <summary>Size of the map info section (<c>MP2::MP2_MAP_INFO_SIZE</c>, world_loadmap.cpp:160-239).</summary>
    public const int MapInfoSectionSize = Mp2Info.MapInfoSize;

    /// <summary>The <see cref="FileInfo"/> read from the same file (maps_fileinfo.cpp:192-360).</summary>
    public FileInfo Info { get; private set; } = new();

    /// <summary>Width in tiles (maps.h:48-55 sizes only; 0 when invalid).</summary>
    public int Width { get; private set; }

    /// <summary>Height in tiles.</summary>
    public int Height { get; private set; }

    /// <summary>The tile grid in row-major order (index = x + y * width).</summary>
    public List<Mp2Tile> Tiles { get; } = [];

    /// <summary>Number of add-on records (<c>addonCount</c>, world_loadmap.cpp:219).</summary>
    public int AddonCount { get; private set; }

    /// <summary>All add-on records in file order.</summary>
    public List<Mp2AddonInfo> Addons { get; } = [];

    /// <summary>The 72 castle positions (world_loadmap.cpp:328-377).</summary>
    public Mp2Position[] Castles { get; } = new Mp2Position[Mp2Info.CastleCount];

    /// <summary>The 144 capturable object positions (world_loadmap.cpp:390-430).</summary>
    public Mp2Position[] CaptureObjects { get; } = new Mp2Position[Mp2Info.CaptureObjectCount];

    /// <summary>The obelisk count byte (world_loadmap.cpp:439-440).</summary>
    public byte ObeliskCount { get; private set; }

    /// <summary>The info block count (world_loadmap.cpp:444-459).</summary>
    public int InfoBlockCount { get; private set; }

    /// <summary>The info blocks (castles, heroes, signs, events, rumors; world_loadmap.cpp:462-680).</summary>
    public List<Mp2InfoBlock> InfoBlocks { get; } = [];

    /// <summary>The last object UID stored in the last 4 bytes of the file (world_loadmap.cpp:165-169).</summary>
    public uint LastObjectUid { get; private set; }

    /// <summary>Offset right after the add-on records (world_loadmap.cpp:236 <c>afterAddonInfoPos</c>).</summary>
    public int AfterAddonOffset { get; private set; }

    /// <summary>The file position after the info blocks (world_loadmap.cpp:680, <c>fs.tell()</c>).</summary>
    public int EndOffset { get; private set; }

    /// <summary>Reads one original-format map file. Returns null when the file cannot be read or is invalid.</summary>
    public static Mp2File? Read(string filePath)
    {
        byte[] data;
        try
        {
            data = File.ReadAllBytes(filePath);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        return Parse(data, filePath);
    }

    /// <summary>Parses an in-memory map image (<paramref name="filePath"/> is stored in the info).</summary>
    public static Mp2File? Parse(byte[] data, string filePath = "")
    {
        ArgumentNullException.ThrowIfNull(data);

        // world_loadmap.cpp:153-163.
        if (data.Length < MapInfoSectionSize || BinaryPrimitives.ReadUInt32BigEndian(data) != 0x5C000000)
        {
            return null;
        }

        Mp2File file = new();

        // world_loadmap.cpp:166-169: the UID counter in the last 4 bytes.
        file.LastObjectUid = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(data.Length - 4));

        // world_loadmap.cpp:172-203: width and height LE32 at the end of the map info section.
        uint width = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(MapInfoSectionSize - 8));
        uint height = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(MapInfoSectionSize - 4));
        if (!IsValidDimension(width) || !IsValidDimension(height) || width != height)
        {
            return null;
        }

        file.Width = (int)width;
        file.Height = (int)height;

        // maps_fileinfo.cpp:192-360 via the shared reader (the info block of the same file).
        FileInfo info = new();
        if (!info.ReadMp2Map(filePath, false))
        {
            return null;
        }

        file.Info = info;

        int worldSize = file.Width * file.Height;
        int addonCountOffset = MapInfoSectionSize + (worldSize * Mp2Info.TileStructureSize);
        if (data.Length < addonCountOffset + Mp2Info.AddonCountSize)
        {
            return null;
        }

        int addonCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(addonCountOffset));
        if (addonCount < 0 || data.Length < addonCountOffset + Mp2Info.AddonCountSize + ((long)addonCount * Mp2Info.AddonStructureSize))
        {
            return null;
        }

        file.AddonCount = addonCount;
        int addonStart = addonCountOffset + Mp2Info.AddonCountSize;
        for (int i = 0; i < addonCount; ++i)
        {
            file.Addons.Add(Mp2AddonInfo.Read(data.AsSpan(addonStart + (i * Mp2Info.AddonStructureSize), Mp2Info.AddonStructureSize)));
        }

        file.AfterAddonOffset = addonStart + (addonCount * Mp2Info.AddonStructureSize);

        // Tiles (world_loadmap.cpp:239-314): each tile records the add-on chain starting at
        // NextAddonIndex (1-based, 0 = end); the index has to be inside the add-on table.
        for (int y = 0; y < file.Height; ++y)
        {
            for (int x = 0; x < file.Width; ++x)
            {
                int index = (y * file.Width) + x;
                Mp2Tile tile = new()
                {
                    X = x,
                    Y = y,
                    Info = Mp2TileInfo.Read(data.AsSpan(MapInfoSectionSize + (index * Mp2Info.TileStructureSize), Mp2Info.TileStructureSize)),
                };

                // world_loadmap.cpp:285-307: the chain follows NextAddonIndex while it is > 0
                // (0 ends the chain); the index is used directly as vec_mp2addons[addonIndex] with
                // the bound check `vec_mp2addons.size() <= addonIndex`.
                int addonIndex = tile.Info.NextAddonIndex;
                HashSet<int> visited = [];
                while (addonIndex > 0 && addonIndex < file.Addons.Count && visited.Add(addonIndex))
                {
                    tile.Addons.Add(file.Addons[addonIndex]);
                    addonIndex = file.Addons[addonIndex].NextAddonIndex;
                }

                file.Tiles.Add(tile);
            }
        }

        // world_loadmap.cpp:320-436: the castle and capturable object position tables.
        int positionOffset = file.AfterAddonOffset;
        if (data.Length < positionOffset + (Mp2Info.CastleCount * Mp2Info.CastlePositionSize))
        {
            return null;
        }

        for (int i = 0; i < Mp2Info.CastleCount; ++i)
        {
            file.Castles[i] = new Mp2Position(data[positionOffset], data[positionOffset + 1], data[positionOffset + 2]);
            positionOffset += Mp2Info.CastlePositionSize;
        }

        if (data.Length < positionOffset + (Mp2Info.CaptureObjectCount * Mp2Info.CaptureObjectPositionSize))
        {
            return null;
        }

        for (int i = 0; i < Mp2Info.CaptureObjectCount; ++i)
        {
            file.CaptureObjects[i] = new Mp2Position(data[positionOffset], data[positionOffset + 1], data[positionOffset + 2]);
            positionOffset += Mp2Info.CaptureObjectPositionSize;
        }

        // world_loadmap.cpp:439-459: obelisk count, then the info block count (two bytes read at
        // a time until a 00 00 pair; the last non-zero pair minus 1 gives the block count).
        if (data.Length <= positionOffset)
        {
            return null;
        }

        file.ObeliskCount = data[positionOffset++];
        int infoBlockCount = 0;
        while (true)
        {
            if (data.Length < positionOffset + 2 || positionOffset + 2 == data.Length)
            {
                // world_loadmap.cpp:449-452: reaching the end of the file is a corrupted map.
                return null;
            }

            uint low = data[positionOffset];
            uint high = data[positionOffset + 1];
            positionOffset += 2;
            if (low == 0 && high == 0)
            {
                break;
            }

            infoBlockCount = (int)((256 * high) + low - 1);
        }

        file.InfoBlockCount = infoBlockCount;

        // world_loadmap.cpp:462-471: sized blocks (LE16 size followed by the block bytes).
        for (int i = 0; i < infoBlockCount; ++i)
        {
            if (data.Length < positionOffset + 2)
            {
                break;
            }

            int blockSize = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(positionOffset));
            positionOffset += 2;
            if (blockSize == 0)
            {
                continue;
            }

            int available = Math.Min(blockSize, data.Length - positionOffset);
            file.InfoBlocks.Add(new Mp2InfoBlock { Index = i, Data = data.AsSpan(positionOffset, available).ToArray() });
            positionOffset += blockSize;
        }

        file.EndOffset = positionOffset;
        return file;
    }

    /// <summary>world_loadmap.cpp:175-198: only the four map sizes are accepted.</summary>
    private static bool IsValidDimension(uint value) =>
        value is (uint)MapSize.SMALL or (uint)MapSize.MEDIUM or (uint)MapSize.LARGE or (uint)MapSize.XLARGE;

    /// <summary>The tile at (x, y) or null when the coordinates are outside the grid.</summary>
    public Mp2Tile? GetTile(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height ? Tiles[(y * Width) + x] : null;

    /// <summary>The number of tiles that carry the given object type.</summary>
    public int CountObjectType(Mp2ObjectType type)
    {
        int count = 0;
        foreach (Mp2Tile tile in Tiles)
        {
            if (tile.ObjectType == type)
            {
                ++count;
            }
        }

        return count;
    }
}
