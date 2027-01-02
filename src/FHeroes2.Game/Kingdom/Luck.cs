using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>Luck</c> (fheroes2 <c>src/fheroes2/kingdom/luck.h:28-42</c>, <c>luck.cpp:27-84</c>).
/// </summary>
public static class Luck
{
    public const int UNKNOWN = -4;
    public const int CURSED = -3;
    public const int AWFUL = -2;
    public const int BAD = -1;
    public const int NORMAL = 0;
    public const int GOOD = 1;
    public const int GREAT = 2;
    public const int IRISH = 3;

    /// <summary><c>Luck::String( int luck )</c> (luck.cpp:32-52).</summary>
    public static string String(int luck, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return luck switch
        {
            CURSED => text.GetText("luck|Cursed"),
            AWFUL => text.GetText("luck|Awful"),
            BAD => text.GetText("luck|Bad"),
            NORMAL => text.GetText("luck|Normal"),
            GOOD => text.GetText("luck|Good"),
            GREAT => text.GetText("luck|Great"),
            IRISH => text.GetText("luck|Irish"),
            _ => "Unknown",
        };
    }

    /// <summary><c>Luck::Description( int luck )</c> (luck.cpp:54-77).</summary>
    public static string Description(int luck, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        string msg;

        switch (luck)
        {
            case CURSED:
            case AWFUL:
            case BAD:
                msg = text.GetText("%{luck-type} luck sometimes falls on the hero's units in combat, causing their attacks to only do half damage.");
                break;
            case NORMAL:
                msg = text.GetText("%{luck-type} luck means the hero's units will never get lucky or unlucky attacks on the enemy.");
                break;
            case GOOD:
            case GREAT:
            case IRISH:
                msg = text.GetText("%{luck-type} luck sometimes lets the hero's units get lucky attacks (double strength) in combat.");
                break;
            default:
                return "Unknown";
        }

        return msg.Replace("%{luck-type}", String(luck, text));
    }

    /// <summary><c>Luck::Normalize( const int luck )</c> (luck.cpp:79-82): clamp to [CURSED, IRISH].</summary>
    public static int Normalize(int luck) => Math.Clamp(luck, CURSED, IRISH);
}
