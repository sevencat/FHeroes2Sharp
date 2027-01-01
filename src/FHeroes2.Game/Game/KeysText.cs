using System.Text;

namespace FHeroes2.Game;

/// <summary>
/// String helpers used by the hotkey code: <c>StringUpper</c> / <c>StringLower</c>
/// (fheroes2 <c>src/engine/tools.cpp:70-80</c>). The reference works on raw bytes with the C
/// locale, so only ASCII letters are converted.
/// </summary>
internal static class KeysText
{
    /// <summary><c>StringUpper</c> (tools.cpp:76-80): ASCII a-z to A-Z.</summary>
    public static string ToUpper(string value)
    {
        StringBuilder result = new(value.Length);
        foreach (char c in value)
        {
            result.Append(c is >= 'a' and <= 'z' ? (char)(c - ('a' - 'A')) : c);
        }

        return result.ToString();
    }

    /// <summary><c>StringLower</c> (tools.cpp:70-74): ASCII A-Z to a-z.</summary>
    public static string ToLower(string value)
    {
        StringBuilder result = new(value.Length);
        foreach (char c in value)
        {
            result.Append(c is >= 'A' and <= 'Z' ? (char)(c + ('a' - 'A')) : c);
        }

        return result.ToString();
    }
}
