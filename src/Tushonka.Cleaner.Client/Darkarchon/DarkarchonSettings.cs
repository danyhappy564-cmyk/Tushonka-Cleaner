// SPDX-License-Identifier: GPL-3.0-only
using System;
using BepInEx.Configuration;

namespace Tushonka.Cleaner.Client.Darkarchon
{
    /// <summary>darkarchon 기능의 투숀카 설정입니다. 이름·설명은 한/영 둘 다 F12·웹에 나갑니다.</summary>
    internal static class DarkarchonSettings
    {
        internal delegate ConfigEntry<bool> BoolBinder(string section, string key, int order, string nameKo, string nameEn, string descKo, string descEn, string ownerId);

        /// <summary>ServerSettingsMenu의 Bind(분류·한영 이름·잠금)를 그대로 쓰는 창구입니다.</summary>
        internal interface IBinder
        {
            ConfigEntry<T> Bind<T>(string catKo, string catEn, string section, string key, T defaultValue, int order,
                string nameKo, string nameEn, string descKo, string descEn, AcceptableValueBase range, string ownerId);
        }

        internal static ConfigEntry<bool> Btr, Tripwire, HeadExtrusion, ViewmodelInterp;
        internal static ConfigEntry<bool> LogGate, VerifyExtrusion, TracePose;

        private const string Credit = " darkarchon(rootdarkarchon)의 FuckThesePhysics에서 허락받아 가져왔습니다. FuckThesePhysics가 같이 깔려 있으면 그쪽이 맡고 여기 스위치는 잠깁니다.";
        private const string CreditEn = " Brought over from darkarchon's (rootdarkarchon) FuckThesePhysics with his permission. If FuckThesePhysics is installed it handles this and the switch here is locked.";

        internal static void BindPhysics(BoolBinder bind)
        {
            Btr = bind("P2 BtrSuspension", "Enabled", 40,
                "P2 멈춘 BTR 서스펜션 물리 빼기", "P2 Release a parked BTR's suspension physics",
                "삼림의 BTR은 서스펜션 물리가 켜진 뒤로는 완전히 멈춰 있어도 게임의 물리 목록에서 빠지지 않아, 맵 전체 물리 계산이 매 프레임 계속 돕니다. 켜면 BTR이 서고 서스펜션이 꺼질 때 목록에서 빼고, 다시 출발하면 게임이 알아서 다시 넣습니다. 다음 정지부터 적용됩니다. BTR을 그리는 모든 클라이언트(Fika 포함)에서 동작합니다." + Credit,
                "Once the Woods BTR's suspension physics has switched on, the game never takes it off its physics list even while the BTR stands still, so the whole map's physics keeps running every frame. With this on it is taken off when the BTR stops and its suspension switches off; the game adds it again when the BTR drives off. Applies from the next stop. Works on every client that renders the BTR, Fika included." + CreditEn,
                "P2");
            Tripwire = bind("P3 Tripwire", "Enabled", 30,
                "P3 설치된 트립와이어 물리 빼기", "P3 Release planted tripwires from physics",
                "파르티잔이 설치하는 트립와이어는 물리 충돌체로 되어 있어 하나만 있어도 레이드가 끝날 때까지 맵 전체 물리 계산이 돕니다. 켜면 목록에서 빼고 대신 매 프레임 플레이어·봇의 몸통이 선을 지나는지 직접 확인해, 지나면 게임의 원래 처리(봇 무시 확률·Fika 동작 포함)를 부릅니다. 쏘기·해체·타이머는 그대로입니다. 한 가지 차이: 플레이어·봇이 아닌 것(예: 선을 가로질러 열리는 문)은 물리 계산이 마침 돌 때만 선을 건드립니다." + Credit,
                "Partisan's tripwires are physics colliders, so a single one keeps the whole map's physics running until the raid ends. With this on they are taken off the list and every frame the mod checks whether a player's or bot's body crosses a wire, then calls the game's own walk-in handling (bot ignore chance and Fika behaviour included). Shooting, disarming and timers are unchanged. One difference: things that are not players or bots (a door swinging through the wire, say) only set it off while the physics step happens to be running." + CreditEn,
                "P3");
            HeadExtrusion = bind("P4 HeadExtrusion", "Enabled", 20,
                "P4 꺼진 머리 충돌체 계산 건너뛰기", "P4 Skip head collision for disabled colliders",
                "게임은 내 캐릭터를 뺀 모든 플레이어·봇의 머리 충돌체를 꺼 두는데, 그래도 매번 머리 밀어내기 충돌 계산을 빈 상자로 돌립니다. 켜면 충돌체가 꺼진 경우 계산을 건너뛰고 0을 씁니다(원래 결과도 0). 봇이 많을수록 이득이 큽니다." + Credit,
                "The game disables the head collider of every player and bot except yours, yet still runs the head push-out collision query each time with an empty box. With this on the query is skipped for disabled colliders and zero is used (the vanilla result is zero too). The more bots, the bigger the gain." + CreditEn,
                "P4");
            ViewmodelInterp = bind("P5 ViewmodelInterp", "Enabled", 10,
                "P5 1인칭 총·손 움직임 부드럽게(50Hz 보간)", "P5 Smooth first-person weapon motion (50 Hz interpolation)",
                "게임은 총·손의 흔들림·반동·숨쉬기·걸음 흔들림을 초당 50번만 계산해서 50fps가 넘으면 1인칭 화면이 계단처럼 떨립니다. 켜면 두 계산 사이를 이어 그려 떨림을 없앱니다. 그 대신 이 효과들이 최대 한 틱(약 20ms) 늦게 보이고, 사격은 보이는 총 자세를 따릅니다. 내 캐릭터에만 적용되고 Fika 헤드리스에서는 설치하지 않습니다." + Credit,
                "The game computes weapon and hand sway, recoil, breathing and walking bob only 50 times a second, so above 50 fps the first-person view judders in steps. With this on the motion is drawn between ticks, removing the judder. In exchange these effects show up to one tick (about 20 ms) later, and shots follow the displayed weapon pose. Only your own character; not installed on Fika headless." + CreditEn,
                "P5");
        }

        private const string FxCredit = " darkarchon(rootdarkarchon)의 FuckTheseFX 성능 부분을 허락받아 가져왔습니다. FuckTheseFX가 같이 깔려 있으면 그쪽이 맡고 여기 스위치는 잠깁니다.";
        private const string FxCreditEn = " The performance part of darkarchon's (rootdarkarchon) FuckTheseFX, brought over with his permission. If FuckTheseFX is installed it handles this and the switch here is locked.";
        private const string HollyKo = " 할리우드 FX·그래픽이 깔려 있으면 끕니다(그쪽이 블룸·후처리를 다시 짭니다).";
        private const string HollyEn = " Off while Hollywood FX/Graphics is installed (it rebuilds bloom and post-processing).";

        internal static ConfigEntry<bool> OpticGuardEnabled;

        internal static void BindFx(IBinder b)
        {
            const string ko = "13. 화면 효과 가볍게 (darkarchon)", en = "13. Lighter screen effects (darkarchon)";
            const string samplesKo = "많을수록 가장자리가 부드럽고 덜 깜박입니다. 25는 원래 값입니다.", samplesEn = "More samples smooth edges and reduce flicker. 25 is the native value.";
            Fx.Plugin.GlassCullingEnabled = b.Bind(ko, en, "F1 GlassCulling", "Enabled", true, 60,
                "F1 스트리트 유리 가림 고치기", "F1 Streets glass culling fix",
                "스트리트 오브 타르코프에서만 동작합니다. 게임이 가림 처리에서 빠뜨린 유리(차량 부품·창문·건물 안쪽)가 그 유리가 붙은 물체의 가림을 따르게 해서, 안 보이는 유리를 그리지 않습니다. 다른 맵에서는 하는 일이 없습니다. FuckThisCulling의 Hi-Z 가림이 켜져 있으면 그쪽이 이 유리를 직접 가리므로 건너뜁니다." + FxCredit,
                "Streets of Tarkov only. Glass the game leaves out of culling (vehicle parts, windows, building interiors) follows the culling of what it belongs to, so unseen glass is not drawn. Does nothing on other maps. Skipped while FuckThisCulling's Hi-Z culling is on, since that culls this glass itself." + FxCreditEn,
                null, "F1");
            Fx.Plugin.PrismExposurePercent = b.Bind(ko, en, "F2 PrismExposure", "Percent", 66, 50,
                "F2 자동 노출 측정 해상도(%)", "F2 Auto exposure sampling resolution (%)",
                "화면 밝기를 맞추는 자동 노출이 밝기를 재는 격자의 크기입니다(원래 격자 한 변 대비 %). 낮추면 밝기 측정만 덜 세밀해지고 화면 선명도·톤 매핑 해상도는 그대로입니다. 100%는 원래 그대로입니다." + FxCredit,
                "Size of the grid auto exposure samples brightness on, as a percentage of the original grid's side. Lower values only make brightness sampling coarser; scene sharpness and tone-mapping resolution stay the same. 100% is the original." + FxCreditEn,
                new AcceptableValueRange<int>(1, 100), "F2");
            Fx.Plugin.DistantShadowsEnabled = b.Bind(ko, en, "F3 DistantShadows", "Enabled", false, 40,
                "F3 먼 그림자 해상도 고치기", "F3 Distant shadow resolution fix",
                "먼 그림자 마스크를 아래 해상도로 그리고 거르기 표본 수를 아래 값으로 씁니다. 먼 그림자 가장자리를 다듬는 화질 수정이라 켜면 프레임이 맵에 따라 0~6% 줄어 기본은 끔입니다(1.3.0 측정: 스트리트 −6%, 세관 −3%, 공장 0). 끄면 게임의 원래 먼 그림자입니다. TraceSix가 깔려 있으면 끄고 잠급니다(TraceSix는 원래 크기의 먼 그림자 마스크에 자기 그림자를 합칩니다)." + FxCredit,
                "Draws the distant shadow mask at the resolution below and uses the filter sample counts below. It refines distant shadow edges, a quality fix that costs 0-6% FPS when on depending on the map (1.3.0: Streets −6%, Customs −3%, Factory 0), so it is off by default. Off keeps the game's original distant shadows. Off and locked while TraceSix is installed (TraceSix merges its own shadows into the full-size distant shadow mask)." + FxCreditEn,
                null, "F3");
            Fx.Plugin.DistantShadowResolution = b.Bind(ko, en, "F3 DistantShadows", "Resolution", Fx.Source.DistantShadows.DistantShadowMaskResolution.Half, 39,
                "F3 먼 그림자 해상도", "F3 Distant shadow resolution",
                "높을수록 먼 그림자 가장자리가 또렷하고, 낮을수록 부드럽습니다.", "Higher sharpens distant shadow edges; lower looks softer.", null, "F3");
            Fx.Plugin.DistantShadowSamplingEnabled = b.Bind(ko, en, "F3 DistantShadows", "AdjustFilterSamples", true, 38,
                "F3 먼 그림자 거르기 표본 수 바꾸기", "F3 Adjust distant shadow filter samples",
                "아래 표본 수를 씁니다. 끄면 게임의 원래 거르기입니다.", "Uses the sample counts below. Off restores the game's filtering.", null, "F3");
            Fx.Plugin.DistantShadowQuarterSamples = b.Bind(ko, en, "F3 DistantShadows", "QuarterSamples", 25, 37,
                "F3 1/4 해상도 표본 수", "F3 Quarter-resolution samples", samplesKo, samplesEn, new AcceptableValueRange<int>(1, 25), "F3");
            Fx.Plugin.DistantShadowHalfSamples = b.Bind(ko, en, "F3 DistantShadows", "HalfSamples", 12, 36,
                "F3 1/2 해상도 표본 수", "F3 Half-resolution samples", samplesKo, samplesEn, new AcceptableValueRange<int>(1, 25), "F3");
            Fx.Plugin.DistantShadowFullSamples = b.Bind(ko, en, "F3 DistantShadows", "FullSamples", 8, 35,
                "F3 전체 해상도 표본 수", "F3 Full-resolution samples", samplesKo, samplesEn, new AcceptableValueRange<int>(1, 25), "F3");
            Fx.Plugin.BloomInputScale = b.Bind(ko, en, "F4 BloomInput", "Percent", 50, 30,
                "F4 블룸 입력 크기(%)", "F4 Bloom input scale (%)",
                "빛 번짐(블룸) 효과가 읽는 화면의 크기입니다. 낮추면 빛 번짐·플레어가 조금 부드러워지고 화면 자체는 선명한 그대로입니다. 100%는 원래 그대로입니다." + HollyKo + FxCredit,
                "Size of the image the bloom effect reads. Lower values soften glow and flares a little while the scene stays sharp. 100% is the original." + HollyEn + FxCreditEn,
                new AcceptableValueRange<int>(25, 100), "F4");
            Fx.Plugin.SkipInactiveEffects = b.Bind(ko, en, "F5 SkipNeutralFx", "Enabled", true, 20,
                "F5 아무 변화 없는 화면 효과 건너뛰기", "F5 Skip screen effects that change nothing",
                "상태 효과(통증·출혈 등) 화면 효과가 아무 변화도 주지 않는 동안 매 프레임 화면을 복사하는 단계를 건너뜁니다. 효과가 실제로 있을 때와 일반 그리기는 그대로입니다." + HollyKo + FxCredit,
                "Skips the per-frame screen copies of status effects (pain, bleeding and so on) while they change nothing. Active effects and normal rendering are unchanged." + HollyEn + FxCreditEn,
                null, "F5");
            OpticGuardEnabled = b.Bind(ko, en, "O1 OpticCameraGuard", "Enabled", true, 10,
                "O1 남은 조준경 카메라 끄기", "O1 Turn off a leftover scope camera",
                "조준경 카메라는 화면 전체를 한 번 더 그립니다. 조준 중에 총을 바꾸거나 떨어뜨리거나 죽으면 게임이 이 카메라를 켜 둔 채로 남기는 경우가 있어서, 쓸 수 있는 조준경 없이 3프레임이 이어지면 게임이 조준경을 끌 때와 같은 방식으로 끕니다. 바로잡은 횟수는 로그에 남습니다. darkarchon(rootdarkarchon)의 FuckTheseOptics에서 허락받아 가져왔습니다. FuckTheseOptics가 같이 깔려 있으면 그쪽이 맡습니다. PiP-Disabler가 켜져 있는 동안에는 그 모드가 조준경 카메라를 맡으므로 쉽니다.",
                "The scope camera draws the whole scene a second time. Swapping or dropping the weapon or dying while aiming can leave it on, so after 3 frames with no usable sight it is turned off the same way the game does when a sight is disabled. The number of corrections goes to the log. Brought over from darkarchon's (rootdarkarchon) FuckTheseOptics with his permission. If FuckTheseOptics is installed it handles this. While PiP-Disabler is on it pauses, because that mod manages the scope camera.",
                null, "O1");
        }

        /// <summary>원작의 진단 키입니다. F12에 보이지 않고 cfg 파일에만 있습니다.</summary>
        internal static void BindPhysicsDebug(ConfigFile config)
        {
            var hidden = new ConfigurationManagerAttributes { Browsable = false };
            LogGate = config.Bind("Darkarchon.Debug", "LogPhysicsGate", false, new ConfigDescription("Log every physics step gate change (FuckThesePhysics diagnostics).", null, hidden));
            VerifyExtrusion = config.Bind("Darkarchon.Debug", "VerifyExtrusionSkip", false, new ConfigDescription("Run vanilla for skipped head extrusion calls and count non-zero results.", null, new ConfigurationManagerAttributes { Browsable = false }));
            TracePose = config.Bind("Darkarchon.Debug", "TraceViewmodelPose", false, new ConfigDescription("Record per-frame viewmodel pose rows for the physics report.", null, new ConfigurationManagerAttributes { Browsable = false }));
        }
    }
}
