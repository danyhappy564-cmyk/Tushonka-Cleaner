using Xunit;

namespace Tushonka.Cleaner.Tests;

// 1.3.0 EngineFixes(odt1) 공존 판정. 우선순위: 원작 > Smoothie > 엔진 빌드 > Fika 헤드리스 > 다른 모드 > 투숀카 기존 기능.
public class EngineFixesCompatTests
{
    // Decide(originalLoaded, smoothieLoaded, blockedByMod, tushonkaOwns, headlessBlocks, nativeFeature, engineBuildOk)

    [Fact]
    public void Original_owns_everything_regardless_of_other_conditions()
        => Assert.Equal((FeatureOwner.Original, EfBlock.None), EngineFixesCompat.Decide(true, true, true, true, true, true, false));

    [Fact]
    public void Smoothie_disables_everything_when_no_original()
        => Assert.Equal((FeatureOwner.Disabled, EfBlock.Smoothie), EngineFixesCompat.Decide(false, true, true, true, true, true, false));

    [Fact]
    public void Native_feature_on_unknown_engine_build_is_disabled()
        => Assert.Equal((FeatureOwner.Disabled, EfBlock.EngineBuild), EngineFixesCompat.Decide(false, false, true, true, true, true, false));

    [Fact]
    public void Managed_feature_ignores_engine_build()
        => Assert.Equal((FeatureOwner.Tushonka, EfBlock.None), EngineFixesCompat.Decide(false, false, false, false, false, false, false));

    [Fact]
    public void Fika_headless_blocks_before_other_mods()
        => Assert.Equal((FeatureOwner.Disabled, EfBlock.FikaHeadless), EngineFixesCompat.Decide(false, false, true, true, true, false, true));

    [Fact]
    public void Other_mod_blocks_before_tushonka_existing()
        => Assert.Equal((FeatureOwner.Disabled, EfBlock.OtherMod), EngineFixesCompat.Decide(false, false, true, true, false, false, true));

    [Fact]
    public void Tushonka_existing_feature_keeps_its_job()
        => Assert.Equal((FeatureOwner.Disabled, EfBlock.TushonkaExisting), EngineFixesCompat.Decide(false, false, false, true, false, false, true));

    [Fact]
    public void Nothing_in_the_way_means_we_install_it()
        => Assert.Equal((FeatureOwner.Tushonka, EfBlock.None), EngineFixesCompat.Decide(false, false, false, false, false, true, true));

    // COMPAT-1.3.0-enginefixes.md 게이트 상수
    [Theory]
    [InlineData("E4.FixVaultingRaycasts", "com.tarkin.ladders")]
    [InlineData("E4.FixVaultingRaycasts", "com.odt.betterclimbing")]
    [InlineData("E4.AutoVaultScanHz", "com.tarkin.ladders")]
    [InlineData("E4.FinerPhysicsBroadphase", "com.manimal.icebreaker")]
    [InlineData("E4.OptimizeCombatPhysics.Laser", "com.acidphantasm.brightlasers")]
    public void Mod_blockers_match_compat_table(string id, string guid)
        => Assert.Contains(guid, EngineFixesCompat.BlockersOf(id));

    [Theory]
    [InlineData("E3.PauseHiddenMenuVideos", "C1")]
    [InlineData("E3.FixAmbientAndSpawnLeaks.Airdrop", "C2")]
    [InlineData("E4.OptimizeCombatPhysics.Extrusion", "P4")]
    [InlineData("E3.FixMipStreaming", "L2")]
    [InlineData("E3.MipStreamingVramBudgetPercent", "L2")]
    [InlineData("E2.PauseIdleDistantShadows", "F3")]
    [InlineData("E3.TrimIdleGpuPasses", "F5")]
    [InlineData("E3.DisableOtherMuzzleShadows", "G")]
    [InlineData("E3.SortOpaqueByMaterial", "G")]
    [InlineData("E5.PauseRaidGc", "GC")]
    public void Tushonka_existing_owners_match_compat_table(string id, string ours)
        => Assert.Equal(ours, EngineFixesCompat.TushonkaOwnerOf(id));

    [Fact]
    public void Unlisted_feature_has_no_blockers_or_existing_owner()
    {
        Assert.Empty(EngineFixesCompat.BlockersOf("E6.FastMongoIdParse"));
        Assert.Null(EngineFixesCompat.TushonkaOwnerOf("E6.FastMongoIdParse"));
    }

    // 위험 등급 A: 인게임 시험(Task 7) 통과 전까지 웹·F12에 "실험" 표시
    [Theory]
    [InlineData("E1.EnableNativePatches", true)]
    [InlineData("E2.StaticLodCull", true)]
    [InlineData("E2.CullShadowProxies", true)]
    [InlineData("E2.OptimizeCullingManager", true)]
    [InlineData("E4.FinerPhysicsBroadphase", true)]
    [InlineData("E4.SkipUnusedHitTriggers", true)]
    [InlineData("E5.PauseRaidGc", true)]
    [InlineData("E4.CapRaidPhysics60Hz", true)]
    [InlineData("E6.FastMongoIdParse", false)]
    [InlineData("E1.FastUnityCoreLoops", false)]
    public void Risk_A_features_are_marked_experimental(string id, bool experimental)
        => Assert.Equal(experimental, EngineFixesCompat.IsExperimental(id));

    [Theory]
    [InlineData("E1.FastUnityCoreLoops", true)]
    [InlineData("E1.EnableNativePatches", true)]
    [InlineData("E2.StaticLodCull", false)]
    public void Native_features_are_the_E1_section(string id, bool native)
        => Assert.Equal(native, EngineFixesCompat.IsNative(id));
}
