/***************************************************************************
 *   Adventure map object catalog dump for the M4.2 comparison (map_object_info.cpp).
 *
 *   Links the real map_object_info.cpp and prints one object group
 *   (Maps::ObjectGroup) exactly as the catalog builds it: the object type and
 *   metadata of every object with its ground level parts (layer, object type,
 *   ICN type, ICN index, tile offset, animation frames) and the top level
 *   parts. The lookups getObjectPartByIcn / getObjectTypeByIcn and the tile
 *   offset helpers are printed as well.
 *
 *   usage: fh2_object_info_dump <GROUP_NAME> <out.txt>   (one group + its ICN table entries)
 *          fh2_object_info_dump current <out.txt>        (the groups ported in C# so far)
 ***************************************************************************/

#include <cstdint>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <iostream>
#include <set>
#include <sstream>
#include <string>
#include <vector>

#include "map_object_info.h"

namespace
{
    const char * groupName( const Maps::ObjectGroup group )
    {
        switch ( group ) {
        case Maps::ObjectGroup::NONE:
            return "NONE";
        case Maps::ObjectGroup::ROADS:
            return "ROADS";
        case Maps::ObjectGroup::STREAMS:
            return "STREAMS";
        case Maps::ObjectGroup::LANDSCAPE_MOUNTAINS:
            return "LANDSCAPE_MOUNTAINS";
        case Maps::ObjectGroup::LANDSCAPE_ROCKS:
            return "LANDSCAPE_ROCKS";
        case Maps::ObjectGroup::LANDSCAPE_TREES:
            return "LANDSCAPE_TREES";
        case Maps::ObjectGroup::LANDSCAPE_WATER:
            return "LANDSCAPE_WATER";
        case Maps::ObjectGroup::LANDSCAPE_MISCELLANEOUS:
            return "LANDSCAPE_MISCELLANEOUS";
        case Maps::ObjectGroup::LANDSCAPE_TOWN_BASEMENTS:
            return "LANDSCAPE_TOWN_BASEMENTS";
        case Maps::ObjectGroup::LANDSCAPE_FLAGS:
            return "LANDSCAPE_FLAGS";
        case Maps::ObjectGroup::ADVENTURE_ARTIFACTS:
            return "ADVENTURE_ARTIFACTS";
        case Maps::ObjectGroup::ADVENTURE_DWELLINGS:
            return "ADVENTURE_DWELLINGS";
        case Maps::ObjectGroup::ADVENTURE_MINES:
            return "ADVENTURE_MINES";
        case Maps::ObjectGroup::ADVENTURE_POWER_UPS:
            return "ADVENTURE_POWER_UPS";
        case Maps::ObjectGroup::ADVENTURE_TREASURES:
            return "ADVENTURE_TREASURES";
        case Maps::ObjectGroup::ADVENTURE_WATER:
            return "ADVENTURE_WATER";
        case Maps::ObjectGroup::ADVENTURE_MISCELLANEOUS:
            return "ADVENTURE_MISCELLANEOUS";
        case Maps::ObjectGroup::KINGDOM_HEROES:
            return "KINGDOM_HEROES";
        case Maps::ObjectGroup::KINGDOM_TOWNS:
            return "KINGDOM_TOWNS";
        case Maps::ObjectGroup::MONSTERS:
            return "MONSTERS";
        case Maps::ObjectGroup::MAP_EXTRAS:
            return "MAP_EXTRAS";
        default:
            return nullptr;
        }
    }

    void appendPart( std::ostringstream & out, const Maps::ObjectPartInfo & part )
    {
        // ObjectIcnType is a uint8_t enum: printing it as a number avoids the char overload.
        out << static_cast<unsigned>( part.icnType ) << ',' << part.icnIndex << ',' << part.tileOffset.x << ',' << part.tileOffset.y << ',' << part.objectType << ','
            << static_cast<int>( part.animationFrames );
    }

    void dumpGroup( std::ostringstream & out, const char * name, const Maps::ObjectGroup group )
    {
        const std::vector<Maps::ObjectInfo> & objects = Maps::getObjectsByGroup( group );

        out << "group=" << name << '\n';
        out << "count=" << objects.size() << '\n';

        for ( size_t i = 0; i < objects.size(); ++i ) {
            const Maps::ObjectInfo & object = objects[i];

            out << "object=" << i << ';' << object.objectType << ';' << object.metadata[0] << ';' << object.metadata[1] << ';' << object.groundLevelParts.size() << ';'
                << object.topLevelParts.size() << '\n';

            for ( const Maps::LayeredObjectPartInfo & part : object.groundLevelParts ) {
                out << "ground=";
                appendPart( out, part );
                out << ',' << static_cast<int>( part.layerType ) << '\n';
            }

            for ( const Maps::ObjectPartInfo & part : object.topLevelParts ) {
                out << "top=";
                appendPart( out, part );
                out << '\n';
            }

            // getObjectInfo( group, index ) must point to the same object.
            const Maps::ObjectInfo & lookedUp = Maps::getObjectInfo( group, static_cast<int32_t>( i ) );
            out << "lookup=" << ( &lookedUp == &object ? 1 : 0 ) << '\n';

            const std::vector<fheroes2::Point> occupied = Maps::getGroundLevelOccupiedTileOffset( object );
            out << "occupied=";
            for ( size_t j = 0; j < occupied.size(); ++j ) {
                if ( j > 0 ) {
                    out << ';';
                }
                out << occupied[j].x << ',' << occupied[j].y;
            }
            out << '\n';

            const std::vector<fheroes2::Point> used = Maps::getGroundLevelUsedTileOffset( object );
            out << "used=";
            for ( size_t j = 0; j < used.size(); ++j ) {
                if ( j > 0 ) {
                    out << ';';
                }
                out << used[j].x << ',' << used[j].y;
            }
            out << '\n';
        }
    }

    // The ICN lookup table for every ICN type 0..127 and index 0..511. The table always contains
    // all groups of the catalog; onlyParts != nullptr prints only the entries whose part comes
    // from one of the given groups (the ported ones). A ported group can neither add nor shadow
    // a part of another group (try_emplace at map_object_info.cpp:6121), so the filtered table
    // equals the table of a build that contains only the ported groups.
    void collectParts( std::set<const Maps::ObjectPartInfo *> & parts, const std::vector<Maps::ObjectInfo> & objects )
    {
        for ( const Maps::ObjectInfo & object : objects ) {
            for ( const Maps::LayeredObjectPartInfo & part : object.groundLevelParts ) {
                parts.insert( &part );
            }
            for ( const Maps::ObjectPartInfo & part : object.topLevelParts ) {
                parts.insert( &part );
            }
        }
    }

    void dumpIcnLookup( std::ostringstream & out, const std::set<const Maps::ObjectPartInfo *> * onlyParts )
    {
        // Every ICN type 0..127 and index 0..511: what getObjectPartByIcn / getObjectTypeByIcn return.
        // 65536 probes keep the output bounded while covering all valid ICN types.
        unsigned found = 0;
        for ( unsigned icnType = 0; icnType < 128; ++icnType ) {
            for ( unsigned icnIndex = 0; icnIndex < 512; ++icnIndex ) {
                const Maps::ObjectPartInfo * part = Maps::getObjectPartByIcn( static_cast<MP2::ObjectIcnType>( icnType ), icnIndex );
                const MP2::MapObjectType type = Maps::getObjectTypeByIcn( static_cast<MP2::ObjectIcnType>( icnType ), icnIndex );
                if ( part == nullptr || ( onlyParts != nullptr && onlyParts->find( part ) == onlyParts->end() ) ) {
                    continue;
                }
                ++found;
                out << "icn=" << icnType << ',' << icnIndex << ',';
                appendPart( out, *part );
                out << ',' << type << '\n';
            }
        }
        out << "icnFound=" << found << '\n';
    }
}

int main( int argc, char ** argv )
{
    if ( argc < 3 ) {
        std::cerr << "usage: fh2_object_info_dump <GROUP_NAME|current> <out.txt>\n";
        return 2;
    }

    const std::string group = argv[1];
    const std::string outPath = argv[2];

    std::ostringstream out;

    // The groups ported in C# so far: M4.2a (STREAMS .. MAP_EXTRAS), M4.2b (ROADS,
    // LANDSCAPE_MOUNTAINS, LANDSCAPE_ROCKS), M4.2c (LANDSCAPE_TREES, LANDSCAPE_WATER,
    // LANDSCAPE_MISCELLANEOUS) and M4.2d (ADVENTURE_DWELLINGS .. ADVENTURE_MISCELLANEOUS).
    const Maps::ObjectGroup portedGroups[] = { Maps::ObjectGroup::ROADS,
                                               Maps::ObjectGroup::STREAMS,
                                               Maps::ObjectGroup::LANDSCAPE_MOUNTAINS,
                                               Maps::ObjectGroup::LANDSCAPE_ROCKS,
                                               Maps::ObjectGroup::LANDSCAPE_TREES,
                                               Maps::ObjectGroup::LANDSCAPE_WATER,
                                               Maps::ObjectGroup::LANDSCAPE_MISCELLANEOUS,
                                               Maps::ObjectGroup::ADVENTURE_ARTIFACTS,
                                               Maps::ObjectGroup::ADVENTURE_DWELLINGS,
                                               Maps::ObjectGroup::ADVENTURE_MINES,
                                               Maps::ObjectGroup::ADVENTURE_POWER_UPS,
                                               Maps::ObjectGroup::ADVENTURE_TREASURES,
                                               Maps::ObjectGroup::ADVENTURE_WATER,
                                               Maps::ObjectGroup::ADVENTURE_MISCELLANEOUS,
                                               Maps::ObjectGroup::LANDSCAPE_TOWN_BASEMENTS,
                                               Maps::ObjectGroup::LANDSCAPE_FLAGS,
                                               Maps::ObjectGroup::KINGDOM_HEROES,
                                               Maps::ObjectGroup::KINGDOM_TOWNS,
                                               Maps::ObjectGroup::MONSTERS,
                                               Maps::ObjectGroup::MAP_EXTRAS };

    if ( group == "current" ) {
        // The groups ported in C# so far with the ICN lookup of their parts.
        std::set<const Maps::ObjectPartInfo *> parts;
        for ( const Maps::ObjectGroup g : portedGroups ) {
            dumpGroup( out, groupName( g ), g );
            collectParts( parts, Maps::getObjectsByGroup( g ) );
        }
        dumpIcnLookup( out, &parts );
    }
    else {
        bool known = false;
        for ( int g = 1; g < static_cast<int>( Maps::ObjectGroup::GROUP_COUNT ); ++g ) {
            const char * name = groupName( static_cast<Maps::ObjectGroup>( g ) );
            if ( name != nullptr && group == name ) {
                dumpGroup( out, name, static_cast<Maps::ObjectGroup>( g ) );
                std::set<const Maps::ObjectPartInfo *> parts;
                collectParts( parts, Maps::getObjectsByGroup( static_cast<Maps::ObjectGroup>( g ) ) );
                dumpIcnLookup( out, &parts );
                known = true;
                break;
            }
        }
        if ( !known ) {
            std::cerr << "error: unknown group '" << group << "'.\n";
            return 2;
        }
    }

    std::ofstream file( outPath, std::ios::binary );
    if ( !file ) {
        std::cerr << "error: unable to write '" << outPath << "'.\n";
        return 1;
    }
    const std::string text = out.str();
    file.write( text.data(), static_cast<std::streamsize>( text.size() ) );
    return 0;
}
