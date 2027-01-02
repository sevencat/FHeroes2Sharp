/***************************************************************************
 *   World map loader summary for the M4.1c comparison (World::LoadMapMP2).
 *
 *   Reads a .mp2/.mx2 map the way World::LoadMapMP2 (world_loadmap.cpp:141-709)
 *   does and prints the object and UID statistics of the loaded world:
 *   tile main object types (with the 65/193 Peasant Hut conversion), object
 *   part counts, the distinct object UIDs, the castle / capture tables, the
 *   map objects (signs, events, sphinxes), the timed events and rumors.
 *
 *   The tile class and its Init / sortObjectParts / pushGroundObjectPart code
 *   come from maps_tiles.h + the probe stubs (fh2_probe_engine_stubs.cpp),
 *   MP2::loadTile / loadAddon from the real mp2_helper.cpp. The reading loop is
 *   copied from world_loadmap.cpp line by line (like fh2_mp2_dump.cpp).
 *
 *   usage: fh2_world_dump <map> <out.txt>
 ***************************************************************************/

#include <algorithm>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <fstream>
#include <iostream>
#include <map>
#include <set>
#include <sstream>
#include <string>
#include <utility>
#include <vector>

#include "maps.h"
#include "maps_fileinfo.h"
#include "maps_tiles.h"
#include "mp2.h"
#include "mp2_helper.h"
#include "serialize.h"
#include "settings.h"
#include "system.h"

namespace
{
    // MP2::doesObjectNeedExtendedMetadata (mp2.cpp:1003-1021); mp2.cpp is not linked so the
    // switch is repeated here under a local name.
    bool needsExtendedMetadata( const MP2::MapObjectType type )
    {
        switch ( type ) {
        case MP2::OBJ_BOTTLE:
        case MP2::OBJ_CASTLE:
        case MP2::OBJ_EVENT:
        case MP2::OBJ_HERO:
        case MP2::OBJ_JAIL:
        case MP2::OBJ_RANDOM_CASTLE:
        case MP2::OBJ_RANDOM_TOWN:
        case MP2::OBJ_SIGN:
        case MP2::OBJ_SPHINX:
            return true;
        default:
            break;
        }

        return false;
    }

    // Maps::getColorRaceFromHeroSprite is not needed: the hero structures are not counted.

    // Castle::LoadFromMP2 owner colour byte (castle.cpp:215-230): 0..5 mean BLUE..PURPLE,
    // anything else is PlayerColor::NONE. Returns the PlayerColor bit mask value (color.h:46-56).
    int ownerColorFromCastleData( const std::vector<uint8_t> & data )
    {
        if ( data.empty() ) {
            return static_cast<int>( PlayerColor::NONE );
        }

        switch ( data[0] ) {
        case 0:
            return static_cast<int>( PlayerColor::BLUE );
        case 1:
            return static_cast<int>( PlayerColor::GREEN );
        case 2:
            return static_cast<int>( PlayerColor::RED );
        case 3:
            return static_cast<int>( PlayerColor::YELLOW );
        case 4:
            return static_cast<int>( PlayerColor::ORANGE );
        case 5:
            return static_cast<int>( PlayerColor::PURPLE );
        default:
            return static_cast<int>( PlayerColor::NONE );
        }
    }

    struct CapturedEntry
    {
        int objectType = 0;
        int color = static_cast<int>( PlayerColor::NONE );
    };

    // AllCastles registration (castle.cpp:2293-2335): the tiles covered by a castle.
    void addCastleTiles( std::map<std::pair<int, int>, size_t> & castleTiles, const std::pair<int, int> & center, const size_t id )
    {
        for ( int y = -2; y <= 1; ++y ) {
            for ( int x = -2; x <= 2; ++x ) {
                if ( y == 1 && x == 0 ) {
                    continue;
                }
                castleTiles.try_emplace( std::make_pair( center.first + x, center.second + y ), id );
            }
        }

        castleTiles.try_emplace( std::make_pair( center.first, center.second - 3 ), id );
    }
}

int main( int argc, char ** argv )
{
    if ( argc < 3 ) {
        std::cerr << "usage: fh2_world_dump <map> <out.txt>\n";
        return 2;
    }

    const std::string mapPath = argv[1];
    const std::string outPath = argv[2];

    // The game root is used by Settings for the language lookup; not needed for the dump.
    std::ostringstream out;
    out << "file=" << System::GetFileName( mapPath ) << '\n';

    StreamFile fs;
    if ( !fs.open( mapPath, "rb" ) || fs.getBE32() != 0x5C000000 ) {
        std::cerr << "error: unable to read '" << mapPath << "'.\n";
        return 1;
    }

    const size_t totalFileSize = fs.size();

    // world_loadmap.cpp:166-169: last 4 bytes are the object UID counter.
    fs.seek( totalFileSize - 4 );
    const uint32_t lastObjectUid = fs.getLE32();
    out << "lastObjectUid=" << lastObjectUid << '\n';

    // world_loadmap.cpp:172-198: width and height.
    fs.seek( MP2::MP2_MAP_INFO_SIZE - 8 );
    const uint32_t mapWidth = fs.getLE32();
    const uint32_t mapHeight = fs.getLE32();
    if ( mapWidth != mapHeight || mapWidth == 0 ) {
        std::cerr << "error: invalid dimensions.\n";
        return 1;
    }

    out << "width=" << mapWidth << '\n' << "height=" << mapHeight << '\n';

    const int32_t worldSize = static_cast<int32_t>( mapWidth * mapHeight );

    // The caller's isOriginalMp2File flag (dialog_file.cpp:265 / game_scenarioinfo.cpp:485):
    // mapInfo.version == GameVersion::SUCCESSION_WARS (readMP2Map sets it by the extension).
    Maps::FileInfo info;
    if ( !info.readMP2Map( mapPath, false ) ) {
        std::cerr << "error: unable to read the map info of '" << mapPath << "'.\n";
        return 1;
    }

    const bool isOriginalMp2File = ( info.version == GameVersion::SUCCESSION_WARS );
    const bool checkPoLObjects = !Settings::Get().isPriceOfLoyaltySupported() && isOriginalMp2File;

    fs.seek( MP2::MP2_MAP_INFO_SIZE );

    // world_loadmap.cpp:215-230: add-on table.
    fs.skip( static_cast<size_t>( worldSize ) * MP2::MP2_TILE_STRUCTURE_SIZE );
    const size_t addonCount = fs.getLE32();
    std::vector<MP2::MP2AddonInfo> vec_mp2addons( addonCount );
    for ( auto & mp2addon : vec_mp2addons ) {
        MP2::loadAddon( fs, mp2addon );
    }
    const size_t afterAddonInfoPos = fs.tell();

    // world_loadmap.cpp:239-314: tiles.
    fs.seek( MP2::MP2_MAP_INFO_SIZE );

    std::vector<Maps::Tile> vec_tiles( worldSize );
    std::vector<int32_t> vec_object;

    for ( int32_t i = 0; i < worldSize; ++i ) {
        Maps::Tile & tile = vec_tiles[i];

        MP2::MP2TileInfo mp2tile;
        MP2::loadTile( fs, mp2tile );
        if ( mp2tile.mapObjectType == 65 ) {
            mp2tile.mapObjectType = MP2::OBJ_NON_ACTION_PEASANT_HUT;
        }
        else if ( mp2tile.mapObjectType == 193 ) {
            mp2tile.mapObjectType = MP2::OBJ_PEASANT_HUT;
        }

        // world_loadmap.cpp:262-275: a PoL object in an original map is rejected when the
        // expansion data is not available.
        if ( checkPoLObjects ) {
            switch ( static_cast<MP2::MapObjectType>( mp2tile.mapObjectType ) ) {
            case MP2::OBJ_BARRIER:
            case MP2::OBJ_EXPANSION_DWELLING:
            case MP2::OBJ_EXPANSION_OBJECT:
            case MP2::OBJ_JAIL:
            case MP2::OBJ_TRAVELLER_TENT:
                out << "loaded=false\n";
                {
                    std::ofstream file( outPath, std::ios::binary );
                    file << out.str();
                }
                return 0;
            default:
                break;
            }
        }

        tile.setIndex( i );
        tile.setTerrain( mp2tile.terrainImageIndex, mp2tile.terrainFlags );
        tile.Init( mp2tile );

        size_t addonIndex = mp2tile.nextAddonIndex;
        while ( addonIndex > 0 ) {
            if ( vec_mp2addons.size() <= addonIndex ) {
                break;
            }

            const auto & objectInfo = vec_mp2addons[addonIndex];

            const MP2::ObjectIcnType groundObjectIcnType = static_cast<MP2::ObjectIcnType>( objectInfo.objectNameN1 >> 2 );
            const MP2::ObjectIcnType topObjectIcnType = static_cast<MP2::ObjectIcnType>( objectInfo.objectNameN2 >> 2 );

            if ( groundObjectIcnType != MP2::ObjectIcnType::OBJ_ICN_TYPE_UNKNOWN ) {
                tile.pushGroundObjectPart( { static_cast<Maps::ObjectLayerType>( objectInfo.quantityN & 0x03 ), objectInfo.level1ObjectUID, groundObjectIcnType,
                                             objectInfo.bottomIcnImageIndex } );
            }

            if ( topObjectIcnType != MP2::ObjectIcnType::OBJ_ICN_TYPE_UNKNOWN ) {
                tile.pushTopObjectPart( { Maps::OBJECT_LAYER, objectInfo.level2ObjectUID, topObjectIcnType, objectInfo.topIcnImageIndex } );
            }

            addonIndex = vec_mp2addons[addonIndex].nextAddonIndex;
        }

        tile.sortObjectParts();

        if ( needsExtendedMetadata( tile.getMainObjectType() ) ) {
            vec_object.push_back( i );
        }
    }

    // Statistics of the loaded tiles.
    uint32_t objectTypeHistogram[65536] = { 0 };
    uint64_t groundParts = 0;
    uint64_t topParts = 0;
    std::set<uint32_t> allUids;
    uint32_t maxUid = 0;
    for ( const Maps::Tile & tile : vec_tiles ) {
        ++objectTypeHistogram[static_cast<uint16_t>( tile.getMainObjectType() )];

        const Maps::ObjectPart & mainPart = tile.getMainObjectPart();
        if ( mainPart._uid != 0 ) {
            allUids.insert( mainPart._uid );
            maxUid = std::max( maxUid, mainPart._uid );
        }

        for ( const Maps::ObjectPart & part : tile.getGroundObjectParts() ) {
            ++groundParts;
            if ( part._uid != 0 ) {
                allUids.insert( part._uid );
                maxUid = std::max( maxUid, part._uid );
            }
        }

        for ( const Maps::ObjectPart & part : tile.getTopObjectParts() ) {
            ++topParts;
            if ( part._uid != 0 ) {
                allUids.insert( part._uid );
                maxUid = std::max( maxUid, part._uid );
            }
        }
    }

    out << "mainTypes=";
    {
        bool first = true;
        for ( int type = 0; type < 65536; ++type ) {
            if ( objectTypeHistogram[type] == 0 ) {
                continue;
            }
            if ( !first ) {
                out << ';';
            }
            out << type << ':' << objectTypeHistogram[type];
            first = false;
        }
        out << '\n';
    }

    out << "parts=ground:" << groundParts << ",top:" << topParts << '\n';
    out << "distinctUids=" << allUids.size() << '\n';
    out << "maxUid=" << maxUid << '\n';

    // world_loadmap.cpp:320-436: castle and capture tables.
    fs.seek( afterAddonInfoPos );

    std::vector<std::pair<std::pair<int, int>, int>> castles; // position, race value (Race::)
    std::map<std::pair<int, int>, size_t> castleTiles;        // AllCastles::_castleTiles mirror
    std::map<int32_t, CapturedEntry> captured;                // CapturedObjects mirror (keyed by tile index)

    for ( int32_t i = 0; i < MP2::MP2_CASTLE_COUNT; ++i ) {
        const int32_t posX = fs.get();
        const int32_t posY = fs.get();
        const int32_t castleType = fs.get();

        if ( 0xFF == posX && 0xFF == posY ) {
            continue;
        }

        int race = -1;
        switch ( castleType ) {
        case 0x00:
        case 0x80:
            race = Race::KNGT;
            break;
        case 0x01:
        case 0x81:
            race = Race::BARB;
            break;
        case 0x02:
        case 0x82:
            race = Race::SORC;
            break;
        case 0x03:
        case 0x83:
            race = Race::WRLK;
            break;
        case 0x04:
        case 0x84:
            race = Race::WZRD;
            break;
        case 0x05:
        case 0x85:
            race = Race::NECR;
            break;
        case 0x06:
        case 0x86:
            race = Race::NONE;
            break;
        default:
            break;
        }

        if ( race >= 0 ) {
            castles.emplace_back( std::make_pair( posX, posY ), race );
            addCastleTiles( castleTiles, std::make_pair( posX, posY ), castles.size() - 1 );
        }

        // world_loadmap.cpp:376: registered as a capturable object regardless of the type.
        if ( posX >= 0 && posY >= 0 ) {
            captured[posY * static_cast<int32_t>( mapWidth ) + posX] = { static_cast<int>( MP2::OBJ_CASTLE ), static_cast<int>( PlayerColor::NONE ) };
        }
    }

    for ( int32_t i = 0; i < MP2::MP2_CAPTURE_OBJECT_COUNT; ++i ) {
        const int32_t posX = fs.get();
        const int32_t posY = fs.get();
        const int32_t objectType = fs.get();

        if ( 0xFF == posX && 0xFF == posY ) {
            continue;
        }

        int type = -1;
        switch ( objectType ) {
        case 0x00:
            type = static_cast<int>( MP2::OBJ_SAWMILL );
            break;
        case 0x01:
            type = static_cast<int>( MP2::OBJ_ALCHEMIST_LAB );
            break;
        case 0x02:
        case 0x03:
        case 0x04:
        case 0x05:
        case 0x06:
            type = static_cast<int>( MP2::OBJ_MINE );
            break;
        case 0x64:
            type = static_cast<int>( MP2::OBJ_LIGHTHOUSE );
            break;
        case 0x65:
            type = static_cast<int>( MP2::OBJ_DRAGON_CITY );
            break;
        case 0x67:
            type = static_cast<int>( MP2::OBJ_ABANDONED_MINE );
            break;
        default:
            break;
        }

        if ( type >= 0 && posX >= 0 && posY >= 0 ) {
            captured[posY * static_cast<int32_t>( mapWidth ) + posX] = { type, static_cast<int>( PlayerColor::NONE ) };
        }
    }

    // world_loadmap.cpp:439-440: obelisk count (unused).
    (void)fs.get();

    // world_loadmap.cpp:444-459: info block count.
    uint32_t infoBlockCount = 0;
    while ( true ) {
        const uint32_t l = fs.get();
        const uint32_t h = fs.get();
        if ( 0 == h && 0 == l ) {
            break;
        }
        infoBlockCount = 256 * h + l - 1;
    }

    // The castle lookup of the reference: getCastleEntrance / getCastle.
    const auto getCastleOrNull = [&castleTiles, &castles]( const int32_t x, const int32_t y ) -> const std::pair<std::pair<int, int>, int> * {
        const auto iter = castleTiles.find( std::make_pair( x, y ) );
        return iter == castleTiles.end() ? nullptr : &castles[iter->second];
    };

    // world_loadmap.cpp:462-688: the info blocks.
    std::map<uint32_t, std::string> mapObjectKinds; // uid (tile index) -> kind
    uint32_t eventDateCount = 0;
    uint32_t rumorCount = 0;

    for ( uint32_t i = 0; i < infoBlockCount; ++i ) {
        int32_t objectTileId = -1;

        const size_t blockSize = fs.getLE16();
        if ( blockSize == 0 ) {
            continue;
        }

        const std::vector<uint8_t> pblock = fs.getRaw( blockSize );

        for ( const int32_t tileId : vec_object ) {
            const Maps::Tile & tile = vec_tiles[tileId];
            if ( ( static_cast<uint8_t>( tile.getMainObjectPart().layerType ) & 0x3 ) != Maps::OBJECT_LAYER ) {
                continue;
            }

            if ( tile.metadata()[0] == i + 1 ) {
                objectTileId = tileId;
                break;
            }
        }

        if ( 0 <= objectTileId ) {
            const Maps::Tile & tile = vec_tiles[objectTileId];
            const MP2::MapObjectType objectType = tile.getMainObjectType();

            switch ( objectType ) {
            case MP2::OBJ_CASTLE: {
                if ( MP2::MP2_CASTLE_STRUCTURE_SIZE != pblock.size() ) {
                    break;
                }

                // getCastleEntrance: the valid castle entrance tile has the OBJ_CASTLE main type.
                const int32_t px = objectTileId % static_cast<int32_t>( mapWidth );
                const int32_t py = objectTileId / static_cast<int32_t>( mapWidth );
                const bool validEntrance = px >= 0 && py >= 0 && py * static_cast<int32_t>( mapWidth ) + px < worldSize
                                           && vec_tiles[objectTileId].getMainObjectType() == MP2::OBJ_CASTLE;
                const auto * castle = validEntrance ? getCastleOrNull( px, py ) : nullptr;
                if ( castle != nullptr ) {
                    captured[tile.GetIndex()].color = ownerColorFromCastleData( pblock );
                }
                break;
            }
            case MP2::OBJ_RANDOM_TOWN:
            case MP2::OBJ_RANDOM_CASTLE: {
                if ( MP2::MP2_CASTLE_STRUCTURE_SIZE != pblock.size() ) {
                    break;
                }

                const int32_t px = objectTileId % static_cast<int32_t>( mapWidth );
                const int32_t py = objectTileId / static_cast<int32_t>( mapWidth );
                const auto * castle = getCastleOrNull( px, py );
                if ( castle != nullptr ) {
                    captured[tile.GetIndex()].color = ownerColorFromCastleData( pblock );
                }
                break;
            }
            case MP2::OBJ_JAIL:
            case MP2::OBJ_HERO:
                // Heroes are not part of the M4.1c comparison.
                break;
            case MP2::OBJ_SIGN:
            case MP2::OBJ_BOTTLE:
                if ( MP2::MP2_SIGN_STRUCTURE_MIN_SIZE <= pblock.size() && 0x01 == pblock[0] ) {
                    mapObjectKinds[static_cast<uint32_t>( objectTileId )] = "sign";
                }
                break;
            case MP2::OBJ_EVENT:
                if ( MP2::MP2_EVENT_STRUCTURE_MIN_SIZE <= pblock.size() && 0x01 == pblock[0] ) {
                    mapObjectKinds[static_cast<uint32_t>( objectTileId )] = "event";
                }
                break;
            case MP2::OBJ_SPHINX:
                if ( MP2::MP2_RIDDLE_STRUCTURE_MIN_SIZE <= pblock.size() && 0x00 == pblock[0] ) {
                    // MapSphinx::LoadFromMP2 (maps_objects.cpp:166-271) sets the UID only when the
                    // riddle is not empty; the riddle starts after 1 + 7 * 4 + 2 + 1 + 8 * 13 = 136
                    // bytes and runs to the first NUL.
                    const size_t riddleOffset = 1 + 7 * 4 + 2 + 1 + 8 * 13;
                    std::string riddle;
                    if ( riddleOffset < pblock.size() ) {
                        riddle.assign( reinterpret_cast<const char *>( pblock.data() ) + riddleOffset, pblock.size() - riddleOffset );
                        const size_t nul = riddle.find( '\0' );
                        if ( nul != std::string::npos ) {
                            riddle.resize( nul );
                        }
                    }

                    const uint32_t uid = riddle.empty() ? 0u : static_cast<uint32_t>( objectTileId );
                    mapObjectKinds[uid] = "sphinx";
                }
                break;
            default:
                break;
            }
        }
        else if ( 0x00 == pblock[0] ) {
            if ( MP2::MP2_EVENT_STRUCTURE_MIN_SIZE <= pblock.size() && pblock[42] == 1 ) {
                ++eventDateCount;
            }
            else if ( MP2::MP2_RUMOR_STRUCTURE_MIN_SIZE <= pblock.size() ) {
                const std::string rumor( reinterpret_cast<const char *>( pblock.data() ) + 8 );
                if ( !rumor.empty() ) {
                    ++rumorCount;
                }
            }
        }
    }

    out << "castles=";
    for ( size_t i = 0; i < castles.size(); ++i ) {
        if ( i > 0 ) {
            out << ';';
        }
        out << castles[i].first.first << ',' << castles[i].first.second << ',' << castles[i].second;
    }
    out << '\n';

    out << "captured=";
    {
        bool first = true;
        for ( const auto & [index, entry] : captured ) {
            if ( !first ) {
                out << ';';
            }
            out << index << ':' << entry.objectType << ':' << entry.color;
            first = false;
        }
        out << '\n';
    }

    out << "mapObjects=";
    {
        bool first = true;
        for ( const auto & [uid, kind] : mapObjectKinds ) {
            if ( !first ) {
                out << ';';
            }
            out << uid << ':' << kind;
            first = false;
        }
        out << '\n';
    }

    out << "eventDates=" << eventDateCount << '\n';
    out << "rumors=" << rumorCount << '\n';
    out << "loaded=true\n";

    std::ofstream file( outPath, std::ios::binary );
    file << out.str();
    return 0;
}
