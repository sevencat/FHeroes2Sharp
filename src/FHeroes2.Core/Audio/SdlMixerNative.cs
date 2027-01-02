using System.Runtime.InteropServices;

namespace FHeroes2.Core.Audio;

/// <summary>
/// The native SDL2 / SDL2_mixer entry points used by <c>src/engine/audio.cpp</c>. The C++
/// reference includes <c>SDL_audio.h</c>, <c>SDL_error.h</c>, <c>SDL_mixer.h</c> and
/// <c>SDL_rwops.h</c>; the port declares the same functions directly because only the
/// <c>FHeroes2.App</c> project references the managed SDL2 bindings.
/// </summary>
internal static class SdlMixerNative
{
    private const string SdlLibrary = "SDL2";
    private const string MixerLibrary = "SDL2_mixer";

    // SDL_audio.h / SDL_mixer.h constants.
    public const uint SDL_INIT_AUDIO = 0x00000010u;
    public const ushort AUDIO_S16SYS = 0x8010; // AUDIO_S16LSB on little-endian platforms.
    public const int MIX_INIT_FLAC = 0x00000001;
    public const int MIX_INIT_MOD = 0x00000002;
    public const int MIX_INIT_MP3 = 0x00000008;
    public const int MIX_INIT_OGG = 0x00000010;
    public const int MIX_INIT_MID = 0x00000020;
    public const int MIX_MAX_VOLUME = 128;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void ChannelFinishedCallback(int channel);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void MusicFinishedCallback();

    [DllImport(SdlLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern uint SDL_WasInit(uint flags);

    [DllImport(SdlLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern IntPtr SDL_RWFromConstMem(IntPtr mem, int size);

    [DllImport(SdlLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern IntPtr SDL_GetError();

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_Init(int flags);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void Mix_Quit();

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_OpenAudio(int frequency, ushort format, int channels, int chunksize);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_QuerySpec(out int frequency, out ushort format, out int channels);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void Mix_CloseAudio();

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_AllocateChannels(int numchans);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_Volume(int channel, int volume);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_VolumeMusic(int volume);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_VolumeChunk(IntPtr chunk, int volume);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_PlayChannel(int channel, IntPtr chunk, int loops);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_HaltChannel(int channel);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_Playing(int channel);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_Pause(int channel);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_Resume(int channel);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_SetPosition(int channel, short angle, byte distance);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern IntPtr Mix_LoadWAV_RW(IntPtr src, int freesrc);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void Mix_FreeChunk(IntPtr chunk);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern IntPtr Mix_GetError();

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void Mix_ChannelFinished(ChannelFinishedCallback? callback);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void Mix_HookMusicFinished(MusicFinishedCallback? callback);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern IntPtr Mix_LoadMUS([MarshalAs(UnmanagedType.LPUTF8Str)] string file);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern IntPtr Mix_LoadMUS_RW(IntPtr src, int freesrc);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern void Mix_FreeMusic(IntPtr music);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_FadeInMusic(IntPtr music, int loops, int ms);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_FadeInMusicPos(IntPtr music, int loops, int ms, double position);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_HaltMusic();

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_PlayingMusic();

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_SetSoundFonts([MarshalAs(UnmanagedType.LPUTF8Str)] string paths);

    [DllImport(MixerLibrary, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    public static extern int Mix_SetTimidityCfg([MarshalAs(UnmanagedType.LPUTF8Str)] string path);

    public static string GetSdlError() => Marshal.PtrToStringUTF8(SDL_GetError()) ?? string.Empty;

    public static string GetMixError() => Marshal.PtrToStringUTF8(Mix_GetError()) ?? string.Empty;
}
