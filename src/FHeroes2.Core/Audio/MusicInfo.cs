using System.Diagnostics;
using FHeroes2.Core.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// A music track stored in the music database: its source (an in-memory buffer or a file path)
/// and the playback position remembered across <c>RESUME_AND_PLAY_INFINITE</c> restarts
/// (<c>MusicInfo</c>, audio.cpp:211-283).
/// </summary>
internal sealed class MusicInfo
{
    private readonly byte[]? _memorySource;
    private readonly string? _fileSource;
    private double _position;

    /// <summary>audio.cpp:214-218 <c>MusicInfo( std::vector&lt;uint8_t&gt; v )</c>.</summary>
    public MusicInfo(byte[] memorySource)
    {
        _memorySource = memorySource;
    }

    /// <summary>audio.cpp:220-224 <c>MusicInfo( std::string file )</c>.</summary>
    public MusicInfo(string fileSource)
    {
        _fileSource = fileSource;
    }

    /// <summary>
    /// audio.cpp:232-268 <c>createMusic()</c>: creates a fresh <c>Mix_Music</c> for the source.
    /// <c>Mix_Music</c> objects are never cached because they keep the decoder state.
    /// </summary>
    public IntPtr CreateMusic()
    {
        if (_memorySource is not null)
        {
            // The reference passes freesrc = 0 and frees the SDL_RWops with SDL_FreeRW after the
            // synchronous load; passing freesrc = 1 lets SDL_mixer close it on both paths.
            unsafe
            {
                fixed (byte* ptr = _memorySource)
                {
                    IntPtr rwops = SdlMixerNative.SDL_RWFromConstMem((IntPtr)ptr, _memorySource.Length);
                    if (rwops == IntPtr.Zero)
                    {
                        GameLog.Error($"Failed to create a music track from memory. The error: {SdlMixerNative.GetSdlError()}");
                        return IntPtr.Zero;
                    }

                    IntPtr result = SdlMixerNative.Mix_LoadMUS_RW(rwops, 1);
                    if (result == IntPtr.Zero)
                    {
                        GameLog.Error($"Failed to create a music track from memory. The error: {SdlMixerNative.GetMixError()}");
                    }

                    return result;
                }
            }
        }

        if (_fileSource is not null)
        {
            IntPtr result = SdlMixerNative.Mix_LoadMUS(_fileSource);
            if (result == IntPtr.Zero)
            {
                GameLog.Error($"Failed to create a music track from file {_fileSource}. The error: {SdlMixerNative.GetMixError()}");
            }

            return result;
        }

        Debug.Assert(false);
        return IntPtr.Zero;
    }

    /// <summary>audio.cpp:270-273 <c>getPosition()</c>.</summary>
    public double GetPosition() => _position;

    /// <summary>audio.cpp:275-278 <c>setPosition()</c>.</summary>
    public void SetPosition(double pos) => _position = pos;
}
