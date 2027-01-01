namespace FHeroes2.Assets.Tests;

[Collection("GameDataEnvironment")]
public sealed class AssetLocatorTests
{
    private static string CreateTempRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), $"fh2-locator-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public void ReadDir_MatchesTheFilterCaseInsensitivelyAsASuffix()
    {
        string root = CreateTempRoot();

        try
        {
            File.WriteAllBytes(Path.Combine(root, "heroes2.agg"), []);
            File.WriteAllBytes(Path.Combine(root, "Heroes2X.AGG"), []);
            File.WriteAllBytes(Path.Combine(root, "notes.txt"), []);
            File.WriteAllBytes(Path.Combine(root, "agg"), []);

            // dir.cpp:45-57 nameFilter: a suffix match, case-insensitive.
            List<string> files = AssetLocator.ReadDir(root, ".agg");
            Assert.Equal(2, files.Count);
            Assert.Contains("heroes2.agg", files.Select(Path.GetFileName));
            Assert.Contains("Heroes2X.AGG", files.Select(Path.GetFileName));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ReadDir_KeepsTheFilterIgnoringCaseForMixedNames()
    {
        string root = CreateTempRoot();

        try
        {
            File.WriteAllBytes(Path.Combine(root, "A.aGg"), []);
            File.WriteAllBytes(Path.Combine(root, "B.AGG"), []);
            File.WriteAllBytes(Path.Combine(root, "C.agg.bak"), []);

            // The ".agg.bak" file does not end with ".agg", the other two do.
            List<string> files = AssetLocator.ReadDir(root, ".AGG");
            Assert.Equal(2, files.Count);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void FindFiles_SearchesThePrefixDirectoryBelowTheDataRoot()
    {
        string root = CreateTempRoot();

        try
        {
            string previous = Environment.GetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable)!;
            Directory.CreateDirectory(Path.Combine(root, "data"));
            File.WriteAllBytes(Path.Combine(root, "data", "heroes2.agg"), []);
            File.WriteAllBytes(Path.Combine(root, "heroes2.agg"), []);

            try
            {
                Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, root);

                // settings.cpp:718-741: prefixDir "data" -> <root>/data/heroes2.agg only.
                List<string> found = AssetLocator.FindFiles("data", ".agg");
                Assert.Contains(Path.Combine(root, "data", "heroes2.agg"), found);
                Assert.DoesNotContain(Path.Combine(root, "heroes2.agg"), found);
            }
            finally
            {
                Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, previous);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void FindFiles_WithoutPrefixDirectoryUsesTheRootItself()
    {
        string root = CreateTempRoot();

        try
        {
            string? previous = Environment.GetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable);
            File.WriteAllBytes(Path.Combine(root, "heroes2.agg"), []);

            try
            {
                Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, root);

                List<string> found = AssetLocator.FindFiles(string.Empty, ".agg");
                Assert.Contains(Path.Combine(root, "heroes2.agg"), found);
            }
            finally
            {
                Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, previous);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GetRootDirectories_PutsTheEnvironmentVariableFirst()
    {
        string root = CreateTempRoot();

        try
        {
            string? previous = Environment.GetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable);

            try
            {
                Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, root);

                List<string> roots = AssetLocator.GetRootDirectories(executablePath: null);

                // settings.cpp:661-665: the FHEROES2_DATA environment variable comes first.
                Assert.Equal(root, roots[0]);

                // settings.cpp:708-710: entries that are not directories are dropped.
                Assert.All(roots, path => Assert.True(string.IsNullOrEmpty(path) || Directory.Exists(path)));
            }
            finally
            {
                Environment.SetEnvironmentVariable(AssetLocator.DataDirectoryEnvironmentVariable, previous);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GetRootDirectories_IncludesTheExecutableDirectory()
    {
        string root = CreateTempRoot();

        try
        {
            string exeDirectory = Path.Combine(root, "bin");
            Directory.CreateDirectory(exeDirectory);
            string exePath = Path.Combine(exeDirectory, "FHeroes2Sharp.exe");

            List<string> roots = AssetLocator.GetRootDirectories(exePath);

            // settings.cpp:670-674: System::GetParentDirectory( _programPath ).
            Assert.Contains(exeDirectory, roots);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GetParentDirectory_OfAnExecutablePath()
    {
        // system.cpp:400-403.
        string path = Path.Combine(Path.GetTempPath(), "game", "sub", "game.exe");
        Assert.Equal(Path.Combine(Path.GetTempPath(), "game", "sub"), AssetLocator.GetParentDirectory(path));
        Assert.Equal(string.Empty, AssetLocator.GetParentDirectory(string.Empty));
    }

    [Fact]
    public void FindFileInDir_FindsOnlyExistingFiles()
    {
        string root = CreateTempRoot();

        try
        {
            File.WriteAllBytes(Path.Combine(root, "heroes2.agg"), [1]);

            Assert.True(AssetLocator.FindFileInDir(root, "heroes2.agg", out string found));
            Assert.Equal(Path.Combine(root, "heroes2.agg"), found);
            Assert.False(AssetLocator.FindFileInDir(root, "missing.agg", out _));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ConcatPath_JoinsTheTwoParts()
    {
        // system.cpp:313-316.
        string joined = AssetLocator.ConcatPath("data", "heroes2.agg");
        Assert.Equal(Path.Combine("data", "heroes2.agg"), joined);
    }
}
