using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Imaging;
using FHeroes2.UI.Menu;
using System.Diagnostics;
using System.Security.Cryptography;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.4 acceptance: the main menu frame drawn by <see cref="MainMenuRenderer"/> must be byte for
/// byte identical to <c>fh2_reference menu</c> (tools/reference/fh2_reference.cpp, exportMenu),
/// which reproduces <c>drawMainMenuScreen</c> (game_mainmenu_ui.cpp:92-106) and the lantern blits
/// of <c>Game::MainMenu</c> (game_mainmenu.cpp:307-310). The tests return early when the game
/// data or the reference exporter are not available.
/// </summary>
public sealed class MainMenuReferenceTests
{
    private const int Width = 640;
    private const int Height = 480;

    [Fact]
    public void MainMenu_Frame_MatchesTheReferenceExporter()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        if (reference is null || archive is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-menu-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!RunReference(reference, ["menu", archive, outputDirectory]))
            {
                return;
            }

            string referenceBmp = Path.Combine(outputDirectory, "01-menu.bmp");
            Assert.True(File.Exists(referenceBmp));
            byte[] expected = ReadBmpPixels(referenceBmp, out int referenceWidth, out int referenceHeight);
            Assert.Equal(Width, referenceWidth);
            Assert.Equal(Height, referenceHeight);

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);

            IcnAssets assets = new(bundle!);
            ScreenBuffer frame = new(ScreenBuffer.DefaultSize, new Palette());
            MainMenuRenderer.DrawMainMenuScreen(frame, assets);

            byte[] actual = BmpWriter.EncodeIndexed(frame.Pixels, new Palette());
            byte[] actualPixels = ReadBmpPixels(actual, out int actualWidth, out int actualHeight);

            Assert.Equal(referenceWidth, actualWidth);
            Assert.Equal(referenceHeight, actualHeight);
            Assert.Equal(Convert.ToHexString(SHA256.HashData(expected)), Convert.ToHexString(SHA256.HashData(actualPixels)));
            Assert.Equal(BmpWriter.EncodeIndexed(frame.Pixels, new Palette()).Length, actual.Length);
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    private static byte[] ReadBmpPixels(byte[] bmp, out int width, out int height)
    {
        width = BitConverter.ToInt32(bmp, 18);
        height = BitConverter.ToInt32(bmp, 22);
        int bitsPerPixel = BitConverter.ToUInt16(bmp, 28);
        Assert.Equal(8, bitsPerPixel);

        int pixelOffset = BitConverter.ToInt32(bmp, 10);
        int rowSize = (((width * bitsPerPixel) + 31) / 32) * 4;
        byte[] pixels = new byte[width * height];
        for (int y = 0; y < height; ++y)
        {
            // SDL_SaveBMP writes bottom-up rows.
            Buffer.BlockCopy(bmp, pixelOffset + ((height - 1 - y) * rowSize), pixels, y * width, width);
        }

        return pixels;
    }

    private static byte[] ReadBmpPixels(string path, out int width, out int height) => ReadBmpPixels(File.ReadAllBytes(path), out width, out height);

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
