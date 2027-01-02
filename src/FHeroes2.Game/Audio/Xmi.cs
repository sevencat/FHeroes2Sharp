namespace FHeroes2.Game.Audio;

/// <summary>
/// The <c>XMI::</c> MIDI archive entry names and the Succession Wars track remapping
/// (fheroes2 <c>src/fheroes2/agg/xmi.h:26-58</c>, <c>xmi.cpp:27-110</c>).
/// </summary>
public static class Xmi
{
    // XMI enum values (xmi.h:28-54).
    public const int UNKNOWN = 0;
    public const int MIDI0002 = 1;
    public const int MIDI0003 = 2;
    public const int MIDI0004 = 3;
    public const int MIDI0005 = 4;
    public const int MIDI0006 = 5;
    public const int MIDI0007 = 6;
    public const int MIDI0008 = 7;
    public const int MIDI0009 = 8;
    public const int MIDI0010 = 9;
    public const int MIDI0011 = 10;
    public const int MIDI0013 = 11;
    public const int MIDI0014 = 12;
    public const int MIDI0015 = 13;
    public const int MIDI0017 = 14;
    public const int MIDI0018 = 15;
    public const int MIDI0042 = 16;
    public const int MIDI0043 = 17;
    public const int MIDI_ORIGINAL_KNIGHT = 18;
    public const int MIDI_ORIGINAL_BARBARIAN = 19;
    public const int MIDI_ORIGINAL_SORCERESS = 20;
    public const int MIDI_ORIGINAL_WARLOCK = 21;
    public const int MIDI_ORIGINAL_WIZARD = 22;
    public const int MIDI_ORIGINAL_NECROMANCER = 23;

    /// <summary><c>xmimap</c> (xmi.cpp:29-58): the archive file name per XMI id.</summary>
    private static readonly string[] TrackFileNames =
    [
        "UNKNOWN", // UNKNOWN
        "MIDI0002.XMI",
        "MIDI0003.XMI",
        "MIDI0004.XMI",
        "MIDI0005.XMI",
        "MIDI0006.XMI",
        "MIDI0007.XMI",
        "MIDI0008.XMI",
        "MIDI0009.XMI",
        "MIDI0010.XMI",
        "MIDI0011.XMI",
        "MIDI0013.XMI",
        "MIDI0014.XMI",
        "MIDI0015.XMI",
        "MIDI0017.XMI",
        "MIDI0018.XMI",
        "MIDI0042.XMI",
        "MIDI0043.XMI",
        "MIDI0009.XMI", // MIDI_ORIGINAL_KNIGHT: Knight theme was used by both Barbarian and Wizard castles
        "MIDI0007.XMI", // MIDI_ORIGINAL_BARBARIAN: Barbarian intended theme is under MIDI0007
        "MIDI0005.XMI", // MIDI_ORIGINAL_SORCERESS: Sorceress doesn't have own track in OG release, Warlock theme was used
        "MIDI0005.XMI", // MIDI_ORIGINAL_WARLOCK: Warlock theme was set to Sorceress so we use MIDI0005
        "MIDI0008.XMI", // MIDI_ORIGINAL_WIZARD: Wizard's and Knight's tracks were switched around, so we use MIDI0008
        "MIDI0006.XMI", // MIDI_ORIGINAL_NECROMANCER: Necromancer theme has trickled down to Warlock so we use MIDI0006
    ];

    /// <summary><c>XMI::GetString</c> (xmi.cpp:61-64).</summary>
    public static string GetString(int track) =>
        UNKNOWN < track && MIDI_ORIGINAL_NECROMANCER >= track ? TrackFileNames[track] : TrackFileNames[UNKNOWN];

    /// <summary>
    /// <c>XMI::FromMUS</c> (xmi.cpp:67-110): maps a <c>MUS::</c> track to the XMI entry; the
    /// Succession Wars archive has a bug where castle themes were assigned to the wrong races, so
    /// the original tracks are remapped with <paramref name="expansion"/> false.
    /// </summary>
    public static int FromMus(int track, bool expansion) => track switch
    {
        Mus.BATTLE1 => MIDI0002,
        Mus.BATTLE2 => MIDI0003,
        Mus.BATTLE3 => MIDI0004,
        // Sorceress didn't have own XMI file in original release unfortunately.
        Mus.SORCERESS_CASTLE => MIDI0005,
        Mus.WARLOCK_CASTLE => expansion ? MIDI0006 : MIDI_ORIGINAL_WARLOCK,
        Mus.NECROMANCER_CASTLE => expansion ? MIDI0007 : MIDI_ORIGINAL_NECROMANCER,
        Mus.KNIGHT_CASTLE => expansion ? MIDI0008 : MIDI_ORIGINAL_KNIGHT,
        Mus.BARBARIAN_CASTLE => expansion ? MIDI0009 : MIDI_ORIGINAL_BARBARIAN,
        Mus.WIZARD_CASTLE => expansion ? MIDI0010 : MIDI_ORIGINAL_WIZARD,
        Mus.LAVA => MIDI0011,
        Mus.DESERT => MIDI0013,
        Mus.SNOW => MIDI0014,
        Mus.SWAMP => MIDI0015,
        Mus.DIRT => MIDI0017,
        Mus.GRASS => MIDI0018,
        Mus.MAINMENU => MIDI0042,
        Mus.VICTORY => MIDI0043,
        _ => UNKNOWN,
    };
}
