// --- Hotkey / settings probe hooks -----------------------------------------------------------
// Extracted verbatim from src/engine/localevent.cpp:604-847 (EventEngine::getSDLKey) and
// src/engine/localevent.cpp:557-568 (EventEngine::getKeyName) with the same bodies, so that the
// hotkey and settings sources compiled by fh2_reference use the real key names without linking
// the whole event engine (localevent.cpp needs SDL video, audio and the event loop).
#include <SDL_keyboard.h>
#include <SDL_keycode.h>
#include <SDL_mouse.h>

#include <cassert>
#include <cstdint>

#include "localevent.h"
#include "screen.h"

namespace fh2probe
{
    static int getSDLKey( const fheroes2::Key key );

    struct KeyProbeEngine
    {
        static const char * GetKeyName( const fheroes2::Key key );
        static int GetSDLKey( const fheroes2::Key key );
    };
}

namespace fh2probe
{
        static const char * getKeyName( const fheroes2::Key key )
        {
            if ( key == fheroes2::Key::KEY_MOUSE_BUTTON_BACKWARD ) {
                return "Mouse Backward";
            }

            if ( key == fheroes2::Key::KEY_MOUSE_BUTTON_FORWARD ) {
                return "Mouse Forward";
            }

            return SDL_GetKeyName( static_cast<SDL_Keycode>( getSDLKey( key ) ) );
        }

        static int getSDLKey( const fheroes2::Key key )
        {
            switch ( key ) {
            case fheroes2::Key::NONE:
            case fheroes2::Key::LAST_KEY:
                return SDLK_UNKNOWN;
            case fheroes2::Key::KEY_BACKSPACE:
                return SDLK_BACKSPACE;
            case fheroes2::Key::KEY_ENTER:
                return SDLK_RETURN;
            case fheroes2::Key::KEY_ESCAPE:
                return SDLK_ESCAPE;
            case fheroes2::Key::KEY_SPACE:
                return SDLK_SPACE;
            case fheroes2::Key::KEY_EXCLAIM:
                return SDLK_EXCLAIM;
            case fheroes2::Key::KEY_DOUBLE_QUOTE:
                return SDLK_QUOTEDBL;
            case fheroes2::Key::KEY_HASH:
                return SDLK_HASH;
            case fheroes2::Key::KEY_DOLLAR:
                return SDLK_DOLLAR;
            case fheroes2::Key::KEY_AMPERSAND:
                return SDLK_AMPERSAND;
            case fheroes2::Key::KEY_QUOTE:
                return SDLK_QUOTE;
            case fheroes2::Key::KEY_BACKQUOTE:
                return SDLK_BACKQUOTE;
            case fheroes2::Key::KEY_LEFT_PARENTHESIS:
                return SDLK_LEFTPAREN;
            case fheroes2::Key::KEY_RIGHT_PARENTHESIS:
                return SDLK_RIGHTPAREN;
            case fheroes2::Key::KEY_ASTERISK:
                return SDLK_ASTERISK;
            case fheroes2::Key::KEY_PLUS:
                return SDLK_PLUS;
            case fheroes2::Key::KEY_COMMA:
                return SDLK_COMMA;
            case fheroes2::Key::KEY_MINUS:
                return SDLK_MINUS;
            case fheroes2::Key::KEY_PERIOD:
                return SDLK_PERIOD;
            case fheroes2::Key::KEY_SLASH:
                return SDLK_SLASH;
            case fheroes2::Key::KEY_COLON:
                return SDLK_COLON;
            case fheroes2::Key::KEY_SEMICOLON:
                return SDLK_SEMICOLON;
            case fheroes2::Key::KEY_LESS:
                return SDLK_LESS;
            case fheroes2::Key::KEY_EQUALS:
                return SDLK_EQUALS;
            case fheroes2::Key::KEY_GREATER:
                return SDLK_GREATER;
            case fheroes2::Key::KEY_QUESTION:
                return SDLK_QUESTION;
            case fheroes2::Key::KEY_AT:
                return SDLK_AT;
            case fheroes2::Key::KEY_LEFT_BRACKET:
                return SDLK_LEFTBRACKET;
            case fheroes2::Key::KEY_BACKSLASH:
                return SDLK_BACKSLASH;
            case fheroes2::Key::KEY_RIGHT_BRACKET:
                return SDLK_RIGHTBRACKET;
            case fheroes2::Key::KEY_CARET:
                return SDLK_CARET;
            case fheroes2::Key::KEY_UNDERSCORE:
                return SDLK_UNDERSCORE;
            case fheroes2::Key::KEY_LEFT_ALT:
                return SDLK_LALT;
            case fheroes2::Key::KEY_RIGHT_ALT:
                return SDLK_RALT;
            case fheroes2::Key::KEY_LEFT_CONTROL:
                return SDLK_LCTRL;
            case fheroes2::Key::KEY_RIGHT_CONTROL:
                return SDLK_RCTRL;
            case fheroes2::Key::KEY_LEFT_SHIFT:
                return SDLK_LSHIFT;
            case fheroes2::Key::KEY_RIGHT_SHIFT:
                return SDLK_RSHIFT;
            case fheroes2::Key::KEY_TAB:
                return SDLK_TAB;
            case fheroes2::Key::KEY_DELETE:
                return SDLK_DELETE;
            case fheroes2::Key::KEY_PAGE_UP:
                return SDLK_PAGEUP;
            case fheroes2::Key::KEY_PAGE_DOWN:
                return SDLK_PAGEDOWN;
            case fheroes2::Key::KEY_F1:
                return SDLK_F1;
            case fheroes2::Key::KEY_F2:
                return SDLK_F2;
            case fheroes2::Key::KEY_F3:
                return SDLK_F3;
            case fheroes2::Key::KEY_F4:
                return SDLK_F4;
            case fheroes2::Key::KEY_F5:
                return SDLK_F5;
            case fheroes2::Key::KEY_F6:
                return SDLK_F6;
            case fheroes2::Key::KEY_F7:
                return SDLK_F7;
            case fheroes2::Key::KEY_F8:
                return SDLK_F8;
            case fheroes2::Key::KEY_F9:
                return SDLK_F9;
            case fheroes2::Key::KEY_F10:
                return SDLK_F10;
            case fheroes2::Key::KEY_F11:
                return SDLK_F11;
            case fheroes2::Key::KEY_F12:
                return SDLK_F12;
            case fheroes2::Key::KEY_LEFT:
                return SDLK_LEFT;
            case fheroes2::Key::KEY_RIGHT:
                return SDLK_RIGHT;
            case fheroes2::Key::KEY_UP:
                return SDLK_UP;
            case fheroes2::Key::KEY_DOWN:
                return SDLK_DOWN;
            case fheroes2::Key::KEY_0:
                return SDLK_0;
            case fheroes2::Key::KEY_1:
                return SDLK_1;
            case fheroes2::Key::KEY_2:
                return SDLK_2;
            case fheroes2::Key::KEY_3:
                return SDLK_3;
            case fheroes2::Key::KEY_4:
                return SDLK_4;
            case fheroes2::Key::KEY_5:
                return SDLK_5;
            case fheroes2::Key::KEY_6:
                return SDLK_6;
            case fheroes2::Key::KEY_7:
                return SDLK_7;
            case fheroes2::Key::KEY_8:
                return SDLK_8;
            case fheroes2::Key::KEY_9:
                return SDLK_9;
            case fheroes2::Key::KEY_A:
                return SDLK_a;
            case fheroes2::Key::KEY_B:
                return SDLK_b;
            case fheroes2::Key::KEY_C:
                return SDLK_c;
            case fheroes2::Key::KEY_D:
                return SDLK_d;
            case fheroes2::Key::KEY_E:
                return SDLK_e;
            case fheroes2::Key::KEY_F:
                return SDLK_f;
            case fheroes2::Key::KEY_G:
                return SDLK_g;
            case fheroes2::Key::KEY_H:
                return SDLK_h;
            case fheroes2::Key::KEY_I:
                return SDLK_i;
            case fheroes2::Key::KEY_J:
                return SDLK_j;
            case fheroes2::Key::KEY_K:
                return SDLK_k;
            case fheroes2::Key::KEY_L:
                return SDLK_l;
            case fheroes2::Key::KEY_M:
                return SDLK_m;
            case fheroes2::Key::KEY_N:
                return SDLK_n;
            case fheroes2::Key::KEY_O:
                return SDLK_o;
            case fheroes2::Key::KEY_P:
                return SDLK_p;
            case fheroes2::Key::KEY_Q:
                return SDLK_q;
            case fheroes2::Key::KEY_R:
                return SDLK_r;
            case fheroes2::Key::KEY_S:
                return SDLK_s;
            case fheroes2::Key::KEY_T:
                return SDLK_t;
            case fheroes2::Key::KEY_U:
                return SDLK_u;
            case fheroes2::Key::KEY_V:
                return SDLK_v;
            case fheroes2::Key::KEY_W:
                return SDLK_w;
            case fheroes2::Key::KEY_X:
                return SDLK_x;
            case fheroes2::Key::KEY_Y:
                return SDLK_y;
            case fheroes2::Key::KEY_Z:
                return SDLK_z;
            case fheroes2::Key::KEY_PRINT:
                return SDLK_PRINTSCREEN;
            case fheroes2::Key::KEY_KP_0:
                return SDLK_KP_0;
            case fheroes2::Key::KEY_KP_1:
                return SDLK_KP_1;
            case fheroes2::Key::KEY_KP_2:
                return SDLK_KP_2;
            case fheroes2::Key::KEY_KP_3:
                return SDLK_KP_3;
            case fheroes2::Key::KEY_KP_4:
                return SDLK_KP_4;
            case fheroes2::Key::KEY_KP_5:
                return SDLK_KP_5;
            case fheroes2::Key::KEY_KP_6:
                return SDLK_KP_6;
            case fheroes2::Key::KEY_KP_7:
                return SDLK_KP_7;
            case fheroes2::Key::KEY_KP_8:
                return SDLK_KP_8;
            case fheroes2::Key::KEY_KP_9:
                return SDLK_KP_9;
            case fheroes2::Key::KEY_KP_PERIOD:
                return SDLK_KP_PERIOD;
            case fheroes2::Key::KEY_KP_DIVIDE:
                return SDLK_KP_DIVIDE;
            case fheroes2::Key::KEY_KP_MULTIPLY:
                return SDLK_KP_MULTIPLY;
            case fheroes2::Key::KEY_KP_MINUS:
                return SDLK_KP_MINUS;
            case fheroes2::Key::KEY_KP_PLUS:
                return SDLK_KP_PLUS;
            case fheroes2::Key::KEY_KP_ENTER:
                return SDLK_KP_ENTER;
            case fheroes2::Key::KEY_KP_EQUALS:
                return SDLK_KP_EQUALS;
            case fheroes2::Key::KEY_HOME:
                return SDLK_HOME;
            case fheroes2::Key::KEY_END:
                return SDLK_END;
            case fheroes2::Key::KEY_MOUSE_BUTTON_BACKWARD:
                return SDL_BUTTON_X1;
            case fheroes2::Key::KEY_MOUSE_BUTTON_FORWARD:
                return SDL_BUTTON_X2;
            default:
                // Did you add a new key? Add the logic above!
                assert( 0 );
                break;
            }

            return SDLK_UNKNOWN;
        }

    const char * KeyProbeEngine::GetKeyName( const fheroes2::Key key )
    {
        return getKeyName( key );
    }

    int KeyProbeEngine::GetSDLKey( const fheroes2::Key key )
    {
        return getSDLKey( key );
    }
}

namespace fheroes2
{
    const char * KeySymGetName( const Key key )
    {
        return fh2probe::KeyProbeEngine::GetKeyName( key );
    }
}
