using System.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// The music database and the state of the current track
/// (<c>MusicTrackManager</c>, audio.cpp:285-424).
/// </summary>
internal sealed class MusicTrackManager
{
    private readonly Dictionary<ulong, MusicInfo> _musicDB = [];
    private WeakReference<MusicInfo>? _currentTrack;

    private ulong _currentTrackUID;
    private Music.PlaybackMode _currentTrackPlaybackMode = Music.PlaybackMode.PlayOnce;
    private bool _isCurrentTrackBeingHalted;

    // This counter is incremented every time the current track or its playback mode changes.
    private long _currentTrackChangeCounter;

    private readonly System.Diagnostics.Stopwatch _currentTrackTimer = new();
    private IntPtr _musicQueue;

    /// <summary>audio.cpp:299-302 <c>isTrackInMusicDB</c>.</summary>
    public bool IsTrackInMusicDB(ulong musicUID) => _musicDB.ContainsKey(musicUID);

    /// <summary>audio.cpp:304-310 <c>getTrackFromMusicDB</c>.</summary>
    public MusicInfo? GetTrackFromMusicDB(ulong musicUID)
    {
        if (_musicDB.TryGetValue(musicUID, out MusicInfo? track))
        {
            return track;
        }

        Debug.Assert(false);
        return null;
    }

    /// <summary>audio.cpp:312-318 <c>addTrackToMusicDB</c>.</summary>
    public void AddTrackToMusicDB(ulong musicUID, MusicInfo track)
    {
        if (!_musicDB.TryAdd(musicUID, track))
        {
            Debug.Assert(false);
        }
    }

    /// <summary>audio.cpp:320-323 <c>clearMusicDB</c>.</summary>
    public void ClearMusicDB()
    {
        _musicDB.Clear();
        _currentTrack = null;
    }

    /// <summary>audio.cpp:325-328 <c>getCurrentTrack</c> (the <c>weak_ptr::lock()</c> consumers use).</summary>
    public MusicInfo? GetCurrentTrack()
    {
        if (_currentTrack is null)
        {
            return null;
        }

        return _currentTrack.TryGetTarget(out MusicInfo? target) ? target : null;
    }

    /// <summary>audio.cpp:330-333 <c>getCurrentTrackUID</c>.</summary>
    public ulong GetCurrentTrackUID() => _currentTrackUID;

    /// <summary>audio.cpp:335-338 <c>getCurrentTrackPlaybackMode</c>.</summary>
    public Music.PlaybackMode GetCurrentTrackPlaybackMode() => _currentTrackPlaybackMode;

    /// <summary>audio.cpp:340-343 <c>isCurrentTrackBeingHalted</c>.</summary>
    public bool IsCurrentTrackBeingHalted() => _isCurrentTrackBeingHalted;

    /// <summary>audio.cpp:345-349 <c>getCurrentTrackChangeCounter</c>.</summary>
    public ulong GetCurrentTrackChangeCounter() => (ulong)Interlocked.Read(ref _currentTrackChangeCounter);

    /// <summary>audio.cpp:351-354 <c>getCurrentTrackPosition</c>: seconds elapsed since <see cref="ResetTimer"/>.</summary>
    public double GetCurrentTrackPosition() => _currentTrackTimer.Elapsed.TotalSeconds;

    /// <summary>audio.cpp:356-365 <c>updateCurrentTrack</c>.</summary>
    public void UpdateCurrentTrack(ulong musicUID, Music.PlaybackMode trackPlaybackMode)
    {
        MusicInfo? track = GetTrackFromMusicDB(musicUID);
        _currentTrack = track is null ? null : new WeakReference<MusicInfo>(track);

        _currentTrackUID = musicUID;
        _currentTrackPlaybackMode = trackPlaybackMode;
        _isCurrentTrackBeingHalted = false;

        Interlocked.Increment(ref _currentTrackChangeCounter);
    }

    /// <summary>audio.cpp:367-376 <c>resetCurrentTrack</c>.</summary>
    public void ResetCurrentTrack()
    {
        _currentTrack = null;
        _currentTrackUID = 0;
        _currentTrackPlaybackMode = Music.PlaybackMode.PlayOnce;
        _isCurrentTrackBeingHalted = false;

        Interlocked.Increment(ref _currentTrackChangeCounter);
    }

    /// <summary>audio.cpp:378-381 <c>prepareToHaltCurrentTrack</c>.</summary>
    public void PrepareToHaltCurrentTrack() => _isCurrentTrackBeingHalted = true;

    /// <summary>audio.cpp:383-386 <c>resetTimer</c>.</summary>
    public void ResetTimer() => _currentTrackTimer.Restart();

    /// <summary>audio.cpp:388-395 <c>musicStarted</c>.</summary>
    public void MusicStarted(IntPtr mus)
    {
        Debug.Assert(_musicQueue == IntPtr.Zero);
        _musicQueue = mus;
    }

    /// <summary>audio.cpp:397-407 <c>clearFinishedMusic</c>.</summary>
    public void ClearFinishedMusic()
    {
        // This queue consists of only one music track.
        if (_musicQueue == IntPtr.Zero)
        {
            return;
        }

        SdlMixerNative.Mix_FreeMusic(_musicQueue);
        _musicQueue = IntPtr.Zero;
    }
}
