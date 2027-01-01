using FHeroes2.Core.Localization;

namespace FHeroes2.AssetProbe;

/// <summary>
/// Command line inspector for the original game archives (list / info / extract / sprites / tiles /
/// cursor / compare / mo). The subcommands are ported together with the asset layer (M0.4); this
/// placeholder keeps the tool buildable from the first commit.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "mo")
        {
            // Compiles a gettext PO catalog into a MO binary:
            // FHeroes2.AssetProbe mo <source.po> <output.mo>
            MoWriter.CompileFile(args[1], args[2]);
            return 0;
        }

        return 0;
    }
}
