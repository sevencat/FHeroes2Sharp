using FHeroes2.Core.Geometry;

namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Maps::getMonstersProtectingTile</c> (fheroes2 <c>src/fheroes2/maps/maps.cpp:100-190, 664-689</c>):
/// the wandering monsters protecting a tile. Used by the pathfinder (<c>PlayerWorldPathfinder</c>).
/// </summary>
public static class MapProtection
{
    /// <summary><c>forEachMonsterProtectingTile</c> (maps.cpp:100-190, anonymous namespace).</summary>
    private static void ForEachMonsterProtectingTile(int tileIndex, Action<int> lambda)
    {
        World world = World.Get();
        int width = world.Width;
        int x = tileIndex % width;
        int y = tileIndex / width;
        Tile tile = world.GetTile(tileIndex);

        bool IsProtectedBy(int monsterTileIndex)
        {
            Tile monsterTile = world.GetTile(monsterTileIndex);

            if (monsterTile.GetMainObjectType() != Mp2ObjectType.Monster || tile.IsWater() != monsterTile.IsWater())
            {
                return false;
            }

            int directionToMonster = MapIndex.GetDirection(tileIndex, monsterTileIndex);
            int directionFromMonster = Direction.Reflect(directionToMonster);

            // The tile is directly accessible to the monster.
            if ((tile.Passable & directionToMonster) != 0 && (monsterTile.Passable & directionFromMonster) != 0)
            {
                return true;
            }

            // The tile is not directly accessible to the monster, but it can still attack in the
            // diagonal direction: the hero moves away in the vertical direction and the monster
            // in the horizontal direction.
            if (directionFromMonster == Direction.TOP_LEFT && (tile.Passable & Direction.BOTTOM) != 0 && (monsterTile.Passable & Direction.LEFT) != 0)
            {
                return true;
            }

            if (directionFromMonster == Direction.TOP_RIGHT && (tile.Passable & Direction.BOTTOM) != 0 && (monsterTile.Passable & Direction.RIGHT) != 0)
            {
                return true;
            }

            if (directionFromMonster == Direction.BOTTOM_RIGHT && (tile.Passable & Direction.TOP) != 0 && (monsterTile.Passable & Direction.RIGHT) != 0)
            {
                return true;
            }

            if (directionFromMonster == Direction.BOTTOM_LEFT && (tile.Passable & Direction.TOP) != 0 && (monsterTile.Passable & Direction.LEFT) != 0)
            {
                return true;
            }

            return false;
        }

        void ValidateAndCall(int monsterTileIndex)
        {
            if (IsProtectedBy(monsterTileIndex))
            {
                lambda(monsterTileIndex);
            }
        }

        if (y > 0)
        {
            if (x > 0)
            {
                ValidateAndCall(tileIndex - width - 1);
            }

            ValidateAndCall(tileIndex - width);

            if (x < width - 1)
            {
                ValidateAndCall(tileIndex - width + 1);
            }
        }

        if (x > 0)
        {
            ValidateAndCall(tileIndex - 1);
        }

        if (tile.GetMainObjectType() == Mp2ObjectType.Monster)
        {
            ValidateAndCall(tileIndex);
        }

        if (x < width - 1)
        {
            ValidateAndCall(tileIndex + 1);
        }

        if (y < world.Height - 1)
        {
            if (x > 0)
            {
                ValidateAndCall(tileIndex + width - 1);
            }

            ValidateAndCall(tileIndex + width);

            if (x < width - 1)
            {
                ValidateAndCall(tileIndex + width + 1);
            }
        }
    }

    /// <summary><c>getMonstersProtectingTile</c> (maps.cpp:664-689).</summary>
    public static List<int> GetMonstersProtectingTile(int tileIndex, bool checkObjectOnTile = true)
    {
        if (!MapIndex.IsValidAbsIndex(tileIndex))
        {
            return [];
        }

        List<int> result = [];
        Tile tile = World.Get().GetTile(tileIndex);

        // If a tile contains an object that you can interact with without visiting this tile, then
        // this interaction doesn't trigger a monster attack... unless the tile itself has a monster.
        if (checkObjectOnTile && Mp2.IsNeedStayFront(tile.GetMainObjectType()))
        {
            if (tile.GetMainObjectType() == Mp2ObjectType.Monster)
            {
                result.Add(tileIndex);
            }

            return result;
        }

        result.Capacity = 9;
        ForEachMonsterProtectingTile(tileIndex, result.Add);
        return result;
    }

    /// <summary><c>Maps::isTileUnderProtection</c> (maps.cpp:639-642).</summary>
    public static bool IsTileUnderProtection(int tileIndex) =>
        World.Get().GetTile(tileIndex).GetMainObjectType() == Mp2ObjectType.Monster || GetMonstersProtectingTile(tileIndex).Count != 0;

    /// <summary>
    /// <c>Maps::isTileProtectionStrongerThan</c> (maps.cpp:644-662): true when any monster
    /// protecting the tile has an army strength greater than <paramref name="armyStrength"/>.
    /// The army is built with <c>Army::setFromTile</c> (<see cref="ArmyFromTile.SetFromTile"/>)
    /// and measured with <c>Army::GetStrength</c> (commander null).
    /// </summary>
    public static bool IsTileProtectionStrongerThan(int tileIndex, double armyStrength)
    {
        // Creating an Army instance is a relatively heavy operation, so cache it to speed up calculations
        ArmyFromTile tileArmy = new();
        bool isStronger = false;

        ForEachMonsterProtectingTile(tileIndex, monsterIndex =>
        {
            if (isStronger)
            {
                return;
            }

            tileArmy.SetFromTile(World.Get().GetTile(monsterIndex));

            if (tileArmy.GetStrength() > armyStrength)
            {
                isStronger = true;
            }
        });

        return isStronger;
    }
}
