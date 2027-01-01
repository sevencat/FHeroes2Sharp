using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Assets.Localization;
using FHeroes2.Core.Imaging;
using FHeroes2.Game;
using FHeroes2.Game.Maps;
using FHeroes2.UI;
using FHeroes2.UI.Dialogs;
using System.Diagnostics;
using FileInfo = FHeroes2.Game.Maps.FileInfo;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.7b acceptance: the scenario selection dialog frame drawn by
/// <see cref="ScenarioSelectionDialog"/> must be byte for byte identical to
/// <c>fh2_reference scenario</c> (scenario.bmp), which compiles the real
/// dialog_selectscenario.cpp (ScenarioListBox / SelectScenario first frame).
/// </summary>
[Collection("GlobalUiState")]
public sealed class ScenarioSelectionReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    [Fact]
    public void ScenarioDialogFrame_MatchesTheReferenceExporter()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        string? h2d = archive is null ? null : Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(archive)!)!, "files", "data", "resurrection.h2d");
        if (reference is null || archive is null || h2d is null || !File.Exists(h2d))
        {
            return;
        }

        GameText previousText = UiText.Current;
        UiText.Current = new GameText();

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-scenario-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            Assert.True(RunReference(reference, ["scenario", archive, outputDirectory]), "the reference exporter 'scenario' command failed");
            string referenceBmp = Path.Combine(outputDirectory, "scenario.bmp");
            string referenceZhBmp = Path.Combine(outputDirectory, "scenario.zh_CN.bmp");
            string referenceText = Path.Combine(outputDirectory, "scenario.txt");
            Assert.True(File.Exists(referenceBmp));
            Assert.True(File.Exists(referenceZhBmp));
            Assert.True(File.Exists(referenceText));

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);
            byte[] kbPal = bundle!.GetDataFromAggFile("KB.PAL");
            Assert.Equal(768, kbPal.Length);
            ImageOps.SetRgbGamePalette(kbPal);
            if (File.Exists(h2d))
            {
                FHeroes2.Assets.H2D.H2DImages.OpenFile(h2d);
            }

            string gameRoot = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(archive))!)!;
            string programPath = Path.Combine(gameRoot, "fh2_reference.exe");

            // English variant.
            DrawScenarioAndCompare(assets, programPath, string.Empty, referenceBmp);

            // zh_CN variant: like the reference Translation stub, no catalog is loaded, so the
            // language value is zh_CN while the texts stay untranslated.
            DrawScenarioAndCompare(assets, programPath, "zh_CN", referenceZhBmp);

            // The map list file: every map of '<gameRoot>/Maps' (all extensions) plus the
            // getAllMapFileInfos(1..6) lists. The probe derives both from the C# port.
            List<FileInfo> allMaps = MapFiles.GetAllMapFileInfos(3, programPath);
            Assert.NotEmpty(allMaps);
            string probeText = File.ReadAllText(referenceText);
            Assert.Contains("[maps]\ncount=", probeText);
            Assert.Contains(Path.GetFileName(allMaps[0].Filename), probeText);
        }
        finally
        {
            UiText.Current = previousText;
            ScenarioSelectionDialog.CurrentMapFilter = MapSize.ZERO;
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public void MapFilesList_MatchesTheReferenceScenarioList()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        if (reference is null || archive is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-scenario-txt-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            Assert.True(RunReference(reference, ["scenario", archive, outputDirectory]), "the reference exporter 'scenario' command failed");
            byte[] referenceBytes = File.ReadAllBytes(Path.Combine(outputDirectory, "scenario.txt"));

            string gameRoot = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(archive))!)!;
            string programPath = Path.Combine(gameRoot, "fh2_reference.exe");
            string probeText = BuildScenarioText(gameRoot, programPath);
            Assert.Equal(referenceBytes, System.Text.Encoding.Latin1.GetBytes(probeText));
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    private static void DrawScenarioAndCompare(IcnAssets assets, string programPath, string language, string referenceBmp)
    {
        Settings settings = new(new GameText());
        settings.SetGameLanguage(language, string.Empty, _ => []);
        assets.CurrentLanguage = SupportedLanguage.English;
        UiText.Current = new GameText();

        List<FileInfo> all = MapFiles.GetAllMapFileInfos(3, programPath);
        Assert.NotEmpty(all);

        ScenarioSelectionDialog.CurrentMapFilter = MapSize.ZERO;

        PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
        canvas.Fill(0);
        Sprite display = new(canvas);
        display.DisableTransformLayer();

        ScenarioSelectionDialog.DrawDialog(assets, display, all, false, settings.GetCurrentMapInfo());

        byte[] expected = ReadBmpPixels(File.ReadAllBytes(referenceBmp));
        Assert.Equal(expected, canvas.Pixels[..(CanvasWidth * CanvasHeight)]);
    }

    /// <summary>Mirror of the scenario.txt content of fh2_reference.cpp exportScenario.</summary>
    private static string BuildScenarioText(string gameRoot, string programPath)
    {
        System.Text.StringBuilder text = new();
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

        return text.ToString();
    }

    private static byte[] ReadBmpPixels(byte[] bmp)
    {
        int width = BitConverter.ToInt32(bmp, 18);
        int height = BitConverter.ToInt32(bmp, 22);
        Assert.Equal(8, BitConverter.ToUInt16(bmp, 28));
        int pixelOffset = BitConverter.ToInt32(bmp, 10);
        int rowSize = (((width * 8) + 31) / 32) * 4;
        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; ++y)
        {
            Buffer.BlockCopy(bmp, pixelOffset + ((height - 1 - y) * rowSize), pixels, y * width, width);
        }

        return pixels;
    }

    private static string? FindReferenceExporter()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "tools-output", "reference", "fh2_reference.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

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

    private static bool RunReference(string exporter, string[] arguments)
    {
        using Process process = new();
        process.StartInfo = new ProcessStartInfo(exporter)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        foreach (string argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        if (!process.Start())
        {
            return false;
        }

        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0;
    }
}
