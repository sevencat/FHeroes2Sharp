using System.Runtime.InteropServices;

namespace FHeroes2.Core.Input;

/// <summary>
/// <c>fheroes2::KeySymGetName</c> (fheroes2 <c>src/engine/localevent.cpp:1167-1170</c>): the
/// SDL key name of a key, with the special mouse-button names of
/// <c>EventEngine::getKeyName</c> (localevent.cpp:557-568).
/// </summary>
public static partial class KeySym
{
    private static readonly Lazy<Func<int, string>?> SdlGetKeyName = new(LoadSdlGetKeyName);

    /// <summary>
    /// Returns the SDL name of <paramref name="key"/>; <c>"Mouse Backward"</c> and
    /// <c>"Mouse Forward"</c> for the two mouse buttons, like the reference.
    /// </summary>
    public static string GetName(Keys key)
    {
        if (key == Keys.KEY_MOUSE_BUTTON_BACKWARD)
        {
            return "Mouse Backward";
        }

        if (key == Keys.KEY_MOUSE_BUTTON_FORWARD)
        {
            return "Mouse Forward";
        }

        Func<int, string>? getKeyName = SdlGetKeyName.Value;
        if (getKeyName is null)
        {
            return string.Empty;
        }

        return getKeyName(GetSDLKey(key)) ?? string.Empty;
    }

    private static Func<int, string>? LoadSdlGetKeyName()
    {
        foreach (string library in CandidateLibraries())
        {
            // A bare name is searched in the application directory of the current process
            // (the game keeps SDL2.dll next to its executable, ref/fheroes2.cpp copies it);
            // NativeLibrary.TryLoad with an assembly handle would only look at the Core
            // assembly folder, so resolve the path explicitly first.
            string? path = ResolveLibraryPath(library);
            if (path is null)
            {
                continue;
            }

            if (!NativeLibrary.TryLoad(path, out IntPtr handle))
            {
                continue;
            }

            if (!NativeLibrary.TryGetExport(handle, "SDL_GetKeyName", out IntPtr export))
            {
                continue;
            }

            var sdlGetKeyName = Marshal.GetDelegateForFunctionPointer<SdlGetKeyNameDelegate>(export);
            return keycode => Marshal.PtrToStringAnsi(sdlGetKeyName(keycode)) ?? string.Empty;
        }

        return null;
    }

    private static string? ResolveLibraryPath(string library)
    {
        if (Path.IsPathRooted(library))
        {
            return File.Exists(library) ? library : null;
        }

        if (OperatingSystem.IsWindows() && !library.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            library += ".dll";
        }

        // 1. The application directory (where the game executable lives, SDL2.dll is copied there).
        string appDirectory = AppContext.BaseDirectory;
        string candidate = Path.Combine(appDirectory, library);
        if (File.Exists(candidate))
        {
            return candidate;
        }

        // 2. The directory of the entry assembly and the current working directory.
        string? processDirectory = Path.GetDirectoryName(Environment.ProcessPath);
        foreach (string? directory in new[] { processDirectory, Environment.CurrentDirectory })
        {
            if (string.IsNullOrEmpty(directory))
            {
                continue;
            }

            candidate = Path.Combine(directory, library);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        // 3. Whatever the platform loader finds by the bare name (PATH on Windows). The probe
        //    load also registers the library for the real NativeLibrary.TryLoad call.
        return NativeLibrary.TryLoad(library, typeof(KeySym).Assembly, searchPath: null, out _) ? library : null;
    }

    private static string[] CandidateLibraries()
    {
        if (OperatingSystem.IsWindows())
        {
            return ["SDL2.dll", "SDL2"];
        }

        if (OperatingSystem.IsMacOS())
        {
            return ["libSDL2-2.0.0.dylib", "libSDL2.dylib"];
        }

        return ["libSDL2-2.0.so.0", "libSDL2.so"];
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr SdlGetKeyNameDelegate(int keycode);
}
