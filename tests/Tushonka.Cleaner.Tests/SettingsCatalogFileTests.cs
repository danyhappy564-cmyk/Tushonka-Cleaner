using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>
/// 빌드에 들어가는 설정 목록은 게임을 켜기 전 설정 페이지가 씁니다. 게임이 저장한 파일을 복사해 넣으므로,
/// 버전을 올리거나 설정을 바꾼 뒤 복사를 잊으면 여기서 실패합니다.
/// </summary>
public class SettingsCatalogFileTests
{
    private static string Repo => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static JsonElement Read()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, "src", "Tushonka.Cleaner.Server", "MemoryWeb", "settings-catalog.json")));
        return doc.RootElement.Clone();
    }

    [Fact]
    public void Version_matches_the_mod()
    {
        var props = File.ReadAllText(Path.Combine(Repo, "Directory.Build.props"));
        var version = Regex.Match(props, @"<Version>([^<]+)</Version>").Groups[1].Value;
        Assert.Equal(version, Read().GetProperty("version").GetString());
    }

    [Fact]
    public void Holds_current_and_no_removed_settings()
    {
        var ids = Read().GetProperty("entries").EnumerateArray()
            .Select(e => e.GetProperty("key").GetString()!).ToList();
        Assert.Contains("0. Mode|Preset", ids);
        Assert.Contains("S9 FastCompression|Level", ids);
        Assert.DoesNotContain(ids, id => id.StartsWith("2. Working set", StringComparison.Ordinal));
        Assert.DoesNotContain("4. Assets|Auto in raid", ids);
    }

    [Fact]
    public void Automatic_cleanup_and_grass_are_off_by_default()
    {
        var defaults = Read().GetProperty("entries").EnumerateArray()
            .ToDictionary(e => e.GetProperty("key").GetString()!, e => e.GetProperty("def").GetString());
        Assert.Equal("false", defaults["1. Auto GC|Enabled"]);
        Assert.Equal("false", defaults["20. Grass|Hide grass"]);
    }

    /// <summary>화면이 거의 같은 기능이라 처음부터 켜져 있고, 설정 페이지에서 끌 수 있어야 합니다.</summary>
    [Fact]
    public void Lighter_drawing_is_on_by_default_and_listed()
    {
        var defaults = Read().GetProperty("entries").EnumerateArray()
            .ToDictionary(e => e.GetProperty("key").GetString()!, e => e.GetProperty("def").GetString());
        var page = File.ReadAllText(Path.Combine(Repo, "src", "Tushonka.Cleaner.Client", "Web", "settings.js"));
        foreach (var key in new[] { "21. Lighter drawing|Half-size glow", "21. Lighter drawing|Group by material", "21. Lighter drawing|Skip unlit lights" })
        {
            Assert.Equal("true", defaults[key]);
            Assert.Contains("'" + key + "'", page);
        }
    }

    /// <summary>모드 이름은 설정 파일에 그대로 저장되므로, 게임·서버·설정 목록 중 하나라도 다르면 선택이 무시됩니다.</summary>
    [Fact]
    public void Mode_names_match_in_game_server_and_catalog()
    {
        var client = Regex.Matches(File.ReadAllText(Path.Combine(Repo, "src", "Tushonka.Cleaner.Client", "CleanerPlugin.Settings.cs")),
            @"const string Preset(?:Auto|Quick|Deep|Leak|Off) = ""([^""]+)""").Select(m => m.Groups[1].Value).Order().ToArray();
        var server = Regex.Matches(File.ReadAllText(Path.Combine(Repo, "src", "Tushonka.Cleaner.Server", "MemoryWeb", "OfflineSite.cs")),
            @"\[""(?:game|check|analysis|leak|off)""\] = ""([^""]+)""").Select(m => m.Groups[1].Value).Order().ToArray();
        var preset = Read().GetProperty("entries").EnumerateArray().Single(e => e.GetProperty("key").GetString() == "0. Mode|Preset");
        var catalog = preset.GetProperty("opts").EnumerateArray().Select(o => o.GetString()!).Where(o => !o.Contains("Custom")).Order().ToArray();
        Assert.Equal(5, client.Length);
        Assert.Equal(client, server);
        Assert.Equal(client, catalog);
        Assert.Contains(preset.GetProperty("def").GetString(), client);
    }
}
