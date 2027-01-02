using System.Diagnostics;
using FHeroes2.Core.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// Audio initialization and deinitialization (<c>namespace Audio</c>, audio.h:34-45, audio.cpp:617-788).
/// </summary>
public static class Audio
{
    /// <summary><c>Audio::Init</c> (audio.cpp:617-707).</summary>
    public static void Init()
    {
        lock (AudioState.AudioMutex)
        {
            if (AudioState.IsInitialized)
            {
                // You are trying to initialize an already initialized system.
                Debug.Assert(false);
                return;
            }

            if (!IsAudioComponentInitialized())
            {
                GameLog.Error("The audio subsystem was not initialized.");
                return;
            }

            try
            {
                const int initializationFlags = SdlMixerNative.MIX_INIT_FLAC | SdlMixerNative.MIX_INIT_MP3 | SdlMixerNative.MIX_INIT_OGG | SdlMixerNative.MIX_INIT_MID;
                int initializedFlags = SdlMixerNative.Mix_Init(initializationFlags);
                if ((initializedFlags & initializationFlags) != initializationFlags)
                {
                    GameLog.Warn($"Expected music initialization flags as {initializationFlags} but received {initializedFlags & initializationFlags}");

                    if ((initializedFlags & SdlMixerNative.MIX_INIT_FLAC) == 0)
                    {
                        GameLog.Warn("FLAC module failed to be initialized");
                    }

                    if ((initializedFlags & SdlMixerNative.MIX_INIT_MP3) == 0)
                    {
                        GameLog.Warn("MP3 module failed to be initialized");
                    }

                    if ((initializedFlags & SdlMixerNative.MIX_INIT_OGG) == 0)
                    {
                        GameLog.Warn("OGG module failed to be initialized");
                    }

                    if ((initializedFlags & SdlMixerNative.MIX_INIT_MID) == 0)
                    {
                        GameLog.Warn("MID module failed to be initialized");
                    }
                }

                // audio.cpp:67-93 AudioSpec: 44100 Hz signed 16-bit stereo, 2048 sample chunks.
                const int audioFrequency = 44100;
                const ushort audioFormat = SdlMixerNative.AUDIO_S16SYS;
                const int audioChannels = 2;
                const int audioChunkSize = 2048;

                if (SdlMixerNative.Mix_OpenAudio(audioFrequency, audioFormat, audioChannels, audioChunkSize) != 0)
                {
                    GameLog.Error($"Failed to initialize an audio device. The error: {SdlMixerNative.GetMixError()}");
                    return;
                }

                int deviceInitCount = SdlMixerNative.Mix_QuerySpec(out int frequency, out ushort format, out int channels);
                if (deviceInitCount == 0)
                {
                    GameLog.Error($"Failed to query an audio device specs. The error: {SdlMixerNative.GetMixError()}");
                }

                if (deviceInitCount != 1)
                {
                    // The device must be opened only once.
                    Debug.Assert(false);
                    GameLog.Error("Trying to initialize an audio system that has been already initialized.");
                }

                if (audioFrequency != frequency)
                {
                    GameLog.Warn($"Audio frequency is initialized as {frequency} instead of {audioFrequency}");
                }

                if (audioFormat != format)
                {
                    GameLog.Error($"Audio format is initialized as {format} instead of {audioFormat}");
                }

                if (audioChannels != channels)
                {
                    GameLog.Error($"Number of audio channels is initialized as {channels} instead of {audioChannels}");
                }

                // Make sure that all mixer channels have the same volume settings.
                AudioState.SyncChannelsVolume();

                // By default this value should be MIX_CHANNELS.
                AudioState.MixerChannelCount = SdlMixerNative.Mix_AllocateChannels(-1);

                AudioState.IsMuted = false;
                AudioState.SavedMixerVolume = 0;
                AudioState.SavedMusicVolume = 0;

                AudioState.Restarter.CreateWorker();

                SdlMixerNative.Mix_ChannelFinished(AudioState.ChannelFinishedCallback);
                SdlMixerNative.Mix_HookMusicFinished(AudioState.MusicFinishedCallback);

                AudioState.IsInitialized = true;
            }
            catch (DllNotFoundException exception)
            {
                GameLog.Error("The SDL2_mixer library is not available", exception);
            }
            catch (EntryPointNotFoundException exception)
            {
                GameLog.Error("The SDL2_mixer library is missing an audio entry point", exception);
            }
        }
    }

    /// <summary><c>Audio::Quit</c> (audio.cpp:709-749).</summary>
    public static void Quit()
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                // Nothing to do.
                return;
            }

            if (!IsAudioComponentInitialized())
            {
                // Something wrong with the logic! The component must be initialized.
                Debug.Assert(false);
                return;
            }

            Music.Stop();
            Mixer.Stop();

            SdlMixerNative.Mix_ChannelFinished(null);
            SdlMixerNative.Mix_HookMusicFinished(null);

            AudioState.Samples.ClearFinishedSamples();

            AudioState.Tracks.ClearFinishedMusic();
            AudioState.Tracks.ClearMusicDB();

            SdlMixerNative.Mix_CloseAudio();
            SdlMixerNative.Mix_Quit();

            AudioState.MixerChannelCount = 0;

            AudioState.IsInitialized = false;
        }

        // We can't hold the audioMutex here because if MusicRestartManager's working thread is
        // already waiting on it, then there will be a deadlock while waiting for it to join.
        AudioState.Restarter.StopWorker();
    }

    /// <summary><c>Audio::Mute</c> (audio.cpp:751-767).</summary>
    public static void Mute()
    {
        lock (AudioState.AudioMutex)
        {
            if (AudioState.IsMuted || !AudioState.IsInitialized)
            {
                return;
            }

            Debug.Assert(SdlMixerNative.Mix_AllocateChannels(-1) > 0 && AudioState.CheckChannelsVolumeSync());

            AudioState.IsMuted = true;

            // Mix_Volume( -1, X ) returns the average of all channels' volumes, but since they all
            // have to have the same volume it is safe to use its result here.
            AudioState.SavedMixerVolume = SdlMixerNative.Mix_Volume(-1, 0);
            AudioState.SavedMusicVolume = SdlMixerNative.Mix_VolumeMusic(0);
        }
    }

    /// <summary><c>Audio::Unmute</c> (audio.cpp:769-783).</summary>
    public static void Unmute()
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsMuted || !AudioState.IsInitialized)
            {
                return;
            }

            Debug.Assert(SdlMixerNative.Mix_AllocateChannels(-1) > 0 && AudioState.SavedMixerVolume >= 0 && AudioState.SavedMusicVolume >= 0);

            AudioState.IsMuted = false;

            SdlMixerNative.Mix_Volume(-1, AudioState.SavedMixerVolume);
            SdlMixerNative.Mix_VolumeMusic(AudioState.SavedMusicVolume);
        }
    }

    /// <summary><c>Audio::isValid</c> (audio.cpp:785-788).</summary>
    public static bool IsValid() => AudioState.IsInitialized;

    /// <summary>
    /// <c>System::isComponentInitialized( System::SystemInitializationComponent::Audio )</c>
    /// (system.cpp / core.cpp:111-119).
    /// </summary>
    private static bool IsAudioComponentInitialized()
    {
        try
        {
            return (SdlMixerNative.SDL_WasInit(SdlMixerNative.SDL_INIT_AUDIO) & SdlMixerNative.SDL_INIT_AUDIO) != 0;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }
}

/// <summary>
/// The sound effects mixer (<c>namespace Mixer</c>, audio.h:47-67, audio.cpp:790-947).
/// </summary>
public static class Mixer
{
    /// <summary><c>Mixer::SetChannels</c> (audio.cpp:790-822).</summary>
    public static void SetChannels(int num)
    {
        if (num <= 0)
        {
            // When trying to allocate zero channels, an attempt to call Mix_Volume( -1, X ) results
            // in division by zero when calculating the average volume.
            Debug.Assert(false);
            return;
        }

        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            Debug.Assert(AudioState.CheckChannelsVolumeSync());

            AudioState.MixerChannelCount = SdlMixerNative.Mix_AllocateChannels(num);
            if (num != AudioState.MixerChannelCount)
            {
                GameLog.Error($"Failed to allocate the requested number of audio channels. The requested number of channels is {num}, the actual allocated number is {AudioState.MixerChannelCount}");
            }

            Debug.Assert(AudioState.MixerChannelCount > 0);

            if (AudioState.IsMuted)
            {
                // Make sure that all mixer channels (including the ones that have just been allocated) are muted.
                SdlMixerNative.Mix_Volume(-1, 0);
            }
            else
            {
                // Make sure that all mixer channels (including the ones that have just been allocated) have the same volume settings.
                AudioState.SyncChannelsVolume();
            }
        }
    }

    /// <summary><c>Mixer::getChannelCount</c> (audio.cpp:824-827).</summary>
    public static int GetChannelCount() => AudioState.MixerChannelCount;

    /// <summary>
    /// <c>Mixer::Play</c> (audio.cpp:829-894): plays a WAV buffer, optionally looping and with an
    /// optional position relative to the listener (<paramref name="position"/> is
    /// <c>std::optional&lt;std::pair&lt;int16_t, uint8_t&gt;&gt;</c>: angle and distance).
    /// </summary>
    public static int Play(byte[] data, int size, bool loop, (short Angle, byte Distance)? position = null)
    {
        if (data is null || size <= 0)
        {
            // You are trying to play an empty sound. Check your logic!
            Debug.Assert(false);
            return -1;
        }

        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return -1;
            }

            AudioState.Samples.ClearFinishedSamples();

            IntPtr sample;
            unsafe
            {
                fixed (byte* ptr = data)
                {
                    IntPtr rwops = SdlMixerNative.SDL_RWFromConstMem((IntPtr)ptr, size);
                    if (rwops == IntPtr.Zero)
                    {
                        GameLog.Error($"Failed to create an audio chunk from memory. The error: {SdlMixerNative.GetSdlError()}");
                        return -1;
                    }

                    // See MusicInfo::CreateMusic: freesrc = 1 closes the RWops after the synchronous load.
                    sample = SdlMixerNative.Mix_LoadWAV_RW(rwops, 1);
                }
            }

            if (sample == IntPtr.Zero)
            {
                GameLog.Error($"Failed to create an audio chunk from memory. The error: {SdlMixerNative.GetMixError()}");
                return -1;
            }

            // SDL itself maintains all internal channel bookkeeping, so when using the "first free
            // channel" for playback, it is not known in advance which channel will be used. If
            // additional channel setup is needed, then, to avoid arbitrary volume fluctuations, we
            // will temporarily mute the audio chunk itself until we can properly adjust the channel
            // parameters.
            int chunkVolume = position.HasValue ? SdlMixerNative.Mix_VolumeChunk(sample, 0) : 0;
            if (chunkVolume < 0)
            {
                GameLog.Error($"Failed to mute the audio chunk. The error: {SdlMixerNative.GetMixError()}");
                SdlMixerNative.Mix_FreeChunk(sample);
                return -1;
            }

            int channel = SdlMixerNative.Mix_PlayChannel(-1, sample, loop ? -1 : 0);
            if (channel < 0)
            {
                GameLog.Error($"Failed to play the audio chunk. The error: {SdlMixerNative.GetMixError()}");
                SdlMixerNative.Mix_FreeChunk(sample);
                return channel;
            }

            if (position.HasValue)
            {
                // Immediately pause the channel so as not to continue playing while it is being set up.
                SdlMixerNative.Mix_Pause(channel);

                SetPosition(channel, position.Value.Angle, position.Value.Distance);

                // When restoring the volume of an audio chunk, the only correct result of the call
                // is zero, because this is exactly what the volume of the muted chunk should be.
                if (SdlMixerNative.Mix_VolumeChunk(sample, chunkVolume) != 0)
                {
                    GameLog.Error($"Failed to restore the volume of the audio chunk for channel {channel}. The error: {SdlMixerNative.GetMixError()}");
                }

                // Resume the channel as soon as all its parameters are settled.
                SdlMixerNative.Mix_Resume(channel);
            }

            // There can be a maximum of two items in the sample queue for a channel: the previous
            // sample (if it hasn't been freed yet) and the current one.
            AudioState.Samples.ChannelStarted(channel, sample);

            return channel;
        }
    }

    /// <summary><c>Mixer::setPosition</c> (audio.cpp:896-907).</summary>
    public static void SetPosition(int channelId, short angle, byte distance)
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            if (SdlMixerNative.Mix_SetPosition(channelId, angle, distance) == 0)
            {
                GameLog.Error($"Failed to set the position of channel {channelId}. The error: {SdlMixerNative.GetMixError()}");
            }
        }
    }

    /// <summary><c>Mixer::setVolume</c> (audio.cpp:909-927).</summary>
    public static void SetVolume(int volumePercentage)
    {
        int volume = AudioState.NormalizeToSdlVolume(volumePercentage);

        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            Debug.Assert(SdlMixerNative.Mix_AllocateChannels(-1) > 0 && AudioState.CheckChannelsVolumeSync());

            if (AudioState.IsMuted)
            {
                AudioState.SavedMixerVolume = volume;
                return;
            }

            SdlMixerNative.Mix_Volume(-1, volume);
        }
    }

    /// <summary><c>Mixer::Stop</c> (audio.cpp:929-940).</summary>
    public static void Stop(int channelId = -1)
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            if (SdlMixerNative.Mix_HaltChannel(channelId) != 0)
            {
                GameLog.Error($"Failed to halt channel {channelId}. The error: {SdlMixerNative.GetMixError()}");
            }
        }
    }

    /// <summary><c>Mixer::isPlaying</c> (audio.cpp:942-947).</summary>
    public static bool IsPlaying(int channelId)
    {
        lock (AudioState.AudioMutex)
        {
            return AudioState.IsInitialized && SdlMixerNative.Mix_Playing(channelId) > 0;
        }
    }
}

/// <summary>
/// Music playback (<c>namespace Music</c>, audio.h:69-112, audio.cpp:949-1126), including the
/// <c>Music::Xmi2Mid</c> entry point of audio_xmi2mid.cpp:672-692.
/// </summary>
public static class Music
{
    /// <summary><c>Music::PlaybackMode</c> (audio.h:71-84).</summary>
    public enum PlaybackMode : byte
    {
        /// <summary>Play a music track once from the beginning and do not remember its position.</summary>
        PlayOnce = 0,

        /// <summary>Play in an endless loop from the remembered position (or the beginning).</summary>
        ResumeAndPlayInfinite = 1,

        /// <summary>Play in an endless loop from the beginning and do not remember the position.</summary>
        RewindAndPlayInfinite = 2,
    }

    /// <summary><c>Music::Play( musicUID, playbackMode )</c> (audio.cpp:949-966).</summary>
    public static bool Play(ulong musicUID, PlaybackMode playbackMode)
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return false;
            }

            if (AudioState.Tracks.IsTrackInMusicDB(musicUID))
            {
                Stop();

                PlayMusicInternal(musicUID, playbackMode);

                return true;
            }

            return false;
        }
    }

    /// <summary><c>Music::Play( musicUID, const std::vector&lt;uint8_t&gt; &amp; v, playbackMode )</c> (audio.cpp:968-985).</summary>
    public static void Play(ulong musicUID, byte[] data, PlaybackMode playbackMode)
    {
        if (data is null || data.Length == 0)
        {
            return;
        }

        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            AudioState.Tracks.AddTrackToMusicDB(musicUID, new MusicInfo(data));

            Stop();

            PlayMusicInternal(musicUID, playbackMode);
        }
    }

    /// <summary><c>Music::Play( musicUID, const std::string &amp; file, playbackMode )</c> (audio.cpp:987-1005).</summary>
    public static void Play(ulong musicUID, string file, PlaybackMode playbackMode)
    {
        if (string.IsNullOrEmpty(file))
        {
            // Nothing to play, the file name is empty.
            return;
        }

        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            AudioState.Tracks.AddTrackToMusicDB(musicUID, new MusicInfo(file));

            Stop();

            PlayMusicInternal(musicUID, playbackMode);
        }
    }

    /// <summary>audio.cpp:502-562 <c>playMusic</c> (called with the audio mutex held).</summary>
    internal static void PlayMusicInternal(ulong musicUID, PlaybackMode playbackMode)
    {
        // This function should never be called if a music track is currently playing. Thus we
        // have a guarantee that the Mix_HookMusicFinished()'s callback will not be called while
        // we are modifying the current track information.
        Debug.Assert(!IsPlaying());

        AudioState.Tracks.ClearFinishedMusic();

        MusicInfo? track = AudioState.Tracks.GetTrackFromMusicDB(musicUID);
        Debug.Assert(track is not null);
        if (track is null)
        {
            AudioState.Tracks.ResetCurrentTrack();
            return;
        }

        IntPtr mus = track.CreateMusic();
        if (mus == IntPtr.Zero)
        {
            AudioState.Tracks.ResetCurrentTrack();
            return;
        }

        // Update the current track information while the music playback is not yet started, so
        // the Mix_HookMusicFinished()'s callback cannot be called.
        AudioState.Tracks.UpdateCurrentTrack(musicUID, playbackMode);

        int returnCode = -1;

        // Resume the music only if at least 1 second of the track has been played.
        if (playbackMode == PlaybackMode.ResumeAndPlayInfinite && track.GetPosition() > 1)
        {
            returnCode = SdlMixerNative.Mix_FadeInMusicPos(mus, 0, AudioState.MusicFadeInMs, track.GetPosition());

            if (returnCode != 0)
            {
                GameLog.Error($"Failed to resume the music track. The error: {SdlMixerNative.GetMixError()}");
            }
        }

        // Either there is no need to resume music playback, or the resumption failed. Let's try to
        // start the playback from the beginning.
        if (returnCode != 0)
        {
            track.SetPosition(0);

            returnCode = SdlMixerNative.Mix_FadeInMusic(mus, 0, AudioState.MusicFadeInMs);

            if (returnCode != 0)
            {
                GameLog.Error($"Failed to play the music track. The error: {SdlMixerNative.GetMixError()}");
            }
        }

        if (returnCode != 0)
        {
            // Since the music playback failed, the Mix_HookMusicFinished()'s callback cannot be
            // called here, so we can safely reset the current track information.
            SdlMixerNative.Mix_FreeMusic(mus);
            AudioState.Tracks.ResetCurrentTrack();

            return;
        }

        // For better accuracy reset the timer right after the actual playback starts.
        AudioState.Tracks.ResetTimer();

        // There can be no more than one element in the music queue - the current track, the
        // previous one should already be freed.
        AudioState.Tracks.MusicStarted(mus);
    }

    /// <summary><c>Music::SetFadeInMs</c> (audio.cpp:1007-1018).</summary>
    public static void SetFadeInMs(int timeMs)
    {
        if (timeMs < 0)
        {
            // Why are you even setting a negative value?
            Debug.Assert(false);
            return;
        }

        lock (AudioState.AudioMutex)
        {
            AudioState.MusicFadeInMs = timeMs;
        }
    }

    /// <summary><c>Music::setVolume</c> (audio.cpp:1020-1036).</summary>
    public static void SetVolume(int volumePercentage)
    {
        int volume = AudioState.NormalizeToSdlVolume(volumePercentage);

        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            if (AudioState.IsMuted)
            {
                AudioState.SavedMusicVolume = volume;
                return;
            }

            SdlMixerNative.Mix_VolumeMusic(volume);
        }
    }

    /// <summary><c>Music::Stop</c> (audio.cpp:1038-1075).</summary>
    public static void Stop()
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            MusicInfo? currentTrack = AudioState.Tracks.GetCurrentTrack();
            if (currentTrack is null)
            {
                // Nothing to do.
                return;
            }

            // The current track has been intentionally halted and should not be restarted.
            AudioState.Tracks.PrepareToHaltCurrentTrack();

            // Always returns 0. After this call we have a guarantee that the
            // Mix_HookMusicFinished()'s callback will not be called while we are modifying the
            // current track information.
            SdlMixerNative.Mix_HaltMusic();

            // We can and should reliably calculate the current playback position, let's remember it.
            if (AudioState.Tracks.GetCurrentTrackPlaybackMode() == PlaybackMode.ResumeAndPlayInfinite)
            {
                currentTrack.SetPosition(currentTrack.GetPosition() + AudioState.Tracks.GetCurrentTrackPosition());
            }

            // We either shouldn't (PLAY_ONCE) or can't (REWIND_AND_PLAY_INFINITE) reliably
            // calculate the current playback position, let's reset it to zero.
            else
            {
                currentTrack.SetPosition(0);
            }

            AudioState.Tracks.ResetCurrentTrack();
        }
    }

    /// <summary><c>Music::isPlaying</c> (audio.cpp:1077-1082).</summary>
    public static bool IsPlaying()
    {
        lock (AudioState.AudioMutex)
        {
            return AudioState.IsInitialized && SdlMixerNative.Mix_PlayingMusic() != 0;
        }
    }

    /// <summary><c>Music::setMidiSoundFonts</c> (audio.cpp:1084-1109).</summary>
    public static void SetMidiSoundFonts(IReadOnlyList<string> files)
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            string filePaths = files.Count == 0 ? string.Empty : string.Join(';', files);

            if (SdlMixerNative.Mix_SetSoundFonts(filePaths) == 0)
            {
                GameLog.Error($"Failed to set MIDI SoundFonts using paths {filePaths}. The error: {SdlMixerNative.GetMixError()}");
            }
        }
    }

    /// <summary><c>Music::setMidiTimidityCfg</c> (audio.cpp:1111-1126).</summary>
    public static void SetMidiTimidityCfg(string path)
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            try
            {
                if (SdlMixerNative.Mix_SetTimidityCfg(path) == 0)
                {
                    GameLog.Error($"Failed to set the path to the timidity.cfg file to {path}. The error: {SdlMixerNative.GetMixError()}");
                }
            }
            catch (EntryPointNotFoundException)
            {
                GameLog.Error($"Failed to set the path to the timidity.cfg file to {path}. The error: operation not supported");
            }
        }
    }

    /// <summary><c>Music::Xmi2Mid</c> (audio_xmi2mid.cpp:672-692).</summary>
    public static byte[] Xmi2Mid(byte[] buf) => Xmi2MidConverter.Convert(buf);
}
