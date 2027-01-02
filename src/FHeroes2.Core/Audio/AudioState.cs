using System.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// The anonymous-namespace state of <c>src/engine/audio.cpp</c>: the audio mutex, the
/// initialization flag, the saved mute volumes, the sound sample manager, the music track manager
/// and the music restart worker (<c>audio.cpp:65-615</c>).
/// </summary>
internal static class AudioState
{
    /// <summary><c>std::recursive_mutex audioMutex</c> (audio.cpp:107). C# <see cref="Monitor"/> locks are reentrant.</summary>
    public static readonly object AudioMutex = new();

    /// <summary><c>std::atomic&lt;bool&gt; isInitialized</c> (audio.cpp:95).</summary>
    public static volatile bool IsInitialized;

    /// <summary><c>std::atomic&lt;int&gt; mixerChannelCount</c> (audio.cpp:97).</summary>
    public static int MixerChannelCount;

    /// <summary><c>bool isMuted</c> (audio.cpp:99).</summary>
    public static bool IsMuted;

    /// <summary><c>int savedMixerVolume</c> (audio.cpp:100).</summary>
    public static int SavedMixerVolume;

    /// <summary><c>int savedMusicVolume</c> (audio.cpp:101).</summary>
    public static int SavedMusicVolume;

    /// <summary><c>int musicFadeInMs</c> (audio.cpp:103).</summary>
    public static int MusicFadeInMs;

    /// <summary><c>SoundSampleManager soundSampleManager</c> (audio.cpp:199).</summary>
    public static readonly SoundSampleManager Samples = new();

    /// <summary><c>MusicTrackManager musicTrackManager</c> (audio.cpp:426).</summary>
    public static readonly MusicTrackManager Tracks = new();

    /// <summary><c>MusicRestartManager musicRestartManager</c> (audio.cpp:490).</summary>
    public static readonly MusicRestartManager Restarter = new();

    // Delegates must stay rooted while SDL_mixer holds their function pointers.
    private static readonly SdlMixerNative.ChannelFinishedCallback ChannelFinishedHandler = OnChannelFinished;
    private static readonly SdlMixerNative.MusicFinishedCallback MusicFinishedHandler = OnMusicFinished;

    public static SdlMixerNative.ChannelFinishedCallback ChannelFinishedCallback => ChannelFinishedHandler;

    public static SdlMixerNative.MusicFinishedCallback MusicFinishedCallback => MusicFinishedHandler;

    /// <summary>audio.cpp:203-209 <c>channelFinished</c> (called from a SDL_mixer thread).</summary>
    private static void OnChannelFinished(int channelId)
    {
        Debug.Assert(IsInitialized);
        Samples.ChannelFinished(channelId);
    }

    /// <summary>audio.cpp:494-500 <c>musicFinished</c> (called from a SDL_mixer thread).</summary>
    private static void OnMusicFinished()
    {
        Debug.Assert(IsInitialized);
        Restarter.RestartCurrentMusicTrack();
    }

    /// <summary>audio.cpp:568-583 <c>normalizeToSDLVolume</c>.</summary>
    public static int NormalizeToSdlVolume(int volumePercentage)
    {
        if (volumePercentage < 0)
        {
            Debug.Assert(false);
            return 0;
        }

        if (volumePercentage >= 100)
        {
            // Reserve an extra 0.5 dB for possible sound overloads in SDL_mixer, multiplying max
            // volume by 50/53.
            return SdlMixerNative.MIX_MAX_VOLUME * 50 / 53;
        }

        // MIX_MAX_VOLUME is divided by 10.6, not 10 to reserve an extra 0.5 dB for possible
        // sound overloads in SDL_mixer.
        return (int)((Math.Exp(Math.Log(10 + 1) * volumePercentage / 100.0) - 1) / 10.6 * SdlMixerNative.MIX_MAX_VOLUME);
    }

    /// <summary>audio.cpp:586-593 <c>syncChannelsVolume</c>.</summary>
    public static void SyncChannelsVolume()
    {
        if (SdlMixerNative.Mix_AllocateChannels(-1) < 2)
        {
            return;
        }

        SdlMixerNative.Mix_Volume(-1, SdlMixerNative.Mix_Volume(0, -1));
    }

    /// <summary>audio.cpp:597-613 <c>checkChannelsVolumeSync</c> (NDEBUG guard).</summary>
    public static bool CheckChannelsVolumeSync()
    {
        int channelsCount = SdlMixerNative.Mix_AllocateChannels(-1);
        if (channelsCount < 2)
        {
            return true;
        }

        int vol = SdlMixerNative.Mix_Volume(0, -1);
        for (int i = 1; i < channelsCount; ++i)
        {
            if (SdlMixerNative.Mix_Volume(i, -1) != vol)
            {
                return false;
            }
        }

        return true;
    }
}
