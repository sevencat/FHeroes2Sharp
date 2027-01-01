using System.Diagnostics;

namespace FHeroes2.Assets.Tests;

/// <summary>
/// Runs the C++ reference exporter built from the fheroes2 sources
/// (tools/reference/fh2_reference.cpp) so the ports can be compared with the original engine.
/// The exporter is built by tools/scripts/BuildReferenceTool.ps1 into tools-output/reference and
/// is not checked in; tests that need it return early when it is missing.
/// </summary>
internal static class ReferenceExporter
{
    /// <summary>Returns the full path of the exporter or <see langword="null"/> when it is not built.</summary>
    public static string? Find()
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

    /// <summary>Runs the exporter and returns its standard output lines.</summary>
    public static List<string> Capture(string exporter, string[] arguments)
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

        process.Start();
        string output = process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimEnd('\r'))
            .ToList();
    }

    /// <summary>Runs the exporter with <paramref name="arguments"/> and waits for it to finish.</summary>
    /// <returns><see langword="true"/> when the exporter exited with code 0.</returns>
    public static bool Run(string exporter, string[] arguments)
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
