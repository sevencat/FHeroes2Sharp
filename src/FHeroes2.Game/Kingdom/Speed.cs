using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>Speed::*</c> functions (fheroes2 <c>src/fheroes2/kingdom/speed.cpp:27-125</c>). The constants
/// live in <see cref="SpeedType"/> (speed.h:30-42).
/// </summary>
public static partial class SpeedType
{
    /// <summary><c>Speed::String( const uint32_t speed )</c> (speed.cpp:78-115).</summary>
    public static string String(uint speed, GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return speed switch
        {
            STANDING => text.GetText("speed|Standing"),
            CRAWLING => text.GetText("speed|Crawling"),
            VERYSLOW => text.GetText("speed|Very Slow"),
            SLOW => text.GetText("speed|Slow"),
            AVERAGE => text.GetText("speed|Average"),
            FAST => text.GetText("speed|Fast"),
            VERYFAST => text.GetText("speed|Very Fast"),
            ULTRAFAST => text.GetText("speed|Ultra Fast"),
            BLAZING => text.GetText("speed|Blazing"),
            INSTANT => text.GetText("speed|Instant"),
            _ => "Unknown",
        };
    }

    /// <summary><c>Speed::getSlowSpeedFromSpell( const uint32_t currentSpeed )</c> (speed.cpp:117-121).</summary>
    public static uint GetSlowSpeedFromSpell(uint currentSpeed)
    {
        uint spellExtraValue = Spell.ExtraValue(Spell.SLOW);
        return spellExtraValue != 0 ? currentSpeed - spellExtraValue : GetSlowerSpeed(currentSpeed);
    }

    /// <summary><c>Speed::getHasteSpeedFromSpell( const uint32_t currentSpeed )</c> (speed.cpp:123-127).</summary>
    public static uint GetHasteSpeedFromSpell(uint currentSpeed)
    {
        uint spellExtraValue = Spell.ExtraValue(Spell.HASTE);
        return spellExtraValue != 0 ? currentSpeed + spellExtraValue : GetFasterSpeed(currentSpeed);
    }

    // speed.cpp:31-59 getSlowerSpeed().
    private static uint GetSlowerSpeed(uint speed) => speed switch
    {
        CRAWLING or VERYSLOW => CRAWLING,
        SLOW or AVERAGE => VERYSLOW,
        FAST or VERYFAST => SLOW,
        ULTRAFAST or BLAZING => AVERAGE,
        INSTANT => FAST,
        _ => STANDING,
    };

    // speed.cpp:61-75 getFasterSpeed().
    private static uint GetFasterSpeed(uint speed) => speed switch
    {
        CRAWLING => SLOW,
        VERYSLOW => AVERAGE,
        SLOW => FAST,
        AVERAGE => VERYFAST,
        FAST => ULTRAFAST,
        VERYFAST => BLAZING,
        ULTRAFAST or BLAZING or INSTANT => INSTANT,
        _ => STANDING,
    };
}
