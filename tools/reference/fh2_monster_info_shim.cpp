// --- Monster info probe shims -----------------------------------------------------------------
// monster_info.cpp is linked as a whole, but only getMonsterData() / getMonsterBaseStrength()
// matter for the dump. The description / spell resistance functions (monster_info.cpp:611-949)
// reference symbols from spell.cpp, speed.cpp, race.cpp, resource.cpp and translations.cpp,
// which are not linked. None of these functions is called by the dump, so faithful stubs
// returning neutral values are enough.

#include <cstdint>
#include <string>
#include <string_view>

#include "artifact.h"
#include "race.h"
#include "resource.h"
#include "skill.h"
#include "speed.h"
#include "spell.h"
#include "translations.h"

namespace Translation
{
    const char * gettext( const char * str )
    {
        return str;
    }
}

void StringReplace( std::string & /* str */, const char * /* what */, const std::string_view /* with */ )
{
    // Not used by the dump.
}

const char * Race::String( int /* race */ )
{
    return "UNKNOWN";
}

const char * Speed::String( const uint32_t /* speed */ )
{
    return "UNKNOWN";
}

std::string Funds::String() const
{
    return {};
}

namespace
{
    // spell.cpp:418-460 (Damage / isMindInfluence / isAliveOnly / isUndeadOnly / isApplyToEnemies).
    // Only called by getSpellResistance / getMonsterPropertiesDescription which the dump never
    // calls; the port of Spell (M4.2e) defines these in C# and is verified against spell.cpp.
    bool shimSpellIsUnusedFlag( const int /* id */ )
    {
        return false;
    }
}

uint32_t Spell::Damage() const
{
    return 0;
}

bool Spell::isMindInfluence() const
{
    return shimSpellIsUnusedFlag( id );
}

bool Spell::isAliveOnly() const
{
    return shimSpellIsUnusedFlag( id );
}

bool Spell::isUndeadOnly() const
{
    return shimSpellIsUnusedFlag( id );
}

bool Spell::isApplyToEnemies() const
{
    return shimSpellIsUnusedFlag( id );
}

const char * Spell::GetName() const
{
    return "UNKNOWN";
}
