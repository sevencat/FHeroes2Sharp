using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Castle</c> (fheroes2 <c>src/fheroes2/castle/castle.h:125-</c>, <c>castle.cpp</c>).
/// </summary>
/// <remarks>
/// M4.1c needs the castle only as a map object with a position, race and owner colour to
/// register the MP2 castle table and the captured-object colours; the full castle model
/// (buildings, garrison, LoadFromMP2, ...) is part of M5/M6.
/// </remarks>
public class Castle : MapPosition
{
    private int _race;
    private PlayerColor _color = PlayerColor.NONE;

    public Castle(int posX, int posY, int race)
    {
        SetCenter(new Point(posX, posY));
        _race = race;
    }

    public int GetRace() => _race;

    public PlayerColor GetColor() => _color;

    public void SetColor(PlayerColor color) => _color = color;

    /// <summary>
    /// <c>Castle::LoadFromMP2</c> (castle.cpp:102-...). The structure is
    /// <c>MP2::MP2_CASTLE_STRUCTURE_SIZE</c> bytes; the full reader belongs to M5. Until then
    /// only the owner colour byte (offset 0: 0..5 = BLUE..PURPLE, 255 = none) is recorded so
    /// that the captured-object colour table matches the reference.
    /// </summary>
    public void LoadFromMP2(byte[] data)
    {
        if (data.Length > 0)
        {
            _color = data[0] switch
            {
                0 => PlayerColor.BLUE,
                1 => PlayerColor.GREEN,
                2 => PlayerColor.RED,
                3 => PlayerColor.YELLOW,
                4 => PlayerColor.ORANGE,
                5 => PlayerColor.PURPLE,
                _ => PlayerColor.NONE,
            };
        }
    }

    /// <summary><c>Castle::isCastle()</c> (castle.h:178-181): built as a castle rather than a town (M5/M6).</summary>
    public bool IsCastle => false;

    private object? _hero;

    /// <summary><c>Castle::GetHero</c> (castle.h:282-285): the hero inside the castle, or null. The Heroes layer is M5.</summary>
    public object? GetHeroObject() => _hero;

    /// <summary><c>Castle::GetHero() == nullptr</c> check shared by the Town Gate / Town Portal AI code.</summary>
    public bool HasHero() => _hero is not null;

    /// <summary>Sets the hero of the castle (the <c>Castle::SetHero</c> / <c>heroes.Heroes::SetMapsObject</c> side, M5).</summary>
    public void SetHeroObject(object? hero) => _hero = hero;
}

/// <summary>
/// <c>AllCastles</c> (fheroes2 <c>src/fheroes2/castle/castle.h:534-593</c>,
/// <c>castle.cpp:2293-2378</c>): the castles of the map and the tile → castle lookup.
/// </summary>
public sealed class AllCastles
{
    private readonly List<Castle> _castles = [];
    private readonly Dictionary<Point, int> _castleTiles = [];

    public void Init() => Clear();

    public void Clear()
    {
        _castles.Clear();
        _castleTiles.Clear();
    }

    public int Size() => _castles.Count;

    public Castle this[int index] => _castles[index];

    public IEnumerable<Castle> All => _castles;

    /// <summary><c>AllCastles::AddCastle</c> (castle.cpp:2293-2335).</summary>
    public void AddCastle(Castle castle)
    {
        _castles.Add(castle);

        int id = _castles.Count - 1;
        Point center = castle.GetCenter();

        // Castle element positions:
        //          +
        //        +++++
        //        +++++
        //        ++X++
        //        ++ ++
        for (int y = -2; y <= 1; ++y)
        {
            for (int x = -2; x <= 2; ++x)
            {
                if (y == 1 && x == 0)
                {
                    // Do not mark a tile below the castle entrance.
                    continue;
                }

                _castleTiles.TryAdd(new Point(center.X + x, center.Y + y), id);
            }
        }

        _castleTiles.TryAdd(new Point(center.X, center.Y - 3), id);
    }

    /// <summary><c>AllCastles::Get</c> (castle.cpp:2337-2347).</summary>
    public Castle? Get(Point position) => _castleTiles.TryGetValue(position, out int id) ? _castles[id] : null;
}
