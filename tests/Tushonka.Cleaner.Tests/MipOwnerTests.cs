using Xunit;

namespace Tushonka.Cleaner.Tests;

/// <summary>
/// 1.3.1 텍스처 스트리밍 담당(사용자 결정 12-08: 원작 EngineFixes 쪽이 맡음).
/// 기본은 E3 Mip(원작 코드)이 맡고 L2는 통째로 물러난다(1.3.0에서 원작을 같이 깔았을 때와 같은 길).
/// 'TushonkaL2'를 고르면 1.3.0과 똑같이 L2가 맡는다. 원작 FuckThisLoadingScreen이 있으면 E3 Mip은 설치하지 않는다.
/// </summary>
public class MipOwnerTests
{
    private static readonly string[] MipIds =
    {
        "E1.FastUnityMipStreaming",
        "E3.FixMipStreaming", "E3.MipStreamingVramBudgetPercent", "E3.MipStreamingMemoryBudgetMb", "E3.MipStreamingRenderersPerFrame",
        "E3.MipStreamingUploadTimeSliceMs", "E3.MipStreamingUploadBufferMb", "E3.MipStreamingMaxIoRequests",
        "E3.ProtectFirstPersonWeaponMips", "E3.OpticCameraMipBiasOffset",
        "E3.MipStreamingUseDxgiBudget", "E3.MipStreamingRetainUnusedMips", "E3.FixGpuDrivenMipStreaming", "E3.MainCameraMipBiasOffset",
    };

    // 1.3.0 cfg에는 담당 키가 없다 → 기본값(EngineFixes). L2 항목 저장값과 상관없이 L2가 물러난다.
    [Fact]
    public void Mip_owner_defaults_to_enginefixes_even_with_1_3_0_cfg()
    {
        Assert.Equal(TextureStreamingOwner.EngineFixes, default(TextureStreamingOwner));
        foreach (var id in MipIds)
            Assert.Null(EngineFixesCompat.TushonkaOwnerOf(id, TextureStreamingOwner.EngineFixes));
        Assert.True(EngineFixesCompat.L2YieldsToE3(TextureStreamingOwner.EngineFixes, originalEfLoaded: false, smoothieLoaded: false));
    }

    [Fact]
    public void Mip_owner_tushonka_l2_restores_1_3_0()
    {
        foreach (var id in MipIds)
            Assert.Equal("L2", EngineFixesCompat.TushonkaOwnerOf(id, TextureStreamingOwner.TushonkaL2));
        Assert.False(EngineFixesCompat.L2YieldsToE3(TextureStreamingOwner.TushonkaL2, false, false));
    }

    // 원작 EngineFixes가 있으면 1.3.0 규칙(OriginalOverlaps)이, Smoothie가 있으면 E 전부 끔이라 L2가 계속 맡는다.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void L2_keeps_its_job_when_e3_cannot_run(bool originalEf, bool smoothie)
        => Assert.False(EngineFixesCompat.L2YieldsToE3(TextureStreamingOwner.EngineFixes, originalEf, smoothie));

    [Fact]
    public void Mip_owner_yields_to_original_fuckthisloadingscreen()
    {
        foreach (var id in MipIds)
            Assert.Contains(DarkarchonCompat.LoadingGuid, EngineFixesCompat.BlockersOf(id));
    }

    // 네이티브 텍스처 패치는 E3 Mip과 한 몸: 담당·잠금이 같아야 단독으로 설치되지 않는다.
    [Fact]
    public void Fast_unity_mip_streaming_never_installs_without_e3_mip()
    {
        foreach (var choice in new[] { TextureStreamingOwner.EngineFixes, TextureStreamingOwner.TushonkaL2 })
            Assert.Equal(EngineFixesCompat.TushonkaOwnerOf("E3.FixMipStreaming", choice), EngineFixesCompat.TushonkaOwnerOf("E1.FastUnityMipStreaming", choice));
        Assert.Equal(EngineFixesCompat.BlockersOf("E3.FixMipStreaming"), EngineFixesCompat.BlockersOf("E1.FastUnityMipStreaming"));
    }

    [Fact]
    public void Non_mip_features_ignore_the_choice()
    {
        Assert.Equal("F3", EngineFixesCompat.TushonkaOwnerOf("E2.PauseIdleDistantShadows", TextureStreamingOwner.EngineFixes));
        Assert.Null(EngineFixesCompat.TushonkaOwnerOf("E6.FastMongoIdParse", TextureStreamingOwner.TushonkaL2));
    }
}
