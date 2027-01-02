using FHeroes2.Assets.Localization;

namespace FHeroes2.Game;

/// <summary>
/// <c>fheroes2::getExperienceName</c> / <c>getExperienceDescription</c>
/// (fheroes2 <c>src/fheroes2/kingdom/experience.cpp:24-35</c>).
/// </summary>
public static class Experience
{
    /// <summary><c>fheroes2::getExperienceName()</c> (experience.cpp:26-29).</summary>
    public static string GetName(GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText("Experience");
    }

    /// <summary><c>fheroes2::getExperienceDescription()</c> (experience.cpp:31-34).</summary>
    public static string GetDescription(GameText? text = null)
    {
        text ??= Settings.Get().Text;
        return text.GetText("Experience allows your heroes to gain levels, increasing their primary and secondary skills.");
    }
}
