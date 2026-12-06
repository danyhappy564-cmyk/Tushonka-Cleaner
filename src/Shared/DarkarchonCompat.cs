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

public enum KnownModEffect { Handover, Lock, Alongside }

/// <summary>웹에 '감지한 다른 모드'로 보여 줄 모드 하나와, 그 모드가 있을 때 투숀카가 어떻게 하는지입니다.</summary>
public sealed class KnownMod
{
    public string Guid { get; }
    public string Name { get; }
    public KnownModEffect Effect { get; }
    public string Ko { get; }
    public string En { get; }

    public KnownMod(string guid, string name, KnownModEffect effect, string ko, string en)
    {
        Guid = guid; Name = name; Effect = effect; Ko = ko; En = en;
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

    /// <summary>
    /// 웹 '감지한 다른 모드'에 보이는 모드들입니다. Handover = darkarchon 원작(겹치는 기능을 넘김, 문구는 실제 담당으로 만듦),
    /// Lock = 투숀카 기능 일부를 끔, Alongside = 코드를 확인했고 겹치지 않아 같이 씀.
    /// </summary>
    public static readonly IReadOnlyList<KnownMod> KnownMods = new[]
    {
        new KnownMod(PhysicsGuid, "FuckThesePhysics", KnownModEffect.Handover, "", ""),
        new KnownMod(LoadingGuid, "FuckThisLoadingScreen", KnownModEffect.Handover, "", ""),
        new KnownMod(FxGuid, "FuckTheseFX", KnownModEffect.Handover, "", ""),
        new KnownMod(OpticsGuid, "FuckTheseOptics", KnownModEffect.Handover, "", ""),
        new KnownMod(CullingGuid, "FuckThisCulling", KnownModEffect.Alongside,
            "겹치는 기능이 없어 같이 씁니다. 이 모드의 가림 기능이 켜져 있으면 스트리트 유리 가림(F1)이 양보합니다.",
            "Nothing overlaps, so both run. While its culling is on, the Streets glass culling fix (F1) steps aside."),
        new KnownMod(JitGuid, "FuckThisJIT", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod("com.janky.hollywoodfx", "Hollywood FX", KnownModEffect.Lock,
            "블룸 입력 축소(F4)와 화면 효과 건너뛰기(F5)를 끕니다. 이 모드가 블룸·후처리를 다시 짭니다.",
            "Bloom input scaling (F4) and effect skipping (F5) are off: this mod rebuilds bloom and post-processing."),
        new KnownMod("com.janky.hollywoodgraphics", "Hollywood Graphics", KnownModEffect.Lock,
            "블룸 입력 축소(F4)와 화면 효과 건너뛰기(F5)를 끕니다. 이 모드가 블룸·후처리를 다시 짭니다.",
            "Bloom input scaling (F4) and effect skipping (F5) are off: this mod rebuilds bloom and post-processing."),
        new KnownMod(TraceSixGuid, "TraceSix", KnownModEffect.Lock,
            "먼 그림자 수정(F3)을 끕니다. TraceSix는 원래 크기의 먼 그림자 정보에 자기 그림자를 합칩니다.",
            "The distant shadow fix (F3) is off: TraceSix merges its own shadows into the full-size distant shadow mask."),
        new KnownMod("com.epicrangetime.projectrefresh", "Project Refresh", KnownModEffect.Alongside,
            "겹치는 기능이 없습니다. 스트리트 유리 가림(F1)이 이 모드가 바꾼 창문도 유리로 처리합니다.",
            "Nothing overlaps. The Streets glass culling fix (F1) also handles the windows this mod swaps in."),
        new KnownMod("com.Amanda.Graphics", "Amands's Graphics", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod("com.matsix.cloudsix", "CloudSix", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod("com.matsix.fogsix", "FogSix", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod("com.matsix.pomsix", "POMSix", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod("com.matsix.aosix", "AOSix", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod("com.matsix.reflectsix", "ReflectSix", KnownModEffect.Alongside, "겹치는 기능이 없어 같이 씁니다.", "Nothing overlaps, so both run."),
        new KnownMod(OpticGuardPolicy.PipDisablerGuid, "PiP-Disabler", KnownModEffect.Alongside,
            "이 모드가 켜져 있는 동안 남은 조준경 카메라 끄기(O1)가 쉽니다. 조준경 카메라는 이 모드가 직접 관리합니다.",
            "While this mod is on, the leftover scope camera fix (O1) pauses: this mod manages the scope camera itself."),
        // 1.3.0 EngineFixes(E1~E7). 근거: 지식 저장소 COMPAT-1.3.0-enginefixes.md
        new KnownMod(EngineFixesCompat.OriginalGuid, "EngineFixes", KnownModEffect.Handover,
            "원작이 깔려 있어 E1~E7 전부를 원작이 맡습니다(투숀카는 설치하지 않음). 원작에서 켜 둔 같은 일(에어드랍·꺼진 충돌체·텍스처 스트리밍·먼 그림자 멈춤·화면 효과 건너뛰기)은 투숀카 쪽 기능도 원작에 넘깁니다.",
            "The original is installed, so it handles all of E1-E7 (Tushonka installs none of them). Where the original has the same work switched on (airdrops, disabled colliders, texture streaming, idle distant shadows, effect skipping), the matching Tushonka feature steps aside too."),
        new KnownMod(EngineFixesCompat.SmoothieGuid, "Smoothie", KnownModEffect.Lock,
            "E1~E7을 전부 끕니다(같은 엔진 처리를 고칩니다).", "E1-E7 are all off (it changes the same engine work)."),
        new KnownMod("com.tarkin.ladders", "Ladders", KnownModEffect.Lock,
            "E4 뛰어넘기 검사 줄이기를 끕니다(사다리가 그 계산 결과를 씁니다).", "E4 vaulting check trimming is off (ladders read that result)."),
        new KnownMod("com.odt.betterclimbing", "BetterClimbing", KnownModEffect.Lock,
            "E4 뛰어넘기 검사 줄이기를 끕니다.", "E4 vaulting check trimming is off."),
        new KnownMod("com.manimal.icebreaker", "Icebreaker", KnownModEffect.Alongside,
            "E4 맵 충돌 격자 촘촘하게는 쇄빙선 맵에서만 쉽니다(그 맵은 모드가 격자를 직접 깝니다). 다른 맵은 그대로 씁니다.",
            "E4 finer map collision grid only steps aside on the Icebreaker map (that mod lays out its own grid there). Other maps keep it."),
        new KnownMod("com.acidphantasm.brightlasers", "Bright Lasers", KnownModEffect.Lock,
            "E4 전투 물리 중 레이저 부분만 끕니다.", "Only the laser part of E4 combat physics is off."),
    };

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

/// <summary>
/// PiP-Disabler(Fiodor)는 조준하는 동안 조준경 부품(OpticSight)을 일부러 꺼 두고, 꺼짐 알림도 막은 채 조준경 카메라 오브젝트를 켜 둡니다.
/// O1은 그 상태를 '쓸 수 없는 조준경으로 남은 카메라'로 보고 카메라를 꺼 버려, 조준 화면이 돌리는 방향을 따라오지 못했습니다(1.2.0, 11-30 제보).
/// 그래서 PiP-Disabler가 켜져 있는 동안 O1은 쉽니다. PiP-Disabler를 F12에서 끄면(바닐라 PiP) O1은 원래대로 돕니다.
/// </summary>
public static class OpticGuardPolicy
{
    public const string PipDisablerGuid = "com.fiodor.pipdisabler";

    /// <summary>pipDisablerOn이 null이면 설정을 못 읽은 것이므로(이름이 바뀐 버전 등) 안전하게 쉽니다.</summary>
    public static bool StepAside(bool pipDisablerLoaded, bool? pipDisablerOn) => pipDisablerLoaded && pipDisablerOn != false;
}
