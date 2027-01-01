using System.Text;
using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Draws the first frame of the scenario selection dialog (dialog_selectscenario.cpp
/// SelectScenario) the way <c>fh2_reference scenario</c> does: the map list of 3 human players,
/// the current map filter (all maps), the first map selected, saved as
/// <c>&lt;outDir&gt;/scenario.bmp</c>. The game root is derived from the archive path
/// (<c>&lt;root&gt;/Data/Heroes2.agg</c> -&gt; <c>&lt;root&gt;</c>).
/// </summary>
internal static class ScenarioProbe
{
    public static int Run(string outputDirectory, string archivePath, string? h2dPath)
    {
        using AssetBundle? bundle = AssetBundle.OpenFromArchive(archivePath);
        if (bundle is null)
        {
            Console.Error.WriteLine($"error: unable to open '{archivePath}'.");
            return 1;
        }

        IcnAssets assets = new(bundle);
        byte[] kbPal = bundle.GetDataFromAggFile("KB.PAL");
        if (kbPal.Length != 768)
        {
            Console.Error.WriteLine("error: KB.PAL is missing from the archive.");
            return 1;
        }

        ImageOps.SetRgbGamePalette(kbPal);
        Palette palette = Palette.FromGamePalette(kbPal);

        if (h2dPath is not null)
        {
            FHeroes2.Assets.H2D.H2DImages.OpenFile(h2dPath);
        }

        Directory.CreateDirectory(outputDirectory);

        string dataDir = Path.GetDirectoryName(Path.GetFullPath(archivePath)) ?? string.Empty;
        string gameRoot = Path.GetDirectoryName(dataDir) ?? string.Empty;

        // Settings::GetRootDirs: the parent directory of the program path is the application root;
        // a fake program path inside the game root keeps the roots equal to the reference probe's.
        string programPath = Path.Combine(gameRoot, "fh2_reference.exe");

        // The two variants of the reference exporter: English (empty language, Translation::reset)
        // and zh_CN. The reference Translation stub never loads a catalog, so the zh_CN variant
        // keeps the untranslated English text while the language value is "zh_CN" (the same state
        // SettingsProbe renders for settings.zh_CN.bmp).
        (string Name, string Language)[] variants =
        [
            ("scenario.bmp", string.Empty),
            ("scenario.zh_CN.bmp", "zh_CN"),
        ];

        GameText previousText = UiText.Current;
        try
        {
            foreach ((string name, string language) in variants)
            {
                Settings settings = new(new GameText());
                settings.SetGameLanguage(language, string.Empty, _ => []);
                assets.CurrentLanguage = language.Length == 0 ? SupportedLanguage.English : SupportedLanguage.English;
                UiText.Current = new GameText();

                List<FileInfo> all = MapFiles.GetAllMapFileInfos(3, programPath);
                if (all.Count == 0)
                {
                    Console.Error.WriteLine("error: no scenario maps were found.");
                    return 3;
                }

                ScenarioSelectionDialog.CurrentMapFilter = MapSize.ZERO;

                PixelBuffer canvas = new(640, 480);
                canvas.Fill(0);
                Sprite display = new(canvas);
                display.DisableTransformLayer();

                ScenarioSelectionDialog.DrawDialog(assets, display, all, false, settings.GetCurrentMapInfo());

                File.WriteAllBytes(Path.Combine(outputDirectory, name), BmpWriter.EncodeIndexed(canvas, palette));
            }
        }
        finally
        {
            UiText.Current = previousText;
        }

        // Every map file of the game root (<root>/Maps, all extensions), sorted case-insensitively,
        // followed by the Maps::getAllMapFileInfos( 1..6 ) lists.
        StringBuilder text = new();
        text.Append("[maps]\n");
        string mapsDirectory = Path.Combine(gameRoot, "Maps");
        List<string> names = [];
        if (Directory.Exists(mapsDirectory))
        {
            foreach (string entry in Directory.EnumerateFiles(mapsDirectory))
            {
                names.Add(Path.GetFileName(entry));
            }
        }

        // Byte order (std::string::operator<), the same order the reference list uses.
        names.Sort(StringComparer.Ordinal);
        text.Append("count=").Append(names.Count).Append('\n');
        foreach (string mapName in names)
        {
            text.Append(mapName).Append('\n');
        }

        for (int humanPlayerCount = 1; humanPlayerCount <= 6; ++humanPlayerCount)
        {
            List<FileInfo> maps = MapFiles.GetAllMapFileInfos(humanPlayerCount, programPath);
            text.Append("[players=").Append(humanPlayerCount).Append("]\n");
            text.Append("count=").Append(maps.Count).Append('\n');
            foreach (FileInfo fi in maps)
            {
                text.Append(Path.GetFileName(fi.Filename)).Append('\t').Append(fi.Name).Append('\t').Append(fi.Description).Append('\t')
                    .Append(fi.Width).Append('\t').Append(fi.Height).Append('\t').Append(fi.Difficulty).Append('\t')
                    .Append(fi.KingdomColors).Append('\t').Append(fi.ColorsAvailableForHumans).Append('\t').Append(fi.ColorsAvailableForComp).Append('\t')
                    .Append(fi.ColorsOfRandomRaces).Append('\t').Append(fi.VictoryConditionType).Append('\t').Append(fi.CompAlsoWins ? 1 : 0).Append('\t')
                    .Append(fi.AllowNormalVictory ? 1 : 0).Append('\t').Append(fi.VictoryConditionParams[0]).Append('\t').Append(fi.VictoryConditionParams[1]).Append('\t')
                    .Append(fi.LossConditionType).Append('\t').Append(fi.LossConditionParams[0]).Append('\t').Append(fi.LossConditionParams[1]).Append('\t')
                    .Append(fi.StartWithHeroInFirstCastle ? 1 : 0).Append('\t').Append((int)fi.Version).Append('\n');
            }
        }

        File.WriteAllBytes(Path.Combine(outputDirectory, "scenario.txt"), Encoding.Latin1.GetBytes(text.ToString()));

        Console.WriteLine($"Wrote {variants.Length} BMP files to '{outputDirectory}'.");
        return 0;
    }
}
