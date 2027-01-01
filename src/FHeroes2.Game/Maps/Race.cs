namespace FHeroes2.Game.Maps;

/// <summary>
/// <c>Race::</c> (<c>src/fheroes2/kingdom/race.h:30-42</c>): the race bit flags. The values match
/// the map format.
/// </summary>
public static class Race
{
    public const int NONE = 0x00;
    public const int KNGT = 0x01;
    public const int BARB = 0x02;
    public const int SORC = 0x04;
    public const int WRLK = 0x08;
    public const int WZRD = 0x10;
    public const int NECR = 0x20;
    public const int MULT = 0x40;
    public const int RAND = 0x80;
    public const int ALL = KNGT | BARB | SORC | WRLK | WZRD | NECR;

    /// <summary><c>Race::IndexToRace( index )</c> (race.cpp:150-174).</summary>
    public static int IndexToRace(int index) => index switch
    {
        0 => KNGT,
        1 => BARB,
        2 => SORC,
        3 => WRLK,
        4 => WZRD,
        5 => NECR,
        6 => MULT,
        7 => RAND,
        _ => NONE,
    };
}
