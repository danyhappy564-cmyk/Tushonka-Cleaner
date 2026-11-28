// SPDX-License-Identifier: GPL-3.0-only
using System;
using BepInEx.Configuration;

namespace Tushonka.Cleaner.Client.Darkarchon
{
    /// <summary>darkarchon 기능의 투숀카 설정입니다. 이름·설명은 한/영 둘 다 F12·웹에 나갑니다.</summary>
    internal static class DarkarchonSettings
    {
        internal delegate ConfigEntry<bool> BoolBinder(string section, string key, int order, string nameKo, string nameEn, string descKo, string descEn, string ownerId);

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
