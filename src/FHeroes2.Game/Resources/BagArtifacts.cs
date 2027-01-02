using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>BagArtifacts</c> (fheroes2 <c>src/fheroes2/resource/artifact.h:306-356</c>,
/// <c>artifact.cpp:896-960, 1461-1490</c>): the 14 artifact slots of a hero. Only the parts
/// needed by the campaign award handling (PushArtifact / RemoveArtifact / assembleArtifactSetIfPossible)
/// are ported here; the artifact bonus / curse evaluation belongs to M5.1.
/// </summary>
public sealed class BagArtifacts : IEnumerable<Artifact>
{
    /// <summary><c>BagArtifacts::maxCapacity</c> (artifact.h:310).</summary>
    public const int MaxCapacity = 14;

    private readonly Artifact[] _artifacts = new Artifact[MaxCapacity];

    public BagArtifacts()
    {
        for (int i = 0; i < MaxCapacity; ++i)
        {
            _artifacts[i] = new Artifact(Artifact.UNKNOWN);
        }
    }

    public int Count => MaxCapacity;

    public Artifact this[int index] => _artifacts[index];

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
            _artifacts[firstEmptySlot] = art;
            return true;
        }

        // artifact.cpp:921-927: the Magic Book shifts the existing artifacts right and goes first.
        for (int i = firstEmptySlot; i > 0; --i)
        {
            _artifacts[i] = _artifacts[i - 1];
        }

        _artifacts[0] = art;
        return true;
    }

    /// <summary><c>BagArtifacts::RemoveArtifact</c> (artifact.cpp:930-938) by id.</summary>
    public void RemoveArtifact(int artifactId)
    {
        for (int i = 0; i < MaxCapacity; ++i)
        {
            if (_artifacts[i].Id == artifactId)
            {
                _artifacts[i] = new Artifact(Artifact.UNKNOWN);
                return;
            }
        }
    }

    /// <summary><c>BagArtifacts::RemoveArtifact( const Artifact & )</c> (artifact.cpp:930-938).</summary>
    public void RemoveArtifact(Artifact art) => RemoveArtifact(art.Id);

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

    /// <summary><c>BagArtifacts::ContainUltimateArtifact</c> (artifact.cpp:1113-1116).</summary>
    public bool ContainUltimateArtifact()
    {
        foreach (Artifact slot in _artifacts)
        {
            if (slot.IsValid && slot.IsUltimate)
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

    /// <summary><c>BagArtifacts::assembleArtifactSetIfPossible</c> (artifact.cpp:1461-1490).</summary>
    public List<int> AssembleArtifactSetIfPossible()
    {
        List<int> assembled = [];

        // artifact.cpp:62-64: the artifact sets. Only the Anduran set exists in the reference.
        foreach (int assembledArtifactId in new[] { Artifact.BATTLE_GARB })
        {
            int[] parts = assembledArtifactId == Artifact.BATTLE_GARB
                ? [Artifact.HELMET_ANDURAN, Artifact.SWORD_ANDURAN, Artifact.BREASTPLATE_ANDURAN]
                : [];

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

                foreach (int artifactId in parts)
                {
                    RemoveArtifact(artifactId);
                }

                assembled.Add(assembledArtifactId);
                PushArtifact(new Artifact(assembledArtifactId));
            }
        }

        return assembled;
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

    public IEnumerator<Artifact> GetEnumerator() => ((IEnumerable<Artifact>)_artifacts).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
