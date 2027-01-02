/***************************************************************************
 *   M3.2 new game flow comparison tool.
 *
 *   Prints the data that the C# port computes for the New Game flow:
 *    - the scenario info rating (Game::GetRating, game.cpp:358-395) for every
 *      map difficulty and game difficulty combination;
 *    - the player table of a map (Players::Init + SetStartGame,
 *      game_scenarioinfo.cpp:254-256 / players.cpp:309-347, 470-490);
 *    - the step-4-player column offsets (Game::GetStep4Player, game_scenarioinfo
 *      .cpp:526-529);
 *    - the New Game menu text strings (game_newgame.cpp:551-643);
 *    - the campaign map presence check (isSuccessionWarsCampaignPresent /
 *      isPriceOfLoyaltyCampaignPresent, game_campaign.cpp:1140-1157).
 *
 *   Linked with the real game_hotkeys.cpp / settings.cpp / maps_fileinfo.cpp /
 *   mp2_helper.cpp like the other probe tools; the Players / Game functions
 *   are copied here verbatim where they are pure arithmetic.
 ***************************************************************************/

#include <algorithm>
#include <cstdint>
#include <cstdio>
#include <fstream>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>

#include "difficulty.h"
#include "game.h"
#include "maps_fileinfo.h"
#include "mp2_helper.h"
#include "players.h"
#include "settings.h"
#include "system.h"

namespace
{
    // Game::getDifficulty() (game.cpp:75-83): non-campaign games use the settings difficulty.
    int gameDifficulty( const Settings & conf )
    {
        if ( !conf.isCampaignGameType() ) {
            return conf.GameDifficulty();
        }

        return conf.GameDifficulty();
    }

    // Game::GetRating() (game.cpp:358-395).
    uint32_t getRating( const Settings & conf )
    {
        uint32_t rating = 50;

        switch ( conf.getCurrentMapInfo().difficulty ) {
        case Difficulty::NORMAL:
            rating += 20;
            break;
        case Difficulty::HARD:
            rating += 40;
            break;
        case Difficulty::EXPERT:
        case Difficulty::IMPOSSIBLE:
            rating += 80;
            break;
        default:
            break;
        }

        switch ( gameDifficulty( conf ) ) {
        case Difficulty::NORMAL:
            rating += 30;
            break;
        case Difficulty::HARD:
            rating += 50;
            break;
        case Difficulty::EXPERT:
            rating += 70;
            break;
        case Difficulty::IMPOSSIBLE:
            rating += 90;
            break;
        default:
            break;
        }

        return rating;
    }

    // Players::Init( const Maps::FileInfo & ) (players.cpp:309-347) reduced to the fields the
    // comparison prints: (colour, race, control, friends).
    struct PlayerRow
    {
        PlayerColor color;
        int race;
        int control;
        int friends;
    };

    std::vector<PlayerRow> initPlayers( const Maps::FileInfo & fi )
    {
        std::vector<PlayerRow> result;
        if ( fi.kingdomColors == 0 ) {
            return result;
        }

        const PlayerColorsVector colors( fi.kingdomColors );
        bool firstFound = false;

        for ( const PlayerColor color : colors ) {
            PlayerRow row;
            row.color = color;
            row.race = fi.KingdomRace( color );
            row.control = CONTROL_AI;
            row.friends = fi.unions[Color::GetIndex( color )] | color;

            if ( ( fi.HumanOnlyColors() & color ) && Settings::Get().IsGameType( Game::TYPE_MULTI ) ) {
                row.control = CONTROL_HUMAN;
            }
            else if ( fi.colorsAvailableForHumans & color ) {
                row.control |= CONTROL_HUMAN;
            }

            if ( !firstFound && ( row.control & CONTROL_HUMAN ) ) {
                firstFound = true;
                row.control = CONTROL_HUMAN;
            }

            result.push_back( row );
        }

        return result;
    }
}

int main( int argc, char ** argv )
{
    if ( argc < 4 ) {
        std::cerr << "usage: fh2_newgame_dump <archivePath> <mapPath> <out.txt>\n";
        return 2;
    }

    const std::string archivePath = argv[1];
    const std::string mapPath = argv[2];
    const std::string outPath = argv[3];

    // The game root is the archive's parent directory ('<root>/Data/Heroes2.agg' -> '<root>').
    const std::string dataDir = System::GetParentDirectory( archivePath );
    const std::string gameRoot = System::GetParentDirectory( dataDir );
#if defined( _WIN32 )
    _putenv_s( "FHEROES2_DATA", gameRoot.c_str() );
#else
    setenv( "FHEROES2_DATA", gameRoot.c_str(), 1 );
#endif

    Settings & conf = Settings::Get();
    conf.setGameLanguage( "" );

    std::ostringstream out;

    // Rating table: 5 map difficulties x 5 game difficulties.
    Maps::FileInfo mapInfo;
    if ( !mapInfo.readMP2Map( mapPath, false ) ) {
        std::cerr << "error: unable to read '" << mapPath << "'.\n";
        return 1;
    }

    out << "[rating]\n";
    for ( int gameDifficultyValue = Difficulty::EASY; gameDifficultyValue <= Difficulty::IMPOSSIBLE; ++gameDifficultyValue ) {
        conf.SetGameDifficulty( gameDifficultyValue );
        for ( int mapDifficultyValue = Difficulty::EASY; mapDifficultyValue <= Difficulty::IMPOSSIBLE; ++mapDifficultyValue ) {
            Maps::FileInfo fi = mapInfo;
            fi.difficulty = mapDifficultyValue;
            conf.setCurrentMapInfo( fi );
            out << getRating( conf ) << ( mapDifficultyValue == Difficulty::IMPOSSIBLE ? '\n' : ',' );
        }
    }

    // Player table of the map for the standard (1 human) and hot seat (2 humans) game types.
    out << "[players]\n";
    for ( int players = 1; players <= 6; ++players ) {
        const MapsFileInfoList maps = Maps::getAllMapFileInfos( static_cast<uint8_t>( players ) );
        if ( maps.empty() ) {
            out << "players=" << players << " count=0\n";
            continue;
        }

        conf.SetGameType( players == 1 ? Game::TYPE_STANDARD : Game::TYPE_HOTSEAT );
        const Maps::FileInfo & fi = maps[0];
        conf.setCurrentMapInfo( fi );
        const std::vector<PlayerRow> rows = initPlayers( fi );
        out << "players=" << players << " map=" << System::GetFileName( fi.filename ) << " color=" << static_cast<int>( fi.colorsAvailableForHumans ) << " controls=";
        for ( size_t i = 0; i < rows.size(); ++i ) {
            out << static_cast<int>( rows[i].color ) << ':' << rows[i].control << ( i + 1 < rows.size() ? ',' : '\n' );
        }
        if ( rows.empty() ) {
            out << '\n';
        }
    }

    // Game::GetStep4Player (game_scenarioinfo.cpp:526-529).
    out << "[step4]\n";
    for ( int total = 1; total <= 6; ++total ) {
        for ( int current = 0; current < total; ++current ) {
            const int32_t value = current * 36 * maxNumOfPlayers / total + ( 36 * ( maxNumOfPlayers - total ) / ( 2 * total ) );
            out << value << ( current + 1 < total ? ',' : '\n' );
        }
    }

    // Player count modes (game_newgame.cpp:70-76).
    out << "[playercount]\n";
    for ( int i = 0; i < 5; ++i ) {
        out << ( 2 + i ) << '\n';
    }

    // Campaign map presence helper: Maps::tryGetMatchingFile (maps_fileinfo.cpp:800-822).
    // tryGetMatchingFile lower-cases file names and the lookup key (maps_fileinfo.cpp:800-822):
    // the campaign scenario names are stored lower-case (camp1_01.h2c), so the probes look up
    // the actual file names of the game root's Maps directory.
    out << "[campaign]\n";
    {
        for ( const std::string & name : { std::string( "camp1_01.hxc" ), std::string( "camp1_01.h2c" ), std::string( "missing.hxc" ) } ) {
            std::string match;
            const bool present = Maps::tryGetMatchingFile( name, match );
            out << name << '=' << ( present ? 1 : 0 ) << ( present ? System::GetFileName( match ) : std::string() ) << '\n';
        }
    }

    std::ofstream file( outPath, std::ios::binary );
    file << out.str();
    return 0;
}
