// --- Object catalog probe shims -------------------------------------------------------------
// Symbols that the real map_object_info.cpp needs from artifact.cpp, which is not linked in the
// probe (Artifact is ported in M5). Only populateAdventureArtifacts depends on them:
//
//   populateAdventureArtifacts (map_object_info.cpp:3825-3873) uses
//     - Artifact::ARCANE_NECKLACE / MAGIC_BOOK / SPELL_SCROLL / ARTIFACT_COUNT as loop bounds
//       (enum values from resource/artifact.h:84,158,171,193);
//     - Artifact( artifactId ).Level() == Artifact::ART_TYPE_RESURRECTION for SPELL_SCROLL..
//       ARTIFACT_COUNT; in artifact.cpp:271-274 SCROLL_OF_THE_DEPTHS is the only artifact with
//       ART_TYPE_RESURRECTION (checked before the default ART_NONE), so the loop skips exactly
//       the Resurrection artifacts.
//   The Artifact constructor (artifact.cpp:95-107) reads the bonus table only for ADD_FREE_SPELL,
//   which does not affect the catalog.
//
// The shim mirrors artifact.cpp:165-283 faithfully: isUltimate / Level must match the real
// implementation; the probe output is compared against the C# port, and M4.2d re-verifies the
// ADVENTURE_ARTIFACTS group against the real Artifact once it is ported.

#include <cstdint>

#include "artifact.h"

namespace
{
    // artifact.cpp:113-130 isUltimate body (resource/artifact.h:71-193 enum values).
    bool shimIsUltimate( const int32_t id )
    {
        switch ( id ) {
        case Artifact::ULTIMATE_BOOK:
        case Artifact::ULTIMATE_SWORD:
        case Artifact::ULTIMATE_CLOAK:
        case Artifact::ULTIMATE_WAND:
        case Artifact::ULTIMATE_SHIELD:
        case Artifact::ULTIMATE_STAFF:
        case Artifact::ULTIMATE_CROWN:
        case Artifact::GOLDEN_GOOSE:
            return true;
        default:
            return false;
        }
    }
}

Artifact::Artifact( int32_t art )
    : id( art > UNKNOWN && art < ARTIFACT_COUNT ? art : UNKNOWN )
{
    // artifact.cpp:95-107: ADD_FREE_SPELL bonus lookup affects only extraInfo, not the catalog.
}

int Artifact::LoyaltyLevel() const
{
    // Not used by map_object_info.cpp.
    return ART_NONE;
}

bool Artifact::isUltimate() const
{
    return shimIsUltimate( id );
}

int Artifact::Level() const
{
    // artifact.cpp:165-283: the only case that returns ART_TYPE_RESURRECTION is
    // SCROLL_OF_THE_DEPTHS (lines 271-274); the Resurrection artifacts are excluded from the
    // Adventure Artifacts group until they are added (map_object_info.cpp:3872).
    return id == SCROLL_OF_THE_DEPTHS ? ART_TYPE_RESURRECTION : ART_NONE;
}
