using FHeroes2.Assets;
using FHeroes2.Assets.Icn;
using FHeroes2.Core.Imaging;
using FHeroes2.UI.Dialogs;
using System.Diagnostics;

namespace FHeroes2.UI.Tests;

/// <summary>
/// M2.5 acceptance: the four <c>MessageBox</c> cases of <c>fh2_reference dialog</c>
/// (tools/reference/fh2_reference.cpp, <c>dialogCases</c>) must be byte for byte identical to the
/// C# <see cref="MessageBox"/>. The reference drives the fheroes2 dialog widgets themselves
/// (ui_text.cpp, ui_font.cpp, ui_button.cpp, dialog_box.cpp).
/// </summary>
public sealed class MessageBoxReferenceTests
{
    private const int CanvasWidth = 640;
    private const int CanvasHeight = 480;

    // Must stay in sync with dialogCases of fh2_reference.cpp.
    private static readonly (string Name, string Header, string Body, int Buttons)[] Cases =
    [
        ("01-dialog-ok.bmp", "Message", "Hello", MessageBox.Ok),
        ("02-dialog-yes-no.bmp", "", "Are you sure?", MessageBox.Yes | MessageBox.No),
        ("03-dialog-long.bmp", "Notice", "This is a long message that should wrap across several lines of the dialog body text.", MessageBox.Ok),
        ("04-dialog-empty.bmp", "", "", MessageBox.Ok),
    ];

    [Fact]
    public void MessageBox_Cases_MatchTheReferenceExporter()
    {
        string? reference = FindReferenceExporter();
        string? archive = FindArchive();
        if (reference is null || archive is null)
        {
            return;
        }

        string outputDirectory = Path.Combine(Path.GetTempPath(), $"fh2-dialog-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);
        try
        {
            if (!RunReference(reference, ["dialog", archive, outputDirectory]))
            {
                return;
            }

            using AssetBundle? bundle = AssetBundle.OpenFromArchive(archive);
            Assert.NotNull(bundle);
            IcnAssets assets = new(bundle!);

            foreach ((string name, string header, string body, int buttons) in Cases)
            {
                byte[] referencePixels = ReadBmpPixels(File.ReadAllBytes(Path.Combine(outputDirectory, name)));
                byte[] actualPixels = RenderCase(assets, header, body, buttons);
                Assert.Equal(referencePixels.Length, actualPixels.Length);
                Assert.Equal(referencePixels, actualPixels);
            }
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    /// <summary>
    /// Mirrors <c>exportDialog</c> of fh2_reference.cpp: the canvas is tiled with STONEBAK, then
    /// MessageBox.Draw draws the frame, the header/body and the buttons.
    /// </summary>
    private static byte[] RenderCase(IcnAssets assets, string header, string body, int buttons)
    {
        PixelBuffer canvas = new(CanvasWidth, CanvasHeight);
        Sprite output = new(canvas);
        output.DisableTransformLayer();

        Sprite stone = assets.GetImage(IcnFiles.StoneBak, 0);
        for (int y = 0; y < CanvasHeight; y += stone.Height)
        {
            for (int x = 0; x < CanvasWidth; x += stone.Width)
            {
                ImageOps.Copy(stone, 0, 0, output, x, y, Math.Min(stone.Width, CanvasWidth - x), Math.Min(stone.Height, CanvasHeight - y));
            }
        }

        MessageBox.Draw(assets, output, header, body, buttons);
        return canvas.Pixels[..(CanvasWidth * CanvasHeight)];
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
