using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// The <c>AI::</c> helpers of <c>src/fheroes2/ai/ai_common.cpp</c>. Only
/// <c>isValuableAdventureMapObject</c> is ported here because
/// <c>AIWorldPathfinder::getObjectsOnTheWay</c> (world_pathfinding.cpp:1184) depends on it; the
/// rest of the AI planner belongs to M8.
/// </summary>
public static class AI
{
    /// <summary>
    /// <c>AI::isValuableAdventureMapObject( const Kingdom &amp; kingdom, const MP2::MapObjectType objectType, const int32_t tileIndex )</c>
    /// (ai_common.cpp:438-514): whether the object on the tile is worth visiting for the AI.
    /// </summary>
    public static bool IsValuableAdventureMapObject(Kingdom kingdom, Mp2ObjectType objectType, int tileIndex)
    {
        if (!Mp2.IsInGameActionObject(objectType))
        {
            // Only action objects have any value.
            return false;
        }

        World world = World.Get();

        switch (objectType)
        {
            case Mp2ObjectType.Castle:
            {
                Castle? castle = world.GetCastleEntrance(MapIndex.GetPoint(tileIndex));
                if (castle is null)
                {
                    // How is it possible that a castle does not exist?
                    System.Diagnostics.Debug.Assert(false);
                    return false;
                }

                if (kingdom.GetColor() == castle.GetColor())
                {
                    return true;
                }

                // We can interact only with enemy castles.
                return !Players.IsFriends(kingdom.GetColor(), (int)castle.GetColor());
            }
            case Mp2ObjectType.Hero:
            {
                Heroes? otherHero = world.GetTile(tileIndex).GetHero();
                if (otherHero is null)
                {
                    // It could happen when adding new heroes at the start of game.
                    return false;
                }

                if (kingdom.GetColor() == otherHero.GetColor())
                {
                    return true;
                }

                // We can interact only with enemy heroes.
                return !Players.IsFriends(kingdom.GetColor(), (int)otherHero.GetColor());
            }
            case Mp2ObjectType.MagellansMaps:
                // Magellan's Maps object should be visited only once.
                return !kingdom.IsVisited(objectType);
            case Mp2ObjectType.AlchemistLab:
            case Mp2ObjectType.Lighthouse:
            case Mp2ObjectType.Mine:
            case Mp2ObjectType.Sawmill:
                // Heroes cannot re-capture their own or ally's objects.
                return !Players.IsFriends(kingdom.GetColor(), (int)MapsTilesHelper.GetColorFromTile(world.GetTile(tileIndex)));
            case Mp2ObjectType.DaemonCave:
            case Mp2ObjectType.LeanTo:
            case Mp2ObjectType.Skeleton:
            case Mp2ObjectType.Wagon:
                // Single visit objects with no resources have no value.
                return MapsTilesHelper.DoesTileContainValuableItems(world.GetTile(tileIndex));
            case Mp2ObjectType.ObservationTower:
            {
                // If Observation Tower uncovers nothing, then we skip it.
                int fogCountToUncoverByTower = MapIndex.GetFogTileCountToBeRevealed(
                    tileIndex, GameStatic.GetFogDiscoveryDistance(GameStatic.FogDiscoveryType.OBSERVATION_TOWER), kingdom.GetColor());

                return fogCountToUncoverByTower > 0;
            }
            case Mp2ObjectType.Obelisk:
                // An obelisk should be visited only once.
                return !kingdom.IsVisited(tileIndex, objectType);
            case Mp2ObjectType.TravellerTent:
                // Traveller's Tent should be visited only once.
                return !kingdom.IsTravellerTentVisited(MapsTilesHelper.GetBarrierColorFromTile(world.GetTile(tileIndex)));
            case Mp2ObjectType.DerelictShip:
            case Mp2ObjectType.Graveyard:
            case Mp2ObjectType.Pyramid:
            case Mp2ObjectType.Shipwreck:
                // Single visit objects with no resources have no value.
                return !kingdom.IsVisited(tileIndex, objectType) && MapsTilesHelper.DoesTileContainValuableItems(world.GetTile(tileIndex));
            case Mp2ObjectType.HutOfMagi:
                // A Hut of Magi should uncover all areas at once so visiting any other similar object makes no sense.
                return !kingdom.IsVisited(objectType) && MapIndex.DoesObjectExistOnMap(Mp2ObjectType.EyeOfMagi);
            case Mp2ObjectType.Boat:
            case Mp2ObjectType.EyeOfMagi:
            case Mp2ObjectType.Oracle:
            case Mp2ObjectType.Sign:
            case Mp2ObjectType.StoneLiths:
            case Mp2ObjectType.Whirlpool:
                // These objects aren't considered valuable.
                return false;
            default:
                break;
        }

        return true;
    }
}
