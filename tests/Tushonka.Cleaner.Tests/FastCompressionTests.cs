using HarmonyLib;
using Tushonka.Cleaner.Server.Features;
using Xunit;

namespace Tushonka.Cleaner.Tests;

public class FastCompressionTests
{
    /// <summary>서버가 압축 도구를 부르는 모양을 바꾸면 조용히 안 걸립니다. 실제 서버 코드에 걸어서 두 경로가 모두 잡히는지 봅니다.</summary>
    [Fact]
    public void Both_response_paths_are_rewritten()
    {
        var warnings = new List<string>();
        Assert.Equal(2, FastCompression.Install(new Harmony("test.s9"), warnings.Add));
        Assert.Empty(warnings);
        Assert.StartsWith("ok (2 of 2", FastCompression.Status);
    }
}
