using FHeroes2.Core.Geometry;
using FHeroes2.Game.Maps;

namespace FHeroes2.Game;

/// <summary>
/// The adventure-map spell helpers of <c>src/fheroes2/spell/spell_info.cpp</c> that are used by
/// the AI pathfinder (<c>AIWorldPathfinder::reEvaluateIfNeeded( const Heroes &amp; )</c>,
/// world_pathfinding.cpp:566-646) and <c>HeroBase::CanCastSpell</c>.
/// </summary>
public static class SpellInfo
{
    /// <summary>
    /// <c>getNearestCastleTownGate( const Heroes &amp; hero )</c> (spell_info.cpp:186-213):
    /// the closest castle of the hero's kingdom (distance squared between the centres), or null.
    /// </summary>
    public static Castle? GetNearestCastleTownGate(Heroes hero)
    {
        Kingdom kingdom = hero.GetKingdom();
        IReadOnlyList<Castle> castles = kingdom.GetCastles();

        Point heroPosition = hero.GetCenter();
        int minDistance = -1;
        Castle? nearestCastle = null;

        foreach (Castle castle in castles)
        {
            Point castlePosition = castle.GetCenter();
            int offsetX = heroPosition.X - castlePosition.X;
            int offsetY = heroPosition.Y - castlePosition.Y;
            int distance = (offsetX * offsetX) + (offsetY * offsetY);
            if (minDistance < 0 || distance < minDistance)
            {
                minDistance = distance;
                nearestCastle = castle;
            }
        }

        return nearestCastle;
    }

    /// <summary>
    /// <c>getSummonableBoat( const Heroes &amp; hero )</c> (spell_info.cpp:369-420): the nearest
    /// boat that can be summoned by the hero, or -1. Boats are searched around the hero in
    /// increasing distance order; boats owned by the hero's kingdom are always summonable,
    /// other kingdoms' boats never, neutral boats only on Resurrection maps or for human
    /// players when the AI auto control mode is not active.
    /// </summary>
    public static int GetSummonableBoat(Heroes hero)
    {
        int center = hero.GetIndex();
        PlayerColor heroColor = hero.GetColor();

        bool isResurrectionMap = Settings.Get().GetCurrentMapInfo().Version == GameVersion.RESURRECTION;

        foreach (int boatSource in MapIndex.GetObjectPositions(center, Mp2ObjectType.Boat, false))
        {
            System.Diagnostics.Debug.Assert(MapIndex.IsValidAbsIndex(boatSource));

            bool isProhibited = false;
            {
                PlayerColor boatColor = World.Get().GetTile(boatSource).BoatOwnerColor;

                if (boatColor == heroColor)
                {
                    // Boats belonging to the hero's kingdom can always be summoned.
                    isProhibited = false;
                }
                else if (boatColor != PlayerColor.NONE)
                {
                    // Non-neutral boats (belonging to any other kingdom) can never be summoned.
                    isProhibited = true;
                }
                else if (isResurrectionMap)
                {
                    // On Resurrection maps, neutral boats can be summoned by both human and AI players.
                    isProhibited = false;
                }
                else
                {
                    // On original HoMM2 maps, neutral boats can only be summoned by human players.
                    Player? player = Players.GetPlayer(heroColor);
                    System.Diagnostics.Debug.Assert(player is not null);
                    bool isAIAutoControlMode = player?.IsAIAutoControlMode ?? false;
                    isProhibited = hero.IsControlAI() && !isAIAutoControlMode;
                }
            }

            if (isProhibited)
            {
                continue;
            }

            uint distance = MapIndex.GetStraightLineDistance(boatSource, center);
            if (distance > 1)
            {
                return boatSource;
            }
        }

        return -1;
    }

    /// <summary><c>isHeroNearWater( const Heroes &amp; hero )</c> (spell_info.cpp:422-426).</summary>
    public static bool IsHeroNearWater(Heroes hero)
    {
        foreach (int tileId in MapIndex.GetAroundIndexes(hero.GetIndex()))
        {
            if (World.Get().GetTile(tileId).IsWater())
            {
                return true;
            }
        }

        return false;
    }
}
