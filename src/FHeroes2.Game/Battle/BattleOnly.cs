using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game.Battle;

/// <summary>
/// The <c>Battle::Only::ArmyUI</c> part (fheroes2 <c>src/fheroes2/battle/battle_only.h:66-80</c>,
/// <c>battle_only.cpp:830-857</c>): the morale / luck indicators, primary / secondary skill
/// bars, artifact bar and army bar of one side. The widget classes
/// (<c>MoraleIndicator</c>, <c>LuckIndicator</c>, <c>PrimarySkillsBar</c>,
/// <c>SecondarySkillsBar</c>, <c>ArtifactsBar</c>, <c>ArmyBar</c>) belong to the battle /
/// hero UI milestone (M5 / M8); this class tracks the widget state placeholders.
/// </summary>
public sealed class BattleOnlyArmyUI
{
    /// <summary>True when the hero widgets were created by <c>updateArmyUI</c> (battle_only.cpp:789-814).</summary>
    public bool HasHeroWidgets { get; internal set; }

    /// <summary>True when the monster <c>ArmyBar</c> was created for a non-hero army (battle_only.cpp:472-476).</summary>
    public bool HasArmyWidget { get; internal set; }

    /// <summary><c>ArmyUI::redraw</c> (battle_only.cpp:830-850): redraws every widget. TODO(M5/M8).</summary>
    public void Redraw(Core.Imaging.Sprite output)
    {
        _ = output;
        // TODO(M5/M8): morale->Redraw(), luck->Redraw(), primarySkill->Redraw( output ),
        // secondarySkill->Redraw( output ), artifact->Redraw( output ), army->Redraw( output ).
    }

    /// <summary><c>ArmyUI::resetForNewHero</c> (battle_only.cpp:852-862): redraws the indicator backgrounds and empties the widgets.</summary>
    public void ResetForNewHero()
    {
        // battle_only.cpp:854-859: morale/luck redrawOnlyBackground(); *this = {}.
        HasHeroWidgets = false;
        HasArmyWidget = false;
    }

    internal void Clear()
    {
        HasHeroWidgets = false;
        HasArmyWidget = false;
    }
}

/// <summary>
/// <c>Battle::Only::ArmyInfo</c> (fheroes2 <c>src/fheroes2/battle/battle_only.h:82-104</c>): the
/// state of one side of the Battle-Only setup dialog.
/// </summary>
public sealed class BattleOnlyArmyInfo
{
    public Heroes? Hero;

    public Player Player = new(PlayerColor.NONE);

    /// <summary><c>controlType</c> (battle_only.h:87): <c>CONTROL_HUMAN</c> or <c>CONTROL_AI</c>.</summary>
    public int ControlType = PlayerControl.Human;

    public Army Monster = new();

    /// <summary><c>Heroes heroBackup</c> (battle_only.h:93): the hero state saved before the battle.</summary>
    public Heroes? HeroBackup;

    public Army MonsterBackup = new();

    public bool IsHeroPresent;

    public BattleOnlyArmyUI Ui = new();

    public Rect PortraitRoi;

    public byte ArmyId;

    public bool NeedRedraw;

    /// <summary><c>ArmyInfo::reset()</c> (battle_only.cpp:864-872).</summary>
    public void Reset()
    {
        Ui = new BattleOnlyArmyUI();
        Hero = null;

        Monster.Reset();
        Monster.GetTroop(0).Set(Only.DefaultMonster);
    }
}

/// <summary>
/// <c>Battle::Only</c> (fheroes2 <c>src/fheroes2/battle/battle_only.h:41-127</c>,
/// <c>battle_only.cpp</c>): the Battle-Only setup state and the battle start. The interactive
/// dialog drawing / event loop of <c>Battle::Only::setup</c> (battle_only.cpp:300-672) lives in
/// <see cref="FHeroes2.UI.Dialogs.BattleOnlyDialog"/>.
/// </summary>
public sealed class Only
{
    // battle_only.cpp:89-117 layout constants.
    public static readonly PlayerColor[] SideColors = [PlayerColor.BLUE, PlayerColor.RED];
    public static readonly int[] MoraleAndLuckOffsetX = [34, 571];
    public static readonly int[] ArmyOffsetX = [36, 381];
    public static readonly Size TerrainIconSize = new(32, 32);
    public static readonly Rect[] PrimarySkillArea = [new(216, 51, 34, 133), new(389, 51, 34, 133)];
    public static readonly Rect[] SecondarySkillArea = [new(22, 199, 265, 34), new(353, 199, 265, 34)];
    public static readonly Rect[] ArtifactArea = [new(23, 347, 250, 70), new(367, 347, 250, 70)];

    /// <summary><c>defaultMonster</c> (battle_only.cpp:121): <c>Troop( Monster::PEASANT, 100 )</c>.</summary>
    public static Troop DefaultMonster => new(Monster.Peasant, 100);

    public static readonly Rect PrimarySkillTextRoi = new(262, 61, 115, 109);
    public static readonly Rect TitleTextRoi = new(72, 26, 496, 19);

    public const int DefendingHeroTypeCheckboxAreaX = 616;
    public const int DefendingHeroTypeCheckboxAreaY = 422;
    public const int DefendingHeroTypeCheckboxAreaWidth = 19;
    public const int DefendingHeroTypeCheckboxAreaHeight = 19;
    public const int DefendingHeroTypeNameMaxWidth = 342;

    public static readonly Rect[] HeroPortraitArea = [new(88, 66, 111, 105), new(440, 66, 111, 105)];
    public static readonly Rect[] HeroPortraitInternalArea = [new(93, 72, 101, 93), new(445, 72, 101, 93)];

    public static readonly Point ShadowOffset = new(-5, 5);

    internal readonly BattleOnlyArmyInfo[] ArmyInfo = [new BattleOnlyArmyInfo(), new BattleOnlyArmyInfo()];

    private bool _backupCompleted;
    private int _terrainType = Ground.UNKNOWN;
    private int _backupTerrainType = Ground.UNKNOWN;

    /// <summary><c>Battle::Only::Only()</c> (battle_only.cpp:264-282).</summary>
    public Only()
    {
        ArmyInfo[1].ArmyId = 1;

        foreach (BattleOnlyArmyInfo info in ArmyInfo)
        {
            info.Monster.GetTroop(0).Set(DefaultMonster);
            info.MonsterBackup.Assign(info.Monster);
        }

        ArmyInfo[0].ControlType = PlayerControl.Human;
        ArmyInfo[0].Player.SetControl(ArmyInfo[0].ControlType);
        ArmyInfo[0].Player.SetColor(SideColors[0]);

        ArmyInfo[1].ControlType = PlayerControl.AI;
        ArmyInfo[1].Player.SetControl(ArmyInfo[1].ControlType);
        ArmyInfo[1].Player.SetColor(SideColors[1]);
    }

    /// <summary>The current terrain selection, <c>_terrainType</c> (battle_only.h:114).</summary>
    public int Terrain => _terrainType;

    internal int BackupTerrainType => _backupTerrainType;

    public bool BackupCompleted => _backupCompleted;

    /// <summary><c>_terrainType</c> setter used by the dialog event loop (battle_only.cpp:546-556).</summary>
    internal void SetTerrain(int terrainType) => _terrainType = terrainType;

    /// <summary><c>_backupCompleted</c> setter used by the dialog logic.</summary>
    internal void SetBackupCompleted(bool value) => _backupCompleted = value;

    internal void SetBackupTerrainType(int terrainType) => _backupTerrainType = terrainType;

    /// <summary><c>getNextTerrain</c> (battle_only.cpp:187-220): the terrain after <paramref name="terrainType"/>.</summary>
    public static int GetNextTerrain(int terrainType) => terrainType switch
    {
        Ground.UNKNOWN => Ground.WATER,
        Ground.WATER => Ground.GRASS,
        Ground.GRASS => Ground.SNOW,
        Ground.SNOW => Ground.SWAMP,
        Ground.SWAMP => Ground.LAVA,
        Ground.LAVA => Ground.DESERT,
        Ground.DESERT => Ground.DIRT,
        Ground.DIRT => Ground.WASTELAND,
        Ground.WASTELAND => Ground.BEACH,
        Ground.BEACH => Ground.UNKNOWN,
        _ => LogAssert(terrainType, Ground.UNKNOWN),
    };

    /// <summary><c>getPrevTerrain</c> (battle_only.cpp:222-255): the terrain before <paramref name="terrainType"/>.</summary>
    public static int GetPrevTerrain(int terrainType) => terrainType switch
    {
        Ground.BEACH => Ground.WASTELAND,
        Ground.WASTELAND => Ground.DIRT,
        Ground.DIRT => Ground.DESERT,
        Ground.DESERT => Ground.LAVA,
        Ground.LAVA => Ground.SWAMP,
        Ground.SWAMP => Ground.SNOW,
        Ground.SNOW => Ground.GRASS,
        Ground.GRASS => Ground.WATER,
        Ground.WATER => Ground.UNKNOWN,
        Ground.UNKNOWN => Ground.BEACH,
        _ => LogAssert(terrainType, Ground.UNKNOWN),
    };

    private static int LogAssert(int terrainType, int fallback)
    {
        _ = terrainType;
        System.Diagnostics.Debug.Assert(false);
        return fallback;
    }

    /// <summary><c>Battle::Only::terrainType()</c> (battle_only.cpp:816-826): the selected terrain or a random one.</summary>
    public int TerrainType()
    {
        if (_terrainType == Ground.UNKNOWN)
        {
            int[] terrainTypes =
            [
                Ground.DESERT, Ground.SNOW, Ground.SWAMP, Ground.WASTELAND, Ground.BEACH,
                Ground.LAVA, Ground.DIRT, Ground.GRASS, Ground.WATER,
            ];

            return Core.Random.Rand.Get(terrainTypes);
        }

        return _terrainType;
    }

    /// <summary>
    /// <c>Battle::Only::StartBattle()</c> (battle_only.cpp:676-711): initializes the players and
    /// kingdoms, recruits the heroes and backs up the setup for the next dialog visit, then
    /// starts the battle. <c>Battle::Loader</c> belongs to the battle milestone (M8).
    /// </summary>
    public void StartBattle()
    {
        System.Diagnostics.Debug.Assert(ArmyInfo[0].Hero is not null);

        Settings conf = Settings.Get();

        conf.GetPlayers().Init((int)ArmyInfo[0].Player.Color | (int)ArmyInfo[1].Player.Color);
        World.Get().InitKingdoms();

        conf.SetCurrentColor(ArmyInfo[0].Player.Color);

        for (int idx = 0; idx < 2; ++idx)
        {
            BattleOnlyArmyInfo info = ArmyInfo[idx];

            Players.SetPlayerRace(info.Player.Color, info.Player.Race);
            Players.SetPlayerControl(info.Player.Color, info.Player.GetControl());
            info.ControlType = info.Player.GetControl();

            info.IsHeroPresent = info.Hero is not null;

            if (!info.IsHeroPresent)
            {
                info.MonsterBackup.Assign(info.Monster);
                continue;
            }

            Heroes hero = info.Hero!;
            hero.SetSpellPoints(hero.GetMaxSpellPoints());
            hero.Recruit(info.Player.Color, new Point(idx, idx));

            info.HeroBackup ??= new Heroes(Heroes.UNKNOWN, Race.NONE);
            CopyHero(hero, info.HeroBackup);

            info.Monster.Reset();
            info.Monster.GetTroop(0).Set(DefaultMonster);
            info.MonsterBackup.Assign(info.Monster);
        }

        _backupTerrainType = _terrainType;

        _backupCompleted = true;

        // battle_only.cpp:707-708: Battle::Loader( armyInfo[0].hero->GetArmy() or monster, ... ) belongs
        // to the battle engine milestone (M8).

        conf.SetCurrentColor(PlayerColor.NONE);
    }

    /// <summary><c>Battle::Only::reset()</c> (battle_only.cpp:713-719).</summary>
    public void Reset()
    {
        ArmyInfo[0].Reset();
        ArmyInfo[1].Reset();

        _terrainType = Ground.UNKNOWN;
    }

    /// <summary><c>Battle::Only::copyHero( const Heroes &amp; in, Heroes &amp; out )</c> (battle_only.cpp:770-786).</summary>
    public static void CopyHero(Heroes input, Heroes output)
    {
        output.CopyStateFrom(input);
        output.SetSpellPoints(output.GetMaxSpellPoints());
    }

    /// <summary>
    /// <c>Battle::Only::updateHero( ArmyInfo &amp; info, offset )</c> (battle_only.cpp:674-685).
    /// The hero widgets (<c>PrimarySkillsBar</c>, <c>ArmyBar</c>, ...) belong to M5/M8; the
    /// monster fallback state is reset the same way.
    /// </summary>
    public static void UpdateHero(BattleOnlyArmyInfo info)
    {
        info.Ui.ResetForNewHero();

        if (info.Hero is null)
        {
            return;
        }

        info.Monster.Reset();
        info.Monster.GetTroop(0).Set(DefaultMonster);

        // battle_only.cpp:683: updateArmyUI( info.ui, info.hero, offset, info.armyId ) creates the
        // morale / luck / skill / artifact / army bars (M5/M8).
        info.Ui.HasHeroWidgets = true;
    }
}
