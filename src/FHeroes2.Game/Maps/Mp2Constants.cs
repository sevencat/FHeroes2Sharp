using System.Buffers.Binary;

namespace FHeroes2.Game.Maps;

internal static class Mp2LittleEndian
{
    public static ushort ReadUInt16LittleEndian(this ReadOnlySpan<byte> span) => BinaryPrimitives.ReadUInt16LittleEndian(span);

    public static uint ReadUInt32LittleEndian(this ReadOnlySpan<byte> span) => BinaryPrimitives.ReadUInt32LittleEndian(span);

    public static void WriteUInt16LittleEndian(this Span<byte> span, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(span, value);

    public static void WriteUInt32LittleEndian(this Span<byte> span, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(span, value);
}

/// <summary>
/// The map format size constants of <c>MP2::MP2Info</c> (fheroes2
/// <c>src/fheroes2/maps/mp2.h:30-49</c>).
/// </summary>
public static class Mp2Info
{
    /// <summary><c>MP2_MAP_INFO_SIZE</c> (mp2.h:32): the 428 byte map info header before the tile grid.</summary>
    public const int MapInfoSize = 428;

    /// <summary><c>MP2_ADDON_COUNT_SIZE</c> (mp2.h:33).</summary>
    public const int AddonCountSize = 4;

    /// <summary><c>MP2_ADDON_STRUCTURE_SIZE</c> (mp2.h:35): one add-on record is 15 bytes.</summary>
    public const int AddonStructureSize = 15;

    /// <summary><c>MP2_CASTLE_STRUCTURE_SIZE</c> (mp2.h:36).</summary>
    public const int CastleStructureSize = 70;

    /// <summary><c>MP2_EVENT_STRUCTURE_MIN_SIZE</c> (mp2.h:37).</summary>
    public const int EventStructureMinSize = 50;

    /// <summary><c>MP2_HEROES_STRUCTURE_SIZE</c> (mp2.h:38).</summary>
    public const int HeroesStructureSize = 76;

    /// <summary><c>MP2_RIDDLE_STRUCTURE_MIN_SIZE</c> (mp2.h:39): the obelisk/riddle (puzzle) record.</summary>
    public const int RiddleStructureMinSize = 137;

    /// <summary><c>MP2_RUMOR_STRUCTURE_MIN_SIZE</c> (mp2.h:40).</summary>
    public const int RumorStructureMinSize = 9;

    /// <summary><c>MP2_SIGN_STRUCTURE_MIN_SIZE</c> (mp2.h:41).</summary>
    public const int SignStructureMinSize = 10;

    /// <summary><c>MP2_TILE_STRUCTURE_SIZE</c> (mp2.h:42): one <see cref="Mp2TileInfo"/> is 20 bytes.</summary>
    public const int TileStructureSize = 20;

    /// <summary><c>MP2_CASTLE_COUNT</c> (mp2.h:44): the fixed 72-entry castle table.</summary>
    public const int CastleCount = 72;

    /// <summary><c>MP2_CASTLE_POSITION_SIZE</c> (mp2.h:45).</summary>
    public const int CastlePositionSize = 3;

    /// <summary><c>MP2_CAPTURE_OBJECT_COUNT</c> (mp2.h:47): the fixed 144-entry capturable object table.</summary>
    public const int CaptureObjectCount = 144;

    /// <summary><c>MP2_CAPTURE_OBJECT_POSITION_SIZE</c> (mp2.h:48).</summary>
    public const int CaptureObjectPositionSize = 3;

    /// <summary>
    /// The fixed-size header of the original MP2/MX2 format (mp2.h:30-49 + the 6 byte magic in
    /// front of the 428 byte info block): the tile grid starts at offset
    /// <see cref="GetTilesOffset"/> for a map of the given dimensions.
    /// </summary>
    public static int GetTilesOffset(int width, int height) => MapInfoSize + (width * height * TileStructureSize);
}

/// <summary>
/// <c>MP2::MP2TileInfo</c> (mp2.h:52-101): the 20 byte tile record of the original map format.
/// The field order matches the little-endian file layout.
/// </summary>
public struct Mp2TileInfo
{
    /// <summary>Terrain image index used for terrain tile display on the adventure map.</summary>
    public ushort TerrainImageIndex;

    /// <summary>Ground (bottom) level object type (first 2 bits) and object tile set (6 bits).</summary>
    public byte ObjectName1;

    /// <summary>ICN image index for the bottom object; 255 means it's an empty object.</summary>
    public byte BottomIcnImageIndex;

    /// <summary>First 2 bits: object layer type; third bit: unknown; last 5 bits: quantity part.</summary>
    public byte Quantity1;

    /// <summary>Highest bits of the 13 bit quantity.</summary>
    public byte Quantity2;

    /// <summary>Top level object type (first 2 bits) and object tile set (6 bits).</summary>
    public byte ObjectName2;

    /// <summary>ICN image index for the top level object; 255 means it's an empty object.</summary>
    public byte TopIcnImageIndex;

    /// <summary>Terrain shape (bits 0-1) and water/land beach flags (bits 2-4).</summary>
    public byte TerrainFlags;

    /// <summary>The main object type for the tile (<see cref="Mp2ObjectType"/>).</summary>
    public byte MapObjectType;

    /// <summary>Next add-on index; 0 means it's the last chunk.</summary>
    public ushort NextAddonIndex;

    /// <summary>Ground (bottom) level object UID.</summary>
    public uint Level1ObjectUid;

    /// <summary>Top level object UID.</summary>
    public uint Level2ObjectUid;

    /// <summary>
    /// <c>MP2::loadTile</c> (mp2_helper.cpp:28-42): reads one 20 byte tile record from the
    /// little-endian map stream.
    /// </summary>
    public static Mp2TileInfo Read(ReadOnlySpan<byte> data)
    {
        return new Mp2TileInfo
        {
            TerrainImageIndex = (ushort)data[0..2].ReadUInt16LittleEndian(),
            ObjectName1 = data[2],
            BottomIcnImageIndex = data[3],
            Quantity1 = data[4],
            Quantity2 = data[5],
            ObjectName2 = data[6],
            TopIcnImageIndex = data[7],
            TerrainFlags = data[8],
            MapObjectType = data[9],
            NextAddonIndex = (ushort)data[10..12].ReadUInt16LittleEndian(),
            Level1ObjectUid = data[12..16].ReadUInt32LittleEndian(),
            Level2ObjectUid = data[16..20].ReadUInt32LittleEndian(),
        };
    }

    /// <summary>Writes the record in the same little-endian layout.</summary>
    public readonly void Write(Span<byte> data)
    {
        data[0..2].WriteUInt16LittleEndian(TerrainImageIndex);
        data[2] = ObjectName1;
        data[3] = BottomIcnImageIndex;
        data[4] = Quantity1;
        data[5] = Quantity2;
        data[6] = ObjectName2;
        data[7] = TopIcnImageIndex;
        data[8] = TerrainFlags;
        data[9] = MapObjectType;
        data[10..12].WriteUInt16LittleEndian(NextAddonIndex);
        data[12..16].WriteUInt32LittleEndian(Level1ObjectUid);
        data[16..20].WriteUInt32LittleEndian(Level2ObjectUid);
    }
}

/// <summary>
/// <c>MP2::MP2AddonInfo</c> (mp2.h:104-130): the 15 byte add-on record of the original map format.
/// </summary>
public struct Mp2AddonInfo
{
    /// <summary>Next add-on index; 0 means it's the last chunk.</summary>
    public ushort NextAddonIndex;

    /// <summary>Level 1.N object type (bits 0-5) and flags; last bit: animated, second-last: overlay.</summary>
    public byte ObjectNameN1;

    /// <summary>ICN image index for the bottom object; 255 means empty.</summary>
    public byte BottomIcnImageIndex;

    /// <summary>Bitfield containing metadata.</summary>
    public byte QuantityN;

    /// <summary>Level 2.N object type.</summary>
    public byte ObjectNameN2;

    /// <summary>ICN image index for the top level object; 255 means empty.</summary>
    public byte TopIcnImageIndex;

    /// <summary>Ground (bottom) level object UID.</summary>
    public uint Level1ObjectUid;

    /// <summary>Top level object UID.</summary>
    public uint Level2ObjectUid;

    /// <summary>Reads one 15 byte add-on record from the little-endian map stream.</summary>
    public static Mp2AddonInfo Read(ReadOnlySpan<byte> data)
    {
        return new Mp2AddonInfo
        {
            NextAddonIndex = (ushort)data[0..2].ReadUInt16LittleEndian(),
            // mp2_helper.cpp:47 loadAddon: objectNameN1 = stream.get() * 2 (the stored 6 bit tile
            // set is shifted into the same bits as the tile record's objectName fields).
            ObjectNameN1 = (byte)(data[2] * 2),
            BottomIcnImageIndex = data[3],
            QuantityN = data[4],
            ObjectNameN2 = data[5],
            TopIcnImageIndex = data[6],
            Level1ObjectUid = data[7..11].ReadUInt32LittleEndian(),
            Level2ObjectUid = data[11..15].ReadUInt32LittleEndian(),
        };
    }
}
