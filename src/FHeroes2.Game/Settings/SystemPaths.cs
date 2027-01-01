using System.Runtime.InteropServices;

namespace FHeroes2.Game;

/// <summary>
/// The subset of <c>System::</c> path helpers (<c>src/engine/system.cpp</c>) needed by the
/// settings and hotkey persistence.
/// </summary>
public static class SystemPaths
{
    private static readonly object CacheLock = new();
    private static readonly Dictionary<string, string> ConfigDirectoryCache = new(StringComparer.Ordinal);

    /// <summary><c>System::concatPath</c> (system.cpp): joins two path parts with the directory separator.</summary>
    public static string ConcatPath(string left, string right)
    {
        if (left.Length == 0)
        {
            return right;
        }

        if (right.Length == 0)
        {
            return left;
        }

        if (left.EndsWith('/') || left.EndsWith('\\'))
        {
            return left + right.TrimStart('/', '\\');
        }

        return left + "/" + right.TrimStart('/', '\\');
    }

    /// <summary>
    /// <c>System::GetConfigDirectory( appName )</c> (system.cpp:330-360): <c>$XDG_CONFIG_HOME/app</c>
    /// or <c>$HOME/.config/app</c> on Linux, otherwise <c>GetHomeDirectory</c> (system.cpp:79-119):
    /// <c>$HOME/.app</c>, then <c>%APPDATA%/app</c>, then the SDL preference path.
    /// </summary>
    public static string GetConfigDirectory(string appName)
    {
        lock (CacheLock)
        {
            if (ConfigDirectoryCache.TryGetValue(appName, out string? cached))
            {
                return cached;
            }

            string result;
            if (OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid())
            {
                string? configEnv = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
                if (!string.IsNullOrEmpty(configEnv))
                {
                    result = ConcatPath(configEnv, appName);
                }
                else
                {
                    string? homeEnv = Environment.GetEnvironmentVariable("HOME");
                    result = !string.IsNullOrEmpty(homeEnv) ? ConcatPath(ConcatPath(homeEnv, ".config"), appName) : string.Empty;
                }
            }
            else
            {
                result = GetHomeDirectory(appName);
            }

            ConfigDirectoryCache[appName] = result;
            return result;
        }
    }

    /// <summary><c>GetHomeDirectory</c> (system.cpp:79-119) for desktop platforms.</summary>
    private static string GetHomeDirectory(string appName)
    {
        string? homeEnv = Environment.GetEnvironmentVariable("HOME");
        if (!string.IsNullOrEmpty(homeEnv))
        {
            return ConcatPath(homeEnv, "." + appName);
        }

        string? dataEnv = Environment.GetEnvironmentVariable("APPDATA");
        if (!string.IsNullOrEmpty(dataEnv))
        {
            return ConcatPath(dataEnv, appName);
        }

        return SdlGetPrefPath(appName);
    }

    /// <summary>
    /// Fallback of <c>SDL_GetPrefPath( "", appName )</c> (system.cpp:114-116). Loads SDL2 lazily so
    /// the game layer keeps working without the native library.
    /// </summary>
    private static string SdlGetPrefPath(string appName)
    {
        string[] candidates = OperatingSystem.IsWindows()
            ? ["SDL2.dll", "SDL2"]
            : OperatingSystem.IsMacOS() ? ["libSDL2-2.0.0.dylib", "libSDL2.dylib"] : ["libSDL2-2.0.so.0", "libSDL2.so"];

        foreach (string library in candidates)
        {
            if (!NativeLibrary.TryLoad(library, typeof(SystemPaths).Assembly, searchPath: null, out IntPtr handle)
                || !NativeLibrary.TryGetExport(handle, "SDL_GetPrefPath", out IntPtr export))
            {
                continue;
            }

            SdlGetPrefPathDelegate getPrefPath = Marshal.GetDelegateForFunctionPointer<SdlGetPrefPathDelegate>(export);
            IntPtr org = Marshal.StringToCoTaskMemUTF8(string.Empty);
            IntPtr path;
            try
            {
                path = getPrefPath(org, appName);
            }
            finally
            {
                Marshal.FreeCoTaskMem(org);
            }
            if (path != IntPtr.Zero)
            {
                string? result = Marshal.PtrToStringUTF8(path);
                SdlFreeDelegate? free = GetSdlFree(handle);
                free?.Invoke(path);
                if (!string.IsNullOrEmpty(result))
                {
                    return result!;
                }
            }
        }

        return string.Empty;
    }

    private static SdlFreeDelegate? GetSdlFree(IntPtr handle) =>
        NativeLibrary.TryGetExport(handle, "SDL_free", out IntPtr export) ? Marshal.GetDelegateForFunctionPointer<SdlFreeDelegate>(export) : null;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr SdlGetPrefPathDelegate(IntPtr org, [MarshalAs(UnmanagedType.LPUTF8Str)] string app);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void SdlFreeDelegate(IntPtr mem);
}
