/***************************************************************************
 *   Standalone MP2 map reader for the M3.1 comparison.
 *
 *   Reads a .mp2/.mx2 file with the byte layout of Maps::FileInfo::readMP2Map
 *   (maps_fileinfo.cpp:192-360), MP2::loadTile / MP2::loadAddon
 *   (mp2_helper.cpp:29-54) and World::LoadMapMP2 (world_loadmap.cpp:141-680)
 *   and prints the parsed sections as text. Linked together with the real
 *   maps_fileinfo.cpp / mp2_helper.cpp / dir.cpp / tinyconfig.cpp so that the
 *   info header comes from the genuine fheroes2 code; the tile loop, add-on
 *   chain and trailing tables mirror world_loadmap.cpp line by line.
 ***************************************************************************/

#include <cstdint>
#include <cstdio>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>

#include "maps_fileinfo.h"
#include "mp2.h"
#include "mp2_helper.h"
#include "serialize.h"
#include "settings.h"
#include "system.h"

namespace
{
    std::string hex32( const uint32_t value )
    {
        char buffer[16];
        std::snprintf( buffer, sizeof( buffer ), "%08X", value );
        return buffer;
    }
}

int main( int argc, char ** argv )
{
    if ( argc < 3 ) {
        std::cerr << "usage: fh2_mp2_dump <map> <out.txt>\n";
        return 2;
    }

    const std::string mapPath = argv[1];
    const std::string outPath = argv[2];

    StreamFile fs;
    if ( !fs.open( mapPath, "rb" ) ) {
        std::cerr << "error: unable to open '" << mapPath << "'.\n";
        return 1;
    }

    std::ostringstream out;
    out << "file=" << System::GetFileName( mapPath ) << '\n';

    // Maps::FileInfo::readMP2Map (maps_fileinfo.cpp:192-360).
    Maps::FileInfo info;
    if ( !info.readMP2Map( mapPath, false ) ) {
        out << "info=invalid\n";
    }
    else {
        out << "name=" << info.name << '\n'
            << "description=" << info.description << '\n'
            << "width=" << info.width << '\n'
            << "height=" << info.height << '\n'
            << "difficulty=" << static_cast<int>( info.difficulty ) << '\n'
            << "kingdom=" << static_cast<int>( info.kingdomColors ) << '\n'
            << "human=" << static_cast<int>( info.colorsAvailableForHumans ) << '\n'
            << "comp=" << static_cast<int>( info.colorsAvailableForComp ) << '\n'
            << "randomRaces=" << static_cast<int>( info.colorsOfRandomRaces ) << '\n'
            << "vc=" << static_cast<int>( info.victoryConditionType ) << '\n'
            << "compAlsoWins=" << ( info.compAlsoWins ? 1 : 0 ) << '\n'
            << "allowNormalVictory=" << ( info.allowNormalVictory ? 1 : 0 ) << '\n'
            << "vcp=" << info.victoryConditionParams[0] << ',' << info.victoryConditionParams[1] << '\n'
            << "lc=" << static_cast<int>( info.lossConditionType ) << '\n'
            << "lcp=" << info.lossConditionParams[0] << ',' << info.lossConditionParams[1] << '\n'
            << "startWithHero=" << ( info.startWithHeroInFirstCastle ? 1 : 0 ) << '\n'
            << "version=" << static_cast<int>( info.version ) << '\n'
            << "races=";
        for ( int i = 0; i < maxNumOfPlayers; ++i ) {
            out << static_cast<int>( info.races[i] ) << ( i + 1 < maxNumOfPlayers ? ',' : '\n' );
        }
        out << "unions=";
        for ( int i = 0; i < maxNumOfPlayers; ++i ) {
            out << static_cast<int>( info.unions[i] ) << ( i + 1 < maxNumOfPlayers ? ',' : '\n' );
        }
    }

    if ( fs.getBE32() != 0x5C000000 ) {
        std::cerr << "error: bad magic.\n";
        return 1;
    }

    const size_t totalFileSize = fs.size();
    fs.seek( totalFileSize - 4 );
    const uint32_t lastObjectUid = fs.getLE32();
    out << "lastObjectUid=" << lastObjectUid << '\n';

    fs.seek( MP2::MP2_MAP_INFO_SIZE - 8 );
    const uint32_t mapWidth = fs.getLE32();
    const uint32_t mapHeight = fs.getLE32();
    out << "mapWidth=" << mapWidth << '\n' << "mapHeight=" << mapHeight << '\n';

    const uint32_t worldSize = mapWidth * mapHeight;
    fs.seek( MP2::MP2_MAP_INFO_SIZE );

    std::vector<MP2::MP2TileInfo> tiles( worldSize );
    for ( auto & tile : tiles ) {
        MP2::loadTile( fs, tile );
    }

    fs.seek( MP2::MP2_MAP_INFO_SIZE + static_cast<size_t>( worldSize ) * MP2::MP2_TILE_STRUCTURE_SIZE );
    const uint32_t addonCount = fs.getLE32();
    out << "addonCount=" << addonCount << '\n';
    std::vector<MP2::MP2AddonInfo> addons( addonCount );
    for ( auto & addon : addons ) {
        MP2::loadAddon( fs, addon );
    }
    const size_t afterAddonPos = fs.tell();
    out << "afterAddon=" << afterAddonPos << '\n';

    // Tile summary and first tile record.
    uint32_t objectTypeHistogram[256] = { 0 };
    uint32_t tilesWithAddons = 0;
    for ( const MP2::MP2TileInfo & tile : tiles ) {
        ++objectTypeHistogram[tile.mapObjectType];
        if ( tile.nextAddonIndex > 0 ) {
            ++tilesWithAddons;
        }
    }

    out << "tile0=" << tiles[0].terrainImageIndex << ',' << static_cast<int>( tiles[0].objectName1 ) << ',' << static_cast<int>( tiles[0].bottomIcnImageIndex ) << ','
        << static_cast<int>( tiles[0].quantity1 ) << ',' << static_cast<int>( tiles[0].quantity2 ) << ',' << static_cast<int>( tiles[0].objectName2 ) << ','
        << static_cast<int>( tiles[0].topIcnImageIndex ) << ',' << static_cast<int>( tiles[0].terrainFlags ) << ','
        << static_cast<int>( tiles[0].mapObjectType ) << ',' << tiles[0].nextAddonIndex << ',' << tiles[0].level1ObjectUID << ',' << tiles[0].level2ObjectUID << '\n';

    out << "tileLast=" << tiles.back().terrainImageIndex << ',' << static_cast<int>( tiles.back().objectName1 ) << ',' << static_cast<int>( tiles.back().bottomIcnImageIndex )
        << ',' << static_cast<int>( tiles.back().quantity1 ) << ',' << static_cast<int>( tiles.back().quantity2 ) << ',' << static_cast<int>( tiles.back().objectName2 )
        << ',' << static_cast<int>( tiles.back().topIcnImageIndex ) << ',' << static_cast<int>( tiles.back().terrainFlags ) << ','
        << static_cast<int>( tiles.back().mapObjectType ) << ',' << tiles.back().nextAddonIndex << ',' << tiles.back().level1ObjectUID << ','
        << tiles.back().level2ObjectUID << '\n';

    out << "tilesWithAddons=" << tilesWithAddons << '\n';

    // Object type histogram: sorted by type.
    out << "objectTypes=";
    bool first = true;
    for ( int i = 0; i < 256; ++i ) {
        if ( objectTypeHistogram[i] == 0 ) {
            continue;
        }
        if ( !first ) {
            out << ';';
        }
        out << i << ':' << objectTypeHistogram[i];
        first = false;
    }
    out << '\n';

    // Addon chain of the first tile with addons.
    for ( size_t i = 0; i < tiles.size(); ++i ) {
        if ( tiles[i].nextAddonIndex == 0 ) {
            continue;
        }
        out << "firstAddonTile=" << i << '\n';
        size_t addonIndex = tiles[i].nextAddonIndex;
        std::string chain;
        while ( addonIndex > 0 && addonIndex <= addons.size() ) {
            const MP2::MP2AddonInfo & a = addons[addonIndex];
            if ( !chain.empty() ) {
                chain += ';';
            }
            chain += std::to_string( addonIndex ) + "," + std::to_string( a.nextAddonIndex ) + "," + std::to_string( static_cast<int>( a.objectNameN1 ) ) + ","
                     + std::to_string( static_cast<int>( a.bottomIcnImageIndex ) ) + "," + std::to_string( static_cast<int>( a.quantityN ) ) + ","
                     + std::to_string( static_cast<int>( a.objectNameN2 ) ) + "," + std::to_string( static_cast<int>( a.topIcnImageIndex ) ) + ","
                     + std::to_string( a.level1ObjectUID ) + "," + std::to_string( a.level2ObjectUID );
            addonIndex = a.nextAddonIndex;
        }
        out << "chain=" << chain << '\n';
        break;
    }

    // Castle / capture / info blocks (world_loadmap.cpp:320-680).
    fs.seek( afterAddonPos );
    out << "castles=";
    {
        std::string line;
        for ( int32_t i = 0; i < MP2::MP2_CASTLE_COUNT; ++i ) {
            const int32_t posX = fs.get();
            const int32_t posY = fs.get();
            const int32_t castleType = fs.get();
            if ( 0xFF == posX && 0xFF == posY ) {
                continue;
            }
            if ( !line.empty() ) {
                line += ';';
            }
            line += std::to_string( posX ) + "," + std::to_string( posY ) + "," + std::to_string( castleType );
        }
        out << line << '\n';
    }

    out << "capture=";
    {
        std::string line;
        for ( int32_t i = 0; i < MP2::MP2_CAPTURE_OBJECT_COUNT; ++i ) {
            const int32_t posX = fs.get();
            const int32_t posY = fs.get();
            const int32_t objectType = fs.get();
            if ( 0xFF == posX && 0xFF == posY ) {
                continue;
            }
            if ( !line.empty() ) {
                line += ';';
            }
            line += std::to_string( posX ) + "," + std::to_string( posY ) + "," + std::to_string( objectType );
        }
        out << line << '\n';
    }

    const uint8_t obeliskCount = fs.get();
    out << "obeliskCount=" << static_cast<int>( obeliskCount ) << '\n';

    uint32_t infoBlockCount = 0;
    while ( true ) {
        const uint32_t l = fs.get();
        const uint32_t h = fs.get();
        if ( 0 == h && 0 == l ) {
            break;
        }
        infoBlockCount = 256 * h + l - 1;
    }
    out << "infoBlockCount=" << infoBlockCount << '\n';

    out << "infoBlocks=";
    {
        std::string line;
        for ( uint32_t i = 0; i < infoBlockCount; ++i ) {
            const size_t blockSize = fs.getLE16();
            if ( blockSize == 0 ) {
                continue;
            }
            const std::vector<uint8_t> pblock = fs.getRaw( blockSize );
            if ( !line.empty() ) {
                line += ';';
            }
            line += std::to_string( i ) + ":" + std::to_string( blockSize ) + ":" + hex32( pblock.empty() ? 0 : pblock[0] );
        }
        out << line << '\n';
    }

    out << "endOffset=" << fs.tell() << '\n';

    std::ofstream file( outPath, std::ios::binary );
    file << out.str();
    return 0;
}
