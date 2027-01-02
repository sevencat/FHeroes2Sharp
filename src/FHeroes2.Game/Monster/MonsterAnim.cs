namespace FHeroes2.Game;

/// <summary>
/// <c>fheroes2::getMonsterAnimationSequence()</c> (fheroes2
/// <c>src/fheroes2/monster/monster_anim.cpp:31-39</c>, declared in monster_anim.h:75).
/// </summary>
public static class MonsterAnim
{
    /// <summary><c>monsterAnimationSequence</c> (monster_anim.cpp:31).</summary>
    private static readonly byte[] MonsterAnimationSequence = [0, 0, 1, 2, 1, 0, 0, 0, 3, 4, 5, 4, 3, 0, 0];

    /// <summary><c>getMonsterAnimationSequence()</c> (monster_anim.cpp:36-39).</summary>
    public static byte[] GetMonsterAnimationSequence() => MonsterAnimationSequence;
}
