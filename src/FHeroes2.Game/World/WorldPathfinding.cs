using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// <c>Route::Step</c> (fheroes2 <c>src/fheroes2/heroes/route.h:39-90</c>): one step of a route.
/// </summary>
public readonly record struct RouteStep(int CurrentIndex, int From, int Direction, uint Penalty)
{
    public int GetIndex() => CurrentIndex;
    public int GetFrom() => From;
    public int GetDirection() => Direction;
    public uint GetPenalty() => Penalty;
}

/// <summary>
/// <c>WorldNode</c> (fheroes2 <c>src/fheroes2/world/world_pathfinding.h:33-67</c>): one node of the
/// pathfinding cache.
/// </summary>
public sealed class WorldNode
{
    public int From = -1;
    public uint Cost;
    public uint RemainingMovePoints;

    /// <summary>The AI caches (world_pathfinding.h:42-47).</summary>
    public bool? IsAccessibleForAI;
    public bool? IsAvailableForWalkThroughFromWaterForAI;
    public bool? IsAvailableForWalkThroughFromLandForAI;

    public void Update(int from, uint cost, uint remainingMovePoints)
    {
        From = from;
        Cost = cost;
        RemainingMovePoints = remainingMovePoints;
    }

    public void Reset()
    {
        From = -1;
        Cost = 0;
        RemainingMovePoints = 0;
    }
}

/// <summary>
/// <c>WorldPathfinder</c> (fheroes2 <c>src/fheroes2/world/world_pathfinding.h:70-124</c>,
/// <c>world_pathfinding.cpp:325-441</c>): the shared A* (Dijkstra-like cost) pathfinding core.
/// </summary>
public class WorldPathfinder
{
    public const int SkillLevelExpert = 3; // Skill::Level::EXPERT (skill.h:162-168)

    protected List<WorldNode> _cache = [];
    protected int[] _mapOffset = [];

    protected int _pathStart = -1;
    protected PlayerColor _color = PlayerColor.NONE;
    protected uint _remainingMovePoints;
    protected byte _pathfindingSkill = SkillLevelExpert;

    /// <summary><c>WorldPathfinder::getDistance</c> (world_pathfinding.cpp:325-330).</summary>
    public uint GetDistance(int targetIndex)
    {
        System.Diagnostics.Debug.Assert(targetIndex >= 0 && targetIndex < _cache.Count);
        return _cache[targetIndex].Cost;
    }

    /// <summary><c>WorldPathfinder::getMovementPenalty</c> (world_pathfinding.cpp:332-367).</summary>
    protected virtual uint GetMovementPenalty(int from, int to, int direction)
    {
        World world = World.Get();
        Tile fromTile = world.GetTile(from);
        Tile toTile = world.GetTile(to);

        uint penalty = fromTile.IsRoad() && toTile.IsRoad() ? Ground.RoadPenalty : Ground.GetPenalty(fromTile, _pathfindingSkill);

        // Diagonal movement costs 50% more.
        if (Direction.IsDiagonal(direction))
        {
            penalty = (penalty * 3) / 2;
        }

        // "Last move" logic: if this move is the last one on the current turn, any adjacent tile
        // (straight or diagonal) is reachable as long as the remaining movement points allow
        // moving over the current tile in the straight direction.
        if (GetMaxMovePoints(fromTile.IsWater()) > 0)
        {
            WorldNode node = _cache[from];

            // No dead ends allowed.
            System.Diagnostics.Debug.Assert(from == _pathStart || node.From != -1);

            uint remainingMovePoints = node.RemainingMovePoints;
            uint fromTilePenalty = fromTile.IsRoad() ? Ground.RoadPenalty : Ground.GetPenalty(fromTile, _pathfindingSkill);

            if (remainingMovePoints >= fromTilePenalty && remainingMovePoints < penalty)
            {
                return remainingMovePoints;
            }
        }

        return penalty;
    }

    /// <summary><c>WorldPathfinder::reset</c> (world_pathfinding.cpp:369-389).</summary>
    public virtual void Reset()
    {
        // The optimization below only works correctly for square maps.
        System.Diagnostics.Debug.Assert(World.Get().Width == World.Get().Height);

        int worldSize = World.Get().Size;
        if (_cache.Count != worldSize)
        {
            _cache.Clear();
            for (int i = 0; i < worldSize; ++i)
            {
                _cache.Add(new WorldNode());
            }

            int[] directions = Direction.AllNeighboringDirections;
            _mapOffset = new int[directions.Length];
            for (int i = 0; i < directions.Length; ++i)
            {
                _mapOffset[i] = MapIndex.GetDirectionIndex(0, directions[i]);
            }
        }

        _pathStart = -1;
        _color = PlayerColor.NONE;
        _remainingMovePoints = 0;
        _pathfindingSkill = SkillLevelExpert;
    }

    /// <summary><c>WorldPathfinder::processWorldMap</c> (world_pathfinding.cpp:391-407).</summary>
    protected virtual void ProcessWorldMap()
    {
        System.Diagnostics.Debug.Assert(_cache.Count == World.Get().Size && MapIndex.IsValidAbsIndex(_pathStart));

        foreach (WorldNode node in _cache)
        {
            node.From = -1;
            node.Cost = 0;
            node.RemainingMovePoints = 0;
            node.IsAccessibleForAI = null;
            node.IsAvailableForWalkThroughFromWaterForAI = null;
            node.IsAvailableForWalkThroughFromLandForAI = null;
        }

        _cache[_pathStart].Update(-1, 0, _remainingMovePoints);

        List<int> nodesToExplore = [_pathStart];
        for (int lastProcessedNode = 0; lastProcessedNode < nodesToExplore.Count; ++lastProcessedNode)
        {
            ProcessCurrentNode(nodesToExplore, nodesToExplore[lastProcessedNode]);
        }
    }

    /// <summary><c>WorldPathfinder::checkAdjacentNodes</c> (world_pathfinding.cpp:409-436).</summary>
    protected void CheckAdjacentNodes(List<int> nodesToExplore, int currentNodeIdx)
    {
        int[] directions = Direction.AllNeighboringDirections;
        WorldNode currentNode = _cache[currentNodeIdx];
        uint maxMovePoints = GetMaxMovePoints(World.Get().GetTile(currentNodeIdx).IsWater());

        for (int i = 0; i < directions.Length; ++i)
        {
            if (!MapIndex.IsValidDirection(currentNodeIdx, directions[i]) || !IsMovementAllowed(currentNodeIdx, directions[i]))
            {
                continue;
            }

            int newIndex = currentNodeIdx + _mapOffset[i];
            if (newIndex == _pathStart)
            {
                continue;
            }

            uint movementPenalty = GetMovementPenalty(currentNodeIdx, newIndex, directions[i]);
            uint movementCost = currentNode.Cost + movementPenalty;

            WorldNode newNode = _cache[newIndex];
            if (newNode.From == -1 || newNode.Cost > movementCost)
            {
                newNode.Update(currentNodeIdx, movementCost, SubtractMovePoints(currentNode.RemainingMovePoints, movementPenalty, maxMovePoints));
                nodesToExplore.Add(newIndex);
            }
        }
    }

    /// <summary><c>subtractMovePoints</c> (world_pathfinding.cpp:301-323, anonymous namespace).</summary>
    protected static uint SubtractMovePoints(uint movePoints, uint subtractedMovePoints, uint maxMovePoints)
    {
        // We do not perform pathfinding for a real hero on the map, this is a no-op.
        if (maxMovePoints == 0)
        {
            return 0;
        }

        // This movement takes place at the beginning of a new turn: start with the max movement points.
        if (movePoints < subtractedMovePoints)
        {
            System.Diagnostics.Debug.Assert(maxMovePoints >= subtractedMovePoints);
            return maxMovePoints - subtractedMovePoints;
        }

        // This movement takes place on the same turn.
        return movePoints - subtractedMovePoints;
    }

    /// <summary><c>isMovementAllowedForColor</c> (world_pathfinding.cpp:220-298, anonymous namespace).</summary>
    protected static bool IsMovementAllowedForColor(int from, int direction, PlayerColor color, bool ignoreFog, bool isSummonBoatSpellAvailable)
    {
        World world = World.Get();
        Tile fromTile = world.GetTile(from);
        bool fromWater = fromTile.IsWater();

        if (fromWater)
        {
            int mapWidth = world.Width;
            switch (direction)
            {
                case Direction.TOP_LEFT:
                    System.Diagnostics.Debug.Assert(from >= mapWidth + 1);
                    if (world.GetTile(from - mapWidth - 1).IsWater() && (!world.GetTile(from - 1).IsWater() || !world.GetTile(from - mapWidth).IsWater()))
                    {
                        // It is impossible to sail through the corner formed by the land.
                        return false;
                    }

                    break;
                case Direction.TOP_RIGHT:
                    System.Diagnostics.Debug.Assert(from >= mapWidth && from + 1 < mapWidth * world.Height);
                    if (world.GetTile(from - mapWidth + 1).IsWater() && (!world.GetTile(from + 1).IsWater() || !world.GetTile(from - mapWidth).IsWater()))
                    {
                        return false;
                    }

                    break;
                case Direction.BOTTOM_RIGHT:
                    System.Diagnostics.Debug.Assert(from + mapWidth + 1 < mapWidth * world.Height);
                    if (world.GetTile(from + mapWidth + 1).IsWater() && (!world.GetTile(from + 1).IsWater() || !world.GetTile(from + mapWidth).IsWater()))
                    {
                        return false;
                    }

                    break;
                case Direction.BOTTOM_LEFT:
                    System.Diagnostics.Debug.Assert(from >= 1 && from + mapWidth - 1 < mapWidth * world.Height);
                    if (world.GetTile(from + mapWidth - 1).IsWater() && (!world.GetTile(from - 1).IsWater() || !world.GetTile(from + mapWidth).IsWater()))
                    {
                        return false;
                    }

                    break;
                default:
                    break;
            }
        }

        if (!fromTile.IsPassableTo(direction))
        {
            return false;
        }

        Tile toTile = world.GetTile(MapIndex.GetDirectionIndex(from, direction));

        if (toTile.IsPassableFrom(Direction.Reflect(direction), fromWater, ignoreFog, color))
        {
            return true;
        }

        // Check whether it is possible to get to this tile using the Summon Boat spell.
        if (!isSummonBoatSpellAvailable)
        {
            return false;
        }

        // This only works when moving from the shore to a suitable water tile.
        if (fromWater || !toTile.IsSuitableForSummoningBoat())
        {
            return false;
        }

        // The tile should be reachable from the shore (as if this shore tile were a water tile).
        return toTile.IsPassableFrom(Direction.Reflect(direction), true, ignoreFog, color);
    }

    /// <summary><c>WorldPathfinder::isMovementAllowed</c> (world_pathfinding.cpp:438-441).</summary>
    protected virtual bool IsMovementAllowed(int from, int direction) => IsMovementAllowedForColor(from, direction, _color, false, false);

    protected virtual void ProcessCurrentNode(List<int> nodesToExplore, int currentNodeIdx) => throw new NotSupportedException();

    protected virtual uint GetMaxMovePoints(bool onWater) => 0;

    /// <summary><c>isTileAvailableForWalkThrough</c> (world_pathfinding.cpp:57-70, anonymous namespace).</summary>
    protected static bool IsTileAvailableForWalkThrough(int tileIndex, bool fromWater)
    {
        Tile tile = World.Get().GetTile(tileIndex);
        Mp2ObjectType objectType = tile.GetMainObjectType();

        if (objectType == Mp2ObjectType.Hero || objectType == Mp2ObjectType.Monster || objectType == Mp2ObjectType.Boat)
        {
            return false;
        }

        if (Mp2.IsPickupObject(objectType) || Mp2.IsInGameActionObject(objectType, fromWater))
        {
            return false;
        }

        return fromWater == tile.IsWater();
    }
}

/// <summary>
/// <c>PlayerWorldPathfinder</c> (fheroes2 <c>src/fheroes2/world/world_pathfinding.h:126-151</c>,
/// <c>world_pathfinding.cpp:443-541</c>): the pathfinder for a human player's hero. The hero
/// properties are passed explicitly (reEvaluateIfNeeded) because the Heroes class is ported in M5.
/// </summary>
public sealed class PlayerWorldPathfinder : WorldPathfinder
{
    private uint _maxMovePoints;

    /// <summary><c>PlayerWorldPathfinder::reset</c> (world_pathfinding.cpp:443-448).</summary>
    public override void Reset()
    {
        base.Reset();
        _maxMovePoints = 0;
    }

    /// <summary>
    /// <c>PlayerWorldPathfinder::reEvaluateIfNeeded( const Heroes &amp; hero )</c>
    /// (world_pathfinding.cpp:450-461). The hero values (hero.GetIndex(), hero.GetColor(),
    /// hero.GetMovePoints(), hero.GetLevelSkill(PATHFINDING), hero.GetMaxMovePoints()) are
    /// passed as parameters until Heroes is ported in M5.
    /// </summary>
    public void ReEvaluateIfNeeded(int heroIndex, PlayerColor color, uint remainingMovePoints, byte pathfindingSkill, uint maxMovePoints)
    {
        bool changed = _pathStart != heroIndex || _color != color || _remainingMovePoints != remainingMovePoints || _pathfindingSkill != pathfindingSkill
            || _maxMovePoints != maxMovePoints;

        if (changed)
        {
            _pathStart = heroIndex;
            _color = color;
            _remainingMovePoints = remainingMovePoints;
            _pathfindingSkill = pathfindingSkill;
            _maxMovePoints = maxMovePoints;

            ProcessWorldMap();
        }
    }

    /// <summary><c>PlayerWorldPathfinder::buildPath</c> (world_pathfinding.cpp:463-498).</summary>
    public List<RouteStep> BuildPath(int targetIndex)
    {
        System.Diagnostics.Debug.Assert(_cache.Count == World.Get().Size && MapIndex.IsValidAbsIndex(_pathStart) && MapIndex.IsValidAbsIndex(targetIndex));

        List<RouteStep> path = [];

        // Destination is not reachable.
        if (_cache[targetIndex].Cost == 0)
        {
            return path;
        }

        int currentNode = targetIndex;
        while (currentNode != _pathStart)
        {
            WorldNode node = _cache[currentNode];
            uint cost = node.Cost - _cache[node.From].Cost;
            path.Insert(0, new RouteStep(currentNode, node.From, MapIndex.GetDirection(node.From, currentNode), cost));
            currentNode = node.From;
        }

        return path;
    }

    /// <summary><c>PlayerWorldPathfinder::processCurrentNode</c> (world_pathfinding.cpp:500-536).</summary>
    protected override void ProcessCurrentNode(List<int> nodesToExplore, int currentNodeIdx)
    {
        bool isFirstNode = currentNodeIdx == _pathStart;
        WorldNode currentNode = _cache[currentNodeIdx];
        bool fromWater = World.Get().GetTile(_pathStart).IsWater();

        if (!isFirstNode && !IsTileAvailableForWalkThrough(currentNodeIdx, fromWater))
        {
            return;
        }

        List<int> monsters = MapProtection.GetMonstersProtectingTile(currentNodeIdx);

        // If the current tile is protected by monsters (and not the starting tile), the hero
        // can only move towards one of the neighboring monsters.
        if (!isFirstNode && monsters.Count != 0)
        {
            uint maxMovePoints = GetMaxMovePoints(fromWater);

            foreach (int monsterIndex in monsters)
            {
                int direction = MapIndex.GetDirection(currentNodeIdx, monsterIndex);

                if (direction == Direction.UNKNOWN || direction == Direction.CENTER || !IsMovementAllowed(currentNodeIdx, direction))
                {
                    continue;
                }

                uint movementPenalty = GetMovementPenalty(currentNodeIdx, monsterIndex, direction);
                uint movementCost = currentNode.Cost + movementPenalty;

                WorldNode monsterNode = _cache[monsterIndex];
                if (monsterNode.From == -1 || monsterNode.Cost > movementCost)
                {
                    monsterNode.Update(currentNodeIdx, movementCost, SubtractMovePoints(currentNode.RemainingMovePoints, movementPenalty, maxMovePoints));
                }
            }
        }
        else
        {
            CheckAdjacentNodes(nodesToExplore, currentNodeIdx);
        }
    }

    /// <summary><c>PlayerWorldPathfinder::getMaxMovePoints</c> (world_pathfinding.cpp:538-541).</summary>
    protected override uint GetMaxMovePoints(bool onWater) => _maxMovePoints;
}

/// <summary>
/// <c>AIWorldPathfinder</c> (fheroes2 <c>src/fheroes2/world/world_pathfinding.h:153-277</c>,
/// <c>world_pathfinding.cpp:543-1434</c>): the pathfinder for AI-controlled heroes. Both the
/// map-level methods (<c>reEvaluateIfNeeded(start,color,armyStrength,skill)</c>,
/// <c>processCurrentNode</c>, <c>getMovementPenalty</c>, <c>buildPath</c>,
/// <c>buildDimensionDoorPath</c>, <c>getDistance</c>) and the hero methods
/// (<c>reEvaluateIfNeeded( const Heroes &amp; )</c>, <c>getFogDiscoveryTile</c>,
/// <c>getNearestTileToMove</c>, <c>isHeroPossiblyBlockingWay</c>, <c>getObjectsOnTheWay</c>)
/// are ported here. The hero state comes from the minimal M4.4d <see cref="Heroes"/> object
/// (the full hero model is M5.1).
/// </summary>
public sealed class AIWorldPathfinder : WorldPathfinder
{
    /// <summary>
    /// The <c>static Army tileArmy</c> cache inside the
    /// <c>isTileAvailableForWalkThroughForAIWithArmy</c> lambda (world_pathfinding.cpp:84-85).
    /// </summary>
    private static readonly ArmyFromTile TileArmy = new();

    private int _patrolCenter = -1;
    private uint _patrolDistance;
    private uint _maxMovePointsOnLand;
    private uint _maxMovePointsOnWater;
    private uint _remainingSpellPoints;
    private uint _maxSpellPoints;
    private uint _dimensionDoorSpCost;
    private uint _dimensionDoorNumOfUses;
    private double _armyStrength = -1.0;
    private bool _isOnPatrol;
    private bool _isArtifactsBagFull;
    private bool _isEquippedWithSpellBook;
    private bool _isSummonBoatSpellAvailable;
    private bool _isDimensionDoorSpellAvailable;

    private int _townGateCastleIndex = -1;
    private List<int> _townPortalCastleIndexes = [];

    private double _minimalArmyStrengthAdvantage = 1.0;
    private double _spellPointsReserveRatio = 0.5;

    public double GetMinimalArmyStrengthAdvantage() => _minimalArmyStrengthAdvantage;
    public double GetSpellPointsReserveRatio() => _spellPointsReserveRatio;

    /// <summary><c>AIWorldPathfinder::reset</c> (world_pathfinding.cpp:543-564).</summary>
    public override void Reset()
    {
        base.Reset();

        _patrolCenter = -1;
        _patrolDistance = 0;
        _maxMovePointsOnLand = 0;
        _maxMovePointsOnWater = 0;
        _remainingSpellPoints = 0;
        _maxSpellPoints = 0;
        _dimensionDoorSpCost = 0;
        _dimensionDoorNumOfUses = 0;
        _armyStrength = -1.0;
        _isOnPatrol = false;
        _isArtifactsBagFull = false;
        _isEquippedWithSpellBook = false;
        _isSummonBoatSpellAvailable = false;
        _isDimensionDoorSpellAvailable = false;

        _townGateCastleIndex = -1;
        _townPortalCastleIndexes.Clear();
    }

    /// <summary>
    /// <c>AIWorldPathfinder::reEvaluateIfNeeded( const int start, const PlayerColor color,
    /// const double armyStrength, const uint8_t skill )</c> (world_pathfinding.cpp:648-662).
    /// </summary>
    public void ReEvaluateIfNeeded(int start, PlayerColor color, double armyStrength, byte skill = SkillLevelExpert)
    {
        bool changed = _pathStart != start || _color != color || _remainingMovePoints != 0 || _pathfindingSkill != skill || _patrolCenter != -1
            || _patrolDistance != 0 || _maxMovePointsOnLand != 0 || _maxMovePointsOnWater != 0 || _remainingSpellPoints != 0 || _maxSpellPoints != 0
            || _dimensionDoorSpCost != 0 || _dimensionDoorNumOfUses != 0 || Math.Abs(_armyStrength - armyStrength) > 1e-12 || _isOnPatrol
            || _isArtifactsBagFull || _isEquippedWithSpellBook || _isSummonBoatSpellAvailable || _isDimensionDoorSpellAvailable || _townGateCastleIndex != -1
            || _townPortalCastleIndexes.Count != 0;

        if (changed)
        {
            _pathStart = start;
            _color = color;
            _remainingMovePoints = 0;
            _pathfindingSkill = skill;
            _patrolCenter = -1;
            _patrolDistance = 0;
            _maxMovePointsOnLand = 0;
            _maxMovePointsOnWater = 0;
            _remainingSpellPoints = 0;
            _maxSpellPoints = 0;
            _dimensionDoorSpCost = 0;
            _dimensionDoorNumOfUses = 0;
            _armyStrength = armyStrength;
            _isOnPatrol = false;
            _isArtifactsBagFull = false;
            _isEquippedWithSpellBook = false;
            _isSummonBoatSpellAvailable = false;
            _isDimensionDoorSpellAvailable = false;
            _townGateCastleIndex = -1;
            _townPortalCastleIndexes.Clear();

            ProcessWorldMap();
        }
    }

    /// <summary>
    /// <c>AIWorldPathfinder::reEvaluateIfNeeded( const Heroes &amp; hero )</c>
    /// (world_pathfinding.cpp:566-646): computes the hero derived settings (spell points,
    /// Summon Boat / Dimension Door availability, Town Gate / Town Portal castle indexes,
    /// movement points, pathfinding skill, patrol state, army strength, ...) and recomputes
    /// the world map only when any of them changed.
    /// </summary>
    public void ReEvaluateIfNeeded(Heroes hero)
    {
        bool isSummonBoatSpellAvailable = false;
        if (hero.HaveSpell(Spell.SUMMONBOAT)
            && !(hero.GetSpellPoints() < Spell.SpellPoints(Spell.SUMMONBOAT, hero) + (hero.GetMaxSpellPoints() * _spellPointsReserveRatio)))
        {
            isSummonBoatSpellAvailable = SpellInfo.GetSummonableBoat(hero) != -1;
        }

        // The availability of a SP reserve for the use of this spell is not checked here
        // because the need for a reserve depends on the end point of the hero's DD route.
        bool isDimensionDoorSpellAvailable = hero.HaveSpell(Spell.DIMENSIONDOOR);

        int townGateCastleIndex = -1;
        if (hero.CanCastSpell(Spell.TOWNGATE)
            && !(hero.GetSpellPoints() < Spell.SpellPoints(Spell.TOWNGATE, hero) + (hero.GetMaxSpellPoints() * _spellPointsReserveRatio)))
        {
            Castle? castle = SpellInfo.GetNearestCastleTownGate(hero);
            System.Diagnostics.Debug.Assert(castle is not null && !castle.HasHero());
            townGateCastleIndex = castle is not null ? castle.GetIndex() : -1;
        }

        List<int> townPortalCastleIndexes = [];
        if (hero.CanCastSpell(Spell.TOWNPORTAL)
            && !(hero.GetSpellPoints() < Spell.SpellPoints(Spell.TOWNPORTAL, hero) + (hero.GetMaxSpellPoints() * _spellPointsReserveRatio)))
        {
            foreach (Castle castle in hero.GetKingdom().GetCastles())
            {
                System.Diagnostics.Debug.Assert(castle is not null);

                if (!castle.HasHero())
                {
                    townPortalCastleIndexes.Add(castle.GetIndex());
                }
            }
        }

        int newPathStart = hero.GetIndex();
        PlayerColor newColor = hero.GetColor();
        uint newRemainingMovePoints = hero.GetMovePoints();
        byte newPathfindingSkill = (byte)hero.GetLevelSkill(SecondarySkill.PATHFINDING);
        int newPatrolCenter = MapIndex.GetIndexFromAbsPoint(hero.GetPatrolCenter());
        uint newPatrolDistance = hero.GetPatrolDistance();
        uint newMaxMovePointsOnLand = hero.GetMaxMovePoints(false);
        uint newMaxMovePointsOnWater = hero.GetMaxMovePoints(true);
        uint newRemainingSpellPoints = hero.GetSpellPoints();
        uint newMaxSpellPoints = hero.GetMaxSpellPoints();
        uint newDimensionDoorSpCost = Spell.SpellPoints(Spell.DIMENSIONDOOR, hero);
        uint newDimensionDoorNumOfUses = hero.GetDimensionDoorUses();
        double newArmyStrength = hero.GetArmy().GetStrength();
        bool newIsOnPatrol = hero.Modes(Heroes.PATROL);
        bool newIsArtifactsBagFull = hero.IsFullBagArtifacts();
        bool newIsEquippedWithSpellBook = hero.HaveSpellBook();

        bool changed = _pathStart != newPathStart || _color != newColor || _remainingMovePoints != newRemainingMovePoints
            || _pathfindingSkill != newPathfindingSkill || _patrolCenter != newPatrolCenter || _patrolDistance != newPatrolDistance
            || _maxMovePointsOnLand != newMaxMovePointsOnLand || _maxMovePointsOnWater != newMaxMovePointsOnWater
            || _remainingSpellPoints != newRemainingSpellPoints || _maxSpellPoints != newMaxSpellPoints
            || _dimensionDoorSpCost != newDimensionDoorSpCost || _dimensionDoorNumOfUses != newDimensionDoorNumOfUses
            || _armyStrength != newArmyStrength || _isOnPatrol != newIsOnPatrol || _isArtifactsBagFull != newIsArtifactsBagFull
            || _isEquippedWithSpellBook != newIsEquippedWithSpellBook || _isSummonBoatSpellAvailable != isSummonBoatSpellAvailable
            || _isDimensionDoorSpellAvailable != isDimensionDoorSpellAvailable || _townGateCastleIndex != townGateCastleIndex
            || !_townPortalCastleIndexes.SequenceEqual(townPortalCastleIndexes);

        if (changed)
        {
            _pathStart = newPathStart;
            _color = newColor;
            _remainingMovePoints = newRemainingMovePoints;
            _pathfindingSkill = newPathfindingSkill;
            _patrolCenter = newPatrolCenter;
            _patrolDistance = newPatrolDistance;
            _maxMovePointsOnLand = newMaxMovePointsOnLand;
            _maxMovePointsOnWater = newMaxMovePointsOnWater;
            _remainingSpellPoints = newRemainingSpellPoints;
            _maxSpellPoints = newMaxSpellPoints;
            _dimensionDoorSpCost = newDimensionDoorSpCost;
            _dimensionDoorNumOfUses = newDimensionDoorNumOfUses;
            _armyStrength = newArmyStrength;
            _isOnPatrol = newIsOnPatrol;
            _isArtifactsBagFull = newIsArtifactsBagFull;
            _isEquippedWithSpellBook = newIsEquippedWithSpellBook;
            _isSummonBoatSpellAvailable = isSummonBoatSpellAvailable;
            _isDimensionDoorSpellAvailable = isDimensionDoorSpellAvailable;
            _townGateCastleIndex = townGateCastleIndex;
            _townPortalCastleIndexes.Clear();
            _townPortalCastleIndexes.AddRange(townPortalCastleIndexes);

            ProcessWorldMap();
        }
    }

    /// <summary><c>AIWorldPathfinder::isTileAccessibleForAI</c> (world_pathfinding.cpp:664-672).</summary>
    private bool IsTileAccessibleForAI(int tileIndex)
    {
        WorldNode node = _cache[tileIndex];
        if (node.IsAccessibleForAI is null)
        {
            node.IsAccessibleForAI = IsTileAccessibleForAIWithArmy(tileIndex, _armyStrength, _minimalArmyStrengthAdvantage);
        }

        return node.IsAccessibleForAI.Value;
    }

    /// <summary><c>isTileAccessibleForAIWithArmy</c> (world_pathfinding.cpp:293-303, anonymous namespace).</summary>
    private static bool IsTileAccessibleForAIWithArmy(int tileIndex, double armyStrength, double minimalAdvantage)
    {
        // Tiles with monsters are considered accessible regardless of the monsters' power,
        // high-level AI logic will decide what to do with them.
        if (World.Get().GetTile(tileIndex).GetMainObjectType() == Mp2ObjectType.Monster)
        {
            return true;
        }

        // Tiles guarded by too powerful wandering monsters are considered inaccessible.
        return !MapProtection.IsTileProtectionStrongerThan(tileIndex, armyStrength / minimalAdvantage);
    }

    /// <summary><c>AIWorldPathfinder::isTileAvailableForWalkThroughForAI</c> (world_pathfinding.cpp:674-684).</summary>
    private bool IsTileAvailableForWalkThroughForAI(int tileIndex, bool fromWater)
    {
        WorldNode node = _cache[tileIndex];
        bool? cached = fromWater ? node.IsAvailableForWalkThroughFromWaterForAI : node.IsAvailableForWalkThroughFromLandForAI;
        if (cached is null)
        {
            cached = IsTileAvailableForWalkThroughForAIWithArmy(tileIndex, fromWater, _color, _isArtifactsBagFull, _isEquippedWithSpellBook, _armyStrength,
                _minimalArmyStrengthAdvantage);
            if (fromWater)
            {
                node.IsAvailableForWalkThroughFromWaterForAI = cached;
            }
            else
            {
                node.IsAvailableForWalkThroughFromLandForAI = cached;
            }
        }

        return cached.Value;
    }

    /// <summary><c>isTileAvailableForWalkThroughForAIWithArmy</c> (world_pathfinding.cpp:74-218, anonymous namespace).</summary>
    private static bool IsTileAvailableForWalkThroughForAIWithArmy(int tileIndex, bool fromWater, PlayerColor color, bool isArtifactsBagFull,
                                                                    bool isEquippedWithSpellBook, double armyStrength, double minimalAdvantage)
    {
        World world = World.Get();
        Tile tile = world.GetTile(tileIndex);
        Mp2ObjectType objectType = tile.GetMainObjectType();

        // world_pathfinding.cpp:82-94: the tile army cache. A friendly / own army guarding the
        // tile is always passable, otherwise the tile army strength is compared.
        bool CheckTileArmy()
        {
            TileArmy.SetFromTile(tile);

            PlayerColor tileArmyColor = TileArmy.GetColor();
            // Tile can be guarded by our own or a friendly army.
            if (color == tileArmyColor || Players.IsFriends(color, (int)tileArmyColor))
            {
                return true;
            }

            return TileArmy.GetStrength() * minimalAdvantage <= armyStrength;
        }

        // Enemy heroes can be defeated and passed through.
        if (objectType == Mp2ObjectType.Hero)
        {
            System.Diagnostics.Debug.Assert((PlayerColors.All & (int)color) != 0);

            bool toWater = tile.IsWater();

            // Heroes on the water can only be attacked from the nearby shore.
            if (fromWater != toWater)
            {
                System.Diagnostics.Debug.Assert(!fromWater && toWater);
                return false;
            }

            Heroes? otherHero = tile.GetHero();
            System.Diagnostics.Debug.Assert(otherHero is not null);
            if (otherHero is null)
            {
                return false;
            }

            // Friendly heroes cannot be passed through.
            if (otherHero.IsFriends(color))
            {
                return false;
            }

            // Heroes in castles cannot be passed through.
            if (otherHero.InCastle() is not null)
            {
                return false;
            }

            // WINS_HERO victory condition does not apply to AI-controlled players, we have to
            // keep this hero alive for the human player.
            if (ReferenceEquals(otherHero, world.GetHeroesCondWins()))
            {
                return false;
            }

            return otherHero.GetArmy().GetStrength() * minimalAdvantage <= armyStrength;
        }

        // Pickupable objects (including artifacts) can be picked up and passed through.
        if (Mp2.IsPickupObject(objectType))
        {
            // Genie Lamp is special: there may not be enough money to hire all the genies.
            if (objectType == Mp2ObjectType.GenieLamp)
            {
                return false;
            }

            if (!Mp2.IsArtifactObject(objectType))
            {
                return true;
            }

            Artifact art = MapsTilesHelper.GetArtifactFromTile(tile);
            if (!art.IsValid)
            {
                return true;
            }

            if (objectType != Mp2ObjectType.Artifact)
            {
                return true;
            }

            if (isArtifactsBagFull)
            {
                return false;
            }

            if (art.Id == Artifact.MAGIC_BOOK && isEquippedWithSpellBook)
            {
                return false;
            }

            ArtifactCaptureCondition condition = MapsTilesHelper.GetArtifactCaptureCondition(tile);
            switch (condition)
            {
                case ArtifactCaptureCondition.PAY_2000_GOLD:
                case ArtifactCaptureCondition.PAY_2500_GOLD_AND_3_RESOURCES:
                case ArtifactCaptureCondition.PAY_3000_GOLD_AND_5_RESOURCES:
                case ArtifactCaptureCondition.HAVE_WISDOM_SKILL:
                case ArtifactCaptureCondition.HAVE_LEADERSHIP_SKILL:
                    return false;
                default:
                    break;
            }

            // Artifact may be guarded, check the power of guardians.
            return CheckTileArmy();
        }

        // Monsters can be defeated and passed through.
        if (objectType == Mp2ObjectType.Monster)
        {
            return CheckTileArmy();
        }

        // AI may have the key for the barrier.
        if (objectType == Mp2ObjectType.Barrier)
        {
            return world.GetKingdom(color).IsTravellerTentVisited(MapsTilesHelper.GetBarrierColorFromTile(tile));
        }

        // AI can use boats to overcome water obstacles.
        if (objectType == Mp2ObjectType.Boat)
        {
            System.Diagnostics.Debug.Assert(!fromWater && tile.IsWater());
            return true;
        }

        // If we can't step on this tile, then it cannot be passed through.
        if (Mp2.IsNeedStayFront(objectType))
        {
            return false;
        }

        // The castle tile can be passed through if it is our castle.
        if (objectType == Mp2ObjectType.Castle)
        {
            return color == MapsTilesHelper.GetColorFromTile(tile);
        }

        // If we can step on this tile, but it is protected by monsters and it is impossible to
        // refuse a fight, then it can be passed through if we manage to defeat the monsters.
        if (Mp2.IsBattleMandatoryIfObjectIsProtected(objectType))
        {
            return CheckTileArmy();
        }

        return true;
    }

    /// <summary><c>AIWorldPathfinder::processWorldMap</c> (world_pathfinding.cpp:686-726).</summary>
    protected override void ProcessWorldMap()
    {
        System.Diagnostics.Debug.Assert(_cache.Count == World.Get().Size && MapIndex.IsValidAbsIndex(_pathStart));

        foreach (WorldNode node in _cache)
        {
            node.From = -1;
            node.Cost = 0;
            node.RemainingMovePoints = 0;
            node.IsAccessibleForAI = null;
            node.IsAvailableForWalkThroughFromWaterForAI = null;
            node.IsAvailableForWalkThroughFromLandForAI = null;
        }

        _cache[_pathStart].Update(-1, 0, _remainingMovePoints);

        List<int> nodesToExplore = [_pathStart];

        void ProcessTownPortal(uint spellMovePoints, int castleIndex)
        {
            System.Diagnostics.Debug.Assert(castleIndex >= 0 && castleIndex < _cache.Count);
            System.Diagnostics.Debug.Assert(castleIndex != _pathStart && _cache[castleIndex].From == -1);

            uint cost = spellMovePoints;
            uint remaining = _remainingMovePoints < cost ? 0u : _remainingMovePoints - cost;
            _cache[castleIndex].Update(_pathStart, cost, remaining);
            nodesToExplore.Add(castleIndex);
        }

        if (_townGateCastleIndex != -1)
        {
            ProcessTownPortal(Spell.MovePoints(Spell.TOWNGATE), _townGateCastleIndex);
        }

        foreach (int idx in _townPortalCastleIndexes)
        {
            if (idx == _townGateCastleIndex)
            {
                continue;
            }

            ProcessTownPortal(Spell.MovePoints(Spell.TOWNPORTAL), idx);
        }

        for (int lastProcessedNode = 0; lastProcessedNode < nodesToExplore.Count; ++lastProcessedNode)
        {
            ProcessCurrentNode(nodesToExplore, nodesToExplore[lastProcessedNode]);
        }
    }

    /// <summary><c>AIWorldPathfinder::isMovementAllowed</c> (world_pathfinding.cpp:728-731).</summary>
    protected override bool IsMovementAllowed(int from, int direction) =>
        IsMovementAllowedForColor(from, direction, _color, false, _isSummonBoatSpellAvailable);

    /// <summary><c>AIWorldPathfinder::processCurrentNode</c> (world_pathfinding.cpp:733-807).</summary>
    protected override void ProcessCurrentNode(List<int> nodesToExplore, int currentNodeIdx)
    {
        World world = World.Get();
        bool isFirstNode = currentNodeIdx == _pathStart;
        WorldNode currentNode = _cache[currentNodeIdx];

        // Always allow movement from the starting point.
        if (!isFirstNode)
        {
            bool isTileAccessible = IsTileAccessible(currentNodeIdx);
            if (!isTileAccessible)
            {
                // If we can't move here, then reset the node.
                currentNode.Reset();
                return;
            }

            System.Diagnostics.Debug.Assert(currentNode.From != -1);

            bool fromWater = world.GetTile(currentNode.From).IsWater();
            if (!IsTileAvailableForWalkThroughForAI(currentNodeIdx, fromWater))
            {
                return;
            }
        }

        Mp2ObjectType mainObjectType = world.GetTile(currentNodeIdx).GetMainObjectType(false);

        if (mainObjectType == Mp2ObjectType.StoneLiths || mainObjectType == Mp2ObjectType.Whirlpool)
        {
            List<int> teleports = [];

            // We shouldn't use a teleport at the starting tile.
            if (!isFirstNode)
            {
                teleports = mainObjectType == Mp2ObjectType.StoneLiths ? world.GetTeleportEndPoints(currentNodeIdx) : world.GetWhirlpoolEndPoints(currentNodeIdx);
                if (teleports.Count == 0)
                {
                    teleports = world.GetWhirlpoolEndPoints(currentNodeIdx);
                }
            }

            // Special case: movement via teleport.
            foreach (int teleportIdx in teleports)
            {
                if (teleportIdx == _pathStart)
                {
                    continue;
                }

                WorldNode teleportNode = _cache[teleportIdx];
                if (teleportNode.From == -1 || teleportNode.Cost > currentNode.Cost)
                {
                    teleportNode.Update(currentNodeIdx, currentNode.Cost, currentNode.RemainingMovePoints);
                    nodesToExplore.Add(teleportIdx);
                }
            }

            // Do not check the adjacent nodes if we came to the tile with a teleport from a
            // neighbouring tile (and are going to use it for teleportation).
            if (teleports.Count != 0 && !teleports.Contains(currentNode.From))
            {
                return;
            }
        }

        CheckAdjacentNodes(nodesToExplore, currentNodeIdx);

        bool IsTileAccessible(int tileIndex) => IsTileAccessibleForAI(tileIndex);
    }

    /// <summary><c>AIWorldPathfinder::getMaxMovePoints</c> (world_pathfinding.cpp:809-812).</summary>
    protected override uint GetMaxMovePoints(bool onWater) => onWater ? _maxMovePointsOnWater : _maxMovePointsOnLand;

    /// <summary><c>AIWorldPathfinder::getMovementPenalty</c> (world_pathfinding.cpp:814-884).</summary>
    protected override uint GetMovementPenalty(int from, int to, int direction)
    {
        World world = World.Get();
        Tile fromTile = world.GetTile(from);

        uint defaultPenalty;
        {
            uint regularPenalty = base.GetMovementPenalty(from, to, direction);

            if (from == _pathStart)
            {
                defaultPenalty = regularPenalty;
            }
            else
            {
                Mp2ObjectType objectType = fromTile.GetMainObjectType();
                if (!Mp2.IsNeedStayFront(objectType) || objectType == Mp2ObjectType.Boat)
                {
                    defaultPenalty = regularPenalty;
                }
                else
                {
                    WorldNode node = _cache[from];

                    // No dead ends allowed.
                    System.Diagnostics.Debug.Assert(node.From != -1);

                    int prevStepDirection = MapIndex.GetDirection(node.From, from);
                    System.Diagnostics.Debug.Assert(prevStepDirection != Direction.UNKNOWN && prevStepDirection != Direction.CENTER);

                    // An additional penalty when moving from a tile containing an object that is
                    // removed on interaction.
                    defaultPenalty = regularPenalty + base.GetMovementPenalty(node.From, from, prevStepDirection);
                }
            }
        }

        uint maxMovePoints = GetMaxMovePoints(fromTile.IsWater());
        System.Diagnostics.Debug.Assert(maxMovePoints == 0 || defaultPenalty <= maxMovePoints);

        // AI-controlled hero overcomes water obstacles using boats.
        if (maxMovePoints > 0)
        {
            WorldNode node = _cache[from];
            System.Diagnostics.Debug.Assert(from == _pathStart || node.From != -1);

            Tile toTile = world.GetTile(to);
            bool isComesOnBoard = !fromTile.IsWater() && (toTile.GetMainObjectType() == Mp2ObjectType.Boat || toTile.IsSuitableForSummoningBoat());
            bool isDisembarks = fromTile.IsWater() && toTile.IsSuitableForDisembarkation();

            if (isComesOnBoard || isDisembarks)
            {
                if (defaultPenalty > node.RemainingMovePoints)
                {
                    return maxMovePoints;
                }

                return node.RemainingMovePoints;
            }
        }

        return defaultPenalty;
    }

    /// <summary>
    /// <c>AIWorldPathfinder::getFogDiscoveryTile( const Heroes &amp; hero )</c>
    /// (world_pathfinding.cpp:886-966): the best accessible tile that reveals the fog of war.
    /// The bool of the result is true when a neighbouring tile of the chosen tile is covered
    /// with fog (the first, cheap pass), false when the tile was chosen because it borders an
    /// inaccessible tile (which may hide unexplored tiles behind it).
    /// </summary>
    public (int Index, bool AdjacentToFog) GetFogDiscoveryTile(Heroes hero)
    {
        ReEvaluateIfNeeded(hero);

        int scoutingDistance = hero.GetScoutingDistance();

        // First, consider the accessible tiles, one of the neighboring tiles of which is covered
        // with fog. Most likely, some of these neighboring tiles are also accessible.
        {
            int bestTileIdx = FindBestFogDiscoveryTile(scoutingDistance, tileIdx => World.Get().GetTile(tileIdx).IsFog(_color));
            if (bestTileIdx != -1)
            {
                return (bestTileIdx, true);
            }
        }

        // If we are unlucky, then we need to do the heavy lifting and consider the accessible
        // tiles that have at least one neighboring tile that is inaccessible to the hero.
        {
            int bestTileIdx = FindBestFogDiscoveryTile(scoutingDistance, tileIdx => _cache[tileIdx].Cost == 0);
            if (bestTileIdx != -1)
            {
                return (bestTileIdx, false);
            }
        }

        return (-1, false);
    }

    /// <summary>The <c>findBestTile</c> lambda of <c>AIWorldPathfinder::getFogDiscoveryTile</c> (world_pathfinding.cpp:890-946).</summary>
    private int FindBestFogDiscoveryTile(int scoutingDistance, Func<int, bool> nearbyTilePredicate)
    {
        int[] directions = Direction.AllNeighboringDirections;

        int bestIndex = -1;
        uint bestCost = uint.MaxValue;
        int bestTilesToReveal = 0;

        for (int idx = 0; idx < _cache.Count; ++idx)
        {
            uint nodeCost = _cache[idx].Cost;
            if (nodeCost == 0)
            {
                continue;
            }

            int tileIdx = idx;
            if (!Mp2.IsSafeForFogDiscoveryObject(World.Get().GetTile(tileIdx).GetMainObjectType(true)))
            {
                continue;
            }

            bool isTileSuitable = false;
            for (int i = 0; i < directions.Length; ++i)
            {
                if (!MapIndex.IsValidDirection(tileIdx, directions[i]))
                {
                    continue;
                }

                if (!nearbyTilePredicate(tileIdx + _mapOffset[i]))
                {
                    continue;
                }

                isTileSuitable = true;
                break;
            }

            if (!isTileSuitable)
            {
                continue;
            }

            int tilesToReveal = MapIndex.GetFogTileCountToBeRevealed(tileIdx, scoutingDistance, _color);
            System.Diagnostics.Debug.Assert(tilesToReveal >= 0);

            if (tilesToReveal == 0)
            {
                continue;
            }

            if (nodeCost < bestCost || (nodeCost == bestCost && tilesToReveal > bestTilesToReveal))
            {
                bestIndex = tileIdx;
                bestCost = nodeCost;
                bestTilesToReveal = tilesToReveal;
            }
        }

        return bestIndex;
    }

    /// <summary><c>AIWorldPathfinder::getNearestTileToMove( const Heroes &amp; hero )</c> (world_pathfinding.cpp:968-1003).</summary>
    public int GetNearestTileToMove(Heroes hero)
    {
        // Paths have to be pre-calculated to find a spot where we're able to move.
        ReEvaluateIfNeeded(hero);

        int start = hero.GetIndex();

        // We have to shuffle directions to avoid cases when heroes repeat the same steps again and again.
        int[] directions = [.. Direction.AllNeighboringDirections];
        FHeroes2.Core.Random.Rand.Shuffle(directions);

        for (int i = 0; i < directions.Length; ++i)
        {
            if (!MapIndex.IsValidDirection(start, directions[i]))
            {
                continue;
            }

            int newIndex = MapIndex.GetDirectionIndex(start, directions[i]);
            if (newIndex == start)
            {
                continue;
            }

            // Don't go onto action objects as they might be castles or dwellings with guards.
            if (Mp2.IsInGameActionObject(World.Get().GetTile(newIndex).GetMainObjectType(true)))
            {
                continue;
            }

            WorldNode node = _cache[newIndex];

            // Tile is directly reachable (in one move) and the hero has enough army to defeat potential guards.
            if (node.Cost > 0 && node.From == start)
            {
                return newIndex;
            }
        }

        return -1;
    }

    /// <summary><c>AIWorldPathfinder::isHeroPossiblyBlockingWay( const Heroes &amp; hero )</c> (world_pathfinding.cpp:1005-1160).</summary>
    public bool IsHeroPossiblyBlockingWay(Heroes hero)
    {
        int heroIndex = hero.GetIndex();
        PlayerColor heroColor = hero.GetColor();

        bool IsReachableDirection(int direction)
        {
            if (!MapIndex.IsValidDirection(heroIndex, direction))
            {
                return false;
            }

            if (!IsMovementAllowedForColor(heroIndex, direction, heroColor, false, false))
            {
                return false;
            }

            return true;
        }

        bool leftReachable = IsReachableDirection(Direction.LEFT);
        bool rightReachable = IsReachableDirection(Direction.RIGHT);
        bool topReachable = IsReachableDirection(Direction.TOP);
        bool bottomReachable = IsReachableDirection(Direction.BOTTOM);
        bool topLeftReachable = IsReachableDirection(Direction.TOP_LEFT);
        bool topRightReachable = IsReachableDirection(Direction.TOP_RIGHT);
        bool bottomLeftReachable = IsReachableDirection(Direction.BOTTOM_LEFT);
        bool bottomRightReachable = IsReachableDirection(Direction.BOTTOM_RIGHT);

        // There are multiple cases when a hero might block way.
        // H - hero, x - unreachable tile, r - always reachable tile, o - optionally reachable tile.

        // |   | r |   |
        // | x | H | x |
        // |   | r |   |
        if (topReachable && bottomReachable && !leftReachable && !rightReachable)
        {
            return true;
        }

        // |   | x |   |
        // | r | H | r |
        // |   | x |   |
        if (leftReachable && rightReachable && !topReachable && !bottomReachable)
        {
            return true;
        }

        // | x | o |   |
        // | r | H | o |
        // |   | x |   |
        if (leftReachable && (topReachable || rightReachable) && !topLeftReachable && !bottomReachable)
        {
            return true;
        }

        // |   | o | x |
        // | o | H | r |
        // |   | x |   |
        if (rightReachable && (topReachable || leftReachable) && !topRightReachable && !bottomReachable)
        {
            return true;
        }

        // |   | x |   |
        // | r | H | o |
        // | x | o |   |
        if (leftReachable && (bottomReachable || rightReachable) && !topReachable && !bottomLeftReachable)
        {
            return true;
        }

        // |   | x |   |
        // | o | H | r |
        // |   | o | x |
        if (rightReachable && (bottomReachable || leftReachable) && !topReachable && !bottomRightReachable)
        {
            return true;
        }

        // | x | o |   |
        // | r | H | o |
        // | x | o |   |
        if (leftReachable && (topReachable || bottomReachable || rightReachable) && !topLeftReachable && !bottomLeftReachable)
        {
            return true;
        }

        // | x | r | x |
        // | o | H | o |
        // |   | o |   |
        if (topReachable && (bottomReachable || rightReachable || leftReachable) && !topLeftReachable && !topRightReachable)
        {
            return true;
        }

        // |   | o | x |
        // | o | H | r |
        // |   | o | x |
        if (rightReachable && (topReachable || bottomReachable || leftReachable) && !topRightReachable && !bottomRightReachable)
        {
            return true;
        }

        // |   | o |   |
        // | o | H | o |
        // | x | r | x |
        if (bottomReachable && (topReachable || leftReachable || rightReachable) && !bottomLeftReachable && !bottomRightReachable)
        {
            return true;
        }

        // |   | r | x |
        // | x | H | o |
        // |   | o |   |
        if (topReachable && (rightReachable || bottomReachable) && !topRightReachable && !leftReachable)
        {
            return true;
        }

        // |   | o |   |
        // | x | H | o |
        // |   | r | x |
        if (bottomReachable && (rightReachable || topReachable) && !bottomRightReachable && !leftReachable)
        {
            return true;
        }

        // | x | r |   |
        // | o | H | x |
        // |   | o |   |
        if (topReachable && (leftReachable || bottomReachable) && !topLeftReachable && !rightReachable)
        {
            return true;
        }

        // |   | r |   |
        // | o | H | x |
        // | x | r |   |
        if (bottomReachable && (leftReachable || topReachable) && !bottomLeftReachable && !rightReachable)
        {
            return true;
        }

        Tile heroTile = World.Get().GetTile(heroIndex);

        // Hero in the boat can neither occupy nor block the Stone Liths.
        if (heroTile.IsWater())
        {
            System.Diagnostics.Debug.Assert(heroTile.GetMainObjectType(false) != Mp2ObjectType.StoneLiths);
            return false;
        }

        // Does the hero potentially block the exit from Stone Liths for another hero?
        foreach (int idx in MapIndex.ScanAroundObject(heroIndex, Mp2ObjectType.StoneLiths))
        {
            Tile tile = World.Get().GetTile(idx);

            if (tile.GetMainObjectType() == Mp2ObjectType.Hero)
            {
                int direction = MapIndex.GetDirection(idx, heroIndex);
                System.Diagnostics.Debug.Assert(FHeroes2.Core.Tools.CountBits((uint)direction) == 1 && direction != Direction.CENTER);

                if (tile.IsPassableTo(direction) && heroTile.IsPassableFrom(Direction.Reflect(direction)))
                {
                    return true;
                }
            }
        }

        // Is the hero standing on Stone Liths?
        return heroTile.GetMainObjectType(false) == Mp2ObjectType.StoneLiths;
    }

    /// <summary><c>AIWorldPathfinder::getObjectsOnTheWay( const int targetIndex ) const</c> (world_pathfinding.cpp:1162-1214).</summary>
    public List<IndexObject> GetObjectsOnTheWay(int targetIndex)
    {
        System.Diagnostics.Debug.Assert(_cache.Count == World.Get().Size && MapIndex.IsValidAbsIndex(_pathStart) && _color != PlayerColor.NONE
            && MapIndex.IsValidAbsIndex(targetIndex));

        List<IndexObject> result = [];

        // Destination is not reachable.
        if (_cache[targetIndex].Cost == 0)
        {
            return result;
        }

        Kingdom kingdom = World.Get().GetKingdom(_color);
        HashSet<int> uniqueIndices = [];

        void ValidateAndAdd(int index)
        {
            // HashSet.Add returns false if the index was already present.
            if (!uniqueIndices.Add(index))
            {
                return;
            }

            Tile tile = World.Get().GetTile(index);
            Mp2ObjectType objectType = tile.GetMainObjectType();
            if (AI.IsValuableAdventureMapObject(kingdom, objectType, index))
            {
                result.Add(new IndexObject(index, objectType));
            }
        }

        // Skip the target itself to make sure we don't double count.
        uniqueIndices.Add(targetIndex);

        int currentNode = targetIndex;

        while (currentNode != _pathStart)
        {
            System.Diagnostics.Debug.Assert(currentNode != -1);

            int from = _cache[currentNode].From;
            System.Diagnostics.Debug.Assert(from != -1);

            ValidateAndAdd(currentNode);

            currentNode = from;
        }

        return result;
    }

    /// <summary><c>AIWorldPathfinder::buildPath</c> (world_pathfinding.cpp:1345-1392).</summary>
    public List<RouteStep> BuildPath(int targetIndex, bool accountNearestObject = true)
    {
        System.Diagnostics.Debug.Assert(_cache.Count == World.Get().Size && MapIndex.IsValidAbsIndex(_pathStart) && MapIndex.IsValidAbsIndex(targetIndex));

        List<RouteStep> path = [];

        // Destination is not reachable.
        if (_cache[targetIndex].Cost == 0)
        {
            return path;
        }

        bool fromWater = World.Get().GetTile(_pathStart).IsWater();

        int lastValidNode = targetIndex;
        int currentNode = targetIndex;

        while (currentNode != _pathStart)
        {
            if (accountNearestObject && !IsTileAvailableForWalkThrough(currentNode, fromWater))
            {
                lastValidNode = currentNode;
            }

            WorldNode node = _cache[currentNode];
            uint cost = node.Cost - _cache[node.From].Cost;
            path.Insert(0, new RouteStep(currentNode, node.From, MapIndex.GetDirection(node.From, currentNode), cost));
            currentNode = node.From;
        }

        // Cut the path to the last valid tile/obstacle.
        if (lastValidNode != targetIndex)
        {
            int cutIndex = path.FindIndex(step => step.GetFrom() == lastValidNode);
            if (cutIndex >= 0)
            {
                path.RemoveRange(cutIndex, path.Count - cutIndex);
            }
        }

        return path;
    }

    /// <summary><c>AIWorldPathfinder::getDistance( start, targetIndex, color, armyStrength, skill )</c> (world_pathfinding.cpp:1394-1402).</summary>
    public uint GetDistance(int start, int targetIndex, PlayerColor color, double armyStrength, byte skill = SkillLevelExpert)
    {
        ReEvaluateIfNeeded(start, color, armyStrength, skill);
        System.Diagnostics.Debug.Assert(targetIndex >= 0 && targetIndex < _cache.Count);
        return _cache[targetIndex].Cost;
    }

    /// <summary><c>AIWorldPathfinder::setMinimalArmyStrengthAdvantage</c> (world_pathfinding.cpp:1404-1418).</summary>
    public void SetMinimalArmyStrengthAdvantage(double advantage)
    {
        if (advantage < 0.0)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        if (Math.Abs(_minimalArmyStrengthAdvantage - advantage) <= 0.001)
        {
            return;
        }

        _minimalArmyStrengthAdvantage = advantage;
        Reset();
    }

    /// <summary><c>AIWorldPathfinder::setSpellPointsReserveRatio</c> (world_pathfinding.cpp:1420-1434).</summary>
    public void SetSpellPointsReserveRatio(double ratio)
    {
        if (ratio < 0.0 || ratio > 1.0)
        {
            System.Diagnostics.Debug.Assert(false);
            return;
        }

        if (Math.Abs(_spellPointsReserveRatio - ratio) <= 0.001)
        {
            return;
        }

        _spellPointsReserveRatio = ratio;
        Reset();
    }

    /// <summary>
    /// <c>AIWorldPathfinder::buildDimensionDoorPath</c> (world_pathfinding.cpp:1216-1343): the
    /// path of Dimension Door spell casts from <c>_pathStart</c> to <c>targetIndex</c>. The
    /// availability of the spell (<c>_isDimensionDoorSpellAvailable</c>) and the spell cost are
    /// set by <c>reEvaluateIfNeeded( const Heroes &amp; )</c> (M5); without them an empty path is
    /// returned.
    /// </summary>
    public List<RouteStep> BuildDimensionDoorPath(int targetIndex)
    {
        System.Diagnostics.Debug.Assert(MapIndex.IsValidAbsIndex(_pathStart) && MapIndex.IsValidAbsIndex(targetIndex));

        if (!_isDimensionDoorSpellAvailable)
        {
            return [];
        }

        System.Diagnostics.Debug.Assert(_dimensionDoorSpCost > 0);

        if (_pathStart == targetIndex)
        {
            return [];
        }

        if (_isOnPatrol)
        {
            System.Diagnostics.Debug.Assert(MapIndex.IsValidAbsIndex(_patrolCenter));
            if (MapIndex.GetApproximateDistance(targetIndex, _patrolCenter) > _patrolDistance)
            {
                return [];
            }
        }

        uint difficultyLimit = Difficulty.GetDimensionDoorLimitForAI(Settings.Get().GameDifficulty());
        if (_dimensionDoorNumOfUses >= difficultyLimit)
        {
            return [];
        }

        difficultyLimit -= _dimensionDoorNumOfUses;

        World world = World.Get();
        uint remainingSpellPoints = _remainingSpellPoints;

        // Reserve spell points only if the target is not an object that replenishes spell points.
        if (world.GetTile(targetIndex).GetMainObjectType() != Mp2ObjectType.MagicWell
            && world.GetTile(targetIndex).GetMainObjectType() != Mp2ObjectType.ArtesianSpring)
        {
            if (remainingSpellPoints < _maxSpellPoints * _spellPointsReserveRatio)
            {
                return [];
            }

            remainingSpellPoints -= (uint)(_maxSpellPoints * _spellPointsReserveRatio);
        }

        if (!IsTileAccessibleForAI(targetIndex))
        {
            return [];
        }

        FHeroes2.Core.Geometry.Point targetPoint = MapIndex.GetPoint(targetIndex);
        FHeroes2.Core.Geometry.Point current = MapIndex.GetPoint(_pathStart);
        int differenceX = targetPoint.X - current.X;
        int differenceY = targetPoint.Y - current.Y;

        const uint dimensionDoorMovementCost = 225; // Spell( Spell::DIMENSIONDOOR ).movePoints()
        System.Diagnostics.Debug.Assert(dimensionDoorMovementCost > 0);

        bool isHeroOnWater = world.GetTile(_pathStart).IsWater();
        int distanceLimit = Spell.CalculateDimensionDoorDistance() / 2;
        uint maxCasts = Math.Min(remainingSpellPoints / _dimensionDoorSpCost, Math.Min(_remainingMovePoints / dimensionDoorMovementCost, difficultyLimit));
        int[] directions = Direction.AllNeighboringDirections;

        List<RouteStep> path = [];

        for (uint spellsUsed = 0; spellsUsed < maxCasts; ++spellsUsed)
        {
            int currentNodeIdx = MapIndex.GetIndexFromAbsPoint(current);

            FHeroes2.Core.Geometry.Point another = current;
            another = another.Offset(
                differenceX > 0 ? Math.Min(differenceX, distanceLimit) : Math.Max(differenceX, -distanceLimit),
                differenceY > 0 ? Math.Min(differenceY, distanceLimit) : Math.Max(differenceY, -distanceLimit));

            int anotherNodeIdx = MapIndex.GetIndexFromAbsPoint(another);

            if (MapIndex.IsValidForDimensionDoor(anotherNodeIdx, isHeroOnWater))
            {
                path.Add(new RouteStep(anotherNodeIdx, currentNodeIdx, Direction.CENTER, dimensionDoorMovementCost));
                current = another;
            }
            else
            {
                int bestNextIdx = -1;
                FHeroes2.Core.Geometry.Point bestDirectionDiff = new(0, 0);

                for (int i = 0; i < directions.Length; ++i)
                {
                    if (!MapIndex.IsValidDirection(anotherNodeIdx, directions[i]))
                    {
                        continue;
                    }

                    int newIndex = anotherNodeIdx + _mapOffset[i];
                    if (!MapIndex.IsValidForDimensionDoor(newIndex, isHeroOnWater))
                    {
                        continue;
                    }

                    // If we are near the destination but cannot reach the target tile, skip.
                    if (anotherNodeIdx == targetIndex
                        && !IsMovementAllowedForColor(newIndex, Direction.Reflect(directions[i]), _color, true, _isSummonBoatSpellAvailable))
                    {
                        continue;
                    }

                    FHeroes2.Core.Geometry.Point newPoint = MapIndex.GetPoint(newIndex);
                    FHeroes2.Core.Geometry.Point directionDiff = new(Math.Abs(current.X - newPoint.X), Math.Abs(current.Y - newPoint.Y));

                    if (directionDiff.X > distanceLimit || directionDiff.Y > distanceLimit)
                    {
                        continue;
                    }

                    if (bestNextIdx < 0 || bestDirectionDiff.X + bestDirectionDiff.Y > directionDiff.X + directionDiff.Y)
                    {
                        bestNextIdx = newIndex;
                        bestDirectionDiff = directionDiff;
                    }
                }

                if (bestNextIdx == -1)
                {
                    return [];
                }

                path.Add(new RouteStep(bestNextIdx, currentNodeIdx, Direction.CENTER, dimensionDoorMovementCost));
                current = MapIndex.GetPoint(bestNextIdx);
            }

            differenceX = targetPoint.X - current.X;
            differenceY = targetPoint.Y - current.Y;
            if (Math.Abs(differenceX) <= 1 && Math.Abs(differenceY) <= 1)
            {
                System.Diagnostics.Debug.Assert(path.Count > 0);
                return path;
            }
        }

        return [];
    }
}
