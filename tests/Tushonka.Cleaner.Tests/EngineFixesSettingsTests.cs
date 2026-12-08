using System.Text.RegularExpressions;
using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>
/// 원작 EngineFixes를 갱신할 때 설정 키 이름이 바뀌면 사용자가 바꿔 둔 값이 조용히 기본값으로 돌아갑니다(BepInEx는 키 이름으로 찾음).
/// 또 새 키에 한국어 설명을 빠뜨리면 웹·F12에 영어만 보입니다. 둘 다 원본 파일을 읽어 확인합니다.
/// </summary>
public class EngineFixesSettingsTests
{
    private static string Repo => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    private static string Ef => Path.Combine(Repo, "src", "Tushonka.Cleaner.Client", "EngineFixes");

    /// <summary>Settings.cs에서 (필드 이름, "섹션|키") 목록.</summary>
    private static List<(string Field, string Key)> Keys()
    {
        var text = File.ReadAllText(Path.Combine(Ef, "Config", "Settings.cs"));
        var secs = Regex.Matches(text, @"public const string (Section\w+) = ""([^""]+)""")
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
        return Regex.Matches(text, @"(\w+) = Bind(?:Standard|Advanced)\(config, (Section\w+),\s*""([^""]+)""")
            .Select(m => (m.Groups[1].Value, secs[m.Groups[2].Value] + "|" + m.Groups[3].Value))
            .ToList();
    }

    // 1.3.1: 1.3.0 사용자의 cfg 값이 그대로 이어지려면 1.3.0의 키 65개가 이름 그대로 있어야 합니다.
    [Fact]
    public void Settings_keys_from_1_3_0_cfg_keep_values()
    {
        var now = Keys().Select(k => k.Key).ToHashSet(StringComparer.Ordinal);
        var old = File.ReadAllLines(Path.Combine(Repo, "tests", "Tushonka.Cleaner.Tests", "Data", "enginefixes-keys-1.3.0.txt"))
            .Where(l => l.Length > 0).ToList();
        Assert.Equal(65, old.Count);
        Assert.DoesNotContain(old, k => !now.Contains(k));
    }

    // 1.3.1: 원작 0.26.0의 새 키 5개를 포함해 모든 E 설정에 한국어 이름·설명이 있습니다.
    [Fact]
    public void New_ef026_keys_have_korean_and_english_text()
    {
        var keys = Keys();
        Assert.Equal(71, keys.Count); // 1.3.2: 원작 0.26.1 CullerWarmupMode
        foreach (var f in new[] { "FastUnityMipStreaming", "MipStreamingUseDxgiBudget", "MipStreamingRetainUnusedMips", "FixGpuDrivenMipStreaming", "MainCameraMipBiasOffset" })
            Assert.Contains(keys, k => k.Field == f);
        var texts = File.ReadAllText(Path.Combine(Ef, "EngineFixesTexts.cs"));
        var missing = keys.Where(k => !Regex.IsMatch(texts, @"\[""" + k.Field + @"""\] = \(""[^""]+"", ""[^""]+""\)")).Select(k => k.Field).ToList();
        Assert.Empty(missing);
    }
}
