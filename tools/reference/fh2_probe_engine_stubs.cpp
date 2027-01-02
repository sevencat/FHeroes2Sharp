/***************************************************************************
 *   Reference probe support for fheroes2sharp: engine pieces needed by the
 *   game sources compiled into fh2_reference.exe.
 *
 *   fh2_reference compiles src/fheroes2/game/game_hotkeys.cpp,
 *   src/fheroes2/system/settings.cpp and src/engine/tinyconfig.cpp verbatim
 *   (see tools/scripts/BuildReferenceTool.ps1). The symbols below are the
 *   engine accessors the settings call: the render engine window
 *   (screen.cpp), the cursor (cursor.cpp), logging (logging.cpp), the players
 *   (players.cpp) and the save serialization (game_io.cpp). Those translation
 *   units pull in SDL video / audio and the whole game state and are not part
 *   of the probe. The option bits themselves are stored by the real
 *   settings.cpp code, so the probe only records the requests.
 ***************************************************************************/

#include <cstdint>
#include <cstring>
#include <string>
#include <vector>

#include "cursor.h"
#include "game_interface.h"
#include "localevent.h"
#include "game.h"
#include "difficulty.h"
#include "race.h"
#include "render_processor.h"
#include "translations.h"
#include "dir.h"
#include "logging.h"
#include "save_format_version.h"
#include "game_io.h"
#include "interface_gamearea.h"
#include "players.h"
#include "save_format_version.h"
#include "screen.h"
#include "serialize.h"
#include "settings.h"
#include "ui_language.h"
#include "ui_tool.h"
#include "translations.h"
#include "map_format_info.h"
#include "maps_tiles.h"
#include "maps_tiles_helper.h"
#include "mp2_helper.h"
#include <cassert>

// --- Render engine / cursor (settings.cpp:804-806, 814-821, 850-854, 929-931) ------------------
// fheroes2::engine() returns the render engine singleton of screen.cpp (Display::_engine). The
// probe's Display owns the ProbeRenderEngine of fh2_assets_stub.cpp; the window operations are
// no-ops here.

namespace fheroes2
{
    namespace
    {
        // The probe's own render engine: only the window operations of settings.cpp are called.
        class ProbeRenderEngine final : public BaseRenderEngine
        {
        };

        ProbeRenderEngine & probeEngine()
        {
            static ProbeRenderEngine instance;
            return instance;
        }
    }

    BaseRenderEngine & engine()
    {
        return probeEngine();
    }
}

Cursor & Cursor::Get()
{
    static Cursor instance;
    return instance;
}

// cursor.cpp:239-271 CursorRestorer. dialog_selectscenario.cpp:483 creates a
// CursorRestorer( true, Cursor::POINTER ), which shows the cursor for the duration of the
// dialog; the probe never draws the software cursor, so only the visibility toggles.
CursorRestorer::CursorRestorer( const bool visible, const int theme )
{
    Cursor::Get().SetThemes( theme );
    fheroes2::cursor().show( visible );
}

CursorRestorer::~CursorRestorer()
{
    fheroes2::cursor().show( _visible );
    Cursor::Get().SetThemes( _theme );
}

// ui_dialog.cpp is not linked (it pulls the dialog framework): Dialog::SelectScenario only needs
// the two text message entry points for its tool tips and the delete confirmation, never called
// by the probe's drawing path.
namespace fheroes2
{
    int showMessage( const TextBase & /*header*/, const TextBase & /*body*/, const int /*buttons*/,
                     const std::vector<const DialogElement *> & /*elements*/ )
    {
        return 0;
    }

    int showStandardTextMessage( std::string /*headerText*/, std::string /*messageBody*/, const int /*buttons*/,
                                 const std::vector<const DialogElement *> & /*elements*/ )
    {
        return 0;
    }
}

// cursor.cpp:37-71 Cursor::SetThemes. cursor.cpp is not linked (it pulls the cursor ICNs and the
// event layer); the scenario selection probe creates a CursorRestorer( true, Cursor::POINTER )
// (dialog_selectscenario.cpp:483), which only needs the theme to be stored and the cursor made
// visible. No sprite is drawn: the probe compares the frame without the software cursor.
void Cursor::SetThemes( const int theme, const bool /*force*/ )
{
    _theme = theme;
    fheroes2::cursor().show( true );
}

void Cursor::Refresh()
{
}

// --- MovableSprite / ui_tool (ui_tool.cpp:123-180, ui_tool.cpp:340-347) ---------------------
// The ListBox of interface_list.h stores its scroll buttons as MovableSprite and its timed
// validators as TimedEventValidator. ui_tool.cpp is not linked (it pulls in the game loop), so
// the members the list draws with are reimplemented with the same arithmetic as ui_tool.cpp.

namespace fheroes2
{
    MovableSprite::MovableSprite()
        : _restorer( Display::instance(), 0, 0, 0, 0 )
    {
        // Do nothing.
    }

    MovableSprite::MovableSprite( const int32_t width, const int32_t height, const int32_t x, const int32_t y )
        : Sprite( width, height, x, y )
        , _restorer( Display::instance(), x, y, width, height )
        , _isHidden( height == 0 && width == 0 )
    {
        // Do nothing.
    }

    MovableSprite::MovableSprite( const Sprite & sprite )
        : Sprite( sprite )
        , _restorer( Display::instance(), 0, 0, 0, 0 )
        , _isHidden( false )
    {
        // Do nothing.
    }

    MovableSprite::~MovableSprite()
    {
        if ( _isHidden ) {
            _restorer.reset();
        }
    }

    MovableSprite & MovableSprite::operator=( const Sprite & sprite )
    {
        if ( this == &sprite ) {
            return *this;
        }

        Sprite::operator=( sprite );

        _restorer.update( x(), y(), width(), height() );

        return *this;
    }

    void MovableSprite::setPosition( const int32_t x, const int32_t y )
    {
        if ( _isHidden ) {
            Sprite::setPosition( x, y );
            return;
        }

        hide();
        Sprite::setPosition( x, y );
        show();
    }

    void MovableSprite::show()
    {
        if ( _isHidden ) {
            _restorer.update( x(), y(), width(), height() );
            Blit( *this, Display::instance(), x(), y() );
            _isHidden = false;
        }
    }

    void TimedEventValidator::senderUpdate( const ActionObject * sender )
    {
        if ( sender == nullptr ) {
            return;
        }
        _delayBeforeFirstUpdateMs.reset();
        _delayBetweenUpdateMs.reset();
    }
}

// --- LocalEvent (localevent.cpp; only the queries the ListBox makes must resolve) -----------
bool LocalEvent::HandleEvents( const bool /*sleepAfterEventProcessing*/, const bool /*allowExit*/ )
{
    return false;
}

bool LocalEvent::MouseClickLeft()
{
    return false;
}

bool LocalEvent::MouseLongPressLeft( const fheroes2::Rect & /*rt*/ )
{
    return false;
}

// --- Players (settings.cpp:1022-1034 isEvilInterfaceEnabled, 1286-1299 serialization) -------
// players.cpp and race.cpp are not linked: the probe never creates players, so an empty Players
// list is enough. isEvilInterfaceEnabled() only asks the players for the DYNAMIC interface type.

Player * Players::GetCurrent()
{
    return nullptr;
}

const Player * Players::GetCurrent() const
{
    return nullptr;
}

// players.cpp:295-347 Players::Init( const Maps::FileInfo & ) + Players::Clear (players.cpp:283-293):
// the scenario info frame needs the real player list (colour / race / control / friends).
void Players::Init( const Maps::FileInfo & fi )
{
    if ( fi.kingdomColors == 0 ) {
        return;
    }

    clear();

    const PlayerColorsVector colors( fi.kingdomColors );
    Player * first = nullptr;

    for ( const PlayerColor color : colors ) {
        Player * player = new Player( color );
        player->SetRace( fi.KingdomRace( color ) );
        player->SetControl( CONTROL_AI );
        player->SetFriends( fi.unions[Color::GetIndex( color )] | color );

        if ( ( fi.HumanOnlyColors() & color ) && Settings::Get().IsGameType( Game::TYPE_MULTI ) ) {
            player->SetControl( CONTROL_HUMAN );
        }
        else if ( fi.colorsAvailableForHumans & color ) {
            player->SetControl( player->GetControl() | CONTROL_HUMAN );
        }

        if ( !first && ( player->GetControl() & CONTROL_HUMAN ) ) {
            first = player;
        }

        push_back( player );
    }

    if ( first ) {
        first->SetControl( CONTROL_HUMAN );
    }
}

// --- Adventure map (game_hotkeys.cpp:388-396 HotKeyPressEvent) -------------------------------
// Interface::AdventureMap (game_interface.cpp) and the game area (interface_gamearea.cpp) are
// not linked: HotKeyPressEvent is never called by the probe, it only has to resolve.

void Interface::GameArea::setFastScrollStatus( const bool /*enable*/ )
{
}

namespace Interface
{
    AdventureMap & AdventureMap::Get()
    {
        std::abort();
    }
}

// --- Save serialization (settings.cpp:1284-1300) ----------------------------------------------
// game_io.cpp and players.cpp are not linked: the stream operators are never called by the
// settings probe, they only have to resolve. Settings' own operators are in settings.cpp; the
// Maps::FileInfo and Players operators they call are below.

bool Player::isPlay() const
{
    return false;
}

uint16_t Game::GetVersionOfCurrentSaveFile()
{
    return CURRENT_FORMAT_VERSION;
}

// Maps::FileInfo and its stream operators are now the real maps_fileinfo.cpp.

OStreamBase & operator<<( OStreamBase & stream, const Players & /*players*/ )
{
    return stream;
}

IStreamBase & operator>>( IStreamBase & stream, Players & /*players*/ )
{
    return stream;
}

// --- Font resources / translation / system info (settings.cpp:593, 596-619, 861) --------------
// ui_language.cpp, the gettext implementation (translations.cpp) and render_processor.cpp are
// not linked: the probe only records the requests. The text support mode and the system info
// flag are stored by the real settings.cpp code.

namespace fheroes2
{
    void updateAlphabet( const std::string & /*abbreviation*/ )
    {
    }

    RenderProcessor & RenderProcessor::instance()
    {
        static RenderProcessor instance;
        return instance;
    }
}

namespace Translation
{
    void reset()
    {
    }

    // translations.cpp:646-649: getNonTranslated strips the "context|" prefix (stripContext).
    const char * getNonTranslated( const char * str )
    {
        if ( str == nullptr ) {
            return str;
        }
        const char * bar = std::strchr( str, '|' );
        return ( bar == nullptr ) ? str : bar + 1;
    }

    std::pair<bool, bool> setLanguage( const std::string_view /*language*/ )
    {
        return { false, false };
    }

    bool setLanguage( const std::string & /*language*/, const std::string_view /*filePath*/ )
    {
        return false;
    }
}

bool Race::isEvilRace( const int /*race*/ )
{
    return false;
}

// --- Language names (ui_language.cpp:162-298; ui_language.cpp is not linked) ----------------
// ui_option_item.cpp drawLanguage() calls getLanguageFromAbbreviation (the abbreviation -> enum
// lookup table, ui_language.cpp:47-72) and getLanguageName (the translated display name,
// ui_language.cpp:162-218). Both are transcribed here from ui_language.cpp; the translation
// catalog of the probe is empty, so getLanguageName returns the untranslated English msgid
// (Translation::gettext identity).
namespace fheroes2
{
    SupportedLanguage getLanguageFromAbbreviation( const std::string & abbreviation )
    {
        // ui_language.cpp:47-72: the lower-case abbreviation/name to language table.
        static const std::map<std::string, SupportedLanguage, std::less<>> languageName{
            { "pl", SupportedLanguage::Polish },     { "polish", SupportedLanguage::Polish },     { "de", SupportedLanguage::German },
            { "german", SupportedLanguage::German }, { "fr", SupportedLanguage::French },         { "french", SupportedLanguage::French },
            { "ru", SupportedLanguage::Russian },    { "russian", SupportedLanguage::Russian },   { "it", SupportedLanguage::Italian },
            { "italian", SupportedLanguage::Italian }, { "cs", SupportedLanguage::Czech },       { "czech", SupportedLanguage::Czech },
            { "nb", SupportedLanguage::Norwegian },  { "norwegian", SupportedLanguage::Norwegian }, { "be", SupportedLanguage::Belarusian },
            { "belarusian", SupportedLanguage::Belarusian }, { "uk", SupportedLanguage::Ukrainian }, { "ukrainian", SupportedLanguage::Ukrainian },
            { "bg", SupportedLanguage::Bulgarian },  { "bulgarian", SupportedLanguage::Bulgarian }, { "es", SupportedLanguage::Spanish },
            { "spanish", SupportedLanguage::Spanish }, { "pt", SupportedLanguage::Portuguese },   { "portuguese", SupportedLanguage::Portuguese },
            { "sv", SupportedLanguage::Swedish },    { "swedish", SupportedLanguage::Swedish },  { "tr", SupportedLanguage::Turkish },
            { "turkish", SupportedLanguage::Turkish }, { "ro", SupportedLanguage::Romanian },     { "romanian", SupportedLanguage::Romanian },
            { "nl", SupportedLanguage::Dutch },      { "dutch", SupportedLanguage::Dutch },      { "hu", SupportedLanguage::Hungarian },
            { "hungarian", SupportedLanguage::Hungarian }, { "da", SupportedLanguage::Danish },   { "danish", SupportedLanguage::Danish },
            { "sk", SupportedLanguage::Slovak },     { "slovak", SupportedLanguage::Slovak },    { "vi", SupportedLanguage::Vietnamese },
            { "vietnamese", SupportedLanguage::Vietnamese }, { "el", SupportedLanguage::Greek }, { "greek", SupportedLanguage::Greek },
            { "eo", SupportedLanguage::Esperanto },  { "esperanto", SupportedLanguage::Esperanto },
        };

        if ( abbreviation.empty() ) {
            return SupportedLanguage::English;
        }

        std::string name = abbreviation;
        for ( char & c : name ) {
            if ( c >= 'A' && c <= 'Z' ) {
                c = static_cast<char>( c - 'A' + 'a' );
            }
        }

        const auto iter = languageName.find( name );
        if ( iter == languageName.end() ) {
            // Unsupported language. Fallback to English.
            return SupportedLanguage::English;
        }

        return iter->second;
    }

    const char * getLanguageName( const SupportedLanguage language )
    {
        // ui_language.cpp:162-218: the msgids passed through Translation::gettext.
        switch ( language ) {
        case SupportedLanguage::English:
            return Translation::gettext( "English" );
        case SupportedLanguage::French:
            return Translation::gettext( "French" );
        case SupportedLanguage::Polish:
            return Translation::gettext( "Polish" );
        case SupportedLanguage::German:
            return Translation::gettext( "German" );
        case SupportedLanguage::Russian:
            return Translation::gettext( "Russian" );
        case SupportedLanguage::Italian:
            return Translation::gettext( "Italian" );
        case SupportedLanguage::Czech:
            return Translation::gettext( "Czech" );
        case SupportedLanguage::Spanish:
            return Translation::gettext( "Spanish" );
        case SupportedLanguage::Belarusian:
            return Translation::gettext( "Belarusian" );
        case SupportedLanguage::Bulgarian:
            return Translation::gettext( "Bulgarian" );
        case SupportedLanguage::Danish:
            return Translation::gettext( "Danish" );
        case SupportedLanguage::Dutch:
            return Translation::gettext( "Dutch" );
        case SupportedLanguage::Esperanto:
            return Translation::gettext( "Esperanto" );
        case SupportedLanguage::Greek:
            return Translation::gettext( "Greek" );
        case SupportedLanguage::Hungarian:
            return Translation::gettext( "Hungarian" );
        case SupportedLanguage::Norwegian:
            return Translation::gettext( "Norwegian" );
        case SupportedLanguage::Portuguese:
            return Translation::gettext( "Portuguese" );
        case SupportedLanguage::Romanian:
            return Translation::gettext( "Romanian" );
        case SupportedLanguage::Slovak:
            return Translation::gettext( "Slovak" );
        case SupportedLanguage::Swedish:
            return Translation::gettext( "Swedish" );
        case SupportedLanguage::Turkish:
            return Translation::gettext( "Turkish" );
        case SupportedLanguage::Ukrainian:
            return Translation::gettext( "Ukrainian" );
        case SupportedLanguage::Vietnamese:
            return Translation::gettext( "Vietnamese" );
        default:
            break;
        }
        return Translation::gettext( "English" );
    }
}

// --- Maps (maps_fileinfo.cpp) -----------------------------------------------------------------
// The scenario list exporter compiles the real maps_fileinfo.cpp. Its Resurrection (.fh2m) path
// needs the map format reader (map_format_helper.cpp / map_format_info.cpp) and the MP2 header's
// hero-loss branch needs Maps::Tile (maps_tiles.cpp); both belong to later milestones. Until
// then the probe has stubs that are never reached by the reference maps (none of them uses the
// .fh2m format or the single-human-hero-loss branch).

namespace Maps
{
    namespace Map_Format
    {
        bool loadBaseMap( const std::string & /*path*/, BaseMapFormat & /*map*/ )
        {
            return false;
        }
    }

    bool setInGameLanguage( Map_Format::BaseMapFormat & /*map*/, const fheroes2::SupportedLanguage /*language*/ )
    {
        return false;
    }

    // Maps::Tile::Init (maps_tiles.cpp:392-427), verbatim except the DEBUG_LOG block (it needs
    // MP2::doesObjectContainMetadata from mp2.cpp) and setMainObjectType's world.resetPathfinder()
    // call (maps_tiles.cpp:477-482); mp2.cpp and world.cpp are not linked into the probe yet.
void Maps::Tile::Init( const MP2::MP2TileInfo & mp2 )
{
    _metadata[0] = ( ( ( mp2.quantity2 << 8 ) + mp2.quantity1 ) >> 3 );

    // Maps::Tile::setMainObjectType (maps_tiles.cpp:477-482) sets the type and resets the pathfinder.
    _mainObjectType = static_cast<MP2::MapObjectType>( mp2.mapObjectType );

    // In the original Editor the road bit is set even if no road exist.
    // It is important to verify the existence of a road without relying on this bit.

    const MP2::ObjectIcnType bottomObjectIcnType = static_cast<MP2::ObjectIcnType>( mp2.objectName1 >> 2 );
    if ( bottomObjectIcnType != MP2::ObjectIcnType::OBJ_ICN_TYPE_UNKNOWN ) {
        pushGroundObjectPart( { static_cast<ObjectLayerType>( mp2.quantity1 & 0x03 ), mp2.level1ObjectUID, bottomObjectIcnType, mp2.bottomIcnImageIndex } );
    }

    const MP2::ObjectIcnType topObjectIcnType = static_cast<MP2::ObjectIcnType>( mp2.objectName2 >> 2 );
    if ( topObjectIcnType != MP2::ObjectIcnType::OBJ_ICN_TYPE_UNKNOWN ) {
        // Top layer objects do not have any internal structure (layers) so all of them should have the same internal layer.
        // TODO: remove layer type for top layer objects.

        // One object part for a crack object has invalid layer.
        // This causes a rendering bug which is also present in the original game.
        if ( topObjectIcnType == MP2::OBJ_ICN_TYPE_OBJNCRCK && mp2.topIcnImageIndex == 226 ) {
            pushGroundObjectPart( { ObjectLayerType::TERRAIN_LAYER, mp2.level2ObjectUID, topObjectIcnType, mp2.topIcnImageIndex } );
        }
        else {
            pushTopObjectPart( { OBJECT_LAYER, mp2.level2ObjectUID, topObjectIcnType, mp2.topIcnImageIndex } );
        }
    }
}

    // Maps::Tile::isSpriteRoad (maps_tiles.cpp:821-842).
bool Maps::Tile::isSpriteRoad( const MP2::ObjectIcnType objectIcnType, const uint8_t imageIndex )
{
    switch ( objectIcnType ) {
    case MP2::OBJ_ICN_TYPE_ROAD: {
        static const std::set<uint8_t> allowedIndecies{ 0,  2,  3,  4,  5,  6,  7,  9,  12, 13, 14, 16, 17, 18, 19, 20, 21, 26, 28, 29,
                                                        30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48 };
        return ( allowedIndecies.count( imageIndex ) == 1 );
    }
    case MP2::OBJ_ICN_TYPE_OBJNTOWN: {
        static const std::set<uint8_t> allowedIndecies{ 13, 29, 45, 61, 77, 93, 109, 125, 141, 157, 173, 189 };
        return ( allowedIndecies.count( imageIndex ) == 1 );
    }
    case MP2::OBJ_ICN_TYPE_OBJNTWRD: {
        static const std::set<uint8_t> allowedIndecies{ 13, 29 };
        return ( allowedIndecies.count( imageIndex ) == 1 );
    }
    default:
        break;
    }

    return false;
}

    // Maps::Tile::pushGroundObjectPart (maps_tiles.cpp:844-851).
void Maps::Tile::pushGroundObjectPart( ObjectPart part )
{
    if ( isSpriteRoad( part.icnType, part.icnIndex ) ) {
        _isTileMarkedAsRoad = true;
    }

    _groundObjectPart.emplace_back( part );
}

    // Maps::Tile::sortObjectParts (maps_tiles.cpp:853-889).
void Maps::Tile::sortObjectParts()
{
    if ( _groundObjectPart.empty() ) {
        // Nothing to sort.
        return;
    }

    // Push everything to the container and sort it by level.
    if ( _mainObjectPart.icnType != MP2::OBJ_ICN_TYPE_UNKNOWN ) {
        _groundObjectPart.emplace_front( _mainObjectPart );
    }

    // Sort by internal layers.
    _groundObjectPart.sort( []( const auto & left, const auto & right ) { return ( left.layerType > right.layerType ); } );

    if ( !_groundObjectPart.empty() ) {
        auto highestPriorityPartIter = _groundObjectPart.end();

        while ( highestPriorityPartIter != _groundObjectPart.begin() ) {
            --highestPriorityPartIter;

            // Flags might be on the same layer as other objects but they cannot be the main object because they are a part of another object.
            if ( highestPriorityPartIter->icnType != MP2::OBJ_ICN_TYPE_FLAG32 ) {
                std::swap( *highestPriorityPartIter, _mainObjectPart );

                // If this assertion blows up then you are not storing correct values for layer type!
                assert( _mainObjectPart.layerType <= TERRAIN_LAYER );

                _groundObjectPart.erase( highestPriorityPartIter );

                break;
            }
        }
    }

    // Top layer objects don't have any rendering priorities so they should be rendered first in queue first to render.
}
}

namespace Maps
{
    // Copied verbatim from maps_tiles_helper.cpp:1783-1820 (maps_tiles_helper.cpp is not linked).
    std::pair<PlayerColor, int> getColorRaceFromHeroSprite( const uint32_t heroSpriteIndex )
    {
        std::pair<PlayerColor, int> res;

        if ( 7 > heroSpriteIndex ) {
            res.first = PlayerColor::BLUE;
        }
        else if ( 14 > heroSpriteIndex ) {
            res.first = PlayerColor::GREEN;
        }
        else if ( 21 > heroSpriteIndex ) {
            res.first = PlayerColor::RED;
        }
        else if ( 28 > heroSpriteIndex ) {
            res.first = PlayerColor::YELLOW;
        }
        else if ( 35 > heroSpriteIndex ) {
            res.first = PlayerColor::ORANGE;
        }
        else {
            res.first = PlayerColor::PURPLE;
        }

        switch ( heroSpriteIndex % 7 ) {
        case 0:
            res.second = Race::KNGT;
            break;
        case 1:
            res.second = Race::BARB;
            break;
        case 2:
            res.second = Race::SORC;
            break;
        case 3:
            res.second = Race::WRLK;
            break;
        case 4:
            res.second = Race::WZRD;
            break;
        case 5:
            res.second = Race::NECR;
            break;
        case 6:
            res.second = Race::RAND;
            break;
        default:
            assert( 0 );
            break;
        }

        return res;
    }
}

namespace fheroes2
{
    // ui_language.cpp:313-316: Settings::Get().getGameLanguage() -> getLanguageFromAbbreviation.
    SupportedLanguage getCurrentLanguage()
    {
        return getLanguageFromAbbreviation( Settings::Get().getGameLanguage() );
    }
}

// --- New game flow helpers (M3.2) -------------------------------------------------------------
// The real implementations live in race.cpp / players.cpp / game.cpp, which pull in the whole
// kingdom and world modules. The bodies below are copied from those files for the parts used
// by the 'newgame' export: the race names, the race icon indexes, the player default name and
// the color masks, the difficulty/rating arithmetic and Game::GetStep4Player.

namespace
{
    const char * translated( const char * text )
    {
        return Translation::gettext( text );
    }
}

const char * Race::String( const int race )
{
    switch ( race ) {
    case Race::KNGT:
        return translated( "Knight" );
    case Race::BARB:
        return translated( "Barbarian" );
    case Race::SORC:
        return translated( "Sorceress" );
    case Race::WRLK:
        return translated( "Warlock" );
    case Race::WZRD:
        return translated( "Wizard" );
    case Race::NECR:
        return translated( "Necromancer" );
    case Race::MULT:
        return translated( "Multi" );
    case Race::RAND:
        return translated( "race|Random" );
    default:
        return translated( "race|Neutral" );
    }
}

const char * Race::DoubleLinedString( const int race )
{
    switch ( race ) {
    case Race::KNGT:
        return translated( "doubleLined|Knight" );
    case Race::BARB:
        return translated( "doubleLined|Barbarian" );
    case Race::SORC:
        return translated( "doubleLined|Sorceress" );
    case Race::WRLK:
        return translated( "doubleLined|Warlock" );
    case Race::WZRD:
        return translated( "doubleLined|Wizard" );
    case Race::NECR:
        return translated( "doubleLined|Necro-\nmancer" );
    case Race::MULT:
        return translated( "doubleLinedRace|Multi" );
    case Race::RAND:
        return translated( "doubleLinedRace|Random" );
    default:
        return translated( "doubleLinedRace|Neutral" );
    }
}

uint32_t Race::getRaceIcnIndex( const int race, const bool isActivePlayer )
{
    switch ( race ) {
    case Race::KNGT:
        return isActivePlayer ? 51 : 70;
    case Race::BARB:
        return isActivePlayer ? 52 : 71;
    case Race::SORC:
        return isActivePlayer ? 53 : 72;
    case Race::WRLK:
        return isActivePlayer ? 54 : 73;
    case Race::WZRD:
        return isActivePlayer ? 55 : 74;
    case Race::NECR:
        return isActivePlayer ? 56 : 75;
    case Race::MULT:
        return isActivePlayer ? 57 : 76;
    case Race::RAND:
        return 58;
    default:
        return 58;
    }
}

std::string Player::GetName() const
{
    if ( _name.empty() ) {
        return GetDefaultName();
    }

    return _name;
}

PlayerColorsSet Players::GetColors( const int control, const bool strong ) const
{
    PlayerColorsSet res = 0;

    for ( const Player * player : *this ) {
        if ( control == 0xFF || ( strong && player->GetControl() == control ) || ( !strong && ( player->GetControl() & control ) ) ) {
            res |= player->GetColor();
        }
    }

    return res;
}

int Game::getDifficulty()
{
    return Settings::Get().GameDifficulty();
}

uint32_t Game::GetRating()
{
    uint32_t rating = 50;

    switch ( Settings::Get().getCurrentMapInfo().difficulty ) {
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

    switch ( Game::getDifficulty() ) {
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

int32_t Game::GetStep4Player( const int32_t currentId, const int32_t width, const int32_t totalCount )
{
    return currentId * width * maxNumOfPlayers / totalCount + ( width * ( maxNumOfPlayers - totalCount ) / ( 2 * totalCount ) );
}

// color.h:78-100 Color::String (inline in color.h, needs translations.cpp which is not linked).
std::string Color::String( const PlayerColor color )
{
    switch ( color ) {
    case PlayerColor::BLUE:
        return translated( "Blue" );
    case PlayerColor::GREEN:
        return translated( "Green" );
    case PlayerColor::RED:
        return translated( "Red" );
    case PlayerColor::YELLOW:
        return translated( "Yellow" );
    case PlayerColor::ORANGE:
        return translated( "Orange" );
    case PlayerColor::PURPLE:
        return translated( "Purple" );
    case PlayerColor::UNUSED:
        return "Unknown";
    default:
        return "None";
    }
}

// players.cpp:97-104 Player::Player( PlayerColor ): the probe does not link AI (the reference
// picks a random personality there), so the personality is NONE.
Player::Player( const PlayerColor color )
    : _aiPersonality( AI::Personality::NONE )
    , _color( color )
    , _friendsColors( static_cast<PlayerColorsSet>( color ) )
{
}

// players.cpp:111-119 Player::GetControl (the _isAIAutoControlMode flag is never set in the probe).
int Player::GetControl() const
{
    return _control;
}
