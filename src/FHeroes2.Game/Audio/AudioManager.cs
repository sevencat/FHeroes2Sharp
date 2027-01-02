using System.Buffers.Binary;
using FHeroes2.Assets;
using FHeroes2.Assets.Agg;
using FHeroes2.Core.Audio;
using FHeroes2.Core.Diagnostics;
using CoreAudio = FHeroes2.Core.Audio.Audio;

namespace FHeroes2.Game.Audio;

/// <summary>
/// The game audio manager (<c>namespace AudioManager</c>, fheroes2
/// <c>src/fheroes2/audio/audio_manager.h:42-119</c>, <c>audio_manager.cpp:1-962</c>): loads the
/// 82M sound effects and XMI music tracks from the AGG archives, caches the converted WAV / MIDI
/// buffers and forwards playback to <see cref="Mixer"/> / <see cref="Music"/>.
/// </summary>
public static class AudioManager
{
    /// <summary>audio_manager.cpp:52-63 <c>MusicFileType</c>.</summary>
    private sealed class MusicFileType
    {
        public readonly Mus.ExternalMusicNamingScheme NamingScheme;
        public readonly string[] Extension = [".ogg", ".mp3", ".flac"];

        public MusicFileType(Mus.ExternalMusicNamingScheme scheme)
        {
            NamingScheme = scheme;
        }
    }

    /// <summary>audio_manager.cpp:65-90 <c>findMusicFile</c>.</summary>
    private static bool FindMusicFile(List<string> directories, string fileName, out string fullPath)
    {
        foreach (string dir in directories)
        {
            List<string> musicFilePaths = AssetLocator.ReadDir(dir, fileName);
            if (musicFilePaths.Count == 0)
            {
                continue;
            }

            string correctFilePath = StringLower(AssetLocator.ConcatPath(dir, fileName));

            foreach (string path in musicFilePaths)
            {
                if (StringLower(path) != correctFilePath)
                {
                    continue;
                }

                fullPath = path;
                return true;
            }
        }

        fullPath = string.Empty;
        return false;
    }

    /// <summary>tools.cpp:70-74 <c>StringLower</c>: lower-case ASCII characters.</summary>
    private static string StringLower(string value)
    {
        char[] chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; ++i)
        {
            char c = chars[i];
            if (c >= 'A' && c <= 'Z')
            {
                chars[i] = (char)(c + ('a' - 'A'));
            }
        }

        return new string(chars);
    }

    /// <summary>tools.cpp:136-153 <c>fheroes2::replaceStringEnding</c>.</summary>
    private static string ReplaceStringEnding(string output, string originalEnding, string correctedEnding)
    {
        if (output.Length < originalEnding.Length)
        {
            return output;
        }

        if (!output.EndsWith(originalEnding, StringComparison.Ordinal))
        {
            return output;
        }

        return output[..^originalEnding.Length] + correctedEnding;
    }

    private static readonly Lazy<List<string>> MusicDirectories = new(() =>
    {
        // audio_manager.cpp:94-106: the "music" directory below every root directory.
        List<string> result = [];
        foreach (string dir in AssetLocator.GetRootDirectories())
        {
            string fullDirectoryPath = AssetLocator.ConcatPath(dir, "music");
            if (Directory.Exists(fullDirectoryPath))
            {
                result.Add(fullDirectoryPath);
            }
        }

        return result;
    });

    private static readonly object ExternalMusicCacheMutex = new();
    private static readonly Dictionary<int, string> MusicTrackIdToFilePath = [];
    private static readonly MusicFileType[] MusicFileTypes =
    [
        // audio_manager.cpp:147-149.
        new MusicFileType(Mus.ExternalMusicNamingScheme.DOS_VERSION),
        new MusicFileType(Mus.ExternalMusicNamingScheme.WIN_VERSION),
        new MusicFileType(Mus.ExternalMusicNamingScheme.MAPPED),
    ];

    /// <summary>audio_manager.cpp:92-173 <c>getExternalMusicFile</c>.</summary>
    private static string GetExternalMusicFile(int musicTrackId)
    {
        List<string> musicDirectories = MusicDirectories.Value;
        if (musicDirectories.Count == 0)
        {
            // Nothing to search.
            return string.Empty;
        }

        lock (ExternalMusicCacheMutex)
        {
            if (MusicTrackIdToFilePath.TryGetValue(musicTrackId, out string? cached))
            {
                return cached;
            }

            string TryMusicFileType(MusicFileType musicFileType)
            {
                string fullPath;

                string fileName = Mus.GetFileName(musicTrackId, musicFileType.NamingScheme, musicFileType.Extension[0]);
                if (FindMusicFile(musicDirectories, fileName, out fullPath))
                {
                    return fullPath;
                }

                fileName = ReplaceStringEnding(fileName, musicFileType.Extension[0], musicFileType.Extension[1]);
                if (FindMusicFile(musicDirectories, fileName, out fullPath))
                {
                    (musicFileType.Extension[0], musicFileType.Extension[1]) = (musicFileType.Extension[1], musicFileType.Extension[0]);
                    return fullPath;
                }

                fileName = ReplaceStringEnding(fileName, musicFileType.Extension[1], musicFileType.Extension[2]);
                if (FindMusicFile(musicDirectories, fileName, out fullPath))
                {
                    (musicFileType.Extension[0], musicFileType.Extension[2]) = (musicFileType.Extension[2], musicFileType.Extension[0]);
                    return fullPath;
                }

                // Looks like music file does not exist.
                return string.Empty;
            }

            for (int i = 0; i < MusicFileTypes.Length; ++i)
            {
                string filePath = TryMusicFileType(MusicFileTypes[i]);

                if (string.IsNullOrEmpty(filePath))
                {
                    continue;
                }

                if (i > 0)
                {
                    // Swap music types to improve cache hit.
                    (MusicFileTypes[0], MusicFileTypes[i]) = (MusicFileTypes[i], MusicFileTypes[0]);
                }

                // Place the path to the cache.
                MusicTrackIdToFilePath.TryAdd(musicTrackId, filePath);
                return filePath;
            }

            // Place the negative result to the cache.
            MusicTrackIdToFilePath.TryAdd(musicTrackId, string.Empty);
            return string.Empty;
        }
    }

    /// <summary>audio_manager.cpp:175-190 <c>ChannelAudioLoopEffectInfo</c>.</summary>
    private sealed class ChannelAudioLoopEffectInfo
    {
        public readonly short Angle;
        public readonly byte Distance;
        public readonly int ChannelId;

        public ChannelAudioLoopEffectInfo(AudioLoopEffectInfo info, int channelId)
        {
            Angle = info.Angle;
            Distance = info.Distance;
            ChannelId = channelId;
        }

        public bool Matches(AudioLoopEffectInfo other) => Angle == other.Angle && Distance == other.Distance;
    }

    private static AssetArchive? _midiHeroes2Agg;
    private static AssetArchive? _midiHeroes2xAgg;

    /// <summary>audio_manager.cpp:495-506 <c>getDataFromAggFile</c>.</summary>
    private static byte[] GetDataFromAggFile(string key, bool ignoreExpansion)
    {
        if (!ignoreExpansion && _midiHeroes2xAgg is not null)
        {
            byte[] buf = _midiHeroes2xAgg.Read(key);
            if (buf.Length != 0)
            {
                return buf;
            }
        }

        return _midiHeroes2Agg?.Read(key) ?? [];
    }

    /// <summary>audio_manager.cpp:194-219 <c>LoadWAV</c>: wraps the raw 82M 8-bit mono PCM body in a WAV header.</summary>
    private static byte[] LoadWAV(int m82)
    {
        GameLog.Debug(M82.GetString(m82));
        byte[] body = GetDataFromAggFile(M82.GetString(m82), false);

        if (body.Length == 0)
        {
            return [];
        }

        byte[] wav = new byte[44 + body.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(0), 0x46464952u); // RIFF marker ("RIFF")
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(4), (uint)body.Length + 0x24u); // Total size minus the size of this and previous fields
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(8), 0x45564157u); // File type header ("WAVE")
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(12), 0x20746D66u); // Format sub-chunk marker ("fmt ")
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(16), 0x10u); // Size of the format sub-chunk
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(20), 0x01); // Audio format (1 for PCM)
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(22), 0x01); // Number of channels
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(24), 22050u); // Sample rate
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(28), 22050u); // Byte rate (SampleRate * BitsPerSample * NumberOfChannels) / 8
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(32), 0x01); // Block align (BitsPerSample * NumberOfChannels) / 8
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(34), 0x08); // Bits per sample
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(36), 0x61746164u); // Data sub-chunk marker ("data")
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(40), (uint)body.Length); // Size of the data sub-chunk
        body.CopyTo(wav, 44);
        return wav;
    }

    /// <summary>audio_manager.cpp:221-229 <c>LoadMID</c>: reads the XMI entry and converts it to MIDI.</summary>
    private static byte[] LoadMID(int xmi)
    {
        GameLog.Debug(Xmi.GetString(xmi));
        byte[] body = GetDataFromAggFile(Xmi.GetString(xmi), xmi >= Xmi.MIDI_ORIGINAL_KNIGHT);

        return body.Length != 0 ? Music.Xmi2Mid(body) : [];
    }

    private static readonly Dictionary<int, byte[]> WavDataCache = [];
    private static readonly Dictionary<int, byte[]> MidDataCache = [];

    /// <summary>audio_manager.cpp:234-242 <c>GetWAV</c>.</summary>
    internal static byte[] GetWAV(int m82)
    {
        if (!WavDataCache.TryGetValue(m82, out byte[]? v))
        {
            v = [];
            WavDataCache[m82] = v;
        }

        if (v.Length == 0)
        {
            v = LoadWAV(m82);
            WavDataCache[m82] = v;
        }

        return v;
    }

    /// <summary>audio_manager.cpp:244-252 <c>GetMID</c>.</summary>
    internal static byte[] GetMID(int xmi)
    {
        if (!MidDataCache.TryGetValue(xmi, out byte[]? v))
        {
            v = [];
            MidDataCache[xmi] = v;
        }

        if (v.Length == 0)
        {
            v = LoadMID(xmi);
            MidDataCache[xmi] = v;
        }

        return v;
    }

    /// <summary>audio_manager.cpp:262-482 <c>AsyncSoundManager</c>.</summary>
    private sealed class AsyncSoundManager
    {
        private enum TaskType
        {
            None,
            PlayMusic,
            PlaySound,
            PlayLoopSound,
        }

        private sealed class MusicTask
        {
            public int MusicId;
            public MusicSource MusicType = MusicSource.MidiOriginal;
            public Music.PlaybackMode PlaybackMode = Music.PlaybackMode.PlayOnce;

            public MusicTask()
            {
            }

            public MusicTask(int id, MusicSource type, Music.PlaybackMode mode)
            {
                MusicId = id;
                MusicType = type;
                PlaybackMode = mode;
            }
        }

        private sealed class SoundTask
        {
            public int M82Sound;

            public SoundTask()
            {
            }

            public SoundTask(int m82)
            {
                M82Sound = m82;
            }
        }

        private sealed class LoopSoundTask
        {
            public SortedDictionary<int, List<AudioLoopEffectInfo>> SoundEffects = [];
            public bool Is3DAudioEnabled;

            public LoopSoundTask()
            {
            }

            public LoopSoundTask(SortedDictionary<int, List<AudioLoopEffectInfo>> effects, bool is3DAudioOn)
            {
                SoundEffects = effects;
                Is3DAudioEnabled = is3DAudioOn;
            }
        }

        private readonly object _mutex = new();
        private readonly object _resourceMutex = new();
        private readonly AutoResetEvent _signal = new(false);
        private Thread? _thread;
        private bool _stopRequested;

        private MusicTask? _musicTask;
        private readonly Queue<SoundTask> _soundTasks = [];
        private LoopSoundTask? _loopSoundTask;

        private MusicTask _currentMusicTask = new();
        private SoundTask _currentSoundTask = new();
        private LoopSoundTask _currentLoopSoundTask = new();

        private TaskType _taskToExecute = TaskType.None;

        public object ResourceMutex => _resourceMutex;

        private void EnsureWorker()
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
                Name = "AsyncSoundManager",
            };
            _thread.Start();
        }

        public void PushMusic(int musicId, MusicSource musicType, Music.PlaybackMode playbackMode)
        {
            EnsureWorker();

            lock (_mutex)
            {
                _musicTask = new MusicTask(musicId, musicType, playbackMode);
            }

            _signal.Set();
        }

        public void PushSound(int m82Sound)
        {
            EnsureWorker();

            lock (_mutex)
            {
                _soundTasks.Enqueue(new SoundTask(m82Sound));
            }

            _signal.Set();
        }

        public void PushLoopSound(SortedDictionary<int, List<AudioLoopEffectInfo>> effects, bool is3DAudioEnabled)
        {
            EnsureWorker();

            lock (_mutex)
            {
                _loopSoundTask = new LoopSoundTask(effects, is3DAudioEnabled);
            }

            _signal.Set();
        }

        public void RemoveMusicTask()
        {
            lock (_mutex)
            {
                _musicTask = null;

                if (_taskToExecute == TaskType.PlayMusic)
                {
                    _taskToExecute = TaskType.None;
                }
            }
        }

        public void RemoveSoundTasks()
        {
            lock (_mutex)
            {
                _soundTasks.Clear();

                if (_taskToExecute == TaskType.PlaySound)
                {
                    _taskToExecute = TaskType.None;
                }
            }
        }

        public void RemoveAllSoundTasks()
        {
            lock (_mutex)
            {
                _soundTasks.Clear();
                _loopSoundTask = null;

                switch (_taskToExecute)
                {
                    case TaskType.PlaySound:
                    case TaskType.PlayLoopSound:
                        _taskToExecute = TaskType.None;
                        break;
                    default:
                        break;
                }
            }
        }

        public void RemoveAllTasks()
        {
            lock (_mutex)
            {
                _musicTask = null;
                _soundTasks.Clear();
                _loopSoundTask = null;
                _taskToExecute = TaskType.None;
            }
        }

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

                bool hasTask;
                lock (_mutex)
                {
                    if (_stopRequested)
                    {
                        return;
                    }

                    hasTask = PrepareTask();
                }

                if (hasTask)
                {
                    try
                    {
                        ExecuteTask();
                    }
                    catch (Exception exception)
                    {
                        GameLog.Error("Audio task failed", exception);
                    }
                }
            }
        }

        /// <summary>audio_manager.cpp:421-453 <c>prepareTask</c>.</summary>
        private bool PrepareTask()
        {
            if (_musicTask is not null)
            {
                (_currentMusicTask, _musicTask) = (_musicTask, _currentMusicTask);
                _musicTask = null;
                _taskToExecute = TaskType.PlayMusic;
                return true;
            }

            if (_soundTasks.Count != 0)
            {
                SoundTask front = _soundTasks.Dequeue();
                (_currentSoundTask, front) = (front, _currentSoundTask);
                _taskToExecute = TaskType.PlaySound;
                return true;
            }

            if (_loopSoundTask is not null)
            {
                (_currentLoopSoundTask, _loopSoundTask) = (_loopSoundTask, _currentLoopSoundTask);
                _loopSoundTask = null;
                _taskToExecute = TaskType.PlayLoopSound;
                return true;
            }

            _taskToExecute = TaskType.None;
            return false;
        }

        /// <summary>audio_manager.cpp:456-481 <c>executeTask</c>.</summary>
        private void ExecuteTask()
        {
            // Do not allow the main thread to acquire this mutex in the interval between the
            // _taskToExecute was checked and the task was started executing. Release it only when
            // the task is fully completed.
            lock (_resourceMutex)
            {
                switch (_taskToExecute)
                {
                    case TaskType.None:
                        return;
                    case TaskType.PlayMusic:
                        PlayMusicImpl(_currentMusicTask.MusicId, _currentMusicTask.MusicType, _currentMusicTask.PlaybackMode);
                        return;
                    case TaskType.PlaySound:
                        PlaySoundImpl(_currentSoundTask.M82Sound);
                        return;
                    case TaskType.PlayLoopSound:
                        PlayLoopSoundsImpl(_currentLoopSoundTask.SoundEffects, _currentLoopSoundTask.Is3DAudioEnabled);
                        return;
                    default:
                        System.Diagnostics.Debug.Assert(false);
                        break;
                }
            }
        }
    }

    private static readonly SortedDictionary<int, List<ChannelAudioLoopEffectInfo>> CurrentAudioLoopEffects = [];
    private static bool _is3DAudioLoopEffectsEnabled;

    // The music track last requested to be played.
    private static int _lastRequestedMusicTrackId = Mus.UNKNOWN;

    // The music track that is currently being played.
    private static int _currentMusicTrackId = Mus.UNKNOWN;

    private static readonly AsyncSoundManager SoundManager = new();

    /// <summary>audio_manager.cpp:510-522 <c>PlaySoundImpl</c>.</summary>
    private static int PlaySoundImpl(int m82)
    {
        lock (SoundManager.ResourceMutex)
        {
            GameLog.Debug($"Try to play sound {M82.GetString(m82)}");

            byte[] v = GetWAV(m82);
            if (v.Length == 0)
            {
                return -1;
            }

            return Mixer.Play(v, v.Length, false);
        }
    }

    /// <summary>audio_manager.cpp:524-530 <c>getMusicUID</c>.</summary>
    private static ulong GetMusicUID(int trackId, MusicSource musicType)
    {
        System.Diagnostics.Debug.Assert(trackId != Mus.UNUSED && trackId != Mus.UNKNOWN);

        return ((ulong)musicType << 32) + (ulong)trackId;
    }

    /// <summary>audio_manager.cpp:532-592 <c>PlayMusicImpl</c>.</summary>
    private static void PlayMusicImpl(int trackId, MusicSource musicType, Music.PlaybackMode playbackMode)
    {
        // Make sure that the music track is valid.
        System.Diagnostics.Debug.Assert(trackId != Mus.UNUSED && trackId != Mus.UNKNOWN);

        ulong musicUID = GetMusicUID(trackId, musicType);

        lock (SoundManager.ResourceMutex)
        {
            if (_currentMusicTrackId == trackId && Music.IsPlaying())
            {
                return;
            }

            // Check if the music track is already available in the music database.
            if (Music.Play(musicUID, playbackMode))
            {
                GameLog.Debug($"Play music track {trackId}");
                _currentMusicTrackId = trackId;
                return;
            }

            if (musicType == MusicSource.External)
            {
                string filePath = GetExternalMusicFile(trackId);

                if (string.IsNullOrEmpty(filePath))
                {
                    GameLog.Warn($"Cannot find a file for {trackId} track.");
                }
                else
                {
                    Music.Play(musicUID, filePath, playbackMode);

                    _currentMusicTrackId = trackId;

                    GameLog.Debug($"Play music track {Mus.GetFileName(trackId, Mus.ExternalMusicNamingScheme.MAPPED, " ")}");
                    return;
                }
            }

            int xmi = Xmi.UNKNOWN;

            // Check if music needs to be pulled from HEROES2X.
            if (musicType == MusicSource.MidiExpansion)
            {
                xmi = Xmi.FromMus(trackId, _midiHeroes2xAgg is not null);
            }

            if (Xmi.UNKNOWN == xmi)
            {
                xmi = Xmi.FromMus(trackId, false);
            }

            if (Xmi.UNKNOWN != xmi)
            {
                byte[] v = GetMID(xmi);
                if (v.Length != 0)
                {
                    Music.Play(musicUID, v, playbackMode);

                    _currentMusicTrackId = trackId;
                }
            }

            GameLog.Debug($"Play MIDI music track {Xmi.GetString(xmi)}");
        }
    }

    /// <summary>audio_manager.cpp:594-629 <c>findPairOfClosestSoundEffects</c>.</summary>
    private static (int AddId, int ReplaceId) FindPairOfClosestSoundEffects(
        List<AudioLoopEffectInfo> effectsToAdd,
        List<ChannelAudioLoopEffectInfo> effectsToReplace)
    {
        System.Diagnostics.Debug.Assert(effectsToAdd.Count != 0 && effectsToReplace.Count != 0);

        (int AddId, int ReplaceId) result = (0, 0);

        int bestAngleDiff = int.MaxValue;
        int bestDistanceDiff = int.MaxValue;

        for (int effectToAddId = 0; effectToAddId < effectsToAdd.Count; ++effectToAddId)
        {
            AudioLoopEffectInfo effectToAdd = effectsToAdd[effectToAddId];

            for (int effectToReplaceId = 0; effectToReplaceId < effectsToReplace.Count; ++effectToReplaceId)
            {
                ChannelAudioLoopEffectInfo effectToReplace = effectsToReplace[effectToReplaceId];

                int angleDiff = Math.Abs(effectToAdd.Angle - effectToReplace.Angle);
                int distanceDiff = Math.Abs((int)effectToAdd.Distance - (int)effectToReplace.Distance);

                if (bestAngleDiff < angleDiff)
                {
                    continue;
                }

                if (bestAngleDiff == angleDiff && bestDistanceDiff < distanceDiff)
                {
                    continue;
                }

                bestAngleDiff = angleDiff;
                bestDistanceDiff = distanceDiff;

                result = (effectToAddId, effectToReplaceId);
            }
        }

        return result;
    }

    /// <summary>audio_manager.cpp:631-644 <c>clearAllAudioLoopEffects</c>.</summary>
    private static void ClearAllAudioLoopEffects()
    {
        foreach (KeyValuePair<int, List<ChannelAudioLoopEffectInfo>> audioEffectPair in CurrentAudioLoopEffects)
        {
            foreach (ChannelAudioLoopEffectInfo info in audioEffectPair.Value)
            {
                if (Mixer.IsPlaying(info.ChannelId))
                {
                    Mixer.Stop(info.ChannelId);
                }
            }
        }

        CurrentAudioLoopEffects.Clear();
    }

    private static List<ChannelAudioLoopEffectInfo> GetLoopEffectList(int soundType)
    {
        if (!CurrentAudioLoopEffects.TryGetValue(soundType, out List<ChannelAudioLoopEffectInfo>? list))
        {
            list = [];
            CurrentAudioLoopEffects[soundType] = list;
        }

        return list;
    }

    /// <summary>audio_manager.cpp:646-776 <c>playLoopSoundsImpl</c>.</summary>
    private static void PlayLoopSoundsImpl(SortedDictionary<int, List<AudioLoopEffectInfo>> soundEffects, bool is3DAudioEnabled)
    {
        lock (SoundManager.ResourceMutex)
        {
            if (_is3DAudioLoopEffectsEnabled != is3DAudioEnabled)
            {
                _is3DAudioLoopEffectsEnabled = is3DAudioEnabled;
                ClearAllAudioLoopEffects();
            }

            SortedDictionary<int, List<ChannelAudioLoopEffectInfo>> tempAudioLoopEffects = [];
            foreach (KeyValuePair<int, List<ChannelAudioLoopEffectInfo>> item in CurrentAudioLoopEffects)
            {
                tempAudioLoopEffects[item.Key] = item.Value;
            }

            CurrentAudioLoopEffects.Clear();

            // Remove all sounds which aren't currently played anymore. This may be the case if
            // the sound playback was forcibly stopped.
            foreach (int soundType in new List<int>(tempAudioLoopEffects.Keys))
            {
                List<ChannelAudioLoopEffectInfo> effects = tempAudioLoopEffects[soundType];
                effects.RemoveAll(effectInfo => !Mixer.IsPlaying(effectInfo.ChannelId));

                if (effects.Count == 0)
                {
                    tempAudioLoopEffects.Remove(soundType);
                }
            }

            // Try to reuse existing sounds.
            foreach (int soundType in new List<int>(soundEffects.Keys))
            {
                List<AudioLoopEffectInfo> effectsToAdd = soundEffects[soundType];
                System.Diagnostics.Debug.Assert(effectsToAdd.Count != 0);

                if (!tempAudioLoopEffects.TryGetValue(soundType, out List<ChannelAudioLoopEffectInfo>? effectsToReplace))
                {
                    // There is no such sound, nothing to reuse.
                    continue;
                }

                // Find existing sounds that have exactly the same distance and angle as the ones
                // that should be added, and reuse these sounds as is.
                for (int effectToAddIndex = 0; effectToAddIndex < effectsToAdd.Count;)
                {
                    int matchIndex = effectsToReplace.FindIndex(effect => effect.Matches(effectsToAdd[effectToAddIndex]));
                    if (matchIndex < 0)
                    {
                        ++effectToAddIndex;
                        continue;
                    }

                    GetLoopEffectList(soundType).Add(effectsToReplace[matchIndex]);

                    effectsToReplace.RemoveAt(matchIndex);
                    effectsToAdd.RemoveAt(effectToAddIndex);
                }

                // Find the existing sounds closest to those that should be added and reuse these
                // sounds by adjusting their positions.
                {
                    int effectsToReplaceCount = Math.Min(effectsToAdd.Count, effectsToReplace.Count);

                    while (effectsToReplaceCount > 0)
                    {
                        --effectsToReplaceCount;

                        (int effectToAddId, int effectToReplaceId) = FindPairOfClosestSoundEffects(effectsToAdd, effectsToReplace);
                        int channelId = effectsToReplace[effectToReplaceId].ChannelId;

                        ChannelAudioLoopEffectInfo reused = new(effectsToAdd[effectToAddId], channelId);
                        GetLoopEffectList(soundType).Add(reused);

                        effectsToReplace.RemoveAt(effectToReplaceId);
                        effectsToAdd.RemoveAt(effectToAddId);

                        System.Diagnostics.Debug.Assert(is3DAudioEnabled || reused.Angle == 0);

                        Mixer.SetPosition(reused.ChannelId, reused.Angle, reused.Distance);
                    }
                }

                if (effectsToReplace.Count == 0)
                {
                    tempAudioLoopEffects.Remove(soundType);
                }

                if (effectsToAdd.Count == 0)
                {
                    soundEffects.Remove(soundType);
                }
            }

            // Channels with sounds that could not be reused because such sounds are missing from
            // the list of added ones should be stopped.
            foreach (List<ChannelAudioLoopEffectInfo> effects in tempAudioLoopEffects.Values)
            {
                foreach (ChannelAudioLoopEffectInfo effectInfo in effects)
                {
                    Mixer.Stop(effectInfo.ChannelId);
                }
            }

            tempAudioLoopEffects.Clear();

            // Add new sound effects.
            foreach (KeyValuePair<int, List<AudioLoopEffectInfo>> item in soundEffects)
            {
                int soundType = item.Key;
                List<AudioLoopEffectInfo> effects = item.Value;
                System.Diagnostics.Debug.Assert(effects.Count != 0);

                foreach (AudioLoopEffectInfo effectInfo in effects)
                {
                    // This is a new sound effect. Register and play it.
                    byte[] audioData = GetWAV(soundType);
                    if (audioData.Length == 0)
                    {
                        // Looks like nothing to play. Ignore it.
                        continue;
                    }

                    System.Diagnostics.Debug.Assert(is3DAudioEnabled || effectInfo.Angle == 0);

                    int channelId = Mixer.Play(audioData, audioData.Length, true, (effectInfo.Angle, effectInfo.Distance));
                    if (channelId < 0)
                    {
                        // Unable to play this sound.
                        continue;
                    }

                    GetLoopEffectList(soundType).Add(new ChannelAudioLoopEffectInfo(effectInfo, channelId));

                    GameLog.Debug($"Playing sound {M82.GetString(soundType)}");
                }
            }
        }
    }

    /// <summary>audio_manager.cpp:44-55, 781-812 <c>AudioInitializer</c>.</summary>
    public sealed class AudioInitializer : IDisposable
    {
        private bool _disposed;

        public AudioInitializer(string originalAGGFilePath, string expansionAGGFilePath, IReadOnlyList<string> midiSoundFonts, string timidityCfgPath)
        {
            if (CoreAudio.IsValid())
            {
                Mixer.SetChannels(32);

                // Some platforms (e.g. Linux) may have their own predefined soundfonts, don't
                // overwrite them if we don't have our own.
                if (midiSoundFonts.Count != 0)
                {
                    Music.SetMidiSoundFonts(midiSoundFonts);
                }

                // Some platforms (e.g. Linux) may have their own timidity.cfg file, don't overwrite
                // the path to this file if we don't have our own.
                if (!string.IsNullOrEmpty(timidityCfgPath))
                {
                    Music.SetMidiTimidityCfg(timidityCfgPath);
                }

                Settings config = Settings.Get();
                Mixer.SetVolume(100 * config.SoundVolume() / 10);

                Music.SetVolume(100 * config.MusicVolume() / 10);
                Music.SetFadeInMs(900);
            }

            System.Diagnostics.Debug.Assert(!string.IsNullOrEmpty(originalAGGFilePath));
            if (!string.IsNullOrEmpty(originalAGGFilePath))
            {
                _midiHeroes2Agg = AssetArchive.Open(originalAGGFilePath);
                if (_midiHeroes2Agg is null)
                {
                    GameLog.Info("Failed to open HEROES2.AGG file for audio playback.");
                }
            }

            if (!string.IsNullOrEmpty(expansionAGGFilePath))
            {
                _midiHeroes2xAgg = AssetArchive.Open(expansionAGGFilePath);
                if (_midiHeroes2xAgg is null)
                {
                    GameLog.Info("Failed to open HEROES2X.AGG file for audio playback.");
                }
            }
        }

        /// <summary>audio_manager.cpp:814-822 <c>~AudioInitializer</c>.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            SoundManager.RemoveAllTasks();
            SoundManager.StopWorker();

            WavDataCache.Clear();
            MidDataCache.Clear();
            CurrentAudioLoopEffects.Clear();

            _midiHeroes2Agg?.Dispose();
            _midiHeroes2Agg = null;
            _midiHeroes2xAgg?.Dispose();
            _midiHeroes2xAgg = null;
        }
    }

    /// <summary>audio_manager.cpp:57-74, 824-834 <c>MusicRestorer</c>.</summary>
    public sealed class MusicRestorer : IDisposable
    {
        private readonly int _music;
        private bool _disposed;

        public MusicRestorer()
        {
            _music = _lastRequestedMusicTrackId;
        }

        /// <summary>audio_manager.cpp:830-834 <c>~MusicRestorer</c>.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            // It is assumed that the previous track was looped and should be resumed.
            PlayMusicAsync(_music, Music.PlaybackMode.ResumeAndPlayInfinite);
        }
    }

    /// <summary>audio_manager.h:76-94 <c>AudioManager::AudioLoopEffectInfo</c>.</summary>
    public sealed class AudioLoopEffectInfo
    {
        public short Angle;
        public byte Distance;

        public AudioLoopEffectInfo()
        {
        }

        public AudioLoopEffectInfo(short angle, byte distance)
        {
            Angle = angle;
            Distance = distance;
        }
    }

    /// <summary>audio_manager.cpp:836-843 <c>playLoopSoundsAsync</c>.</summary>
    public static void PlayLoopSoundsAsync(IReadOnlyDictionary<int, List<AudioLoopEffectInfo>> soundEffects)
    {
        if (!CoreAudio.IsValid())
        {
            return;
        }

        SortedDictionary<int, List<AudioLoopEffectInfo>> copy = [];
        foreach (KeyValuePair<int, List<AudioLoopEffectInfo>> item in soundEffects)
        {
            List<AudioLoopEffectInfo> list = [];
            foreach (AudioLoopEffectInfo effect in item.Value)
            {
                list.Add(new AudioLoopEffectInfo(effect.Angle, effect.Distance));
            }

            copy[item.Key] = list;
        }

        SoundManager.PushLoopSound(copy, Settings.Get().Is3DAudioEnabled());
    }

    /// <summary>audio_manager.cpp:845-858 <c>PlaySound</c>.</summary>
    public static int PlaySound(int m82)
    {
        if (m82 == M82.UNKNOWN)
        {
            return -1;
        }

        if (!CoreAudio.IsValid())
        {
            return -1;
        }

        SoundManager.RemoveSoundTasks();

        return PlaySoundImpl(m82);
    }

    /// <summary>audio_manager.cpp:860-871 <c>PlaySoundAsync</c>.</summary>
    public static void PlaySoundAsync(int m82)
    {
        if (m82 == M82.UNKNOWN)
        {
            return;
        }

        if (!CoreAudio.IsValid())
        {
            return;
        }

        SoundManager.PushSound(m82);
    }

    /// <summary>audio_manager.cpp:873-876 <c>isExternalMusicFileAvailable</c>.</summary>
    public static bool IsExternalMusicFileAvailable(int trackId) => !string.IsNullOrEmpty(GetExternalMusicFile(trackId));

    /// <summary>audio_manager.cpp:878-893 <c>PlayMusic</c>.</summary>
    public static void PlayMusic(int trackId, Music.PlaybackMode playbackMode)
    {
        if (!CoreAudio.IsValid())
        {
            return;
        }

        _lastRequestedMusicTrackId = trackId;

        if (trackId == Mus.UNUSED || trackId == Mus.UNKNOWN)
        {
            return;
        }

        SoundManager.RemoveMusicTask();

        PlayMusicImpl(trackId, Settings.Get().MusicType(), playbackMode);
    }

    /// <summary>audio_manager.cpp:895-908 <c>PlayMusicAsync</c>.</summary>
    public static void PlayMusicAsync(int trackId, Music.PlaybackMode playbackMode)
    {
        if (!CoreAudio.IsValid())
        {
            return;
        }

        _lastRequestedMusicTrackId = trackId;

        if (trackId == Mus.UNUSED || trackId == Mus.UNKNOWN)
        {
            return;
        }

        SoundManager.PushMusic(trackId, Settings.Get().MusicType(), playbackMode);
    }

    /// <summary>audio_manager.cpp:910-927 <c>PlayCurrentMusic</c>.</summary>
    public static void PlayCurrentMusic()
    {
        if (!CoreAudio.IsValid())
        {
            return;
        }

        SoundManager.RemoveMusicTask();

        lock (SoundManager.ResourceMutex)
        {
            if (_currentMusicTrackId == Mus.UNUSED || _currentMusicTrackId == Mus.UNKNOWN)
            {
                return;
            }

            int trackId = _currentMusicTrackId;
            _currentMusicTrackId = Mus.UNKNOWN;

            PlayMusicImpl(trackId, Settings.Get().MusicType(), Music.PlaybackMode.ResumeAndPlayInfinite);
        }
    }

    /// <summary>audio_manager.cpp:929-942 <c>stopSounds</c>.</summary>
    public static void StopSounds()
    {
        if (!CoreAudio.IsValid())
        {
            return;
        }

        SoundManager.RemoveAllSoundTasks();

        lock (SoundManager.ResourceMutex)
        {
            ClearAllAudioLoopEffects();

            Mixer.Stop();
        }
    }

    /// <summary>audio_manager.cpp:944-961 <c>ResetAudio</c>.</summary>
    public static void ResetAudio()
    {
        if (!CoreAudio.IsValid())
        {
            return;
        }

        SoundManager.RemoveAllTasks();

        lock (SoundManager.ResourceMutex)
        {
            ClearAllAudioLoopEffects();

            Music.Stop();
            Mixer.Stop();

            _lastRequestedMusicTrackId = Mus.UNKNOWN;
            _currentMusicTrackId = Mus.UNKNOWN;
        }
    }
}
