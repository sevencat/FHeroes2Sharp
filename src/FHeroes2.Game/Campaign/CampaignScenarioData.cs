using FHeroes2.Assets.Localization;
using FHeroes2.Game.Maps;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.Game.Campaign;

/// <summary><c>Campaign::CampaignID</c> (fheroes2 <c>src/fheroes2/campaign/campaign_scenariodata.h:35-43</c>).</summary>
public static class CampaignID
{
    public const int ROLAND_CAMPAIGN = 0;
    public const int ARCHIBALD_CAMPAIGN = 1;
    public const int PRICE_OF_LOYALTY_CAMPAIGN = 2;
    public const int DESCENDANTS_CAMPAIGN = 3;
    public const int WIZARDS_ISLE_CAMPAIGN = 4;
    public const int VOYAGE_HOME_CAMPAIGN = 5;
}

/// <summary><c>Campaign::ScenarioVictoryCondition</c> (campaign_scenariodata.h:45-51).</summary>
public enum ScenarioVictoryCondition
{
    STANDARD = 0,
    CAPTURE_DRAGON_CITY = 1,
    OBTAIN_ULTIMATE_CROWN = 2,
    OBTAIN_SPHERE_NEGATION = 3,
}

/// <summary><c>Campaign::ScenarioLossCondition</c> (campaign_scenariodata.h:53-57).</summary>
public enum ScenarioLossCondition
{
    STANDARD = 0,
    LOSE_ALL_SORCERESS_VILLAGES = 1,
}

/// <summary><c>Campaign::ScenarioInfoId</c> (campaign_scenariodata.h:59-86): the campaign + scenario pair.</summary>
public readonly struct ScenarioInfoId : IEquatable<ScenarioInfoId>
{
    public ScenarioInfoId(int campaignId = -1, int scenarioId = -1)
    {
        CampaignId = campaignId;
        ScenarioId = scenarioId;
    }

    public int CampaignId { get; }

    public int ScenarioId { get; }

    public bool Equals(ScenarioInfoId other) => CampaignId == other.CampaignId && ScenarioId == other.ScenarioId;

    public override bool Equals(object? obj) => obj is ScenarioInfoId other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(CampaignId, ScenarioId);

    public static bool operator ==(ScenarioInfoId left, ScenarioInfoId right) => left.Equals(right);

    public static bool operator !=(ScenarioInfoId left, ScenarioInfoId right) => !left.Equals(right);

    public override string ToString() => $"{CampaignId}:{ScenarioId}";
}

/// <summary>
/// <c>Campaign::ScenarioBonusData</c> (campaign_scenariodata.h:88-117,
/// campaign_scenariodata.cpp:625-759): the three bonus choices of a campaign scenario.
/// </summary>
public sealed class ScenarioBonusData
{
    // BonusType (campaign_scenariodata.h:91-101).
    public const int RESOURCES = 0;
    public const int ARTIFACT = 1;
    public const int TROOP = 2;
    public const int SPELL = 3;
    public const int STARTING_RACE = 4;
    public const int SKILL_PRIMARY = 5;
    public const int SKILL_SECONDARY = 6;
    public const int STARTING_RACE_AND_ARMY = 7;

    public int Type;
    public int SubType;
    public int Amount;
    public int ArtifactSpellId;

    /// <summary><c>ScenarioBonusData::ScenarioBonusData()</c> (campaign_scenariodata.cpp:625-630).</summary>
    public ScenarioBonusData()
    {
        ArtifactSpellId = Spell.NONE;
    }

    /// <summary><c>ScenarioBonusData( type, subType, amount )</c> (campaign_scenariodata.cpp:632-637).</summary>
    public ScenarioBonusData(int type, int subType, int amount)
    {
        Type = type;
        SubType = subType;
        Amount = amount;
        ArtifactSpellId = Spell.NONE;
    }

    /// <summary><c>ScenarioBonusData( type, subType, amount, spellId )</c> (campaign_scenariodata.cpp:639-644).</summary>
    public ScenarioBonusData(int type, int subType, int amount, int spellId)
    {
        Type = type;
        SubType = subType;
        Amount = amount;
        ArtifactSpellId = spellId;
    }

    /// <summary><c>ScenarioBonusData::getName()</c> (campaign_scenariodata.cpp:646-682).</summary>
    public string GetName(GameText? text = null)
    {
        text ??= Settings.Get().Text;
        string objectName;

        switch (Type)
        {
            case ARTIFACT:
                objectName = GetArtifactCampaignName(SubType, ArtifactSpellId, text);
                break;
            case RESOURCES:
                objectName = Amount.ToString() + " " + Resource.String(SubType, text);
                break;
            case TROOP:
                objectName = new MonsterInstance(SubType).GetPluralName((uint)Amount, text);
                break;
            case SPELL:
                objectName = GetSpellCampaignName(SubType, text);
                break;
            case STARTING_RACE:
            case STARTING_RACE_AND_ARMY:
                objectName = Race.String(SubType, text);
                break;
            case SKILL_PRIMARY:
                objectName = Skill.Primary.String(SubType, text);
                break;
            case SKILL_SECONDARY:
                objectName = GetSecondarySkillCampaignName(SubType, Amount, text);
                break;
            default:
                objectName = string.Empty;
                break;
        }

        // campaign_scenariodata.cpp:678-681: only artifacts, troops and primary skills get the
        // amount prefix, and only when it is greater than 1.
        bool useAmount = Type is ARTIFACT or TROOP or SKILL_PRIMARY && Amount > 1;
        return useAmount ? Amount.ToString() + " " + objectName : objectName;
    }

    /// <summary><c>ScenarioBonusData::getDescription()</c> (campaign_scenariodata.cpp:684-733).</summary>
    public string GetDescription(GameText? text = null)
    {
        text ??= Settings.Get().Text;

        switch (Type)
        {
            case ARTIFACT:
                return text.GetText("The main hero will have the \"%{artifact}\" artifact at the start of the scenario.")
                    .Replace("%{artifact}", new Artifact(SubType).GetName(text));

            case RESOURCES:
            {
                string description = Amount > 0
                    ? text.GetText("The kingdom will receive %{amount} additional %{resource} at the start of the scenario.")
                    : text.GetText("The kingdom will have %{amount} less %{resource} at the start of the scenario.");
                description = description.Replace("%{amount}", Math.Abs(Amount).ToString());
                return description.Replace("%{resource}", Resource.String(SubType, text));
            }

            case TROOP:
            {
                string description = text.GetText("The main hero will have %{count} %{monster} at the start of the scenario.");
                description = description.Replace("%{count}", Amount.ToString());
                return text.StringReplaceWithLowercase(description, "%{monster}", new MonsterInstance(SubType).GetPluralName((uint)Amount, text));
            }

            case SPELL:
                return text.GetText("The main hero will have the \"%{spell}\" spell at the start of the scenario.")
                    .Replace("%{spell}", Spell.GetName(SubType, text));

            case STARTING_RACE:
            case STARTING_RACE_AND_ARMY:
                return text.GetText("The starting alignment of the scenario will be %{race}.")
                    .Replace("%{race}", Race.String(SubType, text));

            case SKILL_PRIMARY:
            {
                string description = text.GetText("The main hero will receive a +%{count} to their %{skill} at the start of the scenario.");
                description = description.Replace("%{count}", Amount.ToString());
                return description.Replace("%{skill}", Skill.Primary.String(SubType, text));
            }

            case SKILL_SECONDARY:
                return text.GetText("The main hero will have %{skill} at the start of the scenario.")
                    .Replace("%{skill}", Skill.Secondary.GetName(SubType, Amount, text));

            default:
                return string.Empty;
        }
    }

    /// <summary><c>ScenarioBonusData::getCampaignBonusData</c> (campaign_scenariodata.cpp:735-759).</summary>
    public static List<ScenarioBonusData> GetCampaignBonusData(ScenarioInfoId scenarioInfo)
    {
        return scenarioInfo.CampaignId switch
        {
            CampaignID.ROLAND_CAMPAIGN => GetRolandCampaignBonusData(scenarioInfo.ScenarioId),
            CampaignID.ARCHIBALD_CAMPAIGN => GetArchibaldCampaignBonusData(scenarioInfo.ScenarioId),
            CampaignID.PRICE_OF_LOYALTY_CAMPAIGN => GetPriceOfLoyaltyCampaignBonusData(scenarioInfo.ScenarioId),
            CampaignID.VOYAGE_HOME_CAMPAIGN => GetVoyageHomeCampaignBonusData(scenarioInfo.ScenarioId),
            CampaignID.WIZARDS_ISLE_CAMPAIGN => GetWizardsIsleCampaignBonusData(scenarioInfo.ScenarioId),
            CampaignID.DESCENDANTS_CAMPAIGN => GetDescendantsCampaignBonusData(scenarioInfo.ScenarioId),
            _ => [],
        };
    }

    // campaign_scenariodata.cpp:42-96.
    private static List<ScenarioBonusData> GetRolandCampaignBonusData(int scenarioID)
    {
        List<ScenarioBonusData> bonus = [];

        switch (scenarioID)
        {
            case 0:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.THUNDER_MACE, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.ARMORED_GAUNTLETS, 1));
                break;
            case 1:
            case 2:
            case 3:
            case 4:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WZRD, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.SORC, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.KNGT, 1));
                break;
            case 5:
                bonus.Add(new ScenarioBonusData(SPELL, Spell.MIRRORIMAGE, 1));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.SUMMONEELEMENT, 1));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.RESURRECT, 1));
                break;
            case 6:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.BLACK_PEARL, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.DRAGON_SWORD, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.DIVINE_BREASTPLATE, 1));
                break;
            case 7:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WZRD, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.SORC, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.KNGT, 1));
                break;
            case 8:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.CRYSTAL, 20));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GEMS, 20));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.MERCURY, 20));
                break;
            case 9:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.TAX_LIEN, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.HIDEOUS_MASK, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.FIZBIN_MISFORTUNE, 1));
                break;
            case 10:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.NECR, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WRLK, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.BARB, 1));
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return bonus;
    }

    // campaign_scenariodata.cpp:98-161.
    private static List<ScenarioBonusData> GetArchibaldCampaignBonusData(int scenarioID)
    {
        List<ScenarioBonusData> bonus = [];

        switch (scenarioID)
        {
            case 0:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MAGE_RING, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MINOR_SCROLL, 1));
                break;
            case 1:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.NECR, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WRLK, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.BARB, 1));
                break;
            case 2:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.MASSCURSE, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.DEFENDER_HELM, 1));
                break;
            case 3:
            case 4:
            case 5:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.NECR, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WRLK, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.BARB, 1));
                break;
            case 6:
                bonus.Add(new ScenarioBonusData(STARTING_RACE_AND_ARMY, Race.NECR, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE_AND_ARMY, Race.WRLK, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE_AND_ARMY, Race.BARB, 1));
                break;
            case 7:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LOGISTICS, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.POWER_AXE, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.WHITE_PEARL, 1));
                break;
            case 8:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.NECR, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WRLK, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.BARB, 1));
                break;
            case 9:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.BLACK_PEARL, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.DRAGON_SWORD, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.DIVINE_BREASTPLATE, 1));
                break;
            case 10:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.TAX_LIEN, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.HIDEOUS_MASK, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.FIZBIN_MISFORTUNE, 1));
                break;
            case 11:
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.WZRD, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.SORC, 1));
                bonus.Add(new ScenarioBonusData(STARTING_RACE, Race.KNGT, 1));
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return bonus;
    }

    // campaign_scenariodata.cpp:163-214.
    private static List<ScenarioBonusData> GetPriceOfLoyaltyCampaignBonusData(int scenarioID)
    {
        List<ScenarioBonusData> bonus = [];

        switch (scenarioID)
        {
            case 0:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MEDAL_VALOR, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.STEALTH_SHIELD, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MINOR_SCROLL, 1));
                break;
            case 1:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.WHITE_PEARL, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.BALLISTA, 1));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                break;
            case 2:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MAGE_RING, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MAJOR_SCROLL, 1));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LOGISTICS, Skill.Level.ADVANCED));
                break;
            case 3:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MEDAL_HONOR, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.CASTER_BRACELET, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.DEFENDER_HELM, 1));
                break;
            case 4:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.POWER_AXE, 1));
                bonus.Add(new ScenarioBonusData(SKILL_PRIMARY, Skill.Primary.DEFENSE, 2));
                break;
            case 5:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                bonus.Add(new ScenarioBonusData(TROOP, Monster.Crusader, 3));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.TRAVELER_BOOTS_MOBILITY, 1));
                break;
            case 6:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.SULFUR, 10));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.POWER_AXE, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.SPELL_SCROLL, 1, Spell.ANIMATEDEAD));
                break;
            case 7:
                bonus.Add(new ScenarioBonusData(SPELL, Spell.VIEWHEROES, 1));
                bonus.Add(new ScenarioBonusData(TROOP, Monster.Mage, 5));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.ESTATES, Skill.Level.ADVANCED));
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return bonus;
    }

    // campaign_scenariodata.cpp:216-268.
    private static List<ScenarioBonusData> GetDescendantsCampaignBonusData(int scenarioID)
    {
        List<ScenarioBonusData> bonus = [];

        switch (scenarioID)
        {
            case 0:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 1000));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.WOOD, 50));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.CRYSTAL, 10));
                break;
            case 1:
                bonus.Add(new ScenarioBonusData(SKILL_PRIMARY, Skill.Primary.ATTACK, 1));
                bonus.Add(new ScenarioBonusData(SKILL_PRIMARY, Skill.Primary.DEFENSE, 1));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 1000));
                break;
            case 2:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LOGISTICS, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.STEELSKIN, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MAGE_RING, 1));
                break;
            case 3:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LOGISTICS, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.SCOUTING, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.POWER_AXE, 1));
                break;
            case 4:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LUCK, 1));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LEADERSHIP, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.SPIKED_SHIELD, 1));
                break;
            case 5:
                // campaign_scenariodata.cpp:247: these are negative values as they should be.
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, -1000));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.WOOD, -10));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.MERCURY, -2));
                break;
            case 6:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 1000));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.SCOUTING, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.WOOD, 20));
                break;
            case 7:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LEADERSHIP, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.ARCHERY, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(SKILL_PRIMARY, Skill.Primary.POWER, 1));
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return bonus;
    }

    // campaign_scenariodata.cpp:270-301.
    private static List<ScenarioBonusData> GetWizardsIsleCampaignBonusData(int scenarioID)
    {
        List<ScenarioBonusData> bonus = [];

        switch (scenarioID)
        {
            case 0:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.POWER_AXE, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.STEALTH_SHIELD, 1));
                break;
            case 1:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.MAGE_RING, 1));
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.FOREMOST_SCROLL, 1));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.FIREBLAST, 1));
                break;
            case 2:
                bonus.Add(new ScenarioBonusData(SPELL, Spell.MASSHASTE, 1));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.SUMMONEELEMENT, 1));
                bonus.Add(new ScenarioBonusData(SPELL, Spell.CHAINLIGHTNING, 1));
                break;
            case 3:
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.WOOD, 5));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.ORE, 5));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 1000));
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return bonus;
    }

    // campaign_scenariodata.cpp:303-334.
    private static List<ScenarioBonusData> GetVoyageHomeCampaignBonusData(int scenarioID)
    {
        List<ScenarioBonusData> bonus = [];

        switch (scenarioID)
        {
            case 0:
                bonus.Add(new ScenarioBonusData(ARTIFACT, Artifact.NOMAD_BOOTS_MOBILITY, 1));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 500));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.SCOUTING, Skill.Level.BASIC));
                break;
            case 1:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.PATHFINDING, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.NAVIGATION, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.SULFUR, 15));
                break;
            case 2:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.ARCHERY, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 3000));
                bonus.Add(new ScenarioBonusData(SKILL_PRIMARY, Skill.Primary.ATTACK, 1));
                break;
            case 3:
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.NECROMANCY, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(SKILL_SECONDARY, Skill.Secondary.LOGISTICS, Skill.Level.BASIC));
                bonus.Add(new ScenarioBonusData(RESOURCES, Resource.GOLD, 2000));
                break;
            default:
                System.Diagnostics.Debug.Assert(false);
                break;
        }

        return bonus;
    }

    /// <summary><c>getSpellCampaignName</c> (campaign_scenariodata.cpp:336-362).</summary>
    private static string GetSpellCampaignName(int spellId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return spellId switch
        {
            Spell.ANIMATEDEAD => text.GetText("campaignBonus|Animate Dead"),
            Spell.CHAINLIGHTNING => text.GetText("campaignBonus|Chain Lightning"),
            Spell.FIREBLAST => text.GetText("campaignBonus|Fireblast"),
            Spell.MASSCURSE => text.GetText("campaignBonus|Mass Curse"),
            Spell.MASSHASTE => text.GetText("campaignBonus|Mass Haste"),
            Spell.MIRRORIMAGE => text.GetText("campaignBonus|Mirror Image"),
            Spell.RESURRECT => text.GetText("campaignBonus|Resurrect"),
            Spell.STEELSKIN => text.GetText("campaignBonus|Steelskin"),
            Spell.SUMMONEELEMENT => text.GetText("campaignBonus|Summon Earth"),
            Spell.VIEWHEROES => text.GetText("campaignBonus|View Heroes"),
            _ => Spell.GetName(spellId, text),
        };
    }

    /// <summary><c>getArtifactCampaignName</c> (campaign_scenariodata.cpp:364-418).</summary>
    private static string GetArtifactCampaignName(int artifactId, int spellId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return artifactId switch
        {
            Artifact.BALLISTA => text.GetText("campaignBonus|Ballista"),
            Artifact.BLACK_PEARL => text.GetText("campaignBonus|Black Pearl"),
            Artifact.CASTER_BRACELET => text.GetText("campaignBonus|Caster's Bracelet"),
            Artifact.DEFENDER_HELM => text.GetText("campaignBonus|Defender Helm"),
            Artifact.DIVINE_BREASTPLATE => text.GetText("campaignBonus|Breastplate"),
            Artifact.DRAGON_SWORD => text.GetText("campaignBonus|Dragon Sword"),
            Artifact.FIZBIN_MISFORTUNE => text.GetText("campaignBonus|Fizbin Medal"),
            Artifact.FOREMOST_SCROLL => text.GetText("campaignBonus|Foremost Scroll"),
            Artifact.ARMORED_GAUNTLETS => text.GetText("campaignBonus|Gauntlets"),
            Artifact.HIDEOUS_MASK => text.GetText("campaignBonus|Hideous Mask"),
            Artifact.MAGE_RING => text.GetText("campaignBonus|Mage's Ring"),
            Artifact.MAJOR_SCROLL => text.GetText("campaignBonus|Major Scroll"),
            Artifact.MEDAL_HONOR => text.GetText("campaignBonus|Medal of Honor"),
            Artifact.MEDAL_VALOR => text.GetText("campaignBonus|Medal of Valor"),
            Artifact.MINOR_SCROLL => text.GetText("campaignBonus|Minor Scroll"),
            Artifact.NOMAD_BOOTS_MOBILITY => text.GetText("campaignBonus|Nomad Boots"),
            Artifact.POWER_AXE => text.GetText("campaignBonus|Power Axe"),
            Artifact.SPIKED_SHIELD => text.GetText("campaignBonus|Spiked Shield"),
            Artifact.STEALTH_SHIELD => text.GetText("campaignBonus|Stealth Shield"),
            Artifact.TAX_LIEN => text.GetText("campaignBonus|Tax Lien"),
            Artifact.THUNDER_MACE => text.GetText("campaignBonus|Thunder Mace"),
            Artifact.TRAVELER_BOOTS_MOBILITY => text.GetText("campaignBonus|Traveler's Boots"),
            Artifact.WHITE_PEARL => text.GetText("campaignBonus|White Pearl"),
            Artifact.SPELL_SCROLL => GetSpellCampaignName(spellId, text),
            _ => new Artifact(artifactId).GetName(text),
        };
    }

    /// <summary><c>getSecondarySkillCampaignName</c> (campaign_scenariodata.cpp:420-610).</summary>
    private static string GetSecondarySkillCampaignName(int secondarySkillId, int secondarySkillLevel, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        string? skillName = secondarySkillId switch
        {
            Skill.Secondary.ARCHERY => "Archery",
            Skill.Secondary.BALLISTICS => "Ballistics",
            Skill.Secondary.DIPLOMACY => "Diplomacy",
            Skill.Secondary.EAGLE_EYE => "Eagle Eye",
            Skill.Secondary.ESTATES => "Estates",
            Skill.Secondary.LEADERSHIP => "Leadership",
            Skill.Secondary.LOGISTICS => "Logistics",
            Skill.Secondary.LUCK => "Luck",
            Skill.Secondary.MYSTICISM => "Mysticism",
            Skill.Secondary.NAVIGATION => "Navigation",
            Skill.Secondary.NECROMANCY => "Necromancy",
            Skill.Secondary.PATHFINDING => "Pathfinding",
            Skill.Secondary.SCOUTING => "Scouting",
            Skill.Secondary.WISDOM => "Wisdom",
            _ => null,
        };

        if (skillName is null)
        {
            return string.Empty;
        }

        string levelName = secondarySkillLevel switch
        {
            Skill.Level.BASIC => "Basic",
            Skill.Level.ADVANCED => "Advanced",
            Skill.Level.EXPERT => "Expert",
            _ => string.Empty,
        };

        if (levelName.Length == 0)
        {
            return string.Empty;
        }

        return text.GetText($"campaignBonus|{levelName} {skillName}");
    }
}

/// <summary>
/// <c>Campaign::ScenarioData</c> (campaign_scenariodata.h:121-195,
/// campaign_scenariodata.cpp:761-806): one scenario of a campaign.
/// </summary>
public sealed class ScenarioData
{
    public ScenarioData(ScenarioInfoId scenarioInfo, List<ScenarioInfoId> nextScenarios, string fileName, string scenarioName,
        string description, List<List<Video.VideoInfo>> startScenarioVideoPlayback, List<List<Video.VideoInfo>> endScenarioVideoPlayback,
        ScenarioVictoryCondition victoryCondition = ScenarioVictoryCondition.STANDARD,
        ScenarioLossCondition lossCondition = ScenarioLossCondition.STANDARD)
    {
        ScenarioInfo = scenarioInfo;
        NextScenarios = nextScenarios;
        Bonuses = ScenarioBonusData.GetCampaignBonusData(scenarioInfo);
        FileName = Settings.Get().Text.StringLower(fileName);
        ScenarioName = scenarioName;
        Description = description;
        VictoryCondition = victoryCondition;
        LossCondition = lossCondition;
        StartScenarioVideoPlayback = startScenarioVideoPlayback;
        EndScenarioVideoPlayback = endScenarioVideoPlayback;
    }

    public ScenarioInfoId ScenarioInfo { get; }

    public List<ScenarioInfoId> NextScenarios { get; }

    public List<ScenarioBonusData> Bonuses { get; }

    /// <summary><c>_fileName</c> (campaign_scenariodata.h:186): lowercased in the constructor (campaign_scenariodata.cpp:768).</summary>
    public string FileName { get; }

    public string ScenarioName { get; }

    public string Description { get; }

    public ScenarioVictoryCondition VictoryCondition { get; }

    public ScenarioLossCondition LossCondition { get; }

    public List<List<Video.VideoInfo>> StartScenarioVideoPlayback { get; }

    public List<List<Video.VideoInfo>> EndScenarioVideoPlayback { get; }

    /// <summary><c>ScenarioData::getScenarioID()</c> (campaign_scenariodata.h:140-143).</summary>
    public int GetScenarioID() => ScenarioInfo.ScenarioId;

    /// <summary><c>ScenarioData::getCampaignId()</c> (campaign_scenariodata.h:145-148).</summary>
    public int GetCampaignId() => ScenarioInfo.CampaignId;

    /// <summary><c>ScenarioData::getScenarioInfoId()</c> (campaign_scenariodata.h:150-153).</summary>
    public ScenarioInfoId GetScenarioInfoId() => ScenarioInfo;

    /// <summary><c>ScenarioData::getScenarioName()</c> (campaign_scenariodata.cpp:777-780).</summary>
    public string GetScenarioName(GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText(ScenarioName);
    }

    /// <summary><c>ScenarioData::getDescription()</c> (campaign_scenariodata.cpp:782-785).</summary>
    public string GetDescription(GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText(Description);
    }

    /// <summary>
    /// <c>ScenarioData::isMapFilePresent()</c> (campaign_scenariodata.cpp:787-791):
    /// <c>Maps::tryGetMatchingFile( _fileName, matchingFilePath )</c>. <paramref name="exists"/>
    /// replaces the map directory lookup in tests.
    /// </summary>
    public bool IsMapFilePresent(Func<string, bool>? exists = null)
    {
        if (exists is not null)
        {
            return exists(FileName);
        }

        return MapFiles.TryGetMatchingFile(FileName, out _);
    }

    /// <summary><c>ScenarioData::loadMap()</c> (campaign_scenariodata.cpp:793-806).</summary>
    public FileInfo LoadMap(string? executablePath = null)
    {
        if (MapFiles.TryGetMatchingFile(FileName, out string matchingFilePath, executablePath))
        {
            FileInfo fi = new();
            if (fi.ReadMp2Map(matchingFilePath, false))
            {
                return fi;
            }
        }

        return new FileInfo();
    }
}

/// <summary><c>Campaign::getCampaignName</c> (campaign_scenariodata.cpp:808-830).</summary>
public static class CampaignNames
{
    public static string GetCampaignName(int campaignId, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return campaignId switch
        {
            CampaignID.ROLAND_CAMPAIGN => text.GetText("Roland"),
            CampaignID.ARCHIBALD_CAMPAIGN => text.GetText("Archibald"),
            CampaignID.PRICE_OF_LOYALTY_CAMPAIGN => text.GetText("Price of Loyalty"),
            CampaignID.VOYAGE_HOME_CAMPAIGN => text.GetText("Voyage Home"),
            CampaignID.WIZARDS_ISLE_CAMPAIGN => text.GetText("Wizard's Isle"),
            CampaignID.DESCENDANTS_CAMPAIGN => text.GetText("Descendants"),
            _ => "???",
        };
    }
}
