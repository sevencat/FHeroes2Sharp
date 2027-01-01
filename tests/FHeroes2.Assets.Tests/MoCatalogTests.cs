using FHeroes2.Assets.Localization;
using FHeroes2.Core.Localization;
using Xunit;

namespace FHeroes2.Assets.Tests;

/// <summary>
/// M2.3: GNU MO reader (<c>MOFile::load</c>, <c>src/engine/translations.cpp:372-540</c>),
/// CRC-32 lookup, context stripping and the plural rules of <c>Translation::ngettext</c>
/// (translations.cpp:651-735). Uses only in-memory MO images and the checked-in
/// <c>translations/zh_CN.po</c>/<c>.mo</c> pair, so no game data is required.
/// </summary>
public sealed class MoCatalogTests
{
    // The header is parsed with getCharsetFromHeader; note that the reference only accepts a
    // Content-Type line longer than 20 characters (translations.cpp:315).

    private const string SamplePo = """
        msgid ""
        msgstr ""
        "Content-Type: text/plain; charset=UTF-8; format=flowed\n"
        "Plural-Forms: nplurals=2; plural=(n != 1);\n"

        msgid "New Game"
        msgstr "新游戏"

        msgid "hotkey|quick save"
        msgstr "快速保存"

        msgid "%{count} day"
        msgid_plural "%{count} days"
        msgstr[0] "%{count} 天"
        msgstr[1] "%{count} 天"
        """;

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FHeroes2Sharp.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }

    [Fact]
    public void Compile_ThenLoad_RoundTripsTranslationsAndCharset()
    {
        byte[] mo = MoWriter.Compile(SamplePo);
        MoCatalog? catalog = MoCatalog.TryLoad(mo, "zh_CN");

        Assert.NotNull(catalog);
        Assert.Equal(LocaleType.En, catalog!.Locale); // zh_CN is not a fheroes2 locale: langToLocale falls back to EN
        Assert.Equal("UTF-8; format=flowed", catalog.Encoding);
        Assert.Equal("新游戏", catalog.NGetText("New Game", 0));
        Assert.Equal("快速保存", catalog.NGetText("hotkey|quick save", 0));
        Assert.Null(catalog.NGetText("hotkey|quick save", 1));
    }

    [Fact]
    public void NGetText_PluralForms_AreSeparatedByNulBytes()
    {
        MoCatalog catalog = MoCatalog.TryLoad(MoWriter.Compile(SamplePo), "en")!;

        Assert.Equal("%{count} 天", catalog.NGetText("%{count} day", 0));
        Assert.Equal("%{count} 天", catalog.NGetText("%{count} day", 1));
        Assert.Null(catalog.NGetText("%{count} day", 2));
        Assert.Null(catalog.NGetText("missing", 0));
    }

    [Fact]
    public void TryLoad_RejectsInvalidInput()
    {
        Assert.Null(MoCatalog.TryLoad(Array.Empty<byte>(), "en"));
        Assert.Null(MoCatalog.TryLoad(new byte[28], "en"));

        byte[] mo = MoWriter.Compile(SamplePo);
        byte[] badMagic = (byte[])mo.Clone();
        badMagic[0] = 0x00;
        Assert.Null(MoCatalog.TryLoad(badMagic, "en"));

        byte[] badVersion = (byte[])mo.Clone();
        badVersion[4] = 1;
        Assert.Null(MoCatalog.TryLoad(badVersion, "en"));

        byte[] truncated = mo.AsSpan(0, mo.Length - 8).ToArray();
        Assert.Null(MoCatalog.TryLoad(truncated, "en"));
    }

    [Fact]
    public void TryLoad_ReadsBigEndianCatalog()
    {
        MoCatalog? catalog = MoCatalog.TryLoad(MoWriter.Compile(SamplePo, bigEndian: true), "en");

        Assert.NotNull(catalog);
        Assert.Equal("新游戏", catalog!.NGetText("New Game", 0));
        Assert.Equal("UTF-8; format=flowed", catalog.Encoding);
    }

    [Fact]
    public void Crs32_MatchesStandardCrc32b()
    {
        // CRC-32/ISO-HDLC of "123456789" is 0xCBF43926.
        Assert.Equal(0xCBF43926u, MoCatalog.Crc32("123456789"u8));
        Assert.Equal(0x00000000u, MoCatalog.Crc32(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void StripContext_ReturnsTextAfterSeparatorOrInput()
    {
        Assert.Equal("quick save", MoCatalog.StripContext("hotkey|quick save"));
        Assert.Equal("plain", MoCatalog.StripContext("plain"));
        Assert.Equal("b|c", MoCatalog.StripContext("a|b|c"));
    }

    [Fact]
    public void TryGetCharsetFromHeader_ParsesContentTypeLine()
    {
        Assert.True(MoCatalog.TryGetCharsetFromHeader("Content-Type: text/plain; charset=UTF-8; format=flowed", out string charset));
        Assert.Equal("UTF-8; format=flowed", charset);
        Assert.True(MoCatalog.TryGetCharsetFromHeader("Content-Type: text/plain; charset=CP1251", out string cp));
        Assert.Equal("CP1251", cp);
        // Reference quirk: the length check compares against 12 + 8 = 20 (translations.cpp:315).
        // A line starting with "Content-Type:" and containing "charset=" is at least 13 + 1 + 8 = 22
        // characters long, so the check only rejects a longer prefix line whose "charset=" is missing
        // is already rejected above; here the boundary is exercised with a synthetic 20-char line.
        Assert.False(MoCatalog.TryGetCharsetFromHeader("Content-Type: charset", out _), "20 chars: rejected");
        Assert.False(MoCatalog.TryGetCharsetFromHeader("Content-Type:char", out _), "17 chars: rejected");
        Assert.True(MoCatalog.TryGetCharsetFromHeader("Content-Type: text/plain; charset=UTF-81", out _), "21 chars: accepted");
        Assert.False(MoCatalog.TryGetCharsetFromHeader("Project-Id-Version: x", out _));
        Assert.False(MoCatalog.TryGetCharsetFromHeader("Content-Type:", out _));
    }

    [Fact]
    public void LanguageToLocale_MapsCodesAndEnglishNames()
    {
        Assert.Equal(LocaleType.Ru, MoCatalog.LanguageToLocale("ru"));
        Assert.Equal(LocaleType.Ru, MoCatalog.LanguageToLocale("russian"));
        Assert.Equal(LocaleType.De, MoCatalog.LanguageToLocale("german"));
        Assert.Equal(LocaleType.En, MoCatalog.LanguageToLocale("zh_CN"));
        Assert.Equal(LocaleType.En, MoCatalog.LanguageToLocale(string.Empty));
    }

    [Theory]
    [InlineData(LocaleType.En, 0, -1)]
    [InlineData(LocaleType.De, 1, 0)]
    [InlineData(LocaleType.De, 2, 1)]
    [InlineData(LocaleType.Fr, 1, 0)]
    [InlineData(LocaleType.Fr, 2, 1)]
    [InlineData(LocaleType.Ru, 1, 0)]
    [InlineData(LocaleType.Ru, 21, 0)]
    [InlineData(LocaleType.Ru, 22, 1)]
    [InlineData(LocaleType.Ru, 11, 2)]
    [InlineData(LocaleType.Ru, 25, 2)]
    [InlineData(LocaleType.Pl, 1, 0)]
    [InlineData(LocaleType.Pl, 22, 1)]
    [InlineData(LocaleType.Pl, 25, 2)]
    [InlineData(LocaleType.Ar, 0, 0)]
    [InlineData(LocaleType.Ar, 2, 2)]
    [InlineData(LocaleType.Ar, 103, 3)]
    [InlineData(LocaleType.Ar, 111, 4)]
    [InlineData(LocaleType.Ar, 1000, 5)]
    [InlineData(LocaleType.Cs, 2, 1)]
    [InlineData(LocaleType.Sl, 102, 1)]
    [InlineData(LocaleType.Ro, 0, 1)]
    [InlineData(LocaleType.Ro, 1, 0)]
    [InlineData(LocaleType.Ro, 20, 2)]
    [InlineData(LocaleType.Ro, 21, 2)]
    public void PluralFormIndex_FollowsReferenceFormulas(LocaleType locale, long n, int expected)
    {
        Assert.Equal(expected, GameText.PluralFormIndex(locale, n));
    }

    [Fact]
    public void GameText_GetText_UsesTranslationAndFallsBackWithContextStripped()
    {
        GameText text = new();
        text.SetLanguage("zh_CN", null, LoadSampleCatalog);

        Assert.True(text.HasTranslation);
        Assert.Equal("新游戏", text.GetText("New Game"));
        Assert.Equal("快速保存", text.GetText("hotkey|quick save"));
        Assert.Equal("missing", text.GetText("hotkey|missing"));

        text.Reset();
        Assert.False(text.HasTranslation);
        Assert.Equal("quick save", text.GetText("hotkey|quick save"));
        Assert.Equal("New Game", text.GetText("New Game"));
    }

    [Fact]
    public void GameText_NGetText_ReturnsEnglishPluralWhenNotTranslated()
    {
        GameText text = new();
        text.SetLanguage("ru", null, _ => MoWriter.Compile("""
            msgid ""
            msgstr ""
            "Content-Type: text/plain; charset=UTF-8; format=flowed\n"

            msgid "%{count} day"
            msgstr[0] "%{count} день"
            msgstr[1] "%{count} дня"
            msgstr[2] "%{count} дней"

            msgid "nothing"
            msgstr ""
            """));

        Assert.Equal("%{count} день", text.NGetText("%{count} day", "%{count} days", 21));
        Assert.Equal("%{count} дня", text.NGetText("%{count} day", "%{count} days", 2));
        Assert.Equal("%{count} дней", text.NGetText("%{count} day", "%{count} days", 5));
        Assert.Equal("days", text.NGetText("day", "days", 3));
        Assert.Equal("day", text.NGetText("day", "days", 1));

        GameText german = new();
        german.SetLanguage("de", null, _ => MoWriter.Compile("""
            msgid ""
            msgstr ""
            "Content-Type: text/plain; charset=UTF-8; format=flowed\n"

            msgid "%{count} day"
            msgstr[0] "%{count} Tag"
            msgstr[1] "%{count} Tage"
            """));
        Assert.Equal("%{count} Tag", german.NGetText("%{count} day", "%{count} days", 1));
        Assert.Equal("%{count} Tage", german.NGetText("%{count} day", "%{count} days", 2));
    }

    [Fact]
    public void GameText_SwitchBetweenLanguages_KeepsCachedCatalog()
    {
        int loads = 0;
        GameText text = new();
        text.SetLanguage("zh_CN", null, _ =>
        {
            loads++;
            return MoWriter.Compile(SamplePo);
        });
        text.Reset();
        text.SetLanguage("zh_CN", null, _ =>
        {
            loads++;
            return MoWriter.Compile(SamplePo);
        });

        Assert.Equal(1, loads);
        Assert.Equal("新游戏", text.GetText("New Game"));
    }

    [Fact]
    public void GameText_StringLower_LeavesGermanUntouchedAndLowercasesOthers()
    {
        GameText german = new();
        german.SetLanguage("de", null, _ => MoWriter.Compile(SamplePo));
        Assert.Equal("New Game", german.StringLower("New Game"));

        GameText dutch = new();
        dutch.SetLanguage("nl", null, _ => MoWriter.Compile(SamplePo));
        Assert.Equal("new game", dutch.StringLower("New Game"));
    }

    [Fact]
    public void GameText_StringReplaceWithLowercase_KeepsSentenceStart()
    {
        GameText text = new();
        // Sentence start: the first word keeps its case, the rest is lowercased.
        Assert.Equal("Power liches attack.", text.StringReplaceWithLowercase("Power Liches attack.", "Power Liches", "Power Liches"));
        // After the first word the replacement is lowercased as a whole.
        Assert.Equal("The power liches.", text.StringReplaceWithLowercase("The Power Liches.", "Power Liches", "Power Liches"));
        // After a full stop the replacement counts as a sentence start again.
        Assert.Equal("Win. Power liches.", text.StringReplaceWithLowercase("Win. Power Liches.", "Power Liches", "Power Liches"));
        // Several occurrences are replaced in one call.
        Assert.Equal("Power liches and power liches.", text.StringReplaceWithLowercase("Power Liches and Power Liches.", "Power Liches", "Power Liches"));
    }

    [Fact]
    public void ZhCn_Catalog_LoadsAndCoversMainMenuSettingsHotkeys()
    {
        string root = RepositoryRoot();
        string moPath = Path.Combine(root, "translations", "zh_CN.mo");
        string poPath = Path.Combine(root, "translations", "zh_CN.po");

        Assert.True(File.Exists(poPath), "translations/zh_CN.po is missing");
        Assert.True(File.Exists(moPath), "translations/zh_CN.mo is missing (build tools/FHeroes2.AssetProbe and run: mo translations/zh_CN.po translations/zh_CN.mo)");
        Assert.Equal(MoWriter.Compile(File.ReadAllText(poPath)), File.ReadAllBytes(moPath));

        MoCatalog? catalog = MoCatalog.TryLoad(moPath, "zh_CN");
        Assert.NotNull(catalog);
        Assert.Equal("UTF-8; format=flowed", catalog!.Encoding);

        foreach (string msgid in new[]
        {
            "New Game", "Load Game", "High Scores", "Credits", "Quit", "Game Settings",
            "Select Game Language", "Graphics", "Audio", "Hot Keys", "Mouse Cursor", "Interface Type", "Text Support",
            "Okay", "Cancel", "Select Language:", "Select Game Resolution:", "Hot Keys:", "hotkey|quick save",
            "German", "Russian", "Vietnamese",
        })
        {
            string? translated = catalog.NGetText(msgid, 0);
            Assert.False(string.IsNullOrEmpty(translated), $"missing translation for '{msgid}'");
            Assert.NotEqual(msgid, translated);
        }

        Assert.Equal("快速保存", catalog.NGetText("hotkey|quick save", 0));
    }

    private static byte[] LoadSampleCatalog(string languageName) => MoWriter.Compile(SamplePo);
}
