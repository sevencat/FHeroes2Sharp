using System.Buffers.Binary;
using System.Runtime.InteropServices;
using FHeroes2.Assets;
using FHeroes2.Core.Audio;
using FHeroes2.Game.Audio;
using FHeroes2.Game.Maps;
using CoreAudio = FHeroes2.Core.Audio.Audio;

namespace FHeroes2.Game.Tests;

/// <summary>
/// M10.1 tests: the music and sound tables (<c>agg/mus.cpp</c>, <c>agg/xmi.cpp</c>,
/// <c>agg/m82.cpp</c>), the 82M WAV wrapping and the XMI to MIDI loading of
/// <c>audio_manager.cpp</c>. The archive tests return silently when the game data is absent.
/// </summary>
[Collection("GlobalGameState")]
public sealed class AudioTests
{
    [Fact]
    public void MusTable_FileNamesFollowTheThreeNamingSchemes()
    {
        Assert.Equal(0, Mus.UNUSED);
        Assert.Equal(42, Mus.MAINMENU);
        Assert.Equal(43, Mus.VICTORY);
        Assert.Equal(44, Mus.UNKNOWN);

        // mus.cpp:82-127 getFileName.
        Assert.Equal("02 Battle 1.ogg", Mus.GetFileName(Mus.BATTLE1, Mus.ExternalMusicNamingScheme.MAPPED, ".ogg"));
        Assert.Equal("42 Main Menu.ogg", Mus.GetFileName(Mus.MAINMENU, Mus.ExternalMusicNamingScheme.MAPPED, ".ogg"));
        Assert.Equal("homm2_41.ogg", Mus.GetFileName(Mus.MAINMENU, Mus.ExternalMusicNamingScheme.DOS_VERSION, ".ogg"));
        Assert.Equal("Track42.ogg", Mus.GetFileName(Mus.MAINMENU, Mus.ExternalMusicNamingScheme.WIN_VERSION, ".ogg"));
        Assert.Equal("Track02.ogg", Mus.GetFileName(Mus.BATTLE1, Mus.ExternalMusicNamingScheme.WIN_VERSION, ".ogg"));

        // mus.cpp:129-188 FromGround / FromRace.
        Assert.Equal(Mus.DESERT, Mus.FromGround(Ground.DESERT));
        Assert.Equal(Mus.SNOW, Mus.FromGround(Ground.SNOW));
        Assert.Equal(Mus.SWAMP, Mus.FromGround(Ground.SWAMP));
        Assert.Equal(Mus.WASTELAND, Mus.FromGround(Ground.WASTELAND));
        Assert.Equal(Mus.OCEAN, Mus.FromGround(Ground.BEACH));
        Assert.Equal(Mus.OCEAN, Mus.FromGround(Ground.WATER));
        Assert.Equal(Mus.LAVA, Mus.FromGround(Ground.LAVA));
        Assert.Equal(Mus.DIRT, Mus.FromGround(Ground.DIRT));
        Assert.Equal(Mus.GRASS, Mus.FromGround(Ground.GRASS));

        Assert.Equal(Mus.KNIGHT_CASTLE, Mus.FromRace(Race.KNGT));
        Assert.Equal(Mus.BARBARIAN_CASTLE, Mus.FromRace(Race.BARB));
        Assert.Equal(Mus.SORCERESS_CASTLE, Mus.FromRace(Race.SORC));
        Assert.Equal(Mus.WARLOCK_CASTLE, Mus.FromRace(Race.WRLK));
        Assert.Equal(Mus.WIZARD_CASTLE, Mus.FromRace(Race.WZRD));
        Assert.Equal(Mus.NECROMANCER_CASTLE, Mus.FromRace(Race.NECR));

        for (int i = 0; i < 20; ++i)
        {
            int battleTrack = Mus.GetBattleRandom();
            Assert.Contains(battleTrack, new[] { Mus.BATTLE1, Mus.BATTLE2, Mus.BATTLE3 });
        }
    }

    [Fact]
    public void XmiTable_MapsTheTracksAndRemapsOriginalCastleThemes()
    {
        Assert.Equal("UNKNOWN", Xmi.GetString(Xmi.UNKNOWN));
        Assert.Equal("MIDI0002.XMI", Xmi.GetString(Xmi.MIDI0002));
        Assert.Equal("MIDI0042.XMI", Xmi.GetString(Xmi.MIDI0042));
        Assert.Equal("MIDI0043.XMI", Xmi.GetString(Xmi.MIDI0043));
        Assert.Equal("MIDI0009.XMI", Xmi.GetString(Xmi.MIDI_ORIGINAL_KNIGHT));
        Assert.Equal("MIDI0007.XMI", Xmi.GetString(Xmi.MIDI_ORIGINAL_BARBARIAN));
        Assert.Equal("MIDI0005.XMI", Xmi.GetString(Xmi.MIDI_ORIGINAL_SORCERESS));
        Assert.Equal("MIDI0005.XMI", Xmi.GetString(Xmi.MIDI_ORIGINAL_WARLOCK));
        Assert.Equal("MIDI0008.XMI", Xmi.GetString(Xmi.MIDI_ORIGINAL_WIZARD));
        Assert.Equal("MIDI0006.XMI", Xmi.GetString(Xmi.MIDI_ORIGINAL_NECROMANCER));
        Assert.Equal("UNKNOWN", Xmi.GetString(999));
        Assert.Equal("UNKNOWN", Xmi.GetString(-1));

        // xmi.cpp:67-110 FromMUS.
        Assert.Equal(Xmi.MIDI0002, Xmi.FromMus(Mus.BATTLE1, false));
        Assert.Equal(Xmi.MIDI0003, Xmi.FromMus(Mus.BATTLE2, false));
        Assert.Equal(Xmi.MIDI0004, Xmi.FromMus(Mus.BATTLE3, false));
        Assert.Equal(Xmi.MIDI0005, Xmi.FromMus(Mus.SORCERESS_CASTLE, false));
        Assert.Equal(Xmi.MIDI_ORIGINAL_WARLOCK, Xmi.FromMus(Mus.WARLOCK_CASTLE, false));
        Assert.Equal(Xmi.MIDI0006, Xmi.FromMus(Mus.WARLOCK_CASTLE, true));
        Assert.Equal(Xmi.MIDI_ORIGINAL_NECROMANCER, Xmi.FromMus(Mus.NECROMANCER_CASTLE, false));
        Assert.Equal(Xmi.MIDI0007, Xmi.FromMus(Mus.NECROMANCER_CASTLE, true));
        Assert.Equal(Xmi.MIDI_ORIGINAL_KNIGHT, Xmi.FromMus(Mus.KNIGHT_CASTLE, false));
        Assert.Equal(Xmi.MIDI0008, Xmi.FromMus(Mus.KNIGHT_CASTLE, true));
        Assert.Equal(Xmi.MIDI_ORIGINAL_BARBARIAN, Xmi.FromMus(Mus.BARBARIAN_CASTLE, false));
        Assert.Equal(Xmi.MIDI0009, Xmi.FromMus(Mus.BARBARIAN_CASTLE, true));
        Assert.Equal(Xmi.MIDI_ORIGINAL_WIZARD, Xmi.FromMus(Mus.WIZARD_CASTLE, false));
        Assert.Equal(Xmi.MIDI0010, Xmi.FromMus(Mus.WIZARD_CASTLE, true));
        Assert.Equal(Xmi.MIDI0011, Xmi.FromMus(Mus.LAVA, false));
        Assert.Equal(Xmi.MIDI0013, Xmi.FromMus(Mus.DESERT, false));
        Assert.Equal(Xmi.MIDI0014, Xmi.FromMus(Mus.SNOW, false));
        Assert.Equal(Xmi.MIDI0015, Xmi.FromMus(Mus.SWAMP, false));
        Assert.Equal(Xmi.MIDI0017, Xmi.FromMus(Mus.DIRT, false));
        Assert.Equal(Xmi.MIDI0018, Xmi.FromMus(Mus.GRASS, false));
        Assert.Equal(Xmi.MIDI0042, Xmi.FromMus(Mus.MAINMENU, false));
        Assert.Equal(Xmi.MIDI0043, Xmi.FromMus(Mus.VICTORY, false));
        Assert.Equal(Xmi.UNKNOWN, Xmi.FromMus(Mus.PUZZLE, false));
    }

    [Fact]
    public void M82Table_HasAllSoundNamesAndSpellMappings()
    {
        Assert.Equal(0, M82.AELMATTK);
        Assert.Equal(309, M82.UNKNOWN);

        Assert.Equal("AELMATTK.82M", M82.GetString(M82.AELMATTK));
        Assert.Equal("METEOR~1.82M", M82.GetString(M82.METEOR));
        Assert.Equal("ZOMBWNCE.82M", M82.GetString(M82.ZOMBWNCE));
        Assert.Equal("UNKNOWN", M82.GetString(M82.UNKNOWN));
        Assert.Equal("UNKNOWN", M82.GetString(-1));
        Assert.Equal("UNKNOWN", M82.GetString(310));

        // Every entry below UNKNOWN has a dedicated file name.
        HashSet<string> names = [];
        for (int i = M82.AELMATTK; i < M82.UNKNOWN; ++i)
        {
            string name = M82.GetString(i);
            Assert.NotEqual("UNKNOWN", name);
            Assert.EndsWith(".82M", name);
            Assert.True(names.Add(name), $"duplicate sound name {name}");
        }

        // m82.cpp:105-179 FromSpell.
        Assert.Equal(M82.FIREBALL, M82.FromSpell(FHeroes2.Game.Spell.FIREBALL));
        Assert.Equal(M82.FIREBALL, M82.FromSpell(FHeroes2.Game.Spell.FIREBLAST));
        Assert.Equal(M82.LIGHTBLT, M82.FromSpell(FHeroes2.Game.Spell.LIGHTNINGBOLT));
        Assert.Equal(M82.CHAINLTE, M82.FromSpell(FHeroes2.Game.Spell.CHAINLIGHTNING));
        Assert.Equal(M82.TELEIN, M82.FromSpell(FHeroes2.Game.Spell.TELEPORT));
        Assert.Equal(M82.STONSKIN, M82.FromSpell(FHeroes2.Game.Spell.STONESKIN));
        Assert.Equal(M82.STELSKIN, M82.FromSpell(FHeroes2.Game.Spell.STEELSKIN));
        Assert.Equal(M82.ANTIMAGK, M82.FromSpell(FHeroes2.Game.Spell.ANTIMAGIC));
        Assert.Equal(M82.DIPMAGK, M82.FromSpell(FHeroes2.Game.Spell.DISPEL));
        Assert.Equal(M82.DIPMAGK, M82.FromSpell(FHeroes2.Game.Spell.MASSDISPEL));
        Assert.Equal(M82.MAGCAROW, M82.FromSpell(FHeroes2.Game.Spell.ARROW));
        Assert.Equal(M82.METEOR, M82.FromSpell(FHeroes2.Game.Spell.METEORSHOWER));
        Assert.Equal(M82.PARALIZE, M82.FromSpell(FHeroes2.Game.Spell.PARALYZE));
        Assert.Equal(M82.PARALIZE, M82.FromSpell(FHeroes2.Game.Spell.PETRIFY));
        Assert.Equal(M82.MNRDEATH, M82.FromSpell(FHeroes2.Game.Spell.DEATHWAVE));
        Assert.Equal(M82.RESURECT, M82.FromSpell(FHeroes2.Game.Spell.ANIMATEDEAD));
        Assert.Equal(M82.SUMNELM, M82.FromSpell(FHeroes2.Game.Spell.SUMMONWELEMENT));
        Assert.Equal(M82.UNKNOWN, M82.FromSpell(FHeroes2.Game.Spell.NONE));
    }

    [Fact]
    public void M82AdventureMapTileSounds_MatchTheReferenceSwitch()
    {
        // m82.cpp:181-286 getAdventureMapTileSound.
        Tile tile = new();
        tile.SetMainObjectType(Mp2ObjectType.Coast);
        Assert.Equal(M82.LOOP0002, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Buoy);
        Assert.Equal(M82.LOOP0000, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Shipwreck);
        Assert.Equal(M82.LOOP0001, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.DerelictShip);
        Assert.Equal(M82.LOOP0001, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Oracle);
        Assert.Equal(M82.LOOP0003, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.StoneLiths);
        Assert.Equal(M82.LOOP0004, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Volcano);
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.TerrainLayer, 0, Mp2ObjectIcnType.Unknown, 0);
        Assert.Equal(M82.UNKNOWN, M82.GetAdventureMapTileSound(tile));
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.TerrainLayer, 0, Mp2ObjectIcnType.ObjnLava, 0);
        Assert.Equal(M82.LOOP0005, M82.GetAdventureMapTileSound(tile));
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.TerrainLayer, 0, Mp2ObjectIcnType.ObjnGras, 0);
        Assert.Equal(M82.LOOP0027, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Lavapool);
        Assert.Equal(M82.LOOP0006, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.AlchemistLab);
        Assert.Equal(M82.LOOP0007, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.WaterWheel);
        Assert.Equal(M82.LOOP0009, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Campfire);
        Assert.Equal(M82.LOOP0010, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Windmill);
        Assert.Equal(M82.LOOP0011, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.ArtesianSpring);
        Assert.Equal(M82.LOOP0012, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Fountain);
        Assert.Equal(M82.LOOP0012, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.WaterLake);
        Assert.Equal(M82.LOOP0013, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.WateringHole);
        Assert.Equal(M82.LOOP0013, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Mine);
        Assert.Equal(M82.LOOP0015, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Sawmill);
        Assert.Equal(M82.LOOP0016, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.DaemonCave);
        Assert.Equal(M82.LOOP0017, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.ShrineFirstCircle);
        Assert.Equal(M82.LOOP0018, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.ShrineThirdCircle);
        Assert.Equal(M82.LOOP0018, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Rock);
        tile.MainObjectPart = new ObjectPart(ObjectLayerType.TerrainLayer, 0, Mp2ObjectIcnType.ObjnWatr, 183);
        Assert.Equal(M82.LOOP0019, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.TarPit);
        Assert.Equal(M82.LOOP0021, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.TradingPost);
        Assert.Equal(M82.LOOP0022, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.Ruins);
        Assert.Equal(M82.LOOP0024, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.PeasantHut);
        Assert.Equal(M82.LOOP0025, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.FreemansFoundry);
        Assert.Equal(M82.LOOP0026, M82.GetAdventureMapTileSound(tile));

        tile.SetMainObjectType(Mp2ObjectType.None);
        Assert.Equal(M82.UNKNOWN, M82.GetAdventureMapTileSound(tile));
    }

    [Fact]
    public void AudioManager_IsSilentWithoutAnInitializedAudioDevice()
    {
        // Audio::isValid() is false in headless tests, so all playback entry points are no-ops.
        Assert.False(CoreAudio.IsValid());
        Assert.Equal(-1, AudioManager.PlaySound(M82.TREASURE));
        Assert.Equal(-1, AudioManager.PlaySound(M82.UNKNOWN));
        AudioManager.PlaySoundAsync(M82.TREASURE);
        AudioManager.PlayMusic(Mus.MAINMENU, Music.PlaybackMode.PlayOnce);
        AudioManager.PlayMusicAsync(Mus.MAINMENU, Music.PlaybackMode.RewindAndPlayInfinite);
        AudioManager.PlayCurrentMusic();
        AudioManager.StopSounds();
        AudioManager.ResetAudio();
        Assert.False(Music.IsPlaying());
    }

    [Fact]
    public void AudioManager_LoadsWavAndMidiFromTheArchive()
    {
        string? archive = FindArchive();
        if (archive is null)
        {
            return;
        }

        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
        if (bundle is null)
        {
            return;
        }

        using AudioManager.AudioInitializer initializer = new(
            bundle.BaseArchivePath,
            bundle.ExpansionArchivePath ?? string.Empty,
            [],
            string.Empty);

        // audio_manager.cpp:194-219 LoadWAV: a 44-byte RIFF/WAVE header in front of the raw 82M body.
        byte[] wav = AudioManager.GetWAV(M82.TREASURE);
        Assert.True(wav.Length > 44);
        Assert.Equal((byte)'R', wav[0]);
        Assert.Equal((byte)'I', wav[1]);
        Assert.Equal((byte)'F', wav[2]);
        Assert.Equal((byte)'F', wav[3]);
        Assert.Equal((uint)(wav.Length - 8), BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(4)));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
        Assert.Equal("fmt ", System.Text.Encoding.ASCII.GetString(wav, 12, 4));
        Assert.Equal(0x10u, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(16)));
        Assert.Equal(0x01, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(20)));
        Assert.Equal(0x01, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(22)));
        Assert.Equal(22050u, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(24)));
        Assert.Equal(22050u, BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(28)));
        Assert.Equal(0x01, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(32)));
        Assert.Equal(0x08, BinaryPrimitives.ReadUInt16LittleEndian(wav.AsSpan(34)));
        Assert.Equal("data", System.Text.Encoding.ASCII.GetString(wav, 36, 4));
        Assert.Equal((uint)(wav.Length - 44), BinaryPrimitives.ReadUInt32LittleEndian(wav.AsSpan(40)));

        // audio_manager.cpp:221-229 LoadMID: every XMI track of the archive converts to a MIDI format 0 file.
        int[] tracks =
        [
            Xmi.MIDI0002, Xmi.MIDI0003, Xmi.MIDI0004, Xmi.MIDI0005, Xmi.MIDI0006, Xmi.MIDI0007,
            Xmi.MIDI0008, Xmi.MIDI0009, Xmi.MIDI0010, Xmi.MIDI0011, Xmi.MIDI0013, Xmi.MIDI0014,
            Xmi.MIDI0015, Xmi.MIDI0017, Xmi.MIDI0018, Xmi.MIDI0042, Xmi.MIDI0043,
        ];
        foreach (int xmi in tracks)
        {
            byte[] midi = AudioManager.GetMID(xmi);
            Assert.True(midi.Length > 22, $"XMI track {Xmi.GetString(xmi)} was not converted");
            Assert.Equal("MThd", System.Text.Encoding.ASCII.GetString(midi, 0, 4));
            Assert.Equal(6u, BinaryPrimitives.ReadUInt32BigEndian(midi.AsSpan(4)));
            Assert.Equal(0, BinaryPrimitives.ReadUInt16BigEndian(midi.AsSpan(8)));
            Assert.Equal(1, BinaryPrimitives.ReadUInt16BigEndian(midi.AsSpan(10)));
            Assert.True(BinaryPrimitives.ReadUInt16BigEndian(midi.AsSpan(12)) > 0);
            Assert.Equal("MTrk", System.Text.Encoding.ASCII.GetString(midi, 14, 4));
            uint trackLength = BinaryPrimitives.ReadUInt32BigEndian(midi.AsSpan(18));
            Assert.Equal(midi.Length, 22 + (int)trackLength);
        }
    }

    [Fact]
    public void AudioPlayback_PlaysSoundAndMusicAndAppliesVolumeSettings()
    {
        string? archive = FindArchive();
        if (archive is null)
        {
            return;
        }

        string root = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(archive))!)!;

        // The test environment may not have an audio device; skip the playback assertions then.
        if (SDL_InitSubSystem(SdlInitAudio) != 0)
        {
            return;
        }

        Settings settings = Settings.Get();
        int previousSoundVolume = settings.SoundVolume();
        int previousMusicVolume = settings.MusicVolume();
        MusicSource previousMusicType = settings.MusicType();
        try
        {
            settings.SetSoundVolume(5);
            settings.SetMusicVolume(3);
            settings.SetMusicType((int)MusicSource.MidiOriginal);

            CoreAudio.Init();
            if (!CoreAudio.IsValid())
            {
                return;
            }

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);

            string timidityDirectory = Path.Combine(root, "files", "timidity");
            string timidityCfg = Path.Combine(timidityDirectory, "timidity.cfg");
            List<string> soundFonts = [.. Directory.EnumerateFiles(Path.Combine(root, "files", "soundfonts"), "*.sf*")];

            using AudioManager.AudioInitializer initializer = new(
                bundle!.BaseArchivePath,
                bundle.ExpansionArchivePath ?? string.Empty,
                soundFonts,
                File.Exists(timidityCfg) ? timidityCfg : string.Empty);

            // audio_manager.cpp:797-801: 100 * volume / 10 percent mapped through normalizeToSDLVolume.
            // Volume 5 -> 50% -> 27; volume 3 -> 30% -> 12.
            Assert.Equal(27, Mix_Volume(-1, -1));
            Assert.Equal(12, Mix_VolumeMusic(-1));
            Assert.Equal(32, Mixer.GetChannelCount());

            // Play an 82M sound effect synchronously.
            int channel = AudioManager.PlaySound(M82.TREASURE);
            Assert.True(channel >= 0);

            // Play the main menu XMI music (converted to MIDI).
            AudioManager.PlayMusic(Mus.MAINMENU, Music.PlaybackMode.PlayOnce);
            Assert.True(Music.IsPlaying());

            // Mute saves and zeroes both volumes, Unmute restores them (audio.cpp:751-783).
            CoreAudio.Mute();
            Assert.Equal(0, Mix_Volume(-1, -1));
            Assert.Equal(0, Mix_VolumeMusic(-1));
            CoreAudio.Unmute();
            Assert.Equal(27, Mix_Volume(-1, -1));
            Assert.Equal(12, Mix_VolumeMusic(-1));

            // Changing the volumes at runtime takes effect and respects the mute flag: while
            // muted the new value is stored and applied on Unmute (audio.cpp:921-924, 1030-1033).
            Mixer.SetVolume(100);
            Music.SetVolume(100);
            Assert.Equal(120, Mix_Volume(-1, -1));
            Assert.Equal(120, Mix_VolumeMusic(-1));

            CoreAudio.Mute();
            Mixer.SetVolume(80);
            Music.SetVolume(80);
            Assert.Equal(0, Mix_Volume(-1, -1));
            Assert.Equal(0, Mix_VolumeMusic(-1));
            CoreAudio.Unmute();
            Assert.Equal(70, Mix_Volume(-1, -1));
            Assert.Equal(70, Mix_VolumeMusic(-1));

            Mixer.SetVolume(0);
            Music.SetVolume(0);
            Assert.Equal(0, Mix_Volume(-1, -1));
            Assert.Equal(0, Mix_VolumeMusic(-1));

            AudioManager.ResetAudio();
            Assert.False(Music.IsPlaying());
        }
        finally
        {
            CoreAudio.Quit();
            SDL_QuitSubSystem(SdlInitAudio);
            settings.SetSoundVolume(previousSoundVolume);
            settings.SetMusicVolume(previousMusicVolume);
            settings.SetMusicType((int)previousMusicType);
        }
    }

    private const uint SdlInitAudio = 0x00000010;

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_InitSubSystem(uint flags);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_QuitSubSystem(uint flags);

    [DllImport("SDL2_mixer", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Mix_Volume(int channel, int volume);

    [DllImport("SDL2_mixer", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Mix_VolumeMusic(int volume);

    private static string? FindArchive()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ref", "fh2", "Data", "Heroes2.agg");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
