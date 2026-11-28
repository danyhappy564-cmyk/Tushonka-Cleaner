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
    /// <summary>할리우드 FX·그래픽이 있으면 끄는 기능입니다(블룸·후처리를 할리우드가 다시 짭니다).</summary>
    public bool OffWithHollywood { get; }

    public DarkarchonFeature(string id, string guid, string name, string section, string key, bool offWithHollywood = false)
    {
        Id = id; OriginalGuid = guid; OriginalName = name; Section = section; Key = key; OffWithHollywood = offWithHollywood;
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
        new DarkarchonFeature("F3", FxGuid, "FuckTheseFX", FxVanilla, "Distant Shadows Resolution Fix"),
        new DarkarchonFeature("F4", FxGuid, "FuckTheseFX", FxVanilla, "Ultimate Bloom Input Scale (%)", offWithHollywood: true),
        new DarkarchonFeature("F5", FxGuid, "FuckTheseFX", FxVanilla, "Skip Neutral Effects Passes", offWithHollywood: true),
        new DarkarchonFeature("O1", OpticsGuid, "FuckTheseOptics", null, null),
    };

    /// <summary>
    /// 원작이 있고 이 기능의 키가 있으면 원작. 원작이 있는데 우리가 아는 키가 하나도 안 맞으면 이름이 바뀐 것으로 보고 원작(두 번 패치 방지).
    /// 원작에 이 키만 없으면 그 기능이 없는 옛 버전이므로 우리. 원작이 없고 할리우드가 막으면 끔.
    /// </summary>
    public static FeatureOwner Decide(bool originalLoaded, bool originalHasKey, bool originalAnyKeyMatched, bool hollywoodBlocks)
    {
        if (originalLoaded && (originalHasKey || !originalAnyKeyMatched)) return FeatureOwner.Original;
        return hollywoodBlocks ? FeatureOwner.Disabled : FeatureOwner.Tushonka;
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
