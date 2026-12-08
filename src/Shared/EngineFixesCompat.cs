#nullable disable
using System;
using System.Collections.Generic;

namespace Tushonka.Cleaner;

/// <summary>EngineFixes(E1~E7) 기능 하나가 투숀카에서 설치되지 않는 이유입니다.</summary>
public enum EfBlock { None, Smoothie, OtherMod, TushonkaExisting, FikaHeadless, EngineBuild }

/// <summary>1.3.1 텍스처 스트리밍을 누가 맡는지(설정 'E3 GraphicsRaid / Texture streaming owner'). 기본(0) = 원작 EngineFixes 코드.</summary>
public enum TextureStreamingOwner { EngineFixes = 0, TushonkaL2 = 1 }

/// <summary>
/// odt1 SPT-EngineFixes(MIT, 0.26.1 = ab82af7, 12-08 갱신(1.3.2), 1.3.1 판 0.26.0 = 4595b74, 1.3.0 판 0.21.4 = 1a728fe. 처음 가져온 판 0.21.1 = 4da876a)에서 가져온 기능의 담당을 정하는 순수 로직입니다(1.3.0).
/// 기능 id는 <c>E&lt;n&gt;.&lt;원작 키&gt;</c>, 원작 한 키 안의 일부는 <c>.Laser</c>·<c>.Extrusion</c>·<c>.Airdrop</c>처럼 하위 id.
/// 표의 근거는 지식 저장소 projects/Tushonka-Cleaner/COMPAT-1.3.0-enginefixes.md.
/// </summary>
public static class EngineFixesCompat
{
    public const string OriginalGuid = "com.odt.enginefixes";
    public const string SmoothieGuid = "com.tominocz.smoothie";
    public const string FikaHeadlessGuid = "com.fika.headless";

    private static readonly string[] None = new string[0];

    /// <summary>
    /// 1.3.1 텍스처 스트리밍 담당(사용자 결정 12-08). 기본은 원작 코드(E3 Mip + E1 네이티브 텍스처 패치)가 맡고 L2는 통째로 물러납니다.
    /// <see cref="TextureStreamingOwner.TushonkaL2"/>를 고르면 1.3.0과 같습니다. 시작 때 한 번 정합니다(재시작 필요).
    /// </summary>
    public static TextureStreamingOwner MipChoice = TextureStreamingOwner.EngineFixes;

    /// <summary>텍스처 스트리밍 한 덩어리로 담당이 같이 움직이는 기능 id(원작 0.26.0 새 키 포함).</summary>
    private static readonly HashSet<string> MipIds = new HashSet<string>
    {
        "E1.FastUnityMipStreaming",
        "E3.FixMipStreaming", "E3.MipStreamingVramBudgetPercent", "E3.MipStreamingMemoryBudgetMb", "E3.MipStreamingRenderersPerFrame",
        "E3.MipStreamingUploadTimeSliceMs", "E3.MipStreamingUploadBufferMb", "E3.MipStreamingMaxIoRequests",
        "E3.ProtectFirstPersonWeaponMips", "E3.OpticCameraMipBiasOffset",
        "E3.MipStreamingUseDxgiBudget", "E3.MipStreamingRetainUnusedMips", "E3.FixGpuDrivenMipStreaming", "E3.MainCameraMipBiasOffset",
    };

    /// <summary>원작 FuckThisLoadingScreen이 있으면 그 모드가 텍스처 스트리밍을 맡으므로 E3 Mip을 설치하지 않습니다(같은 함수 이중 패치 방지).</summary>
    private static readonly string[] MipBlockers = { DarkarchonCompat.LoadingGuid };

    public static bool IsMipFeature(string id) => id != null && MipIds.Contains(id);

    /// <summary>L2(투숀카의 텍스처 스트리밍)가 물러나고 E3 Mip이 맡는지. 원작 EngineFixes가 있으면 1.3.0 규칙(OriginalOverlaps), Smoothie면 E가 전부 꺼지므로 L2 유지.</summary>
    public static bool L2YieldsToE3(TextureStreamingOwner choice, bool originalEfLoaded, bool smoothieLoaded)
        => choice == TextureStreamingOwner.EngineFixes && !originalEfLoaded && !smoothieLoaded;

    /// <summary>이 모드가 깔려 있으면 그 기능을 설치하지 않습니다(같은 게임 코드를 그 모드가 고치거나 결과에 기댑니다).</summary>
    private static readonly Dictionary<string, string[]> ModBlockers = new Dictionary<string, string[]>
    {
        ["E4.FixVaultingRaycasts"] = new[] { "com.tarkin.ladders", "com.odt.betterclimbing" },
        ["E4.AutoVaultScanHz"] = new[] { "com.tarkin.ladders", "com.odt.betterclimbing" },
        ["E4.OptimizeCombatPhysics.Laser"] = new[] { "com.acidphantasm.brightlasers" },
    };

    /// <summary>투숀카에 이미 있는 기능이 맡는 곳입니다. 값은 그 기능의 짧은 이름(C1·C2·P4·L2·F3·F5·G=그래픽 단계·GC=RAM 정리 GC).</summary>
    private static readonly Dictionary<string, string> TushonkaOwned = new Dictionary<string, string>
    {
        ["E3.PauseHiddenMenuVideos"] = "C1",
        ["E3.FixAmbientAndSpawnLeaks.Airdrop"] = "C2",
        ["E4.OptimizeCombatPhysics.Extrusion"] = "P4",
        ["E2.PauseIdleDistantShadows"] = "F3",
        ["E3.TrimIdleGpuPasses"] = "F5",
        ["E3.DisableOtherMuzzleShadows"] = "G",
        ["E3.SortOpaqueByMaterial"] = "G",
        ["E5.PauseRaidGc"] = "GC",
    };

    /// <summary>원작 EngineFixes(0.21.x)와 같은 게임 함수를 고치는 투숀카 기존 기능 하나와, 원작 쪽 설정 줄입니다.</summary>
    public sealed class EfOverlap
    {
        public string TushonkaId { get; }
        public string Section { get; }
        public string Key { get; }
        public string MasterKey { get; }
        public EfOverlap(string tushonkaId, string section, string key, string masterKey)
        {
            TushonkaId = tushonkaId; Section = section; Key = key; MasterKey = masterKey;
        }
    }

    private const string OrigCulling = "2. Visibility, Lighting, and Shadows";
    private const string OrigRendering = "3. Graphics, Textures, and Raid Fixes";
    private const string OrigPhysics = "4. Physics and Movement";

    /// <summary>
    /// 원작을 같이 깔면 원작이 이 기능들을 우리와 같은 함수에 다시 설치합니다(원작은 BetterClimbing·Smoothie 말고는 양보하지 않음, 12-06 Task 7 ⑦에서 확인).
    /// 원작 쪽 설정이 켜져 있으면 투숀카 쪽(darkarchon 기능 id)이 양보합니다. 표의 짝은 위 TushonkaOwned와 같습니다.
    /// </summary>
    public static readonly IReadOnlyList<EfOverlap> OriginalOverlaps = new[]
    {
        new EfOverlap("P1", OrigRendering, "Skip off-screen ambient lighting and fix raid leaks", "Enable graphics and raid bug fixes"),
        new EfOverlap("P4", OrigPhysics, "Fix dead bot colliders, laser spam, and BTR physics", "Enable physics and movement fixes"),
        new EfOverlap("L2", OrigRendering, "Fix and modernize Texture MipStreaming", "Enable graphics and raid bug fixes"),
        new EfOverlap("F3", OrigCulling, "Pause distant terrain shadow redraws when still", "Enable visibility, lighting, and shadow optimizations"),
        new EfOverlap("F5", OrigRendering, "Skip inactive screen effects and finished shadow blends", "Enable graphics and raid bug fixes"),
    };

    /// <summary>원작이 있고 그 기능·분류 큰 스위치가 꺼져 있지 않으면 원작이 맡습니다. 키를 못 찾으면(null) 두 번 고치지 않도록 원작 쪽으로 봅니다.</summary>
    public static bool OriginalTakesOver(bool originalLoaded, bool? featureOn, bool? masterOn)
        => originalLoaded && (featureOn ?? true) && (masterOn ?? true);

    /// <summary>
    /// 12-07 Fuck 시리즈 제작자 공지: FuckThisCulling의 네이티브 CullingManager 상태 거울이나 그 측정·로그·검증 옵션을 켜면
    /// 원작 '보이는지·조명 거리 판정 빠르게'(E2.OptimizeCullingManager)를 꺼야 한다(둘 다 CullingManager.Update를 바꿈).
    /// 그 옵션들은 게임 중에 바로 바뀌므로 시작 때 한 번이 아니라 매 프레임 실행 조건에서 봅니다. 키는 FuckThisCulling 0.5.0 PluginSettings.
    /// </summary>
    public const string CullingManagerYieldGuid = "com.rootdarkarchon.fuckthisculling";

    public static readonly (string Section, string Key)[] CullingManagerYieldKeys =
    {
        ("NativeCullingManager", "StateMirrorLoop"),
        ("NativeCullingManager", "MeasureUpdateTimings"),
        ("NativeCullingManager", "LogUpdateTimingsEverySecond"),
        ("NativeCullingManager", "ValidateStateMirrorEveryFrame"),
    };

    /// <summary>FuckThisCulling이 있고 상태 거울(<paramref name="mirror"/>)이나 측정 옵션 중 하나(<paramref name="anyDebug"/>)가 켜졌으면 양보. 키가 없으면(옛 판) 그 기능이 없는 것이므로 양보하지 않습니다.</summary>
    public static bool CullingManagerYields(bool fuckThisCullingLoaded, bool? mirror, bool? anyDebug)
        => fuckThisCullingLoaded && (mirror == true || anyDebug == true);

    /// <summary>
    /// E4 맵 충돌 격자 촘촘하게(16×16)를 이 장면에서 건너뛸지입니다. 12-07: 쇄빙선(Icebreaker) 모드는 자기 맵에서만
    /// 격자를 직접 깔고(720×100×800, 16칸) 다른 맵에서는 LevelPhysicsSettings.Awake의 소유자 넘김만 합니다(디컴파일 확인).
    /// 그래서 모드가 깔려 있다고 통째로 끄지 않고 그 맵 장면(이름이 Icebreaker로 시작, 그 모드와 같은 판별)에서만 비킵니다.
    /// </summary>
    public static bool SkipsFinerBroadphaseOnScene(string sceneName)
        => !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("Icebreaker", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> BlockersOf(string id)
        => IsMipFeature(id) ? MipBlockers : id != null && ModBlockers.TryGetValue(id, out var g) ? g : None;

    /// <summary>투숀카 기존 기능이 맡는 E 기능이면 그 기능 이름, 아니면 null. 텍스처 스트리밍은 시작 때 정한 <see cref="MipChoice"/>를 따릅니다.</summary>
    public static string TushonkaOwnerOf(string id) => TushonkaOwnerOf(id, MipChoice);

    public static string TushonkaOwnerOf(string id, TextureStreamingOwner mipChoice)
    {
        if (IsMipFeature(id)) return mipChoice == TextureStreamingOwner.TushonkaL2 ? "L2" : null;
        return id != null && TushonkaOwned.TryGetValue(id, out var o) ? o : null;
    }

    /// <summary>위험 등급 A — 인게임 시험을 통과하기 전까지 기본 끔 + "실험" 표시. 통과한 것은 여기서 뺍니다.
    /// 12-07 기능별 판정(어느 맵도 −1%p보다 나쁘지 않음 + 봇 스트리트 42분 오류·멈춤 0)으로 나머지 7개는 통과해 뺐고,
    /// GC 멈춤은 RAM 크기에 따라 결과가 갈려 짧은 측정으로 정하지 않아 남깁니다.</summary>
    private static readonly HashSet<string> Experimental = new HashSet<string>
    {
        "E5.PauseRaidGc",
    };

    public static bool IsExperimental(string id) => id != null && Experimental.Contains(id);

    /// <summary>엔진 기계어를 고치는 기능(E1)인지입니다. 엔진 빌드 ID가 다르면 설치하지 않습니다.</summary>
    public static bool IsNative(string id) => id != null && id.StartsWith("E1.", StringComparison.Ordinal);

    /// <summary>모든 다른 모드 잠금 GUID(감지·로그용)입니다.</summary>
    public static IEnumerable<string> AllBlockerGuids()
    {
        var seen = new HashSet<string>();
        foreach (var kv in ModBlockers)
            foreach (var g in kv.Value)
                if (seen.Add(g)) yield return g;
    }

    /// <summary>담당 판정. 우선순위: 원작 &gt; Smoothie &gt; 엔진 빌드 &gt; Fika 헤드리스 &gt; 다른 모드 &gt; 투숀카 기존 기능.</summary>
    public static (FeatureOwner owner, EfBlock why) Decide(bool originalLoaded, bool smoothieLoaded, bool blockedByMod,
        bool tushonkaOwns, bool headlessBlocks, bool nativeFeature, bool engineBuildOk)
    {
        if (originalLoaded) return (FeatureOwner.Original, EfBlock.None);
        if (smoothieLoaded) return (FeatureOwner.Disabled, EfBlock.Smoothie);
        if (nativeFeature && !engineBuildOk) return (FeatureOwner.Disabled, EfBlock.EngineBuild);
        if (headlessBlocks) return (FeatureOwner.Disabled, EfBlock.FikaHeadless);
        if (blockedByMod) return (FeatureOwner.Disabled, EfBlock.OtherMod);
        if (tushonkaOwns) return (FeatureOwner.Disabled, EfBlock.TushonkaExisting);
        return (FeatureOwner.Tushonka, EfBlock.None);
    }
}
