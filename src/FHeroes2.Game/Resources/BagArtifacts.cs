using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>ArtifactSetData</c> (fheroes2 <c>src/fheroes2/resource/artifact.h:291-304</c>): an assembled
/// artifact and the message shown when its parts combine. Ordered by the assembled artifact id
/// (artifact.cpp:1509-1512).
/// </summary>
public sealed class ArtifactSetData : IComparable<ArtifactSetData>, IEquatable<ArtifactSetData>
{
    public ArtifactSetData(int assembledArtifactId, string assembleMessage)
    {
        AssembledArtifactID = assembledArtifactId;
        AssembleMessage = assembleMessage;
    }

    public int AssembledArtifactID { get; }

    public string AssembleMessage { get; }

    public int CompareTo(ArtifactSetData? other) => other is null ? 1 : AssembledArtifactID.CompareTo(other.AssembledArtifactID);

    public bool Equals(ArtifactSetData? other) => other is not null && AssembledArtifactID == other.AssembledArtifactID;

    public override bool Equals(object? obj) => obj is ArtifactSetData other && Equals(other);

    public override int GetHashCode() => AssembledArtifactID;
}

/// <summary>
/// <c>BagArtifacts</c> (fheroes2 <c>src/fheroes2/resource/artifact.h:306-358</c>,
/// <c>artifact.cpp:588-1142, 1461-1507</c>): the 14 artifact slots of a hero.
/// </summary>
public sealed class BagArtifacts : IEnumerable<Artifact>
{
    /// <summary><c>BagArtifacts::maxCapacity</c> (artifact.h:310).</summary>
    public const int MaxCapacity = 14;

    // artifact.cpp:62-64: the artifact sets (only the Anduran set exists in the reference).
    private static readonly (int AssembledId, string Message, int[] Parts)[] ArtifactSets =
    [
        (Artifact.BATTLE_GARB, "The three Anduran artifacts magically combine into one.",
            [Artifact.HELMET_ANDURAN, Artifact.SWORD_ANDURAN, Artifact.BREASTPLATE_ANDURAN]),
    ];

    private readonly Artifact[] _artifacts = new Artifact[MaxCapacity];

    /// <summary><c>BagArtifacts::BagArtifacts()</c> (artifact.cpp:588-590).</summary>
    public BagArtifacts()
    {
        for (int i = 0; i < MaxCapacity; ++i)
        {
            _artifacts[i] = new Artifact(Artifact.UNKNOWN);
        }
    }

    /// <summary><c>std::vector::size()</c> of the artifact bag (always <see cref="MaxCapacity"/>).</summary>
    public int Size => MaxCapacity;

    public Artifact this[int index] => _artifacts[index];

    /// <summary><c>BagArtifacts::ContainSpell( const int spellId )</c> (artifact.cpp:592-603).</summary>
    public bool ContainSpell(int spellId)
    {
        foreach (Artifact artifact in _artifacts)
        {
            if (artifact.GetSpellId() == spellId)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>BagArtifacts::isPresentArtifact</c> (artifact.h:326-331).</summary>
    public bool IsPresentArtifact(Artifact art)
    {
        foreach (Artifact slot in _artifacts)
        {
            if (slot.Id == art.Id)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>BagArtifacts::isArtifactBonusPresent</c> (artifact.cpp:610-620).</summary>
    public bool IsArtifactBonusPresent(ArtifactBonusType type)
    {
        foreach (Artifact artifact in _artifacts)
        {
            if (ArtifactInfo.GetArtifactData(artifact.Id).Bonuses.Contains(new ArtifactBonus(type)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>BagArtifacts::isArtifactCursePresent</c> (artifact.cpp:622-632).</summary>
    public bool IsArtifactCursePresent(ArtifactCurseType type)
    {
        foreach (Artifact artifact in _artifacts)
        {
            if (ArtifactInfo.GetArtifactData(artifact.Id).Curses.Contains(new ArtifactCurse(type)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>BagArtifacts::getTotalArtifactEffectValue( ArtifactBonusType )</c> (artifact.cpp:634-668).</summary>
    public int GetTotalArtifactEffectValue(ArtifactBonusType bonus)
    {
        int totalValue = 0;

        if (ArtifactInfo.IsBonusCumulative(bonus))
        {
            foreach (Artifact artifact in _artifacts)
            {
                ArtifactBonus? found = FindBonus(artifact.Id, bonus);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                }
            }
        }
        else
        {
            HashSet<int> usedArtifactIds = [];
            foreach (Artifact artifact in _artifacts)
            {
                int artifactId = artifact.Id;
                if (!usedArtifactIds.Add(artifactId))
                {
                    // The artifact is present in multiple copies.
                    continue;
                }

                ArtifactBonus? found = FindBonus(artifactId, bonus);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                }
            }
        }

        return totalValue;
    }

    /// <summary><c>BagArtifacts::getTotalArtifactEffectValue( ArtifactBonusType, std::string &amp; )</c> (artifact.cpp:670-722).</summary>
    public int GetTotalArtifactEffectValue(ArtifactBonusType bonus, ref string description)
    {
        int totalValue = 0;

        if (ArtifactInfo.IsBonusCumulative(bonus))
        {
            SortedDictionary<int, int> artifactValuePerId = [];
            foreach (Artifact artifact in _artifacts)
            {
                int artifactId = artifact.Id;
                ArtifactBonus? found = FindBonus(artifactId, bonus);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                    artifactValuePerId[artifactId] = artifactValuePerId.GetValueOrDefault(artifactId) + found.Value.Value;
                }
            }

            foreach (KeyValuePair<int, int> artifactInfo in artifactValuePerId)
            {
                description += new Artifact(artifactInfo.Key).GetName();
                description += " +";
                description += artifactInfo.Value.ToString();
                description += '\n';
            }
        }
        else
        {
            HashSet<int> usedArtifactIds = [];
            foreach (Artifact artifact in _artifacts)
            {
                int artifactId = artifact.Id;
                if (!usedArtifactIds.Add(artifactId))
                {
                    // The artifact is present in multiple copies.
                    continue;
                }

                ArtifactBonus? found = FindBonus(artifactId, bonus);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                    description += artifact.GetName();
                    description += " +"; // to show a positive value.
                    description += found.Value.Value.ToString();
                    description += '\n';
                }
            }
        }

        return totalValue;
    }

    /// <summary><c>BagArtifacts::getTotalArtifactEffectValue( ArtifactCurseType )</c> (artifact.cpp:724-758).</summary>
    public int GetTotalArtifactEffectValue(ArtifactCurseType curse)
    {
        int totalValue = 0;

        if (ArtifactInfo.IsCurseCumulative(curse))
        {
            foreach (Artifact artifact in _artifacts)
            {
                ArtifactCurse? found = FindCurse(artifact.Id, curse);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                }
            }
        }
        else
        {
            HashSet<int> usedArtifactIds = [];
            foreach (Artifact artifact in _artifacts)
            {
                int artifactId = artifact.Id;
                if (!usedArtifactIds.Add(artifactId))
                {
                    // The artifact is present in multiple copies.
                    continue;
                }

                ArtifactCurse? found = FindCurse(artifactId, curse);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                }
            }
        }

        return totalValue;
    }

    /// <summary><c>BagArtifacts::getTotalArtifactEffectValue( ArtifactCurseType, std::string &amp; )</c> (artifact.cpp:760-812).</summary>
    public int GetTotalArtifactEffectValue(ArtifactCurseType curse, ref string description)
    {
        int totalValue = 0;

        if (ArtifactInfo.IsCurseCumulative(curse))
        {
            SortedDictionary<int, int> artifactValuePerId = [];
            foreach (Artifact artifact in _artifacts)
            {
                int artifactId = artifact.Id;
                ArtifactCurse? found = FindCurse(artifactId, curse);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                    artifactValuePerId[artifactId] = artifactValuePerId.GetValueOrDefault(artifactId) + found.Value.Value;
                }
            }

            foreach (KeyValuePair<int, int> artifactInfo in artifactValuePerId)
            {
                description += new Artifact(artifactInfo.Key).GetName();
                description += " -";
                description += artifactInfo.Value.ToString();
                description += '\n';
            }
        }
        else
        {
            HashSet<int> usedArtifactIds = [];
            foreach (Artifact artifact in _artifacts)
            {
                int artifactId = artifact.Id;
                if (!usedArtifactIds.Add(artifactId))
                {
                    // The artifact is present in multiple copies.
                    continue;
                }

                ArtifactCurse? found = FindCurse(artifactId, curse);
                if (found.HasValue)
                {
                    totalValue += found.Value.Value;
                    description += artifact.GetName();
                    description += " -";
                    description += found.Value.Value.ToString();
                    description += '\n';
                }
            }
        }

        return totalValue;
    }

    /// <summary><c>BagArtifacts::getTotalArtifactMultipliedPercent( ArtifactBonusType )</c> (artifact.cpp:814-840).</summary>
    public List<int> GetTotalArtifactMultipliedPercent(ArtifactBonusType bonus)
    {
        if (!ArtifactInfo.IsBonusMultiplied(bonus))
        {
            // You are calling this method for a wrong bonus type!
            return [];
        }

        List<int> values = [];
        HashSet<int> usedArtifactIds = [];
        foreach (Artifact artifact in _artifacts)
        {
            int artifactId = artifact.Id;
            if (!usedArtifactIds.Add(artifactId))
            {
                // The artifact is present in multiple copies.
                continue;
            }

            ArtifactBonus? found = FindBonus(artifactId, bonus);
            if (found.HasValue)
            {
                values.Add(found.Value.Value);
            }
        }

        return values;
    }

    /// <summary><c>BagArtifacts::getTotalArtifactMultipliedPercent( ArtifactCurseType )</c> (artifact.cpp:842-868).</summary>
    public List<int> GetTotalArtifactMultipliedPercent(ArtifactCurseType curse)
    {
        if (!ArtifactInfo.IsCurseMultiplied(curse))
        {
            // You are calling this method for a wrong curse type!
            return [];
        }

        List<int> values = [];
        HashSet<int> usedArtifactIds = [];
        foreach (Artifact artifact in _artifacts)
        {
            int artifactId = artifact.Id;
            if (!usedArtifactIds.Add(artifactId))
            {
                // The artifact is present in multiple copies.
                continue;
            }

            ArtifactCurse? found = FindCurse(artifactId, curse);
            if (found.HasValue)
            {
                values.Add(found.Value.Value);
            }
        }

        return values;
    }

    /// <summary><c>BagArtifacts::getFirstArtifactWithBonus( ArtifactBonusType )</c> (artifact.cpp:870-881).</summary>
    public Artifact GetFirstArtifactWithBonus(ArtifactBonusType bonus)
    {
        foreach (Artifact artifact in _artifacts)
        {
            if (FindBonus(artifact.Id, bonus).HasValue)
            {
                return artifact;
            }
        }

        return new Artifact(Artifact.UNKNOWN);
    }

    /// <summary><c>BagArtifacts::getFirstArtifactWithCurse( ArtifactCurseType )</c> (artifact.cpp:883-894).</summary>
    public Artifact GetFirstArtifactWithCurse(ArtifactCurseType curse)
    {
        foreach (Artifact artifact in _artifacts)
        {
            if (FindCurse(artifact.Id, curse).HasValue)
            {
                return artifact;
            }
        }

        return new Artifact(Artifact.UNKNOWN);
    }

    /// <summary><c>BagArtifacts::PushArtifact</c> (artifact.cpp:896-928).</summary>
    public bool PushArtifact(Artifact art)
    {
        if (!art.IsValid)
        {
            System.Diagnostics.Debug.Assert(false);
            return false;
        }

        // artifact.cpp:904-907: there cannot be more than one Magic Book in the bag.
        if (art.Id == Artifact.MAGIC_BOOK && IsPresentArtifact(art))
        {
            return false;
        }

        int firstEmptySlot = -1;
        for (int i = 0; i < MaxCapacity; ++i)
        {
            if (_artifacts[i].Id == Artifact.UNKNOWN)
            {
                firstEmptySlot = i;
                break;
            }
        }

        if (firstEmptySlot < 0)
        {
            return false;
        }

        // artifact.cpp:914-919: a regular artifact fills the first empty slot.
        if (art.Id != Artifact.MAGIC_BOOK)
        {
            _artifacts[firstEmptySlot] = art.Clone();
            return true;
        }

        // artifact.cpp:921-927: the Magic Book shifts the existing artifacts right and goes first.
        for (int i = firstEmptySlot; i > 0; --i)
        {
            _artifacts[i] = _artifacts[i - 1];
        }

        _artifacts[0] = art.Clone();
        return true;
    }

    /// <summary><c>BagArtifacts::RemoveArtifact( const Artifact &amp; )</c> (artifact.cpp:930-938).</summary>
    public void RemoveArtifact(Artifact art)
    {
        for (int i = 0; i < MaxCapacity; ++i)
        {
            if (_artifacts[i].Id == art.Id)
            {
                _artifacts[i].Reset();
                return;
            }
        }
    }

    /// <summary>Convenience overload of <c>RemoveArtifact</c> for an artifact id.</summary>
    public void RemoveArtifact(int artifactId) => RemoveArtifact(new Artifact(artifactId));

    /// <summary><c>BagArtifacts::isFull</c> (artifact.cpp:940-943).</summary>
    public bool IsFull()
    {
        foreach (Artifact slot in _artifacts)
        {
            if (slot.Id == Artifact.UNKNOWN)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary><c>BagArtifacts::getArtifactValue()</c> (artifact.cpp:951-960).</summary>
    public double GetArtifactValue()
    {
        double result = 0;
        foreach (Artifact art in _artifacts)
        {
            if (art.IsValid)
            {
                result += art.GetArtifactValue();
            }
        }

        return result;
    }

    /// <summary><c>BagArtifacts::exchangeArtifacts( Heroes &amp; taker, Heroes &amp; giver )</c> (artifact.cpp:962-1111).</summary>
    public static void ExchangeArtifacts(Heroes taker, Heroes giver)
    {
        BagArtifacts takerBag = taker.GetBagArtifacts();
        BagArtifacts giverBag = giver.GetBagArtifacts();

        List<Artifact> combined = [];

        foreach (BagArtifacts bag in new[] { takerBag, giverBag })
        {
            for (int i = 0; i < MaxCapacity; ++i)
            {
                Artifact artifact = bag._artifacts[i];
                if (!artifact.IsValid || artifact.Id == Artifact.MAGIC_BOOK)
                {
                    continue;
                }

                combined.Add(artifact.Clone());
                artifact.Reset();
            }
        }

        static void TransferArtifactsByCondition(List<Artifact> artifacts, BagArtifacts artifactBag, Func<Artifact, bool> condition)
        {
            for (int i = 0; i < artifacts.Count;)
            {
                if (condition(artifacts[i]))
                {
                    if (!artifactBag.PushArtifact(artifacts[i]))
                    {
                        // The bag is full so no need to proceed further.
                        return;
                    }

                    artifacts.RemoveAt(i);
                    continue;
                }

                ++i;
            }
        }

        static bool IsPureCursedArtifact(Artifact artifact)
        {
            ArtifactData data = ArtifactInfo.GetArtifactData(artifact.Id);
            return data.Curses.Count != 0 && data.Bonuses.Count == 0;
        }

        // Pure cursed artifacts (artifacts with no bonuses but only curses) should definitely go to another bag.
        TransferArtifactsByCondition(combined, giverBag, IsPureCursedArtifact);

        if (!taker.HasSecondarySkill(SecondarySkill.NECROMANCY) && giver.HasSecondarySkill(SecondarySkill.NECROMANCY))
        {
            static bool IsNecromancyArtifact(Artifact artifact)
            {
                ArtifactData data = ArtifactInfo.GetArtifactData(artifact.Id);
                if (data.Bonuses.Count == 0)
                {
                    return false;
                }

                foreach (ArtifactBonus bonus in data.Bonuses)
                {
                    if (bonus.Type != ArtifactBonusType.NECROMANCY_SKILL)
                    {
                        return false;
                    }
                }

                return true;
            }

            // Giver hero has Necromancy skill so it would be more useful for him to use Necromancy related artifacts.
            TransferArtifactsByCondition(combined, giverBag, IsNecromancyArtifact);
        }

        // Scrolls are effective if they contain spells which are not present in the book.
        if (taker.HaveSpellBook())
        {
            bool IsScrollSpellDuplicated(Artifact artifact)
            {
                ArtifactData data = ArtifactInfo.GetArtifactData(artifact.Id);
                if (data.Bonuses.Count == 0)
                {
                    return false;
                }

                foreach (ArtifactBonus bonus in data.Bonuses)
                {
                    if (bonus.Type != ArtifactBonusType.ADD_SPELL)
                    {
                        return false;
                    }
                }

                IReadOnlySet<int> magicBookSpells = taker.GetMagicBookSpells();
                int spellId = artifact.GetSpellId();
                return magicBookSpells.Contains(spellId);
            }

            TransferArtifactsByCondition(combined, giverBag, IsScrollSpellDuplicated);
        }

        // A unique artifact is an artifact with no curses and all its bonuses are unique.
        static bool IsUniqueArtifact(Artifact artifact)
        {
            ArtifactData data = ArtifactInfo.GetArtifactData(artifact.Id);
            if (data.Curses.Count != 0)
            {
                return false;
            }

            foreach (ArtifactBonus bonus in data.Bonuses)
            {
                if (ArtifactInfo.IsBonusCumulative(bonus.Type))
                {
                    return false;
                }
            }

            return true;
        }

        // Search for copies of unique artifacts. All copies of unique artifacts are useless.
        for (int mainIndex = 0; mainIndex < combined.Count; ++mainIndex)
        {
            Artifact mainArtifact = combined[mainIndex];
            if (!IsUniqueArtifact(mainArtifact))
            {
                continue;
            }

            for (int iter = mainIndex + 1; iter < combined.Count;)
            {
                if (combined[iter] != mainArtifact)
                {
                    ++iter;
                    continue;
                }

                // Scrolls are considered as unique artifacts but their internal value might be different.
                // If they contain different spells then we should not interpret them as the same.
                if (combined[iter].Id == Artifact.SPELL_SCROLL && combined[iter].GetSpellId() != mainArtifact.GetSpellId())
                {
                    ++iter;
                    continue;
                }

                if (!giverBag.PushArtifact(combined[iter]))
                {
                    // The bag is full. No need to proceed further.
                    break;
                }

                combined.RemoveAt(iter);
            }
        }

        // Sort artifacts by value from lowest to highest since we pick them from the end of container.
        combined.Sort((left, right) => left.GetArtifactValue().CompareTo(right.GetArtifactValue()));

        // Taker gets the best artifacts. If he doesn't have a Spell Book yet, we'll try to leave a place for it.
        for (int i = 1; i < MaxCapacity; ++i)
        {
            if (combined.Count == 0 || !takerBag.PushArtifact(combined[^1]))
            {
                break;
            }

            combined.RemoveAt(combined.Count - 1);
        }

        // If there are more artifacts left than there are free slots in the giver's bag, then this means that we failed to leave room for the Spell Book in the taker's bag.
        {
            int emptySlotsCount = 0;
            foreach (Artifact artifact in giverBag._artifacts)
            {
                if (!artifact.IsValid)
                {
                    ++emptySlotsCount;
                }
            }

            if (combined.Count > emptySlotsCount && combined.Count > 0 && takerBag.PushArtifact(combined[^1]))
            {
                combined.RemoveAt(combined.Count - 1);
            }
        }

        // Giver gets the rest of artifacts
        while (combined.Count > 0 && giverBag.PushArtifact(combined[^1]))
        {
            combined.RemoveAt(combined.Count - 1);
        }

        // Assemble artifact sets after the exchange, if possible
        takerBag.AssembleArtifactSetIfPossible();
        giverBag.AssembleArtifactSetIfPossible();
    }

    /// <summary><c>BagArtifacts::ContainUltimateArtifact</c> (artifact.cpp:1113-1116).</summary>
    public bool ContainUltimateArtifact()
    {
        foreach (Artifact art in _artifacts)
        {
            if (art.IsUltimate)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>BagArtifacts::CountArtifacts</c> (artifact.cpp:945-949).</summary>
    public uint CountArtifacts()
    {
        uint count = 0;
        foreach (Artifact slot in _artifacts)
        {
            if (slot.IsValid)
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>BagArtifacts::Count( const Artifact &amp; )</c> (artifact.cpp:1139-1142).</summary>
    public uint Count(Artifact art)
    {
        uint count = 0;
        foreach (Artifact slot in _artifacts)
        {
            if (slot == art)
            {
                ++count;
            }
        }

        return count;
    }

    /// <summary><c>BagArtifacts::hasUsageLimitedArtifacts()</c> (artifact.cpp:1134-1137).</summary>
    public bool HasUsageLimitedArtifacts()
    {
        foreach (Artifact artifact in _artifacts)
        {
            if (artifact.GetUsageCount() > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>BagArtifacts::assembleArtifactSetIfPossible</c> (artifact.cpp:1461-1490).</summary>
    public List<ArtifactSetData> AssembleArtifactSetIfPossible()
    {
        List<ArtifactSetData> assembledArtifactSets = [];

        foreach ((int assembledId, string message, int[] parts) in ArtifactSets)
        {
            bool foundAllArtifacts = true;
            while (foundAllArtifacts)
            {
                foreach (int artifactId in parts)
                {
                    if (!IsPresentArtifact(new Artifact(artifactId)))
                    {
                        foundAllArtifacts = false;
                        break;
                    }
                }

                if (!foundAllArtifacts)
                {
                    break;
                }

                // At this point, we have confirmed that all the artifact parts are present
                // so remove the parts and then add the assembled artifact to BagArtifacts
                foreach (int artifactId in parts)
                {
                    RemoveArtifact(artifactId);
                }

                ArtifactSetData setData = new(assembledId, message);
                if (!assembledArtifactSets.Contains(setData))
                {
                    assembledArtifactSets.Add(setData);
                }

                PushArtifact(new Artifact(assembledId));
            }
        }

        assembledArtifactSets.Sort();
        return assembledArtifactSets;
    }

    /// <summary><c>BagArtifacts::sortFromWorstToBest()</c> (artifact.cpp:1492-1507).</summary>
    public void SortFromWorstToBest()
    {
        if (_artifacts.Length < 2)
        {
            // Nothing to do here.
            return;
        }

        // No sorting should be done for Magic Book.
        Array.Sort(_artifacts, Comparer<Artifact>.Create(static (left, right) =>
        {
            if (left.Id == Artifact.MAGIC_BOOK || right.Id == Artifact.MAGIC_BOOK)
            {
                return 0;
            }

            return left.GetArtifactValue().CompareTo(right.GetArtifactValue());
        }));
    }

    /// <summary><c>BagArtifacts::String()</c> (artifact.cpp:1118-1132).</summary>
    public string String(GameText? text = null)
    {
        string output = string.Empty;

        foreach (Artifact art in _artifacts)
        {
            if (!art.IsValid)
            {
                continue;
            }

            output += art.GetName(text);
            output += ", ";
        }

        return output;
    }

    /// <summary>The <c>_bagArtifacts</c> assignment of <c>Battle::Only::copyHero</c> (battle_only.cpp:778).</summary>
    internal void CopyFrom(BagArtifacts other)
    {
        for (int i = 0; i < MaxCapacity; ++i)
        {
            _artifacts[i] = other._artifacts[i];
        }
    }

    private static ArtifactBonus? FindBonus(int artifactId, ArtifactBonusType bonus)
    {
        foreach (ArtifactBonus item in ArtifactInfo.GetArtifactData(artifactId).Bonuses)
        {
            if (item == new ArtifactBonus(bonus))
            {
                return item;
            }
        }

        return null;
    }

    private static ArtifactCurse? FindCurse(int artifactId, ArtifactCurseType curse)
    {
        foreach (ArtifactCurse item in ArtifactInfo.GetArtifactData(artifactId).Curses)
        {
            if (item == new ArtifactCurse(curse))
            {
                return item;
            }
        }

        return null;
    }

    public IEnumerator<Artifact> GetEnumerator() => ((IEnumerable<Artifact>)_artifacts).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
