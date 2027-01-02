using FHeroes2.Core.Geometry;

namespace FHeroes2.Game;

/// <summary>
/// <c>UltimateArtifact</c> (fheroes2 <c>src/fheroes2/resource/artifact_ultimate.h:35-75</c>,
/// <c>artifact_ultimate.cpp:30-67</c>): the artifact hidden by the puzzle map.
/// </summary>
public sealed class UltimateArtifact : Artifact
{
    private Point _offset;
    private int _index = -1;
    private bool _isFound;

    public UltimateArtifact()
    {
    }

    /// <summary><c>UltimateArtifact::isPosition( const int32_t position )</c> (artifact_ultimate.h:38-41).</summary>
    public bool IsPosition(int position) => 0 <= _index && position == _index;

    /// <summary><c>UltimateArtifact::getPosition()</c> (artifact_ultimate.h:43-46).</summary>
    public int GetPosition() => _index;

    /// <summary><c>UltimateArtifact::isFound()</c> (artifact_ultimate.h:48-51).</summary>
    public bool IsFound() => _isFound;

    /// <summary><c>UltimateArtifact::markAsFound()</c> (artifact_ultimate.h:53-56).</summary>
    public void MarkAsFound() => _isFound = true;

    /// <summary><c>UltimateArtifact::Set( const int32_t position, const Artifact &amp; artifact )</c> (artifact_ultimate.cpp:30-42).</summary>
    public void Set(int position, Artifact artifact)
    {
        CopyFrom(artifact.IsValid ? artifact : new Artifact(Rand(ArtUltimate)));

        _index = position;
        _isFound = false;

        // The Ultimate Artifact should not always be shown right in the center of the puzzle to make it
        // harder to find, but it should be shown behind one of the last four central pieces of the puzzle.
        _offset = new Point(Core.Random.Rand.Get(0, 4) - 2, Core.Random.Rand.Get(0, 2) - 1);
    }

    /// <summary><c>UltimateArtifact::Reset()</c> (artifact_ultimate.cpp:49-56).</summary>
    public override void Reset()
    {
        base.Reset();

        _offset = new Point();
        _index = -1;
        _isFound = false;
    }

    /// <summary><c>UltimateArtifact::GetArtifact()</c> (artifact_ultimate.h:63-66).</summary>
    public Artifact GetArtifact() => this;

    public Point Offset => _offset;

    // UltimateArtifact::GetPuzzleMapSurface() (artifact_ultimate.cpp:44-47) calls
    // Interface::GameArea::GenerateUltimateArtifactAreaSurface (interface_gamearea.cpp:908-937), which
    // needs GameArea::Redraw / AdventureMap (M4.3d) and is ported together with that rendering code.
}
