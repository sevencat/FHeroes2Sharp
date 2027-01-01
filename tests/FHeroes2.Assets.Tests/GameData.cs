namespace FHeroes2.Assets.Tests;

/// <summary>
/// Locates the real game data for the integration tests. Tests return early when the data is not
/// available, so a fresh clone can still run the full suite.
/// </summary>
internal static class GameData
{
    public const string DataDirectoryEnvironmentVariable = "FHEROES2_TEST_DATA";

    /// <summary>Returns the full path of <paramref name="archiveName"/> or <see langword="null"/>.</summary>
    public static string? FindArchive(string archiveName)
    {
        string? dataDirectory = DataDirectory();
        if (dataDirectory is null)
        {
            return null;
        }

        string candidate = Path.Combine(dataDirectory, archiveName);
        return File.Exists(candidate) ? candidate : null;
    }

    /// <summary>
    /// Returns the directory that holds the archive files (<c>Data/</c> below the fheroes2
    /// reference build), or <see langword="null"/> when it is not available.
    /// </summary>
    public static string? DataDirectory()
    {
        foreach (string root in CandidateRoots())
        {
            foreach (string directory in new[] { Path.Combine(root, "Data"), root })
            {
                if (File.Exists(Path.Combine(directory, "Heroes2.agg")))
                {
                    return directory;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Returns a root directory that <see cref="AssetLocator"/> can be pointed at through the
    /// <c>FHEROES2_DATA</c> environment variable: it must contain a <c>data</c> sub directory with
    /// the archives.
    /// </summary>
    public static string? AssetRoot()
    {
        foreach (string root in CandidateRoots())
        {
            if (File.Exists(Path.Combine(root, "data", "Heroes2.agg")) || File.Exists(Path.Combine(root, "Data", "Heroes2.agg")))
            {
                return root;
            }
        }

        return null;
    }

    private static IEnumerable<string> CandidateRoots()
    {
        string? fromEnvironment = Environment.GetEnvironmentVariable(DataDirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            yield return fromEnvironment;
        }

        // The reference build kept in the repository carries the game data next to its executable.
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            yield return Path.Combine(directory.FullName, "ref", "fh2");
            directory = directory.Parent;
        }
    }
}
