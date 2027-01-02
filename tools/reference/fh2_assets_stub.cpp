/***************************************************************************
 *   Reference probe support for fheroes2sharp.
 *
 *   The dialog widgets of fheroes2 (ui_font.cpp, ui_text.cpp, ui_button.cpp, ui_window.cpp)
 *   are compiled verbatim into fh2_reference.exe so that the C# ports can be compared with the
 *   original implementation. Those translation units need a few definitions that live in the
 *   game layer (Assets::getImage, Settings, the event loop) which is too heavy to build here.
 *   This file provides minimal stand-ins for them. The widget code itself is not modified; the
 *   only hooks are the FH2RS_* font sizes added to ui_text.h/ui_text.cpp under
 *   FH2_REFERENCE_PROBE, which expose the button font that generateButtonAlphabet() builds.
 *
 *   The asset source is the archive that fh2_reference read from the command line
 *   (HEROES2.AGG plus heroes2x.agg when present), decoded with the same engine decoders the
 *   other commands use, so sprite pixels come out exactly as in the game.
 ***************************************************************************/

#include <cassert>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <cstdlib>
#if defined( _WIN32 )
#include <direct.h>
#else
#include <unistd.h>
#endif
#include <map>
#include <string>
#include <utility>
#include <vector>

#include "agg_file.h"
#include "game_assets.h"
#include "h2d_file.h"
#include "icn.h"
#include "image.h"
#include "image_palette.h"
#include "image_tool.h"
#include "localevent.h"
#include "pal.h"
#include "maps_fileinfo.h"
#include "players.h"
#include "screen.h"
#include "serialize.h"
#include "settings.h"
#include "system.h"
#include "ui_base.h"
#include "ui_button.h"
#include "ui_font.h"
#include "ui_text.h"
#include "ui_language.h"


// --- Minimal Display/RenderEngine stand-ins -----------------------------------------------
// The dialog widgets write into fheroes2::Display::instance() and call render()/render(roi).
// In the probe the display is a plain 640x480 image and rendering is a no-op: the command
// saves the image buffer itself after the widget code has finished drawing.
// BaseRenderEngine and Cursor have out-of-line virtual members in screen.cpp, so the probe
// provides those, plus the Display members that are not inline in screen.h.

namespace
{
    class ProbeRenderEngine final : public fheroes2::BaseRenderEngine
    {
    };

    class ProbeCursor final : public fheroes2::Cursor
    {
    };
}

namespace fheroes2
{
    void BaseRenderEngine::linkRenderSurface( uint8_t * /*surface*/ ) const
    {
    }

    void Display::render( const Rect & /*roi*/ )
    {
    }

    void Display::updateNextRenderRoi( const Rect & /*roi*/ )
    {
    }

    void Display::resize( int32_t width_, int32_t height_ )
    {
        Image::resize( width_, height_ );
    }

    void Display::setResolution( ResolutionInfo /*info*/ )
    {
    }

    void Display::resetRenderer()
    {
    }

    void Display::setWindowPos( const Point /*point*/ )
    {
    }

    uint8_t * Display::image()
    {
        return Image::image();
    }

    const uint8_t * Display::image() const
    {
        return Image::image();
    }

    void Display::release()
    {
    }

    void Display::changePalette( const RGB * /*palette*/, const bool /*forceDefaultPaletteUpdate*/ ) const
    {
    }

    Display::Display()
        : _engine( new ProbeRenderEngine() )
        , _cursor( new ProbeCursor() )
    {
        _disableTransformLayer();
    }

    Display & Display::instance()
    {
        static Display display;
        return display;
    }

    // screen.cpp:1646-1654 fheroes2::cursor() returns *( Display::instance()._cursor ); the
    // probe's Display owns a ProbeCursor created in its constructor above.
    Cursor & cursor()
    {
        const Display & display = Display::instance();
        return *( display._cursor );
    }
}

namespace fh2probe
{
    bool probeUseOriginalResources();
}

namespace
{
    fheroes2::AGGFile * g_agg = nullptr;
    fheroes2::AGGFile * g_expansion = nullptr;
    bool g_hasExpansion = false;

    // The per-ICN sprite tables of the probe, mirroring the game's _icnVsSprite.
    std::vector<std::vector<fheroes2::Sprite>> g_icnVsSprite;

    std::vector<fheroes2::Sprite> & icnTable( const int id );

    std::vector<uint8_t> readArchiveEntry( const std::string & name )
    {
        if ( name.empty() || name == "UNKNOWN" || name == "CUSTOM" ) {
            return {};
        }
        std::vector<uint8_t> body;
        if ( g_hasExpansion ) {
            body = g_expansion->read( name );
        }
        if ( body.empty() ) {
            body = g_agg->read( name );
        }
        return body;
    }

    // Decodes the complete ICN table from its archive body (readIcnFromAgg,
    // game_assets.cpp:679-733).
    bool decodeIcnBody( const std::vector<uint8_t> & body, std::vector<fheroes2::Sprite> & sprites )
    {
        if ( body.size() < 6 ) {
            return false;
        }
        ROStreamBuf stream( body );
        const uint32_t count = stream.getLE16();
        const uint32_t blockSize = stream.getLE32();
        if ( count == 0 || blockSize == 0 ) {
            return false;
        }
        sprites.resize( count );
        for ( uint32_t i = 0; i < count; ++i ) {
            stream.seek( 6 + i * 13 );
            fheroes2::ICNHeader header;
            stream >> header;
            if ( header.width == 0 || header.height == 0 ) {
                sprites[i] = fheroes2::Sprite( 0, 0, header.offsetX, header.offsetY );
                continue;
            }
            sprites[i] = fheroes2::decodeICNSprite( body.data() + 6 + header.offsetData, body.data() + body.size(), header );
        }
        return true;
    }

    // The ICN ids the dialog widgets and the dialog command use as raw archive files.
    bool isRawArchiveIcn( const int icnId )
    {
        switch ( icnId ) {
        case ICN::FONT:
        case ICN::SMALFONT:
        case ICN::SURDRBKG:
        case ICN::SURDRBKE:
        case ICN::WINLOSE:
        case ICN::WINLOSEE:
        case ICN::STONEBAK:
        case ICN::BUYBUILD:
        case ICN::BUYBUILE:
        case ICN::REDBACK:
        case ICN::ADVBORD:
        case ICN::ADVBORDE:
        case ICN::HEROES:
        case ICN::BTNSHNGL:
        case ICN::SHNGANIM:
        case ICN::SYSTEM:
        case ICN::SYSTEME:
        case ICN::SPANBTN:
        case ICN::SPANBTNE:
        case ICN::X_CMPBTN:
        case ICN::WELLXTRA:
        case ICN::EVIL_DIALOG_PLAIN_CORNERS:
        case ICN::EMPTY_POL_BUTTON:
        case ICN::SCROLL:
        case ICN::SCROLLE:
        case ICN::REQSBKG:
        case ICN::REQUESTS:
        case ICN::ESCROLL:
        case ICN::ARTFX:
        case ICN::ARTIFACT:
        case ICN::BTNNEWGM:
        case ICN::BTNMP:
        case ICN::BTNHOTST:
        case ICN::X_LOADCM:
        case ICN::NGHSBKG:
        case ICN::NGEXTRA:
        case ICN::CAMPBKGE:
        case ICN::X_TRACK1:
            return true;
        default:
            return false;
        }
    }

    // game_assets.cpp:525-531 getButtonFillingColor().
    uint8_t buttonFillingColor( const bool isReleasedState, const bool isGoodInterface = true )
    {
        if ( isGoodInterface ) {
            return isReleasedState ? fheroes2::GetColorId( 216, 184, 152 ) : fheroes2::GetColorId( 184, 136, 96 );
        }
        return isReleasedState ? fheroes2::GetColorId( 180, 180, 180 ) : fheroes2::GetColorId( 144, 144, 144 );
    }

    void loadRaw( const int id, const std::string & name )
    {
        std::vector<uint8_t> body = readArchiveEntry( name );
        if ( !decodeIcnBody( body, g_icnVsSprite[id] ) ) {
            g_icnVsSprite[id].resize( 1 );
        }
    }

    void generateUniformBak( const int id, const bool evil )
    {
        // game_assets.cpp:4659-4671.
        const fheroes2::Sprite & original = Assets::getImage( evil ? ICN::BUYBUILE : ICN::BUYBUILD, 1 );
        std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
        out.resize( 1 );
        if ( original.empty() ) {
            return;
        }
        out[0].resize( 246, 45 );
        out[0].reset();
        fheroes2::Copy( original, 0, 0, out[0], 0, 0, 123, 45 );
        fheroes2::Copy( original, 0, 0, out[0], 123, 0, 123, 45 );
    }

    void generateEmptyButton( const int id, const bool isGood )
    {
        // game_assets.cpp:4881-4925.
        const int originalId = isGood ? ICN::SYSTEM : ICN::SYSTEME;
        std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
        out.clear();
        if ( Assets::getImageCount( originalId ) < 13 ) {
            return;
        }
        out.resize( 2 );
        out[0] = Assets::getImage( originalId, 11 );
        fheroes2::Fill( out[0], 8, 7, 1, 1, buttonFillingColor( true, isGood ) );

        const fheroes2::Sprite & originalPressed = Assets::getImage( originalId, 12 );
        fheroes2::Sprite & pressed = out[1];
        if ( originalPressed.width() > 2 && originalPressed.height() > 2 ) {
            pressed.resize( originalPressed.width(), originalPressed.height() );
            fheroes2::Copy( out[0], 0, 0, pressed, 0, 0, 1, out[0].height() );
            fheroes2::Copy( originalPressed, 0, 0, pressed, 1, 0, originalPressed.width() - 1, originalPressed.height() );

            fheroes2::FillTransform( pressed, 1, 0, pressed.width() - 1, 1, 1 );
            fheroes2::FillTransform( pressed, pressed.width() - 1, 1, 1, pressed.height() - 1, 1 );

            fheroes2::FillTransform( pressed, 1, 1, 2, 1, 1 );
            fheroes2::FillTransform( pressed, 1, 2, 1, 1, 1 );

            fheroes2::FillTransform( pressed, pressed.width() - 3, 1, 2, 1, 1 );
            fheroes2::FillTransform( pressed, pressed.width() - 2, 2, 1, 1, 1 );

            fheroes2::FillTransform( pressed, pressed.width() - 4, pressed.height() - 1, 3, 1, 1 );
            fheroes2::FillTransform( pressed, pressed.width() - 3, pressed.height() - 2, 2, 1, 1 );
            fheroes2::FillTransform( pressed, pressed.width() - 2, pressed.height() - 3, 1, 1, 1 );
        }

        fheroes2::Fill( pressed, 90, 5, 1, 1, buttonFillingColor( false, isGood ) );
    }

    void generateEmptyGuildwellButton( const int id )
    {
        // game_assets.cpp:4972-5005.
        std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
        out.clear();
        if ( Assets::getImageCount( ICN::WELLXTRA ) < 3 ) {
            return;
        }
        out.resize( 2 );
        for ( int32_t i = 0; i < 2; ++i ) {
            const fheroes2::Sprite & original = Assets::getImage( ICN::WELLXTRA, static_cast<uint32_t>( i ) );
            fheroes2::Sprite & image = out[i];
            image.resize( original.width() - 1, original.height() );

            fheroes2::Copy( original, 0, 0, image, 0, 0, original.width() - 4, original.height() );
            fheroes2::Copy( original, original.width() - 3, 0, image, original.width() - 4, 0, 3, original.height() );
            fheroes2::Fill( image, 3 - i, 2 + i, 55, 14, buttonFillingColor( i == 0 ) );
            const uint8_t borderColor = i == 0 ? 38 : 41;
            fheroes2::DrawLine( image, { 3 - i, 3 + i }, { 4 - i, 2 + i }, borderColor );
            fheroes2::SetPixel( image, 5 - 3 * i, 2 + i, borderColor );
            fheroes2::SetPixel( image, 57 - i, 2 + i, borderColor );
            fheroes2::DrawLine( image, { 26, 1 + i }, { 42, 1 + i }, borderColor );
            const uint8_t secondBorderColor = i == 0 ? 42 : 46;
            fheroes2::DrawLine( image, { 26, 0 + i }, { 42, 0 + i }, secondBorderColor );
        }
    }

    void generateMapSizeButton( const int id, const char * text, const int width )
    {
        // game_assets.cpp:774-843 (generateDefaultImages BUTTON_MAPSIZE_*): the original
        // REQUESTS frames 9..18, otherwise the text button on STONEBAK.
        std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
        out.resize( 2 );
        if ( fh2probe::probeUseOriginalResources() ) {
            const int firstFrame = 9 + 2 * static_cast<int>( id - ICN::BUTTON_MAPSIZE_SMALL );
            out[0] = Assets::getImage( ICN::REQUESTS, static_cast<uint32_t>( firstFrame ) );
            out[1] = Assets::getImage( ICN::REQUESTS, static_cast<uint32_t>( firstFrame + 1 ) );
            return;
        }
        fheroes2::makeButtonSprites( out[0], out[1], text, { width, 25 }, false, ICN::STONEBAK );
    }

    void generateTextButton( const int id, const char * text, const int emptyButtonId, const int backgroundId )
    {
        // game_assets.cpp:1143-1181 (BUTTON_SMALL_YES/NO), 1022-1062 (BUTTON_SMALL_OKAY/CANCEL),
        // 1314-1347 (UNIFORM_OKAY/CANCEL), using getTextAdaptedSprite() from ui_button.cpp.
        std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
        out.resize( 2 );
        fheroes2::getTextAdaptedSprite( out[0], out[1], text, emptyButtonId, backgroundId );
    }

    // game_assets.cpp:582-605 setButtonCornersTransparent(): the 2x2 corner areas become
    // transform 1 (skip).
    void setButtonCornersTransparent( fheroes2::Sprite & buttonSprite )
    {
        if ( buttonSprite.singleLayer() ) {
            return;
        }

        fheroes2::FillTransform( buttonSprite, 0, 0, 3, 1, 1 );
        fheroes2::FillTransform( buttonSprite, 0, 1, 2, 1, 1 );
        fheroes2::FillTransform( buttonSprite, 0, 2, 1, 1, 1 );

        fheroes2::FillTransform( buttonSprite, buttonSprite.width() - 3, 0, 3, 1, 1 );
        fheroes2::FillTransform( buttonSprite, buttonSprite.width() - 2, 1, 2, 1, 1 );
        fheroes2::FillTransform( buttonSprite, buttonSprite.width() - 1, 2, 1, 1, 1 );

        fheroes2::FillTransform( buttonSprite, 0, buttonSprite.height() - 3, 1, 1, 1 );
        fheroes2::FillTransform( buttonSprite, 0, buttonSprite.height() - 2, 2, 1, 1 );
        fheroes2::FillTransform( buttonSprite, 0, buttonSprite.height() - 1, 3, 1, 1 );

        fheroes2::FillTransform( buttonSprite, buttonSprite.width() - 1, buttonSprite.height() - 3, 1, 1, 1 );
        fheroes2::FillTransform( buttonSprite, buttonSprite.width() - 2, buttonSprite.height() - 2, 2, 1, 1 );
        fheroes2::FillTransform( buttonSprite, buttonSprite.width() - 3, buttonSprite.height() - 1, 3, 1, 1 );
    }

    // game_assets.cpp:2786-2830 (processICN for BTN* raw button tables): remove the embedded
    // shadow/background of every released/pressed pair and fix the BTNNEWGM disabled state.
    void processButtonPairIcn( const int id )
    {
        std::vector<fheroes2::Sprite> & sprites = g_icnVsSprite[id];
        const int32_t removedShadowOffsetWidth = 5;
        const int32_t removedShadowOffsetHeight = 6;
        for ( size_t i = 0; i < sprites.size() / 2; ++i ) {
            fheroes2::Sprite & released = sprites[i * 2];
            fheroes2::Sprite & pressed = sprites[i * 2 + 1];

            fheroes2::Sprite tempReleased;
            fheroes2::Sprite tempPressed;
            if ( released.width() <= removedShadowOffsetWidth || released.height() <= removedShadowOffsetHeight ) {
                continue;
            }
            tempReleased.resize( released.width() - removedShadowOffsetWidth, released.height() - removedShadowOffsetHeight );
            tempPressed.resize( pressed.width() - removedShadowOffsetWidth, pressed.height() - removedShadowOffsetHeight );
            tempReleased.reset();
            tempPressed.reset();

            fheroes2::Copy( released, removedShadowOffsetWidth, 0, tempReleased, 0, 0, released.width() - removedShadowOffsetWidth,
                            released.height() - removedShadowOffsetHeight );
            fheroes2::Copy( pressed, removedShadowOffsetWidth, 0, tempPressed, 0, 0, pressed.width() - removedShadowOffsetWidth,
                            pressed.height() - removedShadowOffsetHeight );
            released = std::move( tempReleased );
            pressed = std::move( tempPressed );

            setButtonCornersTransparent( released );
        }
        if ( id == ICN::BTNNEWGM && sprites.size() > 3 ) {
            fheroes2::Image common = fheroes2::ExtractCommonPattern( { &sprites[2], &sprites[3] } );
            common = fheroes2::FilterOnePixelNoise( common );
            common = fheroes2::FilterOnePixelNoise( common );
            common = fheroes2::FilterOnePixelNoise( common );
            fheroes2::Blit( common, sprites[2] );
        }
    }

    // game_assets.cpp:3940-3993 (processICN ICN::NGEXTRA).
    void processNgExtra()
    {
        std::vector<fheroes2::Sprite> & images = g_icnVsSprite[ICN::NGEXTRA];
        if ( images.size() != 82 ) {
            return;
        }

        // Fix extra column at the end of AI controlled player.
        for ( size_t i = 27; i < 34; ++i ) {
            if ( images[i].width() == 62 && images[i].height() == 58 ) {
                fheroes2::Copy( images[i], 58, 44, images[i], 59, 44, 1, 11 );
            }
        }
        for ( size_t i = 39; i < 45; ++i ) {
            if ( images[i].width() == 62 && images[i].height() == 58 ) {
                fheroes2::Copy( images[i], 58, 44, images[i], 59, 44, 1, 11 );
            }
        }

        // Fix transparent corners on pressed OKAY and CANCEL buttons.
        fheroes2::copyTransformLayer( images[66], images[67] );
        fheroes2::copyTransformLayer( images[68], images[69] );

        // Add 6 special icons for the Editor.
        images.resize( 82 + 6 );
        for ( size_t i = 0; i < 6; ++i ) {
            if ( images[i + 3].width() != 62 || images[i + 3].height() != 45 ) {
                continue;
            }
            fheroes2::Sprite & humanOrAiImage = images[i + 82];
            humanOrAiImage._disableTransformLayer();
            fheroes2::Copy( images[i + 3], humanOrAiImage );
            const uint8_t playerColor = humanOrAiImage.image()[252];
            fheroes2::Fill( humanOrAiImage, 15, 8, 32, 30, playerColor );
            fheroes2::Image temp( 33, 35 );
            fheroes2::Copy( images[i + 9], 15, 5, temp, 0, 0, 33, 35 );
            fheroes2::ReplaceColorIdByTransformId( temp, playerColor, 1U );
            fheroes2::Copy( images[i + 3], 15, 8, humanOrAiImage, 27, 8, 31, 30 );
            fheroes2::Blit( temp, humanOrAiImage, 4, 5 );
        }
    }

    void processFont( const int id )
    {
        // game_assets.cpp:2471-2567: the 32-glyph prefix makes the index equal to the char code,
        // and the colour faces copy the processed table.
        if ( id == ICN::SMALFONT ) {
            fheroes2::modifyBaseSmallFont( g_icnVsSprite[ICN::SMALFONT] );
        }
        else {
            for ( fheroes2::Sprite & letter : g_icnVsSprite[ICN::FONT] ) {
                fheroes2::ReplaceColorIdByTransformId( letter, 50, 2 );
            }
            fheroes2::modifyBaseNormalFont( g_icnVsSprite[ICN::FONT] );
        }
        const fheroes2::Sprite firstSprite( g_icnVsSprite[id][0] );
        g_icnVsSprite[id].insert( g_icnVsSprite[id].begin(), 32, firstSprite );
    }

    void copyIcnWithPalette( const int id, const int originalId, const PAL::PaletteType paletteType )
    {
        // game_assets.cpp:736-747.
        g_icnVsSprite[id] = icnTable( originalId );
        const std::vector<uint8_t> & palette = PAL::GetPalette( paletteType );
        for ( fheroes2::Sprite & sprite : g_icnVsSprite[id] ) {
            fheroes2::ApplyPalette( sprite, palette );
        }
    }

    // fheroes2::h2d::readImage (h2d.cpp:310-313 -> readImageFromH2D of h2d_file.cpp): reads an
    // image from files/data/resurrection.h2d next to the reference executable (getH2DFilePath).
    const char * argv0 = nullptr;

    bool readH2DImage( const std::string & name, fheroes2::Sprite & image )
    {
        static fheroes2::H2DReader reader;
        static bool tried = false;
        if ( !tried ) {
            tried = true;
            const char * homeEnviron = std::getenv( "FHEROES2_H2D" );
            std::string path;
            if ( homeEnviron != nullptr && *homeEnviron != '\0' ) {
                path = homeEnviron;
            }
            else {
                // Directory of the executable (argv[0] as seen by SDL_main): <exe>/files/data/resurrection.h2d or <exe>/../files/data.
                // The probe executable lives in tools-output/reference; the reference data next to
                // it is ../.. (the repository root with ref/fh2/files/data/resurrection.h2d) or the
                // current directory (ref/fh2 when the tool is run from there).
                const std::string exeDir = System::GetParentDirectory( std::string( argv0 ) );
                const std::string rootDir = System::GetParentDirectory( System::GetParentDirectory( exeDir ) );
                char cwdBuffer[4096] = { 0 };
                const std::string cwd = ( _getcwd( cwdBuffer, sizeof( cwdBuffer ) ) != nullptr ) ? std::string( cwdBuffer ) : std::string();
                for ( const std::string & candidate : {
                          System::concatPath( System::concatPath( rootDir, "ref/fh2/files" ), "data/resurrection.h2d" ),
                          System::concatPath( System::concatPath( System::GetParentDirectory( exeDir ), "files" ), "data/resurrection.h2d" ),
                          System::concatPath( System::concatPath( cwd, "files" ), "data/resurrection.h2d" ),
                      } ) {
                    if ( System::IsFile( candidate ) ) {
                        path = candidate;
                        break;
                    }
                }
            }
            if ( path.empty() || !reader.open( path ) ) {
                std::fprintf( stderr, "warning: files/data/resurrection.h2d was not found; the option icons use the empty background only.\n" );
                return false;
            }
        }

        return fheroes2::readImageFromH2D( reader, name, image );
    }

    // game_assets.cpp:617-630.
    void setTransformLayerTransparent( fheroes2::Image & image )
    {
        if ( image.singleLayer() ) {
            return;
        }
        uint8_t * transform = image.transform();
        const uint8_t * transformEnd = transform + static_cast<ptrdiff_t>( image.width() ) * image.height();
        for ( ; transform != transformEnd; ++transform ) {
            if ( *transform > 1 ) {
                *transform = 1U;
            }
        }
    }

    void loadIcn( const int id )
    {
        if ( g_icnVsSprite.size() <= static_cast<size_t>( id ) ) {
            g_icnVsSprite.resize( static_cast<size_t>( id ) + 32 );
        }
        if ( !g_icnVsSprite[id].empty() ) {
            return;
        }

        switch ( id ) {
        case ICN::FONT:
        case ICN::SMALFONT:
            loadRaw( id, id == ICN::FONT ? "FONT.ICN" : "SMALFONT.ICN" );
            processFont( id );
            return;
        case ICN::YELLOW_FONT:
            copyIcnWithPalette( id, ICN::FONT, PAL::PaletteType::YELLOW_FONT );
            return;
        case ICN::YELLOW_SMALLFONT:
            copyIcnWithPalette( id, ICN::SMALFONT, PAL::PaletteType::YELLOW_FONT );
            return;
        case ICN::GRAY_FONT:
            copyIcnWithPalette( id, ICN::FONT, PAL::PaletteType::GRAY_FONT );
            return;
        case ICN::GRAY_SMALL_FONT:
            copyIcnWithPalette( id, ICN::SMALFONT, PAL::PaletteType::GRAY_FONT );
            return;
        case ICN::MONS32:
            loadRaw( id, "MONS32.ICN" );
            return;
        case ICN::ESPANBKG:
            loadRaw( id, "ESPANBKG.ICN" );
            return;
        case ICN::EMPTY_OPTION_ICON_BACKGROUND: {
            // game_assets.cpp:5202-5212.
            g_icnVsSprite[id].resize( 1 );
            fheroes2::Sprite & background = g_icnVsSprite[id][0];
            background._disableTransformLayer();
            background.resize( 65, 65 );
            fheroes2::Copy( Assets::getImage( ICN::ESPANBKG, 0 ), 69, 47, background, 0, 0, 65, 65 );
            return;
        }
        case ICN::GAME_OPTION_ICON: {
            // game_assets.cpp:5216-5266. The H2D images are read from files/data/resurrection.h2d
            // next to the reference executable (ref/fh2), the same file the game loads through
            // h2d.cpp (H2DInitializer).
            g_icnVsSprite[id].resize( 4 );
            const fheroes2::Sprite & background = Assets::getImage( ICN::EMPTY_OPTION_ICON_BACKGROUND, 0 );
            fheroes2::Sprite icon;
            if ( readH2DImage( "hotkeys_option_icon.image", icon ) ) {
                g_icnVsSprite[id][0] = background;
                fheroes2::Blit( icon, 0, 0, g_icnVsSprite[id][0], icon.x(), icon.y(), icon.width(), icon.height() );
            }
            g_icnVsSprite[id][0]._disableTransformLayer();

            if ( readH2DImage( "graphics_option_icon.image", icon ) ) {
                g_icnVsSprite[id][1] = background;
                fheroes2::Blit( icon, 0, 0, g_icnVsSprite[id][1], icon.x(), icon.y(), icon.width(), icon.height() );
            }
            g_icnVsSprite[id][1]._disableTransformLayer();

            fheroes2::Sprite monocle;
            readH2DImage( "monocle.image", monocle );

            fheroes2::Sprite & linearScaling = g_icnVsSprite[id][2];
            linearScaling._disableTransformLayer();
            fheroes2::Copy( background, linearScaling );

            fheroes2::Sprite creature = Assets::getImage( ICN::MONS32, 38 );
            setTransformLayerTransparent( creature );
            fheroes2::Sprite linearCreature( creature.width() * 2, creature.height() * 2 );
            fheroes2::SubpixelResize( creature, linearCreature );
            linearCreature.setPosition( creature.x() * 2, creature.y() * 2 );
            fheroes2::Blit( linearCreature, 0, 0, linearScaling, 14, 10, linearCreature.width(), 48 );
            fheroes2::Blit( monocle, 0, 0, linearScaling, 1, 8, monocle.width(), monocle.height() );

            fheroes2::Sprite & nearestScaling = g_icnVsSprite[id][3];
            nearestScaling._disableTransformLayer();
            fheroes2::Copy( background, nearestScaling );
            fheroes2::Sprite nearestCreature( linearCreature.width(), linearCreature.height() );
            nearestCreature.setPosition( linearCreature.x(), linearCreature.y() );
            fheroes2::Resize( creature, nearestCreature );
            fheroes2::Blit( nearestCreature, 0, 0, nearestScaling, 14, 10, linearCreature.width(), 48 );
            fheroes2::Blit( monocle, 0, 0, nearestScaling, 1, 8, monocle.width(), monocle.height() );
            return;
        }
        case ICN::STONEBAK_EVIL: {
            g_icnVsSprite[id] = icnTable( ICN::STONEBAK );
            const std::vector<uint8_t> & palette = PAL::GetPalette( PAL::PaletteType::GOOD_TO_EVIL_INTERFACE );
            for ( fheroes2::Sprite & sprite : g_icnVsSprite[id] ) {
                fheroes2::ApplyPalette( sprite, palette );
            }
            return;
        }
        case ICN::UNIFORMBAK_GOOD:
            generateUniformBak( id, false );
            return;
        case ICN::UNIFORMBAK_EVIL:
            generateUniformBak( id, true );
            return;
        case ICN::EMPTY_GOOD_BUTTON:
            generateEmptyButton( id, true );
            return;
        case ICN::EMPTY_EVIL_BUTTON:
            generateEmptyButton( id, false );
            return;
        case ICN::EMPTY_GUILDWELL_BUTTON:
            generateEmptyGuildwellButton( id );
            return;
        case ICN::BUTTON_SMALL_YES_GOOD:
            generateTextButton( id, "YES", ICN::EMPTY_GOOD_BUTTON, ICN::UNIFORMBAK_GOOD );
            return;
        case ICN::BUTTON_SMALL_YES_EVIL:
            generateTextButton( id, "YES", ICN::EMPTY_EVIL_BUTTON, ICN::UNIFORMBAK_EVIL );
            return;
        case ICN::BUTTON_SMALL_NO_GOOD:
            generateTextButton( id, "NO", ICN::EMPTY_GOOD_BUTTON, ICN::UNIFORMBAK_GOOD );
            return;
        case ICN::BUTTON_SMALL_NO_EVIL:
            generateTextButton( id, "NO", ICN::EMPTY_EVIL_BUTTON, ICN::UNIFORMBAK_EVIL );
            return;
        case ICN::BUTTON_SMALL_OKAY_GOOD:
            generateTextButton( id, "OKAY", ICN::EMPTY_GOOD_BUTTON, ICN::STONEBAK );
            return;
        case ICN::BUTTON_SMALL_OKAY_EVIL:
            generateTextButton( id, "OKAY", ICN::EMPTY_EVIL_BUTTON, ICN::STONEBAK_EVIL );
            return;
        case ICN::BUTTON_SMALL_CANCEL_GOOD:
            generateTextButton( id, "CANCEL", ICN::EMPTY_GOOD_BUTTON, ICN::STONEBAK );
            return;
        case ICN::BUTTON_SMALL_CANCEL_EVIL:
            generateTextButton( id, "CANCEL", ICN::EMPTY_EVIL_BUTTON, ICN::STONEBAK_EVIL );
            return;
        case ICN::UNIFORM_GOOD_OKAY_BUTTON:
            generateTextButton( id, "OKAY", ICN::EMPTY_GOOD_BUTTON, ICN::UNIFORMBAK_GOOD );
            return;
        case ICN::UNIFORM_EVIL_OKAY_BUTTON:
            generateTextButton( id, "OKAY", ICN::EMPTY_EVIL_BUTTON, ICN::UNIFORMBAK_EVIL );
            return;
        case ICN::UNIFORM_GOOD_CANCEL_BUTTON:
            generateTextButton( id, "CANCEL", ICN::EMPTY_GOOD_BUTTON, ICN::UNIFORMBAK_GOOD );
            return;
        case ICN::UNIFORM_EVIL_CANCEL_BUTTON:
            generateTextButton( id, "CANCEL", ICN::EMPTY_EVIL_BUTTON, ICN::UNIFORMBAK_EVIL );
            return;
        case ICN::BUTTONS_NEW_GAME_MENU_GOOD: {
            // game_assets.cpp:1658-1725. The probe uses the English original resources
            // (fh2probe::probeUseOriginalResources()), so the original buttons are used.
            const bool hasPol = !readArchiveEntry( "X_TRACK1.ICN" ).empty();
            std::vector<fheroes2::Sprite> & sprites = g_icnVsSprite[id];
            sprites.resize( hasPol ? 28 : 24 );

            // game_assets.cpp:1671: useOriginalResources() && resource language not German/Czech.
            // The probe's original-resource answer is fh2probe::probeUseOriginalResources() and the
            // resource language is English (fh2_assets_stub.cpp getResourceLanguage).
            const fheroes2::SupportedLanguage resourceLanguage = fheroes2::getResourceLanguage();
            if ( fh2probe::probeUseOriginalResources() && resourceLanguage != fheroes2::SupportedLanguage::German
                 && resourceLanguage != fheroes2::SupportedLanguage::Czech ) {
                for ( size_t i = 0; i < 3; ++i ) {
                    sprites[i * 2] = Assets::getImage( ICN::BTNNEWGM, static_cast<uint32_t>( i * 2 ) );
                    sprites[i * 2 + 1] = Assets::getImage( ICN::BTNNEWGM, static_cast<uint32_t>( i * 2 + 1 ) );
                }
                const fheroes2::FontType buttonFontType = fheroes2::FontType::buttonReleasedWhite();
                const fheroes2::Size buttonSize{ sprites[0].width() - 10, sprites[0].height() };
                fheroes2::makeButtonSprites( sprites[6], sprites[7], fheroes2::getSupportedText( "BATTLE\nONLY", buttonFontType ), buttonSize, false, ICN::STONEBAK );
                fheroes2::makeButtonSprites( sprites[8], sprites[9], fheroes2::getSupportedText( "SETTINGS", buttonFontType ), buttonSize, false, ICN::STONEBAK );
                sprites[10] = Assets::getImage( ICN::BTNNEWGM, 6 );
                sprites[11] = Assets::getImage( ICN::BTNNEWGM, 7 );
                sprites[12] = Assets::getImage( ICN::BTNMP, 0 );
                sprites[13] = Assets::getImage( ICN::BTNMP, 1 );
                for ( size_t i = 0; i < 5; ++i ) {
                    sprites[( i + 7 ) * 2] = Assets::getImage( ICN::BTNHOTST, static_cast<uint32_t>( i * 2 ) );
                    sprites[( i + 7 ) * 2 + 1] = Assets::getImage( ICN::BTNHOTST, static_cast<uint32_t>( i * 2 + 1 ) );
                }
                if ( hasPol ) {
                    sprites[24] = Assets::getImage( ICN::X_LOADCM, 0 );
                    sprites[25] = Assets::getImage( ICN::X_LOADCM, 1 );
                    sprites[26] = Assets::getImage( ICN::X_LOADCM, 2 );
                    sprites[27] = Assets::getImage( ICN::X_LOADCM, 3 );
                }
                return;
            }

            const fheroes2::FontType buttonFontType = fheroes2::FontType::buttonReleasedWhite();
            std::vector<const char *> texts = { fheroes2::getSupportedText( "STANDARD\nGAME", buttonFontType ),
                                                fheroes2::getSupportedText( "CAMPAIGN\nGAME", buttonFontType ),
                                                fheroes2::getSupportedText( "MULTI-\nPLAYER\nGAME", buttonFontType ),
                                                fheroes2::getSupportedText( "BATTLE\nONLY", buttonFontType ),
                                                fheroes2::getSupportedText( "SETTINGS", buttonFontType ),
                                                fheroes2::getSupportedText( "CANCEL", buttonFontType ),
                                                fheroes2::getSupportedText( "HOT SEAT", buttonFontType ),
                                                fheroes2::getSupportedText( "2 PLAYERS", buttonFontType ),
                                                fheroes2::getSupportedText( "3 PLAYERS", buttonFontType ),
                                                fheroes2::getSupportedText( "4 PLAYERS", buttonFontType ),
                                                fheroes2::getSupportedText( "5 PLAYERS", buttonFontType ),
                                                fheroes2::getSupportedText( "6 PLAYERS", buttonFontType ) };
            if ( hasPol ) {
                texts.emplace_back( fheroes2::getSupportedText( "ORIGINAL\nCAMPAIGN", buttonFontType ) );
                texts.emplace_back( fheroes2::getSupportedText( "EXPANSION\nCAMPAIGN", buttonFontType ) );
            }
            fheroes2::makeSymmetricBackgroundSprites( sprites, texts, false, 117 );
            return;
        }
        case ICN::BUTTONS_NEW_GAME_MENU_EVIL: {
            // game_assets.cpp:1488-1556: GOOD_TO_EVIL_BUTTON palette swap of the good pairs.
            std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
            const uint32_t count = Assets::getImageCount( ICN::BUTTONS_NEW_GAME_MENU_GOOD );
            out.resize( count );
            const std::vector<uint8_t> & palette = PAL::GetPalette( PAL::PaletteType::GOOD_TO_EVIL_BUTTON );
            for ( uint32_t i = 0; i < count; ++i ) {
                out[i] = Assets::getImage( ICN::BUTTONS_NEW_GAME_MENU_GOOD, i );
                fheroes2::ApplyPalette( out[i], palette );
            }
            return;
        }
        case ICN::BUTTON_MAP_SELECT_GOOD: {
            std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
            out.resize( 2 );
            out[0] = Assets::getImage( ICN::NGEXTRA, 64 );
            out[1] = Assets::getImage( ICN::NGEXTRA, 65 );
            return;
        }
        case ICN::BUTTON_MAP_SELECT_EVIL: {
            std::vector<fheroes2::Sprite> & out = g_icnVsSprite[id];
            out.resize( 2 );
            const std::vector<uint8_t> & palette = PAL::GetPalette( PAL::PaletteType::GOOD_TO_EVIL_BUTTON );
            for ( int i = 0; i < 2; ++i ) {
                out[i] = Assets::getImage( ICN::BUTTON_MAP_SELECT_GOOD, static_cast<uint32_t>( i ) );
                fheroes2::ApplyPalette( out[i], palette );
            }
            return;
        }
        case ICN::DIFFICULTY_ICON_EASY:
        case ICN::DIFFICULTY_ICON_NORMAL:
        case ICN::DIFFICULTY_ICON_HARD:
        case ICN::DIFFICULTY_ICON_EXPERT:
        case ICN::DIFFICULTY_ICON_IMPOSSIBLE: {
            // game_assets.cpp:3993-4041.
            const fheroes2::Sprite & originalBackground = Assets::getImage( ICN::NGHSBKG, 0 );
            if ( originalBackground.empty() ) {
                return;
            }
            g_icnVsSprite[id].resize( 2 );
            int32_t iconOffsetX = 24;
            switch ( id ) {
            case ICN::DIFFICULTY_ICON_NORMAL:
                iconOffsetX = 101;
                break;
            case ICN::DIFFICULTY_ICON_HARD:
                iconOffsetX = 177;
                break;
            case ICN::DIFFICULTY_ICON_EXPERT:
                iconOffsetX = 254;
                break;
            case ICN::DIFFICULTY_ICON_IMPOSSIBLE:
                iconOffsetX = 331;
                break;
            default:
                break;
            }
            g_icnVsSprite[id][0] = fheroes2::Crop( originalBackground, iconOffsetX, 94, 65, 65 );
            g_icnVsSprite[id][0].setPosition( 0, 0 );
            g_icnVsSprite[id][1] = g_icnVsSprite[id][0];
            const std::vector<uint8_t> & palette = PAL::GetPalette( PAL::PaletteType::GOOD_TO_EVIL_INTERFACE );
            fheroes2::ApplyPalette( g_icnVsSprite[id][0], g_icnVsSprite[id][1], palette );
            return;
        }
        case ICN::METALLIC_BORDERED_TEXTBOX_GOOD: {
            const fheroes2::Sprite & originalBackground = Assets::getImage( ICN::NGHSBKG, 0 );
            if ( originalBackground.empty() ) {
                return;
            }
            g_icnVsSprite[id].resize( 1 );
            g_icnVsSprite[id][0] = fheroes2::Crop( originalBackground, 24, 40, 371, 30 );
            g_icnVsSprite[id][0].setPosition( 0, 0 );
            fheroes2::Image redPart = fheroes2::Flip( fheroes2::Crop( originalBackground, 80, 45, 81, 19 ), true, false );
            fheroes2::Copy( redPart, 0, 0, g_icnVsSprite[id][0], 284, 5, 81, 19 );
            return;
        }
        case ICN::METALLIC_BORDERED_TEXTBOX_EVIL: {
            const fheroes2::Sprite & originalEvilBackground = Assets::getImage( ICN::CAMPBKGE, 0 );
            if ( originalEvilBackground.empty() ) {
                return;
            }
            g_icnVsSprite[id].resize( 1 );
            fheroes2::Sprite & box = g_icnVsSprite[id][0];
            box.resize( 371, 30 );
            box.reset();
            fheroes2::Copy( originalEvilBackground, 26, 27, box, 0, 0, 371, 20 );
            fheroes2::Copy( originalEvilBackground, 26, 27 + 20 + 14, box, 0, 20, 371, 10 );
            fheroes2::Copy( Assets::getImage( ICN::METALLIC_BORDERED_TEXTBOX_GOOD, 0 ), 6, 5, box, 6, 5, 359, 19 );
            return;
        }
        case ICN::BUTTON_MAPSIZE_SMALL:
            generateMapSizeButton( id, "S", 46 );
            return;
        case ICN::BUTTON_MAPSIZE_MEDIUM:
            generateMapSizeButton( id, "M", 46 );
            return;
        case ICN::BUTTON_MAPSIZE_LARGE:
            generateMapSizeButton( id, "L", 46 );
            return;
        case ICN::BUTTON_MAPSIZE_XLARGE:
            generateMapSizeButton( id, "X-L", 46 );
            return;
        case ICN::BUTTON_MAPSIZE_ALL:
            generateMapSizeButton( id, "ALL", 58 );
            return;
        case ICN::MAP_TYPE_ICON: {
            // game_assets.cpp:3799-3824 (processICN ICN::MAP_TYPE_ICON).
            g_icnVsSprite[id].resize( 3 );
            for ( fheroes2::Sprite & icon : g_icnVsSprite[id] ) {
                icon._disableTransformLayer();
                icon.resize( 17, 17 );
                icon.reset();
            }
            const int sourceFrames[3] = { 6, 90, 101 };
            for ( int i = 0; i < 3; ++i ) {
                const fheroes2::Sprite & source = Assets::getImage( ICN::ARTFX, static_cast<uint32_t>( sourceFrames[i] ) );
                if ( !source.empty() ) {
                    fheroes2::Resize( source, 0, 0, source.width(), source.height(), g_icnVsSprite[id][i], 1, 1, 15, 15 );
                }
            }
            return;
        }
        case ICN::ESCROLL:
            // game_assets.cpp:3789-3798 (processICN ICN::ESCROLL).
            loadRaw( id, "ESCROLL.ICN" );
            if ( g_icnVsSprite[id].size() > 4 ) {
                fheroes2::Sprite & up = g_icnVsSprite[id][4];
                if ( up.width() == 16 && up.height() == 16 ) {
                    up._disableTransformLayer();
                    fheroes2::Copy( up, 0, 0, up, 15, 0, 1, 16 );
                }
            }
            return;
        case ICN::ARTFX: {
            // game_assets.cpp:4327-4346 (processICN ICN::ARTFX).
            loadRaw( id, "ARTFX.ICN" );
            std::vector<fheroes2::Sprite> & sprites = g_icnVsSprite[id];
            if ( sprites.size() > 82 ) {
                const fheroes2::Sprite & originalImage = Assets::getImage( ICN::ARTIFACT, 83 );
                fheroes2::SubpixelResize( originalImage, sprites[82] );
            }
            if ( sprites.size() > 63 ) {
                fheroes2::Copy( sprites[63], 12, 17, sprites[63], 16, 12, 1, 1 );
            }
            if ( sprites.size() == 103 ) {
                sprites.resize( sprites.size() + 1 );
                readH2DImage( "steaming-scroll-artifact-small.image", sprites[103] );
            }
            return;
        }
        case ICN::ARTIFACT: {
            // game_assets.cpp:4347-4375 (processICN ICN::ARTIFACT).
            loadRaw( id, "ARTIFACT.ICN" );
            std::vector<fheroes2::Sprite> & sprites = g_icnVsSprite[id];
            if ( sprites.size() > 99 ) {
                fheroes2::Copy( sprites[64], 35, 24, sprites[64], 56, 12, 1, 1 );
                for ( const int index : { 88, 99 } ) {
                    fheroes2::Sprite & originalImage = sprites[index];
                    fheroes2::Sprite temp;
                    temp._disableTransformLayer();
                    temp.resize( originalImage.width(), originalImage.height() );
                    temp.setPosition( originalImage.x(), originalImage.y() );
                    temp.fill( 0 );
                    fheroes2::Copy( originalImage, 0, 0, temp, 0, 0, originalImage.width(), originalImage.height() );
                    originalImage = std::move( temp );
                }
            }
            return;
        }
        default:
            break;
        }

        if ( isRawArchiveIcn( id ) ) {
            loadRaw( id, ICN::getIcnFileName( id ) );
            // game_assets.cpp:2786-2830: the raw BTN* button tables get the embedded shadow removed.
            if ( id == ICN::BTNNEWGM || id == ICN::BTNMP || id == ICN::BTNHOTST || id == ICN::X_LOADCM ) {
                processButtonPairIcn( id );
            }
            if ( id == ICN::NGEXTRA ) {
                processNgExtra();
            }
            // game_assets.cpp:3451-3462: processICN( HEROES ) drops the transform layer and fixes
            // the single wrong pixel of the 640x480 main menu background.
            if ( id == ICN::HEROES && !g_icnVsSprite[id].empty() ) {
                fheroes2::Sprite & original = g_icnVsSprite[id][0];
                original._disableTransformLayer();
                if ( original.width() == 640 && original.height() == 480 ) {
                    original.image()[195460] = 31;
                }
            }
            return;
        }

        // SPRITES SETTINGS PANEL files are decoded straight from the archive by name; the raw
        // archive ICN list does not include them because they were only needed by the options
        // command so far.
        if ( id == ICN::SPANEL || id == ICN::CSPANEL || id == ICN::ESPANEL ) {
            loadRaw( id, ICN::getIcnFileName( id ) );
            return;
        }

        // Unsupported table: keep the vector non-empty so the id is not retried.
        g_icnVsSprite[id].resize( 1 );
    }

    std::vector<fheroes2::Sprite> & icnTable( const int id );

    // The four button font tables (ICN::BUTTON_GOOD_FONT_RELEASED .. ICN::BUTTON_EVIL_FONT_PRESSED).
    // In the game they are built by Assets::updateLanguageDependentResources() ->
    // fheroes2::generateButtonAlphabet() (game_assets.cpp:5969-6013); the probe builds them on
    // first use, like the C# IcnAssets does (ButtonFonts.Get / IcnAssets.GetImage).
    bool isGeneratedButtonFontIcn( const int id )
    {
        return id == ICN::BUTTON_GOOD_FONT_RELEASED || id == ICN::BUTTON_GOOD_FONT_PRESSED || id == ICN::BUTTON_EVIL_FONT_RELEASED
               || id == ICN::BUTTON_EVIL_FONT_PRESSED;
    }

    void loadButtonFontTables()
    {
        if ( g_icnVsSprite.size() <= static_cast<size_t>( ICN::EMPTY_EVIL_BUTTON ) + 64 ) {
            g_icnVsSprite.resize( static_cast<size_t>( ICN::EMPTY_EVIL_BUTTON ) + 64 );
        }
        if ( !g_icnVsSprite[ICN::BUTTON_GOOD_FONT_RELEASED].empty() ) {
            return;
        }
        fheroes2::generateButtonAlphabet( fheroes2::SupportedLanguage::English, g_icnVsSprite );
    }
}

namespace fh2probe
{
    // The reference asset stub answers useOriginalResources() with English resources.
    bool probeUseOriginalResources()
    {
        return true;
    }

    // Hands the archives opened by fh2_reference.cpp to the asset stubs above.
    void setProbeExecutablePath( const char * path )
    {
        argv0 = path;
    }

    void setAssetArchives( fheroes2::AGGFile & base, fheroes2::AGGFile & expansion, const bool hasExpansion )
    {
        g_agg = &base;
        g_expansion = &expansion;
        g_hasExpansion = hasExpansion;
        g_icnVsSprite.clear();
        g_icnVsSprite.resize( static_cast<size_t>( ICN::EMPTY_EVIL_BUTTON ) + 64 );
    }

    // Builds the button fonts exactly the way the game does when a language is loaded:
    // Assets::updateLanguageDependentResources() -> fheroes2::generateButtonAlphabet()
    // (game_assets.cpp:5969-6013, ui_font.cpp:6808-6850).
    void generateButtonFonts()
    {
        g_icnVsSprite.resize( static_cast<size_t>( ICN::EMPTY_EVIL_BUTTON ) + 64 );
        fheroes2::generateButtonAlphabet( fheroes2::SupportedLanguage::English, g_icnVsSprite );
    }
}

namespace
{

    std::vector<fheroes2::Sprite> & icnTable( const int id )
    {
        if ( isGeneratedButtonFontIcn( id ) ) {
            loadButtonFontTables();
            return g_icnVsSprite[id];
        }
        loadIcn( id );
        return g_icnVsSprite[id];
    }
}

namespace Assets
{
    const fheroes2::Sprite & getImage( const int icnId, const uint32_t index )
    {
        static const fheroes2::Sprite errorImage{};
        if ( icnId < 0 ) {
            return errorImage;
        }
        const std::vector<fheroes2::Sprite> & sprites = icnTable( icnId );
        return ( index < sprites.size() ) ? sprites[index] : errorImage;
    }

    uint32_t getImageCount( const int icnId )
    {
        if ( icnId < 0 ) {
            return 0;
        }
        return static_cast<uint32_t>( icnTable( icnId ).size() );
    }

    void updateLanguageDependentResources( const fheroes2::SupportedLanguage /*language*/, const bool /*loadOriginalAlphabet*/ )
    {
    }

    void resetAllScaledImages()
    {
    }

    void resetScaledBackgroundImages()
    {
    }

    const fheroes2::Image & getTileImage( const int /*tilId*/, const uint32_t /*index*/, const uint32_t /*shapeId*/ )
    {
        static const fheroes2::Image empty;
        return empty;
    }
}

// --- Language layer (ui_language.cpp is not linked) ---------------------------------------

namespace fheroes2
{
    LanguageSwitcher::LanguageSwitcher( const SupportedLanguage /*language*/ )
    {
    }

    LanguageSwitcher::~LanguageSwitcher() = default;

    SupportedLanguage getResourceLanguage()
    {
        return SupportedLanguage::English;
    }

    // CodePage enum of ui_language.h: ASCII, CP1250, CP1251, CP1252, CP1253, CP1254, CP1258,
    // ISO8859_16, ISO8859_3. The probe only uses the English alphabet (ASCII).
    CodePage getCodePage( const SupportedLanguage language )
    {
        return ( language == SupportedLanguage::English ) ? CodePage::ASCII : CodePage::CP1252;
    }
}

// --- Button base class ---------------------------------------------------------------------

namespace fheroes2
{
    void ActionObject::senderUpdate( const ActionObject * /*sender*/ )
    {
    }
}

// --- Translation hook ----------------------------------------------------------------------
// fheroes2 has its own gettext implementation (src/engine/translations.cpp) which is not built
// here. The probe has no messages to translate, so the untranslated string is returned as
// Translation::gettext does: the "context|" prefix is stripped (stripContext, translations.cpp:334-339).

namespace Translation
{
    const char * gettext( const char * str )
    {
        if ( str == nullptr ) {
            return str;
        }
        const char * sep = std::strchr( str, '|' );
        return sep != nullptr ? sep + 1 : str;
    }
}

// --- Palette tables --------------------------------------------------------------------------
// PAL::GetPalette (src/engine/pal.cpp) defines the lookup tables of the palette types. The
// widget code uses DARKENING (disabled buttons), GOOD_TO_EVIL_INTERFACE (STONEBAK_EVIL) and
// GOOD_TO_EVIL_BUTTON; YELLOW_FONT/GRAY_FONT recolour the text faces. The tables are the
// literals of pal.cpp copied verbatim: the definitions below include the source's own tables
// through pal.cpp being linked is not possible (it has more dependencies), so the four tables
// are provided here as data extracted by tools/scripts/GeneratePaletteTable.ps1 into
// tools/reference/fh2_palette_tables.h.

#include "fh2_palette_tables.h"

namespace PAL
{
    const std::vector<uint8_t> & GetPalette( const PaletteType type )
    {
        static const std::vector<uint8_t> empty;
        switch ( type ) {
        case PaletteType::DARKENING:
            return fh2probe::darkeningTable();
        case PaletteType::GOOD_TO_EVIL_INTERFACE:
            return fh2probe::goodToEvilInterfaceTable();
        case PaletteType::GOOD_TO_EVIL_BUTTON:
            return fh2probe::goodToEvilButtonTable();
        case PaletteType::YELLOW_FONT:
            return fh2probe::yellowFontTable();
        case PaletteType::GRAY_FONT:
            return fh2probe::grayFontTable();
        default:
            break;
        }
        return empty;
    }
}

// --- ICN names ------------------------------------------------------------------------------
// icn.cpp's ICN::getIcnFileName() maps an id to an archive entry using the icnMap table which
// also references nearly every game header; the probe only needs the entries the dialogs use.

namespace ICN
{
    const char * getIcnFileName( const int icnId )
    {
        switch ( icnId ) {
        case ICN::FONT:
            return "FONT.ICN";
        case ICN::SMALFONT:
            return "SMALFONT.ICN";
        case ICN::SURDRBKG:
            return "SURDRBKG.ICN";
        case ICN::SURDRBKE:
            return "SURDRBKE.ICN";
        case ICN::WINLOSE:
            return "WINLOSE.ICN";
        case ICN::WINLOSEE:
            return "WINLOSEE.ICN";
        case ICN::STONEBAK:
            return "STONEBAK.ICN";
        case ICN::BUYBUILD:
            return "BUYBUILD.ICN";
        case ICN::BUYBUILE:
            return "BUYBUILE.ICN";
        case ICN::REDBACK:
            return "REDBACK.ICN";
        case ICN::ADVBORD:
            return "ADVBORD.ICN";
        case ICN::ADVBORDE:
            return "ADVBORDE.ICN";
        case ICN::HEROES:
            return "HEROES.ICN";
        case ICN::BTNSHNGL:
            return "BTNSHNGL.ICN";
        case ICN::SHNGANIM:
            return "SHNGANIM.ICN";
        case ICN::EMPTY_GOOD_BUTTON:
            return "EMPTY_GOOD_BUTTON.ICN";
        case ICN::BUTTON_SMALL_YES_GOOD:
            return "BUTTON_SMALL_YES_GOOD.ICN";
        case ICN::BUTTON_SMALL_YES_EVIL:
            return "BUTTON_SMALL_YES_EVIL.ICN";
        case ICN::BUTTON_SMALL_NO_GOOD:
            return "BUTTON_SMALL_NO_GOOD.ICN";
        case ICN::BUTTON_SMALL_NO_EVIL:
            return "BUTTON_SMALL_NO_EVIL.ICN";
        case ICN::BUTTON_SMALL_OKAY_GOOD:
            return "BUTTON_SMALL_OKAY_GOOD.ICN";
        case ICN::BUTTON_SMALL_OKAY_EVIL:
            return "BUTTON_SMALL_OKAY_EVIL.ICN";
        case ICN::BUTTON_SMALL_CANCEL_GOOD:
            return "BUTTON_SMALL_CANCEL_GOOD.ICN";
        case ICN::BUTTON_SMALL_CANCEL_EVIL:
            return "BUTTON_SMALL_CANCEL_EVIL.ICN";
        case ICN::UNIFORM_GOOD_OKAY_BUTTON:
            return "UNIFORM_GOOD_OKAY_BUTTON.ICN";
        case ICN::UNIFORM_EVIL_OKAY_BUTTON:
            return "UNIFORM_EVIL_OKAY_BUTTON.ICN";
        case ICN::UNIFORM_GOOD_CANCEL_BUTTON:
            return "UNIFORM_GOOD_CANCEL_BUTTON.ICN";
        case ICN::UNIFORM_EVIL_CANCEL_BUTTON:
            return "UNIFORM_EVIL_CANCEL_BUTTON.ICN";
        case ICN::EVIL_DIALOG_PLAIN_CORNERS:
            return "EVIL_DIALOG_PLAIN_CORNERS.ICN";
        case ICN::EMPTY_POL_BUTTON:
            return "EMPTY_POL_BUTTON.ICN";
        case ICN::WELLXTRA:
            return "WELLXTRA.ICN";
        case ICN::X_CMPBTN:
            return "X_CMPBTN.ICN";
        case ICN::SYSTEM:
            return "SYSTEM.ICN";
        case ICN::SYSTEME:
            return "SYSTEME.ICN";
        case ICN::SPANEL:
            return "SPANEL.ICN";
        case ICN::CSPANEL:
            return "CSPANEL.ICN";
        case ICN::ESPANEL:
            return "ESPANEL.ICN";
        case ICN::MONS32:
            return "MONS32.ICN";
        case ICN::ESPANBKG:
            return "ESPANBKG.ICN";
        case ICN::SCROLL:
            return "SCROLL.ICN";
        case ICN::SCROLLE:
            return "SCROLLE.ICN";
        case ICN::REQSBKG:
            return "REQSBKG.ICN";
        case ICN::REQUESTS:
            return "REQUESTS.ICN";
        case ICN::ESCROLL:
            return "ESCROLL.ICN";
        case ICN::ARTFX:
            return "ARTFX.ICN";
        case ICN::ARTIFACT:
            return "ARTIFACT.ICN";
        case ICN::MAP_TYPE_ICON:
            return "MAP_TYPE_ICON";
        case ICN::BUTTON_MAPSIZE_SMALL:
            return "BUTTON_MAPSIZE_SMALL";
        case ICN::BUTTON_MAPSIZE_MEDIUM:
            return "BUTTON_MAPSIZE_MEDIUM";
        case ICN::BUTTON_MAPSIZE_LARGE:
            return "BUTTON_MAPSIZE_LARGE";
        case ICN::BUTTON_MAPSIZE_XLARGE:
            return "BUTTON_MAPSIZE_XLARGE";
        case ICN::BUTTON_MAPSIZE_ALL:
            return "BUTTON_MAPSIZE_ALL";
        case ICN::BTNNEWGM:
            return "BTNNEWGM.ICN";
        case ICN::BTNMP:
            return "BTNMP.ICN";
        case ICN::BTNHOTST:
            return "BTNHOTST.ICN";
        case ICN::X_LOADCM:
            return "X_LOADCM.ICN";
        case ICN::NGHSBKG:
            return "NGHSBKG.ICN";
        case ICN::NGEXTRA:
            return "NGEXTRA.ICN";
        case ICN::CAMPBKGE:
            return "CAMPBKGE.ICN";
        case ICN::X_TRACK1:
            return "X_TRACK1.ICN";
        case ICN::BUTTONS_NEW_GAME_MENU_GOOD:
            return "BUTTONS_NEW_GAME_MENU_GOOD";
        case ICN::BUTTONS_NEW_GAME_MENU_EVIL:
            return "BUTTONS_NEW_GAME_MENU_EVIL";
        case ICN::BUTTON_MAP_SELECT_GOOD:
            return "BUTTON_MAP_SELECT_GOOD";
        case ICN::BUTTON_MAP_SELECT_EVIL:
            return "BUTTON_MAP_SELECT_EVIL";
        case ICN::DIFFICULTY_ICON_EASY:
            return "DIFFICULTY_ICON_EASY";
        case ICN::DIFFICULTY_ICON_NORMAL:
            return "DIFFICULTY_ICON_NORMAL";
        case ICN::DIFFICULTY_ICON_HARD:
            return "DIFFICULTY_ICON_HARD";
        case ICN::DIFFICULTY_ICON_EXPERT:
            return "DIFFICULTY_ICON_EXPERT";
        case ICN::DIFFICULTY_ICON_IMPOSSIBLE:
            return "DIFFICULTY_ICON_IMPOSSIBLE";
        case ICN::METALLIC_BORDERED_TEXTBOX_GOOD:
            return "METALLIC_BORDERED_TEXTBOX_GOOD";
        case ICN::METALLIC_BORDERED_TEXTBOX_EVIL:
            return "METALLIC_BORDERED_TEXTBOX_EVIL";
        default:
            return "UNKNOWN";
        }
    }
}

// --- Players / map info ---------------------------------------------------------------------
// Settings owns a Players vector and a Maps::FileInfo; the probe never creates players, so the
// stand-ins only need to exist for the Settings destructor.

void Players::clear()
{
    std::vector<Player *>::clear();
}

// --- Settings -----------------------------------------------------------------------------
// The real Settings implementation (settings.cpp), the hotkey table (game_hotkeys.cpp) and
// TinyConfig (tinyconfig.cpp) are compiled into the probe; see fh2_hotkey_shim.cpp and
// fh2_probe_engine_stubs.cpp for the engine pieces they need.

// --- LocalEvent ---------------------------------------------------------------------------

// --- LocalEvent ---------------------------------------------------------------------------
// The probe never processes input, so no LocalEvent instance is created (the real one owns a
// pimpl of the engine's event layer which is not linked here).

LocalEvent & LocalEvent::Get()
{
    // Never called by the dialog rendering code paths the probe exercises.
    __debugbreak();
    std::abort();
}

bool LocalEvent::MouseClickLeft( const fheroes2::Rect & /*area*/ )
{
    return false;
}
