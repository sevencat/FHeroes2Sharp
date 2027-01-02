namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>isValidShadowSprite</c> / <c>isObjectPartShadow</c> (fheroes2
/// <c>src/fheroes2/maps/maps_tiles.cpp:57-211, 349-352</c>): which ICN frames are shadow
/// sprites. The tables are the <c>fheroes2::makeBitsetFromVector&lt;256&gt;</c> sets of the
/// reference, keyed by the ICN file name (<c>ICN::getIcnFileName</c>).
/// </summary>
public static class TileShadow
{
    private static readonly HashSet<byte> ObjMnts1 = [0, 5, 11, 17, 21, 26, 32, 38, 42, 45, 49, 52, 55, 59, 62, 65, 68, 71, 74, 75, 79, 80];

    private static readonly HashSet<byte> ObjMnts2 = [0, 5, 11, 17, 21, 26, 32, 38, 42, 47, 53, 62, 68, 72, 75, 79, 82, 85, 89, 92, 95, 98, 101, 104, 105, 109, 110];

    private static readonly HashSet<byte> ObjTree = [0, 3, 7, 10, 13, 17, 20, 23, 26, 29, 32, 34];

    private static readonly HashSet<byte> ObjCrck = [2, 9, 13, 15, 20, 23, 28, 33, 36, 39, 45, 48, 51, 54, 56, 73, 75, 79, 200, 201, 207, 237];

    private static readonly HashSet<byte> ObjDirt =
    [
        0, 1, 5, 6, 14, 47, 52, 59, 62, 65, 68, 70, 72, 75, 78, 81, 84, 87, 91, 94, 97, 100, 103, 111, 114, 117, 126, 128, 136, 149, 150, 158, 161, 162, 163,
        164, 165, 166, 167, 168, 177, 178, 179, 180, 181, 182, 183, 184, 193, 196, 200,
    ];

    private static readonly HashSet<byte> ObjDsrt = [11, 13, 16, 19, 23, 25, 27, 29, 33, 35, 38, 41, 44, 47, 50, 52, 54, 55, 56, 57, 58, 59, 60, 71, 75, 77, 80, 86, 103, 115, 118];

    private static readonly HashSet<byte> ObjGra2 =
    [
        5, 14, 19, 20, 28, 31, 32, 33, 34, 35, 36, 37, 38, 47, 48, 49, 50, 51, 52, 53, 54, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79, 80, 81, 82, 83, 91, 100, 101,
        102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 121, 124, 128,
    ];

    private static readonly HashSet<byte> ObjGras = [0, 4, 29, 32, 36, 39, 42, 44, 46, 48, 76, 82, 88, 92, 94, 98, 102, 105, 108, 111, 113, 120, 124, 128, 134, 138, 141, 143, 145, 147];

    private static readonly HashSet<byte> ObjMul2 =
    [
        14, 17, 20, 24, 42, 43, 49, 50, 60, 71, 72, 113, 115, 118, 121, 123, 127, 137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152,
        153, 154, 155, 156, 157, 158, 159, 160, 161, 164, 180, 181, 182, 183, 184, 185, 186, 189, 199, 200, 202, 206,
    ];

    private static readonly HashSet<byte> ObjMult =
    [
        1, 3, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 57, 61, 67, 68, 75, 77, 79, 81,
        83, 97, 98, 99, 100, 101, 102, 103, 105, 106, 107, 108, 109, 110, 113, 115, 121, 122, 124, 125, 126, 127, 128, 129, 130,
    ];

    private static readonly HashSet<byte> ObjSnow =
    [
        21, 25, 29, 31, 33, 36, 40, 48, 54, 59, 63, 67, 70, 73, 76, 79, 101, 104, 105, 106, 107, 108, 109, 110, 111, 120, 121, 122, 123, 124, 125, 126, 127, 137,
        140, 142, 144, 148, 193, 203, 207,
    ];

    private static readonly HashSet<byte> ObjSwmp = [2, 3, 14, 15, 16, 17, 18, 19, 20, 21, 31, 43, 44, 45, 46, 47, 48, 49, 66, 83, 125, 127, 130, 132, 136, 141, 163, 170, 175, 178, 195, 197, 202, 204, 207, 211, 215];

    private static readonly HashSet<byte> ObjWatr =
    [
        12, 13, 14, 15, 16, 17, 18, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 52, 55, 118, 119, 120, 121, 122, 123, 124, 125, 126,
        127, 128, 129, 130, 131, 132, 133, 166, 167, 168, 169, 170, 171, 172, 173, 174, 175, 176, 177, 178, 179, 180, 181, 184, 188, 189, 190, 191, 192, 193, 194, 240,
    ];

    private static readonly HashSet<byte> ObjXLoc1 = [1, 2, 32, 33, 34, 35, 36, 37, 38, 39, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 72, 78, 79, 83, 84, 112, 116, 120, 124, 125, 129, 133];

    private static readonly HashSet<byte> ObjXLoc2 = [2, 7, 10, 11, 12, 13, 14, 15, 16, 17, 18, 47, 48, 49, 50, 51, 52, 53, 54, 55, 83, 84, 85, 86, 87, 88, 89, 90, 91];

    private static readonly HashSet<byte> ObjXLoc3 =
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 41, 42, 43, 44, 45, 46, 47, 48, 49, 59, 65, 71, 77, 83, 89, 95, 101, 108, 109, 112,
        113, 116, 117, 120, 121, 124, 125, 128, 129, 132, 133, 136, 137,
    ];

    private static readonly HashSet<byte> ObjLava = [45, 49, 79, 80, 81, 82, 109, 113, 116];

    private static readonly HashSet<byte> ObjLav2 = [7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 29, 34, 38, 39, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64, 65, 72, 77, 78];

    private static readonly HashSet<byte> ObjLav3 =
    [
        1, 2, 3, 4, 16, 17, 18, 19, 31, 32, 33, 34, 38, 46, 47, 48, 49, 50, 57, 58, 59, 61, 62, 63, 64, 76, 77, 91, 92, 93, 106, 107, 108, 109, 110, 111, 116, 117, 118,
        119, 120, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134, 136, 137, 138, 139, 142, 143, 144, 145, 146, 147, 148, 149, 166, 167, 168, 176,
        177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196, 197, 198, 199, 200, 201, 202, 203, 204, 205, 206, 207, 208,
        209, 210, 211, 212, 213, 214, 215, 216, 217, 218, 219, 220, 221, 222, 223, 224, 225, 226, 227, 228, 229, 230, 231, 232, 233, 234, 235, 236, 237, 238, 239, 243,
    ];

    /// <summary><c>isValidShadowSprite</c> (maps_tiles.cpp:57-211) for an ICN file name.</summary>
    public static bool IsValidShadowSprite(string icnFileName, byte icnIndex)
    {
        if (icnFileName == FHeroes2.Assets.Icn.IcnFiles.Unknown)
        {
            return false;
        }

        return icnFileName switch
        {
            "MTNDSRT.ICN" or "MTNGRAS.ICN" or "MTNLAVA.ICN" or "MTNMULT.ICN" or "MTNSNOW.ICN" or "MTNSWMP.ICN" => ObjMnts1.Contains(icnIndex),
            "MTNCRCK.ICN" or "MTNDIRT.ICN" => ObjMnts2.Contains(icnIndex),
            "TREDECI.ICN" or "TREEVIL.ICN" or "TREFALL.ICN" or "TREFIR.ICN" or "TREJNGL.ICN" or "TRESNOW.ICN" => ObjTree.Contains(icnIndex),
            "OBJNCRCK.ICN" => ObjCrck.Contains(icnIndex),
            "OBJNDIRT.ICN" => ObjDirt.Contains(icnIndex),
            "OBJNDSRT.ICN" => ObjDsrt.Contains(icnIndex),
            "OBJNGRA2.ICN" => ObjGra2.Contains(icnIndex),
            "OBJNGRAS.ICN" => ObjGras.Contains(icnIndex),
            "OBJNMUL2.ICN" => ObjMul2.Contains(icnIndex),
            "OBJNMULT.ICN" => ObjMult.Contains(icnIndex),
            "OBJNSNOW.ICN" => ObjSnow.Contains(icnIndex),
            "OBJNSWMP.ICN" => ObjSwmp.Contains(icnIndex),
            "OBJNWAT2.ICN" => icnIndex == 1,
            "OBJNWATR.ICN" => ObjWatr.Contains(icnIndex),
            "OBJNARTI.ICN" or "OBJNRSRC.ICN" => icnIndex % 2 == 0,
            "OBJNTWRD.ICN" => icnIndex > 31,
            "X_LOC1.ICN" => ObjXLoc1.Contains(icnIndex),
            "X_LOC2.ICN" => ObjXLoc2.Contains(icnIndex),
            "X_LOC3.ICN" => ObjXLoc3.Contains(icnIndex),
            "OBJNLAVA.ICN" => ObjLava.Contains(icnIndex),
            "OBJNLAV2.ICN" => ObjLav2.Contains(icnIndex),
            "OBJNLAV3.ICN" => ObjLav3.Contains(icnIndex),
            "OBJNTWSH.ICN" => true,
            "BOAT32.ICN" or "EXTRAOVR.ICN" or "FLAG32.ICN" or "MINIHERO.ICN" or "MONS32.ICN" or "OBJNTOWN.ICN" or "OBJNTWBA.ICN" or "OBJNXTRA.ICN" or "ROAD.ICN"
                or "STREAM.ICN" => false,
            _ => false,
        };
    }

    /// <summary><c>isObjectPartShadow</c> (maps_tiles.cpp:349-352).</summary>
    public static bool IsObjectPartShadow(in ObjectPart part) =>
        IsValidShadowSprite(Mp2.GetIcnFileName(part.IcnType), part.IcnIndex);
}
