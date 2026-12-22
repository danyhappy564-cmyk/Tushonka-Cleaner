using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>
/// 다른 제작자의 성능 모드는 내장하지 않습니다. 설치된 원작을 관리 페이지에서 조정할 뿐입니다.
/// 원작 코드나 그 설정이 다시 섞여 들어오면 여기서 실패합니다.
/// </summary>
public class BundledCodeTests
{
    private static string Repo => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    // E1~E7, L1·L2, P1~P5, F1~F5, O1, C1·C2, S12, 그래픽 단계, 게임 메모리 고치기(19).
    private static readonly Regex Removed = new(@"^(?:[ELPFOC]\d |S12 |Graphics|19\. )");

    [Fact]
    public void No_third_party_sources()
    {
        var client = Path.Combine(Repo, "src", "Tushonka.Cleaner.Client");
        foreach (var folder in new[] { "Darkarchon", "EngineFixes", "SceneCleanup", "SceneCleanupData", "Graphics" })
            Assert.False(Directory.Exists(Path.Combine(client, folder)), folder);
        Assert.False(Directory.Exists(Path.Combine(Repo, "native")), "native");

        var leftovers = Directory.EnumerateFiles(Path.Combine(Repo, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](?:bin|obj)[\\/]"))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"Darkarchon\.|EngineFixes\.|SceneCleanup|DarkarchonCompat|EngineFixesCompat"))
            .Select(f => Path.GetRelativePath(Repo, f));
        Assert.Empty(leftovers);
    }

    [Fact]
    public void Shared_settings_have_no_removed_sections()
        => Assert.DoesNotContain(SettingsCatalog.All, s => Removed.IsMatch(s.Section + "|"));

    [Fact]
    public void Offline_settings_file_has_no_removed_sections()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, "src", "Tushonka.Cleaner.Server", "MemoryWeb", "settings-catalog.json")));
        var keys = doc.RootElement.GetProperty("entries").EnumerateArray().Select(e => e.GetProperty("key").GetString()!).ToList();
        Assert.Contains("0. Mode|Preset", keys);
        Assert.Contains("S9 FastCompression|Level", keys);
        Assert.Empty(keys.Where(k => Removed.IsMatch(k)));
    }

    [Fact]
    public void Web_pages_do_not_mention_removed_features()
    {
        foreach (var f in Directory.EnumerateFiles(Path.Combine(Repo, "src", "Tushonka.Cleaner.Client", "Web")))
            Assert.DoesNotMatch(@"graphicsLevel|graphicsAvailable|daOwners|panel-graphics|detectedMods", File.ReadAllText(f));
    }
}
