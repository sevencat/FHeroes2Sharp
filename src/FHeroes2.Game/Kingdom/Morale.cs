using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>Morale</c> (fheroes2 <c>src/fheroes2/kingdom/morale.h:28-42</c>, <c>morale.cpp:27-90</c>).
/// </summary>
public static class Morale
{
    public const int UNKNOWN = -4;
    public const int TREASON = -3;
    public const int AWFUL = -2;
    public const int POOR = -1;
    public const int NORMAL = 0;
    public const int GOOD = 1;
    public const int GREAT = 2;
    public const int BLOOD = 3;

    /// <summary><c>Morale::String( int morale )</c> (morale.cpp:32-52).</summary>
    public static string String(int morale, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return morale switch
        {
            TREASON => text.GetText("morale|Treason"),
            AWFUL => text.GetText("morale|Awful"),
            POOR => text.GetText("morale|Poor"),
            NORMAL => text.GetText("morale|Normal"),
            GOOD => text.GetText("morale|Good"),
            GREAT => text.GetText("morale|Great"),
            BLOOD => text.GetText("morale|Blood!"),
            _ => "Unknown",
        };
    }

    /// <summary><c>Morale::Description( int morale )</c> (morale.cpp:54-83).</summary>
    public static string Description(int morale, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        string msg;

        switch (morale)
        {
            case TREASON:
            case AWFUL:
            case POOR:
                msg = text.GetText("%{morale-type} morale may cause the hero's units to freeze in combat.");
                break;
            case NORMAL:
                msg = text.GetText("%{morale-type} morale means the hero's units will never be blessed with extra attacks or freeze in combat.");
                break;
            case GOOD:
            case GREAT:
            case BLOOD:
                msg = text.GetText("%{morale-type} morale may give the hero's units extra attacks in combat.");
                break;
            default:
                return "Unknown";
        }

        string moraleType = morale == BLOOD ? text.GetText("Blood") : String(morale, text);
        return msg.Replace("%{morale-type}", moraleType);
    }

    /// <summary><c>Morale::Normalize( const int morale )</c> (morale.cpp:85-88): clamp to [TREASON, BLOOD].</summary>
    public static int Normalize(int morale) => Math.Clamp(morale, TREASON, BLOOD);
}
