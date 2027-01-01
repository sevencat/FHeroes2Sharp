// --- Maps probe shims -------------------------------------------------------------------------
// Functions the real game sources compiled into fh2_reference need from translation units that
// pull in the whole kingdom/world modules (color.cpp, race.cpp, difficulty.cpp).
// The bodies below are copied verbatim from the reference sources so that the map list
// (maps_fileinfo.cpp) uses the genuine colour/race/difficulty helpers.

#include <cstdint>
#include <string>

#include "color.h"
#include "difficulty.h"
#include "race.h"
#include "translations.h"

PlayerColorsVector::PlayerColorsVector( const PlayerColorsSet colors )
{
    reserve( 6 );

    if ( colors & PlayerColor::BLUE ) {
        push_back( PlayerColor::BLUE );
    }
    if ( colors & PlayerColor::GREEN ) {
        push_back( PlayerColor::GREEN );
    }
    if ( colors & PlayerColor::RED ) {
        push_back( PlayerColor::RED );
    }
    if ( colors & PlayerColor::YELLOW ) {
        push_back( PlayerColor::YELLOW );
    }
    if ( colors & PlayerColor::ORANGE ) {
        push_back( PlayerColor::ORANGE );
    }
    if ( colors & PlayerColor::PURPLE ) {
        push_back( PlayerColor::PURPLE );
    }
}

namespace Color
{
    int GetIndex( const PlayerColor color )
    {
        switch ( color ) {
        case PlayerColor::BLUE:
            return 0;
        case PlayerColor::GREEN:
            return 1;
        case PlayerColor::RED:
            return 2;
        case PlayerColor::YELLOW:
            return 3;
        case PlayerColor::ORANGE:
            return 4;
        case PlayerColor::PURPLE:
            return 5;
        default:
            break;
        }

        // NONE
        return 6;
    }

    PlayerColor IndexToColor( const int index )
    {
        switch ( index ) {
        case 0:
            return PlayerColor::BLUE;
        case 1:
            return PlayerColor::GREEN;
        case 2:
            return PlayerColor::RED;
        case 3:
            return PlayerColor::YELLOW;
        case 4:
            return PlayerColor::ORANGE;
        case 5:
            return PlayerColor::PURPLE;
        default:
            break;
        }

        return PlayerColor::NONE;
    }}

uint8_t Race::IndexToRace( const int index )
{
    switch ( index ) {
    case 0:
        return Race::KNGT;
    case 1:
        return Race::BARB;
    case 2:
        return Race::SORC;
    case 3:
        return Race::WRLK;
    case 4:
        return Race::WZRD;
    case 5:
        return Race::NECR;
    case 6:
        return Race::MULT;
    case 7:
        return Race::RAND;
    default:
        break;
    }

    return Race::NONE;
}

std::string Difficulty::String( int difficulty )
{
    switch ( difficulty ) {
    case Difficulty::EASY:
        return _( "difficulty|Easy" );
    case Difficulty::NORMAL:
        return _( "difficulty|Normal" );
    case Difficulty::HARD:
        return _( "difficulty|Hard" );
    case Difficulty::EXPERT:
        return _( "difficulty|Expert" );
    case Difficulty::IMPOSSIBLE:
        return _( "difficulty|Impossible" );
    default:
        break;
    }

    return "Unknown";
}
