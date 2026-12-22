using System.Globalization;
using System.Text;
using Tushonka.Cleaner.External;
using Tushonka.Cleaner.Server.External;
using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>외부 모드 목록과 한국어 문구.</summary>
public class ExternalModListTests
{
    [Fact]
    public void Built_in_list_has_the_three_mods_in_order()
    {
        Assert.Equal(["enginefixes", "ftfx", "fto"], ExternalMod.All.Select(m => m.Id));
        Assert.Equal(["com.odt.enginefixes", "com.rootdarkarchon.fuckthesefx", "com.rootdarkarchon.fucktheseoptics"], ExternalMod.All.SelectMany(m => m.Guids));
        Assert.All(ExternalMod.All, m =>
        {
            Assert.StartsWith("https://", m.Url);
            Assert.EndsWith(".cfg", m.ConfigFile);
            Assert.Equal(Path.GetFileName(m.ConfigFile), m.ConfigFile);
        });
    }

    [Fact]
    public void Same_guid_twice_is_an_error()
        => Assert.Throws<InvalidDataException>(() => ExternalMod.ParseList("""
            [{"id":"a","guids":["x.y"],"name":"A","author":"","url":"","configFile":"a.cfg","order":1},
             {"id":"b","guids":["X.Y"],"name":"B","author":"","url":"","configFile":"b.cfg","order":2}]
            """));

    [Fact]
    public void Texts_apply_only_to_the_exact_section_and_key()
    {
        var mod = ExternalMod.All[0];
        var texts = new ExternalTexts(new() { ["enginefixes|1. Core|Fast"] = ["빠르게", "설명"] });
        var known = Setting("1. Core", "Fast");
        var translated = texts.Apply(mod, known);
        Assert.Equal(("빠르게", "설명", "Fast"), (translated.Name, translated.Description, translated.Key));
        var renamed = Setting("1. Core", "Faster");
        Assert.Same(renamed, texts.Apply(mod, renamed));
        Assert.Same(known, texts.Apply(ExternalMod.All[1], known));
    }

    [Fact]
    public void Shipped_texts_belong_to_known_mods()
        => Assert.All(ExternalTexts.Korean.Keys, k => Assert.Contains(k.Split('|')[0], ExternalMod.All.Select(m => m.Id)));

    private static ExternalSetting Setting(string section, string key) => new() { Section = section, Key = key, Name = key, Description = "d", Kind = "bool", Value = "true", Default = "true" };
}

/// <summary>게임이 꺼졌을 때 원작의 .cfg를 읽고 한 줄만 고치기.</summary>
public class BepInExCfgTests
{
    // BepInEx가 실제로 쓰는 모양: 줄 끝은 \r\n이지만 여러 줄 설명 안쪽은 \n이다.
    internal const string Victim =
        "## Settings file was created by plugin Victim v1.0.0\r\n## Plugin GUID: local.tcvictim\r\n\r\n" +
        "[1. Main]\r\n\r\n" +
        "## First line = with equals\n## Second line, # hash\r\n# Setting type: Boolean\r\n# Default value: true\r\nFlag = true\r\n\r\n" +
        "# Setting type: Int32\r\n# Default value: 3\r\n# Acceptable value range: From 1 to 10\r\nCount = 4\r\n\r\n" +
        "# Setting type: Single\r\n# Default value: 0.5\r\n# Acceptable value range: From 0 to 1\r\nRatio = 0.75\r\n\r\n" +
        "[2. More]\r\n\r\n" +
        "# Setting type: String\r\n# Default value: one\r\n# Acceptable values: one, two, three\r\nName -> arrow = two\r\n\r\n" +
        "# Setting type: VictimMode\r\n# Default value: Slow\r\n# Acceptable values: Slow, Fast\r\nMode = Slow\r\n\r\n" +
        "# Setting type: LogLevel\r\n# Default value: Info\r\n# Acceptable values: None, Info, Debug\r\n# Multiple values can be set at the same time by separating them with , (e.g. Debug, Warning)\r\nLevels = Info, Debug\r\n\r\n" +
        "# Setting type: Color\r\n# Default value: FF0000FF\r\nTint = 00FF00FF\r\n\r\n" +
        "# Setting type: String\r\n# Default value: \r\nFlag = a=b, #c\r\n\r\n" +
        "# Setting type: String\r\n# Default value: \r\nEmpty = \r\n";

    private static ExternalSetting Find(string section, string key) => BepInExCfg.Parse(Victim).Single(s => s.Section == section && s.Key == key);

    [Fact]
    public void Reads_kinds_ranges_and_choices()
    {
        Assert.Equal(["Flag", "Count", "Ratio", "Name -> arrow", "Mode", "Levels", "Tint", "Flag", "Empty"], BepInExCfg.Parse(Victim).Select(s => s.Key));
        Assert.Equal(["bool", "int", "float", "list", "list", "text", "text", "text", "text"], BepInExCfg.Parse(Victim).Select(s => s.Kind));
        var count = Find("1. Main", "Count");
        Assert.Equal((1d, 10d, "4", "3"), (count.Min, count.Max, count.Value, count.Default));
        Assert.Equal((0d, 1d), (Find("1. Main", "Ratio").Min, Find("1. Main", "Ratio").Max));
        Assert.Equal(["one", "two", "three"], Find("2. More", "Name -> arrow").Options);
        Assert.Equal("First line = with equals\nSecond line, # hash", Find("1. Main", "Flag").Description);
        Assert.Equal("a=b, #c", Find("2. More", "Flag").Value);
        Assert.Equal("", Find("2. More", "Empty").Value);
    }

    [Fact]
    public void List_that_cannot_be_split_safely_becomes_text()
    {
        var cfg = "[a]\r\n# Setting type: String\r\n# Default value: x, y\r\n# Acceptable values: x, y, z\r\nPick = x, y\r\n";
        Assert.Equal("text", BepInExCfg.Parse(cfg).Single().Kind);
    }

    [Theory]
    [InlineData("1. Main", "Flag", "false", "Flag = true", "Flag = false")]
    [InlineData("2. More", "Flag", "x=1, #2", "Flag = a=b, #c", "Flag = x=1, #2")]
    [InlineData("2. More", "Name -> arrow", "three", "Name -> arrow = two", "Name -> arrow = three")]
    [InlineData("2. More", "Empty", "now", "Empty = \r\n", "Empty = now\r\n")]
    public void Replace_changes_one_line_and_nothing_else(string section, string key, string value, string before, string after)
        => Assert.Equal(Victim.Replace(before, after), BepInExCfg.Replace(Victim, section, key, value));

    [Fact]
    public void Replace_refuses_unknown_settings()
    {
        Assert.Throws<KeyNotFoundException>(() => BepInExCfg.Replace(Victim, "1. Main", "Tint", "x"));
        Assert.Throws<KeyNotFoundException>(() => BepInExCfg.Replace(Victim, "9", "Flag", "x"));
    }

    [Fact]
    public void Normalize_clamps_and_refuses()
    {
        Assert.Equal("10", Find("1. Main", "Count").Normalize("99"));
        Assert.Equal("1", Find("1. Main", "Count").Normalize("-5"));
        Assert.Equal("true", Find("1. Main", "Flag").Normalize("True"));
        Assert.Throws<FormatException>(() => Find("1. Main", "Count").Normalize("abc"));
        Assert.Throws<FormatException>(() => Find("1. Main", "Ratio").Normalize("NaN"));
        Assert.Throws<FormatException>(() => Find("2. More", "Mode").Normalize("Medium"));
        Assert.Throws<FormatException>(() => Find("2. More", "Tint").Normalize("a\r\n[9]\r\nx = 1"));
    }

    [Fact]
    public void Decimal_point_does_not_follow_the_windows_language()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal((0d, 1d), (Find("1. Main", "Ratio").Min, Find("1. Main", "Ratio").Max));
            Assert.Equal("0.25", Find("1. Main", "Ratio").Normalize("0.25"));
            Assert.Throws<FormatException>(() => Find("1. Main", "Ratio").Normalize("0,25"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}

/// <summary>설치 여부와 저장. 폴더는 시험마다 새로 만든다.</summary>
public sealed class ExternalModFilesTests : IDisposable
{
    private const string Guid = "com.zzap.tushonka.cleaner"; // 실제로 BepInEx 표시가 든 DLL이 우리 클라이언트뿐이라 이것으로 시험한다
    private static readonly ExternalMod Mod = new() { Id = "self", Guids = [Guid], Name = "Self", ConfigFile = "self.cfg" };
    private static string ClientDll => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
        "src", "Tushonka.Cleaner.Client", "bin", "Release", "Tushonka.Cleaner.dll"));

    private readonly string _root = Directory.CreateTempSubdirectory("tc-external-").FullName;
    private string Plugins => Path.Combine(_root, "plugins");
    private string Config => Path.Combine(_root, "config");
    private string Snapshots => Path.Combine(_root, "RamCleaner", "external");
    private ExternalModFiles Files => new(_root, [Mod]);

    public ExternalModFilesTests()
    {
        Directory.CreateDirectory(Plugins);
        Directory.CreateDirectory(Config);
    }

    public void Dispose() => Directory.Delete(_root, true);

    private void Install()
    {
        Directory.CreateDirectory(Path.Combine(Plugins, "Self"));
        File.Copy(ClientDll, Path.Combine(Plugins, "Self", "Self.dll"));
    }

    private void WriteConfig() => File.WriteAllText(Path.Combine(Config, "self.cfg"), BepInExCfgTests.Victim, new UTF8Encoding(false));

    [Fact]
    public void Leftover_config_without_the_mod_is_not_installed()
    {
        WriteConfig();
        File.WriteAllText(Path.Combine(Plugins, "broken.dll"), "not a dll");
        var report = Files.Read().Single();
        Assert.Equal(ExternalState.NotInstalled, report.State);
        Assert.Empty(report.Settings);
        Assert.Throws<FormatException>(() => Files.Write("self", "1. Main", "Flag", "false"));
        Assert.Equal(BepInExCfgTests.Victim, File.ReadAllText(Path.Combine(Config, "self.cfg")));
    }

    [Fact]
    public void Installed_but_never_started_has_no_settings()
    {
        Install();
        var report = Files.Read().Single();
        Assert.Equal(ExternalState.Offline, report.State);
        Assert.Empty(report.Settings);
        Assert.Equal("2.0.0", report.Version);
        Assert.Throws<FormatException>(() => Files.Write("self", "1. Main", "Flag", "false"));
    }

    [Fact]
    public void Writes_one_line_and_keeps_the_first_backup()
    {
        Install();
        WriteConfig();
        Assert.Equal(9, Files.Read().Single().Settings.Count);
        Assert.Equal("10", Files.Write("self", "1. Main", "Count", "99"));
        Assert.Equal("false", Files.Write("self", "1. Main", "Flag", "false"));
        Assert.Equal(BepInExCfgTests.Victim.Replace("Count = 4", "Count = 10").Replace("Flag = true", "Flag = false"), File.ReadAllText(Path.Combine(Config, "self.cfg")));
        Assert.Equal(BepInExCfgTests.Victim, File.ReadAllText(Path.Combine(Config, "self.cfg.tushonka-bak")));
        Assert.Equal(2, Directory.GetFiles(Config).Length);
    }

    [Fact]
    public void Refuses_unknown_mods_and_settings()
    {
        Install();
        WriteConfig();
        Assert.Throws<FormatException>(() => Files.Write("other", "1. Main", "Flag", "false"));
        Assert.Throws<FormatException>(() => Files.Write("self", "1. Main", "Nope", "false"));
        Assert.False(File.Exists(Path.Combine(Config, "self.cfg.tushonka-bak")));
    }

    [Fact]
    public void Snapshot_of_the_same_version_hides_and_locks()
    {
        Install();
        WriteConfig();
        Directory.CreateDirectory(Snapshots);
        void Save(string version) => File.WriteAllText(Path.Combine(Snapshots, "self.json"), new ExternalSnapshot
        {
            Version = version,
            Settings =
            [
                new() { Section = "1. Main", Key = "Count", Name = "How many", Kind = "int", Value = "1", Default = "3", Min = 1, Max = 10, Advanced = true },
                new() { Section = "2. More", Key = "Tint", Name = "Tint", Kind = "text", Value = "x", Default = "y", F12Only = true },
            ],
        }.ToJson());

        Save("2.0.0");
        var settings = Files.Read().Single().Settings;
        Assert.Equal(["Count", "Tint"], settings.Select(s => s.Key)); // 목록에 없는 것은 원작이 숨긴 항목
        Assert.Equal(("How many", "4", true), (settings[0].Name, settings[0].Value, settings[0].Advanced)); // 값은 파일 것
        Assert.Throws<FormatException>(() => Files.Write("self", "2. More", "Tint", "x"));

        Save("1.9.0"); // 원작을 올린 뒤 게임을 아직 안 켬: 파일에 있는 새 항목도 보여 준다
        Assert.Equal(9, Files.Read().Single().Settings.Count);
    }
}
