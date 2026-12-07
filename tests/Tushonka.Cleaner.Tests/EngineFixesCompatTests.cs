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
    [InlineData("E4.OptimizeCombatPhysics.Laser", "com.acidphantasm.brightlasers")]
    public void Mod_blockers_match_compat_table(string id, string guid)
        => Assert.Contains(guid, EngineFixesCompat.BlockersOf(id));

    // 12-07: 쇄빙선은 6번을 통째로 막지 않고, 그 맵 장면에서만 비킨다.
    [Fact]
    public void Icebreaker_no_longer_blocks_finer_broadphase()
        => Assert.Empty(EngineFixesCompat.BlockersOf("E4.FinerPhysicsBroadphase"));

    [Theory]
    [InlineData("Icebreaker_Scripts", true)]
    [InlineData("icebreaker", true)]
    [InlineData("Icebreaker_Design_Main", true)]
    [InlineData("City_Scripts", false)]
    [InlineData("Shopping_Mall_Terrain", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Finer_broadphase_skips_only_icebreaker_scenes(string? scene, bool skip)
        => Assert.Equal(skip, EngineFixesCompat.SkipsFinerBroadphaseOnScene(scene));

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

    // 위험 등급 A: 인게임 시험 통과 전까지 웹·F12에 "실험" 표시.
    // 12-07 판정(기능별 ① 어느 맵도 −1%p보다 나쁘지 않음 ② 봇 스트리트 42분 오류·멈춤 0, simef-ON1p2p3p4p5p6p7): 1~7번 통과 → 표시 뗌. GC 멈춤만 남음.
    [Theory]
    [InlineData("E1.EnableNativePatches", false)]
    [InlineData("E2.StaticLodCull", false)]
    [InlineData("E2.CullShadowProxies", false)]
    [InlineData("E2.OptimizeCullingManager", false)]
    [InlineData("E4.FinerPhysicsBroadphase", false)]
    [InlineData("E4.SkipUnusedHitTriggers", false)]
    [InlineData("E5.PauseRaidGc", true)]
    [InlineData("E4.CapRaidPhysics60Hz", false)]
    [InlineData("E6.FastMongoIdParse", false)]
    [InlineData("E1.FastUnityCoreLoops", false)]
    public void Risk_A_features_are_marked_experimental(string id, bool experimental)
        => Assert.Equal(experimental, EngineFixesCompat.IsExperimental(id));

    // 12-07: 통과한 6개는 기본 켬, 60Hz 제한(사용자 결정 12-07, 이득이 오차 안)·GC 멈춤은 기본 끔(설정 원본을 읽어 고정 — 기본값을 실수로 되돌리지 않게).
    [Theory]
    [InlineData("Enable core engine speedups", true)]
    [InlineData("Skip detail updates for distant and off-screen objects", true)]
    [InlineData("Speed up visibility and light range checks", true)]
    [InlineData("Skip out-of-range hidden shadow meshes", true)]
    [InlineData("Cap raid physics simulation at 60 Hz", false)]
    [InlineData("Use finer map collision grid", true)]
    [InlineData("Skip unused collision trigger checks", true)]
    [InlineData("Keep GC paused during raids (high-RAM PCs)", false)]
    public void Judged_features_have_decided_defaults(string key, bool expected)
    {
        string dir = AppContext.BaseDirectory;
        string? path = null;
        for (var d = new System.IO.DirectoryInfo(dir); d != null; d = d.Parent)
        {
            string c = System.IO.Path.Combine(d.FullName, "src", "Tushonka.Cleaner.Client", "EngineFixes", "Config", "Settings.cs");
            if (System.IO.File.Exists(c)) { path = c; break; }
        }
        Assert.NotNull(path);
        string src = System.IO.File.ReadAllText(path!);
        var m = System.Text.RegularExpressions.Regex.Match(src, System.Text.RegularExpressions.Regex.Escape("\"" + key + "\"") + @",\s*(true|false)\b");
        Assert.True(m.Success, key);
        Assert.Equal(expected ? "true" : "false", m.Groups[1].Value);
    }

    // 12-06 Task 7 ⑦: 원작 EngineFixes를 같이 깔면 원작이 같은 함수를 고치는 투숀카 기존 기능(darkarchon 쪽)과 이중으로 설치됐음.
    // 원작에서 그 기능(과 분류 큰 스위치)이 켜져 있으면 투숀카 쪽이 양보합니다.
    [Fact]
    public void Original_overlap_table_maps_tushonka_features_to_original_keys()
    {
        var map = EngineFixesCompat.OriginalOverlaps.ToDictionary(o => o.TushonkaId);
        Assert.Equal(new[] { "F3", "F5", "L2", "P1", "P4" }, map.Keys.OrderBy(k => k));
        Assert.Equal("3. Graphics, Textures, and Raid Fixes", map["L2"].Section);
        Assert.Equal("Fix and modernize Texture MipStreaming", map["L2"].Key);
        Assert.Equal("Enable graphics and raid bug fixes", map["L2"].MasterKey);
        Assert.Equal("4. Physics and Movement", map["P4"].Section);
        Assert.Equal("Fix dead bot colliders, laser spam, and BTR physics", map["P4"].Key);
        Assert.Equal("2. Visibility, Lighting, and Shadows", map["F3"].Section);
        Assert.Equal("Pause distant terrain shadow redraws when still", map["F3"].Key);
        Assert.Equal("Skip inactive screen effects and finished shadow blends", map["F5"].Key);
        Assert.Equal("Skip off-screen ambient lighting and fix raid leaks", map["P1"].Key);
    }

    [Theory]
    [InlineData(false, true, true, false)]   // 원작 없음
    [InlineData(true, true, true, true)]     // 원작 있고 켜짐 → 원작이 맡음
    [InlineData(true, false, true, false)]   // 원작에서 그 기능을 끔 → 투숀카가 계속 맡음
    [InlineData(true, true, false, false)]   // 원작 분류 큰 스위치를 끔
    [InlineData(true, null, null, true)]     // 키를 못 찾음(이름 바뀜) → 두 번 고치지 않게 원작
    public void Original_takes_over_only_when_its_setting_is_on(bool loaded, bool? feature, bool? master, bool expected)
        => Assert.Equal(expected, EngineFixesCompat.OriginalTakesOver(loaded, feature, master));

    // 12-07 Fuck 시리즈 제작자 공지(원작 EngineFixes와 같이 쓸 때 끌 것) — 투숀카에서는 이 셋을 우리 기존 기능이 늘 맡아 E판을 설치하지 않는다.
    [Theory]
    [InlineData("E3.FixMipStreaming", "L2")]        // FuckThisLoadingScreen과 텍스처 스트리밍 이중 관리(VRAM 예산 과다·두 번 흐려짐)
    [InlineData("E3.TrimIdleGpuPasses", "F5")]      // FuckTheseFX와 흑백 효과가 꺼진 채 멈춤
    [InlineData("E2.PauseIdleDistantShadows", "F3")] // FuckTheseFX와 움직이기 시작할 때 먼 그림자 튐
    public void Darkarchon_author_conflicts_stay_with_tushonka_features(string id, string owner)
        => Assert.Equal(owner, EngineFixesCompat.TushonkaOwnerOf(id));

    // FuckThisCulling의 네이티브 CullingManager 상태 거울·측정 옵션이 하나라도 켜지면 E2 '보이는지·조명 거리 판정 빠르게'가 양보한다(실시간).
    [Theory]
    [InlineData(false, true, true, false)]     // FuckThisCulling 없음
    [InlineData(true, false, false, false)]    // 기본 설정 → 같이 써도 됨
    [InlineData(true, true, false, true)]      // 상태 거울 켬
    [InlineData(true, false, true, true)]      // 측정·로그·검증 중 하나 켬
    [InlineData(true, null, null, false)]      // 옛 판이라 키 없음 → 거울 기능 자체가 없음
    public void Culling_manager_yields_to_fuckthisculling_native_options(bool loaded, bool? mirror, bool? debug, bool expected)
        => Assert.Equal(expected, EngineFixesCompat.CullingManagerYields(loaded, mirror, debug));

    [Fact]
    public void Culling_manager_yield_keys_match_fuckthisculling_050()
    {
        Assert.Equal("com.rootdarkarchon.fuckthisculling", EngineFixesCompat.CullingManagerYieldGuid);
        Assert.Equal(new[] { "StateMirrorLoop", "MeasureUpdateTimings", "LogUpdateTimingsEverySecond", "ValidateStateMirrorEveryFrame" },
            System.Array.ConvertAll(EngineFixesCompat.CullingManagerYieldKeys, k => k.Key));
        Assert.All(EngineFixesCompat.CullingManagerYieldKeys, k => Assert.Equal("NativeCullingManager", k.Section));
    }

    // 1.3.0 Task 5b: 먼 물체 거리 기본 100%. 옛 판 cfg에 옛 기본값(많이 67·조금 더 85)이 그대로 있으면 한 번만 100으로 옮기고, 사용자가 바꾼 값은 둔다.
    [Theory]
    [InlineData(280, 67, 67, 100)]   // 1.2.x 사용자, 옛 기본값 그대로 → 100
    [InlineData(280, 85, 85, 100)]
    [InlineData(280, 75, 67, 75)]    // 직접 바꾼 값은 유지
    [InlineData(300, 67, 67, 67)]    // 1.3.0에서 다시 67로 낮춘 값은 유지(한 번만 옮김)
    [InlineData(0, 67, 67, 100)]     // 판 번호가 없던 옛 cfg
    public void Lod_distance_old_default_moves_to_100_once(int configVersion, int saved, int oldDefault, int expected)
        => Assert.Equal(expected, LodDistanceDefaults.Migrate(configVersion, saved, oldDefault));

    [Theory]
    [InlineData("E1.FastUnityCoreLoops", true)]
    [InlineData("E1.EnableNativePatches", true)]
    [InlineData("E2.StaticLodCull", false)]
    public void Native_features_are_the_E1_section(string id, bool native)
        => Assert.Equal(native, EngineFixesCompat.IsNative(id));

    // 12-07 공장 −2% 원인 측정(ef-130p·ef-130q): 4d 중 낱개 그림자 그리기(DrawStencilShadow 4개 인자) 패치만 빼면 +0.1%,
    // 전체 그리기 패치만 빼면 −3.9%. 배포 빌드는 낱개 그리기 패치를 설치하지 않고, 전체 그리기 패치는 빠른 경로를 직접 부른다.
    [Fact]
    public void Release_build_skips_the_stencil_unit_patch_but_keeps_the_draw_all_patch()
    {
        string? path = null;
        for (var d = new System.IO.DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            string c = System.IO.Path.Combine(d.FullName, "src", "Tushonka.Cleaner.Client", "EngineFixes", "Systems", "FrameAllocOpt.cs");
            if (System.IO.File.Exists(c)) { path = c; break; }
        }
        Assert.NotNull(path);
        string src = System.IO.File.ReadAllText(path!).Replace("\r\n", "\n");
        int start = src.IndexOf("private static void EnableAmbientLightStencilTrim(", StringComparison.Ordinal);
        Assert.True(start >= 0);
        int end = src.IndexOf("private static bool AmbientDrawStencilAllPrefix(", start, StringComparison.Ordinal);
        string body = src.Substring(start, end - start);
        int els = body.IndexOf("#else", StringComparison.Ordinal);
        int endif = body.IndexOf("#endif", els, StringComparison.Ordinal);
        Assert.True(els >= 0 && endif > els, "bench #if/#else block");
        string release = body.Substring(els, endif - els);
        Assert.Contains("harmony.Patch(mDrawAll", release);
        Assert.DoesNotContain("harmony.Patch(mDrawUnit", release);
    }
}
