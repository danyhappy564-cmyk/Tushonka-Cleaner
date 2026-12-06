#nullable disable
using System;
using System.Collections.Generic;

namespace Tushonka.Cleaner;

/// <summary>EngineFixes(E1~E7) 기능 하나가 투숀카에서 설치되지 않는 이유입니다.</summary>
public enum EfBlock { None, Smoothie, OtherMod, TushonkaExisting, FikaHeadless, EngineBuild }

/// <summary>
/// odt1 SPT-EngineFixes(MIT, 0.21.1 = 4da876a)에서 가져온 기능의 담당을 정하는 순수 로직입니다(1.3.0).
/// 기능 id는 <c>E&lt;n&gt;.&lt;원작 키&gt;</c>, 원작 한 키 안의 일부는 <c>.Laser</c>·<c>.Extrusion</c>·<c>.Airdrop</c>처럼 하위 id.
/// 표의 근거는 지식 저장소 projects/Tushonka-Cleaner/COMPAT-1.3.0-enginefixes.md.
/// </summary>
public static class EngineFixesCompat
{
    public const string OriginalGuid = "com.odt.enginefixes";
    public const string SmoothieGuid = "com.tominocz.smoothie";
    public const string FikaHeadlessGuid = "com.fika.headless";

    private static readonly string[] None = new string[0];

    /// <summary>이 모드가 깔려 있으면 그 기능을 설치하지 않습니다(같은 게임 코드를 그 모드가 고치거나 결과에 기댑니다).</summary>
    private static readonly Dictionary<string, string[]> ModBlockers = new Dictionary<string, string[]>
    {
        ["E4.FixVaultingRaycasts"] = new[] { "com.tarkin.ladders", "com.odt.betterclimbing" },
        ["E4.AutoVaultScanHz"] = new[] { "com.tarkin.ladders", "com.odt.betterclimbing" },
        ["E4.FinerPhysicsBroadphase"] = new[] { "com.manimal.icebreaker" },
        ["E4.OptimizeCombatPhysics.Laser"] = new[] { "com.acidphantasm.brightlasers" },
    };

    /// <summary>투숀카에 이미 있는 기능이 맡는 곳입니다. 값은 그 기능의 짧은 이름(C1·C2·P4·L2·F3·F5·G=그래픽 단계·GC=RAM 정리 GC).</summary>
    private static readonly Dictionary<string, string> TushonkaOwned = new Dictionary<string, string>
    {
        ["E3.PauseHiddenMenuVideos"] = "C1",
        ["E3.FixAmbientAndSpawnLeaks.Airdrop"] = "C2",
        ["E4.OptimizeCombatPhysics.Extrusion"] = "P4",
        ["E3.FixMipStreaming"] = "L2",
        ["E3.MipStreamingVramBudgetPercent"] = "L2",
        ["E3.MipStreamingMemoryBudgetMb"] = "L2",
        ["E3.MipStreamingRenderersPerFrame"] = "L2",
        ["E3.MipStreamingUploadTimeSliceMs"] = "L2",
        ["E3.MipStreamingUploadBufferMb"] = "L2",
        ["E3.MipStreamingMaxIoRequests"] = "L2",
        ["E3.ProtectFirstPersonWeaponMips"] = "L2",
        ["E3.OpticCameraMipBiasOffset"] = "L2",
        ["E2.PauseIdleDistantShadows"] = "F3",
        ["E3.TrimIdleGpuPasses"] = "F5",
        ["E3.DisableOtherMuzzleShadows"] = "G",
        ["E3.SortOpaqueByMaterial"] = "G",
        ["E5.PauseRaidGc"] = "GC",
    };

    public static IReadOnlyList<string> BlockersOf(string id)
        => id != null && ModBlockers.TryGetValue(id, out var g) ? g : None;

    public static string TushonkaOwnerOf(string id)
        => id != null && TushonkaOwned.TryGetValue(id, out var o) ? o : null;

    /// <summary>위험 등급 A — 인게임 시험(PLAN-1.3.0 Task 7)을 통과하기 전까지 기본 끔 + "실험" 표시. 통과한 것은 여기서 뺍니다.</summary>
    private static readonly HashSet<string> Experimental = new HashSet<string>
    {
        "E1.EnableNativePatches", "E2.StaticLodCull", "E2.CullShadowProxies", "E2.OptimizeCullingManager",
        "E4.FinerPhysicsBroadphase", "E4.SkipUnusedHitTriggers", "E5.PauseRaidGc", "E4.CapRaidPhysics60Hz",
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
