using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Army::setFromTile</c> (fheroes2 <c>src/fheroes2/army/army.cpp:1040-1200</c>),
/// <c>Army::ArrangeForBattle</c> (army.cpp:1920-1983) and <c>Army::GetStrength</c> for a tile
/// army with the commander <c>nullptr</c> (army.cpp:1299-1341). The port covers the stacks
/// (monster / count) and the army colour needed by <c>Maps::isTileProtectionStrongerThan</c>
/// and the AI pathfinder (<c>isTileAccessibleForAIWithArmy</c> /
/// <c>isTileAvailableForWalkThroughForAIWithArmy</c>). Upgrading the middle stack
/// (<c>allowUpgrade</c>) and the campaign dragon-city count need the Troop upgrade table /
/// campaign layer (M5).
/// </summary>
public sealed class ArmyFromTile
{
    /// <summary><c>Army::maximumTroopCount</c> (army.h:164).</summary>
    public const int MaximumTroopCount = 5;

    private readonly Troop[] _troops = new Troop[MaximumTroopCount];
    private PlayerColor _color = PlayerColor.NONE;

    public ArmyFromTile()
    {
        for (int i = 0; i < MaximumTroopCount; ++i)
        {
            _troops[i] = new Troop();
        }
    }

    /// <summary><c>Army::GetColor</c> (army.cpp:1202-1206) without a commander: <c>_color</c>.</summary>
    public PlayerColor GetColor() => _color;

    public Troop this[int index] => _troops[index];

    public IReadOnlyList<Troop> Troops => _troops;

    /// <summary><c>Troops::Clean</c> (army.cpp:523-526).</summary>
    private void Clean()
    {
        foreach (Troop troop in _troops)
        {
            troop.Reset();
        }
    }

    /// <summary><c>Army::setFromTile</c> (army.cpp:1040-1200).</summary>
    public void SetFromTile(Tile tile)
    {
        Clean();

        bool isCaptureObject = Mp2.IsCaptureObject(tile.GetMainObjectType(false));
        _color = isCaptureObject ? MapsTilesHelper.GetColorFromTile(tile) : PlayerColor.NONE;

        switch (tile.GetMainObjectType(false))
        {
            case Mp2ObjectType.Pyramid:
                _troops[0].Set(Monster.VampireLord, 10);
                _troops[1].Set(Monster.RoyalMummy, 10);
                _troops[2].Set(Monster.RoyalMummy, 10);
                _troops[3].Set(Monster.RoyalMummy, 10);
                _troops[4].Set(Monster.VampireLord, 10);
                break;

            case Mp2ObjectType.Graveyard:
                _troops[0].Set(Monster.MutantZombie, 20);
                _troops[1].Set(Monster.MutantZombie, 20);
                _troops[2].Set(Monster.MutantZombie, 20);
                _troops[3].Set(Monster.MutantZombie, 20);
                _troops[4].Set(Monster.MutantZombie, 20);
                break;

            case Mp2ObjectType.Shipwreck:
            {
                uint count = 0;

                switch (MapsTilesHelper.GetShipwreckCaptureCondition(tile))
                {
                    case ShipwreckCaptureCondition.EMPTY:
                        // Shipwreck guardians were defeated.
                        return;
                    case ShipwreckCaptureCondition.FIGHT_10_GHOSTS_AND_GET_1000_GOLD:
                        count = 10;
                        break;
                    case ShipwreckCaptureCondition.FIGHT_15_GHOSTS_AND_GET_2000_GOLD:
                        count = 15;
                        break;
                    case ShipwreckCaptureCondition.FIGHT_25_GHOSTS_AND_GET_5000_GOLD:
                        count = 25;
                        break;
                    case ShipwreckCaptureCondition.FIGHT_50_GHOSTS_AND_GET_2000_GOLD_WITH_ARTIFACT:
                        count = 50;
                        break;
                    default:
                        System.Diagnostics.Debug.Assert(false);
                        break;
                }

                ArrangeForBattle(Monster.Ghost, count, tile.Index, false);
                break;
            }

            case Mp2ObjectType.DerelictShip:
                ArrangeForBattle(Monster.Skeleton, 200, tile.Index, false);
                break;

            case Mp2ObjectType.Artifact:
                switch (MapsTilesHelper.GetArtifactCaptureCondition(tile))
                {
                    case ArtifactCaptureCondition.FIGHT_50_ROGUES:
                        ArrangeForBattle(Monster.Rogue, 50, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_GENIE:
                        ArrangeForBattle(Monster.Genie, 1, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_PALADIN:
                        ArrangeForBattle(Monster.Paladin, 1, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_CYCLOPS:
                        ArrangeForBattle(Monster.Cyclops, 1, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_PHOENIX:
                        ArrangeForBattle(Monster.Phoenix, 1, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_GREEN_DRAGON:
                        ArrangeForBattle(Monster.GreenDragon, 1, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_TITAN:
                        ArrangeForBattle(Monster.Titan, 1, tile.Index, false);
                        break;
                    case ArtifactCaptureCondition.FIGHT_1_BONE_DRAGON:
                        ArrangeForBattle(Monster.BoneDragon, 1, tile.Index, false);
                        break;
                    default:
                        break;
                }

                break;

            case Mp2ObjectType.CityOfDead:
                _troops[0].Set(Monster.Zombie, 20);
                _troops[1].Set(Monster.VampireLord, 5);
                _troops[2].Set(Monster.PowerLich, 5);
                _troops[3].Set(Monster.VampireLord, 5);
                _troops[4].Set(Monster.Zombie, 20);
                break;

            case Mp2ObjectType.TrollBridge:
                _troops[0].Set(Monster.Troll, 4);
                _troops[1].Set(Monster.WarTroll, 4);
                _troops[2].Set(Monster.Troll, 4);
                _troops[3].Set(Monster.WarTroll, 4);
                _troops[4].Set(Monster.Troll, 4);
                break;

            case Mp2ObjectType.DragonCity:
            {
                // army.cpp:1151-1166: the CAPTURE_DRAGON_CITY campaign victory condition gives 2
                // dragons per stack; the campaign layer is ported in M9.
                uint monsterCount = 1;
                if (Settings.Get().IsCampaignGameType())
                {
                    // TODO(M9): Campaign::getCurrentScenarioVictoryCondition() == CAPTURE_DRAGON_CITY.
                }

                _troops[0].Set(Monster.GreenDragon, monsterCount);
                _troops[1].Set(Monster.GreenDragon, monsterCount);
                _troops[2].Set(Monster.GreenDragon, monsterCount);
                _troops[3].Set(Monster.RedDragon, monsterCount);
                _troops[4].Set(Monster.BlackDragon, monsterCount);
                break;
            }

            case Mp2ObjectType.DaemonCave:
                _troops[0].Set(Monster.EarthElement, 2);
                _troops[1].Set(Monster.EarthElement, 2);
                _troops[2].Set(Monster.EarthElement, 2);
                _troops[3].Set(Monster.EarthElement, 2);
                break;

            case Mp2ObjectType.Abyss:
                _troops[0].Set(Monster.WaterElement, 2);
                _troops[1].Set(Monster.WaterElement, 4);
                _troops[2].Set(Monster.WaterElement, 6);
                _troops[3].Set(Monster.WaterElement, 4);
                _troops[4].Set(Monster.WaterElement, 2);
                break;

            default:
                if (isCaptureObject)
                {
                    // army.cpp:1184-1190: the captured troop is stored in CapturedObject
                    // (world.h:120). Only the monster id placeholder is available until the
                    // Troop class is fully ported (M5).
                    CapturedObject captured = World.Get().GetCapturedObject(tile.Index);
                    if (captured.GetTroopMonsterId() != Monster.Unknown)
                    {
                        ArrangeForBattle(captured.GetTroopMonsterId(), 1, tile.Index, false);
                    }
                }
                else
                {
                    Troop troop = MapsTilesHelper.GetTroopFromTile(tile);
                    if (troop.IsValid())
                    {
                        ArrangeForBattle(troop.GetId(), troop.GetCount(), tile.Index, true);
                    }
                }

                break;
        }
    }

    /// <summary><c>Army::ArrangeForBattle( monster, monstersCount, stacksCount )</c> (army.cpp:1920-1949).</summary>
    public void ArrangeForBattle(int monsterId, uint monstersCount, uint stacksCount)
    {
        System.Diagnostics.Debug.Assert(stacksCount > 0 && stacksCount <= _troops.Length && _troops.Length == MaximumTroopCount);
        foreach (Troop troop in _troops)
        {
            System.Diagnostics.Debug.Assert(troop.IsEmpty());
        }

        uint stacks;
        for (stacks = stacksCount; stacks > 0; --stacks)
        {
            if (monstersCount / stacks > 0)
            {
                break;
            }
        }

        System.Diagnostics.Debug.Assert(stacks > 0);

        uint quotient = monstersCount / stacks;
        uint remainder = monstersCount % stacks;

        System.Diagnostics.Debug.Assert(quotient > 0);

        int shift = (int)((_troops.Length - stacksCount) / 2);

        for (uint i = 0; i < stacks; ++i)
        {
            _troops[i + shift].Set(monsterId, i < remainder ? quotient + 1 : quotient);
        }
    }

    /// <summary><c>Army::ArrangeForBattle( monster, monstersCount, tileIndex, allowUpgrade )</c> (army.cpp:1951-1983).</summary>
    public void ArrangeForBattle(int monsterId, uint monstersCount, int tileIndex, bool allowUpgrade)
    {
        uint stacksCount;
        MonsterInstance monster = new(monsterId);

        // Archers should always be divided into as many stacks as possible
        if (monster.IsArchers())
        {
            stacksCount = MaximumTroopCount;
        }
        else
        {
            uint seed = World.Get().GetMapSeed() + (uint)tileIndex;
            stacksCount = Core.Random.Rand.GetWithSeed(3, 5, seed);
        }

        ArrangeForBattle(monsterId, monstersCount, stacksCount);

        if (allowUpgrade)
        {
            System.Diagnostics.Debug.Assert(_troops.Length % 2 == 1);

            // An upgraded stack can be located only in the center; the upgrade table of the
            // monster (Monster::isAllowUpgrade / Troop::Upgrade) belongs to M5.
        }
    }

    /// <summary><c>Army::GetStrength</c> (army.cpp:1299-1341) with the commander <c>nullptr</c>.</summary>
    public double GetStrength() => ArmyStrength.GetStrength(_troops);
}
