using System.Globalization;
using System.Text;
using FHeroes2.Game;

namespace FHeroes2.AssetProbe;

/// <summary>
/// M4.4e comparison: prints the battle statistics and base strength of every monster
/// (<c>monster_info.cpp</c> <c>getMonsterData</c>) exactly like <c>fh2_monster_info_dump</c>:
/// <c>id attack defense damageMin damageMax hp speed shots monsterBaseStrength</c>
/// Usage: FHeroes2.AssetProbe monsterinfo &lt;out.txt&gt;
/// </summary>
internal static class MonsterInfoProbe
{
    public static int Run(string outPath)
    {
        StringBuilder outText = new();

        for (int id = 0; id < Monster.MonsterCount; ++id)
        {
            MonsterBattleStats stats = MonsterInfo.GetMonsterData(id).BattleStats;
            outText.Append(id.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.Attack.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.Defense.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.DamageMin.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.DamageMax.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.Hp.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.Speed.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.Shots.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(stats.MonsterBaseStrength.ToString("G17", CultureInfo.InvariantCulture)).Append('\n');
        }

        File.WriteAllText(outPath, outText.ToString(), Encoding.ASCII);
        return 0;
    }
}
