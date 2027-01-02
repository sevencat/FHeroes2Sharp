using FHeroes2.Core.Geometry;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Maps::ObjectPartInfo</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.h:42-68</c>):
/// one image part of an adventure map object.
/// </summary>
public class ObjectPartInfo
{
    public ObjectPartInfo(Mp2ObjectIcnType icn, uint index, Point offset, Mp2ObjectType type)
    {
        TileOffset = offset;
        IcnIndex = index;
        ObjectType = type;
        IcnType = icn;
    }

    /// <summary><c>tileOffset</c> (map_object_info.h:54): a tile offset from the main object tile.</summary>
    public Point TileOffset;

    /// <summary><c>icnIndex</c> (map_object_info.h:57): image index inside the ICN resource.</summary>
    public uint IcnIndex;

    /// <summary><c>objectType</c> (map_object_info.h:60): the object type of the part (shadows have none).</summary>
    public Mp2ObjectType ObjectType;

    /// <summary><c>icnType</c> (map_object_info.h:63): the ICN resource of the part.</summary>
    public Mp2ObjectIcnType IcnType;

    /// <summary>
    /// <c>animationFrames</c> (map_object_info.h:67): the number of following images used to
    /// animate this part; 0 for the majority of parts.
    /// </summary>
    public byte AnimationFrames;
}

/// <summary>
/// <c>Maps::LayeredObjectPartInfo</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.h:70-83</c>):
/// a ground level object part together with the layer it sits on.
/// </summary>
public sealed class LayeredObjectPartInfo : ObjectPartInfo
{
    public LayeredObjectPartInfo(Mp2ObjectIcnType icn, uint index, Point offset, Mp2ObjectType type, ObjectLayerType layer)
        : base(icn, index, offset, type)
    {
        LayerType = layer;
    }

    /// <summary><c>layerType</c> (map_object_info.h:82): layer of the part; used for passability and render order.</summary>
    public ObjectLayerType LayerType;
}

/// <summary>
/// <c>Maps::ObjectInfo</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.h:85-115</c>): the
/// parts of one object in the catalog.
/// </summary>
public sealed class ObjectInfo
{
    public ObjectInfo(Mp2ObjectType type)
    {
        ObjectType = type;
        Metadata = new uint[2];
    }

    /// <summary>
    /// <c>groundLevelParts</c> (map_object_info.h:98): must not be empty and the main object
    /// part must come first. The C++ struct is copyable: a copy has its own independent lists
    /// (<see cref="DeepClone"/>, used by the <c>objects[i] = objects[j]</c> assignments).
    /// </summary>
    public List<LayeredObjectPartInfo> GroundLevelParts { get; private set; } = [];

    /// <summary>
    /// <c>topLevelParts</c> (map_object_info.h:102): can be empty; never contains parts with Y &gt;= 0.
    /// </summary>
    public List<ObjectPartInfo> TopLevelParts { get; private set; } = [];

    /// <summary>
    /// Replaces this object with an independent copy of <paramref name="source"/>: the C++ copy
    /// assignment <c>objects[i] = objects[j]</c> (the part lists of the source are not shared).
    /// </summary>
    public void CopyFrom(ObjectInfo source)
    {
        System.Diagnostics.Debug.Assert(!ReferenceEquals(this, source));
        ObjectType = source.ObjectType;
        Metadata[0] = source.Metadata[0];
        Metadata[1] = source.Metadata[1];

        List<LayeredObjectPartInfo> ground = new(source.GroundLevelParts.Count);
        foreach (LayeredObjectPartInfo part in source.GroundLevelParts)
        {
            ground.Add(new LayeredObjectPartInfo(part.IcnType, part.IcnIndex, part.TileOffset, part.ObjectType, part.LayerType) { AnimationFrames = part.AnimationFrames });
        }

        List<ObjectPartInfo> top = new(source.TopLevelParts.Count);
        foreach (ObjectPartInfo part in source.TopLevelParts)
        {
            top.Add(new ObjectPartInfo(part.IcnType, part.IcnIndex, part.TileOffset, part.ObjectType) { AnimationFrames = part.AnimationFrames });
        }

        GroundLevelParts = ground;
        TopLevelParts = top;
    }

    /// <summary><c>metadata</c> (map_object_info.h:106): two group specific values.</summary>
    public uint[] Metadata { get; }

    /// <summary><c>objectType</c> (map_object_info.h:109).</summary>
    public Mp2ObjectType ObjectType;

    /// <summary><c>ObjectInfo::empty()</c> (map_object_info.h:111-114).</summary>
    public bool Empty => GroundLevelParts.Count == 0;
}

/// <summary>
/// <c>Maps::ObjectGroup</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.h:127-168</c>):
/// the order is part of the map format and must not change.
/// </summary>
public enum ObjectGroup : byte
{
    None = 0,

    /// <summary>map_object_info.cpp:132 <c>ROADS</c>.</summary>
    Roads = 1,

    /// <summary>map_object_info.cpp:133 <c>STREAMS</c>.</summary>
    Streams = 2,

    LandscapeMountains = 3,
    LandscapeRocks = 4,
    LandscapeTrees = 5,
    LandscapeWater = 6,
    LandscapeMiscellaneous = 7,

    LandscapeTownBasements = 8,
    LandscapeFlags = 9,

    AdventureArtifacts = 10,
    AdventureDwellings = 11,
    AdventureMines = 12,
    AdventurePowerUps = 13,
    AdventureTreasures = 14,
    AdventureWater = 15,
    AdventureMiscellaneous = 16,

    KingdomHeroes = 17,
    KingdomTowns = 18,

    Monsters = 19,

    MapExtras = 20,

    GroupCount = 21,
}

/// <summary>
/// The adventure map object catalog of <c>map_object_info.cpp</c> (fheroes2
/// <c>src/fheroes2/maps/map_object_info.cpp:36-6269</c>): <c>objectData</c> holds the objects per
/// <see cref="ObjectGroup"/> and <c>objectInfoByIcn</c> an ICN → part lookup.
/// The catalog is populated lazily by <see cref="PopulateObjectData"/>; the object groups are
/// ported in M4.2a..M4.2d, groups that are not ported yet stay empty.
/// </summary>
public static class MapObjectInfo
{
    // map_object_info.cpp:42: std::array<std::vector<Maps::ObjectInfo>, GROUP_COUNT> objectData
    private static readonly List<ObjectInfo>[] ObjectData = CreateGroups();

    // map_object_info.cpp:46: std::map<std::pair<MP2::ObjectIcnType, uint32_t>, const Maps::ObjectPartInfo *> objectInfoByIcn
    private static readonly Dictionary<(Mp2ObjectIcnType IcnType, uint IcnIndex), ObjectPartInfo> ObjectInfoByIcn = [];

    private static readonly object PopulateLock = new();

    private static bool _isPopulated;

    /// <summary>The empty object returned by <c>getObjectInfo</c> for an out of range index (map_object_info.cpp:6287).</summary>
    private static readonly ObjectInfo EmptyObjectInfo = new(Mp2ObjectType.None);

    private static List<ObjectInfo>[] CreateGroups()
    {
        List<ObjectInfo>[] groups = new List<ObjectInfo>[(int)ObjectGroup.GroupCount];
        for (int i = 0; i < groups.Length; ++i)
        {
            groups[i] = [];
        }

        return groups;
    }

    /// <summary>
    /// <c>map_object_info.cpp:6078-6268</c> <c>populateObjectData</c>: fills the groups in the
    /// fixed order (map_object_info.cpp:6086-6114) and then builds the ICN lookup
    /// (6116-6128). The WITH_DEBUG consistency checks (6130-6265) are not part of release
    /// builds; the tests verify the key invariants instead.
    /// </summary>
    private static void PopulateObjectData()
    {
        if (_isPopulated)
        {
            return;
        }

        // The C++ catalog is built once from a single thread; the C# tests may reach it from
        // parallel test collections, so the population is serialized.
        lock (PopulateLock)
        {
            PopulateObjectDataLocked();
        }
    }

    private static void PopulateObjectDataLocked()
    {
        if (_isPopulated)
        {
            return;
        }

        // map_object_info.cpp:6088-6114: the order of objects must be preserved.
        PopulateRoads(ObjectData[(int)ObjectGroup.Roads]);
        PopulateStreams(ObjectData[(int)ObjectGroup.Streams]);
        PopulateLandscapeMountains(ObjectData[(int)ObjectGroup.LandscapeMountains]);
        PopulateLandscapeRocks(ObjectData[(int)ObjectGroup.LandscapeRocks]);
        PopulateLandscapeTrees(ObjectData[(int)ObjectGroup.LandscapeTrees]);
        PopulateLandscapeWater(ObjectData[(int)ObjectGroup.LandscapeWater]);
        PopulateLandscapeMiscellaneous(ObjectData[(int)ObjectGroup.LandscapeMiscellaneous]);
        PopulateAdventureArtifacts(ObjectData[(int)ObjectGroup.AdventureArtifacts]);
        PopulateAdventureDwellings(ObjectData[(int)ObjectGroup.AdventureDwellings]);
        PopulateAdventureMines(ObjectData[(int)ObjectGroup.AdventureMines]);
        PopulateAdventurePowerUps(ObjectData[(int)ObjectGroup.AdventurePowerUps]);
        PopulateAdventureTreasures(ObjectData[(int)ObjectGroup.AdventureTreasures]);
        PopulateAdventureWater(ObjectData[(int)ObjectGroup.AdventureWater]);
        PopulateAdventureMiscellaneous(ObjectData[(int)ObjectGroup.AdventureMiscellaneous]);
        PopulateLandscapeTownBasements(ObjectData[(int)ObjectGroup.LandscapeTownBasements]);
        PopulateLandscapeFlags(ObjectData[(int)ObjectGroup.LandscapeFlags]);
        PopulateKingdomHeroes(ObjectData[(int)ObjectGroup.KingdomHeroes]);
        PopulateKingdomTowns(ObjectData[(int)ObjectGroup.KingdomTowns]);
        PopulateMonsters(ObjectData[(int)ObjectGroup.Monsters]);
        PopulateExtraBoatDirections(ObjectData[(int)ObjectGroup.MapExtras]);

        // map_object_info.cpp:6116-6128: duplicates are accepted, the first insertion wins.
        foreach (List<ObjectInfo> objects in ObjectData)
        {
            foreach (ObjectInfo objectInfo in objects)
            {
                foreach (LayeredObjectPartInfo info in objectInfo.GroundLevelParts)
                {
                    ObjectInfoByIcn.TryAdd((info.IcnType, info.IcnIndex), info);
                }

                foreach (ObjectPartInfo info in objectInfo.TopLevelParts)
                {
                    ObjectInfoByIcn.TryAdd((info.IcnType, info.IcnIndex), info);
                }
            }
        }

        _isPopulated = true;
    }

    /// <summary>
    /// <c>populateAdventureArtifacts</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:3825-3872</c>): every artifact before the Magic Book (ARCANE_NECKLACE..MAGIC_BOOK-1) with its own sprite, the Magic Book with its temporary sprite, the Price of Loyalty artifacts (Resurrection artifacts are skipped) and the random artifact objects.
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventureArtifacts(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        for (uint artifactId = Artifact.ARCANE_NECKLACE; artifactId < Artifact.MAGIC_BOOK; ++artifactId) // L3841
        {
            AddArtifactObject(objects, artifactId, Mp2ObjectType.Artifact, artifactId * 2 - 1); // L3842
        }
        AddArtifactObject(objects, Artifact.MAGIC_BOOK, Mp2ObjectType.Artifact, Artifact.ARTIFACT_COUNT * 2 - 1); // L3846
        for (uint artifactId = Artifact.SPELL_SCROLL; artifactId < Artifact.ARTIFACT_COUNT; ++artifactId) // L3848
        {
            if (new Artifact((int)artifactId).Level() == Artifact.ArtTypeResurrection) // L3850
            {
                continue; // L3851
            }
            AddArtifactObject(objects, artifactId, Mp2ObjectType.Artifact, artifactId * 2 - 1); // L3854
        }
        AddArtifactObject(objects, Artifact.UNKNOWN, Mp2ObjectType.RandomArtifact, 163); // L3858
        AddArtifactObject(objects, Artifact.UNKNOWN, Mp2ObjectType.RandomArtifactTreasure, 167); // L3859
        AddArtifactObject(objects, Artifact.UNKNOWN, Mp2ObjectType.RandomArtifactMinor, 169); // L3860
        AddArtifactObject(objects, Artifact.UNKNOWN, Mp2ObjectType.RandomArtifactMajor, 171); // L3861
        {
            ObjectInfo info = new(Mp2ObjectType.RandomUltimateArtifact); // L3864
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnArti, 164, new Point(0, 0), Mp2ObjectType.RandomUltimateArtifact, ObjectLayerType.ObjectLayer)); // L3865
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnArti, 165, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3866
            objects.Add(info); // L3868
        }
    }

    /// <summary>
    /// The <c>addArtifactObject</c> lambda of <c>populateAdventureArtifacts</c>
    /// (map_object_info.cpp:3832-3839): one artifact object with its sprite on the OBJNARTI
    /// resource and the shadow one tile to the left.
    /// </summary>
    private static void AddArtifactObject(List<ObjectInfo> objects, uint artifactId, Mp2ObjectType objectType, uint mainIcnIndex)
    {
        ObjectInfo info = new(objectType);
        info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnArti, mainIcnIndex, new Point(0, 0), objectType, ObjectLayerType.ObjectLayer));
        info.Metadata[0] = artifactId;
        info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnArti, mainIcnIndex - 1u, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
        objects.Add(info);
    }

    /// <summary>
    /// <c>populateAdventureDwellings</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:3874-4233</c>): x
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventureDwellings(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.PeasantHut); // L3880
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 35, new Point(0, 0), Mp2ObjectType.PeasantHut, ObjectLayerType.ObjectLayer)); // L3881
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 25, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 9 }); // L3882
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 15, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 9 }); // L3885
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 5, new Point(0, -1), Mp2ObjectType.NonActionPeasantHut) { AnimationFrames = 9 }); // L3888
            objects.Add(info); // L3891
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Ruins); // L3896
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 74, new Point(0, 0), Mp2ObjectType.Ruins, ObjectLayerType.ObjectLayer)); // L3897
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 73, new Point(-1, 0), Mp2ObjectType.NonActionRuins, ObjectLayerType.ObjectLayer)); // L3898
            objects.Add(info); // L3900
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TreeHouse); // L3905
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 114, new Point(0, 0), Mp2ObjectType.TreeHouse, ObjectLayerType.ObjectLayer)); // L3906
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 113, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3907
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 112, new Point(0, -1), Mp2ObjectType.NonActionTreeHouse)); // L3909
            objects.Add(info); // L3911
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WatchTower); // L3916
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 116, new Point(0, 0), Mp2ObjectType.WatchTower, ObjectLayerType.ObjectLayer)); // L3917
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 115, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3918
            objects.Add(info); // L3920
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WatchTower); // L3925
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 138, new Point(0, 0), Mp2ObjectType.WatchTower, ObjectLayerType.ObjectLayer)); // L3926
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 137, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3927
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 136, new Point(0, -1), Mp2ObjectType.NonActionWatchTower)); // L3929
            objects.Add(info); // L3931
        }
        {
            ObjectInfo info = new(Mp2ObjectType.HalflingHole); // L3936
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 138, new Point(0, 0), Mp2ObjectType.HalflingHole, ObjectLayerType.ObjectLayer)); // L3937
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 139, new Point(1, 0), Mp2ObjectType.NonActionHalflingHole, ObjectLayerType.ObjectLayer)); // L3938
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 137, new Point(-1, 0), Mp2ObjectType.NonActionHalflingHole, ObjectLayerType.ObjectLayer)); // L3939
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 136, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3940
            objects.Add(info); // L3942
        }
        {
            ObjectInfo info = new(Mp2ObjectType.HalflingHole); // L3947
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 7, new Point(0, 0), Mp2ObjectType.HalflingHole, ObjectLayerType.ObjectLayer)); // L3948
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 8, new Point(1, 0), Mp2ObjectType.NonActionHalflingHole, ObjectLayerType.ObjectLayer)); // L3949
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 6, new Point(-1, 0), Mp2ObjectType.NonActionHalflingHole, ObjectLayerType.ObjectLayer)); // L3950
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 5, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3951
            objects.Add(info); // L3953
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TreeCity); // L3958
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 151, new Point(0, 0), Mp2ObjectType.TreeCity, ObjectLayerType.ObjectLayer)); // L3959
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 152, new Point(1, 0), Mp2ObjectType.NonActionTreeCity, ObjectLayerType.ObjectLayer)); // L3960
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 150, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3961
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 149, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3962
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 148, new Point(1, -1), Mp2ObjectType.NonActionTreeCity)); // L3964
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 147, new Point(0, -1), Mp2ObjectType.NonActionTreeCity)); // L3965
            objects.Add(info); // L3967
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TreeCity); // L3972
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 21, new Point(0, 0), Mp2ObjectType.TreeCity, ObjectLayerType.ObjectLayer)); // L3973
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 22, new Point(1, 0), Mp2ObjectType.NonActionTreeCity, ObjectLayerType.ObjectLayer)); // L3974
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 20, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3975
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 19, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3976
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 18, new Point(1, -1), Mp2ObjectType.NonActionTreeCity)); // L3978
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 17, new Point(0, -1), Mp2ObjectType.NonActionTreeCity)); // L3979
            objects.Add(info); // L3981
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DesertTent); // L3986
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 73, new Point(0, 0), Mp2ObjectType.DesertTent, ObjectLayerType.ObjectLayer)); // L3987
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 72, new Point(-1, 0), Mp2ObjectType.NonActionDesertTent, ObjectLayerType.ObjectLayer)); // L3988
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 71, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3989
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 70, new Point(0, -1), Mp2ObjectType.NonActionDesertTent)); // L3991
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 69, new Point(-1, -1), Mp2ObjectType.NonActionDesertTent)); // L3992
            objects.Add(info); // L3994
        }
        {
            ObjectInfo info = new(Mp2ObjectType.CityOfDead); // L3999
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 96, new Point(0, 0), Mp2ObjectType.CityOfDead, ObjectLayerType.ObjectLayer)); // L4000
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 94, new Point(-2, 0), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4001
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 95, new Point(-1, 0), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4002
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 97, new Point(1, 0), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4003
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 98, new Point(2, 0), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4004
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 89, new Point(-2, -1), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4005
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 90, new Point(-1, -1), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4006
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 91, new Point(0, -1), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4007
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 92, new Point(1, -1), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4008
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 93, new Point(2, -1), Mp2ObjectType.NonActionCityOfDead, ObjectLayerType.ObjectLayer)); // L4009
            objects.Add(info); // L4011
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Excavation); // L4016
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 101, new Point(0, 0), Mp2ObjectType.Excavation, ObjectLayerType.ObjectLayer)); // L4017
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 100, new Point(-1, 0), Mp2ObjectType.NonActionExcavation, ObjectLayerType.ObjectLayer)); // L4018
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 99, new Point(-2, 0), Mp2ObjectType.NonActionExcavation, ObjectLayerType.ObjectLayer)); // L4019
            objects.Add(info); // L4021
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TrollBridge); // L4026
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 189, new Point(0, 0), Mp2ObjectType.TrollBridge, ObjectLayerType.BackgroundLayer)); // L4027
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 188, new Point(-1, 0), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4028
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 187, new Point(-2, 0), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4029
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 186, new Point(-3, 0), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4030
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 185, new Point(0, -1), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4031
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 184, new Point(-1, -1), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4032
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 183, new Point(-2, -1), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4033
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 182, new Point(-3, -1), Mp2ObjectType.NonActionTrollBridge, ObjectLayerType.BackgroundLayer)); // L4034
            objects.Add(info); // L4036
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ArcherHouse); // L4041
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 84, new Point(0, 0), Mp2ObjectType.ArcherHouse, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4042
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 77, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4044
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 70, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4047
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 63, new Point(0, -1), Mp2ObjectType.NonActionArcherHouse) { AnimationFrames = 6 }); // L4050
            objects.Add(info); // L4053
        }
        {
            ObjectInfo info = new(Mp2ObjectType.GoblinHut); // L4058
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 92, new Point(0, 0), Mp2ObjectType.GoblinHut, ObjectLayerType.ObjectLayer)); // L4059
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 91, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4060
            objects.Add(info); // L4062
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DwarfCottage); // L4067
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 114, new Point(0, 0), Mp2ObjectType.DwarfCottage, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4068
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 107, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4070
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 100, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4073
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 93, new Point(0, -1), Mp2ObjectType.NonActionDwarfCottage) { AnimationFrames = 6 }); // L4076
            objects.Add(info); // L4079
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DragonCity); // L4084
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 54, new Point(0, 0), Mp2ObjectType.DragonCity, ObjectLayerType.ObjectLayer)); // L4085
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 51, new Point(-3, 0), Mp2ObjectType.NonActionDragonCity, ObjectLayerType.ObjectLayer)); // L4086
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 52, new Point(-2, 0), Mp2ObjectType.NonActionDragonCity, ObjectLayerType.ObjectLayer)); // L4087
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 53, new Point(-1, 0), Mp2ObjectType.NonActionDragonCity, ObjectLayerType.ObjectLayer)); // L4088
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 55, new Point(1, 0), Mp2ObjectType.NonActionDragonCity, ObjectLayerType.ObjectLayer)); // L4089
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 46, new Point(-1, -1), Mp2ObjectType.NonActionDragonCity, ObjectLayerType.ObjectLayer)); // L4090
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 49, new Point(-5, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4091
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 50, new Point(-4, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4092
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 42, new Point(-5, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4093
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 43, new Point(-4, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4094
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 44, new Point(-3, -1), Mp2ObjectType.NonActionDragonCity)); // L4096
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 45, new Point(-2, -1), Mp2ObjectType.NonActionDragonCity)); // L4097
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 47, new Point(0, -1), Mp2ObjectType.NonActionDragonCity)); // L4098
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 48, new Point(1, -1), Mp2ObjectType.NonActionDragonCity)); // L4099
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 37, new Point(-3, -2), Mp2ObjectType.NonActionDragonCity)); // L4101
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 38, new Point(-2, -2), Mp2ObjectType.NonActionDragonCity)); // L4102
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 39, new Point(-1, -2), Mp2ObjectType.NonActionDragonCity)); // L4103
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 40, new Point(0, -2), Mp2ObjectType.NonActionDragonCity)); // L4104
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 41, new Point(1, -2), Mp2ObjectType.NonActionDragonCity)); // L4105
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 34, new Point(-2, -3), Mp2ObjectType.None)); // L4107
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 35, new Point(-1, -3), Mp2ObjectType.NonActionDragonCity)); // L4108
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 36, new Point(0, -3), Mp2ObjectType.None)); // L4109
            objects.Add(info); // L4111
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WagonCamp); // L4116
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 129, new Point(0, 0), Mp2ObjectType.WagonCamp, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4117
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 136, new Point(1, 0), Mp2ObjectType.NonActionWagonCamp, ObjectLayerType.ObjectLayer)); // L4120
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 128, new Point(-1, 0), Mp2ObjectType.NonActionWagonCamp, ObjectLayerType.ObjectLayer)); // L4121
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 127, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4122
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 126, new Point(1, -1), Mp2ObjectType.NonActionWagonCamp)); // L4124
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 125, new Point(0, -1), Mp2ObjectType.NonActionWagonCamp)); // L4125
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 124, new Point(-1, -1), Mp2ObjectType.NonActionWagonCamp)); // L4126
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 123, new Point(-2, -1), Mp2ObjectType.None)); // L4127
            objects.Add(info); // L4129
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cave); // L4134
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 152, new Point(0, 0), Mp2ObjectType.Cave, ObjectLayerType.ObjectLayer)); // L4135
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 151, new Point(-1, 0), Mp2ObjectType.NonActionCave, ObjectLayerType.ObjectLayer)); // L4136
            objects.Add(info); // L4138
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cave); // L4143
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 3, new Point(0, 0), Mp2ObjectType.Cave, ObjectLayerType.ObjectLayer)); // L4144
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 2, new Point(-1, 0), Mp2ObjectType.NonActionCave, ObjectLayerType.ObjectLayer)); // L4145
            objects.Add(info); // L4147
        }
        {
            ObjectInfo info = new(Mp2ObjectType.BarrowMounds); // L4152
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 77, new Point(0, 0), Mp2ObjectType.BarrowMounds, ObjectLayerType.ObjectLayer)); // L4153
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 76, new Point(-1, 0), Mp2ObjectType.NonActionBarrowMounds, ObjectLayerType.ObjectLayer)); // L4154
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 75, new Point(-2, 0), Mp2ObjectType.NonActionBarrowMounds, ObjectLayerType.ObjectLayer)); // L4155
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 74, new Point(0, -1), Mp2ObjectType.NonActionBarrowMounds)); // L4157
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 73, new Point(-1, -1), Mp2ObjectType.NonActionBarrowMounds)); // L4158
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 72, new Point(-2, -1), Mp2ObjectType.None)); // L4159
            objects.Add(info); // L4161
        }
        {
            ObjectInfo info = new(Mp2ObjectType.EarthAltar); // L4166
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 94, new Point(0, 0), Mp2ObjectType.EarthAltar, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L4167
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 103, new Point(1, 0), Mp2ObjectType.NonActionEarthAltar, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L4169
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 85, new Point(-1, 0), Mp2ObjectType.NonActionEarthAltar, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L4171
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 84, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4173
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 83, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4174
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 82, new Point(1, -1), Mp2ObjectType.NonActionEarthAltar)); // L4176
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 81, new Point(0, -1), Mp2ObjectType.NonActionEarthAltar)); // L4177
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 80, new Point(-1, -1), Mp2ObjectType.NonActionEarthAltar)); // L4178
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 79, new Point(-2, -1), Mp2ObjectType.None)); // L4179
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 78, new Point(-3, -1), Mp2ObjectType.None)); // L4180
            objects.Add(info); // L4182
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AirAltar); // L4187
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 118, new Point(0, 0), Mp2ObjectType.AirAltar, ObjectLayerType.ObjectLayer)); // L4188
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 119, new Point(1, 0), Mp2ObjectType.NonActionAirAltar, ObjectLayerType.ObjectLayer)); // L4189
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 117, new Point(-1, 0), Mp2ObjectType.NonActionAirAltar, ObjectLayerType.ObjectLayer)); // L4190
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 116, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4191
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 112, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4192
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 115, new Point(1, -1), Mp2ObjectType.NonActionAirAltar)); // L4194
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 114, new Point(0, -1), Mp2ObjectType.NonActionAirAltar)); // L4195
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 113, new Point(-1, -1), Mp2ObjectType.None)); // L4196
            objects.Add(info); // L4198
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FireAltar); // L4203
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 127, new Point(0, 0), Mp2ObjectType.FireAltar, ObjectLayerType.ObjectLayer)); // L4204
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 128, new Point(1, 0), Mp2ObjectType.NonActionFireAltar, ObjectLayerType.ObjectLayer)); // L4205
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 126, new Point(-1, 0), Mp2ObjectType.NonActionFireAltar, ObjectLayerType.ObjectLayer)); // L4206
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 125, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4207
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 124, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4208
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 123, new Point(1, -1), Mp2ObjectType.NonActionFireAltar)); // L4210
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 122, new Point(0, -1), Mp2ObjectType.NonActionFireAltar)); // L4211
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 121, new Point(-1, -1), Mp2ObjectType.NonActionFireAltar)); // L4212
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 120, new Point(-2, -1), Mp2ObjectType.None)); // L4213
            objects.Add(info); // L4215
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterAltar); // L4220
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 135, new Point(0, 0), Mp2ObjectType.WaterAltar, ObjectLayerType.ObjectLayer)); // L4221
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 136, new Point(1, 0), Mp2ObjectType.NonActionWaterAltar, ObjectLayerType.ObjectLayer)); // L4222
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 134, new Point(-1, 0), Mp2ObjectType.NonActionWaterAltar, ObjectLayerType.ObjectLayer)); // L4223
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 133, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4224
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 132, new Point(1, -1), Mp2ObjectType.NonActionWaterAltar)); // L4226
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 131, new Point(0, -1), Mp2ObjectType.NonActionWaterAltar)); // L4227
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 130, new Point(-1, -1), Mp2ObjectType.NonActionWaterAltar)); // L4228
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 129, new Point(-2, -1), Mp2ObjectType.None)); // L4229
            objects.Add(info); // L4231
        }
    }
    /// <summary>
    /// <c>populateAdventureMines</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:4235-4455</c>): the mines (5 resource types per terrain appearance, EXTRAOVR resource carts with metadata[0] = Resource, metadata[1] = income) and the abandoned mines.
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventureMines(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        const uint mineResources = 5; // L4240
        foreach (var (type, offset) in new (Mp2ObjectIcnType, uint)[] { (Mp2ObjectIcnType.MtnMult, 74u), (Mp2ObjectIcnType.MtnGras, 74u), (Mp2ObjectIcnType.MtnSnow, 74u), (Mp2ObjectIcnType.MtnSwmp, 74u), (Mp2ObjectIcnType.MtnLava, 74u), (Mp2ObjectIcnType.MtnDsrt, 74u), (Mp2ObjectIcnType.MtnDirt, 104u), (Mp2ObjectIcnType.MtnCrck, 104u) }) // L4243
        {
            ObjectInfo info = new(Mp2ObjectType.Mine); // L4247
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 8, new Point(0, 0), Mp2ObjectType.Mine, ObjectLayerType.ObjectLayer)); // L4248
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 4, new Point(1, -1), Mp2ObjectType.NonActionMine, ObjectLayerType.ObjectLayer)); // L4249
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 7, new Point(-1, 0), Mp2ObjectType.NonActionMine, ObjectLayerType.ObjectLayer)); // L4250
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 9, new Point(1, 0), Mp2ObjectType.NonActionMine, ObjectLayerType.ObjectLayer)); // L4251
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 0, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4252
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 1, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4253
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 5, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4254
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 6, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4255
            info.TopLevelParts.Add(new ObjectPartInfo(type, offset + 2, new Point(-1, -1), Mp2ObjectType.NonActionMine)); // L4256
            info.TopLevelParts.Add(new ObjectPartInfo(type, offset + 3, new Point(0, -1), Mp2ObjectType.NonActionMine)); // L4257
            for (uint resource = 0; resource < mineResources; ++resource) // L4260
            {
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ExtraOvr, resource, new Point(0, 0), Mp2ObjectType.Mine, ObjectLayerType.ObjectLayer)); // L4261
                switch (resource) // L4264
                {
                    case 0: // L4265
                    info.Metadata[0] = Resource.ORE; // L4266
                    info.Metadata[1] = 2; // L4267
                    break; // L4268
                    case 1: // L4269
                    info.Metadata[0] = Resource.SULFUR; // L4270
                    info.Metadata[1] = 1; // L4271
                    break; // L4272
                    case 2: // L4273
                    info.Metadata[0] = Resource.CRYSTAL; // L4274
                    info.Metadata[1] = 1; // L4275
                    break; // L4276
                    case 3: // L4277
                    info.Metadata[0] = Resource.GEMS; // L4278
                    info.Metadata[1] = 1; // L4279
                    break; // L4280
                    case 4: // L4281
                    info.Metadata[0] = Resource.GOLD; // L4282
                    info.Metadata[1] = 1000; // L4283
                    break; // L4284
                    default: // L4285
                    System.Diagnostics.Debug.Assert(false); // L4287
                    break; // L4288
                }
                if (resource < mineResources - 1) // L4291
                {
                    // objects.emplace_back( object ) copies the whole object: the C++
                    // "object" keeps its metadata (the next loop iteration overwrites it).
                    ObjectInfo copy = new(Mp2ObjectType.Mine);
                    copy.CopyFrom(info);
                    objects.Add(copy); // L4292
                    info.GroundLevelParts.RemoveAt(info.GroundLevelParts.Count - 1); // L4294
                }
            }
            objects.Add(info); // L4299
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AbandonedMine); // L4304
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 92, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4305
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 88, new Point(1, -1), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4306
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 91, new Point(-1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4307
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 93, new Point(1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4308
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 84, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4309
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 85, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4310
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 89, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4311
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnMult, 90, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4312
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.MtnMult, 86, new Point(-1, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4313
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.MtnMult, 87, new Point(0, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4314
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ExtraOvr, 5, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4316
            objects.Add(info); // L4318
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AbandonedMine); // L4323
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 6, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4324
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 3, new Point(1, -1), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4325
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 5, new Point(-1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4326
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 7, new Point(1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4327
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 0, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4328
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 4, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4329
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 1, new Point(-1, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4330
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 2, new Point(0, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4331
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ExtraOvr, 5, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4333
            objects.Add(info); // L4335
        }
        foreach (Mp2ObjectIcnType type in new Mp2ObjectIcnType[] { Mp2ObjectIcnType.MtnSnow, Mp2ObjectIcnType.MtnSwmp, Mp2ObjectIcnType.MtnLava, Mp2ObjectIcnType.MtnDsrt }) // L4339
        {
            ObjectInfo info = new(Mp2ObjectType.AbandonedMine); // L4340
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 92, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4341
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 88, new Point(1, -1), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4342
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 91, new Point(-1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4343
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 93, new Point(1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4344
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 84, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4345
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 85, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4346
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 89, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4347
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 90, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4348
            info.TopLevelParts.Add(new ObjectPartInfo(type, 86, new Point(-1, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4349
            info.TopLevelParts.Add(new ObjectPartInfo(type, 87, new Point(0, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4350
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ExtraOvr, 5, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4352
            objects.Add(info); // L4354
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AbandonedMine); // L4359
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 8, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4360
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 4, new Point(1, -1), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4361
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 7, new Point(-1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4362
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 9, new Point(1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4363
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 0, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4364
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 1, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4365
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 5, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4366
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 6, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4367
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 2, new Point(-1, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4368
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 3, new Point(0, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4369
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ExtraOvr, 5, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4371
            objects.Add(info); // L4373
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AbandonedMine); // L4378
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 122, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4379
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 118, new Point(1, -1), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4380
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 121, new Point(-1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4381
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 123, new Point(1, 0), Mp2ObjectType.NonActionAbandonedMine, ObjectLayerType.ObjectLayer)); // L4382
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 114, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4383
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 115, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4384
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 119, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4385
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 120, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4386
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 116, new Point(-1, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4387
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.MtnCrck, 117, new Point(0, -1), Mp2ObjectType.NonActionAbandonedMine)); // L4388
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ExtraOvr, 5, new Point(0, 0), Mp2ObjectType.AbandonedMine, ObjectLayerType.ObjectLayer)); // L4390
            objects.Add(info); // L4392
        }
        foreach (var (type, offset) in new (Mp2ObjectIcnType, uint)[] { (Mp2ObjectIcnType.ObjnMul2, 210u), (Mp2ObjectIcnType.ObjnSnow, 195u), (Mp2ObjectIcnType.ObjnLava, 118u), (Mp2ObjectIcnType.ObjnDsrt, 123u), (Mp2ObjectIcnType.ObjnMul2, 74u), (Mp2ObjectIcnType.ObjnCrck, 239u) }) // L4396
        {
            ObjectInfo info = new(Mp2ObjectType.Sawmill); // L4399
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 6, new Point(0, 0), Mp2ObjectType.Sawmill, ObjectLayerType.ObjectLayer)); // L4400
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 2, new Point(0, -1), Mp2ObjectType.NonActionSawmill, ObjectLayerType.ObjectLayer)); // L4401
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 3, new Point(1, -1), Mp2ObjectType.NonActionSawmill, ObjectLayerType.ObjectLayer)); // L4402
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 4, new Point(-2, 0), Mp2ObjectType.NonActionSawmill, ObjectLayerType.ObjectLayer)); // L4403
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 5, new Point(-1, 0), Mp2ObjectType.NonActionSawmill, ObjectLayerType.ObjectLayer)); // L4404
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 7, new Point(1, 0), Mp2ObjectType.NonActionSawmill, ObjectLayerType.ObjectLayer)); // L4405
            info.TopLevelParts.Add(new ObjectPartInfo(type, offset + 0, new Point(-2, -1), Mp2ObjectType.NonActionSawmill)); // L4406
            info.TopLevelParts.Add(new ObjectPartInfo(type, offset + 1, new Point(-1, -1), Mp2ObjectType.NonActionSawmill)); // L4407
            info.Metadata[0] = Resource.WOOD; // L4410
            info.Metadata[1] = 2; // L4411
            objects.Add(info); // L4413
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AlchemistLab); // L4418
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 26, new Point(0, 0), Mp2ObjectType.AlchemistLab, ObjectLayerType.ObjectLayer)); // L4419
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 25, new Point(-1, 0), Mp2ObjectType.NonActionAlchemistLab, ObjectLayerType.ObjectLayer)); // L4420
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 27, new Point(1, 0), Mp2ObjectType.NonActionAlchemistLab, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4421
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 24, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4423
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 20, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4424
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 21, new Point(-1, -1), Mp2ObjectType.NonActionAlchemistLab)); // L4425
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 22, new Point(0, -1), Mp2ObjectType.NonActionAlchemistLab)); // L4426
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 23, new Point(1, -1), Mp2ObjectType.NonActionAlchemistLab)); // L4427
            info.Metadata[0] = Resource.MERCURY; // L4430
            info.Metadata[1] = 1; // L4431
            objects.Add(info); // L4433
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AlchemistLab); // L4438
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 150, new Point(0, 0), Mp2ObjectType.AlchemistLab, ObjectLayerType.ObjectLayer)); // L4439
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 149, new Point(-1, 0), Mp2ObjectType.NonActionAlchemistLab, ObjectLayerType.ObjectLayer)); // L4440
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 148, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4441
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 151, new Point(1, 0), Mp2ObjectType.NonActionAlchemistLab, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4442
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 144, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4444
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 145, new Point(-1, -1), Mp2ObjectType.NonActionAlchemistLab)); // L4445
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 146, new Point(0, -1), Mp2ObjectType.NonActionAlchemistLab)); // L4446
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 147, new Point(1, -1), Mp2ObjectType.NonActionAlchemistLab)); // L4447
            info.Metadata[0] = Resource.MERCURY; // L4450
            info.Metadata[1] = 1; // L4451
            objects.Add(info); // L4453
        }
    }
    /// <summary>
    /// <c>populateAdventurePowerUps</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:4457-4771</c>): x
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventurePowerUps(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.ArtesianSpring); // L4463
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 3, new Point(0, 0), Mp2ObjectType.ArtesianSpring, ObjectLayerType.ObjectLayer)); // L4464
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 4, new Point(1, 0), Mp2ObjectType.ArtesianSpring, ObjectLayerType.ObjectLayer)); // L4465
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 2, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4466
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 1, new Point(1, -1), Mp2ObjectType.None)); // L4468
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 0, new Point(0, -1), Mp2ObjectType.None)); // L4469
            objects.Add(info); // L4471
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WateringHole); // L4476
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 218, new Point(0, 0), Mp2ObjectType.WateringHole, ObjectLayerType.BackgroundLayer)); // L4477
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 217, new Point(-1, 0), Mp2ObjectType.WateringHole, ObjectLayerType.BackgroundLayer)); // L4478
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 219, new Point(1, 0), Mp2ObjectType.WateringHole, ObjectLayerType.BackgroundLayer)); // L4479
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 220, new Point(2, 0), Mp2ObjectType.WateringHole, ObjectLayerType.BackgroundLayer)); // L4480
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 216, new Point(1, -1), Mp2ObjectType.None)); // L4482
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 215, new Point(0, -1), Mp2ObjectType.None)); // L4483
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 214, new Point(-1, -1), Mp2ObjectType.None)); // L4484
            objects.Add(info); // L4486
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FaerieRing); // L4491
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 129, new Point(0, 0), Mp2ObjectType.FaerieRing, ObjectLayerType.ObjectLayer)); // L4492
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 130, new Point(1, 0), Mp2ObjectType.NonActionFaerieRing, ObjectLayerType.ObjectLayer)); // L4493
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 128, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4494
            objects.Add(info); // L4496
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FaerieRing); // L4501
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 30, new Point(0, 0), Mp2ObjectType.FaerieRing, ObjectLayerType.ObjectLayer)); // L4502
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 31, new Point(1, 0), Mp2ObjectType.NonActionFaerieRing, ObjectLayerType.ObjectLayer)); // L4503
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 29, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4504
            objects.Add(info); // L4506
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FaerieRing); // L4511
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 84, new Point(0, 0), Mp2ObjectType.FaerieRing, ObjectLayerType.ObjectLayer)); // L4512
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 85, new Point(1, 0), Mp2ObjectType.NonActionFaerieRing, ObjectLayerType.ObjectLayer)); // L4513
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 83, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4514
            objects.Add(info); // L4516
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Oasis); // L4521
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 108, new Point(0, 0), Mp2ObjectType.Oasis, ObjectLayerType.ObjectLayer)); // L4522
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 109, new Point(1, 0), Mp2ObjectType.Oasis, ObjectLayerType.ObjectLayer)); // L4523
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 107, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4524
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 106, new Point(1, -1), Mp2ObjectType.NonActionOasis)); // L4526
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 105, new Point(0, -1), Mp2ObjectType.NonActionOasis)); // L4527
            objects.Add(info); // L4529
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Fountain); // L4534
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 15, new Point(0, 0), Mp2ObjectType.Fountain, ObjectLayerType.ObjectLayer)); // L4535
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 14, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4536
            objects.Add(info); // L4538
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MagicWell); // L4543
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 162, new Point(0, 0), Mp2ObjectType.MagicWell, ObjectLayerType.ObjectLayer)); // L4544
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 161, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4545
            objects.Add(info); // L4547
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MagicWell); // L4552
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 165, new Point(0, 0), Mp2ObjectType.MagicWell, ObjectLayerType.ObjectLayer)); // L4553
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 164, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4554
            objects.Add(info); // L4556
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MagicWell); // L4561
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 194, new Point(0, 0), Mp2ObjectType.MagicWell, ObjectLayerType.ObjectLayer)); // L4562
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 193, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4563
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 192, new Point(0, -1), Mp2ObjectType.None)); // L4565
            objects.Add(info); // L4567
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Fort); // L4572
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 59, new Point(0, 0), Mp2ObjectType.Fort, ObjectLayerType.ObjectLayer)); // L4573
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 58, new Point(-1, 0), Mp2ObjectType.NonActionFort, ObjectLayerType.ObjectLayer)); // L4574
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 57, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4575
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 56, new Point(0, -1), Mp2ObjectType.NonActionFort)); // L4577
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 55, new Point(-1, -1), Mp2ObjectType.NonActionFort)); // L4578
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 54, new Point(-2, -1), Mp2ObjectType.None)); // L4579
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 45, new Point(-3, -1), Mp2ObjectType.None) { AnimationFrames = 8 }); // L4580
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 36, new Point(-1, -2), Mp2ObjectType.None) { AnimationFrames = 8 }); // L4582
            objects.Add(info); // L4585
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Gazebo); // L4590
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 62, new Point(0, 0), Mp2ObjectType.Gazebo, ObjectLayerType.ObjectLayer)); // L4591
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 61, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4592
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 60, new Point(0, -1), Mp2ObjectType.NonActionGazebo)); // L4594
            objects.Add(info); // L4596
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WitchDoctorsHut); // L4601
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 69, new Point(0, 0), Mp2ObjectType.WitchDoctorsHut, ObjectLayerType.ObjectLayer)); // L4602
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 68, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4603
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 67, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4604
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 66, new Point(0, -1), Mp2ObjectType.NonActionWitchDoctorsHut)); // L4606
            objects.Add(info); // L4608
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WitchDoctorsHut); // L4613
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 214, new Point(0, 0), Mp2ObjectType.WitchDoctorsHut, ObjectLayerType.ObjectLayer)); // L4614
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 213, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4615
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 212, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4616
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 211, new Point(0, -1), Mp2ObjectType.NonActionWitchDoctorsHut)); // L4618
            objects.Add(info); // L4620
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MercenaryCamp); // L4625
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 71, new Point(0, 0), Mp2ObjectType.MercenaryCamp, ObjectLayerType.ObjectLayer)); // L4626
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 72, new Point(1, 0), Mp2ObjectType.NonActionMercenaryCamp, ObjectLayerType.ObjectLayer)); // L4627
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 70, new Point(-1, 0), Mp2ObjectType.NonActionMercenaryCamp, ObjectLayerType.ObjectLayer)); // L4628
            objects.Add(info); // L4630
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MercenaryCamp); // L4635
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 217, new Point(0, 0), Mp2ObjectType.MercenaryCamp, ObjectLayerType.ObjectLayer)); // L4636
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 218, new Point(1, 0), Mp2ObjectType.NonActionMercenaryCamp, ObjectLayerType.ObjectLayer)); // L4637
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 216, new Point(-1, 0), Mp2ObjectType.NonActionMercenaryCamp, ObjectLayerType.ObjectLayer)); // L4638
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 215, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4639
            objects.Add(info); // L4641
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ShrineFirstCircle); // L4646
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 80, new Point(0, 0), Mp2ObjectType.ShrineFirstCircle, ObjectLayerType.ObjectLayer)); // L4647
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 79, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4648
            objects.Add(info); // L4650
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ShrineSecondCircle); // L4655
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 76, new Point(0, 0), Mp2ObjectType.ShrineSecondCircle, ObjectLayerType.ObjectLayer)); // L4656
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 75, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4657
            objects.Add(info); // L4659
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ShrineThirdCircle); // L4664
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 78, new Point(0, 0), Mp2ObjectType.ShrineThirdCircle, ObjectLayerType.ObjectLayer)); // L4665
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 77, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4666
            objects.Add(info); // L4668
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Idol); // L4673
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 82, new Point(0, 0), Mp2ObjectType.Idol, ObjectLayerType.ObjectLayer)); // L4674
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 81, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4675
            objects.Add(info); // L4677
        }
        {
            ObjectInfo info = new(Mp2ObjectType.StandingStones); // L4682
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 84, new Point(0, 0), Mp2ObjectType.StandingStones, ObjectLayerType.ObjectLayer)); // L4683
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 85, new Point(1, 0), Mp2ObjectType.StandingStones, ObjectLayerType.ObjectLayer)); // L4684
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 83, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4685
            objects.Add(info); // L4687
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Temple); // L4692
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 88, new Point(0, 0), Mp2ObjectType.Temple, ObjectLayerType.ObjectLayer)); // L4693
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 89, new Point(1, 0), Mp2ObjectType.NonActionTemple, ObjectLayerType.ObjectLayer)); // L4694
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 87, new Point(1, -1), Mp2ObjectType.NonActionTemple)); // L4696
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 86, new Point(0, -1), Mp2ObjectType.NonActionTemple)); // L4697
            objects.Add(info); // L4699
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TreeOfKnowledge); // L4704
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 123, new Point(0, 0), Mp2ObjectType.TreeOfKnowledge, ObjectLayerType.ObjectLayer)); // L4705
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 122, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4706
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 121, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4707
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 120, new Point(0, -1), Mp2ObjectType.NonActionTreeOfKnowledge)); // L4709
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 119, new Point(-1, -1), Mp2ObjectType.NonActionTreeOfKnowledge)); // L4710
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 118, new Point(0, -2), Mp2ObjectType.NonActionTreeOfKnowledge)); // L4711
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 117, new Point(-1, -2), Mp2ObjectType.None)); // L4712
            objects.Add(info); // L4714
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Xanadu); // L4719
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 81, new Point(0, 0), Mp2ObjectType.Xanadu, ObjectLayerType.ObjectLayer)); // L4720
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 82, new Point(1, 0), Mp2ObjectType.NonActionXanadu, ObjectLayerType.ObjectLayer)); // L4721
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 74, new Point(-1, 0), Mp2ObjectType.NonActionXanadu, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4722
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 67, new Point(-2, 0), Mp2ObjectType.NonActionXanadu, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4724
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 66, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4726
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 65, new Point(1, -1), Mp2ObjectType.NonActionXanadu)); // L4728
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 58, new Point(0, -1), Mp2ObjectType.NonActionXanadu) { AnimationFrames = 6 }); // L4729
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 51, new Point(-1, -1), Mp2ObjectType.NonActionXanadu) { AnimationFrames = 6 }); // L4731
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 50, new Point(-2, -1), Mp2ObjectType.NonActionXanadu)); // L4733
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 43, new Point(-3, -1), Mp2ObjectType.NonActionXanadu) { AnimationFrames = 6 }); // L4734
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 42, new Point(1, -2), Mp2ObjectType.None)); // L4737
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 41, new Point(0, -2), Mp2ObjectType.None)); // L4738
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 34, new Point(-1, -2), Mp2ObjectType.NonActionXanadu) { AnimationFrames = 6 }); // L4739
            objects.Add(info); // L4742
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Arena); // L4747
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 70, new Point(0, 0), Mp2ObjectType.Arena, ObjectLayerType.ObjectLayer)); // L4748
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 71, new Point(1, 0), Mp2ObjectType.NonActionArena, ObjectLayerType.ObjectLayer)); // L4749
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 69, new Point(-1, 0), Mp2ObjectType.NonActionArena, ObjectLayerType.ObjectLayer)); // L4750
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 68, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4751
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 59, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L4752
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 50, new Point(1, -1), Mp2ObjectType.NonActionArena, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L4754
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 49, new Point(0, -1), Mp2ObjectType.NonActionArena, ObjectLayerType.ObjectLayer)); // L4756
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 40, new Point(-1, -1), Mp2ObjectType.NonActionArena, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L4757
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 31, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L4759
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 22, new Point(1, -2), Mp2ObjectType.NonActionArena) { AnimationFrames = 8 }); // L4762
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 13, new Point(0, -2), Mp2ObjectType.NonActionArena) { AnimationFrames = 8 }); // L4764
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 4, new Point(-1, -2), Mp2ObjectType.None) { AnimationFrames = 8 }); // L4766
            objects.Add(info); // L4769
        }
    }
    /// <summary>
    /// <c>populateAdventureTreasures</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:4773-4853</c>): x
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventureTreasures(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        int resourceImageIndex = 1; // L4778
        foreach (uint resource in new uint[] { Resource.WOOD, Resource.MERCURY, Resource.ORE, Resource.SULFUR, Resource.CRYSTAL, Resource.GEMS, Resource.GOLD }) // L4779
        {
            ObjectInfo info = new(Mp2ObjectType.Resource); // L4780
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, (uint)resourceImageIndex, new Point(0, 0), Mp2ObjectType.Resource, ObjectLayerType.ObjectLayer)); // L4781
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, (uint)(resourceImageIndex - 1), new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4782
            info.Metadata[0] = resource; // L4783
            objects.Add(info); // L4785
            resourceImageIndex += 2; // L4787
        }
        {
            ObjectInfo info = new(Mp2ObjectType.GenieLamp); // L4792
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, 15, new Point(0, 0), Mp2ObjectType.GenieLamp, ObjectLayerType.ObjectLayer)); // L4793
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, 14, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4794
            objects.Add(info); // L4796
        }
        {
            ObjectInfo info = new(Mp2ObjectType.RandomResource); // L4801
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, 17, new Point(0, 0), Mp2ObjectType.RandomResource, ObjectLayerType.ObjectLayer)); // L4802
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, 16, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4803
            objects.Add(info); // L4805
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TreasureChest); // L4810
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, 19, new Point(0, 0), Mp2ObjectType.TreasureChest, ObjectLayerType.ObjectLayer)); // L4811
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnRsrc, 18, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4812
            objects.Add(info); // L4814
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Campfire); // L4819
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 131, new Point(0, 0), Mp2ObjectType.Campfire, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4820
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 124, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4823
            objects.Add(info); // L4826
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Campfire); // L4831
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 4, new Point(0, 0), Mp2ObjectType.Campfire, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4832
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 54, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4836
            objects.Add(info); // L4839
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Campfire); // L4844
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 61, new Point(0, 0), Mp2ObjectType.Campfire, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4845
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 54, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4848
            objects.Add(info); // L4851
        }
    }
    /// <summary>
    /// <c>populateAdventureWater</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:4855-5083</c>): x
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventureWater(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.Bottle); // L4861
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 0, new Point(0, 0), Mp2ObjectType.Bottle, ObjectLayerType.ObjectLayer) { AnimationFrames = 11 }); // L4862
            objects.Add(info); // L4865
        }
        {
            ObjectInfo info = new(Mp2ObjectType.SeaChest); // L4870
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 19, new Point(0, 0), Mp2ObjectType.SeaChest, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4871
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 12, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4874
            objects.Add(info); // L4877
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flotsam); // L4882
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 45, new Point(0, 0), Mp2ObjectType.Flotsam, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4883
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 38, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4886
            objects.Add(info); // L4889
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Buoy); // L4894
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 195, new Point(0, 0), Mp2ObjectType.Buoy, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4895
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 188, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4898
            objects.Add(info); // L4901
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Boat); // L4906
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Boat32, 18, new Point(0, 0), Mp2ObjectType.Boat, ObjectLayerType.ObjectLayer)); // L4907
            objects.Add(info); // L4909
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ShipwreckSurvivor); // L4914
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 111, new Point(0, 0), Mp2ObjectType.ShipwreckSurvivor, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4915
            objects.Add(info); // L4918
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MagellansMaps); // L4923
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 62, new Point(0, 0), Mp2ObjectType.MagellansMaps, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4924
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 69, new Point(1, 0), Mp2ObjectType.NonActionMagellansMaps, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4927
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 55, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L4930
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 52, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4933
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 54, new Point(1, -1), Mp2ObjectType.NonActionMagellansMaps)); // L4935
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 53, new Point(0, -1), Mp2ObjectType.NonActionMagellansMaps)); // L4936
            objects.Add(info); // L4938
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Whirlpool); // L4943
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 218, new Point(0, 0), Mp2ObjectType.Whirlpool, ObjectLayerType.BackgroundLayer) { AnimationFrames = 3 }); // L4944
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 222, new Point(1, 0), Mp2ObjectType.Whirlpool, ObjectLayerType.BackgroundLayer) { AnimationFrames = 3 }); // L4946
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 214, new Point(-1, 0), Mp2ObjectType.Whirlpool, ObjectLayerType.BackgroundLayer) { AnimationFrames = 3 }); // L4948
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 206, new Point(0, -1), Mp2ObjectType.Whirlpool, ObjectLayerType.BackgroundLayer) { AnimationFrames = 3 }); // L4950
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 210, new Point(1, -1), Mp2ObjectType.Whirlpool, ObjectLayerType.BackgroundLayer) { AnimationFrames = 3 }); // L4952
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 202, new Point(-1, -1), Mp2ObjectType.Whirlpool, ObjectLayerType.BackgroundLayer) { AnimationFrames = 3 }); // L4954
            objects.Add(info); // L4957
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shipwreck); // L4962
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 241, new Point(0, 0), Mp2ObjectType.Shipwreck, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4964
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 248, new Point(1, 0), Mp2ObjectType.NonActionShipwreck, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4967
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 240, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4970
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 233, new Point(1, -1), Mp2ObjectType.NonActionShipwreck) { AnimationFrames = 6 }); // L4972
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 226, new Point(0, -1), Mp2ObjectType.NonActionShipwreck) { AnimationFrames = 6 }); // L4975
            objects.Add(info); // L4978
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DerelictShip); // L4983
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 21, new Point(0, 0), Mp2ObjectType.DerelictShip, ObjectLayerType.ObjectLayer)); // L4985
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 20, new Point(-1, 0), Mp2ObjectType.NonActionDerelictShip, ObjectLayerType.ObjectLayer)); // L4986
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 22, new Point(1, 0), Mp2ObjectType.NonActionDerelictShip, ObjectLayerType.ObjectLayer)); // L4987
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 19, new Point(1, -1), Mp2ObjectType.NonActionDerelictShip, ObjectLayerType.ObjectLayer)); // L4988
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 12, new Point(0, -1), Mp2ObjectType.NonActionDerelictShip, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L4989
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 10, new Point(1, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L4992
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 11, new Point(-1, -1), Mp2ObjectType.NonActionDerelictShip)); // L4994
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 3, new Point(0, -2), Mp2ObjectType.NonActionDerelictShip) { AnimationFrames = 6 }); // L4995
            objects.Add(info); // L4998
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mermaid); // L5003
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 37, new Point(0, 0), Mp2ObjectType.Mermaid, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L5005
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 46, new Point(1, 0), Mp2ObjectType.NonActionMermaid, ObjectLayerType.ObjectLayer)); // L5008
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 28, new Point(-1, 0), Mp2ObjectType.NonActionMermaid, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L5010
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 10, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L5013
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 19, new Point(0, -1), Mp2ObjectType.NonActionMermaid) { AnimationFrames = 8 }); // L5016
            objects.Add(info); // L5019
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sirens); // L5024
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 101, new Point(0, 0), Mp2ObjectType.Sirens, ObjectLayerType.ObjectLayer)); // L5026
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 102, new Point(1, 0), Mp2ObjectType.NonActionSirens, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L5027
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 92, new Point(-1, 0), Mp2ObjectType.NonActionSirens, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L5030
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 83, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L5033
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 47, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L5036
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 56, new Point(-1, -1), Mp2ObjectType.NonActionSirens) { AnimationFrames = 8 }); // L5039
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 65, new Point(0, -1), Mp2ObjectType.NonActionSirens) { AnimationFrames = 8 }); // L5042
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 74, new Point(1, -1), Mp2ObjectType.NonActionSirens) { AnimationFrames = 8 }); // L5045
            objects.Add(info); // L5048
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Barrel); // L5053
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 248, new Point(0, 0), Mp2ObjectType.Barrel, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5054
            objects.Add(info); // L5057
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Abyss); // L5063
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 89, new Point(0, 0), Mp2ObjectType.Abyss, ObjectLayerType.BackgroundLayer) { AnimationFrames = 12 }); // L5064
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 76, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 12 }); // L5066
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 102, new Point(1, 0), Mp2ObjectType.Abyss, ObjectLayerType.BackgroundLayer) { AnimationFrames = 12 }); // L5068
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 115, new Point(2, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 12 }); // L5070
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 24, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 12 }); // L5072
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 37, new Point(0, -1), Mp2ObjectType.Abyss, ObjectLayerType.BackgroundLayer) { AnimationFrames = 12 }); // L5074
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 50, new Point(1, -1), Mp2ObjectType.Abyss, ObjectLayerType.BackgroundLayer) { AnimationFrames = 12 }); // L5076
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 63, new Point(2, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 12 }); // L5078
            objects.Add(info); // L5081
        }
    }
    /// <summary>
    /// <c>populateAdventureMiscellaneous</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:5085-5863</c>): the remaining adventure objects (heroes, ships, dwellings, shrines, obelisks, tents, terrains, barrier, ...).
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateAdventureMiscellaneous(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.Graveyard); // L5091
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 208, new Point(0, 0), Mp2ObjectType.Graveyard, ObjectLayerType.ObjectLayer)); // L5092
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 209, new Point(1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5093
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 207, new Point(-1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5094
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 206, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5095
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 205, new Point(1, -1), Mp2ObjectType.NonActionGraveyard)); // L5097
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 204, new Point(0, -1), Mp2ObjectType.NonActionGraveyard)); // L5098
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 203, new Point(-1, -1), Mp2ObjectType.NonActionGraveyard)); // L5099
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 202, new Point(-2, -1), Mp2ObjectType.None)); // L5100
            objects.Add(info); // L5102
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Graveyard); // L5107
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 209, new Point(0, 0), Mp2ObjectType.Graveyard, ObjectLayerType.ObjectLayer)); // L5108
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 210, new Point(1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5109
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 208, new Point(-1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5110
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 207, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5111
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 206, new Point(1, -1), Mp2ObjectType.NonActionGraveyard)); // L5113
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 205, new Point(0, -1), Mp2ObjectType.NonActionGraveyard)); // L5114
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 204, new Point(-1, -1), Mp2ObjectType.NonActionGraveyard)); // L5115
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 203, new Point(-2, -1), Mp2ObjectType.None)); // L5116
            objects.Add(info); // L5118
        }
        {
            ObjectInfo info = new(Mp2ObjectType.HillFort); // L5123
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 4, new Point(0, 0), Mp2ObjectType.HillFort, ObjectLayerType.ObjectLayer)); // L5124
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 3, new Point(-1, 0), Mp2ObjectType.NonActionHillFort, ObjectLayerType.ObjectLayer)); // L5125
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 2, new Point(-2, 0), Mp2ObjectType.NonActionHillFort, ObjectLayerType.ObjectLayer)); // L5126
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 0, new Point(-1, -1), Mp2ObjectType.NonActionHillFort)); // L5128
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 1, new Point(0, -1), Mp2ObjectType.NonActionHillFort)); // L5129
            objects.Add(info); // L5131
        }
        {
            ObjectInfo info = new(Mp2ObjectType.HillFort); // L5136
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 135, new Point(0, 0), Mp2ObjectType.HillFort, ObjectLayerType.ObjectLayer)); // L5137
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 134, new Point(-1, 0), Mp2ObjectType.NonActionHillFort, ObjectLayerType.ObjectLayer)); // L5138
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 133, new Point(-2, 0), Mp2ObjectType.NonActionHillFort, ObjectLayerType.ObjectLayer)); // L5139
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 131, new Point(-1, -1), Mp2ObjectType.NonActionHillFort)); // L5141
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 132, new Point(0, -1), Mp2ObjectType.NonActionHillFort)); // L5142
            objects.Add(info); // L5144
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Windmill); // L5149
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 55, new Point(0, 0), Mp2ObjectType.Windmill, ObjectLayerType.ObjectLayer) { AnimationFrames = 3 }); // L5150
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 59, new Point(1, 0), Mp2ObjectType.NonActionWindmill, ObjectLayerType.ObjectLayer) { AnimationFrames = 3 }); // L5152
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 31, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5155
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 35, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5157
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 47, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5159
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 51, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5161
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 23, new Point(0, -2), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5164
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 27, new Point(1, -2), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5166
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 39, new Point(0, -1), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5168
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 43, new Point(1, -1), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5170
            objects.Add(info); // L5173
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Windmill); // L5178
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 128, new Point(0, 0), Mp2ObjectType.Windmill, ObjectLayerType.ObjectLayer) { AnimationFrames = 3 }); // L5179
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 132, new Point(1, 0), Mp2ObjectType.NonActionWindmill, ObjectLayerType.ObjectLayer) { AnimationFrames = 3 }); // L5181
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 104, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5184
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 108, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5186
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 120, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5188
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 124, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5190
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 96, new Point(0, -2), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5193
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 100, new Point(1, -2), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5195
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 112, new Point(0, -1), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5197
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 116, new Point(1, -1), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5199
            objects.Add(info); // L5202
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Windmill); // L5207
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 185, new Point(0, 0), Mp2ObjectType.Windmill, ObjectLayerType.ObjectLayer) { AnimationFrames = 3 }); // L5208
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 189, new Point(1, 0), Mp2ObjectType.NonActionWindmill, ObjectLayerType.ObjectLayer) { AnimationFrames = 3 }); // L5210
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 161, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5213
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 165, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5215
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 177, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5217
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 181, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 3 }); // L5219
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 153, new Point(0, -2), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5222
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 157, new Point(1, -2), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5224
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 169, new Point(0, -1), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5226
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 173, new Point(1, -1), Mp2ObjectType.NonActionWindmill) { AnimationFrames = 3 }); // L5228
            objects.Add(info); // L5231
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Oracle); // L5236
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 126, new Point(0, 0), Mp2ObjectType.Oracle, ObjectLayerType.ObjectLayer)); // L5237
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 125, new Point(-1, 0), Mp2ObjectType.Oracle, ObjectLayerType.ObjectLayer)); // L5238
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 124, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5240
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 122, new Point(-1, -1), Mp2ObjectType.NonActionOracle)); // L5242
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 123, new Point(0, -1), Mp2ObjectType.NonActionOracle)); // L5243
            objects.Add(info); // L5245
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Oracle); // L5250
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 198, new Point(0, 0), Mp2ObjectType.Oracle, ObjectLayerType.ObjectLayer)); // L5251
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 197, new Point(-1, 0), Mp2ObjectType.Oracle, ObjectLayerType.ObjectLayer)); // L5252
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 196, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5254
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 193, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5255
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 194, new Point(-1, -1), Mp2ObjectType.NonActionOracle)); // L5257
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 195, new Point(0, -1), Mp2ObjectType.NonActionOracle)); // L5258
            objects.Add(info); // L5260
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5265
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 129, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5266
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 128, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5268
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 127, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5270
            objects.Add(info); // L5272
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5277
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 141, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5278
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 140, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5280
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 139, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5282
            objects.Add(info); // L5284
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5289
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 216, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5290
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 215, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5292
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 214, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5294
            objects.Add(info); // L5296
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5301
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 110, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5302
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 109, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5304
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 108, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5306
            objects.Add(info); // L5308
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5313
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 104, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5314
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 103, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5316
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 102, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5318
            objects.Add(info); // L5320
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5325
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 238, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5326
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 237, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5328
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 236, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5330
            objects.Add(info); // L5332
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Obelisk); // L5337
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 201, new Point(0, 0), Mp2ObjectType.Obelisk, ObjectLayerType.ObjectLayer)); // L5338
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 200, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5340
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 199, new Point(0, -1), Mp2ObjectType.NonActionObelisk)); // L5342
            objects.Add(info); // L5344
        }
        {
            ObjectInfo info = new(Mp2ObjectType.LeanTo); // L5349
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 13, new Point(0, 0), Mp2ObjectType.LeanTo, ObjectLayerType.ObjectLayer)); // L5350
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 12, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5352
            objects.Add(info); // L5354
        }
        {
            ObjectInfo info = new(Mp2ObjectType.LeanTo); // L5359
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 154, new Point(0, 0), Mp2ObjectType.LeanTo, ObjectLayerType.ObjectLayer)); // L5360
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 153, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5362
            objects.Add(info); // L5364
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sign); // L5369
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 143, new Point(0, 0), Mp2ObjectType.Sign, ObjectLayerType.ObjectLayer)); // L5370
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 142, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5372
            objects.Add(info); // L5374
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sign); // L5379
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 140, new Point(0, 0), Mp2ObjectType.Sign, ObjectLayerType.ObjectLayer)); // L5380
            objects.Add(info); // L5382
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sign); // L5387
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 117, new Point(0, 0), Mp2ObjectType.Sign, ObjectLayerType.ObjectLayer)); // L5388
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 116, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5390
            objects.Add(info); // L5392
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sign); // L5397
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 119, new Point(0, 0), Mp2ObjectType.Sign, ObjectLayerType.ObjectLayer)); // L5398
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 118, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5400
            objects.Add(info); // L5402
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sign); // L5407
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 114, new Point(0, 0), Mp2ObjectType.Sign, ObjectLayerType.ObjectLayer)); // L5408
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 113, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5410
            objects.Add(info); // L5412
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterWheel); // L5417
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 191, new Point(0, 0), Mp2ObjectType.WaterWheel, ObjectLayerType.ObjectLayer)); // L5418
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 177, new Point(-2, 0), Mp2ObjectType.NonActionWaterWheel, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5419
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 184, new Point(-1, 0), Mp2ObjectType.NonActionWaterWheel, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5421
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 161, new Point(-1, -2), Mp2ObjectType.NonActionWaterWheel)); // L5424
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 162, new Point(-2, -1), Mp2ObjectType.NonActionWaterWheel) { AnimationFrames = 6 }); // L5425
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 169, new Point(-1, -1), Mp2ObjectType.NonActionWaterWheel) { AnimationFrames = 6 }); // L5427
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 176, new Point(0, -1), Mp2ObjectType.NonActionWaterWheel)); // L5429
            objects.Add(info); // L5431
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterWheel); // L5436
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 112, new Point(0, 0), Mp2ObjectType.WaterWheel, ObjectLayerType.ObjectLayer)); // L5437
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 98, new Point(-2, 0), Mp2ObjectType.NonActionWaterWheel, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5438
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 105, new Point(-1, 0), Mp2ObjectType.NonActionWaterWheel, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5440
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 82, new Point(-1, -2), Mp2ObjectType.NonActionWaterWheel)); // L5443
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 83, new Point(-2, -1), Mp2ObjectType.NonActionWaterWheel) { AnimationFrames = 6 }); // L5444
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 90, new Point(-1, -1), Mp2ObjectType.NonActionWaterWheel) { AnimationFrames = 6 }); // L5446
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 97, new Point(0, -1), Mp2ObjectType.NonActionWaterWheel)); // L5448
            objects.Add(info); // L5450
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Wagon); // L5455
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 74, new Point(0, 0), Mp2ObjectType.Wagon, ObjectLayerType.ObjectLayer)); // L5456
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 73, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5457
            objects.Add(info); // L5459
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WitchsHut); // L5464
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 22, new Point(0, 0), Mp2ObjectType.WitchsHut, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5465
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 14, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L5468
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 21, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5470
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 0, new Point(0, -2), Mp2ObjectType.NonActionWitchsHut) { AnimationFrames = 6 }); // L5472
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 7, new Point(0, -1), Mp2ObjectType.NonActionWitchsHut) { AnimationFrames = 6 }); // L5474
            objects.Add(info); // L5477
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DaemonCave); // L5482
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 115, new Point(0, 0), Mp2ObjectType.DaemonCave, ObjectLayerType.ObjectLayer)); // L5483
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 114, new Point(-1, 0), Mp2ObjectType.NonActionDaemonCave, ObjectLayerType.ObjectLayer)); // L5484
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 113, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5486
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 111, new Point(-1, -1), Mp2ObjectType.NonActionDaemonCave)); // L5488
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 112, new Point(0, -1), Mp2ObjectType.NonActionDaemonCave)); // L5489
            objects.Add(info); // L5491
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DaemonCave); // L5496
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 117, new Point(0, 0), Mp2ObjectType.DaemonCave, ObjectLayerType.ObjectLayer)); // L5497
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 116, new Point(-1, 0), Mp2ObjectType.NonActionDaemonCave, ObjectLayerType.ObjectLayer)); // L5498
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 115, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5500
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 113, new Point(-1, -1), Mp2ObjectType.NonActionDaemonCave)); // L5502
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 114, new Point(0, -1), Mp2ObjectType.NonActionDaemonCave)); // L5503
            objects.Add(info); // L5505
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Pyramid); // L5509
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 82, new Point(0, 0), Mp2ObjectType.Pyramid, ObjectLayerType.ObjectLayer)); // L5510
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 81, new Point(-1, 0), Mp2ObjectType.NonActionPyramid, ObjectLayerType.ObjectLayer)); // L5511
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 80, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5513
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 77, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5514
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 78, new Point(-1, -1), Mp2ObjectType.NonActionPyramid)); // L5516
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 79, new Point(0, -1), Mp2ObjectType.NonActionPyramid)); // L5517
            objects.Add(info); // L5519
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Skeleton); // L5524
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 84, new Point(0, 0), Mp2ObjectType.Skeleton, ObjectLayerType.ObjectLayer)); // L5525
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 83, new Point(-1, 0), Mp2ObjectType.NonActionSkeleton, ObjectLayerType.ObjectLayer)); // L5526
            objects.Add(info); // L5528
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Sphinx); // L5533
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 87, new Point(0, 0), Mp2ObjectType.Sphinx, ObjectLayerType.ObjectLayer)); // L5534
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 88, new Point(1, 0), Mp2ObjectType.NonActionSphinx, ObjectLayerType.ObjectLayer)); // L5535
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 86, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5537
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 85, new Point(0, -1), Mp2ObjectType.NonActionSphinx)); // L5539
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 131, new Point(1, -1), Mp2ObjectType.NonActionSphinx)); // L5540
            objects.Add(info); // L5542
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TradingPost); // L5547
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 213, new Point(0, 0), Mp2ObjectType.TradingPost, ObjectLayerType.ObjectLayer)); // L5548
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 202, new Point(-1, 0), Mp2ObjectType.NonActionTradingPost, ObjectLayerType.ObjectLayer) { AnimationFrames = 10 }); // L5549
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 201, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5552
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 190, new Point(0, -1), Mp2ObjectType.NonActionTradingPost) { AnimationFrames = 10 }); // L5554
            objects.Add(info); // L5557
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TradingPost); // L5562
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 111, new Point(0, 0), Mp2ObjectType.TradingPost, ObjectLayerType.ObjectLayer)); // L5563
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 104, new Point(-1, 0), Mp2ObjectType.NonActionTradingPost, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5564
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 97, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L5567
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 90, new Point(0, -1), Mp2ObjectType.NonActionTradingPost) { AnimationFrames = 6 }); // L5570
            objects.Add(info); // L5573
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lighthouse); // L5578
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 73, new Point(0, 0), Mp2ObjectType.Lighthouse, ObjectLayerType.ObjectLayer)); // L5579
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 60, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5581
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 71, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5582
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 72, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5583
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 59, new Point(0, -2), Mp2ObjectType.NonActionLighthouse)); // L5585
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 61, new Point(0, -1), Mp2ObjectType.NonActionLighthouse) { AnimationFrames = 9 }); // L5586
            objects.Add(info); // L5589
        }
        {
            ObjectInfo info = new(Mp2ObjectType.StoneLiths); // L5594
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 116, new Point(0, 0), Mp2ObjectType.StoneLiths, ObjectLayerType.ObjectLayer)); // L5595
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 115, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5597
            objects.Add(info); // L5599
        }
        for (uint count = 0; count < 2; ++count) // L5603
        {
            uint offset = 117 + count * 3; // L5604
            ObjectInfo info = new(Mp2ObjectType.StoneLiths); // L5605
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, offset + 2, new Point(0, 0), Mp2ObjectType.StoneLiths, ObjectLayerType.ObjectLayer)); // L5606
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, offset + 1, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5608
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, offset + 0, new Point(0, -1), Mp2ObjectType.NonActionStoneLiths)); // L5610
            objects.Add(info); // L5612
        }
        {
            ObjectInfo info = new(Mp2ObjectType.StoneLiths); // L5617
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 232, new Point(0, 0), Mp2ObjectType.StoneLiths, ObjectLayerType.ObjectLayer)); // L5618
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 233, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5620
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 234, new Point(0, -1), Mp2ObjectType.NonActionStoneLiths)); // L5622
            objects.Add(info); // L5624
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Event); // L5629
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 163, new Point(0, 0), Mp2ObjectType.Event, ObjectLayerType.ObjectLayer)); // L5630
            objects.Add(info); // L5632
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FreemansFoundry); // L5637
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 188, new Point(0, 0), Mp2ObjectType.FreemansFoundry, ObjectLayerType.ObjectLayer)); // L5638
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 187, new Point(-1, 0), Mp2ObjectType.NonActionFreemansFoundry, ObjectLayerType.ObjectLayer)); // L5639
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 180, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L5641
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 166, new Point(-1, -1), Mp2ObjectType.NonActionFreemansFoundry) { AnimationFrames = 6 }); // L5644
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 173, new Point(0, -1), Mp2ObjectType.NonActionFreemansFoundry) { AnimationFrames = 6 }); // L5646
            objects.Add(info); // L5649
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MagicGarden); // L5654
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 190, new Point(0, 0), Mp2ObjectType.MagicGarden, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5655
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 189, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5658
            objects.Add(info); // L5660
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ObservationTower); // L5665
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 201, new Point(0, 0), Mp2ObjectType.ObservationTower, ObjectLayerType.ObjectLayer)); // L5666
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 199, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5668
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 200, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5669
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 198, new Point(0, -1), Mp2ObjectType.NonActionObservationTower)); // L5671
            objects.Add(info); // L5673
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ObservationTower); // L5678
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 235, new Point(0, 0), Mp2ObjectType.ObservationTower, ObjectLayerType.ObjectLayer)); // L5679
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 199, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5681
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 200, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5682
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 198, new Point(0, -1), Mp2ObjectType.NonActionObservationTower)); // L5684
            objects.Add(info); // L5686
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ObservationTower); // L5691
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 236, new Point(0, 0), Mp2ObjectType.ObservationTower, ObjectLayerType.ObjectLayer)); // L5692
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 199, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5694
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 200, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5695
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 237, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L5696
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 198, new Point(0, -1), Mp2ObjectType.NonActionObservationTower)); // L5698
            objects.Add(info); // L5700
        }
        {
            ObjectInfo info = new(Mp2ObjectType.ObservationTower); // L5705
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 238, new Point(0, 0), Mp2ObjectType.ObservationTower, ObjectLayerType.ObjectLayer)); // L5706
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 199, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5708
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 200, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5709
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 239, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L5710
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 240, new Point(0, -1), Mp2ObjectType.NonActionObservationTower)); // L5712
            objects.Add(info); // L5714
        }
        {
            ObjectInfo info = new(Mp2ObjectType.AlchemistTower); // L5719
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 3, new Point(0, 0), Mp2ObjectType.AlchemistTower, ObjectLayerType.ObjectLayer)); // L5720
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 1, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5722
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc1, 2, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5723
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc1, 0, new Point(0, -1), Mp2ObjectType.NonActionAlchemistTower)); // L5725
            objects.Add(info); // L5727
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Stables); // L5732
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 4, new Point(0, 0), Mp2ObjectType.Stables, ObjectLayerType.ObjectLayer)); // L5733
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 3, new Point(-1, 0), Mp2ObjectType.NonActionStables, ObjectLayerType.ObjectLayer)); // L5734
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 2, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5736
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 0, new Point(-1, -1), Mp2ObjectType.NonActionStables)); // L5738
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 1, new Point(0, -1), Mp2ObjectType.NonActionStables)); // L5739
            objects.Add(info); // L5741
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Jail); // L5746
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 9, new Point(0, 0), Mp2ObjectType.Jail, ObjectLayerType.ObjectLayer)); // L5747
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 7, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5749
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 8, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5750
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 5, new Point(-1, -1), Mp2ObjectType.NonActionJail)); // L5752
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc2, 6, new Point(0, -1), Mp2ObjectType.NonActionJail)); // L5753
            objects.Add(info); // L5755
        }
        {
            ObjectInfo info = new(Mp2ObjectType.HutOfMagi); // L5760
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 30, new Point(0, 0), Mp2ObjectType.HutOfMagi, ObjectLayerType.ObjectLayer)); // L5761
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 0, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L5763
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 9, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5765
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 20, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L5766
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 29, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5768
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 31, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L5769
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc3, 10, new Point(0, -1), Mp2ObjectType.NonActionHutOfMagi) { AnimationFrames = 8 }); // L5771
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc3, 19, new Point(1, -1), Mp2ObjectType.NonActionHutOfMagi)); // L5773
            objects.Add(info); // L5775
        }
        {
            ObjectInfo info = new(Mp2ObjectType.EyeOfMagi); // L5780
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 50, new Point(0, 0), Mp2ObjectType.EyeOfMagi, ObjectLayerType.ObjectLayer) { AnimationFrames = 8 }); // L5781
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, 41, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 8 }); // L5784
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc3, 32, new Point(0, -1), Mp2ObjectType.NonActionEyeOfMagi) { AnimationFrames = 8 }); // L5787
            objects.Add(info); // L5790
        }
        for (uint count = 0; count < 8; ++count) // L5794
        {
            uint offset = 59 + count * 6; // L5795
            ObjectInfo info = new(Mp2ObjectType.Barrier); // L5796
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, offset + 1, new Point(0, 0), Mp2ObjectType.Barrier, ObjectLayerType.ObjectLayer) { AnimationFrames = 4 }); // L5797
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5800
            info.Metadata[0] = count + 1; // L5803
            objects.Add(info); // L5805
        }
        for (uint count = 0; count < 8; ++count) // L5809
        {
            uint offset = 107 + count * 4; // L5810
            ObjectInfo info = new(Mp2ObjectType.TravellerTent); // L5811
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, offset + 3, new Point(0, 0), Mp2ObjectType.TravellerTent, ObjectLayerType.ObjectLayer)); // L5812
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, offset + 1, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5814
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc3, offset + 2, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5815
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.XLoc3, offset + 0, new Point(0, -1), Mp2ObjectType.NonActionTravellerTent)); // L5817
            info.Metadata[0] = count + 1; // L5820
            objects.Add(info); // L5822
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Graveyard); // L5827
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 58, new Point(0, 0), Mp2ObjectType.Graveyard, ObjectLayerType.ObjectLayer)); // L5828
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 57, new Point(-1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5829
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 56, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5830
            objects.Add(info); // L5832
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Graveyard); // L5837
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 160, new Point(0, 0), Mp2ObjectType.Graveyard, ObjectLayerType.ObjectLayer)); // L5838
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 159, new Point(-1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5839
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 158, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5840
            objects.Add(info); // L5842
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Graveyard); // L5847
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 122, new Point(0, 0), Mp2ObjectType.Graveyard, ObjectLayerType.ObjectLayer)); // L5848
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 121, new Point(-1, 0), Mp2ObjectType.NonActionGraveyard, ObjectLayerType.ObjectLayer)); // L5849
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 120, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L5850
            objects.Add(info); // L5852
        }
        {
            ObjectInfo info = new(Mp2ObjectType.BlackCat); // L5857
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 241, new Point(0, 0), Mp2ObjectType.BlackCat, ObjectLayerType.ObjectLayer) { AnimationFrames = 6 }); // L5858
            objects.Add(info); // L5861
        }
    }

    /// <summary>
    /// <c>populateRoads</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:48-1111</c>): roads: 513 entries (256+ direction variants, the castle entrance at 512 and the duplicated 192..255 block) on the terrain layer
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateRoads(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        for (int i = 0; i < 513; ++i) // L55
        {
            objects.Add(new ObjectInfo(Mp2ObjectType.None));
        }
        objects[512].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 31, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L57
        objects[0].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L60
        objects[0].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L61
        objects[0].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L62
        objects[0].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L63
        objects[0].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L64
        objects[0].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L65
        objects[256].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L66
        objects[256].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L67
        objects[256].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L68
        objects[256].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L69
        objects[256].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L70
        objects[256].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L71
        objects[1].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 17, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L74
        objects[1].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L75
        objects[1].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L76
        objects[1].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L77
        objects[1].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L78
        objects[257].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 29, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L79
        objects[257].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L80
        objects[257].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L81
        objects[257].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L82
        objects[257].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L83
        objects[2].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 0, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L87
        objects[258].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 26, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L88
        objects[3].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L92
        objects[259].CopyFrom(objects[3]); // L93
        objects[4].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 18, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L96
        objects[4].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L97
        objects[4].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L98
        objects[4].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L99
        objects[4].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L100
        objects[260].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 30, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L101
        objects[260].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L102
        objects[260].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L103
        objects[260].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L104
        objects[260].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L105
        objects[5].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 42, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L108
        objects[5].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L109
        objects[5].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L110
        objects[261].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 42, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L111
        objects[261].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L112
        objects[261].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L113
        objects[6].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L116
        objects[262].CopyFrom(objects[6]); // L117
        objects[7].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 4, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L120
        objects[263].CopyFrom(objects[7]); // L121
        objects[8].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L124
        objects[8].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L125
        objects[8].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L126
        objects[8].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L127
        objects[264].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L128
        objects[264].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L129
        objects[264].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L130
        objects[264].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L131
        objects[9].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 17, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L134
        objects[9].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L135
        objects[9].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L136
        objects[265].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 29, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L137
        objects[265].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L138
        objects[265].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L139
        objects[10].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L142
        objects[10].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L143
        objects[266].CopyFrom(objects[10]); // L144
        objects[11].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 43, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L147
        objects[11].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L148
        objects[267].CopyFrom(objects[11]); // L149
        objects[12].CopyFrom(objects[8]); // L152
        objects[268].CopyFrom(objects[264]); // L153
        objects[13].CopyFrom(objects[9]); // L156
        objects[269].CopyFrom(objects[265]); // L157
        objects[14].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 45, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L160
        objects[14].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L161
        objects[270].CopyFrom(objects[14]); // L162
        objects[15].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L166
        objects[15].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L167
        objects[15].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L168
        objects[271].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L169
        objects[271].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L170
        objects[271].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L171
        objects[16].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 17, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L174
        objects[16].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L175
        objects[16].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L176
        objects[16].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L177
        objects[16].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L178
        objects[272].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 29, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L179
        objects[272].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L180
        objects[272].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L181
        objects[272].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L182
        objects[272].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L183
        objects[17].CopyFrom(objects[9]); // L186
        objects[273].CopyFrom(objects[265]); // L187
        objects[18].CopyFrom(objects[10]); // L190
        objects[274].CopyFrom(objects[266]); // L191
        objects[19].CopyFrom(objects[11]); // L194
        objects[275].CopyFrom(objects[267]); // L195
        objects[20].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L198
        objects[20].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L199
        objects[20].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L200
        objects[276].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L201
        objects[276].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L202
        objects[276].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L203
        objects[21].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 34, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L206
        objects[21].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L207
        objects[21].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L208
        objects[21].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L209
        objects[277].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 35, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L210
        objects[277].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L211
        objects[277].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L212
        objects[277].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L213
        objects[22].CopyFrom(objects[14]); // L216
        objects[278].CopyFrom(objects[270]); // L217
        objects[23].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L221
        objects[23].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L222
        objects[23].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L223
        objects[279].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L224
        objects[279].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L225
        objects[279].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L226
        objects[24].CopyFrom(objects[8]); // L229
        objects[280].CopyFrom(objects[264]); // L230
        objects[25].CopyFrom(objects[9]); // L233
        objects[281].CopyFrom(objects[265]); // L234
        objects[26].CopyFrom(objects[10]); // L237
        objects[282].CopyFrom(objects[266]); // L238
        objects[27].CopyFrom(objects[11]); // L242
        objects[283].CopyFrom(objects[267]); // L243
        objects[28].CopyFrom(objects[12]); // L246
        objects[284].CopyFrom(objects[268]); // L247
        objects[29].CopyFrom(objects[13]); // L250
        objects[285].CopyFrom(objects[269]); // L251
        objects[30].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L255
        objects[30].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L256
        objects[30].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L257
        objects[286].CopyFrom(objects[30]); // L258
        objects[31].CopyFrom(objects[23]); // L262
        objects[287].CopyFrom(objects[279]); // L263
        objects[32].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 0, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L266
        objects[288].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 26, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L267
        objects[33].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 12, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L270
        objects[33].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L271
        objects[289].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 12, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L272
        objects[289].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L273
        objects[34].CopyFrom(objects[32]); // L276
        objects[290].CopyFrom(objects[288]); // L277
        objects[35].CopyFrom(objects[3]); // L280
        objects[291].CopyFrom(objects[259]); // L281
        objects[36].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 9, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L284
        objects[36].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L285
        objects[292].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 9, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L286
        objects[292].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L287
        objects[37].CopyFrom(objects[5]); // L290
        objects[293].CopyFrom(objects[261]); // L291
        objects[38].CopyFrom(objects[6]); // L294
        objects[294].CopyFrom(objects[262]); // L295
        objects[39].CopyFrom(objects[7]); // L298
        objects[295].CopyFrom(objects[263]); // L299
        objects[40].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L302
        objects[40].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L303
        objects[40].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L304
        objects[40].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L305
        objects[296].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L306
        objects[296].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L307
        objects[296].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L308
        objects[296].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L309
        objects[41].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 47, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L312
        objects[41].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L313
        objects[41].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L314
        objects[297].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 47, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L315
        objects[297].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L316
        objects[297].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L317
        objects[42].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L320
        objects[298].CopyFrom(objects[42]); // L321
        objects[43].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L325
        objects[43].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L326
        objects[299].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L327
        objects[299].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L328
        objects[44].CopyFrom(objects[8]); // L331
        objects[300].CopyFrom(objects[264]); // L332
        objects[45].CopyFrom(objects[41]); // L335
        objects[301].CopyFrom(objects[297]); // L336
        objects[46].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L340
        objects[46].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L341
        objects[302].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L342
        objects[302].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L343
        objects[47].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L347
        objects[47].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 4, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L348
        objects[303].CopyFrom(objects[47]); // L349
        objects[48].CopyFrom(objects[32]); // L352
        objects[304].CopyFrom(objects[288]); // L353
        objects[49].CopyFrom(objects[33]); // L356
        objects[305].CopyFrom(objects[289]); // L357
        objects[50].CopyFrom(objects[32]); // L360
        objects[306].CopyFrom(objects[288]); // L361
        objects[51].CopyFrom(objects[35]); // L364
        objects[307].CopyFrom(objects[291]); // L365
        objects[52].CopyFrom(objects[36]); // L368
        objects[308].CopyFrom(objects[292]); // L369
        objects[53].CopyFrom(objects[37]); // L372
        objects[309].CopyFrom(objects[293]); // L373
        objects[54].CopyFrom(objects[38]); // L376
        objects[310].CopyFrom(objects[294]); // L377
        objects[55].CopyFrom(objects[39]); // L380
        objects[311].CopyFrom(objects[295]); // L381
        objects[56].CopyFrom(objects[40]); // L384
        objects[312].CopyFrom(objects[296]); // L385
        objects[57].CopyFrom(objects[41]); // L388
        objects[313].CopyFrom(objects[297]); // L389
        objects[58].CopyFrom(objects[42]); // L392
        objects[314].CopyFrom(objects[298]); // L393
        objects[59].CopyFrom(objects[43]); // L396
        objects[315].CopyFrom(objects[299]); // L397
        objects[60].CopyFrom(objects[44]); // L400
        objects[316].CopyFrom(objects[300]); // L401
        objects[61].CopyFrom(objects[45]); // L404
        objects[317].CopyFrom(objects[301]); // L405
        objects[62].CopyFrom(objects[46]); // L408
        objects[318].CopyFrom(objects[302]); // L409
        objects[63].CopyFrom(objects[47]); // L412
        objects[319].CopyFrom(objects[303]); // L413
        objects[64].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 18, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L416
        objects[64].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L417
        objects[64].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L418
        objects[64].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L419
        objects[64].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L420
        objects[320].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 30, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L421
        objects[320].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L422
        objects[320].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L423
        objects[320].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L424
        objects[320].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L425
        objects[65].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L428
        objects[65].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L429
        objects[65].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L430
        objects[321].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L431
        objects[321].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L432
        objects[321].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L433
        objects[66].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L436
        objects[66].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L437
        objects[322].CopyFrom(objects[66]); // L438
        objects[67].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 46, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L441
        objects[67].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L442
        objects[323].CopyFrom(objects[67]); // L443
        objects[68].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 18, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L446
        objects[68].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L447
        objects[68].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L448
        objects[324].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 30, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L449
        objects[324].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L450
        objects[324].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L451
        objects[69].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 38, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L454
        objects[69].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L455
        objects[69].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L456
        objects[69].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L457
        objects[325].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 39, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L458
        objects[325].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L459
        objects[325].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L460
        objects[325].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L461
        objects[70].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 44, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L464
        objects[70].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L465
        objects[326].CopyFrom(objects[70]); // L466
        objects[71].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L470
        objects[71].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L471
        objects[71].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L472
        objects[327].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L473
        objects[327].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L474
        objects[327].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L475
        objects[72].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L478
        objects[72].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L479
        objects[328].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L480
        objects[328].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L481
        objects[73].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L485
        objects[73].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L486
        objects[73].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 17, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L487
        objects[73].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L488
        objects[73].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L489
        objects[329].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L490
        objects[329].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L491
        objects[329].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 29, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L492
        objects[329].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L493
        objects[329].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L494
        objects[74].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 3, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L497
        objects[74].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L498
        objects[330].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 3, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L499
        objects[330].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L500
        objects[75].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L504
        objects[75].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L505
        objects[75].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L506
        objects[331].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L507
        objects[331].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L508
        objects[331].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L509
        objects[76].CopyFrom(objects[72]); // L512
        objects[332].CopyFrom(objects[328]); // L513
        objects[77].CopyFrom(objects[73]); // L516
        objects[333].CopyFrom(objects[329]); // L517
        objects[78].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L521
        objects[78].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L522
        objects[78].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L523
        objects[334].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L524
        objects[334].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L525
        objects[334].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L526
        objects[79].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L530
        objects[79].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 4, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L531
        objects[79].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L532
        objects[335].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L533
        objects[335].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 4, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L534
        objects[335].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L535
        objects[80].CopyFrom(objects[72]); // L538
        objects[336].CopyFrom(objects[328]); // L539
        objects[81].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 36, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L542
        objects[81].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L543
        objects[81].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L544
        objects[81].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L545
        objects[337].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 37, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L546
        objects[337].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L547
        objects[337].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L548
        objects[337].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L549
        objects[82].CopyFrom(objects[74]); // L552
        objects[338].CopyFrom(objects[330]); // L553
        objects[83].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L557
        objects[83].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L558
        objects[83].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L559
        objects[83].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L560
        objects[83].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L561
        objects[339].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L562
        objects[339].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L563
        objects[339].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L564
        objects[339].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L565
        objects[339].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L566
        objects[84].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 40, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L569
        objects[84].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L570
        objects[84].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L571
        objects[84].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L572
        objects[340].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 41, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L573
        objects[340].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L574
        objects[340].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L575
        objects[340].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L576
        objects[85].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 32, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L579
        objects[85].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L580
        objects[85].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L581
        objects[85].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L582
        objects[85].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L583
        objects[341].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 33, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L584
        objects[341].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L585
        objects[341].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L586
        objects[341].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L587
        objects[341].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L588
        objects[86].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L592
        objects[86].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L593
        objects[86].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L594
        objects[86].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L595
        objects[86].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L596
        objects[342].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L597
        objects[342].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L598
        objects[342].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L599
        objects[342].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L600
        objects[342].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L601
        objects[87].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L605
        objects[87].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L606
        objects[87].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L607
        objects[87].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L608
        objects[87].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L609
        objects[343].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L610
        objects[343].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L611
        objects[343].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 7, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L612
        objects[343].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L613
        objects[343].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 8, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L614
        objects[88].CopyFrom(objects[72]); // L617
        objects[344].CopyFrom(objects[328]); // L618
        objects[89].CopyFrom(objects[73]); // L621
        objects[345].CopyFrom(objects[329]); // L622
        objects[90].CopyFrom(objects[74]); // L625
        objects[346].CopyFrom(objects[330]); // L626
        objects[91].CopyFrom(objects[75]); // L629
        objects[347].CopyFrom(objects[331]); // L630
        objects[92].CopyFrom(objects[72]); // L633
        objects[348].CopyFrom(objects[328]); // L634
        objects[93].CopyFrom(objects[73]); // L637
        objects[349].CopyFrom(objects[329]); // L638
        objects[94].CopyFrom(objects[78]); // L641
        objects[350].CopyFrom(objects[334]); // L642
        objects[95].CopyFrom(objects[79]); // L645
        objects[351].CopyFrom(objects[335]); // L646
        objects[96].CopyFrom(objects[32]); // L650
        objects[352].CopyFrom(objects[288]); // L651
        objects[97].CopyFrom(objects[33]); // L654
        objects[353].CopyFrom(objects[289]); // L655
        objects[98].CopyFrom(objects[32]); // L658
        objects[354].CopyFrom(objects[288]); // L659
        objects[99].CopyFrom(objects[35]); // L662
        objects[355].CopyFrom(objects[291]); // L663
        objects[100].CopyFrom(objects[36]); // L666
        objects[356].CopyFrom(objects[292]); // L667
        objects[101].CopyFrom(objects[5]); // L671
        objects[357].CopyFrom(objects[261]); // L672
        objects[102].CopyFrom(objects[38]); // L675
        objects[358].CopyFrom(objects[294]); // L676
        objects[103].CopyFrom(objects[7]); // L679
        objects[359].CopyFrom(objects[263]); // L680
        objects[104].CopyFrom(objects[40]); // L683
        objects[360].CopyFrom(objects[296]); // L684
        objects[105].CopyFrom(objects[41]); // L687
        objects[361].CopyFrom(objects[297]); // L688
        objects[106].CopyFrom(objects[42]); // L691
        objects[362].CopyFrom(objects[298]); // L692
        objects[107].CopyFrom(objects[43]); // L695
        objects[363].CopyFrom(objects[299]); // L696
        objects[108].CopyFrom(objects[8]); // L699
        objects[364].CopyFrom(objects[264]); // L700
        objects[109].CopyFrom(objects[41]); // L703
        objects[365].CopyFrom(objects[297]); // L704
        objects[110].CopyFrom(objects[46]); // L707
        objects[366].CopyFrom(objects[302]); // L708
        objects[111].CopyFrom(objects[47]); // L711
        objects[367].CopyFrom(objects[303]); // L712
        objects[112].CopyFrom(objects[32]); // L715
        objects[368].CopyFrom(objects[288]); // L716
        objects[113].CopyFrom(objects[33]); // L719
        objects[369].CopyFrom(objects[289]); // L720
        objects[114].CopyFrom(objects[32]); // L723
        objects[370].CopyFrom(objects[288]); // L724
        objects[115].CopyFrom(objects[35]); // L727
        objects[371].CopyFrom(objects[291]); // L728
        objects[116].CopyFrom(objects[36]); // L731
        objects[372].CopyFrom(objects[292]); // L732
        objects[117].CopyFrom(objects[5]); // L735
        objects[373].CopyFrom(objects[261]); // L736
        objects[118].CopyFrom(objects[38]); // L739
        objects[374].CopyFrom(objects[294]); // L740
        objects[119].CopyFrom(objects[7]); // L743
        objects[375].CopyFrom(objects[263]); // L744
        objects[120].CopyFrom(objects[40]); // L747
        objects[376].CopyFrom(objects[296]); // L748
        objects[121].CopyFrom(objects[41]); // L751
        objects[377].CopyFrom(objects[297]); // L752
        objects[122].CopyFrom(objects[42]); // L755
        objects[378].CopyFrom(objects[298]); // L756
        objects[123].CopyFrom(objects[43]); // L759
        objects[379].CopyFrom(objects[299]); // L760
        objects[124].CopyFrom(objects[8]); // L763
        objects[380].CopyFrom(objects[264]); // L764
        objects[125].CopyFrom(objects[45]); // L767
        objects[381].CopyFrom(objects[301]); // L768
        objects[126].CopyFrom(objects[46]); // L771
        objects[382].CopyFrom(objects[302]); // L772
        objects[127].CopyFrom(objects[47]); // L775
        objects[383].CopyFrom(objects[303]); // L776
        objects[128].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L779
        objects[128].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L780
        objects[128].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L781
        objects[128].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L782
        objects[384].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L783
        objects[384].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L784
        objects[384].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L785
        objects[384].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L786
        objects[129].CopyFrom(objects[128]); // L789
        objects[385].CopyFrom(objects[384]); // L790
        objects[130].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L793
        objects[130].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L794
        objects[386].CopyFrom(objects[130]); // L795
        objects[131].CopyFrom(objects[67]); // L798
        objects[387].CopyFrom(objects[323]); // L799
        objects[132].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 18, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L802
        objects[132].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L803
        objects[132].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L804
        objects[388].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 30, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L805
        objects[388].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L806
        objects[388].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L807
        objects[133].CopyFrom(objects[132]); // L810
        objects[389].CopyFrom(objects[388]); // L811
        objects[134].CopyFrom(objects[70]); // L814
        objects[390].CopyFrom(objects[326]); // L815
        objects[135].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L819
        objects[135].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L820
        objects[135].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L821
        objects[391].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L822
        objects[391].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 16, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L823
        objects[391].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L824
        objects[136].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L827
        objects[136].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L828
        objects[392].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L829
        objects[392].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L830
        objects[137].CopyFrom(objects[136]); // L833
        objects[393].CopyFrom(objects[392]); // L834
        objects[138].CopyFrom(objects[74]); // L837
        objects[394].CopyFrom(objects[330]); // L838
        objects[139].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L842
        objects[139].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L843
        objects[139].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L844
        objects[395].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L845
        objects[395].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L846
        objects[395].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L847
        objects[140].CopyFrom(objects[136]); // L850
        objects[396].CopyFrom(objects[392]); // L851
        objects[141].CopyFrom(objects[136]); // L854
        objects[397].CopyFrom(objects[392]); // L855
        objects[142].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L859
        objects[142].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L860
        objects[142].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L861
        objects[398].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L862
        objects[398].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L863
        objects[398].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L864
        objects[143].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 21, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L868
        objects[143].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L869
        objects[399].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 21, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L870
        objects[399].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L871
        objects[144].CopyFrom(objects[136]); // L874
        objects[400].CopyFrom(objects[392]); // L875
        objects[145].CopyFrom(objects[136]); // L878
        objects[401].CopyFrom(objects[392]); // L879
        objects[146].CopyFrom(objects[74]); // L882
        objects[402].CopyFrom(objects[330]); // L883
        objects[147].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L887
        objects[147].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L888
        objects[147].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L889
        objects[403].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L890
        objects[403].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L891
        objects[403].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L892
        objects[148].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L896
        objects[148].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 18, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L897
        objects[148].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L898
        objects[148].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L899
        objects[148].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L900
        objects[404].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L901
        objects[404].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 20, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L902
        objects[404].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 30, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L903
        objects[404].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L904
        objects[404].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L905
        objects[149].CopyFrom(objects[148]); // L908
        objects[405].CopyFrom(objects[404]); // L909
        objects[150].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L913
        objects[150].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L914
        objects[150].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L915
        objects[406].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L916
        objects[406].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L917
        objects[406].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L918
        objects[151].CopyFrom(objects[79]); // L921
        objects[407].CopyFrom(objects[335]); // L922
        objects[152].CopyFrom(objects[136]); // L925
        objects[408].CopyFrom(objects[392]); // L926
        objects[153].CopyFrom(objects[136]); // L929
        objects[409].CopyFrom(objects[392]); // L930
        objects[154].CopyFrom(objects[138]); // L933
        objects[410].CopyFrom(objects[394]); // L934
        objects[155].CopyFrom(objects[139]); // L937
        objects[411].CopyFrom(objects[395]); // L938
        objects[156].CopyFrom(objects[136]); // L941
        objects[412].CopyFrom(objects[392]); // L942
        objects[157].CopyFrom(objects[136]); // L945
        objects[413].CopyFrom(objects[392]); // L946
        objects[158].CopyFrom(objects[142]); // L949
        objects[414].CopyFrom(objects[398]); // L950
        objects[159].CopyFrom(objects[143]); // L953
        objects[415].CopyFrom(objects[399]); // L954
        objects[160].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L957
        objects[160].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 23, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L958
        objects[160].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L959
        objects[160].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L960
        objects[416].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L961
        objects[416].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 25, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L962
        objects[416].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L963
        objects[416].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L964
        objects[161].CopyFrom(objects[160]); // L967
        objects[417].CopyFrom(objects[416]); // L968
        objects[162].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 14, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L971
        objects[418].CopyFrom(objects[162]); // L972
        objects[163].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L976
        objects[163].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 14, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L977
        objects[419].CopyFrom(objects[163]); // L978
        objects[164].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 48, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L981
        objects[164].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 22, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L982
        objects[164].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L983
        objects[420].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 48, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L984
        objects[420].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 24, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L985
        objects[420].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 15, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L986
        objects[165].CopyFrom(objects[164]); // L989
        objects[421].CopyFrom(objects[420]); // L990
        objects[166].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 14, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L994
        objects[166].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L995
        objects[422].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L996
        objects[422].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 14, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L997
        objects[167].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1000
        objects[167].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 14, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1001
        objects[423].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 27, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1002
        objects[423].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 14, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1003
        objects[168].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1006
        objects[424].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1007
        objects[169].CopyFrom(objects[168]); // L1010
        objects[425].CopyFrom(objects[424]); // L1011
        objects[170].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 3, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1014
        objects[426].CopyFrom(objects[170]); // L1015
        objects[171].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1018
        objects[171].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1019
        objects[427].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1020
        objects[427].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 13, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1021
        objects[172].CopyFrom(objects[168]); // L1024
        objects[428].CopyFrom(objects[424]); // L1025
        objects[173].CopyFrom(objects[168]); // L1028
        objects[429].CopyFrom(objects[424]); // L1029
        objects[174].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1032
        objects[174].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1033
        objects[430].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1034
        objects[430].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 5, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1035
        objects[175].GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Road, 21, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L1038
        objects[431].CopyFrom(objects[175]); // L1039
        objects[176].CopyFrom(objects[160]); // L1042
        objects[432].CopyFrom(objects[416]); // L1043
        objects[177].CopyFrom(objects[160]); // L1046
        objects[433].CopyFrom(objects[416]); // L1047
        objects[178].CopyFrom(objects[162]); // L1050
        objects[434].CopyFrom(objects[418]); // L1051
        objects[179].CopyFrom(objects[163]); // L1054
        objects[435].CopyFrom(objects[419]); // L1055
        objects[180].CopyFrom(objects[164]); // L1058
        objects[436].CopyFrom(objects[420]); // L1059
        objects[181].CopyFrom(objects[164]); // L1062
        objects[437].CopyFrom(objects[420]); // L1063
        objects[182].CopyFrom(objects[166]); // L1066
        objects[438].CopyFrom(objects[422]); // L1067
        objects[183].CopyFrom(objects[167]); // L1070
        objects[439].CopyFrom(objects[423]); // L1071
        objects[184].CopyFrom(objects[168]); // L1074
        objects[440].CopyFrom(objects[424]); // L1075
        objects[185].CopyFrom(objects[168]); // L1078
        objects[441].CopyFrom(objects[424]); // L1079
        objects[186].CopyFrom(objects[170]); // L1082
        objects[442].CopyFrom(objects[426]); // L1083
        objects[187].CopyFrom(objects[171]); // L1086
        objects[443].CopyFrom(objects[427]); // L1087
        objects[188].CopyFrom(objects[168]); // L1090
        objects[444].CopyFrom(objects[424]); // L1091
        objects[189].CopyFrom(objects[168]); // L1094
        objects[445].CopyFrom(objects[424]); // L1095
        objects[190].CopyFrom(objects[174]); // L1098
        objects[446].CopyFrom(objects[430]); // L1099
        objects[191].CopyFrom(objects[175]); // L1102
        objects[447].CopyFrom(objects[431]); // L1103
        for (int i = 192; i < 256; ++i) // L1106
        {
            objects[i].CopyFrom(objects[i - 64]); // L1108
            objects[256 + i].CopyFrom(objects[256 + i - 64]); // L1109
        }
    }
    /// <summary>
    /// <c>populateLandscapeMountains</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:1125-1528</c>): landscape mountains: 8 ICN types (MTNMULT/MTNGRAS/MTNSNOW/MTNSWMP/MTNLAVA/MTNDSRT/MTNDIRT/MTNCRCK), big / medium / small mountains plus the MOUND / VOLCANO / DUNE objects
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateLandscapeMountains(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        foreach (Mp2ObjectIcnType type in new Mp2ObjectIcnType[] { Mp2ObjectIcnType.MtnMult, Mp2ObjectIcnType.MtnGras, Mp2ObjectIcnType.MtnSnow, Mp2ObjectIcnType.MtnSwmp, Mp2ObjectIcnType.MtnLava, Mp2ObjectIcnType.MtnDsrt, Mp2ObjectIcnType.MtnDirt, Mp2ObjectIcnType.MtnCrck }) // L1130
        {
            {
                ObjectInfo info = new(Mp2ObjectType.Mountains); // L1134
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 14, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1135
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 6, new Point(-2, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1136
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 7, new Point(-1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1137
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 8, new Point(0, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1138
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 9, new Point(1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1139
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 12, new Point(-2, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1140
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 13, new Point(-1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1141
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 15, new Point(1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1142
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 16, new Point(2, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1143
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 18, new Point(0, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1144
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 19, new Point(1, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1145
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 20, new Point(2, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1146
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 0, new Point(-3, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1148
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 5, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1149
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 11, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1150
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 17, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1151
                info.TopLevelParts.Add(new ObjectPartInfo(type, 1, new Point(-2, -2), Mp2ObjectType.Mountains)); // L1153
                info.TopLevelParts.Add(new ObjectPartInfo(type, 2, new Point(-1, -2), Mp2ObjectType.Mountains)); // L1154
                info.TopLevelParts.Add(new ObjectPartInfo(type, 3, new Point(0, -2), Mp2ObjectType.Mountains)); // L1155
                info.TopLevelParts.Add(new ObjectPartInfo(type, 4, new Point(1, -2), Mp2ObjectType.Mountains)); // L1156
                info.TopLevelParts.Add(new ObjectPartInfo(type, 10, new Point(2, -1), Mp2ObjectType.Mountains)); // L1157
                objects.Add(info); // L1159
            }
            uint icnOffset = 21; // L1162
            {
                ObjectInfo info = new(Mp2ObjectType.Mountains); // L1166
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 14, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1167
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 7, new Point(-1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1168
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 8, new Point(0, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1169
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 9, new Point(1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1170
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 10, new Point(2, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1171
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 12, new Point(-2, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1172
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 13, new Point(-1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1173
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 15, new Point(1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1174
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 16, new Point(2, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1175
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 18, new Point(-2, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1176
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 19, new Point(-1, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1177
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 20, new Point(0, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1178
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-2, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1180
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1181
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 11, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1182
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 17, new Point(-3, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1183
                info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 1, new Point(-1, -2), Mp2ObjectType.Mountains)); // L1185
                info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 2, new Point(0, -2), Mp2ObjectType.Mountains)); // L1186
                info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 3, new Point(1, -2), Mp2ObjectType.Mountains)); // L1187
                info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 4, new Point(2, -2), Mp2ObjectType.Mountains)); // L1188
                info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 6, new Point(-2, -1), Mp2ObjectType.Mountains)); // L1189
                objects.Add(info); // L1191
            }
            icnOffset += 21; // L1194
            if (type == Mp2ObjectIcnType.MtnDirt || type == Mp2ObjectIcnType.MtnCrck) // L1197
            {
                {
                    ObjectInfo info = new(Mp2ObjectType.Mountains); // L1200
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 8, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1201
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 6, new Point(-2, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1202
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 7, new Point(-1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1203
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 12, new Point(0, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1204
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 13, new Point(1, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1205
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 14, new Point(2, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1206
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1208
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 4, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1209
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1210
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 11, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1211
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 1, new Point(-2, -1), Mp2ObjectType.Mountains)); // L1213
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 2, new Point(-1, -1), Mp2ObjectType.Mountains)); // L1214
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 3, new Point(0, -1), Mp2ObjectType.Mountains)); // L1215
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 9, new Point(1, 0), Mp2ObjectType.Mountains)); // L1216
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 10, new Point(2, 0), Mp2ObjectType.Mountains)); // L1217
                    objects.Add(info); // L1219
                }
                icnOffset += 15; // L1222
                {
                    ObjectInfo info = new(Mp2ObjectType.Mountains); // L1226
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 8, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1227
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 9, new Point(1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1228
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 10, new Point(2, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1229
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 12, new Point(-2, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1230
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 13, new Point(-1, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1231
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 14, new Point(0, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1232
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1234
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 1, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1235
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1236
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 11, new Point(-3, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1237
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 2, new Point(0, -1), Mp2ObjectType.Mountains)); // L1239
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 3, new Point(1, -1), Mp2ObjectType.Mountains)); // L1240
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 4, new Point(2, -1), Mp2ObjectType.Mountains)); // L1241
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 6, new Point(-2, 0), Mp2ObjectType.Mountains)); // L1242
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 7, new Point(-1, 0), Mp2ObjectType.Mountains)); // L1243
                    objects.Add(info); // L1245
                }
                icnOffset += 15; // L1248
            }
            {
                ObjectInfo info = new(Mp2ObjectType.Mountains); // L1253
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1254
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 4, new Point(-1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1255
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 6, new Point(1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1256
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 8, new Point(0, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1257
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 9, new Point(1, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1258
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1260
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 3, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1261
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 7, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1262
                if (type == Mp2ObjectIcnType.MtnGras) // L1265
                {
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 1, new Point(-1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1266
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 2, new Point(0, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1267
                }
                else // L1269
                {
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 1, new Point(-1, -1), Mp2ObjectType.Mountains)); // L1270
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 2, new Point(0, -1), Mp2ObjectType.Mountains)); // L1271
                }
                objects.Add(info); // L1274
            }
            icnOffset += 10; // L1277
            {
                ObjectInfo info = new(Mp2ObjectType.Mountains); // L1281
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1282
                if (type == Mp2ObjectIcnType.MtnCrck) // L1284
                {
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 4, new Point(-1, 0), Mp2ObjectType.Mountains)); // L1285
                }
                else // L1287
                {
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 4, new Point(-1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1288
                }
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 6, new Point(1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1291
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 8, new Point(-1, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1292
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 9, new Point(0, 1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1293
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1295
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 3, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1296
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 7, new Point(-2, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1297
                if (type == Mp2ObjectIcnType.MtnGras) // L1300
                {
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 1, new Point(0, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1301
                    info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 2, new Point(1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1302
                }
                else // L1304
                {
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 1, new Point(0, -1), Mp2ObjectType.Mountains)); // L1305
                    info.TopLevelParts.Add(new ObjectPartInfo(type, icnOffset + 2, new Point(1, -1), Mp2ObjectType.Mountains)); // L1306
                }
                objects.Add(info); // L1309
            }
            icnOffset += 10; // L1312
            {
                ObjectInfo info = new(Mp2ObjectType.Mountains); // L1316
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 4, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1317
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 1, new Point(-1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1318
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 2, new Point(0, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1319
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1320
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1322
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 3, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1323
                objects.Add(info); // L1325
            }
            icnOffset += 6; // L1328
            {
                ObjectInfo info = new(Mp2ObjectType.Mountains); // L1332
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 5, new Point(0, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1333
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 1, new Point(0, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1334
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 2, new Point(1, -1), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1335
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 4, new Point(-1, 0), Mp2ObjectType.Mountains, ObjectLayerType.ObjectLayer)); // L1336
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 0, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1338
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, icnOffset + 3, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1339
                objects.Add(info); // L1341
            }
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mound); // L1349
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 77, new Point(0, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1350
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 78, new Point(1, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1351
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 76, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1353
            objects.Add(info); // L1355
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mound); // L1360
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 149, new Point(0, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1361
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 150, new Point(1, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1362
            objects.Add(info); // L1364
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Volcano); // L1369
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 245, new Point(0, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1370
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 244, new Point(-1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1371
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 246, new Point(1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1372
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 120, new Point(-4, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 14 }); // L1374
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 180, new Point(-5, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 14 }); // L1376
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 195, new Point(-4, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 14 }); // L1378
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 210, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 14 }); // L1380
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 225, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 14 }); // L1382
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 243, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1384
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 0, new Point(-1, -4), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1386
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 15, new Point(0, -4), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1388
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 30, new Point(1, -4), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1390
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 45, new Point(-2, -3), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1392
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 60, new Point(-1, -3), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1394
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 75, new Point(0, -3), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1396
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 90, new Point(1, -3), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1398
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 105, new Point(2, -3), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1400
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 135, new Point(-1, -2), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1402
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 150, new Point(0, -2), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1404
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 165, new Point(1, -2), Mp2ObjectType.Volcano) { AnimationFrames = 14 }); // L1406
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 240, new Point(-1, -1), Mp2ObjectType.Volcano)); // L1408
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 241, new Point(0, -1), Mp2ObjectType.Volcano)); // L1409
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav3, 242, new Point(1, -1), Mp2ObjectType.Volcano)); // L1410
            objects.Add(info); // L1412
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Volcano); // L1417
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 31, new Point(0, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1418
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 30, new Point(-1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1419
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 32, new Point(1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1420
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 7, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L1422
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 14, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 6 }); // L1424
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 28, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1426
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 29, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1427
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 0, new Point(0, -2), Mp2ObjectType.Volcano) { AnimationFrames = 6 }); // L1429
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 21, new Point(0, -1), Mp2ObjectType.Volcano) { AnimationFrames = 6 }); // L1431
            objects.Add(info); // L1434
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Volcano); // L1439
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 80, new Point(0, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1440
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 79, new Point(-1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1441
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 81, new Point(1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1442
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 44, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 10 }); // L1444
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 55, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 10 }); // L1446
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 78, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1448
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 33, new Point(0, -2), Mp2ObjectType.Volcano) { AnimationFrames = 10 }); // L1450
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 66, new Point(-1, -1), Mp2ObjectType.Volcano)); // L1452
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLav2, 67, new Point(0, -1), Mp2ObjectType.Volcano) { AnimationFrames = 10 }); // L1453
            objects.Add(info); // L1456
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Volcano); // L1461
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 76, new Point(0, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1462
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 77, new Point(1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer)); // L1463
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 74, new Point(0, -1), Mp2ObjectType.Volcano)); // L1467
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 75, new Point(1, -1), Mp2ObjectType.Volcano)); // L1468
            objects.Add(info); // L1470
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Dune); // L1475
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 14, new Point(0, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1476
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 15, new Point(1, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1477
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 13, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1479
            objects.Add(info); // L1481
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Dune); // L1486
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 17, new Point(0, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1487
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 18, new Point(1, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1488
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 19, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1490
            objects.Add(info); // L1492
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Dune); // L1497
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 21, new Point(0, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1498
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 20, new Point(-1, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1499
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 22, new Point(1, 0), Mp2ObjectType.Dune, ObjectLayerType.BackgroundLayer)); // L1500
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 23, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1502
            objects.Add(info); // L1504
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mound); // L1509
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 12, new Point(0, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1510
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 13, new Point(1, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1511
            objects.Add(info); // L1515
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mound); // L1520
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 15, new Point(0, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1521
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 16, new Point(1, 0), Mp2ObjectType.Mound, ObjectLayerType.ObjectLayer)); // L1522
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 14, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1524
            objects.Add(info); // L1526
        }
    }
    /// <summary>
    /// <c>populateLandscapeRocks</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:1530-1889</c>): landscape rocks: ROCK and MOSSY_ROCK objects on the OBJNGRAS/OBJNSNOW/OBJNLAVA/OBJNDSRT/OBJNDIRT/OBJNCRCK/OBJNLAV3 ICN resources
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateLandscapeRocks(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1536
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 33, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1537
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 34, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1538
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 32, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1540
            objects.Add(info); // L1542
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1547
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 37, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1548
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 38, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1549
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 36, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1551
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 35, new Point(0, -1), Mp2ObjectType.Rock)); // L1553
            objects.Add(info); // L1555
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1560
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 40, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1561
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 39, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1563
            objects.Add(info); // L1565
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1570
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 41, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1571
            objects.Add(info); // L1573
        }
        for (uint count = 0; count < 4; ++count) // L1577
        {
            uint offset = 42 + count * 2; // L1578
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1579
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 1, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1580
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1582
            objects.Add(info); // L1584
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1589
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 22, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1590
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 21, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1592
            objects.Add(info); // L1594
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1599
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 26, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1600
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 27, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1601
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 25, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1603
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 23, new Point(0, -1), Mp2ObjectType.Rock)); // L1605
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 24, new Point(1, -1), Mp2ObjectType.Rock)); // L1606
            objects.Add(info); // L1608
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1613
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 28, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L1614
            objects.Add(info); // L1616
        }
        for (uint count = 0; count < 2; ++count) // L1620
        {
            uint offset = 29 + count * 2; // L1621
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1622
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 1, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1623
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1625
            objects.Add(info); // L1627
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1632
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 34, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1633
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 35, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1634
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 33, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1636
            objects.Add(info); // L1638
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1643
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 37, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1644
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 36, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1646
            objects.Add(info); // L1648
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1653
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 39, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1654
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 38, new Point(-1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1656
            objects.Add(info); // L1658
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MossyRock); // L1663
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 139, new Point(0, 0), Mp2ObjectType.MossyRock, ObjectLayerType.BackgroundLayer)); // L1664
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 138, new Point(-1, 0), Mp2ObjectType.MossyRock, ObjectLayerType.BackgroundLayer)); // L1665
            objects.Add(info); // L1667
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MossyRock); // L1672
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 203, new Point(0, 0), Mp2ObjectType.MossyRock, ObjectLayerType.ObjectLayer)); // L1673
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 202, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1675
            objects.Add(info); // L1677
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1682
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 205, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1683
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 204, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1685
            objects.Add(info); // L1687
        }
        {
            ObjectInfo info = new(Mp2ObjectType.MossyRock); // L1692
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 209, new Point(0, 0), Mp2ObjectType.MossyRock, ObjectLayerType.ObjectLayer)); // L1693
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 208, new Point(-1, 0), Mp2ObjectType.MossyRock, ObjectLayerType.ObjectLayer)); // L1694
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 207, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1696
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 206, new Point(0, -1), Mp2ObjectType.MossyRock)); // L1698
            objects.Add(info); // L1700
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1705
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 210, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1706
            objects.Add(info); // L1708
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1713
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 92, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1714
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 93, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1715
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 91, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1717
            objects.Add(info); // L1719
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1724
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 98, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1725
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 99, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1726
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 97, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1728
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 94, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1729
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 95, new Point(0, -1), Mp2ObjectType.Rock)); // L1731
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 96, new Point(1, -1), Mp2ObjectType.Rock)); // L1732
            objects.Add(info); // L1734
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1739
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 101, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1740
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 102, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1741
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 100, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1743
            objects.Add(info); // L1745
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1750
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 104, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1751
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 103, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1753
            objects.Add(info); // L1755
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1760
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 105, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1761
            objects.Add(info); // L1763
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1768
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 10, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1769
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 11, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1770
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 9, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1772
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 7, new Point(0, -1), Mp2ObjectType.Rock)); // L1774
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 8, new Point(1, -1), Mp2ObjectType.Rock)); // L1775
            objects.Add(info); // L1777
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1782
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 18, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1783
            objects.Add(info); // L1785
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1790
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 21, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1791
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 22, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1792
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 20, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1794
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 19, new Point(0, -1), Mp2ObjectType.Rock)); // L1796
            objects.Add(info); // L1798
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1803
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 24, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1804
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 25, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1805
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 23, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1807
            objects.Add(info); // L1809
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1814
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 30, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1815
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 29, new Point(-1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1816
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 28, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1818
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 26, new Point(-1, -1), Mp2ObjectType.Rock)); // L1820
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 27, new Point(0, -1), Mp2ObjectType.Rock)); // L1821
            objects.Add(info); // L1823
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1828
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 31, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1829
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 32, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1830
            objects.Add(info); // L1832
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1837
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 34, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1838
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 35, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1839
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 33, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1840
            objects.Add(info); // L1842
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1847
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 38, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1848
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 37, new Point(-1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1849
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 36, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1851
            objects.Add(info); // L1853
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1858
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 40, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1859
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 41, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1860
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 39, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1862
            objects.Add(info); // L1864
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1869
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 43, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1870
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 42, new Point(-1, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1871
            objects.Add(info); // L1873
        }
        for (uint count = 0; count < 4; ++count) // L1877
        {
            uint offset = 44 + count * 3; // L1878
            ObjectInfo info = new(Mp2ObjectType.Rock); // L1880
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, offset + 2, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.ObjectLayer)); // L1881
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, offset + 1, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1883
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, offset + 0, new Point(0, -1), Mp2ObjectType.Rock)); // L1885
            objects.Add(info); // L1887
        }
    }

    /// <summary>
    /// <c>populateLandscapeTrees</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:1891-2283</c>): landscape trees: TREES / DEAD_TREE / STUMP objects on the six tree ICN types (TREDECI/TREEVIL/TREFALL/TREFIR/TREJNGL/TRESNOW) plus the OBJNGRAS/OBJNSNOW/OBJNSWMP/OBJNDSRT/OBJNDIRT/OBJNMULT/OBJNMUL2 extra trees.
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateLandscapeTrees(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        foreach (Mp2ObjectIcnType type in new Mp2ObjectIcnType[] { Mp2ObjectIcnType.TreDeci, Mp2ObjectIcnType.TreeVil, Mp2ObjectIcnType.TreFall, Mp2ObjectIcnType.TreFir, Mp2ObjectIcnType.TreJngl, Mp2ObjectIcnType.TreSnow }) // L1896
        {
            {
                ObjectInfo info = new(Mp2ObjectType.Trees); // L1900
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 5, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1901
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 4, new Point(-1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1902
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 8, new Point(0, 1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1903
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 9, new Point(1, 1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1904
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 0, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1906
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 3, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1907
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 7, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1908
                info.TopLevelParts.Add(new ObjectPartInfo(type, 1, new Point(-1, -1), Mp2ObjectType.Trees)); // L1910
                info.TopLevelParts.Add(new ObjectPartInfo(type, 2, new Point(0, -1), Mp2ObjectType.Trees)); // L1911
                info.TopLevelParts.Add(new ObjectPartInfo(type, 6, new Point(1, 0), Mp2ObjectType.Trees)); // L1912
                objects.Add(info); // L1914
            }
            {
                ObjectInfo info = new(Mp2ObjectType.Trees); // L1919
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 15, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1920
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 16, new Point(1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1921
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 18, new Point(-1, 1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1922
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 19, new Point(0, 1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1923
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 10, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1925
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 13, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1926
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 17, new Point(-2, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1927
                info.TopLevelParts.Add(new ObjectPartInfo(type, 11, new Point(0, -1), Mp2ObjectType.Trees)); // L1929
                info.TopLevelParts.Add(new ObjectPartInfo(type, 12, new Point(1, -1), Mp2ObjectType.Trees)); // L1930
                info.TopLevelParts.Add(new ObjectPartInfo(type, 14, new Point(-1, 0), Mp2ObjectType.Trees)); // L1931
                objects.Add(info); // L1933
            }
            {
                ObjectInfo info = new(Mp2ObjectType.Trees); // L1938
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 24, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1939
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 21, new Point(-1, -1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1940
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 22, new Point(0, -1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1941
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 25, new Point(1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1942
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 20, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1944
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 23, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1945
                objects.Add(info); // L1947
            }
            {
                ObjectInfo info = new(Mp2ObjectType.Trees); // L1952
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 31, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1953
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 27, new Point(0, -1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1954
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 28, new Point(1, -1), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1955
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 30, new Point(-1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1956
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 26, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1958
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, 29, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1959
                objects.Add(info); // L1961
            }
            for (uint count = 0; count < 2; ++count) // L1965
            {
                uint offset = count * 2 + 32; // L1966
                ObjectInfo info = new(Mp2ObjectType.Trees); // L1967
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 1, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1968
                info.GroundLevelParts.Add(new LayeredObjectPartInfo(type, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1970
                objects.Add(info); // L1972
            }
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L1978
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 84, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1979
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 83, new Point(-1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1980
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 85, new Point(1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1981
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 82, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1983
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 79, new Point(-1, -1), Mp2ObjectType.Trees)); // L1985
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 80, new Point(0, -1), Mp2ObjectType.Trees)); // L1986
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 81, new Point(1, -1), Mp2ObjectType.Trees)); // L1987
            objects.Add(info); // L1989
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L1994
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 89, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1995
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 90, new Point(1, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L1996
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 88, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L1998
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 86, new Point(0, -1), Mp2ObjectType.Trees)); // L2000
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 87, new Point(1, -1), Mp2ObjectType.Trees)); // L2001
            objects.Add(info); // L2003
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2008
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 93, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2009
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 92, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2011
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 91, new Point(0, -1), Mp2ObjectType.Trees)); // L2013
            objects.Add(info); // L2015
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Stump); // L2020
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 41, new Point(0, 0), Mp2ObjectType.Stump, ObjectLayerType.ObjectLayer)); // L2021
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 40, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2023
            objects.Add(info); // L2025
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Stump); // L2030
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 42, new Point(0, 0), Mp2ObjectType.Stump, ObjectLayerType.ObjectLayer)); // L2031
            objects.Add(info); // L2033
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2038
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 49, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2039
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 50, new Point(1, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2040
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 48, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2042
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 46, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2044
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 47, new Point(1, -1), Mp2ObjectType.DeadTree)); // L2045
            objects.Add(info); // L2047
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2052
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 56, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2053
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 55, new Point(-1, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2054
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 57, new Point(1, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2055
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 54, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2057
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 51, new Point(-1, -1), Mp2ObjectType.DeadTree)); // L2059
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 52, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2060
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 53, new Point(1, -1), Mp2ObjectType.DeadTree)); // L2061
            objects.Add(info); // L2063
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2068
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 60, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2069
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 59, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2071
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 58, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2073
            objects.Add(info); // L2075
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2080
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 64, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2081
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 65, new Point(1, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2082
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 63, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2084
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 61, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2086
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 62, new Point(1, -1), Mp2ObjectType.DeadTree)); // L2087
            objects.Add(info); // L2089
        }
        for (uint count = 0; count < 5; ++count) // L2093
        {
            uint offset = 66 + count * 3; // L2094
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2096
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 2, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2097
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 1, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2099
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 0, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2101
            objects.Add(info); // L2103
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2108
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 167, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2109
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 166, new Point(-1, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2110
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 163, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2112
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 161, new Point(-1, -2), Mp2ObjectType.DeadTree)); // L2114
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 162, new Point(0, -2), Mp2ObjectType.DeadTree)); // L2115
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 164, new Point(-1, -1), Mp2ObjectType.DeadTree)); // L2116
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 165, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2117
            objects.Add(info); // L2119
        }
        for (uint count = 0; count < 2; ++count) // L2123
        {
            uint offset = 168 + count * 5; // L2124
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2126
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 3, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2127
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 4, new Point(1, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2128
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 2, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2130
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 0, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2132
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 1, new Point(1, -1), Mp2ObjectType.DeadTree)); // L2133
            objects.Add(info); // L2135
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2140
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 3, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2141
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 2, new Point(-1, 0), Mp2ObjectType.Trees)); // L2144
            objects.Add(info); // L2146
        }
        for (uint count = 0; count < 3; ++count) // L2150
        {
            uint offset = 4 + count * 3; // L2151
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2153
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 2, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2154
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 1, new Point(-1, 0), Mp2ObjectType.Trees)); // L2157
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 0, new Point(0, -1), Mp2ObjectType.Trees)); // L2159
            objects.Add(info); // L2161
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2166
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 76, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2167
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 75, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2168
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 74, new Point(0, -1), Mp2ObjectType.Trees)); // L2170
            objects.Add(info); // L2172
        }
        for (uint count = 0; count < 3; ++count) // L2176
        {
            uint offset = 23 + count * 2; // L2177
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2179
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 1, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2180
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2181
            objects.Add(info); // L2183
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2188
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 118, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2189
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 117, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2191
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 116, new Point(1, -1), Mp2ObjectType.Trees)); // L2193
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 115, new Point(0, -1), Mp2ObjectType.Trees)); // L2194
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 119, new Point(1, 0), Mp2ObjectType.Trees)); // L2198
            objects.Add(info); // L2200
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2205
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 123, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2206
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 122, new Point(-1, 0), Mp2ObjectType.Trees)); // L2209
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 124, new Point(1, 0), Mp2ObjectType.Trees)); // L2212
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 120, new Point(0, -1), Mp2ObjectType.Trees)); // L2214
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 121, new Point(1, -1), Mp2ObjectType.Trees)); // L2215
            objects.Add(info); // L2217
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Trees); // L2222
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 127, new Point(0, 0), Mp2ObjectType.Trees, ObjectLayerType.ObjectLayer)); // L2223
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 126, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2225
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 125, new Point(0, -1), Mp2ObjectType.Trees)); // L2227
            objects.Add(info); // L2229
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2234
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 2, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2235
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 1, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2237
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 0, new Point(0, -1), Mp2ObjectType.DeadTree)); // L2239
            objects.Add(info); // L2241
        }
        {
            ObjectInfo info = new(Mp2ObjectType.DeadTree); // L2247
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 4, new Point(0, 0), Mp2ObjectType.DeadTree, ObjectLayerType.ObjectLayer)); // L2248
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 3, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2250
            objects.Add(info); // L2252
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Stump); // L2258
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 16, new Point(0, 0), Mp2ObjectType.Stump, ObjectLayerType.ObjectLayer)); // L2259
            objects.Add(info); // L2261
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Stump); // L2267
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 18, new Point(0, 0), Mp2ObjectType.Stump, ObjectLayerType.ObjectLayer)); // L2268
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 17, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2270
            objects.Add(info); // L2272
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Stump); // L2278
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 19, new Point(0, 0), Mp2ObjectType.Stump, ObjectLayerType.ObjectLayer)); // L2279
            objects.Add(info); // L2281
        }
    }
    /// <summary>
    /// <c>populateLandscapeWater</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:2285-2425</c>): landscape water: water objects (LAKE / WATER_LAKE etc.) placed on the terrain water.
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateLandscapeWater(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L2291
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 182, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L2292
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 183, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L2293
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 166, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 15 }); // L2294
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 118, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer) { AnimationFrames = 15 }); // L2296
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 150, new Point(1, -1), Mp2ObjectType.Rock) { AnimationFrames = 15 }); // L2299
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 134, new Point(0, -1), Mp2ObjectType.Rock) { AnimationFrames = 15 }); // L2302
            objects.Add(info); // L2305
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L2310
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 185, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L2311
            objects.Add(info); // L2313
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L2318
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 186, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L2319
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 187, new Point(1, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L2320
            objects.Add(info); // L2322
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Rock); // L2327
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 2, new Point(0, 0), Mp2ObjectType.Rock, ObjectLayerType.BackgroundLayer)); // L2328
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 1, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2329
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnWat2, 0, new Point(0, -1), Mp2ObjectType.Rock)); // L2330
            objects.Add(info); // L2332
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2337
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 83, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 6 }); // L2339
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 76, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 6 }); // L2342
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 90, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 6 }); // L2345
            objects.Add(info); // L2348
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2353
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 97, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 6 }); // L2355
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnWatr, 104, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer) { AnimationFrames = 6 }); // L2358
            objects.Add(info); // L2361
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Reefs); // L2366
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 113, new Point(0, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2367
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 114, new Point(1, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2368
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 115, new Point(2, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2369
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 111, new Point(1, -1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2370
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 112, new Point(2, -1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2371
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 116, new Point(0, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2372
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 117, new Point(1, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2373
            objects.Add(info); // L2375
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Reefs); // L2379
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 120, new Point(0, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2380
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 121, new Point(1, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2381
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 122, new Point(2, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2382
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 118, new Point(0, -1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2383
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 119, new Point(1, -1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2384
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 123, new Point(1, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2385
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 124, new Point(2, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2386
            objects.Add(info); // L2388
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Reefs); // L2392
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 125, new Point(0, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2393
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 126, new Point(1, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2394
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 127, new Point(0, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2395
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 128, new Point(1, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2396
            objects.Add(info); // L2398
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Reefs); // L2402
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 129, new Point(0, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2403
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 130, new Point(-1, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2404
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 131, new Point(0, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2405
            objects.Add(info); // L2407
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Reefs); // L2411
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 132, new Point(0, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2412
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 133, new Point(1, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2413
            objects.Add(info); // L2415
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Reefs); // L2419
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 134, new Point(0, 0), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2420
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.XLoc2, 135, new Point(0, 1), Mp2ObjectType.Reefs, ObjectLayerType.BackgroundLayer)); // L2421
            objects.Add(info); // L2423
        }
    }
    /// <summary>
    /// <c>populateLandscapeMiscellaneous</c> (fheroes2 <c>src/fheroes2/maps/map_object_info.cpp:2427-3770</c>): landscape miscellaneous: the remaining landscape objects (flowers, rocks, craters, mandrakes, shrubs, lava pools, tents...).
    /// Each part carries <c>// Lnnn</c>, the source line of the corresponding C++ statement.
    /// </summary>
    private static void PopulateLandscapeMiscellaneous(List<ObjectInfo> objects)
    {
        System.Diagnostics.Debug.Assert(objects.Count == 0);
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2433
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 9, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2434
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 8, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2435
            objects.Add(info); // L2437
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2442
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 15, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2443
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 10, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2444
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 11, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2445
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 12, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2446
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 13, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2447
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 14, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2448
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 16, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2449
            objects.Add(info); // L2451
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2456
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 21, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2457
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 17, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2458
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 18, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2459
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 19, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2460
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 20, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2461
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 22, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2462
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 23, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2463
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 24, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2464
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 25, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2465
            objects.Add(info); // L2467
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2472
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 28, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2473
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 26, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2474
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 27, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2475
            objects.Add(info); // L2477
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterLake); // L2482
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 61, new Point(0, 0), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2483
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 54, new Point(-2, -1), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2484
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 55, new Point(-1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2485
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 56, new Point(0, -1), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2486
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 57, new Point(1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2487
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 58, new Point(2, -1), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2488
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 59, new Point(-2, 0), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2489
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 60, new Point(-1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2490
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 62, new Point(1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2491
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 63, new Point(2, 0), Mp2ObjectType.WaterLake, ObjectLayerType.ObjectLayer)); // L2492
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 50, new Point(-1, -2), Mp2ObjectType.WaterLake)); // L2494
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 51, new Point(0, -2), Mp2ObjectType.WaterLake)); // L2495
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 52, new Point(1, -2), Mp2ObjectType.WaterLake)); // L2496
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 53, new Point(2, -2), Mp2ObjectType.WaterLake)); // L2497
            objects.Add(info); // L2499
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterLake); // L2504
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 71, new Point(0, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2505
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 65, new Point(-2, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2506
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 66, new Point(-1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2507
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 67, new Point(0, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2508
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 68, new Point(1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2509
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 69, new Point(-2, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2510
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 70, new Point(-1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2511
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 72, new Point(1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2512
            objects.Add(info); // L2514
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterLake); // L2519
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 74, new Point(0, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2520
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 73, new Point(-1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2521
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 75, new Point(1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L2522
            objects.Add(info); // L2524
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2529
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 96, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2530
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 95, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2531
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 97, new Point(1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2532
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 94, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2534
            objects.Add(info); // L2536
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2541
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 100, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2542
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 99, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2543
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 101, new Point(1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2544
            objects.Add(info); // L2546
        }
        for (uint count = 0; count < 3; ++count) // L2550
        {
            uint offset = 102 + count * 3; // L2551
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2552
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 1, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2553
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 2, new Point(1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2554
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2556
            objects.Add(info); // L2558
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2563
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 112, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2564
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 111, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2566
            objects.Add(info); // L2568
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2573
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 64, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2574
            objects.Add(info); // L2576
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2581
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 115, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2582
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 114, new Point(-1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2583
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 116, new Point(1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2584
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 113, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2586
            objects.Add(info); // L2588
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2593
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 122, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2594
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 121, new Point(-1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2595
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 123, new Point(1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2596
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 117, new Point(-1, -1), Mp2ObjectType.Flowers)); // L2598
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 118, new Point(0, -1), Mp2ObjectType.Flowers)); // L2599
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 119, new Point(1, -1), Mp2ObjectType.Flowers)); // L2600
            objects.Add(info); // L2602
        }
        for (uint count = 0; count < 2; ++count) // L2606
        {
            uint offset = 124 + count * 4; // L2607
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2608
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 2, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2609
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 3, new Point(1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2610
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 1, new Point(-1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2611
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 0, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2613
            objects.Add(info); // L2615
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2620
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 136, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2621
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 135, new Point(-1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2622
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 134, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2624
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 132, new Point(-1, -1), Mp2ObjectType.Flowers)); // L2626
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 133, new Point(0, -1), Mp2ObjectType.Flowers)); // L2627
            objects.Add(info); // L2629
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2634
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 137, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.BackgroundLayer)); // L2635
            objects.Add(info); // L2637
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2642
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 140, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2643
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 139, new Point(-1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2644
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, 138, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2646
            objects.Add(info); // L2648
        }
        for (uint count = 0; count < 4; ++count) // L2652
        {
            uint offset = 141 + count * 2; // L2653
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L2654
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 1, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L2655
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGras, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2657
            objects.Add(info); // L2659
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2664
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, 9, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2665
            objects.Add(info); // L2667
        }
        for (uint count = 0; count < 3; ++count) // L2671
        {
            uint offset = (uint)(10 + (count * 2) + ((count == 2) ? 1 : 0)); // L2672
            ObjectInfo info = new(Mp2ObjectType.None); // L2673
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, offset + 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2674
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnGra2, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2675
            objects.Add(info); // L2677
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2682
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2683
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2684
            objects.Add(info); // L2686
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2691
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 11, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2692
            objects.Add(info); // L2694
        }
        for (uint count = 0; count < 2; ++count) // L2698
        {
            uint offset = 14 + count * 2; // L2699
            ObjectInfo info = new(Mp2ObjectType.None); // L2700
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2701
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2702
            objects.Add(info); // L2704
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2709
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 19, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2710
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 18, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2711
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 20, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2712
            objects.Add(info); // L2714
        }
        for (uint count = 0; count < 3; ++count) // L2718
        {
            uint offset = 43 + count * 1; // L2719
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2720
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, offset + 0, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2721
            objects.Add(info); // L2723
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FrozenLake); // L2728
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 87, new Point(0, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2729
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 81, new Point(-2, -1), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2730
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 82, new Point(-1, -1), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2731
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 83, new Point(0, -1), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2732
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 84, new Point(1, -1), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2733
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 85, new Point(-2, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2734
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 86, new Point(-1, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2735
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 88, new Point(1, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2736
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 89, new Point(2, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2737
            objects.Add(info); // L2739
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FrozenLake); // L2744
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 91, new Point(0, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2745
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 90, new Point(-1, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2746
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 92, new Point(1, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2747
            objects.Add(info); // L2749
        }
        {
            ObjectInfo info = new(Mp2ObjectType.FrozenLake); // L2754
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 94, new Point(0, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2755
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 95, new Point(1, 0), Mp2ObjectType.FrozenLake, ObjectLayerType.BackgroundLayer)); // L2756
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSnow, 93, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2758
            objects.Add(info); // L2760
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2765
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 30, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2766
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 29, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2767
            objects.Add(info); // L2769
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2774
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 33, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2775
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 32, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2776
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 31, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2778
            objects.Add(info); // L2780
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L2785
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 86, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2786
            objects.Add(info); // L2788
        }
        {
            ObjectInfo info = new(Mp2ObjectType.SwampyLake); // L2793
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 96, new Point(0, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2794
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 88, new Point(-2, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2795
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 89, new Point(-1, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2796
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 90, new Point(0, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2797
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 91, new Point(1, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2798
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 94, new Point(-2, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2799
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 95, new Point(-1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2800
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 97, new Point(1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2801
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 98, new Point(2, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2802
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 101, new Point(-2, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2803
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 102, new Point(-1, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2804
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 103, new Point(0, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2805
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 104, new Point(1, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2806
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 105, new Point(2, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2807
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 87, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2809
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 92, new Point(2, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2810
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 93, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2811
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 99, new Point(3, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2812
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 100, new Point(-3, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2813
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 106, new Point(3, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2814
            objects.Add(info); // L2816
        }
        {
            ObjectInfo info = new(Mp2ObjectType.SwampyLake); // L2821
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 113, new Point(0, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2822
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 108, new Point(-1, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2823
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 110, new Point(1, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2824
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 109, new Point(0, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2825
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 112, new Point(-1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2826
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 107, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2828
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 111, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2829
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 114, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2830
            objects.Add(info); // L2832
        }
        {
            ObjectInfo info = new(Mp2ObjectType.SwampyLake); // L2837
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 119, new Point(0, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2838
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 115, new Point(-1, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2839
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 116, new Point(0, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2840
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 118, new Point(-1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2841
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 122, new Point(-1, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2842
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 123, new Point(0, 1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2843
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 117, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2845
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 120, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2846
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 121, new Point(-2, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2847
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 124, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L2848
            objects.Add(info); // L2850
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mandrake); // L2855
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 126, new Point(0, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2856
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 125, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2858
            objects.Add(info); // L2860
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mandrake); // L2865
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 129, new Point(0, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2866
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 128, new Point(-1, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2867
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 127, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2869
            objects.Add(info); // L2871
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mandrake); // L2876
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 131, new Point(0, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2877
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 130, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2879
            objects.Add(info); // L2881
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mandrake); // L2886
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 134, new Point(0, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2887
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 133, new Point(-1, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2888
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 135, new Point(1, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2889
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 132, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2891
            objects.Add(info); // L2893
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Mandrake); // L2898
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 137, new Point(0, 0), Mp2ObjectType.Mandrake, ObjectLayerType.ObjectLayer)); // L2899
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 136, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2901
            objects.Add(info); // L2903
        }
        {
            ObjectInfo info = new(Mp2ObjectType.SwampyLake); // L2908
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 147, new Point(0, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2909
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 142, new Point(0, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2910
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 143, new Point(1, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2911
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 144, new Point(2, -1), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2912
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 145, new Point(-2, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2913
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 146, new Point(-1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2914
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 148, new Point(1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2915
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 149, new Point(2, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2916
            objects.Add(info); // L2918
        }
        for (uint count = 0; count < 3; ++count) // L2922
        {
            uint offset = 150 + count * 3; // L2923
            ObjectInfo info = new(Mp2ObjectType.SwampyLake); // L2924
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 1, new Point(0, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2925
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 0, new Point(-1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2926
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 2, new Point(1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2927
            objects.Add(info); // L2929
        }
        {
            ObjectInfo info = new(Mp2ObjectType.SwampyLake); // L2934
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 160, new Point(0, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2935
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 159, new Point(-1, 0), Mp2ObjectType.SwampyLake, ObjectLayerType.BackgroundLayer)); // L2936
            objects.Add(info); // L2938
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L2943
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 181, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2944
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 179, new Point(-2, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2945
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 180, new Point(-1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2946
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 182, new Point(1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2947
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 183, new Point(2, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2948
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 178, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L2950
            objects.Add(info); // L2952
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L2957
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 185, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2958
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 184, new Point(-1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2959
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 186, new Point(1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2960
            objects.Add(info); // L2962
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L2967
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 187, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2968
            objects.Add(info); // L2970
        }
        for (uint count = 0; count < 2; ++count) // L2974
        {
            uint offset = 188 + count * 2; // L2975
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L2976
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 1, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2977
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 0, new Point(-1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2978
            objects.Add(info); // L2980
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L2985
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 192, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L2986
            objects.Add(info); // L2988
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L2993
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 194, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2994
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 193, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L2995
            objects.Add(info); // L2997
        }
        for (uint count = 0; count < 2; ++count) // L3001
        {
            uint offset = 195 + count * 2; // L3002
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3003
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 1, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3004
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3006
            objects.Add(info); // L3008
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3013
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 200, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3014
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 199, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3015
            objects.Add(info); // L3017
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3022
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 201, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3023
            objects.Add(info); // L3025
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3030
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 213, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3031
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 212, new Point(-1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3032
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnSwmp, 211, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3033
            objects.Add(info); // L3035
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3040
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3041
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3042
            objects.Add(info); // L3044
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3049
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 8, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3050
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 2, new Point(-2, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3051
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 3, new Point(-1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3052
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 4, new Point(0, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3053
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 5, new Point(1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3054
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 6, new Point(-2, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3055
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 7, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3056
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 9, new Point(1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3057
            objects.Add(info); // L3059
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3064
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 15, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3065
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 12, new Point(-1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3066
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 13, new Point(0, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3067
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 14, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3068
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 16, new Point(-1, 1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3069
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 17, new Point(0, 1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3070
            objects.Add(info); // L3072
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3077
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 20, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3078
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 18, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3079
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 19, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3080
            objects.Add(info); // L3082
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3087
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 24, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3088
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 21, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3089
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 22, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3090
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 23, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3091
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 25, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3092
            objects.Add(info); // L3094
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3099
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 26, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3100
            objects.Add(info); // L3102
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3107
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 36, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3108
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 27, new Point(-3, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3109
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 28, new Point(-2, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3110
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 29, new Point(-1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3111
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 30, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3112
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 31, new Point(1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3113
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 32, new Point(2, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3114
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 33, new Point(-3, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3115
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 34, new Point(-2, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3116
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 35, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3117
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 37, new Point(1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3118
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 38, new Point(2, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3119
            objects.Add(info); // L3121
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3126
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 43, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3127
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 39, new Point(-1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3128
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 40, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3129
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 41, new Point(1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3130
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 42, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3131
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 44, new Point(1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3132
            objects.Add(info); // L3134
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3139
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 51, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3140
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 46, new Point(-1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3141
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 47, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3142
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 48, new Point(1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3143
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 50, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3144
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 52, new Point(1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3145
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 49, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3147
            objects.Add(info); // L3149
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3154
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 56, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3155
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 53, new Point(-1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3156
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 54, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3157
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 55, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3158
            objects.Add(info); // L3160
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3165
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 59, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3166
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 57, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3167
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 58, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3168
            objects.Add(info); // L3170
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3175
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 63, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3176
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 60, new Point(-1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3177
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 61, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3178
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 62, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3179
            objects.Add(info); // L3181
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3186
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 67, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3187
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 65, new Point(1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3188
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 66, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3189
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 68, new Point(1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3190
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 64, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3192
            objects.Add(info); // L3194
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Lavapool); // L3199
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 72, new Point(0, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3200
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 69, new Point(-1, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3201
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 70, new Point(0, -1), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3202
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 71, new Point(-1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3203
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 73, new Point(1, 0), Mp2ObjectType.Lavapool, ObjectLayerType.BackgroundLayer)); // L3204
            objects.Add(info); // L3206
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Volcano); // L3211
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 98, new Point(0, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer) { AnimationFrames = 9 }); // L3212
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 88, new Point(-1, 0), Mp2ObjectType.Volcano, ObjectLayerType.ObjectLayer) { AnimationFrames = 9 }); // L3214
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnLava, 78, new Point(0, -1), Mp2ObjectType.Volcano) { AnimationFrames = 9 }); // L3217
            objects.Add(info); // L3220
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3225
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3226
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3227
            objects.Add(info); // L3229
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3234
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 30, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3235
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 29, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3236
            objects.Add(info); // L3238
        }
        for (uint count = 0; count < 2; ++count) // L3242
        {
            uint offset = 31 + count * 1; // L3243
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3244
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 0, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3245
            objects.Add(info); // L3247
        }
        for (uint count = 0; count < 2; ++count) // L3251
        {
            uint offset = 33 + count * 2; // L3252
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3253
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 1, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3254
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3256
            objects.Add(info); // L3258
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3263
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 39, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3264
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 38, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3266
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 37, new Point(0, -1), Mp2ObjectType.Cactus)); // L3268
            objects.Add(info); // L3270
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3275
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 40, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3276
            objects.Add(info); // L3278
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3283
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 42, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3284
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 41, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3286
            objects.Add(info); // L3288
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3293
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 45, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3294
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 44, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3296
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 43, new Point(0, -1), Mp2ObjectType.Cactus)); // L3298
            objects.Add(info); // L3300
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3305
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 48, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3306
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 47, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3308
            objects.Add(info); // L3310
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3315
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 49, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3316
            objects.Add(info); // L3318
        }
        for (uint count = 0; count < 2; ++count) // L3322
        {
            uint offset = 50 + count * 2; // L3323
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3324
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 1, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3325
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3327
            objects.Add(info); // L3329
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3334
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 68, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3335
            objects.Add(info); // L3337
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3342
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 111, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L3343
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 110, new Point(-1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L3344
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDsrt, 112, new Point(1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.BackgroundLayer)); // L3345
            objects.Add(info); // L3347
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3352
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 11, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3353
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 10, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3354
            objects.Add(info); // L3356
        }
        for (uint count = 0; count < 3; ++count) // L3360
        {
            uint offset = 17 + count * 2; // L3361
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3362
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 1, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3363
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3364
            objects.Add(info); // L3366
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterLake); // L3371
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 35, new Point(0, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3372
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 23, new Point(-4, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3373
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 24, new Point(-3, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3374
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 25, new Point(-2, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3375
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 26, new Point(-1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3376
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 27, new Point(0, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3377
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 28, new Point(1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3378
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 29, new Point(2, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3379
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 30, new Point(3, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3380
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 31, new Point(-4, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3381
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 32, new Point(-3, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3382
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 33, new Point(-2, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3383
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 34, new Point(-1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3384
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 36, new Point(1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3385
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 37, new Point(2, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3386
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 38, new Point(3, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3387
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 40, new Point(-3, 1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3388
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 41, new Point(-2, 1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3389
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 42, new Point(-1, 1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3390
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 43, new Point(0, 1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3391
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 44, new Point(1, 1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3392
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 45, new Point(2, 1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3393
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 39, new Point(-4, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3395
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 46, new Point(3, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3396
            objects.Add(info); // L3398
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterLake); // L3403
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 55, new Point(0, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3404
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 48, new Point(-2, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3405
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 49, new Point(-1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3406
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 50, new Point(0, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3407
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 51, new Point(1, -1), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3408
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 53, new Point(-2, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3409
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 54, new Point(-1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3410
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 56, new Point(1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3411
            objects.Add(info); // L3413
        }
        {
            ObjectInfo info = new(Mp2ObjectType.WaterLake); // L3418
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 58, new Point(0, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3419
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 57, new Point(-1, 0), Mp2ObjectType.WaterLake, ObjectLayerType.BackgroundLayer)); // L3420
            objects.Add(info); // L3422
        }
        for (uint count = 0; count < 3; ++count) // L3426
        {
            uint offset = 59 + count * 3; // L3427
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3428
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 2, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3429
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 1, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3430
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3432
            objects.Add(info); // L3434
        }
        for (uint count = 0; count < 2; ++count) // L3438
        {
            uint offset = 68 + count * 2; // L3439
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3440
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 1, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3441
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3443
            objects.Add(info); // L3445
        }
        for (uint count = 0; count < 4; ++count) // L3449
        {
            uint offset = 72 + count * 3; // L3450
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L3451
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 2, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L3452
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 1, new Point(-1, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L3453
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3455
            objects.Add(info); // L3457
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L3462
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 85, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L3463
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 84, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3465
            objects.Add(info); // L3467
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L3472
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 86, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.BackgroundLayer)); // L3473
            objects.Add(info); // L3475
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L3480
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 88, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L3481
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 87, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3483
            objects.Add(info); // L3485
        }
        for (uint count = 0; count < 2; ++count) // L3489
        {
            uint offset = 89 + count * 1; // L3490
            ObjectInfo info = new(Mp2ObjectType.Flowers); // L3491
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(0, 0), Mp2ObjectType.Flowers, ObjectLayerType.ObjectLayer)); // L3492
            objects.Add(info); // L3494
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3499
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 106, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3500
            objects.Add(info); // L3502
        }
        for (uint count = 0; count < 2; ++count) // L3506
        {
            uint offset = 107 + count * 2; // L3507
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3508
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 1, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3509
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(-1, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3510
            objects.Add(info); // L3512
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3517
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 112, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3518
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 111, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3520
            objects.Add(info); // L3522
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3527
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 113, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3528
            objects.Add(info); // L3530
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3535
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, 140, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3536
            objects.Add(info); // L3538
        }
        for (uint count = 0; count < 3; ++count) // L3542
        {
            uint offset = 141 + count * 2; // L3543
            ObjectInfo info = new(Mp2ObjectType.None); // L3544
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 1, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3545
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnDirt, offset + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3546
            objects.Add(info); // L3548
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3553
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 6, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3554
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 5, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3555
            objects.Add(info); // L3557
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3562
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 14, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3563
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 13, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3565
            info.TopLevelParts.Add(new ObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 12, new Point(0, -1), Mp2ObjectType.Cactus)); // L3567
            objects.Add(info); // L3569
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Cactus); // L3574
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 16, new Point(0, 0), Mp2ObjectType.Cactus, ObjectLayerType.ObjectLayer)); // L3575
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 15, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3577
            objects.Add(info); // L3579
        }
        {
            ObjectInfo info = new(Mp2ObjectType.NothingSpecial); // L3584
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 17, new Point(0, 0), Mp2ObjectType.NothingSpecial, ObjectLayerType.ObjectLayer)); // L3585
            objects.Add(info); // L3587
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3592
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 57, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3593
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 56, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer)); // L3595
            objects.Add(info); // L3597
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3602
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 64, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3603
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 58, new Point(-2, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3604
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 59, new Point(-1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3605
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 62, new Point(-2, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3606
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 63, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3607
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 65, new Point(1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3608
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 68, new Point(0, 1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3609
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 69, new Point(1, 1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3610
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 60, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3612
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 61, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3613
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 66, new Point(-2, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3614
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 67, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3615
            objects.Add(info); // L3617
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3622
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 70, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3623
            objects.Add(info); // L3625
        }
        for (uint count = 0; count < 2; ++count) // L3629
        {
            uint offset = 71 + count * 1; // L3630
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3631
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, offset + 0, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3632
            objects.Add(info); // L3634
        }
        {
            ObjectInfo info = new(Mp2ObjectType.TarPit); // L3639
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 113, new Point(0, 0), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3640
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 76, new Point(-2, -1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer)); // L3642
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 77, new Point(-1, -1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer)); // L3643
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 78, new Point(0, -1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer)); // L3644
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 80, new Point(-3, 0), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3645
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 91, new Point(-2, 0), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3647
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 102, new Point(-1, 0), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3649
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 124, new Point(1, 0), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3651
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 135, new Point(2, 0), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer)); // L3653
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 136, new Point(-3, 1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer)); // L3654
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 137, new Point(-2, 1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3655
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 148, new Point(-1, 1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3657
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 159, new Point(0, 1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3659
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 170, new Point(1, 1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer) { AnimationFrames = 10 }); // L3661
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 181, new Point(2, 1), Mp2ObjectType.TarPit, ObjectLayerType.BackgroundLayer)); // L3663
            objects.Add(info); // L3665
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3670
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 225, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3671
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 221, new Point(-1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3672
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 222, new Point(0, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3673
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 223, new Point(1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3674
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 224, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3675
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 226, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3677
            objects.Add(info); // L3679
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3684
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 230, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3685
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 227, new Point(-1, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3686
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 228, new Point(0, -1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3687
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 229, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3688
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 231, new Point(-1, 1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3689
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 232, new Point(0, 1), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3690
            objects.Add(info); // L3692
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Crater); // L3697
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 234, new Point(0, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3698
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 233, new Point(-1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3699
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnCrck, 235, new Point(1, 0), Mp2ObjectType.Crater, ObjectLayerType.BackgroundLayer)); // L3700
            objects.Add(info); // L3702
        }
        {
            ObjectInfo info = new(Mp2ObjectType.Shrub); // L3707
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 64, new Point(0, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3708
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 63, new Point(-1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3709
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMult, 65, new Point(1, 0), Mp2ObjectType.Shrub, ObjectLayerType.ObjectLayer)); // L3710
            objects.Add(info); // L3712
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3717
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3718
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 0, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3719
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 1, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3720
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 3, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3721
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 4, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3722
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 5, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3723
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 6, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3724
            objects.Add(info); // L3726
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3731
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 11, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3732
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 7, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3733
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 8, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3734
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 9, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3735
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 10, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3736
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 12, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3737
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 13, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3738
            objects.Add(info); // L3740
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3745
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 2, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3746
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 0, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3747
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 1, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3748
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 3, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3749
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 4, new Point(1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3750
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 5, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3751
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 6, new Point(1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3752
            objects.Add(info); // L3754
        }
        {
            ObjectInfo info = new(Mp2ObjectType.None); // L3759
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 11, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3760
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 7, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3761
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 8, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3762
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 9, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3763
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 10, new Point(0, -1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3764
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 12, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3765
            info.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnMul2, 218 + 13, new Point(1, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer)); // L3766
            objects.Add(info); // L3768
        }
    }

    /// <summary><c>populateStreams</c> (map_object_info.cpp:1113-1123): 13 stream images on the terrain layer.</summary>
    private static void PopulateStreams(List<ObjectInfo> objects)
    {
        for (uint i = 0; i < 13; ++i)
        {
            ObjectInfo obj = new(Mp2ObjectType.None);
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Stream, i, new Point(0, 0), Mp2ObjectType.None, ObjectLayerType.TerrainLayer));
            objects.Add(obj);
        }
    }

    /// <summary>
    /// <c>populateLandscapeTownBasements</c> (map_object_info.cpp:3772-3793): castle/town
    /// basement in the order grass, snow, swamp, lava, desert, dirt, wasteland, beach;
    /// 10 tiles each (OBJNTWBA, offset +7 at (0,1) is a shadow).
    /// </summary>
    private static void PopulateLandscapeTownBasements(List<ObjectInfo> objects)
    {
        for (byte basement = 0; basement < 8; ++basement)
        {
            uint icnOffset = (uint)(basement * 10);
            ObjectInfo obj = new(Mp2ObjectType.NonActionCastle);
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 2, new Point(0, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 0, new Point(-2, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 1, new Point(-1, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 3, new Point(1, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 4, new Point(2, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 5, new Point(-2, 1), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 6, new Point(-1, 1), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 7, new Point(0, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 8, new Point(1, 1), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.ObjnTwba, icnOffset + 9, new Point(2, 1), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            objects.Add(obj);
        }
    }

    /// <summary>
    /// <c>populateLandscapeFlags</c> (map_object_info.cpp:3795-3823): castle flags one tile
    /// left / right of the castle entrance for blue, green, red, yellow, orange, purple, gray;
    /// the pair index is color * 2 (left) and color * 2 + 1 (right), metadata[0] = color.
    /// </summary>
    private static void PopulateLandscapeFlags(List<ObjectInfo> objects)
    {
        for (byte color = 0; color < 7; ++color)
        {
            uint icnOffset = (uint)(color * 2);

            // Left flag (map_object_info.cpp:3803-3810).
            ObjectInfo left = new(Mp2ObjectType.NonActionCastle);
            left.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Flag32, icnOffset, new Point(0, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            left.Metadata[0] = color;
            objects.Add(left);

            // Right flag (map_object_info.cpp:3812-3819).
            ObjectInfo right = new(Mp2ObjectType.NonActionCastle);
            right.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Flag32, icnOffset + 1, new Point(0, 0), Mp2ObjectType.NonActionCastle, ObjectLayerType.ObjectLayer));
            right.Metadata[0] = color;
            objects.Add(right);
        }
    }

    /// <summary>
    /// <c>populateKingdomHeroes</c> (map_object_info.cpp:5865-5886): 6 colors × 7 races,
    /// MINIHERO index = color * 7 + race, metadata[0] = color, metadata[1] = race (race 6 is
    /// stored as 7, the random race).
    /// </summary>
    private static void PopulateKingdomHeroes(List<ObjectInfo> objects)
    {
        for (int color = 0; color < 6; ++color)
        {
            for (int race = 0; race < 7; ++race)
            {
                ObjectInfo obj = new(Mp2ObjectType.Hero);
                obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.MiniHero, (uint)((color * 7) + race), new Point(0, 0), Mp2ObjectType.Hero, ObjectLayerType.ObjectLayer));
                obj.Metadata[0] = (uint)color;

                int storedRace = race;
                if (storedRace == 6)
                {
                    // map_object_info.cpp:5876-5879: we need to set as a random race, not multi.
                    ++storedRace;
                }

                obj.Metadata[1] = (uint)storedRace;
                objects.Add(obj);
            }
        }
    }

    /// <summary>
    /// <c>populateKingdomTowns</c> (map_object_info.cpp:5888-5953): 6 races × (castle, town)
    /// using OBJNTOWN + OBJNTWSH, then the random castle / random town from OBJNTWRD.
    /// </summary>
    private static void PopulateKingdomTowns(List<ObjectInfo> objects)
    {
        static void AddTown(List<ObjectInfo> target, Mp2ObjectType mainObjectType, byte race, uint townIcnOffset, uint shadowIcnOffset, Mp2ObjectIcnType townIcnType,
                            Mp2ObjectIcnType shadowIcnType, bool isCastle)
        {
            // map_object_info.cpp:5894-5896: the main object type is an action object.
            System.Diagnostics.Debug.Assert(((int)mainObjectType & (int)Mp2ObjectType.ActionObjectType) == (int)Mp2ObjectType.ActionObjectType);
            Mp2ObjectType secondaryObjectType = (Mp2ObjectType)((int)mainObjectType - (int)Mp2ObjectType.ActionObjectType);

            ObjectInfo obj = new(mainObjectType);
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 13, new Point(0, 0), mainObjectType, ObjectLayerType.ObjectLayer));

            // Castle/town shadow (map_object_info.cpp:5900-5916).
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 13, new Point(-3, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 14, new Point(-2, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 15, new Point(-1, 1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 9, new Point(-4, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 10, new Point(-3, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 11, new Point(-2, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 12, new Point(-1, 0), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 4, new Point(-5, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 5, new Point(-4, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 6, new Point(-3, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 7, new Point(-2, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 8, new Point(-1, -1), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 0, new Point(-4, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 1, new Point(-3, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 2, new Point(-2, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(shadowIcnType, shadowIcnOffset + 3, new Point(-1, -2), Mp2ObjectType.None, ObjectLayerType.ShadowLayer));

            // Castle/town main sprite (map_object_info.cpp:5918-5924).
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 11, new Point(-2, 0), secondaryObjectType, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 12, new Point(-1, 0), secondaryObjectType, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 14, new Point(1, 0), secondaryObjectType, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 15, new Point(2, 0), secondaryObjectType, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 7, new Point(-1, -1), secondaryObjectType, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 8, new Point(0, -1), secondaryObjectType, ObjectLayerType.ObjectLayer));
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(townIcnType, townIcnOffset + 9, new Point(1, -1), secondaryObjectType, ObjectLayerType.ObjectLayer));

            // Top level parts (map_object_info.cpp:5925-5932).
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 6, new Point(-2, -1), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 10, new Point(2, -1), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 1, new Point(-2, -2), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 2, new Point(-1, -2), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 3, new Point(0, -2), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 4, new Point(1, -2), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 5, new Point(2, -2), secondaryObjectType));
            obj.TopLevelParts.Add(new ObjectPartInfo(townIcnType, townIcnOffset + 0, new Point(0, -3), secondaryObjectType));

            obj.Metadata[0] = race;
            obj.Metadata[1] = isCastle ? 1u : 0u;

            target.Add(obj);
        }

        // map_object_info.cpp:5942-5948: Knight, Barbarian, Sorceress, Warlock, Wizard, Necromancer;
        // first goes castle, then town.
        for (byte i = 0; i < 6 * 2; ++i)
        {
            uint icnOffset = (uint)(i * 16);
            byte race = (byte)(i / 2);
            bool isCastle = (i % 2) == 0;

            AddTown(objects, Mp2ObjectType.Castle, race, icnOffset, icnOffset, Mp2ObjectIcnType.ObjnTown, Mp2ObjectIcnType.ObjnTwsh, isCastle);
        }

        // Random castle/town (map_object_info.cpp:5951-5952).
        AddTown(objects, Mp2ObjectType.RandomCastle, 7, 0, 32, Mp2ObjectIcnType.ObjnTwrd, Mp2ObjectIcnType.ObjnTwrd, true);
        AddTown(objects, Mp2ObjectType.RandomTown, 7, 16, 16 + 32, Mp2ObjectIcnType.ObjnTwrd, Mp2ObjectIcnType.ObjnTwrd, false);
    }

    /// <summary>
    /// <c>populateMonsters</c> (map_object_info.cpp:5955-6014): PEASANT..WATER_ELEMENT as
    /// MONS32 monsterId - 1 (metadata[0] = monster id), then the five random monster objects.
    /// </summary>
    private static void PopulateMonsters(List<ObjectInfo> objects)
    {
        for (int monsterId = Monster.Peasant; monsterId <= Monster.WaterElement; ++monsterId)
        {
            ObjectInfo obj = new(Mp2ObjectType.Monster);
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Mons32, (uint)(monsterId - 1), new Point(0, 0), Mp2ObjectType.Monster, ObjectLayerType.ObjectLayer));
            obj.Metadata[0] = (uint)monsterId;
            objects.Add(obj);
        }

        void AddRandomMonster(Mp2ObjectType objectType, int monsterId, Mp2ObjectType partType)
        {
            ObjectInfo obj = new(objectType);
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Mons32, (uint)(monsterId - 1), new Point(0, 0), partType, ObjectLayerType.ObjectLayer));
            obj.Metadata[0] = (uint)monsterId;
            objects.Add(obj);
        }

        // map_object_info.cpp:5969-6013: random monsters.
        AddRandomMonster(Mp2ObjectType.RandomMonster, Monster.RandomMonster, Mp2ObjectType.RandomMonster);
        AddRandomMonster(Mp2ObjectType.RandomMonsterWeak, Monster.RandomMonsterLevel1, Mp2ObjectType.RandomMonsterWeak);
        AddRandomMonster(Mp2ObjectType.RandomMonsterMedium, Monster.RandomMonsterLevel2, Mp2ObjectType.RandomMonsterMedium);
        AddRandomMonster(Mp2ObjectType.RandomMonsterStrong, Monster.RandomMonsterLevel3, Mp2ObjectType.RandomMonsterStrong);
        AddRandomMonster(Mp2ObjectType.RandomMonsterVeryStrong, Monster.RandomMonsterLevel4, Mp2ObjectType.RandomMonsterVeryStrong);
    }

    /// <summary>
    /// <c>populateExtraBoatDirections</c> (map_object_info.cpp:6016-6076): the seven boat
    /// directions. The last three use a +128 pseudo sprite index (left facing sprites are
    /// flipped at render time).
    /// </summary>
    private static void PopulateExtraBoatDirections(List<ObjectInfo> objects)
    {
        uint[] indices = [0, 9, 27, 36, 27 + 128, 18 + 128, 9 + 128];
        foreach (uint index in indices)
        {
            ObjectInfo obj = new(Mp2ObjectType.Boat);
            obj.GroundLevelParts.Add(new LayeredObjectPartInfo(Mp2ObjectIcnType.Boat32, index, new Point(0, 0), Mp2ObjectType.Boat, ObjectLayerType.ObjectLayer));
            objects.Add(obj);
        }
    }

    /// <summary><c>Maps::getObjectsByGroup</c> (map_object_info.cpp:6273-6280).</summary>
    public static IReadOnlyList<ObjectInfo> GetObjectsByGroup(ObjectGroup group)
    {
        System.Diagnostics.Debug.Assert(group != ObjectGroup.GroupCount);
        PopulateObjectData();
        return ObjectData[(int)group];
    }

    /// <summary>
    /// <c>Maps::getObjectInfo</c> (map_object_info.cpp:6282-6292): an out of range index returns
    /// the shared empty object (OBJ_NONE).
    /// </summary>
    public static ObjectInfo GetObjectInfo(ObjectGroup group, int objectIndex)
    {
        IReadOnlyList<ObjectInfo> objects = GetObjectsByGroup(group);
        if (objectIndex < 0 || objectIndex >= objects.Count)
        {
            return EmptyObjectInfo;
        }

        return objects[objectIndex];
    }

    /// <summary>
    /// <c>Maps::getObjectPartByIcn</c> (map_object_info.cpp:6294-6308): returns null when the
    /// ICN type / index is not part of the catalog.
    /// </summary>
    public static ObjectPartInfo? GetObjectPartByIcn(Mp2ObjectIcnType icnType, uint icnIndex)
    {
        PopulateObjectData();
        return ObjectInfoByIcn.TryGetValue((icnType, icnIndex), out ObjectPartInfo? part) ? part : null;
    }

    /// <summary><c>Maps::getObjectTypeByIcn</c> (map_object_info.cpp:6310-6318).</summary>
    public static Mp2ObjectType GetObjectTypeByIcn(Mp2ObjectIcnType icnType, uint icnIndex)
    {
        ObjectPartInfo? part = GetObjectPartByIcn(icnType, icnIndex);
        return part is not null ? part.ObjectType : Mp2ObjectType.None;
    }

    /// <summary>
    /// <c>Maps::getGroundLevelOccupiedTileOffset</c> (map_object_info.cpp:6320-6333): offsets of
    /// the OBJECT_LAYER and BACKGROUND_LAYER parts.
    /// </summary>
    public static List<Point> GetGroundLevelOccupiedTileOffset(ObjectInfo info)
    {
        System.Diagnostics.Debug.Assert(info.GroundLevelParts.Count > 0);
        List<Point> offsets = [];
        foreach (LayeredObjectPartInfo part in info.GroundLevelParts)
        {
            if (part.LayerType == ObjectLayerType.ObjectLayer || part.LayerType == ObjectLayerType.BackgroundLayer)
            {
                offsets.Add(part.TileOffset);
            }
        }

        return offsets;
    }

    /// <summary>
    /// <c>Maps::getGroundLevelUsedTileOffset</c> (map_object_info.cpp:6335-6348): all ground
    /// level offsets except SHADOW_LAYER.
    /// </summary>
    public static List<Point> GetGroundLevelUsedTileOffset(ObjectInfo info)
    {
        System.Diagnostics.Debug.Assert(info.GroundLevelParts.Count > 0);
        List<Point> offsets = [];
        foreach (LayeredObjectPartInfo part in info.GroundLevelParts)
        {
            if (part.LayerType != ObjectLayerType.ShadowLayer)
            {
                offsets.Add(part.TileOffset);
            }
        }

        return offsets;
    }
}
