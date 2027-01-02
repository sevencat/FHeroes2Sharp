using FHeroes2.Assets.Localization;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Difficulty::DifficultyLevel</c> (<c>src/fheroes2/game/difficulty.h:31-40</c>). The values match
/// the map format.
/// </summary>
public enum DifficultyLevel
{
    EASY = 0,
    NORMAL = 1,
    HARD = 2,
    EXPERT = 3,
    IMPOSSIBLE = 4,
}

/// <summary><c>Difficulty::</c> text helpers (<c>src/fheroes2/game/difficulty.cpp:39-57</c>).</summary>
public static class Difficulty
{
    /// <summary>
    /// <c>Difficulty::String( difficulty )</c> (difficulty.cpp:39-57). <paramref name="text"/> is the
    /// catalog of the <c>_()</c> calls (the reference uses the global translation state, which is
    /// <see cref="Settings.Text"/> in the port).
    /// </summary>
    public static string String(int difficulty, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return difficulty switch
        {
            (int)DifficultyLevel.EASY => text.GetText("difficulty|Easy"),
            (int)DifficultyLevel.NORMAL => text.GetText("difficulty|Normal"),
            (int)DifficultyLevel.HARD => text.GetText("difficulty|Hard"),
            (int)DifficultyLevel.EXPERT => text.GetText("difficulty|Expert"),
            (int)DifficultyLevel.IMPOSSIBLE => text.GetText("difficulty|Impossible"),
            _ => "Unknown",
        };
    }

    /// <summary><c>Difficulty::getResourceIncomeBonusForAI( const int difficulty, const Kingdom &amp; kingdom )</c> (difficulty.cpp:59-172).</summary>
    public static Funds GetResourceIncomeBonusForAI(int difficulty, Kingdom kingdom)
    {
        static Funds GetIncomeFromSetsOfResourceMines(int resourceTypes, uint numOfSets)
        {
            Funds result = new();
            Resource.ForEach(resourceTypes, res => result += ProfitConditions.FromMine(res));
            return result * numOfSets;
        }

        Funds GetBonusForCastles()
        {
            Funds result = new();
            IReadOnlyList<Castle> kingdomCastles = kingdom.GetCastles();
            PlayerColor kingdomColor = kingdom.GetColor();

            bool kingdomHasMarketplace = false;
            foreach (Castle castle in kingdomCastles)
            {
                if (castle.IsBuild(BuildingType.BUILD_MARKETPLACE))
                {
                    kingdomHasMarketplace = true;
                    break;
                }
            }

            // Additional rare resources for hiring units from higher-level dwellings can only be provided if the kingdom already has some source of those resources - either through trade or through mining.
            bool DoesKingdomHaveResourceSource(int resourceType) =>
                kingdomHasMarketplace || World.Get().CountCapturedMines(resourceType, kingdomColor) > 0;

            foreach (Castle castle in kingdomCastles)
            {
                // AI at higher difficulty levels should be able to fully redeem the weekly unit growth in its castles
                result += ProfitConditions.FromMine(Resource.GOLD);

                // Provide additional resources only if there are higher-level dwellings in the castle to avoid distortions in the castle's development rate.
                if (!castle.IsBuild(BuildingType.DWELLING_MONSTER6) || !castle.IsBuild(BuildingType.BUILD_WELL))
                {
                    continue;
                }

                int race = castle.GetRace();
                switch (race)
                {
                    case Race.KNGT:
                    case Race.NECR:
                        // Rare resources are not required to hire maximum-level units in these castles
                        break;
                    case Race.BARB:
                        if (DoesKingdomHaveResourceSource(Resource.CRYSTAL))
                        {
                            result += ProfitConditions.FromMine(Resource.CRYSTAL);
                        }

                        break;
                    case Race.SORC:
                        if (DoesKingdomHaveResourceSource(Resource.MERCURY))
                        {
                            result += ProfitConditions.FromMine(Resource.MERCURY);
                        }

                        break;
                    case Race.WRLK:
                        if (DoesKingdomHaveResourceSource(Resource.SULFUR))
                        {
                            result += ProfitConditions.FromMine(Resource.SULFUR);
                        }

                        // The maximum level units in this castle are more expensive than in others.
                        if (castle.IsBuild(BuildingType.DWELLING_UPGRADE7))
                        {
                            result += ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, race) * 3;
                        }
                        else if (castle.IsBuild(BuildingType.DWELLING_UPGRADE6))
                        {
                            result += ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, race) * 2;
                        }
                        else
                        {
                            result += ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, race);
                        }

                        break;
                    case Race.WZRD:
                        if (DoesKingdomHaveResourceSource(Resource.GEMS))
                        {
                            result += ProfitConditions.FromMine(Resource.GEMS);
                        }

                        // The maximum level units in this castle are more expensive than in others
                        if (castle.IsBuild(BuildingType.DWELLING_UPGRADE6))
                        {
                            result += ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, race) * 3;
                        }
                        else
                        {
                            result += ProfitConditions.FromBuilding(BuildingType.BUILD_STATUE, race);
                        }

                        break;
                    default:
                        break;
                }
            }

            return result;
        }

        switch (difficulty)
        {
            case (int)DifficultyLevel.HARD:
                return GetIncomeFromSetsOfResourceMines(Resource.GOLD, 1) / 2;
            case (int)DifficultyLevel.EXPERT:
                return GetIncomeFromSetsOfResourceMines(Resource.GOLD, 1) + (GetBonusForCastles() / 2);
            case (int)DifficultyLevel.IMPOSSIBLE:
                return (GetIncomeFromSetsOfResourceMines(Resource.GOLD, 1) * 3 / 2) + GetBonusForCastles();
            default:
                break;
        }

        return new Funds();
    }

    /// <summary><c>Difficulty::getGoldIncomeBonusForAI( const int difficulty )</c> (difficulty.cpp:174-185).</summary>
    public static double GetGoldIncomeBonusForAI(int difficulty) => difficulty switch
    {
        // It is deduction from the income.
        (int)DifficultyLevel.EASY => -0.25,
        _ => 0,
    };

    /// <summary><c>Difficulty::GetDimensionDoorLimitForAI</c> (difficulty.cpp:204-219).</summary>
    public static uint GetDimensionDoorLimitForAI(int difficulty) => difficulty switch
    {
        (int)DifficultyLevel.EASY => 1,
        (int)DifficultyLevel.NORMAL => 2,
        (int)DifficultyLevel.HARD => 3,
        _ => uint.MaxValue,
    };
}
