using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Tushonka.Cleaner.Tests;

// 1.3.0 작업 중(2026-12-06) Directory.Build.props의 <Version>만 올리고 AssemblyVersion·ModVersion·서버 Version을 빠뜨려
// 게임이 1.2.1로 보고한 일이 있어 만든 시험입니다. 버전을 올릴 때 네 곳이 같아야 통과합니다.
public class VersionConsistencyTests
{
    private static string Repo => Path.GetFullPath(Path.Combine(System.AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static string Grab(string relPath, string pattern)
    {
        var text = File.ReadAllText(Path.Combine(Repo, relPath));
        var m = Regex.Match(text, pattern);
        Assert.True(m.Success, relPath + " : " + pattern);
        return m.Groups[1].Value;
    }

    [Fact]
    public void All_version_numbers_match()
    {
        string version = Grab("Directory.Build.props", @"<Version>([^<]+)</Version>");
        Assert.Equal(version + ".0", Grab("Directory.Build.props", @"<AssemblyVersion>([^<]+)</AssemblyVersion>"));
        Assert.Equal(version + ".0", Grab("Directory.Build.props", @"<FileVersion>([^<]+)</FileVersion>"));
        Assert.Equal(version, Grab(Path.Combine("src", "Tushonka.Cleaner.Client", "CleanerPlugin.Integration.cs"), "ModVersion = \"([^\"]+)\""));
        Assert.Equal(version, Grab(Path.Combine("src", "Tushonka.Cleaner.Server", "CleanerServerMod.cs"), "Version \\{ get; init; \\} = new\\(\"([^\"]+)\"\\)"));
    }
}
