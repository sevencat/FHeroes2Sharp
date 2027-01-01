namespace FHeroes2.Core.Diagnostics;

/// <summary>Version information of the port itself and of the reference implementation.</summary>
/// <remarks>
/// C#-only; the reference prints its version from <c>version.h</c> and <c>version.txt</c>.
/// </remarks>
public static class BuildInfo
{
    /// <summary>Version of this C# port.</summary>
    public const string Version = "0.1.0";

    /// <summary>Milestone that is currently implemented.</summary>
    public const string Milestone = "M0";

    /// <summary>Reference C++ implementation the port is derived from.</summary>
    public const string ReferenceImplementation = "fheroes2 1.1.19";

    /// <summary>Short product name shown in window titles and diagnostics.</summary>
    public const string ProductName = "FHeroes2Sharp";

    public static string DisplayName => $"{ProductName} {Version} ({Milestone})";
}
