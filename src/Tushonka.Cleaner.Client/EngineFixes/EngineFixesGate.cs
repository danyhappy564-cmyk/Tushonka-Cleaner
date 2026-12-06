// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using BepInEx.Logging;

namespace Tushonka.Cleaner.Client.EngineFixes
{
    /// <summary>
    /// 1.3.0 EngineFixes(E1~E7) 기능마다 누가 맡는지 시작 때 정합니다(DarkarchonGate와 같은 구조).
    /// 원작 EngineFixes가 있으면 전부 원작, Smoothie가 있으면 전부 끔, 엔진 빌드가 다르면 E1 끔,
    /// 겹치는 다른 모드·투숀카 기존 기능이 있으면 그 기능만 끔. 맡지 않는 기능은 패치를 아예 설치하지 않습니다.
    /// Fika 헤드리스 양보는 원작 코드가 스스로 하므로(원작 그대로 옮김) 여기서는 보지 않습니다.
    /// </summary>
    internal static class EngineFixesGate
    {
        private static readonly Dictionary<string, (FeatureOwner owner, EfBlock why)> Cache = new Dictionary<string, (FeatureOwner, EfBlock)>();
        private static bool decided;
        private static bool engineBuildOk = true;
        internal static bool OriginalLoaded { get; private set; }
        internal static bool SmoothieLoaded { get; private set; }

        private static readonly Dictionary<string, string> ModNames = new Dictionary<string, string>
        {
            ["com.tarkin.ladders"] = "Ladders",
            ["com.odt.betterclimbing"] = "BetterClimbing",
            ["com.manimal.icebreaker"] = "Icebreaker",
            ["com.acidphantasm.brightlasers"] = "Bright Lasers",
        };

        private static readonly Dictionary<string, (string ko, string en)> OursNames = new Dictionary<string, (string, string)>
        {
            ["C1"] = ("C1 메뉴 영상 멈춤", "C1 menu video pause"),
            ["C2"] = ("C2 에어드랍 물리", "C2 airdrop physics"),
            ["P4"] = ("P4 꺼진 머리 충돌 계산 건너뛰기", "P4 disabled head extrusion skip"),
            ["L2"] = ("L2 텍스처 스트리밍", "L2 texture streaming"),
            ["F3"] = ("F3 먼 그림자", "F3 distant shadows"),
            ["F5"] = ("F5 빈 화면 효과", "F5 idle screen effects"),
            ["G"] = ("그래픽 단계", "graphics stage"),
            ["GC"] = ("RAM 정리 GC", "RAM cleaner GC"),
        };

        /// <summary>시작 때 한 번 부릅니다. <paramref name="engineBuildMatches"/>는 원작 BuildVerifier 결과(엔진 DLL 빌드 ID 일치).</summary>
        internal static void Decide(ManualLogSource log, bool engineBuildMatches)
        {
            if (decided) return;
            decided = true;
            engineBuildOk = engineBuildMatches;
            OriginalLoaded = Chainloader.PluginInfos.TryGetValue(EngineFixesCompat.OriginalGuid, out var orig);
            SmoothieLoaded = Chainloader.PluginInfos.ContainsKey(EngineFixesCompat.SmoothieGuid);
            if (OriginalLoaded)
                log.LogInfo($"[EngineFixes] original {orig.Metadata.Name} {orig.Metadata.Version} detected: it handles all of E1-E7, Tushonka installs none of them");
            else if (SmoothieLoaded)
                log.LogInfo("[EngineFixes] Smoothie detected: E1-E7 are all off");
            else if (!engineBuildOk)
                log.LogInfo("[EngineFixes] engine build differs from the one E1 was made for: E1 native patches are off, E2-E7 keep working");
            foreach (var g in EngineFixesCompat.AllBlockerGuids())
                if (Chainloader.PluginInfos.ContainsKey(g))
                    log.LogInfo($"[EngineFixes] {(ModNames.TryGetValue(g, out var n) ? n : g)} detected: overlapping E features stay off");
        }

        /// <summary>원작이나 Smoothie가 있으면 그 자리에서 판정을 끝내고 true(원작 Plugin을 붙이지 않음). 없으면 false — 판정은 엔진 빌드 확인 뒤 원작 Plugin.Awake가 합니다.</summary>
        internal static bool DetectOnly(ManualLogSource log)
        {
            bool original = Chainloader.PluginInfos.ContainsKey(EngineFixesCompat.OriginalGuid);
            bool smoothie = Chainloader.PluginInfos.ContainsKey(EngineFixesCompat.SmoothieGuid);
            if (!original && !smoothie) return false;
            Decide(log, true);
            return true;
        }

        internal static (FeatureOwner owner, EfBlock why) Decision(string id)
        {
            if (Cache.TryGetValue(id, out var d)) return d;
            bool blocked = false;
            foreach (var g in EngineFixesCompat.BlockersOf(id)) if (Chainloader.PluginInfos.ContainsKey(g)) { blocked = true; break; }
            d = EngineFixesCompat.Decide(OriginalLoaded, SmoothieLoaded, blocked, EngineFixesCompat.TushonkaOwnerOf(id) != null,
                false, EngineFixesCompat.IsNative(id), engineBuildOk);
            Cache[id] = d;
            return d;
        }

        internal static FeatureOwner Owner(string id) => Decision(id).owner;

        internal static bool Ours(string id) => Owner(id) == FeatureOwner.Tushonka;

        /// <summary>F12·웹에 붙이는 안내입니다. 우리가 맡으면 빈 문자열.</summary>
        internal static string OwnerText(string id, bool korean)
        {
            var (owner, why) = Decision(id);
            if (owner == FeatureOwner.Original)
                return korean ? "원작 EngineFixes가 맡는 중(그쪽 설정을 따름)" : "Handled by the original EngineFixes (its own settings apply)";
            switch (why)
            {
                case EfBlock.Smoothie:
                    return korean ? "Smoothie 사용 중이라 끔" : "Off because Smoothie is installed";
                case EfBlock.EngineBuild:
                    return korean ? "이 게임 버전에서는 꺼짐(엔진 빌드가 다름)" : "Off on this game version (different engine build)";
                case EfBlock.OtherMod:
                    foreach (var g in EngineFixesCompat.BlockersOf(id))
                        if (Chainloader.PluginInfos.ContainsKey(g))
                        {
                            string n = ModNames.TryGetValue(g, out var nm) ? nm : g;
                            return korean ? $"{n} 사용 중이라 끔(같은 게임 처리를 고침)" : $"Off because {n} is installed (it changes the same game code)";
                        }
                    return korean ? "다른 모드와 겹쳐 끔" : "Off: overlaps another mod";
                case EfBlock.TushonkaExisting:
                    var o = EngineFixesCompat.TushonkaOwnerOf(id);
                    var (ko, en) = OursNames.TryGetValue(o, out var t) ? t : (o, o);
                    return korean ? $"투숀카 기존 기능({ko})이 맡음" : $"Handled by Tushonka's existing {en}";
                default:
                    return "";
            }
        }
    }
}
