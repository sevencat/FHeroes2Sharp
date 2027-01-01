using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FHeroes2.Core.Geometry;

namespace FHeroes2.Game;

/// <summary>
/// The part of <c>fheroes2::ResolutionInfo</c> (<c>src/engine/screen.h:39-70</c>) needed by the
/// settings: game resolution and on-screen resolution.
/// </summary>
public readonly record struct ResolutionInfo(int GameWidth, int GameHeight, int ScreenWidth, int ScreenHeight)
{
    /// <summary><c>ResolutionInfo( gameWidth, gameHeight )</c> (screen.h:43-50): screen size equals game size.</summary>
    public ResolutionInfo(int gameWidth, int gameHeight)
        : this(gameWidth, gameHeight, gameWidth, gameHeight)
    {
    }
}

/// <summary>
/// <c>TinyConfig</c> (fheroes2 <c>src/engine/tinyconfig.h:33-54</c>,
/// <c>src/engine/tinyconfig.cpp:47-267</c>): a simple <c>key = value</c> file with comments.
/// Keys are trimmed, lower-cased and have consecutive whitespace collapsed into single spaces.
/// </summary>
public sealed partial class TinyConfig
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private readonly char _separator;
    private readonly char _comment;

    /// <summary><c>TinyConfig( sep, com )</c> (tinyconfig.cpp:74-77).</summary>
    public TinyConfig(char separator, char comment)
    {
        _separator = separator;
        _comment = comment;
    }

    /// <summary>
    /// <c>TinyConfig::Load</c> (tinyconfig.cpp:79-107): parses the file; returns null when the file
    /// cannot be opened. Duplicate keys keep the first value (the reference logs an error).
    /// </summary>
    public static TinyConfig? TryLoad(string filePath, char separator, char comment)
    {
        string text;
        try
        {
            text = File.ReadAllText(filePath);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        TinyConfig config = new(separator, comment);
        config.LoadText(text);
        return config;
    }

    /// <summary>The line loop of <c>TinyConfig::Load</c> (tinyconfig.cpp:86-104).</summary>
    public void LoadText(string text)
    {
        foreach (string line in text.Split('\n'))
        {
            string str = Trim(line);

            if (str.Length == 0 || str[0] == _comment)
            {
                continue;
            }

            int pos = str.IndexOf(_separator);
            if (pos < 0)
            {
                continue;
            }

            string key = ModifyKey(Trim(str[..pos]));
            string value = Trim(str[(pos + 1)..]);

            _values.TryAdd(key, value);
        }
    }

    /// <summary><c>TinyConfig::Exists</c> (tinyconfig.cpp:264-267).</summary>
    public bool Exists(string key) => _values.ContainsKey(ModifyKey(key));


    /// <summary><c>TinyConfig::IntParams</c> (tinyconfig.cpp:109-123): 0 when missing or not an integer.</summary>
    public int IntParams(string key)
    {
        if (!_values.TryGetValue(ModifyKey(key), out string? value))
        {
            return 0;
        }

        return ConvertToInt(value, out int result) ? result : 0;
    }

    /// <summary><c>TinyConfig::StrParams</c> (tinyconfig.cpp:125-129): empty when missing.</summary>
    public string StrParams(string key) => _values.TryGetValue(ModifyKey(key), out string? value) ? value : string.Empty;

    /// <summary><c>TinyConfig::PointParams</c> (tinyconfig.cpp:131-161): "<c>[ x, y ]</c>".</summary>
    public Point PointParams(string key, Point fallbackValue)
    {
        if (!_values.TryGetValue(ModifyKey(key), out string? value))
        {
            return fallbackValue;
        }

        Match match = PointRegex().Match(value);
        if (!match.Success)
        {
            return fallbackValue;
        }

        if (!ConvertToInt(match.Groups[1].Value, out int x) || !ConvertToInt(match.Groups[2].Value, out int y))
        {
            return fallbackValue;
        }

        return new Point(x, y);
    }

    /// <summary>
    /// <c>TinyConfig::ResolutionParams</c> (tinyconfig.cpp:163-262): supports the current
    /// "<c>W x H : SW x SH</c>", the old "<c>W x H x mult</c>" and the abbreviated "<c>W x H</c>"
    /// formats.
    /// </summary>
    public ResolutionInfo ResolutionParams(string key, ResolutionInfo fallbackValue)
    {
        if (!_values.TryGetValue(ModifyKey(key), out string? value))
        {
            return fallbackValue;
        }

        Match match = CurrentResolutionRegex().Match(value);
        if (match.Success)
        {
            if (!ConvertToInt(match.Groups[1].Value, out int gameWidth) || !ConvertToInt(match.Groups[2].Value, out int gameHeight)
                || !ConvertToInt(match.Groups[3].Value, out int screenWidth) || !ConvertToInt(match.Groups[4].Value, out int screenHeight))
            {
                return fallbackValue;
            }

            return new ResolutionInfo(gameWidth, gameHeight, screenWidth, screenHeight);
        }

        match = OldResolutionRegex().Match(value);
        if (match.Success)
        {
            if (!ConvertToInt(match.Groups[1].Value, out int gameWidth) || !ConvertToInt(match.Groups[2].Value, out int gameHeight)
                || !ConvertToInt(match.Groups[3].Value, out int screenMultiplier))
            {
                return fallbackValue;
            }

            if (screenMultiplier == 0)
            {
                return fallbackValue;
            }

            // Check for potential signed overflow on multiplication (tinyconfig.cpp:229-232).
            if (gameWidth > int.MaxValue / screenMultiplier || gameHeight > int.MaxValue / screenMultiplier)
            {
                return fallbackValue;
            }

            return new ResolutionInfo(gameWidth, gameHeight, gameWidth * screenMultiplier, gameHeight * screenMultiplier);
        }

        match = ShortResolutionRegex().Match(value);
        if (match.Success)
        {
            if (!ConvertToInt(match.Groups[1].Value, out int gameWidth) || !ConvertToInt(match.Groups[2].Value, out int gameHeight))
            {
                return fallbackValue;
            }

            return new ResolutionInfo(gameWidth, gameHeight);
        }

        return fallbackValue;
    }

    /// <summary><c>ModifyKey</c> (tinyconfig.cpp:47-60).</summary>
    private static string ModifyKey(string str)
    {
        string key = KeysText.ToLower(Trim(str));

        // Replace consecutive space-like characters with only one such character.
        StringBuilder squeezed = new(key.Length);
        for (int i = 0; i < key.Length; ++i)
        {
            char c = key[i];
            if (IsSpace(c) && squeezed.Length > 0 && IsSpace(squeezed[^1]))
            {
                continue;
            }

            squeezed.Append(IsSpace(c) ? ' ' : c);
        }

        return squeezed.ToString();
    }

    /// <summary><c>StringTrim</c> (tools.cpp:37-68) with the C locale <c>isspace</c>.</summary>
    private static string Trim(string str)
    {
        int start = 0;
        while (start < str.Length && IsSpace(str[start]))
        {
            ++start;
        }

        if (start == str.Length)
        {
            return string.Empty;
        }

        int end = str.Length - 1;
        while (end > start && IsSpace(str[end]))
        {
            --end;
        }

        return str[start..(end + 1)];
    }

    private static bool IsSpace(char c) => c is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';

    /// <summary><c>convertToInt</c> (tinyconfig.cpp:62-71): the whole string must be a decimal integer.</summary>
    private static bool ConvertToInt(string value, out int result) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result);

    [GeneratedRegex(@"^ *([0-9]+) *x *([0-9]+) *: *([0-9]+) *x *([0-9]+) *$")]
    private static partial Regex CurrentResolutionRegex();

    [GeneratedRegex(@"^ *([0-9]+) *x *([0-9]+) *x *([0-9]+) *$")]
    private static partial Regex OldResolutionRegex();

    [GeneratedRegex(@"^ *([0-9]+) *x *([0-9]+) *$")]
    private static partial Regex ShortResolutionRegex();

    [GeneratedRegex(@"^\[ *(-?[0-9]+) *, *(-?[0-9]+) *\]$")]
    private static partial Regex PointRegex();
}
