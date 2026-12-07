using System.Text.RegularExpressions;
using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>
/// 1.3.1(#154): F12에서 버튼으로 그려지는 설정(CustomDrawer)은 웹 화면에서 켬/끔으로만 보입니다.
/// 값을 아무도 읽지 않으면 웹에서 눌러도 아무 일이 없으므로, 그런 설정은 값이 바뀔 때 동작하도록 연결돼 있어야 합니다.
/// 원본 파일을 읽어 확인합니다(클라이언트 DLL은 게임 DLL이 있어야 불러올 수 있음).
/// </summary>
public class WebButtonSettingsTests
{
    private static string Repo => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    [Fact]
    public void Loading_button_settings_act_when_switched_on_from_the_web()
    {
        var text = File.ReadAllText(Path.Combine(Repo, "src", "Tushonka.Cleaner.Client", "Darkarchon", "Loading", "Settings.cs"));
        // "X = config.Bind("섹션", ... drawer: DrawSomething))" → X. Debug 섹션(Darkarchon.LoadingDebug)은 숨김이라 웹에 나오지 않습니다.
        var buttons = Regex.Matches(text, @"(\w+) = config\.Bind\(""([^""]+)""(?:(?!config\.Bind\().)*?drawer: Draw\w+\)\);", RegexOptions.Singleline)
            .Where(m => !m.Groups[2].Value.Contains("Debug"))
            .Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(new[] { "MeasureStreamingBudget", "ApplyMeasuredBudget" }, buttons);
        foreach (var name in buttons)
        {
            Assert.Matches(new Regex(Regex.Escape(name) + @"\.SettingChanged \+="), text);
            // 한 번 동작한 뒤 스스로 꺼져야 웹에서 다시 누를 수 있습니다.
            Assert.Matches(new Regex(Regex.Escape(name) + @"\.Value = false;"), text);
        }
    }
}
