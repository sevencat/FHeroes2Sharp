// fh2_monster_info_dump: prints fheroes2::getMonsterData() for every monster id using the real
// monster_info.cpp (the whole file is self-contained in the reference source). The C# port
// (MonsterData.cs) is compared against this output.
//
// M82 sounds and MonsterData's unused fields are not printed; only the battle stats that take
// part in Monster::GetMonsterStrength / Monster::GetAttack / Monster::GetDefense / isArchers
// are dumped:
//   id attack defense damageMin damageMax hp speed shots monsterBaseStrength

#include <cstdio>

#include "monster.h"
#include "monster_info.h"
#include "tools.h"

int main( int argc, char ** argv )
{
    if ( argc < 2 ) {
        std::fprintf( stderr, "usage: fh2_monster_info_dump <out.txt>\n" );
        return 1;
    }

    FILE * out = std::fopen( argv[1], "wb" );
    if ( out == nullptr ) {
        std::fprintf( stderr, "cannot open %s\n", argv[1] );
        return 1;
    }

    for ( int id = 0; id < Monster::MONSTER_COUNT; ++id ) {
        const fheroes2::MonsterBattleStats & bs = fheroes2::getMonsterData( id ).battleStats;
        std::fprintf( out, "%d %u %u %u %u %u %u %u %.17g\n", id, bs.attack, bs.defense, bs.damageMin, bs.damageMax, bs.hp, bs.speed, bs.shots,
                      bs.monsterBaseStrength );
    }

    std::fclose( out );
    return 0;
}
