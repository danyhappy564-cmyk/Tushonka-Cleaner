using System.Text.RegularExpressions;
using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>관리 페이지의 틀. 게임 쪽과 서버 쪽이 같은 코드를 쓰므로 여기서 한 번만 확인한다.</summary>
public class SiteShellTests
{
    private const string Boot = "{\"resolvedLanguage\":\"ko\",\"x\":\"</script>\"}";
    private static readonly string Web = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Tushonka.Cleaner.Client", "Web"));

    private static SiteShell Shell(bool en = false, bool running = true) => new(en, running, "2.0.0", Boot);

    [Fact]
    public void Overview_is_the_first_screen_and_the_menu_has_every_page()
    {
        var html = Shell().Page("")!;
        Assert.Contains("data-page=\"live\"", html);
        foreach (var href in new[] { "./", "causes", "report", "settings", "external#enginefixes", "external#ftfx", "external#fto" })
            Assert.Contains("href=\"" + href + "\"", html);
        Assert.Single(Regex.Matches(html, "aria-current=\"page\""));
        Assert.Equal(html, Shell().Page("live"));
        Assert.DoesNotContain("x\":\"</script>", html);
    }

    [Theory]
    [InlineData("causes")]
    [InlineData("settings")]
    [InlineData("diagnostics")]
    [InlineData("external")]
    public void Fixed_pages_open_in_both_languages(string path)
    {
        Assert.Contains("lang=\"ko\"", Shell().Page(path));
        Assert.Contains("lang=\"en\"", Shell(en: true).Page(path));
    }

    [Fact]
    public void Unknown_page_is_null() => Assert.Null(Shell().Page("nope"));

    [Fact]
    public void Closed_game_page_watches_for_the_game()
    {
        Assert.Contains("offline/api/online", Shell(running: false).Page(""));
        Assert.DoesNotContain("offline/api/online", Shell().Page(""));
    }

    [Fact]
    public void Report_gets_the_menu_outside_its_own_content()
    {
        const string report = "<html><head><title>x</title></head><body><main class=\"viz-root\"><h1>r</h1></main></body></html>";
        var html = Shell().WrapReport(report, "history", nested: true);
        Assert.Contains("<base href=\"../\">", html);
        Assert.True(html.IndexOf("class=\"appbar\"", StringComparison.Ordinal) < html.IndexOf("<main", StringComparison.Ordinal));
        Assert.True(html.IndexOf("class=\"seg record-tabs", StringComparison.Ordinal) > html.IndexOf("<main", StringComparison.Ordinal));
        Assert.DoesNotContain("<base", Shell().WrapReport(report, "report", nested: false));
    }

    [Fact]
    public void Every_text_key_exists_and_none_is_left_over()
    {
        var i18n = File.ReadAllText(Path.Combine(Web, "i18n.js"));
        var known = Regex.Matches(i18n, @"(?m)^\s+(\w+): \[").Select(m => m.Groups[1].Value).ToHashSet();
        var rest = string.Join("\n", Directory.GetFiles(Web).Where(f => !f.EndsWith("i18n.js") && !f.EndsWith(".css")).Select(File.ReadAllText));
        var used = Regex.Matches(rest, "data-i18n(?:-aria|-placeholder)?=\"(\\w+)\"|\\bt\\('(\\w+)'").Select(m => m.Groups[1].Value + m.Groups[2].Value).Where(k => !k.EndsWith('_')).ToHashSet();
        Assert.Empty(used.Except(known));
        Assert.DoesNotContain(known, k => !k.StartsWith("ext") && !Regex.IsMatch(rest, "['\"`]" + k + "['\"`]"));
    }

    [Fact]
    public void Pages_use_no_browser_dialogs_and_no_outside_files()
    {
        foreach (var file in Directory.GetFiles(Web))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotMatch(@"(?<![\w.])(?:window\.)?(?:alert|confirm|prompt)\(", text);
            Assert.DoesNotMatch("(?:src|href)=\"https?:|@import|url\\(", text);
        }
    }
}
