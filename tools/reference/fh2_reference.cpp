/***************************************************************************
 *   Reference exporter backed by the original fheroes2 C++ engine.
 *
 *   The C# decoders are ports of the code in <fheroes2>/src/engine, so the only way to prove
 *   that a port is faithful is to run the original code and compare the output. This tool is a
 *   thin driver around the engine's own AGG reader and image decoders: it links the decoding
 *   translation units (agg_file, serialize, zzlib, image, image_palette, image_tool plus the
 *   logging/system helpers they need) and only adds argument parsing and file naming.
 *
 *   It intentionally mirrors FHeroes2.AssetProbe --format bmp so that both tools produce files
 *   with the same names in the same order:
 *
 *     icn     <ARCHIVE> <NAME.ICN> <OUTDIR> [background]  -> <STEM>_000.bmp, <STEM>_001.bmp, ...
 *     til     <ARCHIVE> <NAME.TIL> <OUTDIR>               -> <STEM>_000.bmp, <STEM>_001.bmp, ...
 *     cursor  <ARCHIVE> <NAME.BMP> <OUTDIR> [background]  -> <STEM>.bmp
 *     effects <ARCHIVE> <OUTDIR>                          -> 01-... 08-...bmp
 *     window  <ARCHIVE> <OUTDIR>                          -> 01-window.bmp, 01-window-odd.bmp, ...
 *
 *   The output is 8 bit indexed BMP written by SDL_SaveBMP, exactly what the engine's
 *   fheroes2::Save() produces. See docs/PLAN.md for the build and comparison workflow.
 ***************************************************************************/

#include <algorithm>
#include <cstdint>
#include <filesystem>
#include <cstdio>
#include <cstdlib>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>

#include "agg_file.h"
#include "dialog.h"
#include "game_assets.h"
#include "game_hotkeys.h"
#include "icn.h"
#include "image.h"
#include "image_palette.h"
#include "image_tool.h"
#include "interface_list.h"
#include "serialize.h"
#include "settings.h"
#include "system.h"
#include "tinyconfig.h"
#include "translations.h"
#include "ui_button.h"
#include "ui_dialog.h"
#include "ui_font.h"
#include "ui_option_item.h"
#include "ui_text.h"
#include "ui_language.h"
#include "ui_window.h"
#include "cursor.h"
#include "dialog_selectscenario.h"
#include "difficulty.h"
#include "game.h"
#include "players.h"
#include "race.h"
#include "color.h"
#include "maps.h"
#include "maps_fileinfo.h"

// Implemented by fh2_assets_stub.cpp: the probe's own link to the archive fh2_reference
// opened. Assets::getImage() of the stubbed game layer decodes from these archives.

namespace
{
    void drawMainMenuScreenOnDisplay( fheroes2::Display & display );
    bool isSuccessionWarsCampaignPresentForProbe( const std::string & gameRoot );
}

namespace fh2probe
{
    void setAssetArchives( fheroes2::AGGFile & base, fheroes2::AGGFile & expansion, const bool hasExpansion );
    void generateButtonFonts();
    void setProbeExecutablePath( const char * path );
    bool probeUseOriginalResources();
}

namespace
{
    // Size of the ICN and TIL entry headers: the sprite/tile data always starts after them.
    constexpr size_t headerSize = 6;

    // Header size of one ICN sprite descriptor.
    constexpr size_t icnHeaderSize = 13;

    void printUsage()
    {
        std::cout << "fh2_reference - reference image exporter built from the fheroes2 sources\n\n"
                  << "usage:\n"
                  << "  fh2_reference icn     <ARCHIVE> <NAME.ICN> <OUTDIR> [background]\n"
                  << "  fh2_reference til     <ARCHIVE> <NAME.TIL> <OUTDIR>\n"
                  << "  fh2_reference cursor  <ARCHIVE> <NAME.BMP> <OUTDIR> [background]\n"
                  << "  fh2_reference effects <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference window  <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference menu    <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference hotkeys <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference options <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference settings <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference dialogs <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference maps    <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference scenario <ARCHIVE> <OUTDIR>\n"
                  << "  fh2_reference newgame  <ARCHIVE> <OUTDIR>\n\n"
                  << "Writes 8 bit indexed BMP files (SDL_SaveBMP) named after the AssetProbe --format bmp\n"
                  << "output. 'background' is the palette index used for transparent pixels of sprites and\n"
                  << "cursors; the engine recommends 23 and uses 23 by default here.\n";
    }

    std::string replaceExtension( const std::string & entryName )
    {
        const size_t dot = entryName.find_last_of( '.' );
        return dot == std::string::npos ? entryName : entryName.substr( 0, dot );
    }

    std::string numberedPath( const std::string & directory, const std::string & stem, const size_t index )
    {
        char name[64] = { 0 };
        std::snprintf( name, sizeof( name ), "%s_%03zu.bmp", stem.c_str(), index );
        return directory + '/' + name;
    }

    int exportIcn( fheroes2::AGGFile & agg, const std::string & entryName, const std::string & outputDir, const uint8_t background )
    {
        const std::vector<uint8_t> body = agg.read( entryName );
        if ( body.size() < headerSize ) {
            std::cerr << "error: '" << entryName << "' is missing or truncated.\n";
            return 3;
        }

        ROStreamBuf stream( body );

        const uint32_t count = stream.getLE16();
        const uint32_t blockSize = stream.getLE32();
        if ( count == 0 || blockSize == 0 || body.size() < headerSize + count * icnHeaderSize ) {
            std::cerr << "error: '" << entryName << "' has an invalid ICN header.\n";
            return 3;
        }

        const std::string stem = replaceExtension( entryName );
        std::cout << "# " << entryName << ": " << count << " sprites\n";

        for ( uint32_t i = 0; i < count; ++i ) {
            stream.seek( headerSize + i * icnHeaderSize );

            fheroes2::ICNHeader header;
            stream >> header;

            const uint8_t * data = body.data() + headerSize + header.offsetData;
            const uint8_t * dataEnd = body.data() + body.size();

            const fheroes2::Sprite sprite = fheroes2::decodeICNSprite( data, dataEnd, header );
            const std::string path = numberedPath( outputDir, stem, i );

            if ( !fheroes2::Save( sprite, path, background ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 1;
            }

            std::cout << i << '\t' << header.width << 'x' << header.height << '\t' << header.offsetX << ',' << header.offsetY << '\t'
                      << ( ( header.animationFrames & 0x20 ) ? "mono" : "color" ) << '\t' << ( sprite.singleLayer() ? "single" : "transform" )
                      << '\t' << path << '\n';
        }

        std::cout << "Wrote " << count << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    int exportTil( fheroes2::AGGFile & agg, const std::string & entryName, const std::string & outputDir )
    {
        const std::vector<uint8_t> body = agg.read( entryName );
        if ( body.size() < headerSize ) {
            std::cerr << "error: '" << entryName << "' is missing or truncated.\n";
            return 3;
        }

        ROStreamBuf stream( body );

        const size_t count = stream.getLE16();
        const int32_t width = stream.getLE16();
        const int32_t height = stream.getLE16();
        if ( count < 1 || width < 1 || height < 1 || headerSize + count * static_cast<size_t>( width ) * height != body.size() ) {
            std::cerr << "error: '" << entryName << "' has an invalid TIL header.\n";
            return 3;
        }

        std::vector<fheroes2::Image> images;
        fheroes2::decodeTILImages( body.data() + headerSize, count, width, height, images );

        const std::string stem = replaceExtension( entryName );
        std::cout << "# " << entryName << ": " << count << " tiles of " << width << 'x' << height << '\n';

        for ( size_t i = 0; i < images.size(); ++i ) {
            const std::string path = numberedPath( outputDir, stem, i );

            // Tiles carry no transform layer: the engine saves them as they are.
            if ( !fheroes2::Save( images[i], path ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 1;
            }

            std::cout << i << '\t' << path << '\n';
        }

        std::cout << "Wrote " << images.size() << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    int exportCursor( fheroes2::AGGFile & agg, const std::string & entryName, const std::string & outputDir, const uint8_t background )
    {
        const std::vector<uint8_t> body = agg.read( entryName );
        if ( body.empty() ) {
            std::cerr << "error: '" << entryName << "' is missing.\n";
            return 3;
        }

        const fheroes2::Sprite cursor = fheroes2::decodeBMPFile( body );
        if ( cursor.empty() ) {
            std::cerr << "error: '" << entryName << "' is not a monochrome cursor bitmap.\n";
            return 3;
        }

        const std::string path = outputDir + '/' + replaceExtension( entryName ) + ".bmp";

        if ( !fheroes2::Save( cursor, path, background ) ) {
            std::cerr << "error: unable to write '" << path << "'.\n";
            return 1;
        }

        std::cout << "# " << entryName << ": " << cursor.width() << 'x' << cursor.height() << " monochrome cursor\n";
        std::cout << "Wrote 1 BMP file to '" << outputDir << "'.\n";
        return 0;
    }

    /*******************************************************************************************
     *  Effects command: renders the image primitives the dialogs are made of on synthetic
     *  input. Every value is generated by a formula so the C# port can produce the very same
     *  pixels and the two outputs can be compared with SHA-256.
     ******************************************************************************************/

    constexpr int32_t effectCanvasWidth = 96;
    constexpr int32_t effectCanvasHeight = 64;
    constexpr int32_t effectSourceWidth = 37;
    constexpr int32_t effectSourceHeight = 21;

    // A display surface has no transform layer, which is what the C# port models as PixelBuffer.
    fheroes2::Image makeEffectCanvas()
    {
        fheroes2::Image canvas( effectCanvasWidth, effectCanvasHeight );
        canvas._disableTransformLayer();

        uint8_t * pixels = canvas.image();
        for ( int32_t y = 0; y < effectCanvasHeight; ++y ) {
            for ( int32_t x = 0; x < effectCanvasWidth; ++x ) {
                pixels[y * effectCanvasWidth + x] = static_cast<uint8_t>( x * 11 + y * 17 + 40 );
            }
        }

        return canvas;
    }

    fheroes2::Sprite makeEffectSource()
    {
        fheroes2::Sprite source( effectSourceWidth, effectSourceHeight );

        uint8_t * pixels = source.image();
        uint8_t * transform = source.transform();
        for ( int32_t y = 0; y < effectSourceHeight; ++y ) {
            for ( int32_t x = 0; x < effectSourceWidth; ++x ) {
                const int32_t offset = y * effectSourceWidth + x;
                pixels[offset] = static_cast<uint8_t>( x * 29 + y * 7 + 3 );
                transform[offset] = ( ( x + y ) % 5 == 0 ) ? 1 : 0;
            }
        }

        return source;
    }

    int saveEffect( const fheroes2::Image & image, const std::string & outputDir, const std::string & name )
    {
        const std::string path = outputDir + '/' + name;

        if ( !fheroes2::Save( image, path ) ) {
            std::cerr << "error: unable to write '" << path << "'.\n";
            return 1;
        }

        std::cout << path << '\n';
        return 0;
    }

    /***********************************************************************************************
     *  Window command: draws fheroes2::StandardWindow with the artwork of the archive. The body of
     *  renderStandardWindow() is the coordinate arithmetic of src/fheroes2/gui/ui_window.cpp, copied
     *  line by line; only the members (_windowArea, _hasBackground) became parameters and the asset
     *  lookups became decoded sprites.
     **********************************************************************************************/

    constexpr int32_t windowCanvasWidth = 640;
    constexpr int32_t windowCanvasHeight = 480;

    // Layout constants of fheroes2::StandardWindow (ui_window.cpp).
    constexpr int32_t windowBorderSize = 16;
    constexpr int32_t windowBorderEdgeOffset = 43;
    constexpr int32_t windowTransitionSize = 10;
    constexpr int32_t windowBackgroundOffset = 22;

    fheroes2::Sprite readIcnSprite( fheroes2::AGGFile & agg, const std::string & entryName, const size_t index )
    {
        const std::vector<uint8_t> body = agg.read( entryName );
        if ( body.size() < headerSize + icnHeaderSize ) {
            std::cerr << "error: '" << entryName << "' is missing or truncated.\n";
            return {};
        }

        ROStreamBuf stream( body );

        const uint32_t count = stream.getLE16();
        const uint32_t blockSize = stream.getLE32();
        if ( count == 0 || blockSize == 0 || body.size() < headerSize + count * icnHeaderSize || index >= count ) {
            std::cerr << "error: '" << entryName << "' has an invalid ICN header.\n";
            return {};
        }

        stream.seek( headerSize + index * icnHeaderSize );

        fheroes2::ICNHeader header;
        stream >> header;

        const uint8_t * data = body.data() + headerSize + header.offsetData;
        return fheroes2::decodeICNSprite( data, body.data() + body.size(), header );
    }

    // Same synthetic fill as the effects command: the canvas has no transform layer, like a display.
    fheroes2::Image makeWindowCanvas()
    {
        fheroes2::Image canvas( windowCanvasWidth, windowCanvasHeight );
        canvas._disableTransformLayer();

        uint8_t * pixels = canvas.image();
        for ( int32_t y = 0; y < windowCanvasHeight; ++y ) {
            for ( int32_t x = 0; x < windowCanvasWidth; ++x ) {
                pixels[y * windowCanvasWidth + x] = static_cast<uint8_t>( x * 11 + y * 17 + 40 );
            }
        }

        return canvas;
    }

    void renderWindowBackgroundImage( fheroes2::Image & output, const fheroes2::Sprite & backgroundSprite, const fheroes2::Rect & roi,
                                     const int32_t borderOffset )
    {
        const int32_t backgroundSpriteWidth{ backgroundSprite.width() };
        const int32_t backgroundSpriteHeight{ backgroundSprite.height() };

        const int32_t backgroundWidth = roi.width - borderOffset * 2;
        const int32_t backgroundHeight = roi.height - borderOffset * 2;
        const int32_t backgroundHorizontalCopies = ( backgroundWidth - 1 - windowTransitionSize ) / ( backgroundSpriteWidth - windowTransitionSize );
        const int32_t backgroundVerticalCopies = ( backgroundHeight - 1 - windowTransitionSize ) / ( backgroundSpriteHeight - windowTransitionSize );

        const int32_t backgroundCopyWidth = std::min( backgroundSpriteWidth, backgroundWidth );
        const int32_t backgroundCopyHeight = std::min( backgroundSpriteHeight, backgroundHeight );
        const int32_t backgroundOffsetX = roi.x + borderOffset;
        const int32_t backgroundOffsetY = roi.y + borderOffset;

        // We do a copy as the background image does not have transparent pixels.
        Copy( backgroundSprite, 0, 0, output, backgroundOffsetX, backgroundOffsetY, backgroundCopyWidth, backgroundCopyHeight );

        // If we need more copies to fill background horizontally we make a transition and copy existing image.
        if ( backgroundHorizontalCopies > 0 ) {
            int32_t toOffsetX = borderOffset + backgroundSpriteWidth;
            CreateDitheringTransition( backgroundSprite, 0, 0, output, roi.x + toOffsetX - windowTransitionSize, backgroundOffsetY, windowTransitionSize,
                                       backgroundCopyHeight, true, false );

            const int32_t stepX = backgroundSpriteWidth - windowTransitionSize;
            const int32_t fromOffsetX = borderOffset + windowTransitionSize;

            for ( int32_t i = 0; i < backgroundHorizontalCopies; ++i ) {
                Copy( output, roi.x + fromOffsetX, backgroundOffsetY, output, roi.x + toOffsetX, backgroundOffsetY,
                      std::min( backgroundSpriteWidth, roi.width - borderOffset - toOffsetX ), backgroundCopyHeight );
                toOffsetX += stepX;
            }
        }

        // If we need more copies to fill background vertically we make a transition and copy existing image in full background width.
        if ( backgroundVerticalCopies > 0 ) {
            int32_t toOffsetY = borderOffset + backgroundSpriteHeight;
            CreateDitheringTransition( output, backgroundOffsetX, backgroundOffsetY, output, backgroundOffsetX, roi.y + toOffsetY - windowTransitionSize,
                                       backgroundWidth, windowTransitionSize, false, false );

            const int32_t stepY = backgroundSpriteHeight - windowTransitionSize;
            const int32_t fromOffsetY = borderOffset + windowTransitionSize;

            for ( int32_t i = 0; i < backgroundVerticalCopies; ++i ) {
                Copy( output, backgroundOffsetX, roi.y + fromOffsetY, output, backgroundOffsetX, roi.y + toOffsetY, backgroundWidth,
                      std::min( backgroundSpriteHeight, roi.height - borderOffset - toOffsetY ) );
                toOffsetY += stepY;
            }
        }
    }

    int exportEffects( const std::string & outputDir )
    {
        const fheroes2::Sprite source = makeEffectSource();

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::ApplyTransform( canvas, 8, 6, 40, 30, 3 );

            const int result = saveEffect( canvas, outputDir, "01-transform.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::addGradientShadow( source, canvas, { 20, 18 }, { -5, 5 } );

            const int result = saveEffect( canvas, outputDir, "02-shadow-sprite.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::addGradientShadowForArea( canvas, { 30, 10 }, 50, 36, 16 );

            const int result = saveEffect( canvas, outputDir, "03-shadow-area.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::CreateDitheringTransition( source, 0, 0, canvas, 20, 20, 20, 16, true, false );

            const int result = saveEffect( canvas, outputDir, "04-transition-vertical.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::CreateDitheringTransition( source, 2, 3, canvas, 24, 22, 21, 17, true, true );

            const int result = saveEffect( canvas, outputDir, "05-transition-vertical-odd-reverse.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::CreateDitheringTransition( source, 4, 5, canvas, 18, 14, 24, 18, false, false );

            const int result = saveEffect( canvas, outputDir, "06-transition-horizontal.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::CreateDitheringTransition( source, 6, 7, canvas, 22, 16, 25, 19, false, true );

            const int result = saveEffect( canvas, outputDir, "07-transition-horizontal-odd-reverse.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        {
            // The band leaves the canvas on both sides, which exercises the clipping of the reference.
            fheroes2::Image canvas = makeEffectCanvas();
            fheroes2::CreateDitheringTransition( source, 0, 0, canvas, 80, 50, 40, 20, true, false );

            const int result = saveEffect( canvas, outputDir, "08-transition-clipped.bmp" );
            if ( result != 0 ) {
                return result;
            }
        }

        std::cout << "Wrote 8 BMP files to '" << outputDir << "'.\n";
        return 0;
    }
    void renderStandardWindow( fheroes2::Image & output, const fheroes2::Sprite & horizontalSprite, const fheroes2::Sprite & verticalSprite,
                              const fheroes2::Sprite & backgroundSprite, const fheroes2::Rect & windowArea, const bool hasBackground )
    {
        // Offset from window edges to background copy area and also the size of corners to render.
        const int32_t cornerSize = hasBackground ? windowBackgroundOffset : windowBorderSize;

        const int32_t horizontalSpriteWidth = horizontalSprite.width() - windowBorderSize;
        const int32_t horizontalSpriteHeight = horizontalSprite.height() - windowBorderSize;
        const int32_t verticalSpriteHeight = verticalSprite.height();
        const int32_t verticalSpriteWidth = verticalSprite.width();

        // Render window corners. The corners are the same in used original images, so we use only 'verticalSprite'.
        const int32_t rightCornerOffsetX = windowArea.x + windowArea.width - cornerSize;
        const int32_t bottomCornerOffsetY = windowArea.y + windowArea.height - cornerSize;
        const int32_t rightCornerSpriteOffsetX = verticalSpriteWidth - cornerSize;
        const int32_t bottomCornerSpriteOffsetY = verticalSpriteHeight - cornerSize;
        Blit( verticalSprite, 0, 0, output, windowArea.x, windowArea.y, cornerSize, cornerSize );
        Blit( verticalSprite, rightCornerSpriteOffsetX, 0, output, rightCornerOffsetX, windowArea.y, cornerSize, cornerSize );
        Blit( verticalSprite, 0, bottomCornerSpriteOffsetY, output, windowArea.x, bottomCornerOffsetY, cornerSize, cornerSize );
        Blit( verticalSprite, rightCornerSpriteOffsetX, bottomCornerSpriteOffsetY, output, rightCornerOffsetX, bottomCornerOffsetY, cornerSize, cornerSize );

        // Render additional part of border corners. This part will not be repeated to fill the border length.
        const int32_t extraCornerSize = windowBorderEdgeOffset - cornerSize;
        const fheroes2::Point cornerOffset( windowArea.x + cornerSize, windowArea.y + cornerSize );
        const int32_t rightBorderEdgeOffset = verticalSpriteWidth - windowBorderEdgeOffset;
        const int32_t bottomBorderEdgeOffset = verticalSpriteHeight - windowBorderEdgeOffset;

        Blit( verticalSprite, cornerSize, 0, output, cornerOffset.x, windowArea.y, extraCornerSize, cornerSize );
        Blit( verticalSprite, 0, cornerSize, output, windowArea.x, cornerOffset.y, cornerSize, extraCornerSize );

        Blit( verticalSprite, rightBorderEdgeOffset, 0, output, rightCornerOffsetX - extraCornerSize, windowArea.y, extraCornerSize, cornerSize );
        Blit( verticalSprite, rightCornerSpriteOffsetX, cornerSize, output, rightCornerOffsetX, cornerOffset.y, cornerSize, extraCornerSize );

        Blit( verticalSprite, cornerSize, bottomCornerSpriteOffsetY, output, cornerOffset.x, bottomCornerOffsetY, extraCornerSize, cornerSize );
        Blit( verticalSprite, 0, bottomBorderEdgeOffset, output, windowArea.x, bottomCornerOffsetY - extraCornerSize, cornerSize, extraCornerSize );

        Blit( verticalSprite, rightBorderEdgeOffset, bottomCornerSpriteOffsetY, output, rightCornerOffsetX - extraCornerSize, bottomCornerOffsetY, extraCornerSize,
              cornerSize );
        Blit( verticalSprite, rightCornerSpriteOffsetX, bottomBorderEdgeOffset, output, rightCornerOffsetX, bottomCornerOffsetY - extraCornerSize, cornerSize,
              extraCornerSize );

        if ( hasBackground ) {
            // Render the background image.
            renderWindowBackgroundImage( output, backgroundSprite, windowArea, windowBackgroundOffset );

            // Make a transition from borders to the background in the corners.
            CreateDitheringTransition( verticalSprite, cornerSize, cornerSize, output, cornerOffset.x, cornerOffset.y, extraCornerSize, windowTransitionSize, false,
                                       true );
            CreateDitheringTransition( verticalSprite, cornerSize, cornerSize, output, cornerOffset.x, cornerOffset.y, windowTransitionSize, extraCornerSize, true,
                                       true );

            CreateDitheringTransition( verticalSprite, rightBorderEdgeOffset, cornerSize, output, rightCornerOffsetX - extraCornerSize, cornerOffset.y,
                                       extraCornerSize, windowTransitionSize, false, true );
            CreateDitheringTransition( verticalSprite, rightCornerSpriteOffsetX - windowTransitionSize, cornerSize, output,
                                       rightCornerOffsetX - windowTransitionSize, cornerOffset.y, windowTransitionSize, extraCornerSize, true, false );

            CreateDitheringTransition( verticalSprite, cornerSize, bottomCornerSpriteOffsetY - windowTransitionSize, output, cornerOffset.x,
                                       bottomCornerOffsetY - windowTransitionSize, extraCornerSize, windowTransitionSize, false, false );
            CreateDitheringTransition( verticalSprite, cornerSize, bottomBorderEdgeOffset, output, cornerOffset.x, bottomCornerOffsetY - extraCornerSize,
                                       windowTransitionSize, extraCornerSize, true, true );

            CreateDitheringTransition( verticalSprite, rightBorderEdgeOffset, bottomCornerSpriteOffsetY - windowTransitionSize, output,
                                       rightCornerOffsetX - extraCornerSize, bottomCornerOffsetY - windowTransitionSize, extraCornerSize, windowTransitionSize,
                                       false, false );
            CreateDitheringTransition( verticalSprite, rightCornerSpriteOffsetX - windowTransitionSize, bottomBorderEdgeOffset, output,
                                       rightCornerOffsetX - windowTransitionSize, bottomCornerOffsetY - extraCornerSize, windowTransitionSize, extraCornerSize,
                                       true, false );
        }

        // Render vertical borders.
        const int32_t doubleBorderEdgeOffset = windowBorderEdgeOffset * 2;
        const int32_t verticalSpriteCopyHeight = std::min( windowArea.height, verticalSpriteHeight ) - doubleBorderEdgeOffset;
        const int32_t verticalSpriteCopies
            = ( windowArea.height - doubleBorderEdgeOffset - 1 - windowTransitionSize ) / ( bottomBorderEdgeOffset - windowBorderEdgeOffset - windowTransitionSize );
        const int32_t topBorderEdgeOffset = windowArea.y + windowBorderEdgeOffset;

        Blit( verticalSprite, 0, windowBorderEdgeOffset, output, windowArea.x, topBorderEdgeOffset, cornerSize, verticalSpriteCopyHeight );
        Blit( verticalSprite, rightCornerSpriteOffsetX, windowBorderEdgeOffset, output, rightCornerOffsetX, topBorderEdgeOffset, cornerSize,
              verticalSpriteCopyHeight );

        // Render a transition to the background.
        if ( hasBackground ) {
            CreateDitheringTransition( verticalSprite, cornerSize, windowBorderEdgeOffset, output, cornerOffset.x, topBorderEdgeOffset,
                                       windowTransitionSize, verticalSpriteCopyHeight, true, true );
            CreateDitheringTransition( verticalSprite, rightCornerSpriteOffsetX - windowTransitionSize, windowBorderEdgeOffset, output,
                                       rightCornerOffsetX - windowTransitionSize, topBorderEdgeOffset, windowTransitionSize, verticalSpriteCopyHeight, true,
                                       false );
        }

        // If we need more copies to fill vertical borders we make a transition and copy the central part of the border.
        if ( verticalSpriteCopies > 0 ) {
            int32_t toOffsetY = windowBorderEdgeOffset + verticalSpriteCopyHeight;
            const int32_t outputY = windowArea.y + toOffsetY - windowTransitionSize;
            CreateDitheringTransition( verticalSprite, 0, windowBorderEdgeOffset, output, windowArea.x, outputY, cornerSize, windowTransitionSize, false,
                                       false );
            CreateDitheringTransition( verticalSprite, rightCornerSpriteOffsetX, windowBorderEdgeOffset, output, rightCornerOffsetX, outputY, cornerSize,
                                       windowTransitionSize, false, false );

            const int32_t stepY = verticalSpriteCopyHeight - windowTransitionSize;
            const int32_t fromOffsetY = windowBorderEdgeOffset + windowTransitionSize;

            for ( int32_t i = 0; i < verticalSpriteCopies; ++i ) {
                const int32_t copyHeight = std::min( verticalSpriteCopyHeight, windowArea.height - windowBorderEdgeOffset - toOffsetY );
                const int32_t toY = windowArea.y + toOffsetY;

                Blit( verticalSprite, 0, fromOffsetY, output, windowArea.x, toY, cornerSize, copyHeight );
                Blit( verticalSprite, rightCornerSpriteOffsetX, fromOffsetY, output, rightCornerOffsetX, toY, cornerSize, copyHeight );

                // Render a transition to the background.
                if ( hasBackground ) {
                    CreateDitheringTransition( verticalSprite, cornerSize, fromOffsetY, output, cornerOffset.x, toY, windowTransitionSize, copyHeight, true,
                                               true );
                    CreateDitheringTransition( verticalSprite, rightCornerSpriteOffsetX - windowTransitionSize, fromOffsetY, output,
                                               rightCornerOffsetX - windowTransitionSize, toY, windowTransitionSize, copyHeight, true, false );
                }

                toOffsetY += stepY;
            }
        }

        // Make a transition to the bottom corners.
        const int32_t verticalSpriteBottomCornerEdgeY = bottomBorderEdgeOffset - windowTransitionSize;
        const int32_t optputBottomCornerEdgeY = windowArea.y + windowArea.height - windowBorderEdgeOffset - windowTransitionSize;
        CreateDitheringTransition( verticalSprite, 0, verticalSpriteBottomCornerEdgeY, output, windowArea.x, optputBottomCornerEdgeY, cornerSize,
                                   windowTransitionSize, false, false );
        CreateDitheringTransition( verticalSprite, rightCornerSpriteOffsetX, verticalSpriteBottomCornerEdgeY, output, rightCornerOffsetX,
                                   optputBottomCornerEdgeY, cornerSize, windowTransitionSize, false, false );

        // Render horizontal borders. We have to remember that 'verticalSprite' has 16 (equals to borderWidthPx) pixels of shadow at the left and bottom sides.
        const int32_t horizontalSpriteCopyWidth = std::min( windowArea.width, horizontalSpriteWidth ) - doubleBorderEdgeOffset;
        const int32_t horizontalSpriteCopies
            = ( windowArea.width - doubleBorderEdgeOffset - 1 - windowTransitionSize ) / ( horizontalSpriteWidth - doubleBorderEdgeOffset - windowTransitionSize );
        const int32_t bottomBorderSpriteOffsetY = horizontalSpriteHeight - cornerSize;
        const int32_t horizontalSpriteCopyStartX = windowBorderEdgeOffset + windowBorderSize;
        const int32_t leftBorderEdgeOffset = windowArea.x + windowBorderEdgeOffset;

        Blit( horizontalSprite, horizontalSpriteCopyStartX, 0, output, leftBorderEdgeOffset, windowArea.y, horizontalSpriteCopyWidth, cornerSize );
        Blit( horizontalSprite, horizontalSpriteCopyStartX, bottomBorderSpriteOffsetY, output, leftBorderEdgeOffset, bottomCornerOffsetY,
              horizontalSpriteCopyWidth, cornerSize );

        // Render a transition to the background.
        if ( hasBackground ) {
            CreateDitheringTransition( horizontalSprite, horizontalSpriteCopyStartX, cornerSize, output, leftBorderEdgeOffset, cornerOffset.y,
                                       horizontalSpriteCopyWidth, windowTransitionSize, false, true );
            CreateDitheringTransition( horizontalSprite, horizontalSpriteCopyStartX, bottomBorderSpriteOffsetY - windowTransitionSize, output,
                                       leftBorderEdgeOffset, bottomCornerOffsetY - windowTransitionSize, horizontalSpriteCopyWidth, windowTransitionSize,
                                       false, false );
        }

        // If we need more copies to fill horizontal borders we make a transition and copy the central part of the border.
        if ( horizontalSpriteCopies > 0 ) {
            int32_t toOffsetX = windowBorderEdgeOffset + horizontalSpriteCopyWidth;
            const int32_t outputX = windowArea.x + toOffsetX - windowTransitionSize;
            CreateDitheringTransition( horizontalSprite, horizontalSpriteCopyStartX, 0, output, outputX, windowArea.y, windowTransitionSize, cornerSize,
                                       true, false );
            CreateDitheringTransition( horizontalSprite, horizontalSpriteCopyStartX, bottomBorderSpriteOffsetY, output, outputX, bottomCornerOffsetY,
                                       windowTransitionSize, cornerSize, true, false );

            const int32_t stepX = horizontalSpriteCopyWidth - windowTransitionSize;
            const int32_t fromOffsetX = horizontalSpriteCopyStartX + windowTransitionSize;

            for ( int32_t i = 0; i < horizontalSpriteCopies; ++i ) {
                const int32_t copyWidth = std::min( horizontalSpriteCopyWidth, windowArea.width - windowBorderEdgeOffset - toOffsetX );
                const int32_t toX = windowArea.x + toOffsetX;

                Blit( horizontalSprite, fromOffsetX, 0, output, toX, windowArea.y, copyWidth, cornerSize );
                Blit( horizontalSprite, fromOffsetX, bottomBorderSpriteOffsetY, output, toX, bottomCornerOffsetY, copyWidth, cornerSize );

                // Render a transition to the background.
                if ( hasBackground ) {
                    CreateDitheringTransition( horizontalSprite, fromOffsetX, cornerSize, output, toX, cornerOffset.y, copyWidth, windowTransitionSize,
                                               false, true );
                    CreateDitheringTransition( horizontalSprite, fromOffsetX, bottomBorderSpriteOffsetY - windowTransitionSize, output, toX,
                                               bottomCornerOffsetY - windowTransitionSize, copyWidth, windowTransitionSize, false, false );
                }

                toOffsetX += stepX;
            }
        }

        // Make a transition to the right corners.
        const int32_t horizontalSpriteRightCornerEdgeX = horizontalSprite.width() - windowBorderEdgeOffset - windowTransitionSize;
        const int32_t optputRightCornerEdgeX = windowArea.x + windowArea.width - windowBorderEdgeOffset - windowTransitionSize;
        CreateDitheringTransition( horizontalSprite, horizontalSpriteRightCornerEdgeX, 0, output, optputRightCornerEdgeX, windowArea.y, windowTransitionSize,
                                   cornerSize, true, false );
        CreateDitheringTransition( horizontalSprite, horizontalSpriteRightCornerEdgeX, bottomBorderSpriteOffsetY, output, optputRightCornerEdgeX,
                                   bottomCornerOffsetY, windowTransitionSize, cornerSize, true, false );

        fheroes2::addGradientShadowForArea( output, { windowArea.x, windowArea.y }, windowArea.width, windowArea.height, windowBorderSize );
    }

    // One dialog case: the active area the caller asks for, and whether the stone interior is tiled.
    struct WindowCase {
        const char * name;
        int32_t x;
        int32_t y;
        int32_t width;
        int32_t height;
        bool hasBackground;
    };

    // Must stay in sync with FHeroes2.AssetProbe WindowPreview.
    const WindowCase windowCases[] = {
        { "01-window.bmp", 170, 140, 300, 200, true },
        { "02-window-odd.bmp", 195, 161, 251, 157, true },
        { "03-window-plain.bmp", 170, 140, 300, 200, false },
        { "04-window-wide.bmp", 64, 40, 520, 400, true },
    };

    int exportWindow( fheroes2::AGGFile & agg, const std::string & outputDir )
    {
        const fheroes2::Sprite horizontalSprite = readIcnSprite( agg, "SURDRBKG.ICN", 0 );
        const fheroes2::Sprite verticalSprite = readIcnSprite( agg, "WINLOSE.ICN", 0 );
        const fheroes2::Sprite backgroundSprite = readIcnSprite( agg, "STONEBAK.ICN", 0 );
        if ( horizontalSprite.empty() || verticalSprite.empty() || backgroundSprite.empty() ) {
            std::cerr << "error: the window artwork is missing from the archive.\n";
            return 3;
        }

        size_t written = 0;

        for ( const WindowCase & windowCase : windowCases ) {
            fheroes2::Image canvas = makeWindowCanvas();

            const fheroes2::Rect windowArea( windowCase.x - windowBorderSize, windowCase.y - windowBorderSize,
                                             windowCase.width + windowBorderSize * 2, windowCase.height + windowBorderSize * 2 );

            renderStandardWindow( canvas, horizontalSprite, verticalSprite, backgroundSprite, windowArea, windowCase.hasBackground );

            const std::string path = outputDir + '/' + windowCase.name;
            if ( !fheroes2::Save( canvas, path ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 1;
            }

            std::cout << windowCase.name << '\t' << windowArea.x << ',' << windowArea.y << '\t' << windowArea.width << 'x' << windowArea.height << '\t'
                      << ( windowCase.hasBackground ? "tiled" : "plain" ) << '\n';

            ++written;
        }

        std::cout << "Wrote " << written << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    /***********************************************************************************************
     *  Menu command: renders the main menu screen with the artwork of the archive. The body is
     *  the coordinate arithmetic of src/fheroes2/game/game_mainmenu_ui.cpp (drawMainMenuScreen,
     *  renderWindowBackground, fillScreenBorders) and the lantern sprites of Game::MainMenu
     *  (game_mainmenu.cpp:307-310), copied line by line; only the asset lookups became decoded
     *  sprites and the screen became a 640x480 canvas.
     **********************************************************************************************/

    void blitWindowBackground( fheroes2::Image & output, const fheroes2::Sprite & background, const fheroes2::Rect & roi )
    {
        if ( roi.width == 0 || roi.height == 0 ) {
            return;
        }

        const int32_t stepX = ( roi.width + background.width() ) / background.width();
        const int32_t stepY = ( roi.height + background.height() ) / background.height();

        fheroes2::Point offset{ roi.x, roi.y };

        for ( int32_t y = 0; y < stepY; ++y ) {
            offset.x = roi.x;

            const int32_t height = std::min( background.height(), roi.height - y * background.height() );

            for ( int32_t x = 0; x < stepX; ++x ) {
                fheroes2::Copy( background, 0, 0, output, offset.x, offset.y, std::min( background.width(), roi.width - x * background.width() ), height );

                offset.x += background.width();
            }

            offset.y += background.height();
        }
    }

    void fillScreenBorders( fheroes2::Image & output, const fheroes2::Sprite & background, const fheroes2::Rect & backgroundRoi )
    {
        if ( backgroundRoi.y == 0 ) {
            blitWindowBackground( output, background, { 0, 0, backgroundRoi.x, output.height() } );
            blitWindowBackground( output, background, { backgroundRoi.x + backgroundRoi.width, 0, output.width() - backgroundRoi.x - backgroundRoi.width, output.height() } );
        }
        else {
            blitWindowBackground( output, background, { 0, 0, output.width(), backgroundRoi.y } );
            blitWindowBackground( output, background, { 0, backgroundRoi.y + backgroundRoi.height, output.width(), output.height() - backgroundRoi.y - backgroundRoi.height } );
        }
    }

    // AGG::getDataFromAggFile( key, ignoreExpansion = false ) (agg.cpp:40-52): the expansion archive
    // (heroes2x.agg) is tried first, the base archive is the fallback. HEROES.ICN is one of the
    // entries that the expansion ships again (the Price of Loyalty variant).
    bool readEntryFromAgg( fheroes2::AGGFile & agg, const std::string & entryName, std::vector<uint8_t> & body )
    {
        body = agg.read( entryName );
        return !body.empty();
    }

    fheroes2::Sprite decodeEntrySprite( const std::vector<uint8_t> & body, const std::string & entryName, const size_t index )
    {
        if ( body.size() < headerSize + icnHeaderSize ) {
            return {};
        }

        ROStreamBuf stream( body );

        const uint32_t count = stream.getLE16();
        const uint32_t blockSize = stream.getLE32();
        if ( count == 0 || blockSize == 0 || body.size() < headerSize + count * icnHeaderSize || index >= count ) {
            return {};
        }

        stream.seek( headerSize + index * icnHeaderSize );

        fheroes2::ICNHeader header;
        stream >> header;

        const uint8_t * data = body.data() + headerSize + header.offsetData;
        return fheroes2::decodeICNSprite( data, body.data() + body.size(), header );
    }

    fheroes2::Sprite readMenuSprite( fheroes2::AGGFile & base, fheroes2::AGGFile & expansion, const bool hasExpansion, const std::string & entryName,
                                     const size_t index )
    {
        std::vector<uint8_t> body;
        if ( hasExpansion && readEntryFromAgg( expansion, entryName, body ) ) {
            const fheroes2::Sprite sprite = decodeEntrySprite( body, entryName, index );
            if ( !sprite.empty() ) {
                return sprite;
            }
        }

        if ( !readEntryFromAgg( base, entryName, body ) ) {
            return {};
        }

        return decodeEntrySprite( body, entryName, index );
    }

    /***********************************************************************************************
     *  Dialog command: renders the dialog widget code of fheroes2 itself. Every case is a
     *  small driver that builds the fheroes2 objects (Text, Button, ButtonSprite, ButtonGroup,
     *  Dialog::FrameBox, StandardWindow, showMessage) and calls their own draw code into the
     *  probe display; the resulting 640x480 buffer is saved as 8 bit BMP. Nothing of the
     *  drawing logic is duplicated here except the dialog backgrounds (menu, stone tiles)
     *  needed to reproduce the screen the game shows behind the dialog.
     **********************************************************************************************/

    void fillStoneBackground( fheroes2::Image & canvas, fheroes2::AGGFile & agg, fheroes2::AGGFile & expansion, const bool hasExpansion )
    {
        fheroes2::AGGFile * source = &agg;
        std::vector<uint8_t> body;
        if ( hasExpansion ) {
            body = expansion.read( "STONEBAK.ICN" );
        }
        if ( body.empty() ) {
            body = agg.read( "STONEBAK.ICN" );
        }
        if ( body.size() < headerSize + icnHeaderSize ) {
            return;
        }
        ROStreamBuf stream( body );
        const uint32_t count = stream.getLE16();
        const uint32_t blockSize = stream.getLE32();
        if ( count == 0 || blockSize == 0 ) {
            return;
        }
        stream.seek( headerSize );
        fheroes2::ICNHeader header;
        stream >> header;
        const fheroes2::Sprite stone = fheroes2::decodeICNSprite( body.data() + headerSize + header.offsetData, body.data() + body.size(), header );

        for ( int32_t y = 0; y < canvas.height(); y += stone.height() ) {
            for ( int32_t x = 0; x < canvas.width(); x += stone.width() ) {
                fheroes2::Copy( stone, 0, 0, canvas, x, y, std::min( stone.width(), canvas.width() - x ), std::min( stone.height(), canvas.height() - y ) );
            }
        }
        (void)source;
    }

    struct DialogCase {
        const char * name;
        const char * header;
        const char * body;
        int buttons;
    };

    // Must stay in sync with FHeroes2.AssetProbe DialogCases
    // (the port of FHeroes2.UI.Dialogs.MessageBox tests against these files).
    const DialogCase dialogCases[] = {
        { "01-dialog-ok.bmp", "Message", "Hello", Dialog::OK },
        { "02-dialog-yes-no.bmp", "", "Are you sure?", Dialog::YES | Dialog::NO },
        { "03-dialog-long.bmp", "Notice", "This is a long message that should wrap across several lines of the dialog body text.", Dialog::OK },
        { "04-dialog-empty.bmp", "", "", Dialog::OK },
    };

    int exportDialog( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );
        fh2probe::setAssetArchives( agg, expansion, hasExpansion );

        fheroes2::Display & display = fheroes2::Display::instance();
        display.resize( 640, 480 );

        fh2probe::generateButtonFonts();

        size_t written = 0;

        for ( const DialogCase & dialogCase : dialogCases ) {
            display.reset();
            fillStoneBackground( display, agg, expansion, hasExpansion );

            // The real Dialog::FrameBox (dialog_box.cpp) is not linked: the probe only links the
            // widgets of ui_window.cpp. The frame is drawn by the same lines as
            // Dialog::ResizableFrameBox (dialog_box.cpp:95-186) with the same BUYBUILD artwork.
            const fheroes2::Text header( dialogCase.header, { fheroes2::FontSize::NORMAL, fheroes2::FontColor::YELLOW } );
            const fheroes2::Text body( dialogCase.body, { fheroes2::FontSize::NORMAL, fheroes2::FontColor::WHITE } );

            const int32_t textOffsetY = 10;
            const int32_t headerHeight = header.empty() ? 0 : header.height( fheroes2::boxAreaWidthPx ) + textOffsetY;
            const int32_t bodyTextHeight = body.height( fheroes2::boxAreaWidthPx );
            int overallTextHeight = headerHeight;
            if ( bodyTextHeight > 0 ) {
                overallTextHeight += bodyTextHeight + textOffsetY;
            }

            int height = overallTextHeight;
            if ( dialogCase.buttons != 0 ) {
                height += 40;
            }
            const int32_t activeAreaHeight = 35;
            const int32_t middleFragmentHeight = height <= 2 * activeAreaHeight ? 0 : height - 2 * activeAreaHeight;
            const int32_t middleFragmentCount = height <= 2 * activeAreaHeight ? 0 : 1 + ( height - 2 * activeAreaHeight ) / activeAreaHeight;

            const fheroes2::Sprite & buybuild0 = Assets::getImage( ICN::BUYBUILD, 0 );
            const fheroes2::Sprite & buybuild2 = Assets::getImage( ICN::BUYBUILD, 2 );
            const fheroes2::Sprite & buybuild4 = Assets::getImage( ICN::BUYBUILD, 4 );
            const fheroes2::Sprite & buybuild5 = Assets::getImage( ICN::BUYBUILD, 5 );
            const fheroes2::Sprite & buybuild6 = Assets::getImage( ICN::BUYBUILD, 6 );
            const int32_t topHeight = buybuild0.height();
            const int32_t bottomHeight = buybuild2.height();
            const int32_t leftWidth = std::max( std::max( static_cast<int32_t>( buybuild4.width() ), static_cast<int32_t>( buybuild5.width() ) ),
                                                static_cast<int32_t>( buybuild6.width() ) );
            const int32_t overallLeftWidth = leftWidth;
            const int32_t windowWidth = fheroes2::boxAreaWidthPx + ( fheroes2::borderWidthPx + 6 ) * 2;
            const int32_t leftSideOffset = leftWidth - windowWidth / 2;

            fheroes2::Point position;
            position.x = ( display.width() - windowWidth ) / 2 - leftSideOffset;
            position.y = ( ( display.height() - middleFragmentHeight ) / 2 ) - topHeight;

            fheroes2::Sprite rightTop = Assets::getImage( ICN::BUYBUILD, 0 );
            fheroes2::Sprite leftTop = Assets::getImage( ICN::BUYBUILD, 4 );
            fheroes2::Blit( leftTop, display, position.x + overallLeftWidth - leftTop.width(), position.y );
            fheroes2::Blit( rightTop, display, position.x + overallLeftWidth, position.y );
            position.y += leftTop.height();
            const int32_t posBeforeMiddle = position.y;
            int32_t middleLeftHeight = middleFragmentHeight;
            for ( int32_t i = 0; i < middleFragmentCount; ++i ) {
                const int32_t chunkHeight = middleLeftHeight >= activeAreaHeight ? activeAreaHeight : middleLeftHeight;
                fheroes2::Sprite leftMiddle = Assets::getImage( ICN::BUYBUILD, 5 );
                fheroes2::Blit( leftMiddle, 0, 10, display, position.x + overallLeftWidth - leftMiddle.width(), position.y, leftMiddle.width(), chunkHeight );
                fheroes2::Sprite rightMiddle = Assets::getImage( ICN::BUYBUILD, 1 );
                fheroes2::Blit( rightMiddle, 0, 10, display, position.x + overallLeftWidth, position.y, rightMiddle.width(), chunkHeight );
                middleLeftHeight -= chunkHeight;
                position.y += chunkHeight;
            }
            position.y = posBeforeMiddle + middleFragmentHeight;
            fheroes2::Sprite rightBottom = Assets::getImage( ICN::BUYBUILD, 2 );
            fheroes2::Sprite leftBottom = Assets::getImage( ICN::BUYBUILD, 6 );
            fheroes2::Blit( leftBottom, display, position.x + overallLeftWidth - leftBottom.width(), position.y );
            fheroes2::Blit( rightBottom, display, position.x + overallLeftWidth, position.y );

            const int32_t frameX = ( display.width() - windowWidth ) / 2 - leftSideOffset;
            const int32_t frameY = ( ( display.height() - middleFragmentHeight ) / 2 ) - topHeight;
            const int32_t areaPosX = frameX + ( windowWidth - fheroes2::boxAreaWidthPx ) / 2 + leftSideOffset;
            const int32_t areaPosY = frameY + ( topHeight - activeAreaHeight );

            header.draw( areaPosX, areaPosY + textOffsetY, fheroes2::boxAreaWidthPx, display );
            body.draw( areaPosX, areaPosY + textOffsetY + headerHeight, fheroes2::boxAreaWidthPx, display );

            // Buttons: the ButtonGroup( area, buttons ) constructor of ui_button.cpp:480-548.
            const fheroes2::Rect areaRect( areaPosX, areaPosY, fheroes2::boxAreaWidthPx, activeAreaHeight + activeAreaHeight + middleFragmentHeight );
            fheroes2::ButtonGroup group( areaRect, dialogCase.buttons );
            group.draw( display );

            const std::string path = outputDir + '/' + dialogCase.name;
            if ( !fheroes2::Save( display, path ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 1;
            }
            ++written;
        }

        std::cout << "Wrote " << written << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    int exportMenu( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        // heroes2x.agg sits next to the base archive (agg.cpp:99-111).
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );

        fheroes2::Sprite background = readMenuSprite( agg, expansion, hasExpansion, "HEROES.ICN", 0 );
        fheroes2::Sprite sign1 = readMenuSprite( agg, expansion, hasExpansion, "BTNSHNGL.ICN", 1 );
        fheroes2::Sprite sign5 = readMenuSprite( agg, expansion, hasExpansion, "BTNSHNGL.ICN", 5 );
        fheroes2::Sprite sign9 = readMenuSprite( agg, expansion, hasExpansion, "BTNSHNGL.ICN", 9 );
        fheroes2::Sprite sign13 = readMenuSprite( agg, expansion, hasExpansion, "BTNSHNGL.ICN", 13 );
        fheroes2::Sprite sign17 = readMenuSprite( agg, expansion, hasExpansion, "BTNSHNGL.ICN", 17 );
        fheroes2::Sprite lantern10 = readMenuSprite( agg, expansion, hasExpansion, "SHNGANIM.ICN", 0 );
        fheroes2::Sprite lantern11 = readMenuSprite( agg, expansion, hasExpansion, "SHNGANIM.ICN", 1 );
        fheroes2::Sprite stone = readMenuSprite( agg, expansion, hasExpansion, "STONEBAK.ICN", 0 );
        if ( background.empty() || sign1.empty() || stone.empty() || lantern10.empty() ) {
            std::cerr << "error: the main menu artwork is missing from the archive.\n";
            return 3;
        }

        // game_assets.cpp:3451-3458: processICN( ICN::HEROES ) fixes the background.
        background._disableTransformLayer();
        if ( background.width() == 640 && background.height() == 480 ) {
            background.image()[195460] = 31;
        }

        fheroes2::Image canvas( windowCanvasWidth, windowCanvasHeight );
        canvas._disableTransformLayer();

        // drawMainMenuScreen() (game_mainmenu_ui.cpp:92-106).
        fheroes2::Copy( background, 0, 0, canvas, background.x(), background.y(), background.width(), background.height() );
        fheroes2::Blit( sign1, 0, 0, canvas, sign1.x(), sign1.y(), sign1.width(), sign1.height() );
        fheroes2::Blit( sign5, 0, 0, canvas, sign5.x(), sign5.y(), sign5.width(), sign5.height() );
        fheroes2::Blit( sign9, 0, 0, canvas, sign9.x(), sign9.y(), sign9.width(), sign9.height() );
        fheroes2::Blit( sign13, 0, 0, canvas, sign13.x(), sign13.y(), sign13.width(), sign13.height() );
        fheroes2::Blit( sign17, 0, 0, canvas, sign17.x(), sign17.y(), sign17.width(), sign17.height() );
        fillScreenBorders( canvas, stone, { background.x(), background.y(), background.width(), background.height() } );

        // game_mainmenu.cpp:307-310: lantern10 and lantern11.
        fheroes2::Blit( lantern10, canvas, lantern10.x(), lantern10.y() );
        fheroes2::Blit( lantern11, canvas, lantern11.x(), lantern11.y() );

        const std::string path = outputDir + "/01-menu.bmp";
        if ( !fheroes2::Save( canvas, path ) ) {
            std::cerr << "error: unable to write '" << path << "'.\n";
            return 1;
        }

        std::cout << "Wrote 1 BMP file to '" << outputDir << "'.\n";
        return 0;
    }

    void writeTextFile( const std::string & path, const std::string & text )
    {
        std::FILE * file = std::fopen( path.c_str(), "wb" );
        if ( file == nullptr ) {
            return;
        }
        std::fwrite( text.data(), 1, text.size(), file );
        std::fclose( file );
    }

    // HotKeySave() writes the hotkey file into the config directory; the probe reads back the
    // bytes of that file so that the generated text can be compared. The file is plain ASCII and
    // ends with '\n' (std::endl).
    void appendHotKeyFileSnapshot( std::ostringstream & out )
    {
        const std::string configDir = System::GetConfigDirectory( "fheroes2" );
        const std::string path = System::concatPath( configDir, Game::hotkeyFileName );
        if ( !System::IsDirectory( configDir ) ) {
            System::MakeDirectory( configDir );
        }
        Game::HotKeySave();
        std::FILE * file = std::fopen( path.c_str(), "rb" );
        if ( file == nullptr ) {
            out << "(missing hotkey file at " << path << ")\n";
            return;
        }
        std::string text;
        char buffer[4096];
        for ( size_t n = 0; ( n = std::fread( buffer, 1, sizeof( buffer ), file ) ) > 0; ) {
            text.append( buffer, n );
        }
        std::fclose( file );
        if ( text.empty() ) {
            out << "(empty hotkey file at " << path << ")\n";
            return;
        }
        out << text;
    }

    void appendSettingsState( std::ostringstream & out, const Settings & conf )
    {
        out << "lang=" << conf.getGameLanguage() << '\n'
            << "musicType=" << static_cast<int>( conf.MusicType() ) << '\n'
            << "musicMIDI=" << ( conf.MusicMIDI() ? 1 : 0 ) << '\n'
            << "sound=" << conf.SoundVolume() << '\n'
            << "music=" << conf.MusicVolume() << '\n'
            << "ai=" << conf.AIMoveSpeed() << '\n'
            << "heroes=" << conf.HeroesMoveSpeed() << '\n'
            << "scroll=" << conf.ScrollSpeed() << '\n'
            << "battle=" << conf.BattleSpeed() << '\n'
            << "smooth=" << ( conf.isMapSmoothScrollingEnabled() ? 1 : 0 ) << '\n'
            << "fire0=" << ( conf.FullScreen() ? 1 : 0 ) << ( conf.isVSyncEnabled() ? 1 : 0 ) << ( conf.isTextSupportModeEnabled() ? 1 : 0 )
            << ( conf.isMonochromeCursorEnabled() ? 1 : 0 ) << ( conf.is3DAudioEnabled() ? 1 : 0 ) << ( conf.isSystemInfoEnabled() ? 1 : 0 )
            << ( conf.isAutoSaveAtBeginningOfTurnEnabled() ? 1 : 0 ) << ( conf.isBattleShowDamageInfoEnabled() ? 1 : 0 )
            << ( conf.isBattleHitPointsBarEnabled() ? 1 : 0 ) << ( conf.isHideInterfaceEnabled() ? 1 : 0 ) << ( conf.isArmyEstimationViewNumeric() ? 1 : 0 )
            << ( conf.isScreenScalingTypeNearest() ? 1 : 0 ) << '\n'
            << "fire1=" << ( conf.ShowRadar() ? 1 : 0 ) << ( conf.ShowIcons() ? 1 : 0 ) << ( conf.ShowButtons() ? 1 : 0 ) << ( conf.ShowStatus() ? 1 : 0 )
            << ( conf.BattleShowGrid() ? 1 : 0 ) << ( conf.BattleShowMouseShadow() ? 1 : 0 ) << ( conf.BattleShowMoveShadow() ? 1 : 0 )
            << ( conf.BattleAutoResolve() ? 1 : 0 ) << ( conf.BattleAutoSpellcast() ? 1 : 0 ) << ( conf.isBattleMovementAreaHighlightEnabled() ? 1 : 0 )
            << ( conf.isCursorSoftwareEmulationEnabled() ? 1 : 0 ) << ( conf.isEditorAnimationEnabled() ? 1 : 0 ) << ( conf.isEditorPassabilityEnabled() ? 1 : 0 )
            << ( conf.isFirstGameRun() ? 1 : 0 ) << ( conf.isPriceOfLoyaltySupported() ? 1 : 0 ) << '\n'
            << "interface=" << static_cast<int>( conf.getInterfaceType() ) << '\n'
            << "evil=" << ( conf.isEvilInterfaceEnabled() ? 1 : 0 ) << '\n'
            << "turnOrder=" << static_cast<int>( conf.getBattleTurnOrderState() ) << '\n'
            << "sort=" << static_cast<int>( conf.getSaveFileSortingMethod() ) << '\n'
            << "pointer=" << conf.controllerPointerSpeed() << '\n'
            << "video=" << conf.currentResolutionInfo().gameWidth << 'x' << conf.currentResolutionInfo().gameHeight << ':'
            << conf.currentResolutionInfo().screenWidth << 'x' << conf.currentResolutionInfo().screenHeight << '\n'
            << "window=" << conf.getSavedWindowPos().x << ',' << conf.getSavedWindowPos().y << '\n'
            << "radar=" << conf.PosRadar().x << ',' << conf.PosRadar().y << '\n'
            << "buttons=" << conf.PosButtons().x << ',' << conf.PosButtons().y << '\n'
            << "icons=" << conf.PosIcons().x << ',' << conf.PosIcons().y << '\n'
            << "status=" << conf.PosStatus().x << ',' << conf.PosStatus().y << '\n';
    }

    struct OptionCase
    {
        std::string name;
        int32_t x;
        int32_t y;
        int32_t textMaxWidth;
        std::string kind; // scroll, interface, cursor, hotkeys, audio, graphics, language, textsupport
        int32_t value;
    };

    const std::vector<OptionCase> optionCases{
        { "01-scroll-off", 53, 31, 113, "scroll", SCROLL_SPEED_NONE },
        { "02-scroll-slow", 53, 31, 113, "scroll", SCROLL_SPEED_SLOW },
        { "03-scroll-normal", 53, 31, 113, "scroll", SCROLL_SPEED_NORMAL },
        { "04-scroll-fast", 53, 31, 113, "scroll", SCROLL_SPEED_FAST },
        { "05-scroll-very-fast", 53, 31, 113, "scroll", SCROLL_SPEED_VERY_FAST },
        { "06-interface-dynamic", 20, 31, 87, "interface", static_cast<int32_t>( InterfaceType::DYNAMIC ) },
        { "07-interface-good", 112, 31, 87, "interface", static_cast<int32_t>( InterfaceType::GOOD ) },
        { "08-interface-evil", 204, 31, 87, "interface", static_cast<int32_t>( InterfaceType::EVIL ) },
        { "09-cursor-color", 171, 141, 87, "cursor", 0 },
        { "10-cursor-monochrome", 171, 141, 87, "cursor", 1 },
        { "11-hotkeys", 53, 141, 87, "hotkeys", 0 },
        { "12-audio", 20, 31, 87, "audio", 0 },
        { "13-graphics", 112, 31, 87, "graphics", 0 },
        { "14-language", 20, 31, 113, "language", 0 },
        { "15-language-german", 20, 31, 113, "language-german", 0 },
        { "16-textsupport-off", 171, 251, 87, "textsupport", 0 },
        { "17-textsupport-on", 171, 251, 87, "textsupport", 1 },
    };

    void applyOptionCase( const OptionCase & optionCase, const fheroes2::Rect & optionRoi )
    {
        if ( optionCase.kind == "scroll" ) {
            fheroes2::drawScrollSpeed( optionRoi, optionCase.value );
        }
        else if ( optionCase.kind == "interface" ) {
            fheroes2::drawInterfaceType( optionRoi, static_cast<InterfaceType>( optionCase.value ), optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "cursor" ) {
            fheroes2::drawCursorType( optionRoi, optionCase.value != 0, optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "hotkeys" ) {
            fheroes2::drawHotKeyOptions( optionRoi, optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "audio" ) {
            fheroes2::drawAudioOptions( optionRoi, optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "graphics" ) {
            fheroes2::drawGraphics( optionRoi, optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "language" ) {
            fheroes2::drawLanguage( optionRoi, "", optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "language-german" ) {
            fheroes2::drawLanguage( optionRoi, "de", optionCase.textMaxWidth );
        }
        else if ( optionCase.kind == "textsupport" ) {
            fheroes2::drawTextSupportModeOptions( optionRoi, optionCase.value != 0, optionCase.textMaxWidth );
        }
    }

    // Draws the option rows of the game settings dialog (ui_option_item.cpp) with the real
    // fheroes2 code on a 640x480 canvas that is first filled with STONEBAK frame 0, and saves each
    // canvas as an indexed BMP: '<outputDir>/options-<case>.bmp'. The icons are taken through
    // Assets::getImage() from the probe asset stub (SPANEL, CSPANEL, GAME_OPTION_ICON,
    // EMPTY_OPTION_ICON_BACKGROUND).
    int exportOptions( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );
        fh2probe::setAssetArchives( agg, expansion, hasExpansion );

        fheroes2::Display & display = fheroes2::Display::instance();
        display.resize( 640, 480 );

        fh2probe::generateButtonFonts();

        // An empty translation catalog: the reference probe ships no .mo file.
        fheroes2::SupportedLanguage language = fheroes2::SupportedLanguage::English;

        size_t written = 0;
        for ( const OptionCase & optionCase : optionCases ) {
            display.reset();
            fillStoneBackground( display, agg, expansion, hasExpansion );

            const fheroes2::Rect optionRoi( optionCase.x, optionCase.y, 65, 65 );
            if ( optionCase.textMaxWidth == fheroes2::UiOptionTextWidth::THREE_ELEMENTS_ROW ) {
                // Frame the ROI with a few pixels of text around it (title above, value below).
                // The background is the stone window of the dialog, so the shading of the dialog is
                // not reproduced here; the compared area is the row itself plus its texts.
            }
            applyOptionCase( optionCase, optionRoi );

            const std::string path = outputDir + "/options-" + optionCase.name + ".bmp";
            if ( !fheroes2::Save( display, path, true ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 3;
            }
            ++written;
        }

        std::cout << "Wrote " << written << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    // Draws the game settings configuration window (dialog_game_settings.cpp
    // showConfigurationWindow, 84-116) on a 640x480 STONEBAK canvas for the English UI and for
    // the zh_CN translation, saves each as an indexed BMP and writes the option ROI table as
    // text. The translation catalog comes from files/lang/<language>.mo next to the archive.
    int exportSettings( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );
        fh2probe::setAssetArchives( agg, expansion, hasExpansion );

        fheroes2::Display & display = fheroes2::Display::instance();
        display.resize( 640, 480 );

        fh2probe::generateButtonFonts();

        // Both variants render the same untranslated English texts: the probe's Translation
        // stub (fh2_probe_engine_stubs.cpp) never loads a catalog, so setLanguage() returns
        // false and the active texts stay English while the language value of the second
        // variant is "zh_CN". The C# probe mirrors exactly this state.
        const fheroes2::Rect activeArea( ( 640 - 289 ) / 2, ( 480 - ( fheroes2::optionsStepY * 3 + 52 ) ) / 2, 289, fheroes2::optionsStepY * 3 + 52 );
        const fheroes2::Rect windowArea( activeArea.x - fheroes2::borderWidthPx, activeArea.y - fheroes2::borderWidthPx, activeArea.width + fheroes2::borderWidthPx * 2,
                                         activeArea.height + fheroes2::borderWidthPx * 2 );
        const std::string names[2] = { "settings.bmp", "settings.zh_CN.bmp" };
        const char * languages[2] = { "", "zh_CN" };
        size_t written = 0;
        fheroes2::Rect languageRoi;
        fheroes2::Rect graphicsRoi;
        fheroes2::Rect audioRoi;
        fheroes2::Rect hotKeyRoi;
        fheroes2::Rect cursorTypeRoi;
        fheroes2::Rect interfaceTypeRoi;
        fheroes2::Rect textSupportModeRoi;

        for ( int variant = 0; variant < 2; ++variant ) {
            Settings & conf = Settings::Get();
            conf.setGameLanguage( languages[variant] );
            Translation::reset();

            display.reset();
            fillStoneBackground( display, agg, expansion, hasExpansion );

            const fheroes2::Sprite horizontalSprite = readIcnSprite( agg, "SURDRBKG.ICN", 0 );
            const fheroes2::Sprite verticalSprite = readIcnSprite( agg, "WINLOSE.ICN", 0 );
            const fheroes2::Sprite backgroundSprite = readIcnSprite( agg, "STONEBAK.ICN", 0 );
            renderStandardWindow( display, horizontalSprite, verticalSprite, backgroundSprite, windowArea, true );

            const bool isEvilInterface = conf.isEvilInterfaceEnabled();
            fheroes2::Button buttonOk( activeArea.x, activeArea.y );
            const int buttonOkIcnId = isEvilInterface ? ICN::BUTTON_SMALL_OKAY_EVIL : ICN::BUTTON_SMALL_OKAY_GOOD;
            const fheroes2::Sprite & okSprite = Assets::getImage( buttonOkIcnId, 0 );
            const fheroes2::Point okPos( activeArea.x + ( activeArea.width - okSprite.width() ) / 2, activeArea.y + activeArea.height - okSprite.height() - 11 );
            buttonOk.setICNInfo( buttonOkIcnId, 0, 1 );
            buttonOk.setPosition( okPos.x, okPos.y );
            fheroes2::addGradientShadow( okSprite, display, okPos, { -5, 5 } );
            buttonOk.draw( display );

            const fheroes2::Point pos( activeArea.x, activeArea.y );
            languageRoi = fheroes2::Rect( fheroes2::threeOptionsOffsetX + pos.x, fheroes2::optionsOffsetY + pos.y, 65, 65 );
            graphicsRoi = fheroes2::Rect( fheroes2::threeOptionsOffsetX + fheroes2::threeOptionsStepX + pos.x, fheroes2::optionsOffsetY + pos.y, 65, 65 );
            audioRoi = fheroes2::Rect( fheroes2::threeOptionsOffsetX + fheroes2::threeOptionsStepX * 2 + pos.x, fheroes2::optionsOffsetY + pos.y, 65, 65 );
            hotKeyRoi = fheroes2::Rect( fheroes2::twoOptionsOffsetX + pos.x, fheroes2::optionsOffsetY + fheroes2::optionsStepY + pos.y, 65, 65 );
            cursorTypeRoi = fheroes2::Rect( fheroes2::twoOptionsOffsetX + fheroes2::twoOptionsStepX + pos.x, fheroes2::optionsOffsetY + fheroes2::optionsStepY + pos.y, 65, 65 );
            interfaceTypeRoi = fheroes2::Rect( fheroes2::twoOptionsOffsetX + pos.x, fheroes2::optionsOffsetY + fheroes2::optionsStepY * 2 + pos.y, 65, 65 );
            textSupportModeRoi = fheroes2::Rect( fheroes2::twoOptionsOffsetX + fheroes2::twoOptionsStepX + pos.x, fheroes2::optionsOffsetY + fheroes2::optionsStepY * 2 + pos.y, 65, 65 );

            fheroes2::drawLanguage( languageRoi, conf.getGameLanguage(), fheroes2::UiOptionTextWidth::THREE_ELEMENTS_ROW );
            fheroes2::drawGraphics( graphicsRoi, fheroes2::UiOptionTextWidth::THREE_ELEMENTS_ROW );
            fheroes2::drawAudioOptions( audioRoi, fheroes2::UiOptionTextWidth::THREE_ELEMENTS_ROW );
            fheroes2::drawHotKeyOptions( hotKeyRoi, fheroes2::UiOptionTextWidth::TWO_ELEMENTS_ROW );
            fheroes2::drawCursorType( cursorTypeRoi, conf.isMonochromeCursorEnabled(), fheroes2::UiOptionTextWidth::TWO_ELEMENTS_ROW );
            fheroes2::drawInterfaceType( interfaceTypeRoi, conf.getInterfaceType(), fheroes2::UiOptionTextWidth::TWO_ELEMENTS_ROW );
            fheroes2::drawTextSupportModeOptions( textSupportModeRoi, conf.isTextSupportModeEnabled(), fheroes2::UiOptionTextWidth::THREE_ELEMENTS_ROW );

            const std::string path = outputDir + "/" + names[variant];
            if ( !fheroes2::Save( display, path, true ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 3;
            }
            ++written;
        }

        // The layout table of the window (the same for every language).
        std::ostringstream out;
        out << "active=" << activeArea.x << ',' << activeArea.y << ',' << activeArea.width << ',' << activeArea.height << '\n'
            << "window=" << windowArea.x << ',' << windowArea.y << ',' << windowArea.width << ',' << windowArea.height << '\n'
            << "language=" << languageRoi.x << ',' << languageRoi.y << '\n'
            << "graphics=" << graphicsRoi.x << ',' << graphicsRoi.y << '\n'
            << "audio=" << audioRoi.x << ',' << audioRoi.y << '\n'
            << "hotkeys=" << hotKeyRoi.x << ',' << hotKeyRoi.y << '\n'
            << "cursor=" << cursorTypeRoi.x << ',' << cursorTypeRoi.y << '\n'
            << "interface=" << interfaceTypeRoi.x << ',' << interfaceTypeRoi.y << '\n'
            << "textsupport=" << textSupportModeRoi.x << ',' << textSupportModeRoi.y << '\n';
        writeTextFile( outputDir + "/settings.txt", out.str() );

        std::cout << "Wrote " << written << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    // The list classes of the settings dialogs are file-local in the reference, so the probe
    // reproduces them here to drive the real Interface::ListBox<Item> base class of
    // interface_list.h. Only the drawing is kept; the event handlers do nothing.
    class ProbeLanguageList final : public Interface::ListBox<fheroes2::SupportedLanguage>
    {
    public:
        using Interface::ListBox<fheroes2::SupportedLanguage>::ActionListSingleClick;
        using Interface::ListBox<fheroes2::SupportedLanguage>::ActionListPressRight;
        using Interface::ListBox<fheroes2::SupportedLanguage>::ActionListDoubleClick;

        explicit ProbeLanguageList( const fheroes2::Point & offset )
            : Interface::ListBox<fheroes2::SupportedLanguage>( offset )
        {
        }

        void RedrawItem( const fheroes2::SupportedLanguage & language, int32_t offsetX, int32_t offsetY, bool isSelected ) override
        {
            const fheroes2::Text languageName( fheroes2::getLanguageName( language ), isSelected ? fheroes2::FontType::normalYellow() : fheroes2::FontType::normalWhite() );
            languageName.draw( ( 270 - languageName.width() ) / 2 + offsetX, offsetY, fheroes2::Display::instance() );
        }

        void RedrawBackground( const fheroes2::Point & /* unused */ ) override
        {
        }

        void ActionCurrentUp() override
        {
        }

        void ActionCurrentDn() override
        {
        }

        void ActionListSingleClick( fheroes2::SupportedLanguage & /*language*/ ) override
        {
        }

        void ActionListPressRight( fheroes2::SupportedLanguage & /*language*/ ) override
        {
        }

        void ActionListDoubleClick( fheroes2::SupportedLanguage & /*language*/ ) override
        {
        }
    };

    class ProbeResolutionList final : public Interface::ListBox<fheroes2::ResolutionInfo>
    {
    public:
        using Interface::ListBox<fheroes2::ResolutionInfo>::ActionListSingleClick;
        using Interface::ListBox<fheroes2::ResolutionInfo>::ActionListPressRight;
        using Interface::ListBox<fheroes2::ResolutionInfo>::ActionListDoubleClick;

        explicit ProbeResolutionList( const fheroes2::Point & offset )
            : Interface::ListBox<fheroes2::ResolutionInfo>( offset )
        {
        }

        static std::pair<std::string, std::string> getResolutionStrings( const fheroes2::ResolutionInfo & resolution )
        {
            if ( resolution.screenWidth != resolution.gameWidth && resolution.screenHeight != resolution.gameHeight ) {
                const int32_t integer = resolution.screenWidth / resolution.gameWidth;
                const int32_t fraction = resolution.screenWidth * 10 / resolution.gameWidth - 10 * integer;

                return std::make_pair( std::to_string( resolution.gameWidth ),
                                       std::to_string( resolution.gameHeight ) + " (x" + std::to_string( integer ) + "." + std::to_string( fraction ) + ')' );
            }

            return std::make_pair( std::to_string( resolution.gameWidth ), std::to_string( resolution.gameHeight ) );
        }

        void RedrawItem( const fheroes2::ResolutionInfo & resolution, int32_t offsetX, int32_t offsetY, bool current ) override
        {
            const fheroes2::FontType fontType = current ? fheroes2::FontType::normalYellow() : fheroes2::FontType::normalWhite();
            const auto [leftText, rightText] = getResolutionStrings( resolution );
            const std::string middleText = " x ";
            const int32_t middleTextSize = fheroes2::Text( middleText, fontType ).width();
            const int32_t leftTextSize = fheroes2::Text( leftText, fontType ).width();
            const fheroes2::Text resolutionText( leftText + middleText + rightText, fontType );
            const int32_t textOffsetX = offsetX + 270 / 2 - leftTextSize - middleTextSize / 2;
            const int32_t textOffsetY = offsetY + ( 19 - resolutionText.height() + 6 ) / 2;
            resolutionText.draw( textOffsetX, textOffsetY, fheroes2::Display::instance() );
        }

        void RedrawBackground( const fheroes2::Point & /* unused */ ) override
        {
        }

        void ActionCurrentUp() override
        {
        }

        void ActionCurrentDn() override
        {
        }

        void ActionListSingleClick( fheroes2::ResolutionInfo & /*unused*/ ) override
        {
        }

        void ActionListPressRight( fheroes2::ResolutionInfo & /*resolution*/ ) override
        {
        }

        void ActionListDoubleClick( fheroes2::ResolutionInfo & /*unused*/ ) override
        {
        }
    };

    // Draws the language selection dialog (dialog_language_selection.cpp getLanguage, 218-276)
    // on a 640x480 STONEBAK canvas and returns the layout text block.
    std::string probeLanguageDialog( fheroes2::Image & display, fheroes2::AGGFile & agg, fheroes2::AGGFile & expansion, const bool hasExpansion,
                                     const bool isEvilInterface, const std::string & path )
    {
        const int32_t verticalPaddingAreasHight = 30;
        const int32_t textAreaWidth = 270;
        const int32_t scrollBarAreaWidth = 48;
        const int32_t paddingLeftSide = 24;
        const int32_t listHeightDeduction = 112;
        const int32_t listAreaOffsetY = 3;
        const int32_t listAreaHeightDeduction = 4;

        const std::vector<fheroes2::SupportedLanguage> languages = { fheroes2::SupportedLanguage::English, fheroes2::SupportedLanguage::French,
                                                                     fheroes2::SupportedLanguage::German,  fheroes2::SupportedLanguage::Polish,
                                                                     fheroes2::SupportedLanguage::Russian, fheroes2::SupportedLanguage::Italian };
        const fheroes2::SupportedLanguage chosenLanguage = fheroes2::SupportedLanguage::English;
        const bool isGameLanguage = true;

        const int32_t maxDialogHeight = fheroes2::getFontHeight( fheroes2::FontSize::NORMAL ) * std::clamp<int32_t>( static_cast<int32_t>( languages.size() ), 11, 22 )
                                       + listAreaOffsetY + listAreaHeightDeduction + listHeightDeduction;

        display.reset();
        fillStoneBackground( display, agg, expansion, hasExpansion );

        fheroes2::StandardWindow background( paddingLeftSide + textAreaWidth + scrollBarAreaWidth + 3,
                                                   std::min( display.height() - 100, maxDialogHeight ), true, display );
        const fheroes2::Rect roi( background.activeArea() );
        const fheroes2::Rect listRoi( roi.x + paddingLeftSide, roi.y + 37, textAreaWidth, roi.height - listHeightDeduction );
        const fheroes2::Rect selectedLangRoi( listRoi.x, listRoi.y + listRoi.height + 12, listRoi.width, 21 );

        background.applyTextBackgroundShading( selectedLangRoi );
        background.applyTextBackgroundShading( { listRoi.x, listRoi.y, listRoi.width, listRoi.height } );

        fheroes2::Button buttonOk;
        fheroes2::Button buttonCancel;
        background.renderOkayCancelButtons( buttonOk, buttonCancel );

        ProbeLanguageList listBox( roi.getPosition() );
        listBox.SetAreaItems( { listRoi.x, listRoi.y + 3, listRoi.width - 3, listRoi.height - 4 } );

        int32_t scrollbarOffsetX = roi.x + roi.width - 35;
        background.renderScrollbarBackground( { scrollbarOffsetX, listRoi.y, listRoi.width, listRoi.height }, isEvilInterface );

        const int listIcnId = isEvilInterface ? ICN::SCROLLE : ICN::SCROLL;
        const int32_t topPartHeight = 19;
        ++scrollbarOffsetX;

        listBox.SetScrollButtonUp( listIcnId, 0, 1, { scrollbarOffsetX, listRoi.y + 1 } );
        listBox.SetScrollButtonDn( listIcnId, 2, 3, { scrollbarOffsetX, listRoi.y + listRoi.height - 15 } );
        listBox.setScrollBarArea( { scrollbarOffsetX + 2, listRoi.y + topPartHeight, 10, listRoi.height - 2 * topPartHeight } );
        listBox.setScrollBarImage( Assets::getImage( listIcnId, 4 ) );
        listBox.SetAreaMaxItems( ( listRoi.height - 7 ) / fheroes2::getFontHeight( fheroes2::FontSize::NORMAL ) );
        std::vector<fheroes2::SupportedLanguage> temp = languages;
        listBox.SetListContent( temp );
        listBox.updateScrollBarImage();

        for ( size_t i = 0; i < languages.size(); ++i ) {
            if ( languages[i] == chosenLanguage ) {
                listBox.SetCurrent( i );
                break;
            }
        }

        listBox.Redraw();

        // redrawDialogInfo (dialog_language_selection.cpp:183-198).
        const fheroes2::FontType fontType = fheroes2::FontType::normalYellow();
        const fheroes2::Text title( isGameLanguage ? _( "Select Game Language:" ) : _( "Select Language:" ), fontType );
        title.draw( listRoi.x + ( listRoi.width - title.width() ) / 2, listRoi.y - ( verticalPaddingAreasHight + title.height() + 2 ) / 2, display );

        const fheroes2::Text selectedLanguage( fheroes2::getLanguageName( chosenLanguage ), fontType );
        selectedLanguage.draw( listRoi.x + ( listRoi.width - selectedLanguage.width() ) / 2, listRoi.y + listRoi.height + 12 + ( 21 - selectedLanguage.height() ) / 2 + 2,
                               display );

        if ( !fheroes2::Save( display, path, true ) ) {
            return std::string();
        }

        std::ostringstream out;
        out << "[language]\n"
            << "active=" << roi.x << ',' << roi.y << ',' << roi.width << ',' << roi.height << '\n'
            << "list=" << listRoi.x << ',' << listRoi.y << ',' << listRoi.width << ',' << listRoi.height << '\n'
            << "selected=" << selectedLangRoi.x << ',' << selectedLangRoi.y << ',' << selectedLangRoi.width << ',' << selectedLangRoi.height << '\n';
        return out.str();
    }

    // Draws the resolution dialog (dialog_resolution.cpp getNewResolution, 203-259).
    std::string probeResolutionDialog( fheroes2::Image & display, fheroes2::AGGFile & agg, fheroes2::AGGFile & expansion, const bool hasExpansion,
                                       const bool isEvilInterface, const std::string & path )
    {
        const int32_t textAreaWidth = 270;
        const int32_t scrollBarAreaWidth = 48;
        const int32_t paddingLeftSide = 24;
        const int32_t resolutionItemHeight = 19;
        const int32_t textOffsetYCorrection = 6;
        const std::string middleText = " x ";

        const std::vector<fheroes2::ResolutionInfo> resolutions = { fheroes2::ResolutionInfo( 640, 480 ), fheroes2::ResolutionInfo( 800, 600 ),
                                                                    fheroes2::ResolutionInfo( 1024, 768 ) };

        const int32_t maxDialogHeight = fheroes2::getFontHeight( fheroes2::FontSize::NORMAL ) * std::clamp<int32_t>( static_cast<int32_t>( resolutions.size() ), 11, 22 )
                                       + 3 + 4 + 112;

        display.reset();
        fillStoneBackground( display, agg, expansion, hasExpansion );

        fheroes2::StandardWindow background( paddingLeftSide + textAreaWidth + scrollBarAreaWidth + 3,
                                                   std::min( display.height() - 100, maxDialogHeight ), true, display );
        const fheroes2::Rect roi( background.activeArea() );
        const fheroes2::Rect listRoi( roi.x + paddingLeftSide, roi.y + 37, textAreaWidth, roi.height - 112 );
        const fheroes2::Rect selectedResRoi( listRoi.x, listRoi.y + listRoi.height + 12, listRoi.width, 21 );

        background.applyTextBackgroundShading( selectedResRoi );
        background.applyTextBackgroundShading( { listRoi.x, listRoi.y, listRoi.width, listRoi.height } );

        fheroes2::Button buttonOk;
        fheroes2::Button buttonCancel;
        background.renderOkayCancelButtons( buttonOk, buttonCancel );

        ProbeResolutionList listBox( roi.getPosition() );
        listBox.SetAreaItems( { listRoi.x, listRoi.y + 3, listRoi.width - 3, listRoi.height - 4 } );

        int32_t scrollbarOffsetX = roi.x + roi.width - 35;
        background.renderScrollbarBackground( { scrollbarOffsetX, listRoi.y, listRoi.width, listRoi.height }, isEvilInterface );

        const int listIcnId = isEvilInterface ? ICN::SCROLLE : ICN::SCROLL;
        const int32_t topPartHeight = 19;
        ++scrollbarOffsetX;

        listBox.SetScrollButtonUp( listIcnId, 0, 1, { scrollbarOffsetX, listRoi.y + 1 } );
        listBox.SetScrollButtonDn( listIcnId, 2, 3, { scrollbarOffsetX, listRoi.y + listRoi.height - 15 } );
        listBox.setScrollBarArea( { scrollbarOffsetX + 2, listRoi.y + topPartHeight, 10, listRoi.height - 2 * topPartHeight } );
        listBox.setScrollBarImage( Assets::getImage( listIcnId, 4 ) );
        listBox.SetAreaMaxItems( ( listRoi.height - 7 ) / fheroes2::getFontHeight( fheroes2::FontSize::NORMAL ) );
        std::vector<fheroes2::ResolutionInfo> temp = resolutions;
        listBox.SetListContent( temp );
        listBox.updateScrollBarImage();

        const fheroes2::ResolutionInfo selectedResolution = resolutions[0];
        listBox.SetCurrent( 0 );
        listBox.Redraw();

        // RedrawInfo (dialog_resolution.cpp:167-181).
        {
            const fheroes2::FontType fontType = fheroes2::FontType::normalYellow();
            const auto [leftText, rightText] = ProbeResolutionList::getResolutionStrings( selectedResolution );
            const int32_t middleTextSize = fheroes2::Text( middleText, fontType ).width();
            const int32_t leftTextSize = fheroes2::Text( leftText, fontType ).width();
            const fheroes2::Text resolutionText( leftText + middleText + rightText, fontType );
            const int32_t textOffsetX = selectedResRoi.x + textAreaWidth / 2 - leftTextSize - middleTextSize / 2;
            resolutionText.draw( textOffsetX, selectedResRoi.y + ( resolutionItemHeight - resolutionText.height() + textOffsetYCorrection ) / 2, display );
        }

        // Title (dialog_resolution.cpp:259-267).
        const fheroes2::Text title( _( "Select Game Resolution:" ), fheroes2::FontType::normalYellow() );
        title.draw( listRoi.x, roi.y + 16, listRoi.width, display );

        if ( !fheroes2::Save( display, path, true ) ) {
            return std::string();
        }

        std::ostringstream out;
        out << "[resolution]\n"
            << "active=" << roi.x << ',' << roi.y << ',' << roi.width << ',' << roi.height << '\n'
            << "list=" << listRoi.x << ',' << listRoi.y << ',' << listRoi.width << ',' << listRoi.height << '\n'
            << "selected=" << selectedResRoi.x << ',' << selectedResRoi.y << ',' << selectedResRoi.width << ',' << selectedResRoi.height << '\n';
        return out.str();
    }

    // Probe copy of HotKeyList (dialog_hotkeys.cpp:179-302); the probe draws the same text rows
    // with the real Interface::ListBox base.
    class ProbeHotKeyList final : public Interface::ListBox<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>>
    {
    public:
        using Interface::ListBox<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>>::ListBox;
        using Interface::ListBox<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>>::ActionListSingleClick;
        using Interface::ListBox<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>>::ActionListPressRight;
        using Interface::ListBox<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>>::ActionListDoubleClick;

        void RedrawItem( const std::pair<Game::HotKeyEvent, Game::HotKeyCategory> & hotKeyEvent, int32_t offsetX, int32_t offsetY, bool current ) override
        {
            fheroes2::Display & display = fheroes2::Display::instance();
            const fheroes2::FontType fontType = current ? fheroes2::FontType::normalYellow() : fheroes2::FontType::normalWhite();
            offsetY += 2;

            fheroes2::Text name( _( Game::getHotKeyEventNameByEventId( hotKeyEvent.first ) ), fontType );
            name.fitToOneRow( _keyDescriptionWidth );
            name.draw( offsetX + 4, offsetY, display );

            fheroes2::Text hotkey( Game::getHotKeyNameByEventId( hotKeyEvent.first ), fontType );
            hotkey.fitToOneRow( _hotKeyWidth );
            hotkey.draw( offsetX + _keyDescriptionWidth + 9, offsetY, _hotKeyWidth, display );
        }

        void RedrawBackground( const fheroes2::Point & /* unused */ )
        {
        }

        void ActionCurrentUp() override
        {
        }

        void ActionCurrentDn() override
        {
        }

        void ActionListSingleClick( std::pair<Game::HotKeyEvent, Game::HotKeyCategory> & /*unused*/ ) override
        {
        }

        void ActionListPressRight( std::pair<Game::HotKeyEvent, Game::HotKeyCategory> & /*hotKeyEvent*/ ) override
        {
        }

        void ActionListDoubleClick( std::pair<Game::HotKeyEvent, Game::HotKeyCategory> & /*hotKeyEvent*/ ) override
        {
        }

        void setKeyDescriptionWidth( const int32_t keyDescriptionWidth )
        {
            _keyDescriptionWidth = keyDescriptionWidth;
        }

        void setHotKeyWidth( const int32_t hotKeyWidth )
        {
            _hotKeyWidth = hotKeyWidth;
        }

    private:
        int32_t _keyDescriptionWidth{ 0 };
        int32_t _hotKeyWidth{ 0 };
    };

    // Draws the hot keys dialog (dialog_hotkeys.cpp openHotkeysDialog, 363-413) on the stone
    // canvas. The probe keeps the real StandardWindow / ListBox / Button code; see
    // exportDialogs for how one process gets the in-game restore buffer picture.
    std::string probeHotkeysDialog( fheroes2::Image & display, fheroes2::AGGFile & agg, fheroes2::AGGFile & expansion, const bool hasExpansion,
                                    const bool isEvilInterface, const std::string & path )
    {
        const int32_t minKeyDescriptionWidth = 280;
        const int32_t minHotKeyWidth = 120;
        const int32_t minCategoryWidth = 150;
        const int32_t dialogExtraWidth = 90;

        Settings & conf = Settings::Get();
        const std::vector<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>> allHotKeyEvents = Game::getAllHotKeyEvents();

        int32_t maxCategoryWidth = minCategoryWidth;
        for ( int i = static_cast<int>( Game::HotKeyCategory::DEFAULT ); i <= static_cast<int>( Game::HotKeyCategory::EDITOR ); ++i ) {
            const Game::HotKeyCategory category = static_cast<Game::HotKeyCategory>( i );
            if ( ( category == Game::HotKeyCategory::EDITOR ) && !conf.isPriceOfLoyaltySupported() ) {
                continue;
            }

            const fheroes2::Text name( _( Game::getHotKeyCategoryName( category ) ), fheroes2::FontType::normalWhite() );
            maxCategoryWidth = std::max( maxCategoryWidth, name.width() );
        }

        int32_t maxKeyDescriptionWidth = minKeyDescriptionWidth;
        for ( const auto & [event, category] : allHotKeyEvents ) {
            const fheroes2::Text name( _( Game::getHotKeyEventNameByEventId( event ) ), fheroes2::FontType::normalWhite() );
            maxKeyDescriptionWidth = std::max( maxKeyDescriptionWidth, name.width() );
        }

        int32_t maxHotKeyWidth = minHotKeyWidth;
        for ( int k = 0; k < static_cast<int>( fheroes2::Key::LAST_KEY ); ++k ) {
            std::string text = fheroes2::KeySymGetName( static_cast<fheroes2::Key>( k ) );
            if ( !text.empty() ) {
                const fheroes2::Text name( std::move( text ), fheroes2::FontType::normalWhite() );
                maxHotKeyWidth = std::max( maxHotKeyWidth, name.width() );
            }
        }

        const int32_t maxDialogWidth = std::max<int32_t>( display.width() - 150, fheroes2::Display::DEFAULT_WIDTH );
        const int32_t listsAllowedWidening = maxDialogWidth - fheroes2::Display::DEFAULT_WIDTH;
        const int32_t categoryMaxWidening = maxCategoryWidth - minCategoryWidth;
        const int32_t keyDescriptionMaxWidening = maxKeyDescriptionWidth - minKeyDescriptionWidth;
        const int32_t hotKeyMaxWidening = maxHotKeyWidth - minHotKeyWidth;
        const int32_t totalListsMaxWidening = categoryMaxWidening + keyDescriptionMaxWidening + hotKeyMaxWidening;
        const float wideningCoefficient = std::min( 1.0F, static_cast<float>( listsAllowedWidening ) / static_cast<float>( totalListsMaxWidening ) );
        const int32_t categoryWidth = minCategoryWidth + static_cast<int32_t>( static_cast<float>( categoryMaxWidening ) * wideningCoefficient );
        const int32_t keyDescriptionWidth = minKeyDescriptionWidth + static_cast<int32_t>( static_cast<float>( keyDescriptionMaxWidening ) * wideningCoefficient );
        const int32_t hotKeyWidth = minHotKeyWidth + static_cast<int32_t>( static_cast<float>( hotKeyMaxWidening ) * wideningCoefficient );

        display.reset();
        fillStoneBackground( display, agg, expansion, hasExpansion );
        fheroes2::StandardWindow background( categoryWidth + keyDescriptionWidth + hotKeyWidth + dialogExtraWidth,
                                             std::max<int32_t>( display.height() - 100, fheroes2::Display::DEFAULT_HEIGHT ), true, display );

        const fheroes2::Rect roi( background.activeArea() );
        const fheroes2::Rect listRoi( roi.x + 24, roi.y + 37, categoryWidth + keyDescriptionWidth + hotKeyWidth + 16, roi.height - 75 );
        const fheroes2::Rect categoryRoi( listRoi.x, listRoi.y, categoryWidth + 8, listRoi.height );
        const fheroes2::Rect hotKeyRoi( listRoi.x + categoryWidth + 8, listRoi.y, keyDescriptionWidth + hotKeyWidth + 8, listRoi.height );

        int32_t scrollbarOffsetX = roi.x + roi.width - 35;

        const fheroes2::Text title( _( "Hot Keys:" ), fheroes2::FontType::normalYellow() );
        title.draw( roi.x + ( roi.width - title.width() ) / 2, roi.y + 16, display );

        background.applyTextBackgroundShading( categoryRoi );
        background.applyTextBackgroundShading( { hotKeyRoi.x, hotKeyRoi.y, keyDescriptionWidth + 8, hotKeyRoi.height } );
        background.applyTextBackgroundShading( { hotKeyRoi.x + keyDescriptionWidth + 8, hotKeyRoi.y, hotKeyWidth, hotKeyRoi.height } );

        fheroes2::Button buttonOk;
        const int buttonOkIcn = isEvilInterface ? ICN::BUTTON_SMALL_OKAY_EVIL : ICN::BUTTON_SMALL_OKAY_GOOD;
        background.renderButton( buttonOk, buttonOkIcn, 0, 1, { 0, 7 }, fheroes2::StandardWindow::Padding::BOTTOM_CENTER );

        ProbeHotKeyList listbox( roi.getPosition() );
        listbox.setKeyDescriptionWidth( keyDescriptionWidth );
        listbox.setHotKeyWidth( hotKeyWidth );
        listbox.SetAreaItems( { hotKeyRoi.x, hotKeyRoi.y + 3, hotKeyRoi.width - 3, hotKeyRoi.height - 4 } );

        background.renderScrollbarBackground( { scrollbarOffsetX, hotKeyRoi.y, hotKeyRoi.width, hotKeyRoi.height }, isEvilInterface );

        const int32_t topPartHeight = 19;
        const int listIcnId = isEvilInterface ? ICN::SCROLLE : ICN::SCROLL;
        ++scrollbarOffsetX;

        listbox.SetScrollButtonUp( listIcnId, 0, 1, { scrollbarOffsetX, hotKeyRoi.y + 1 } );
        listbox.SetScrollButtonDn( listIcnId, 2, 3, { scrollbarOffsetX, hotKeyRoi.y + hotKeyRoi.height - 15 } );
        listbox.setScrollBarArea( { scrollbarOffsetX + 2, hotKeyRoi.y + topPartHeight, 10, hotKeyRoi.height - 2 * topPartHeight } );
        listbox.setScrollBarImage( Assets::getImage( listIcnId, 4 ) );
        listbox.SetAreaMaxItems( ( hotKeyRoi.height - 7 ) / fheroes2::getFontHeight( fheroes2::FontSize::NORMAL ) );

        // drawHotKeyCategories (dialog_hotkeys.cpp:70-109) with the initial selection: the dialog
        // opens with selectedCategory empty, so the "All Categories" row is the selected one and
        // is drawn in the yellow font.
        const auto drawCategories = [&categoryRoi, &display, categoryWidth, &conf]() {
            int32_t offsetY = categoryRoi.y + 4;
            auto renderCategoryText = [&offsetY, &categoryRoi, &display, categoryWidth]( const std::optional<Game::HotKeyCategory> category ) {
                const bool isSelected = ( category == std::nullopt );
                const fheroes2::FontType fontType = isSelected ? fheroes2::FontType::normalYellow() : fheroes2::FontType::normalWhite();
                const std::string categoryName = ( category == std::nullopt ) ? _( "hotkeys|All Categories" ) : _( Game::getHotKeyCategoryName( *category ) );
                fheroes2::Text categoryText( categoryName, fontType );
                categoryText.fitToOneRow( categoryWidth );
                categoryText.drawInRoi( categoryRoi.x + 4, offsetY, display, categoryRoi );
                offsetY += categoryText.height() + 4;
            };

            renderCategoryText( std::nullopt );
            for ( uint8_t i = static_cast<uint8_t>( Game::HotKeyCategory::DEFAULT ); i <= static_cast<uint8_t>( Game::HotKeyCategory::EDITOR ); ++i ) {
                const Game::HotKeyCategory category = static_cast<Game::HotKeyCategory>( i );
                if ( ( category == Game::HotKeyCategory::EDITOR ) && !conf.isPriceOfLoyaltySupported() ) {
                    continue;
                }
                renderCategoryText( category );
            }
        };

        drawCategories();

        std::vector<std::pair<Game::HotKeyEvent, Game::HotKeyCategory>> temp = allHotKeyEvents;
        listbox.SetListContent( temp );
        listbox.updateScrollBarImage();
        listbox.Redraw();

        if ( !fheroes2::Save( display, path, true ) ) {
            return std::string();
        }

        std::ostringstream out;
        out << "[hotkeys]\n"
            << "active=" << roi.x << ',' << roi.y << ',' << roi.width << ',' << roi.height << '\n'
            << "list=" << listRoi.x << ',' << listRoi.y << ',' << listRoi.width << ',' << listRoi.height << '\n'
            << "category=" << categoryRoi.x << ',' << categoryRoi.y << ',' << categoryRoi.width << ',' << categoryRoi.height << '\n'
            << "hotkey=" << hotKeyRoi.x << ',' << hotKeyRoi.y << ',' << hotKeyRoi.width << ',' << hotKeyRoi.height << '\n'
            << "categoryWidth=" << categoryWidth << '\n'
            << "keyDescriptionWidth=" << keyDescriptionWidth << '\n'
            << "hotKeyWidth=" << hotKeyWidth << '\n';
        return out.str();
    }

    int exportDialogs( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );
        fh2probe::setAssetArchives( agg, expansion, hasExpansion );

        fheroes2::Display & display = fheroes2::Display::instance();
        display.resize( 640, 480 );

        fh2probe::generateButtonFonts();

        Settings & conf = Settings::Get();
        conf.setGameLanguage( "" );
        Translation::reset();

        // The hot key table is filled by initializeHotKeyEvents() inside HotKeysLoad (game_hotkeys.cpp:442-444);
        // the game calls it at startup. Load a missing file so the defaults are in place.
        Game::HotKeysLoad( outputDir + "/dialogs-hotkeys.key" );

        const bool isEvilInterface = conf.isEvilInterfaceEnabled();
        size_t written = 0;

        std::string layout = probeLanguageDialog( display, agg, expansion, hasExpansion, isEvilInterface, outputDir + "/dialog-language.bmp" );
        if ( layout.empty() ) {
            std::cerr << "error: unable to write the language dialog.\n";
            return 3;
        }
        ++written;

        layout += probeResolutionDialog( display, agg, expansion, hasExpansion, isEvilInterface, outputDir + "/dialog-resolution.bmp" );
        ++written;

        std::string hotKeysLayout = probeHotkeysDialog( display, agg, expansion, hasExpansion, isEvilInterface, outputDir + "/dialog-hotkeys.bmp" );
        if ( hotKeysLayout.empty() ) {
            std::cerr << "error: unable to write the hotkeys dialog.\n";
            return 3;
        }
        layout += hotKeysLayout;
        ++written;

        writeTextFile( outputDir + "/dialogs.txt", layout );
        std::cout << "Wrote " << written << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    // Lists the scenario maps of the game data (maps_fileinfo.cpp): calls the real
    // Maps::getAllMapFileInfos( humanPlayerCount ) for 1..6 players and writes the map fields of
    // every listed map into '<outputDir>/maps.txt'. The game root ('FHEROES2_DATA') is derived
    // from the archive path: '<root>/Data/Heroes2.agg' -> '<root>'.
    int exportMaps( const std::string & archivePath, const std::string & outputDir )
    {
        const std::string dataDir = System::GetParentDirectory( archivePath );
        const std::string gameRoot = System::GetParentDirectory( dataDir );

#if defined( _WIN32 )
        _putenv_s( "FHEROES2_DATA", gameRoot.c_str() );
#else
        setenv( "FHEROES2_DATA", gameRoot.c_str(), 1 );
#endif

        std::ostringstream out;

        for ( int humanPlayerCount = 1; humanPlayerCount <= 6; ++humanPlayerCount ) {
            const MapsFileInfoList maps = Maps::getAllMapFileInfos( static_cast<uint8_t>( humanPlayerCount ) );

            out << "[players=" << humanPlayerCount << "]\n";
            out << "count=" << maps.size() << '\n';

            for ( const Maps::FileInfo & fi : maps ) {
                out << System::GetFileName( fi.filename ) << '\t' << fi.name << '\t' << fi.description << '\t' << fi.width << '\t' << fi.height << '\t' << static_cast<int>( fi.difficulty )
                    << '\t' << static_cast<int>( fi.kingdomColors ) << '\t' << static_cast<int>( fi.colorsAvailableForHumans ) << '\t'
                    << static_cast<int>( fi.colorsAvailableForComp ) << '\t' << static_cast<int>( fi.colorsOfRandomRaces ) << '\t'
                    << static_cast<int>( fi.victoryConditionType ) << '\t' << ( fi.compAlsoWins ? 1 : 0 ) << '\t' << ( fi.allowNormalVictory ? 1 : 0 ) << '\t'
                    << fi.victoryConditionParams[0] << '\t' << fi.victoryConditionParams[1] << '\t' << static_cast<int>( fi.lossConditionType ) << '\t'
                    << fi.lossConditionParams[0] << '\t' << fi.lossConditionParams[1] << '\t' << ( fi.startWithHeroInFirstCastle ? 1 : 0 ) << '\t'
                    << static_cast<int>( fi.version ) << '\t';
                for ( int i = 0; i < maxNumOfPlayers; ++i ) {
                    out << static_cast<int>( fi.races[i] ) << ( i + 1 < maxNumOfPlayers ? ',' : '\t' );
                }
                for ( int i = 0; i < maxNumOfPlayers; ++i ) {
                    out << static_cast<int>( fi.unions[i] ) << ( i + 1 < maxNumOfPlayers ? ',' : '\n' );
                }
            }
        }

        writeTextFile( outputDir + "/maps.txt", out.str() );
        std::cout << "Wrote maps.txt to '" << outputDir << "'.\n";
        return 0;
    }

    // Draws the scenario selection dialog (dialog_selectscenario.cpp ScenarioListBox /
    // SelectScenario first frame) once per language variant, with the real ScenarioListBox and
    // the real fheroes2 widgets: 'scenario.bmp' for the English UI and 'scenario.zh_CN.bmp' with
    // the game language set to zh_CN. The map list is Maps::getAllMapFileInfos( 3 ) (the same
    // list the C# probe builds), the list is filled with the current map filter (all maps) and
    // the first map is selected. Also lists every map file under '<gameRoot>/Maps' (all
    // extensions, sorted like Maps::getAllFileMaps / mapsAll) into 'scenario.txt'.
    int exportScenario( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );
        fh2probe::setAssetArchives( agg, expansion, hasExpansion );

        const std::string dataDir = System::GetParentDirectory( archivePath );
        const std::string gameRoot = System::GetParentDirectory( dataDir );
#if defined( _WIN32 )
        _putenv_s( "FHEROES2_DATA", gameRoot.c_str() );
#else
        setenv( "FHEROES2_DATA", gameRoot.c_str(), 1 );
#endif

        fheroes2::Display & display = fheroes2::Display::instance();
        display.resize( 640, 480 );

        fh2probe::generateButtonFonts();

        // zh_CN variant: the probe's Translation stub does not load a catalog, so the game
        // language value is "zh_CN" while the archived texts stay untranslated (the same
        // state SettingsProbe renders for settings.zh_CN.bmp).
        const std::string fileNames[2] = { "scenario.bmp", "scenario.zh_CN.bmp" };
        const char * languages[2] = { "", "zh_CN" };
        size_t written = 0;

        for ( int variant = 0; variant < 2; ++variant ) {
            Settings & conf = Settings::Get();
            conf.setGameLanguage( languages[variant] );
            Translation::reset();

            display.reset();

            MapsFileInfoList all = Maps::getAllMapFileInfos( 3 );
            if ( all.empty() ) {
                std::cerr << "error: no scenario maps were found.\n";
                return 3;
            }

            const CursorRestorer cursorRestorer( true, Cursor::POINTER );

            const fheroes2::Sprite & panel = Assets::getImage( ICN::REQSBKG, 0 );
            const fheroes2::Rect rt( ( display.width() - panel.width() ) / 2, ( display.height() - panel.height() ) / 2, panel.width(), panel.height() );

            const fheroes2::ImageRestorer background( display, rt.x - fheroes2::shadowWidthPx, rt.y, rt.width + fheroes2::shadowWidthPx,
                                                       rt.height + fheroes2::shadowWidthPx );

            const fheroes2::Sprite & shadow = Assets::getImage( ICN::REQSBKG, 1 );
            fheroes2::Blit( shadow, display, rt.x - fheroes2::shadowWidthPx, rt.y + fheroes2::shadowWidthPx );

            fheroes2::Button buttonOk( rt.x + 140, rt.y + 410, ICN::BUTTON_SMALL_OKAY_GOOD, 0, 1 );
            fheroes2::Button buttonSelectSmall( rt.x + 36, rt.y + 23, ICN::BUTTON_MAPSIZE_SMALL, 0, 1 );
            fheroes2::Button buttonSelectMedium( rt.x + 98, rt.y + 23, ICN::BUTTON_MAPSIZE_MEDIUM, 0, 1 );
            fheroes2::Button buttonSelectLarge( rt.x + 160, rt.y + 23, ICN::BUTTON_MAPSIZE_LARGE, 0, 1 );
            fheroes2::Button buttonSelectXLarge( rt.x + 222, rt.y + 23, ICN::BUTTON_MAPSIZE_XLARGE, 0, 1 );
            fheroes2::Button buttonSelectAll( rt.x + 284, rt.y + 23, ICN::BUTTON_MAPSIZE_ALL, 0, 1 );

            ScenarioListBox scenarioList( rt.getPosition() );
            scenarioList.SetScrollButtonUp( ICN::REQUESTS, 5, 6, { rt.x + 327, rt.y + 55 } );
            scenarioList.SetScrollButtonDn( ICN::REQUESTS, 7, 8, { rt.x + 327, rt.y + 217 } );
            scenarioList.setScrollBarArea( { rt.x + 328, rt.y + 73, 12, 140 } );
            scenarioList.SetAreaMaxItems( 9 );
            scenarioList.SetAreaItems( { rt.x + 55, rt.y + 55, 270, 175 } );
            scenarioList.setForEditorMode( false );

            scenarioList.SelectMapSize( all, Maps::ZERO );
            scenarioList.SetCurrent( 0 );
            buttonSelectAll.press();

            scenarioList.RedrawBackground( rt.getPosition() );
            scenarioList.Redraw();

            buttonOk.draw();
            buttonSelectSmall.draw();
            buttonSelectMedium.draw();
            buttonSelectLarge.draw();
            buttonSelectXLarge.draw();
            buttonSelectAll.draw();

            const std::string path = outputDir + "/" + fileNames[variant];
            if ( !fheroes2::Save( display, path, true ) ) {
                std::cerr << "error: unable to write '" << path << "'.\n";
                return 3;
            }
            ++written;
        }

        // Every map file of the game root (<root>/Maps, all extensions the reference keeps:
        // .mp2, .mp2.MX2 case variants, .mx2, .fh2m, .h2c, .hxc), sorted case-insensitively.
        std::ostringstream out;
        out << "[maps]\n";
        const std::string mapsDirectory = System::concatPath( gameRoot, "Maps" );
        std::vector<std::string> names;
        std::error_code ec;
        for ( const std::filesystem::directory_entry & entry : std::filesystem::directory_iterator( mapsDirectory, ec ) ) {
            if ( !entry.is_regular_file( ec ) ) {
                continue;
            }
            names.push_back( entry.path().filename().string() );
        }
        std::sort( names.begin(), names.end(), []( const std::string & a, const std::string & b ) {
            // System::GetFileName compares like std::string::operator< (byte order) when the
            // files are listed with StringLower/CompareByFileName in the reference game.
            return a < b;
        } );
        out << "count=" << names.size() << '\n';
        for ( const std::string & name : names ) {
            out << name << '\n';
        }
        for ( int humanPlayerCount = 1; humanPlayerCount <= 6; ++humanPlayerCount ) {
            const MapsFileInfoList maps = Maps::getAllMapFileInfos( static_cast<uint8_t>( humanPlayerCount ) );
            out << "[players=" << humanPlayerCount << "]\n";
            out << "count=" << maps.size() << '\n';
            for ( const Maps::FileInfo & fi : maps ) {
                out << System::GetFileName( fi.filename ) << '\t' << fi.name << '\t' << fi.description << '\t' << fi.width << '\t' << fi.height << '\t'
                    << static_cast<int>( fi.difficulty ) << '\t' << static_cast<int>( fi.kingdomColors ) << '\t' << static_cast<int>( fi.colorsAvailableForHumans )
                    << '\t' << static_cast<int>( fi.colorsAvailableForComp ) << '\t' << static_cast<int>( fi.colorsOfRandomRaces ) << '\t'
                    << static_cast<int>( fi.victoryConditionType ) << '\t' << ( fi.compAlsoWins ? 1 : 0 ) << '\t' << ( fi.allowNormalVictory ? 1 : 0 ) << '\t'
                    << fi.victoryConditionParams[0] << '\t' << fi.victoryConditionParams[1] << '\t' << static_cast<int>( fi.lossConditionType ) << '\t'
                    << fi.lossConditionParams[0] << '\t' << fi.lossConditionParams[1] << '\t' << ( fi.startWithHeroInFirstCastle ? 1 : 0 ) << '\t'
                    << static_cast<int>( fi.version ) << '\n';
            }
        }
        writeTextFile( outputDir + "/scenario.txt", out.str() );

        std::cout << "Wrote " << written << " BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    // Dumps the hotkey handling of the real game_hotkeys.cpp (table, key names, saved file
    // content, load round trip and the editor filtering) and the configuration file handling of
    // the real settings.cpp / tinyconfig.cpp into '<outputDir>/hotkeys.txt'. The archive is not
    // used; the command writes the same text the C# AssetProbe 'hotkeys' subcommand writes.
    // M3.2 new game flow: draws the first frame of Game::NewGame (game_newgame.cpp:416-498)
    // and of ChooseNewMap (game_scenarioinfo.cpp:173-331) with the real StandardWindow /
    // Button / StandardWindow renderSymmetricButtons code. The button sprites come from the
    // probe's ICN stubs (BUTTONS_NEW_GAME_MENU_*, BUTTON_MAP_SELECT_*, DIFFICULTY_ICON_*,
    // METALLIC_BORDERED_TEXTBOX_*). The scenario info frame uses the first map of
    // Maps::getAllMapFileInfos( 1 ) (Alteris-like order: the first map of the 1-player list).
    int exportNewGame( fheroes2::AGGFile & agg, const std::string & archivePath, const std::string & outputDir )
    {
        fheroes2::AGGFile expansion;
        const std::string expansionPath = replaceExtension( archivePath ) + "x.agg";
        const bool hasExpansion = expansion.open( expansionPath );
        fh2probe::setAssetArchives( agg, expansion, hasExpansion );

        const std::string dataDir = System::GetParentDirectory( archivePath );
        const std::string gameRoot = System::GetParentDirectory( dataDir );
#if defined( _WIN32 )
        _putenv_s( "FHEROES2_DATA", gameRoot.c_str() );
#else
        setenv( "FHEROES2_DATA", gameRoot.c_str(), 1 );
#endif

        fheroes2::Display & display = fheroes2::Display::instance();
        display.resize( 640, 480 );

        fh2probe::generateButtonFonts();

        Settings & conf = Settings::Get();
        conf.setGameLanguage( "" );
        Translation::reset();

        // --- New Game menu frame (game_newgame.cpp:416-498) ---
        display.reset();
        drawMainMenuScreenOnDisplay( display );

        const int menuButtonsIcnIndex = conf.isEvilInterfaceEnabled() ? ICN::BUTTONS_NEW_GAME_MENU_EVIL : ICN::BUTTONS_NEW_GAME_MENU_GOOD;
        fheroes2::ButtonGroup mainModeButtons;
        for ( int32_t i = 0; i < 5; ++i ) {
            mainModeButtons.createButton( 0, 0, menuButtonsIcnIndex, i * 2, i * 2 + 1, i );
        }

        const fheroes2::ButtonBase & buttonStandardGame = mainModeButtons.button( 0 );
        const fheroes2::ButtonBase & buttonCampaignGame = mainModeButtons.button( 1 );

        const int32_t spaceBetweenButtons = 10;
        fheroes2::StandardWindow background( mainModeButtons, true, buttonStandardGame.area().height + spaceBetweenButtons );
        background.applyGemDecoratedCorners();

        if ( !isSuccessionWarsCampaignPresentForProbe( gameRoot ) ) {
            // The probe has no campaign data: keep the button enabled so the reference frame uses
            // the same state the C# probe renders (all five menu buttons enabled).
        }

        background.renderSymmetricButtons( mainModeButtons, 0, true );

        fheroes2::Button buttonCancel( buttonStandardGame.area().x,
                                       background.activeArea().y * 2 + background.activeArea().height - buttonStandardGame.area().y - buttonStandardGame.area().height,
                                       menuButtonsIcnIndex, 10, 11 );
        buttonCancel.draw();
        buttonCancel.drawShadow( display );

        fheroes2::Button buttonHotSeat( buttonStandardGame.area().x, buttonStandardGame.area().y, menuButtonsIcnIndex, 12, 13 );
        buttonHotSeat.disable();

        fheroes2::ButtonGroup playerCountButtons;
        for ( int32_t i = 0; i < 5; ++i ) {
            playerCountButtons.createButton( buttonStandardGame.area().x, buttonStandardGame.area().y + i * ( buttonStandardGame.area().height + spaceBetweenButtons ),
                                             menuButtonsIcnIndex, ( i + 7 ) * 2, ( i + 7 ) * 2 + 1, i );
            playerCountButtons.button( i ).disable();
        }

        if ( !fheroes2::Save( display, outputDir + "/newgame-menu.bmp", true ) ) {
            std::cerr << "error: unable to write the New Game menu frame.\n";
            return 3;
        }

        // --- Scenario info frame (game_scenarioinfo.cpp:173-331) ---
        MapsFileInfoList maps = Maps::getAllMapFileInfos( 1 );
        if ( maps.empty() ) {
            std::cerr << "error: no scenario maps were found.\n";
            return 3;
        }

        const Maps::FileInfo & mapInfo = maps.front();
        display.reset();
        drawMainMenuScreenOnDisplay( display );

        fheroes2::StandardWindow infoWindow( 388, 397, true, display );
        const fheroes2::Rect roi( infoWindow.activeArea() );
        const fheroes2::Point pointDifficultyInfo( roi.x + 8, roi.y + 79 );
        const fheroes2::Point pointOpponentInfo( roi.x + 8, roi.y + 181 );
        const fheroes2::Point pointClassInfo( roi.x + 8, roi.y + 265 );

        const bool isEvilInterface = conf.isEvilInterfaceEnabled();
        const fheroes2::Sprite & scenarioBox = Assets::getImage( isEvilInterface ? ICN::METALLIC_BORDERED_TEXTBOX_EVIL : ICN::METALLIC_BORDERED_TEXTBOX_GOOD, 0 );
        const fheroes2::Rect scenarioBoxRoi( roi.x + ( roi.width - scenarioBox.width() ) / 2, roi.y + 24, scenarioBox.width(), scenarioBox.height() );

        fheroes2::Copy( scenarioBox, 0, 0, display, scenarioBoxRoi );
        fheroes2::addGradientShadow( scenarioBox, display, scenarioBoxRoi.getPosition(), { -5, 5 } );

        const fheroes2::Sprite & difficultyCursor = Assets::getImage( ICN::NGEXTRA, 62 );
        const int32_t difficultyCursorWidth = difficultyCursor.width();
        const int32_t difficultyCursorHeight = difficultyCursor.height();

        std::vector<fheroes2::Rect> coordDifficulty;
        coordDifficulty.emplace_back( roi.x + 8, roi.y + 78, difficultyCursorWidth, difficultyCursorHeight );
        coordDifficulty.emplace_back( roi.x + 85, roi.y + 78, difficultyCursorWidth, difficultyCursorHeight );
        coordDifficulty.emplace_back( roi.x + 161, roi.y + 78, difficultyCursorWidth, difficultyCursorHeight );
        coordDifficulty.emplace_back( roi.x + 238, roi.y + 78, difficultyCursorWidth, difficultyCursorHeight );
        coordDifficulty.emplace_back( roi.x + 315, roi.y + 78, difficultyCursorWidth, difficultyCursorHeight );

        const int32_t buttonSelectWidth = Assets::getImage( ICN::BUTTON_MAP_SELECT_GOOD, 0 ).width();
        fheroes2::Button buttonSelectMaps( scenarioBoxRoi.x + scenarioBoxRoi.width - 6 - buttonSelectWidth, scenarioBoxRoi.y + 5,
                                           isEvilInterface ? ICN::BUTTON_MAP_SELECT_EVIL : ICN::BUTTON_MAP_SELECT_GOOD, 0, 1 );
        buttonSelectMaps.draw();

        fheroes2::Button buttonOk;
        fheroes2::Button buttonCancelInfo;
        const fheroes2::Point buttonOffset( 20, 6 );
        infoWindow.renderButton( buttonOk, isEvilInterface ? ICN::BUTTON_SMALL_OKAY_EVIL : ICN::BUTTON_SMALL_OKAY_GOOD, 0, 1, buttonOffset, fheroes2::StandardWindow::Padding::BOTTOM_LEFT );
        infoWindow.renderButton( buttonCancelInfo, isEvilInterface ? ICN::BUTTON_SMALL_CANCEL_EVIL : ICN::BUTTON_SMALL_CANCEL_GOOD, 0, 1, buttonOffset,
                                 fheroes2::StandardWindow::Padding::BOTTOM_RIGHT );

        // Players of the selected map: Players::Init( mapInfo ) then updatePlayers for 1 human.
        Players & players = conf.GetPlayers();
        conf.setCurrentMapInfo( mapInfo );
        players.Init( mapInfo );
        for ( size_t i = 0; i < players.size(); ++i ) {
            // The one-human standard game: the first human-capable player is a pure human
            // (updatePlayers returns early for humanPlayerCount < 2; Init already did this).
        }

        // Static texts and difficulty labels.
        const fheroes2::FontType normalWhiteFont = fheroes2::FontType::normalWhite();
        {
            fheroes2::Text text( _( "Scenario:" ), normalWhiteFont );
            text.draw( roi.x, roi.y + 9, roi.width, display );
            text.set( _( "Game Difficulty:" ), normalWhiteFont );
            text.draw( roi.x, roi.y + 59, roi.width, display );
            text.set( _( "Opponents:" ), normalWhiteFont );
            text.draw( roi.x, roi.y + 164, roi.width, display );
            text.set( _( "Class:" ), normalWhiteFont );
            text.draw( roi.x, roi.y + 248, roi.width, display );
        }

        // RedrawDifficultyInfo (game_scenarioinfo.cpp:141-157).
        for ( int32_t current = Difficulty::EASY; current <= Difficulty::IMPOSSIBLE; ++current ) {
            const int32_t offset = 77 * current;
            const int32_t normalSpecificOffset = ( current == Difficulty::NORMAL ) ? 1 : 0;
            const fheroes2::Text text( Difficulty::String( current ), fheroes2::FontType::smallWhite() );
            text.draw( pointDifficultyInfo.x + 31 + offset + normalSpecificOffset - ( text.width() / 2 ), pointDifficultyInfo.y + 69, display );
        }

        const int icnIndex = isEvilInterface ? 1 : 0;
        for ( int i = 0; i < 5; ++i ) {
            const fheroes2::Sprite & icon = Assets::getImage( ICN::DIFFICULTY_ICON_EASY + i, icnIndex );
            fheroes2::Copy( icon, 0, 0, display, coordDifficulty[i].x, coordDifficulty[i].y, icon.width(), icon.height() );
            fheroes2::addGradientShadow( icon, display, { coordDifficulty[i].x, coordDifficulty[i].y }, { -5, 5 } );
        }

        // Title text areas (game_scenarioinfo.cpp:277-298).
        const int32_t boxBorder = 6;
        const int32_t overallBoxTextAreaWidth = scenarioBoxRoi.width - ( 2 * boxBorder );
        const int32_t maxTextAreaWidth = overallBoxTextAreaWidth - buttonSelectWidth;
        const fheroes2::Rect maxTextRoi{ scenarioBoxRoi.x + boxBorder, scenarioBoxRoi.y + 5, maxTextAreaWidth, 19 };
        const int32_t halfBoxTextAreaWidth = overallBoxTextAreaWidth / 2;
        const int32_t rightSideAvailableTextWidth
            = ( halfBoxTextAreaWidth > buttonSelectWidth ) ? ( halfBoxTextAreaWidth - buttonSelectWidth ) : ( buttonSelectWidth - halfBoxTextAreaWidth );
        const fheroes2::Rect centeredTextRoi{ scenarioBoxRoi.x + boxBorder + buttonSelectWidth, scenarioBoxRoi.y + 5, 2 * rightSideAvailableTextWidth, 19 };

        {
            fheroes2::Text text{ mapInfo.name, fheroes2::FontType::normalWhite(), mapInfo.getSupportedLanguage() };
            if ( text.width() > centeredTextRoi.width ) {
                text.fitToOneRow( maxTextRoi.width );
                text.draw( maxTextRoi.x + ( maxTextRoi.width - text.width() ), maxTextRoi.y + 3, text.width(), display );
            }
            else {
                text.draw( centeredTextRoi.x, centeredTextRoi.y + 3, centeredTextRoi.width, display );
            }
        }

        // PlayersInfo redraw (player_info.cpp:173-276) with the probe's own Player stand-ins.
        {
            const fheroes2::Sprite & playerTypeImage = Assets::getImage( ICN::NGEXTRA, 3 );
            const fheroes2::Sprite & classImage = Assets::getImage( ICN::NGEXTRA, 51 );
            const fheroes2::Sprite & handicapImage = Assets::getImage( ICN::NGEXTRA, 0 );
            const int32_t playerCount = static_cast<int32_t>( players.size() );
            const PlayerColorsSet humanColors = players.GetColors( CONTROL_HUMAN, true );

            struct Row
            {
                Player * player;
                fheroes2::Rect playerTypeRoi;
                fheroes2::Rect classRoi;
                fheroes2::Rect handicapRoi;
            };
            std::vector<Row> infos;
            for ( int32_t i = 0; i < playerCount; ++i ) {
                Row row;
                row.player = players[i];
                row.playerTypeRoi = { pointOpponentInfo.x + Game::GetStep4Player( i, playerTypeImage.width(), playerCount ), pointOpponentInfo.y, playerTypeImage.width(),
                                      playerTypeImage.height() };
                row.classRoi = { pointClassInfo.x + Game::GetStep4Player( i, classImage.width(), playerCount ), pointClassInfo.y, classImage.width(), classImage.height() };
                row.handicapRoi = { pointClassInfo.x + Game::GetStep4Player( i, handicapImage.width(), playerCount ), pointClassInfo.y + 69, handicapImage.width(),
                                    handicapImage.height() };
                infos.push_back( row );
            }

            for ( auto iter = infos.rbegin(); iter != infos.rend(); ++iter ) {
                const Row & info = *iter;
                uint32_t playerTypeIcnIndex = 0;
                if ( humanColors & info.player->GetColor() ) {
                    playerTypeIcnIndex = 9 + Color::GetIndex( info.player->GetColor() );
                }
                else if ( mapInfo.ComputerOnlyColors() & info.player->GetColor() ) {
                    playerTypeIcnIndex = 15 + Color::GetIndex( info.player->GetColor() );
                }
                else {
                    playerTypeIcnIndex = 3 + Color::GetIndex( info.player->GetColor() );
                }
                playerTypeIcnIndex += 24;

                const fheroes2::Sprite & playerIconShadow = Assets::getImage( ICN::NGEXTRA, 60 );
                const fheroes2::Sprite & playerIcon = Assets::getImage( ICN::NGEXTRA, playerTypeIcnIndex );
                fheroes2::Blit( playerIconShadow, display, info.playerTypeRoi.x - 5, info.playerTypeRoi.y + 3 );
                fheroes2::Blit( playerIcon, display, info.playerTypeRoi.x, info.playerTypeRoi.y );

                fheroes2::Text name( info.player->GetName(), fheroes2::FontType::smallWhite() );
                const int32_t maximumTextWidth = playerIcon.width() - 4;
                name.fitToOneRow( maximumTextWidth );
                name.draw( info.playerTypeRoi.x + 2 + ( maximumTextWidth - name.width() ) / 2, info.playerTypeRoi.y + info.playerTypeRoi.height + 1, display );

                const bool isActivePlayer = mapInfo.AllowChangeRace( info.player->GetColor() );
                const fheroes2::Sprite & classIcon = Assets::getImage( ICN::NGEXTRA, Race::getRaceIcnIndex( info.player->GetRace(), isActivePlayer ) );
                const fheroes2::Sprite & classIconShadow = Assets::getImage( ICN::NGEXTRA, 61 );
                fheroes2::Blit( classIconShadow, display, info.classRoi.x - 5, info.classRoi.y + 3 );
                fheroes2::Blit( classIcon, display, info.classRoi.x, info.classRoi.y );

                const char * raceName = ( playerCount > 4 ) ? Race::DoubleLinedString( info.player->GetRace() ) : Race::String( info.player->GetRace() );
                const int32_t maxClassNameTextWidth = classIcon.width() + 60;
                fheroes2::Text raceText( raceName, fheroes2::FontType::smallWhite() );
                raceText.draw( info.classRoi.x - 31, info.classRoi.y + info.classRoi.height + 4, maxClassNameTextWidth, display );

                uint32_t handicapIcnIndex = 0;
                if ( humanColors & info.player->GetColor() ) {
                    handicapIcnIndex = 0;
                }
                else {
                    handicapIcnIndex = 78;
                }
                const fheroes2::Sprite & handicapIcon = Assets::getImage( ICN::NGEXTRA, handicapIcnIndex );
                const fheroes2::Sprite & handicapIconShadow = Assets::getImage( ICN::NGEXTRA, 59 );
                fheroes2::Blit( handicapIconShadow, display, info.handicapRoi.x - 5, info.handicapRoi.y + 3 );
                fheroes2::Blit( handicapIcon, display, info.handicapRoi.x, info.handicapRoi.y );
            }
        }

        // Rating line (game_scenarioinfo.cpp:159-171).
        {
            std::string str( _( "Rating %{rating}%" ) );
            StringReplace( str, "%{rating}", std::to_string( Game::GetRating() ) );
            const fheroes2::Text text( str, fheroes2::FontType::normalWhite() );
            text.draw( roi.x, roi.y + 372, roi.width, display );
        }

        // Level cursor on the current difficulty (game_scenarioinfo.cpp:304-329).
        {
            const int32_t levelCursorOffset = 3;
            const int32_t spriteX = coordDifficulty[Game::getDifficulty()].x - levelCursorOffset;
            const int32_t spriteY = coordDifficulty[Game::getDifficulty()].y - levelCursorOffset;
            fheroes2::Blit( difficultyCursor, display, spriteX, spriteY );
        }

        if ( !fheroes2::Save( display, outputDir + "/scenario-info.bmp", true ) ) {
            std::cerr << "error: unable to write the scenario info frame.\n";
            return 3;
        }

        std::cout << "Wrote 2 BMP files to '" << outputDir << "'.\n";
        return 0;
    }

    /// drawMainMenuScreen (game_mainmenu_ui.cpp:92-106) drawn onto the probe's Display with the
    /// same sprites as exportMenu.
    static void drawMainMenuScreenOnDisplay( fheroes2::Display & display )
    {
        const fheroes2::Sprite & mainMenuBackground = Assets::getImage( ICN::HEROES, 0 );
        fheroes2::Copy( mainMenuBackground, 0, 0, display, mainMenuBackground.x(), mainMenuBackground.y(), mainMenuBackground.width(), mainMenuBackground.height() );

        auto drawSprite = [&display]( const int icnId, const uint32_t index ) {
            const fheroes2::Sprite & sprite = Assets::getImage( icnId, index );
            fheroes2::Blit( sprite, 0, 0, display, sprite.x(), sprite.y(), sprite.width(), sprite.height() );
        };
        drawSprite( ICN::BTNSHNGL, 1 );
        drawSprite( ICN::BTNSHNGL, 5 );
        drawSprite( ICN::BTNSHNGL, 9 );
        drawSprite( ICN::BTNSHNGL, 13 );
        drawSprite( ICN::BTNSHNGL, 17 );

        const fheroes2::Sprite & stone = Assets::getImage( ICN::STONEBAK, 0 );
        fheroes2::Rect backgroundRoi{ mainMenuBackground.x(), mainMenuBackground.y(), mainMenuBackground.width(), mainMenuBackground.height() };
        if ( backgroundRoi.y == 0 ) {
            blitWindowBackground( display, stone, { 0, 0, backgroundRoi.x, display.height() } );
            blitWindowBackground( display, stone, { backgroundRoi.x + backgroundRoi.width, 0, display.width() - backgroundRoi.x - backgroundRoi.width, display.height() } );
        }
        else {
            blitWindowBackground( display, stone, { 0, 0, display.width(), backgroundRoi.y } );
            blitWindowBackground( display, stone, { 0, backgroundRoi.y + backgroundRoi.height, display.width(), display.height() - backgroundRoi.y - backgroundRoi.height } );
        }

        // game_mainmenu.cpp:307-310: the two initial lantern frames on top of the screen.
        const fheroes2::Sprite & lantern10 = Assets::getImage( ICN::SHNGANIM, 0 );
        fheroes2::Blit( lantern10, display, lantern10.x(), lantern10.y() );
        // ICN::getAnimatedIcnIndex( ICN::SHNGANIM, 0, 0 ) (icn.cpp:346-347): 1 + 0 % 39 = 1.
        const fheroes2::Sprite & lantern11 = Assets::getImage( ICN::SHNGANIM, 1 );
        fheroes2::Blit( lantern11, display, lantern11.x(), lantern11.y() );
    }

    bool isSuccessionWarsCampaignPresentForProbe( const std::string & /*gameRoot*/ )
    {
        return false;
    }

    int exportHotKeys( const std::string & outputDir )
    {
        std::ostringstream out;

        // HotKeysLoad() reads the file itself and then rewrites the config-directory file: a
        // missing file restores the defaults (initializeHotKeyEvents) and an existing one
        // overrides the listed events.
        const std::string tempDir = outputDir + "/hotkey-tmp";
        System::MakeDirectory( tempDir );
        const std::string overrideFile = tempDir + "/fheroes2.key";
        writeTextFile( overrideFile,
                       "# override\n"
                       "hotkey|toggle fullscreen = F2\n"
                       "  Hotkey|New   Game  =  K \n"
                       "hotkey|quit = NotAKey\n"
                       "hotkey|credits = mouse backward\n"
                       "unknown|entry = A\n" );
        Game::HotKeysLoad( outputDir + "/hotkey-missing.key" );

        // Table: every event of the release build with its key, upper-case key name and the
        // untranslated event name; the category comes from the "[file]" categories below.
        out << "[table]\n";
        for ( int i = 1; i < static_cast<int>( Game::HotKeyEvent::NO_EVENT ); ++i ) {
            const Game::HotKeyEvent eventId = static_cast<Game::HotKeyEvent>( i );
            out << i << '\t' << static_cast<int>( Game::getHotKeyForEvent( eventId ) ) << '\t'
                << Game::getHotKeyNameByEventId( eventId ) << '\t' << Game::getHotKeyEventNameByEventId( eventId )
                << '\n';
        }

        // Category names as written into the file (the reference returns the untranslated msgid).
        out << "[categories]\n";
        for ( int c = 0; c <= static_cast<int>( Game::HotKeyCategory::EDITOR ); ++c ) {
            out << Translation::getNonTranslated( Game::getHotKeyCategoryName( static_cast<Game::HotKeyCategory>( c ) ) ) << '\n';
        }

        // The text of the default hotkey file (getHotKeyFileContent).
        out << "[file]\n";
        appendHotKeyFileSnapshot( out );

        // getAllHotKeyEvents: Price of Loyalty is not supported in the probe, so EDITOR events are skipped.
        out << "[enabled]\n";
        for ( const auto & [eventId, category] : Game::getAllHotKeyEvents() ) {
            out << static_cast<int>( eventId ) << '\t' << static_cast<int>( category ) << '\n';
        }

        Settings & conf = Settings::Get();
        Game::HotKeysLoad( overrideFile );
        out << "[after-load]\n";
        out << "fullscreen=" << static_cast<int>( Game::getHotKeyForEvent( Game::HotKeyEvent::GLOBAL_TOGGLE_FULLSCREEN ) ) << '\n';
        out << "fullscreenName=" << Game::getHotKeyNameByEventId( Game::HotKeyEvent::GLOBAL_TOGGLE_FULLSCREEN ) << '\n';
        out << "newgame=" << static_cast<int>( Game::getHotKeyForEvent( Game::HotKeyEvent::MAIN_MENU_NEW_GAME ) ) << '\n';
        out << "quit=" << static_cast<int>( Game::getHotKeyForEvent( Game::HotKeyEvent::GLOBAL_APP_QUIT ) ) << '\n';
        out << "credits=" << static_cast<int>( Game::getHotKeyForEvent( Game::HotKeyEvent::MAIN_MENU_CREDITS ) ) << '\n';
        out << "creditsName=" << Game::getHotKeyNameByEventId( Game::HotKeyEvent::MAIN_MENU_CREDITS ) << '\n';
        out << "file:\n";
        appendHotKeyFileSnapshot( out );

        // Restore the default table.
        Game::HotKeysLoad( tempDir + "/missing.key" );
        out << "restored=" << static_cast<int>( Game::getHotKeyForEvent( Game::HotKeyEvent::GLOBAL_TOGGLE_FULLSCREEN ) ) << '\n';

        // Settings: the default configuration file and a parsed one.
        out << "[defaults]\n";
        appendSettingsState( out, conf );

        const std::string settingsFile = tempDir + "/fheroes2.cfg";
        writeTextFile( settingsFile,
                       "lang = ru\n"
                       "music = expansion\n"
                       "sound volume = 3\n"
                       "music volume = 11\n"
                       "ai speed = 2\n"
                       "heroes speed = 0\n"
                       "scroll speed = 9\n"
                       "battle speed = 7\n"
                       "map smooth scrolling = off\n"
                       "battle grid = off\n"
                       "battle shadow movement = off\n"
                       "battle shadow cursor = off\n"
                       "highlight movement area = on\n"
                       "battle show damage = on\n"
                       "battle show hit points bar = on\n"
                       "auto resolve battles = off\n"
                       "auto spell casting = on\n"
                       "battle turn order = on\n"
                       "interface type = evil\n"
                       "hide interface = on\n"
                       "radar window position = [ 12, -34 ]\n"
                       "buttons window position = [ 1, 2 ]\n"
                       "icons window position = [ 3, 4 ]\n"
                       "status window position = [ 5, 6 ]\n"
                       "videomode = 1280 x 720 : 2560 x 1440\n"
                       "game window position = [ 100, 200 ]\n"
                       "fullscreen = on\n"
                       "controller pointer speed = 150\n"
                       "first time game run = off\n"
                       "v-sync = on\n"
                       "text support mode = on\n"
                       "monochrome cursor = on\n"
                       "3d audio = on\n"
                       "system info = on\n"
                       "auto save at the beginning of the turn = on\n"
                       "cursor soft rendering = on\n"
                       "screen scaling type = nearest\n"
                       "editor animation = off\n"
                       "editor passability = on\n"
                       "save file sorting = date\n"
                       "army estimation view type = numeric\n" );
        const bool readOk = conf.Read( settingsFile );
        out << "[read]\n" << ( readOk ? "true" : "false" ) << '\n';
        appendSettingsState( out, conf );
        out << "[options-string]\n" << conf.getOptionsString();

        // Legacy and alternative formats: "use evil interface", "battle turn order = bottom",
        // old and abbreviated videomode formats.
        writeTextFile( settingsFile,
                       "use evil interface = on\n"
                       "battle turn order = bottom\n"
                       "videomode = 800 x 600 x 2\n"
                       "sound volume = abc\n"
                       "interface type = good\n" );
        conf.Read( settingsFile );
        out << "[alt]\n"
            << "evil=" << ( conf.isEvilInterfaceEnabled() ? 1 : 0 ) << '\n'
            << "turnOrder=" << static_cast<int>( conf.getBattleTurnOrderState() ) << '\n'
            << "video=" << conf.currentResolutionInfo().gameWidth << 'x' << conf.currentResolutionInfo().gameHeight << ':'
            << conf.currentResolutionInfo().screenWidth << 'x' << conf.currentResolutionInfo().screenHeight << '\n'
            << "sound=" << conf.SoundVolume() << '\n';

        writeTextFile( settingsFile, "interface type = dynamic\nvideomode = 1024 x 768\nturn order = x\nbattle turn order = off\n" );
        conf.Read( settingsFile );
        out << "dynamic=" << ( conf.isEvilInterfaceEnabled() ? 1 : 0 ) << '\t' << static_cast<int>( conf.getInterfaceType() ) << '\n';
        out << "shortVideo=" << conf.currentResolutionInfo().gameWidth << 'x' << conf.currentResolutionInfo().gameHeight << ':'
            << conf.currentResolutionInfo().screenWidth << 'x' << conf.currentResolutionInfo().screenHeight << '\n';

        // Interface type cycling and the Price of Loyalty music fallback.
        conf.setInterfaceType( InterfaceType::DYNAMIC );
        conf.switchToNextInterfaceType();
        out << "next1=" << static_cast<int>( conf.getInterfaceType() ) << '\n';
        conf.switchToNextInterfaceType();
        out << "next2=" << static_cast<int>( conf.getInterfaceType() ) << '\n';
        conf.switchToNextInterfaceType();
        out << "next3=" << static_cast<int>( conf.getInterfaceType() ) << '\n';
        conf.SetMusicType( MusicSource::MUSIC_MIDI_EXPANSION );
        conf.EnablePriceOfLoyaltySupport( true );
        out << "pol=" << ( conf.isPriceOfLoyaltySupported() ? 1 : 0 ) << '\t' << static_cast<int>( conf.MusicType() ) << '\n';
        conf.EnablePriceOfLoyaltySupport( false );
        out << "noPol=" << static_cast<int>( conf.MusicType() ) << '\t' << ( conf.MusicMIDI() ? 1 : 0 ) << '\n';

        writeTextFile( outputDir + "/hotkeys.txt", out.str() );
        return 0;
    }
}

int main( int argc, char ** argv )
{
    if ( argc < 4 ) {
        printUsage();
        return 2;
    }

    fh2probe::setProbeExecutablePath( argv[0] );

    const std::string command = argv[1];
    const std::string archivePath = argv[2];

    fheroes2::AGGFile agg;
    if ( !agg.open( archivePath ) ) {
        std::cerr << "error: unable to open '" << archivePath << "'.\n";
        return 1;
    }

    const std::vector<uint8_t> palette = agg.read( "KB.PAL" );
    if ( palette.size() != fheroes2::paletteSizeBytes ) {
        std::cerr << "error: 'KB.PAL' is missing from '" << archivePath << "'.\n";
        return 1;
    }

    fheroes2::setGamePalette( palette );

    // The effects command only needs the palette of the archive, so it has no entry name.
    if ( command == "effects" ) {
        return exportEffects( argv[3] );
    }

    // The window command renders dialogs, so it needs the archive but no entry name either.
    if ( command == "window" ) {
        return exportWindow( agg, argv[3] );
    }

    // The menu command needs the archive path to locate the expansion archive next to it.
    if ( command == "menu" ) {
        return exportMenu( agg, archivePath, argv[3] );
    }

    // The dialog command renders the fheroes2 dialog widgets (Text, Button, ButtonGroup,
    // StandardWindow, showMessage text layout); it also needs the expansion archive path.
    if ( command == "dialog" ) {
        return exportDialog( agg, archivePath, argv[3] );
    }

    // The hotkeys command dumps the hotkey table/file handling of game_hotkeys.cpp and the
    // configuration file handling of settings.cpp / tinyconfig.cpp as text.
    if ( command == "hotkeys" ) {
        return exportHotKeys( argv[3] );
    }

    // The options command draws the settings dialog option rows of ui_option_item.cpp.
    if ( command == "options" ) {
        return exportOptions( agg, archivePath, argv[3] );
    }

    // The settings configurations window (dialog_game_settings.cpp showConfigurationWindow).
    if ( command == "settings" ) {
        return exportSettings( agg, archivePath, argv[3] );
    }

    // The settings list dialogs (dialog_language_selection.cpp / dialog_resolution.cpp /
    // dialog_hotkeys.cpp).
    if ( command == "dialogs" ) {
        return exportDialogs( agg, archivePath, argv[3] );
    }

    // The scenario map list (maps_fileinfo.cpp getAllMapFileInfos / readMP2Map).
    if ( command == "maps" ) {
        return exportMaps( archivePath, argv[3] );
    }

    // The scenario selection dialog (dialog_selectscenario.cpp ScenarioListBox / SelectScenario).
    if ( command == "scenario" ) {
        return exportScenario( agg, archivePath, argv[3] );
    }

    // The New Game flow frames (game_newgame.cpp NewGame, game_scenarioinfo.cpp ChooseNewMap).
    if ( command == "newgame" ) {
        return exportNewGame( agg, archivePath, argv[3] );
    }


    if ( argc < 5 ) {
        printUsage();
        return 2;
    }

    const std::string entryName = argv[3];
    const std::string outputDir = argv[4];
    const uint8_t background = ( argc > 5 ) ? static_cast<uint8_t>( std::atoi( argv[5] ) ) : 23;

    if ( command == "icn" ) {
        return exportIcn( agg, entryName, outputDir, background );
    }

    if ( command == "til" ) {
        return exportTil( agg, entryName, outputDir );
    }

    if ( command == "cursor" ) {
        return exportCursor( agg, entryName, outputDir, background );
    }

    std::cerr << "error: unknown command '" << command << "'.\n";
    printUsage();
    return 2;
}
