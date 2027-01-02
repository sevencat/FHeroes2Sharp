using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;
using System.Text;

namespace FHeroes2.Game;

/// <summary>
/// <c>World::LoadMapMP2</c> (fheroes2 <c>src/fheroes2/world/world_loadmap.cpp:141-709</c>) and
/// the small helpers it calls (<c>World::Reset</c> / <c>World::Defaults</c>,
/// <c>world.cpp:285-337</c>, and <c>updateCastleNames</c>, <c>world_loadmap.cpp:94-125</c>).
/// </summary>
public sealed partial class World
{
    /// <summary>
    /// <c>World::LoadMapMP2( filename, isOriginalMp2File )</c> (world_loadmap.cpp:141-709): reads
    /// the MP2 map: tiles, add-on chains, the castle / capture tables, the info blocks (signs,
    /// events, sphinxes, rumors, timed events) and the map's object UID counter.
    /// </summary>
    /// <remarks>
    /// The castle / hero loaders (<c>Castle::LoadFromMP2</c>, <c>Heroes::LoadFromMP2</c>) and the
    /// post-processing (<c>updateCastleNames</c>, <c>updateArtifactStats</c>,
    /// <c>ProcessNewMP2Map</c>, <c>updateTileMetadata</c>, <c>setUltimateArtifact</c>) belong to
    /// M4.1d / M5; the calls are recorded with placeholders so the object counts and the UIDs of
    /// the loaded map match the reference.
    /// </remarks>
    public bool LoadMapMP2(string filename, bool isOriginalMp2File)
    {
        // world_loadmap.cpp:143-144.
        Reset();
        Defaults();

        // world_loadmap.cpp:146-203: the MP2 parser of M3.1 (Mp2File) performs the same header,
        // dimension and add-on table checks line by line.
        Mp2File? mp2 = Mp2File.Read(filename);
        if (mp2 is null)
        {
            return false;
        }

        // world_loadmap.cpp:169: the last 4 bytes of the file are the object UID counter.
        WorldObjectUid.SetLast(mp2.LastObjectUid);

        Width = mp2.Width;
        Height = mp2.Height;

        bool checkPoLObjects = !Settings.Get().IsPriceOfLoyaltySupported() && isOriginalMp2File;

        // world_loadmap.cpp:245-246: index maps for OBJ_CASTLE, OBJ_HERO, OBJ_SIGN, OBJ_BOTTLE, OBJ_EVENT.
        List<int> vecObject = new(128);

        // world_loadmap.cpp:248-314: the tile loop.
        for (int i = 0; i < mp2.Tiles.Count; ++i)
        {
            Mp2Tile mp2tile = mp2.Tiles[i];
            Mp2TileInfo info = mp2tile.Info;

            // world_loadmap.cpp:253-260: 65 and 193 are the same Peasant Hut object.
            if (info.MapObjectType == 65)
            {
                info.MapObjectType = (byte)Mp2ObjectType.NonActionPeasantHut;
            }
            else if (info.MapObjectType == 193)
            {
                info.MapObjectType = (byte)Mp2ObjectType.PeasantHut;
            }

            // world_loadmap.cpp:262-275: a Price of Loyalty map named as a MP2 file is rejected
            // when the expansion data is not available.
            if (checkPoLObjects)
            {
                Mp2ObjectType objectType = (Mp2ObjectType)info.MapObjectType;
                switch (objectType)
                {
                    case Mp2ObjectType.Barrier:
                    case Mp2ObjectType.ExpansionDwelling:
                    case Mp2ObjectType.ExpansionObject:
                    case Mp2ObjectType.Jail:
                    case Mp2ObjectType.TravellerTent:
                        return false;
                    default:
                        break;
                }
            }

            Tile tile = new();
            Tiles.Add(tile);
            tile.Index = i;
            tile.SetTerrain(info.TerrainImageIndex, info.TerrainFlags);
            tile.Init(info);

            // world_loadmap.cpp:285-307: the add-on chain. The chain of the tile was resolved by
            // Mp2File with the same index rules (index > 0 and inside the add-on table).
            foreach (Mp2AddonInfo objectInfo in mp2tile.Addons)
            {
                Mp2ObjectIcnType groundObjectIcnType = (Mp2ObjectIcnType)(objectInfo.ObjectNameN1 >> 2);
                Mp2ObjectIcnType topObjectIcnType = (Mp2ObjectIcnType)(objectInfo.ObjectNameN2 >> 2);

                if (groundObjectIcnType != Mp2ObjectIcnType.Unknown)
                {
                    tile.PushGroundObjectPart(new ObjectPart(
                        (ObjectLayerType)(objectInfo.QuantityN & 0x03), objectInfo.Level1ObjectUid, groundObjectIcnType, objectInfo.BottomIcnImageIndex));
                }

                if (topObjectIcnType != Mp2ObjectIcnType.Unknown)
                {
                    tile.PushTopObjectPart(new ObjectPart(ObjectLayerType.ObjectLayer, objectInfo.Level2ObjectUid, topObjectIcnType, objectInfo.TopIcnImageIndex));
                }
            }

            tile.SortObjectParts();

            if (Mp2.DoesObjectNeedExtendedMetadata(tile.GetMainObjectType()))
            {
                vecObject.Add(i);
            }
        }

        // world_loadmap.cpp:327-377: the 72-entry castle table. Types 0x00..0x06 are towns, the
        // same values + 0x80 are castles.
        foreach (Mp2Position castle in mp2.Castles)
        {
            if (castle.IsEmpty)
            {
                continue;
            }

            int castleRace = castle.Type switch
            {
                0x00 or 0x80 => Race.KNGT,
                0x01 or 0x81 => Race.BARB,
                0x02 or 0x82 => Race.SORC,
                0x03 or 0x83 => Race.WRLK,
                0x04 or 0x84 => Race.WZRD,
                0x05 or 0x85 => Race.NECR,
                0x06 or 0x86 => Race.NONE,
                _ => -1,
            };

            if (castleRace >= 0)
            {
                Castles.AddCastle(new Castle(castle.X, castle.Y, castleRace));
            }

            // world_loadmap.cpp:376: every entry, even with an invalid type, is registered as a
            // capturable object.
            CapturedObjects.Set(MapIndex.GetIndexFromAbsPoint(castle.X, castle.Y), Mp2ObjectType.Castle, PlayerColor.NONE);
        }

        // world_loadmap.cpp:390-430: the 144-entry capturable object table.
        foreach (Mp2Position capture in mp2.CaptureObjects)
        {
            if (capture.IsEmpty)
            {
                continue;
            }

            Mp2ObjectType? objectType = capture.Type switch
            {
                0x00 => Mp2ObjectType.Sawmill,
                0x01 => Mp2ObjectType.AlchemistLab,
                0x02 or 0x03 or 0x04 or 0x05 or 0x06 => Mp2ObjectType.Mine,
                0x64 => Mp2ObjectType.Lighthouse,
                0x65 => Mp2ObjectType.DragonCity,
                0x67 => Mp2ObjectType.AbandonedMine,
                _ => null,
            };

            if (objectType is not null)
            {
                CapturedObjects.Set(MapIndex.GetIndexFromAbsPoint(capture.X, capture.Y), objectType.Value, PlayerColor.NONE);
            }
        }

        // world_loadmap.cpp:439-440: the obelisk count is stored but not used.
        byte obeliskCount = mp2.ObeliskCount;
        _ = obeliskCount;

        // world_loadmap.cpp:462-688: the info blocks (castle / sign / event / sphinx structures,
        // rumors and timed events) in the order of their metadata index.
        for (int i = 0; i < mp2.InfoBlockCount; ++i)
        {
            if (i >= mp2.InfoBlocks.Count)
            {
                break;
            }

            Mp2InfoBlock block = mp2.InfoBlocks[i];
            byte[] pblock = block.Data;
            if (pblock.Length == 0)
            {
                // world_loadmap.cpp:466-469: an empty block size is skipped.
                continue;
            }

            int objectTileId = -1;

            // world_loadmap.cpp:473-483: the tile whose metadata[0] is the block index + 1 and
            // whose main object part is on the object layer.
            foreach (int tileId in vecObject)
            {
                Tile candidate = Tiles[tileId];
                if (((int)candidate.MainObjectPart.LayerType & 0x3) != (int)ObjectLayerType.ObjectLayer)
                {
                    continue;
                }

                if (candidate.Metadata[0] == (uint)(i + 1))
                {
                    objectTileId = tileId;
                    break;
                }
            }

            if (objectTileId >= 0)
            {
                // world_loadmap.cpp:489-654: object structures.
                Tile tile = Tiles[objectTileId];
                Mp2ObjectType objectType = tile.GetMainObjectType();

                switch (objectType)
                {
                    case Mp2ObjectType.Castle:
                        if (Mp2Info.CastleStructureSize == pblock.Length)
                        {
                            Castle? castle = GetCastleEntrance(MapIndex.GetPoint(objectTileId));
                            if (castle is not null)
                            {
                                // Castle::LoadFromMP2 (castle.cpp:102-...; only the owner colour
                                // is read by the M4.1c placeholder, the full loader is M5).
                                castle.LoadFromMP2(pblock);
                                CapturedObjects.SetColor(tile.Index, castle.GetColor());
                            }
                        }

                        break;

                    case Mp2ObjectType.RandomTown:
                    case Mp2ObjectType.RandomCastle:
                        if (Mp2Info.CastleStructureSize == pblock.Length)
                        {
                            // The random castle's entrance tile is marked as OBJ_RNDCASTLE /
                            // OBJ_RNDTOWN instead of OBJ_CASTLE.
                            Castle? castle = GetCastle(MapIndex.GetPoint(objectTileId));
                            if (castle is not null)
                            {
                                castle.LoadFromMP2(pblock);
                                // Maps::UpdateCastleSprite / Maps::ReplaceRandomCastleObjectId (M4.2).
                                CapturedObjects.SetColor(tile.Index, castle.GetColor());
                            }
                        }

                        break;

                    case Mp2ObjectType.Jail:
                        // world_loadmap.cpp:528-582: Heroes::LoadFromMP2 (M5).
                        break;

                    case Mp2ObjectType.Hero:
                        // world_loadmap.cpp:583-623: Heroes::LoadFromMP2 (M5).
                        break;

                    case Mp2ObjectType.Sign:
                    case Mp2ObjectType.Bottle:
                        if (pblock.Length >= Mp2Info.SignStructureMinSize && pblock[0] == 0x01)
                        {
                            MapSign sign = new();
                            sign.LoadFromMP2(objectTileId, pblock);
                            MapObjects.Add(sign);
                        }

                        break;

                    case Mp2ObjectType.Event:
                        if (pblock.Length >= Mp2Info.EventStructureMinSize && pblock[0] == 0x01)
                        {
                            MapEvent mapEvent = new();
                            mapEvent.LoadFromMP2(objectTileId, pblock);
                            MapObjects.Add(mapEvent);
                        }

                        break;

                    case Mp2ObjectType.Sphinx:
                        if (pblock.Length >= Mp2Info.RiddleStructureMinSize && pblock[0] == 0x00)
                        {
                            MapSphinx sphinx = new();
                            sphinx.LoadFromMP2(objectTileId, pblock);
                            sphinx.Validate();
                            MapObjects.Add(sphinx);
                        }

                        break;

                    default:
                        break;
                }
            }
            else if (pblock[0] == 0x00)
            {
                // world_loadmap.cpp:657-684: a timed event or a rumor.
                if (pblock.Length >= Mp2Info.EventStructureMinSize && pblock[42] == 1)
                {
                    EventDate eventDate = new();
                    eventDate.LoadFromMP2(pblock);
                    AddEventDate(eventDate);
                }
                else if (pblock.Length >= Mp2Info.RumorStructureMinSize)
                {
                    // world_loadmap.cpp:674: the rumor is the null terminated string at byte 8.
                    string rumor = Encoding.Latin1.GetString(pblock, 8, pblock.Length - 8);
                    int end = rumor.IndexOf('\0');
                    if (end >= 0)
                    {
                        rumor = rumor[..end];
                    }

                    if (rumor.Length > 0)
                    {
                        CustomRumors.Add(rumor);
                    }
                }
            }
        }

        // world_loadmap.cpp:690-693: fixFrenchCharactersInStrings() only applies to the French
        // resources (M5/localization follow-up).

        // world_loadmap.cpp:699-701: updateCastleNames / updateArtifactStats (M4.1d).

        // world_loadmap.cpp:703-705.
        if (!ProcessNewMP2Map(filename, checkPoLObjects))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// <c>World::getCastleEntrance( tilePosition )</c> (world.cpp:391-413,
    /// <c>isValidCastleEntrance</c> world.cpp:415-419 / world.h:541).
    /// </summary>
    private Castle? GetCastleEntrance(Point tilePosition)
    {
        if (!IsValidCastleEntrance(tilePosition))
        {
            return null;
        }

        return Castles.Get(tilePosition);
    }

    /// <summary><c>World::isValidCastleEntrance</c> (world.cpp:415-419).</summary>
    private bool IsValidCastleEntrance(Point tilePosition) =>
        MapIndex.IsValidAbsPoint(tilePosition.X, tilePosition.Y) && GetTile(tilePosition.X, tilePosition.Y).GetMainObjectType(false) == Mp2ObjectType.Castle;

    /// <summary>
    /// <c>World::ProcessNewMP2Map</c> (world_loadmap.cpp:1429-1480): the post-load processing
    /// (tile metadata, hero/castle assignment, ultimate artifact, PostLoad). It needs the object
    /// catalog / artifact / hero modules and is tracked by fheroes2sharp-3443e9.5.1.6 (M4.1d2);
    /// the placeholder keeps the reading phase of M4.1c complete.
    /// </summary>
    private bool ProcessNewMP2Map(string filename, bool checkPoLObjects)
    {
        _ = filename;
        _ = checkPoLObjects;
        return true;
    }
}
