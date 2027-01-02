using System.Diagnostics;

namespace FHeroes2.Core.Audio;

/// <summary>
/// Restarts the looping music track from the <c>Mix_HookMusicFinished</c> callback
/// (<c>MusicRestartManager</c>, audio.cpp:430-488). The callback only runs on the SDL_mixer
/// thread, so the actual <c>playMusic</c> call is performed by a dedicated worker thread.
/// </summary>
internal sealed class MusicRestartManager
{
    private readonly object _mutex = new();
    private readonly AutoResetEvent _signal = new(false);
    private Thread? _thread;
    private bool _stopRequested;

    // Can be accessed by multiple threads and is protected by _mutex.
    private ulong _trackChangeCounter;

    // Can be accessed only by the worker thread.
    private ulong _taskTrackChangeCounter;

    /// <summary>audio.cpp:433-440 <c>restartCurrentMusicTrack</c>.</summary>
    public void RestartCurrentMusicTrack()
    {
        lock (_mutex)
        {
            _trackChangeCounter = AudioState.Tracks.GetCurrentTrackChangeCounter();
        }

        _signal.Set();
    }

    /// <summary>MultiThreading::AsyncManager::createWorker (thread.h).</summary>
    public void CreateWorker()
    {
        if (_thread is not null)
        {
            return;
        }

        lock (_mutex)
        {
            _stopRequested = false;
        }

        _thread = new Thread(WorkerLoop)
        {
            IsBackground = true,
            Name = "MusicRestartManager",
        };
        _thread.Start();
    }

    /// <summary>MultiThreading::AsyncManager::stopWorker (thread.h).</summary>
    public void StopWorker()
    {
        Thread? thread = _thread;
        if (thread is null)
        {
            return;
        }

        lock (_mutex)
        {
            _stopRequested = true;
            _signal.Set();
        }

        thread.Join();
        _thread = null;
        _signal.Reset();
    }

    private void WorkerLoop()
    {
        while (true)
        {
            _signal.WaitOne();

            lock (_mutex)
            {
                if (_stopRequested)
                {
                    return;
                }

                // prepareTask (audio.cpp:444-451).
                _taskTrackChangeCounter = _trackChangeCounter;
            }

            ExecuteTask();
        }
    }

    /// <summary>audio.cpp:454-482 <c>executeTask</c>.</summary>
    private void ExecuteTask()
    {
        lock (AudioState.AudioMutex)
        {
            if (!AudioState.IsInitialized)
            {
                return;
            }

            // The current track managed to change during the start of this task.
            if (_taskTrackChangeCounter != AudioState.Tracks.GetCurrentTrackChangeCounter())
            {
                return;
            }

            // The current track has been intentionally halted and should not be restarted.
            if (AudioState.Tracks.IsCurrentTrackBeingHalted())
            {
                return;
            }

            if (AudioState.Tracks.GetCurrentTrackPlaybackMode() == Music.PlaybackMode.PlayOnce)
            {
                return;
            }

            MusicInfo? currentTrack = AudioState.Tracks.GetCurrentTrack();
            Debug.Assert(currentTrack is not null);
            if (currentTrack is null)
            {
                return;
            }

            currentTrack.SetPosition(0);

            Music.PlayMusicInternal(AudioState.Tracks.GetCurrentTrackUID(), AudioState.Tracks.GetCurrentTrackPlaybackMode());
        }
    }
}
