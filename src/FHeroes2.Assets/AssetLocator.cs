namespace FHeroes2.Assets;

/// <summary>
/// Resolves the game data directory and finds the resource files in it. It is the counterpart of
/// the directory search in fheroes2 <c>src/fheroes2/system/settings.cpp</c> and
/// <c>src/engine/dir.cpp</c>, plus the path helpers of <c>src/engine/system.cpp</c>.
/// </summary>
/// <remarks>
/// <para>
/// Source: <c>Settings::GetRootDirs</c> (settings.cpp:650), <c>Settings::FindFiles</c>
/// (settings.cpp:718), <c>ListFiles::ReadDir</c> (dir.cpp:162), <c>ListFiles::FindFileInDir</c>
/// (dir.cpp:167), <c>getFilesFromDirectory</c> (dir.cpp:58), <c>nameFilter</c> (dir.cpp:45) and
/// <c>System::concatPath</c> (system.cpp:313).
/// </para>
/// <para>
/// The reference root directory list is: the <c>FHEROES2_DATA</c> environment variable, the
/// directory of the executable, the user config directory (<c>fheroes2</c>), the user data
/// directory (<c>fheroes2</c>), and the compile time <c>FHEROES2_DATA</c> path when defined
/// (this port has no compile time path; instead the repository fallback <c>ref/fh2</c> is
/// offered to the tests, never to the shipped client).
/// </para>
/// </remarks>
public static class AssetLocator
{
    /// <summary>Environment variable that holds the game data directory, <c>FHEROES2_DATA</c>.</summary>
    public const string DataDirectoryEnvironmentVariable = "FHEROES2_DATA";

    /// <summary>Name of the base archive, <c>heroes2.agg</c> (agg.cpp:60).</summary>
    public const string BaseArchiveName = "heroes2.agg";

    /// <summary>Name of the expansion archive, <c>heroes2x.agg</c> (agg.cpp:101-102).</summary>
    public const string ExpansionArchiveName = "heroes2x.agg";

    /// <summary>
    /// Returns the root directories that are searched for game data, in the order the reference
    /// tries them (<c>Settings::GetRootDirs</c>, settings.cpp:650-716).
    /// </summary>
    /// <param name="executablePath">Path of the running executable; its directory is the
    /// "location of the application" entry (settings.cpp:670-674).</param>
    public static List<string> GetRootDirectories(string? executablePath = null)
    {
        List<string> result = [];

        // settings.cpp:661-665: the FHEROES2_DATA environment variable.
        string? environment = Environment.GetEnvironmentVariable(DataDirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(environment) && !result.Contains(environment))
        {
            result.Add(environment);
        }

        // settings.cpp:670-674: System::GetParentDirectory( _programPath ).
        string programPath = executablePath ?? Environment.ProcessPath ?? string.Empty;
        string applicationPath = GetParentDirectory(programPath);
        if (!string.IsNullOrEmpty(applicationPath) && !result.Contains(applicationPath))
        {
            result.Add(applicationPath);
        }

        // settings.cpp:676: System::appendOSSpecificDirectories (empty on Windows).
        AppendOsSpecificDirectories(result);

        // settings.cpp:694-706: user config directory and user data directory ("fheroes2").
        string configPath = GetConfigDirectory("fheroes2");
        if (!string.IsNullOrEmpty(configPath) && !result.Contains(configPath))
        {
            result.Add(configPath);
        }

        string dataPath = GetDataDirectory("fheroes2");
        if (!string.IsNullOrEmpty(dataPath) && !result.Contains(dataPath))
        {
            result.Add(dataPath);
        }

        // settings.cpp:708-710: remove entries that are not directories, keep the empty path
        // because it means the current directory.
        result.RemoveAll(path => !string.IsNullOrEmpty(path) && !Directory.Exists(path));

        return result;
    }

    /// <summary>
    /// Lists the files whose name ends with <paramref name="fileNameFilter"/> in
    /// <paramref name="prefixDirectory"/> below every root directory, the way
    /// <c>Settings::FindFiles</c> (settings.cpp:718-741) does with <c>exactMatch == false</c>.
    /// </summary>
    /// <remarks>
    /// The filter is a case-insensitive suffix match (dir.cpp:45-57), the directory entries keep
    /// the enumeration order of <see cref="Directory.EnumerateFiles(string)"/>.
    /// </remarks>
    public static List<string> FindFiles(string prefixDirectory, string fileNameFilter, string? executablePath = null)
    {
        List<string> result = [];

        foreach (string root in GetRootDirectories(executablePath))
        {
            // settings.cpp:723: path = prefixDir.empty() ? dir : System::concatPath( dir, prefixDir )
            string path = string.IsNullOrEmpty(prefixDirectory) ? root : ConcatPath(root, prefixDirectory);
            if (!Directory.Exists(path))
            {
                continue;
            }

            result.AddRange(ReadDir(path, fileNameFilter));
        }

        return result;
    }

    /// <summary>
    /// Lists the files of <paramref name="directory"/> whose name ends with
    /// <paramref name="filter"/> (case-insensitive), the body of <c>ListFiles::ReadDir</c>
    /// (dir.cpp:162-165) which calls <c>getFilesFromDirectory</c> (dir.cpp:58).
    /// </summary>
    public static List<string> ReadDir(string directory, string filter)
    {
        List<string> files = [];

        if (!Directory.Exists(directory))
        {
            return files;
        }

        foreach (string entry in Directory.EnumerateFiles(directory))
        {
            string fileName = Path.GetFileName(entry);
            if (NameFilter(fileName, needExactMatch: false, filter))
            {
                files.Add(entry);
            }
        }

        return files;
    }

    /// <summary>
    /// Adds the path of <paramref name="fileName"/> inside <paramref name="directory"/> when that
    /// file exists, the case-insensitive "first found file" search of <c>ListFiles::FindFileInDir</c>
    /// (dir.cpp:167-182).
    /// </summary>
    public static bool FindFileInDir(string directory, string fileName, out string fullPath)
    {
        fullPath = ConcatPath(directory, fileName);
        if (!File.Exists(fullPath))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Returns the directory of <paramref name="path"/> as a string, the counterpart of
    /// <c>System::GetParentDirectory</c> (system.cpp:400-403).
    /// </summary>
    public static string GetParentDirectory(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        return Path.GetDirectoryName(path) ?? string.Empty;
    }

    /// <summary>Joins two path parts, the counterpart of <c>System::concatPath</c> (system.cpp:313-316).</summary>
    public static string ConcatPath(string left, string right) => Path.Combine(left, right);

    /// <summary>
    /// The suffix filter of <c>dir.cpp:45-57</c>: a case-insensitive comparison of the tail of
    /// the file name, or an exact name match when <paramref name="needExactMatch"/> is set.
    /// </summary>
    private static bool NameFilter(string fileName, bool needExactMatch, string filter)
    {
        if (!needExactMatch && filter.Length == 0)
        {
            return true;
        }

        if (fileName.Length < filter.Length)
        {
            return false;
        }

        if (needExactMatch && fileName.Length != filter.Length)
        {
            return false;
        }

        return string.Equals(
            fileName[^filter.Length..],
            filter,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// <c>System::GetConfigDirectory</c> (system.cpp:330-359): on Windows it is the home directory
    /// of the user, resolved to the same place the reference picks.
    /// </summary>
    public static string GetConfigDirectory(string appName)
    {
        return GetHomeDirectory(appName);
    }

    /// <summary><c>System::GetDataDirectory</c> (system.cpp:362-396).</summary>
    public static string GetDataDirectory(string appName)
    {
        return GetHomeDirectory(appName);
    }

    /// <summary>
    /// The Windows branch of <c>System::GetHomeDirectory</c> (system.cpp:58-124): the
    /// <c>SDL_GetPrefPath</c> user directory. This port keeps it free of SDL so the Core/Assets
    /// layers stay headless; the directory only has to be a stable per-user location for
    /// settings and saves (M9).
    /// </summary>
    private static string GetHomeDirectory(string appName)
    {
        string basePath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(basePath))
        {
            return string.Empty;
        }

        return ConcatPath(basePath, appName);
    }

    /// <summary><c>System::appendOSSpecificDirectories</c> (system.cpp:318-328): empty on desktop platforms.</summary>
    private static void AppendOsSpecificDirectories(List<string> directories)
    {
        _ = directories;
    }
}
