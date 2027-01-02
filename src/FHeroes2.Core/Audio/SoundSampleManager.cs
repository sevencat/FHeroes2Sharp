using System.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// Tracks the <c>Mix_Chunk</c> objects of each mixer channel so a finished sample is freed only
/// after playback stops (<c>SoundSampleManager</c>, audio.cpp:109-197).
/// </summary>
internal sealed class SoundSampleManager
{
    private sealed class SampleSlot
    {
        public IntPtr First;
        public IntPtr Second;
    }

    private readonly Dictionary<int, SampleSlot> _channelSamples = [];
    private readonly List<int> _channelsToCleanup = [];
    private readonly object _channelsToCleanupMutex = new();

    /// <summary>audio.cpp:127-154 <c>channelStarted</c>.</summary>
    public void ChannelStarted(int channelId, IntPtr sample)
    {
        Debug.Assert(channelId >= 0 && sample != IntPtr.Zero);

        if (_channelSamples.TryGetValue(channelId, out SampleSlot? slot))
        {
            if (slot.First == IntPtr.Zero)
            {
                slot.First = sample;
            }
            else if (slot.Second == IntPtr.Zero)
            {
                slot.Second = sample;
            }
            else
            {
                // The sample queue is already full, this shouldn't happen.
                Debug.Assert(false);
            }

            return;
        }

        _channelSamples[channelId] = new SampleSlot { First = sample, Second = IntPtr.Zero };
    }

    /// <summary>
    /// audio.cpp:156-164 <c>channelFinished</c>: called from the SDL_Mixer callback (without
    /// acquiring the audio mutex), so it only queues the channel id.
    /// </summary>
    public void ChannelFinished(int channelId)
    {
        Debug.Assert(channelId >= 0);

        lock (_channelsToCleanupMutex)
        {
            _channelsToCleanup.Add(channelId);
        }
    }

    /// <summary>audio.cpp:166-189 <c>clearFinishedSamples</c>.</summary>
    public void ClearFinishedSamples()
    {
        List<int> channelsToCleanup;
        lock (_channelsToCleanupMutex)
        {
            channelsToCleanup = [.. _channelsToCleanup];
            _channelsToCleanup.Clear();
        }

        foreach (int channel in channelsToCleanup)
        {
            if (!_channelSamples.TryGetValue(channel, out SampleSlot? slot))
            {
                Debug.Assert(false);
                continue;
            }

            Debug.Assert(slot.First != IntPtr.Zero);
            if (slot.First != IntPtr.Zero)
            {
                SdlMixerNative.Mix_FreeChunk(slot.First);
            }

            // Shift the sample queue.
            slot.First = slot.Second;
            slot.Second = IntPtr.Zero;
        }
    }
}
