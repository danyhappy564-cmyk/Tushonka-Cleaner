#nullable disable
using System.Collections.Generic;

namespace Tushonka.Cleaner;

/// <summary>기능을 누가 맡는지입니다. Original이면 우리 패치를 아예 설치하지 않습니다.</summary>
public enum FeatureOwner { Tushonka, Original, Disabled }

/// <summary>darkarchon(rootdarkarchon)의 원작 모드 하나에서 가져온 기능 하나입니다. Key가 null이면 원작이 있을 때 항상 원작이 맡습니다.</summary>
public sealed class DarkarchonFeature
{
    public string Id { get; }
    public string OriginalGuid { get; }
    public string OriginalName { get; }
    public string Section { get; }
    public string Key { get; }
    /// <summary>이 모드들 중 하나가 깔려 있으면 끄고 스위치를 잠그는 기능입니다(같은 화면 처리를 그쪽이 다시 짜거나, 원래 크기를 전제로 씁니다).</summary>
    public IReadOnlyList<string> BlockerGuids { get; }
    /// <summary>할리우드 FX·그래픽이 있으면 끄는 기능입니다(블룸·후처리를 할리우드가 다시 짭니다).</summary>
    public bool OffWithHollywood
    {
        get { foreach (var g in BlockerGuids) if (System.Array.IndexOf(DarkarchonCompat.HollywoodGuids, g) >= 0) return true; return false; }
    }

    public DarkarchonFeature(string id, string guid, string name, string section, string key, params string[] blockers)
    {
        Id = id; OriginalGuid = guid; OriginalName = name; Section = section; Key = key; BlockerGuids = blockers ?? new string[0];
    }
}

/// <summary>원작이 같이 깔렸을 때 겹치는 기능을 물려주는 규칙입니다(darkarchon이 허락하며 붙인 조건).</summary>
public static class DarkarchonCompat
{
    public const string PhysicsGuid = "com.rootdarkarchon.fuckthesephysics";
    public const string LoadingGuid = "com.rootdarkarchon.fuckthisloadingscreen";
    public const string FxGuid = "com.rootdarkarchon.fuckthesefx";
    public const string OpticsGuid = "com.rootdarkarchon.fucktheseoptics";
    public const string CullingGuid = "com.rootdarkarchon.fuckthisculling";
    public const string JitGuid = "com.rootdarkarchon.fuckthisjit";
    public static readonly string[] HollywoodGuids = { "com.janky.hollywoodfx", "com.janky.hollywoodgraphics" };
    /// <summary>TraceSix(matsixx)는 게임의 먼 그림자 마스크가 화면 크기 그대로일 때만 자기 광선 그림자와 합칩니다. F3가 마스크를 줄이면 그 연결이 끊깁니다.</summary>
    public const string TraceSixGuid = "com.matsix.tracesix";

    /// <summary>잠금 안내에 쓰는 모드 이름입니다.</summary>
    public static readonly IReadOnlyDictionary<string, string> BlockerNames = new Dictionary<string, string>
    {
        ["com.janky.hollywoodfx"] = "Hollywood FX",
        ["com.janky.hollywoodgraphics"] = "Hollywood Graphics",
        [TraceSixGuid] = "TraceSix",
    };

    private const string FxVanilla = "1. Vanilla Optimizations";

    public static readonly IReadOnlyList<DarkarchonFeature> Features = new[]
    {
        new DarkarchonFeature("P1", PhysicsGuid, "FuckThesePhysics", "Airdrop", "ReleaseLandedAirdrops"),
        new DarkarchonFeature("P2", PhysicsGuid, "FuckThesePhysics", "BTR", "ReleaseParkedSuspension"),
        new DarkarchonFeature("P3", PhysicsGuid, "FuckThesePhysics", "Tripwire", "ReleaseIdleTripwires"),
        new DarkarchonFeature("P4", PhysicsGuid, "FuckThesePhysics", "Movement", "SkipDisabledHeadExtrusion"),
        new DarkarchonFeature("P5", PhysicsGuid, "FuckThesePhysics", "Viewmodel", "InterpolateFixedTick"),
        new DarkarchonFeature("L1", LoadingGuid, "FuckThisLoadingScreen", null, null),
        new DarkarchonFeature("L2", LoadingGuid, "FuckThisLoadingScreen", null, null),
        new DarkarchonFeature("F1", FxGuid, "FuckTheseFX", FxVanilla, "Streets of Tarkov Glass Culling Fix"),
        new DarkarchonFeature("F2", FxGuid, "FuckTheseFX", FxVanilla, "Prism Auto Exposure Resolution (%)"),
        new DarkarchonFeature("F3", FxGuid, "FuckTheseFX", FxVanilla, "Distant Shadows Resolution Fix", TraceSixGuid),
        new DarkarchonFeature("F4", FxGuid, "FuckTheseFX", FxVanilla, "Ultimate Bloom Input Scale (%)", HollywoodGuids),
        new DarkarchonFeature("F5", FxGuid, "FuckTheseFX", FxVanilla, "Skip Neutral Effects Passes", HollywoodGuids),
        new DarkarchonFeature("O1", OpticsGuid, "FuckTheseOptics", null, null),
    };

    /// <summary>
    /// 원작이 있고 이 기능의 키가 있으면 원작. 원작이 있는데 우리가 아는 키가 하나도 안 맞으면 이름이 바뀐 것으로 보고 원작(두 번 패치 방지).
    /// 원작에 이 키만 없으면 그 기능이 없는 옛 버전이므로 우리. 원작이 없고 겹치는 그래픽 모드(할리우드·TraceSix)가 막으면 끔.
    /// </summary>
    public static FeatureOwner Decide(bool originalLoaded, bool originalHasKey, bool originalAnyKeyMatched, bool blocked)
    {
        if (originalLoaded && (originalHasKey || !originalAnyKeyMatched)) return FeatureOwner.Original;
        return blocked ? FeatureOwner.Disabled : FeatureOwner.Tushonka;
    }

    /// <summary>깔려 있는 첫 차단 모드의 이름입니다. 없으면 null.</summary>
    public static string BlockedBy(DarkarchonFeature f, System.Func<string, bool> installed)
    {
        foreach (var g in f.BlockerGuids)
            if (installed(g)) return BlockerNames.TryGetValue(g, out var n) ? n : g;
        return null;
    }

    public static DarkarchonFeature Find(string id)
    {
        foreach (var f in Features) if (f.Id == id) return f;
        return null;
    }
}

/// <summary>조준경 카메라 정리(FuckTheseOptics OpticCameraGuard)의 프레임 세기입니다. 쓸 수 없는 조준경이 3프레임 이어지면 바로잡습니다.</summary>
public sealed class OpticGuardCounter
{
    public const int BadFramesBeforeCorrection = 3;
    private int bad;

    /// <summary>true를 돌려주면 지금 카메라를 끕니다.</summary>
    public bool Step(bool sightUsable)
    {
        if (sightUsable) { bad = 0; return false; }
        if (++bad < BadFramesBeforeCorrection) return false;
        bad = 0;
        return true;
    }

    public void Reset() => bad = 0;
}
