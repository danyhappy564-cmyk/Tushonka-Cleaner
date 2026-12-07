// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace Tushonka.Cleaner.Client.Darkarchon
{
    /// <summary>
    /// darkarchon의 원작 모드가 같이 깔렸는지 시작 때 한 번 보고, 기능마다 누가 맡을지 정합니다.
    /// 원작이 맡는 기능은 우리 패치를 아예 설치하지 않습니다(같은 함수를 두 번 고치면 원작의 IL 검사가 실패합니다).
    /// CleanerPlugin에 SoftDependency가 걸려 있어 원작의 Awake(설정 Bind)가 우리보다 먼저 끝납니다.
    /// </summary>
    internal static class DarkarchonGate
    {
        private static readonly Dictionary<string, FeatureOwner> Owners = new Dictionary<string, FeatureOwner>();
        private static readonly Dictionary<string, string> Versions = new Dictionary<string, string>();
        private static bool decided;
        /// <summary>겹치는 그래픽 모드 때문에 끈 기능과 그 모드 이름입니다.</summary>
        private static readonly Dictionary<string, string> BlockedBy = new Dictionary<string, string>();
        internal static bool Hollywood { get; private set; }
        internal static bool FikaHeadless { get; private set; }

        internal static void Decide(ManualLogSource log)
        {
            if (decided) return;
            decided = true;
            foreach (var guid in DarkarchonCompat.HollywoodGuids) if (Chainloader.PluginInfos.ContainsKey(guid)) Hollywood = true;
            FikaHeadless = Chainloader.PluginInfos.ContainsKey("com.fika.headless");

            var anyMatched = new Dictionary<string, bool>();
            foreach (var f in DarkarchonCompat.Features)
            {
                var config = OriginalConfig(f.OriginalGuid);
                if (config == null || f.Key == null) continue;
                if (config.ContainsKey(new ConfigDefinition(f.Section, f.Key))) anyMatched[f.OriginalGuid] = true;
            }

            foreach (var f in DarkarchonCompat.Features)
            {
                bool loaded = Chainloader.PluginInfos.ContainsKey(f.OriginalGuid);
                var config = OriginalConfig(f.OriginalGuid);
                bool hasKey = loaded && (f.Key == null || (config != null && config.ContainsKey(new ConfigDefinition(f.Section, f.Key))));
                bool matched = f.Key == null || anyMatched.ContainsKey(f.OriginalGuid);
                string blocker = DarkarchonCompat.BlockedBy(f, Chainloader.PluginInfos.ContainsKey);
                Owners[f.Id] = DarkarchonCompat.Decide(loaded, hasKey, matched, blocker != null);
                if (blocker != null && Owners[f.Id] == FeatureOwner.Disabled) BlockedBy[f.Id] = blocker;
            }

            foreach (var guid in new[] { DarkarchonCompat.PhysicsGuid, DarkarchonCompat.LoadingGuid, DarkarchonCompat.FxGuid, DarkarchonCompat.OpticsGuid, DarkarchonCompat.CullingGuid, DarkarchonCompat.JitGuid })
            {
                if (!Chainloader.PluginInfos.TryGetValue(guid, out var info)) continue;
                Versions[guid] = info.Metadata.Version.ToString();
                bool known = guid != DarkarchonCompat.CullingGuid && guid != DarkarchonCompat.JitGuid;
                log.LogInfo($"[darkarchon] {info.Metadata.Name} {info.Metadata.Version} detected" +
                            (known ? (anyMatched.ContainsKey(guid) || NoKeys(guid) ? "" : " (none of its known settings found: it keeps all of its features)") : " (used side by side, nothing overlaps)"));
            }

            // 1.3.0: 원작 EngineFixes가 같은 함수를 고치는 기능은, 원작 쪽 설정이 켜져 있으면 원작에 넘깁니다(12-06 공존 시험에서 이중 설치 확인).
            bool efLoaded = Chainloader.PluginInfos.ContainsKey(EngineFixesCompat.OriginalGuid);
            var efConfig = OriginalConfig(EngineFixesCompat.OriginalGuid);
            foreach (var o in EngineFixesCompat.OriginalOverlaps)
            {
                if (!Owners.TryGetValue(o.TushonkaId, out var owner) || owner != FeatureOwner.Tushonka) continue;
                if (!EngineFixesCompat.OriginalTakesOver(efLoaded, ReadBool(efConfig, o.Section, o.Key), ReadBool(efConfig, o.Section, o.MasterKey))) continue;
                Owners[o.TushonkaId] = FeatureOwner.Original;
                TakenByEngineFixes.Add(o.TushonkaId);
            }
            if (TakenByEngineFixes.Count > 0)
                log.LogInfo("[darkarchon] original EngineFixes handles the same work, Tushonka steps aside for: " + string.Join(" ", TakenByEngineFixes));

            // 1.3.1: 텍스처 스트리밍은 기본으로 투숀카 안의 E3(원작 EngineFixes 코드)이 맡고 L2는 통째로 쉽니다(사용자 결정 12-08).
            bool smoothie = Chainloader.PluginInfos.ContainsKey(EngineFixesCompat.SmoothieGuid);
            if (Owners.TryGetValue("L2", out var l2Owner) && l2Owner == FeatureOwner.Tushonka
                && EngineFixesCompat.L2YieldsToE3(EngineFixesCompat.MipChoice, efLoaded, smoothie))
            {
                Owners["L2"] = FeatureOwner.Disabled;
                TakenByE3 = true;
                log.LogInfo("[darkarchon] L2 texture streaming is off: E3 (EngineFixes texture streaming inside Tushonka) handles it. Turn 'E3 GraphicsRaid / Use EngineFixes texture streaming' OFF for the 1.3.0 behavior.");
            }

            var parts = new List<string>();
            foreach (var f in DarkarchonCompat.Features) parts.Add(f.Id + "=" + Owners[f.Id]);
            log.LogInfo("[darkarchon] feature owners: " + string.Join(" ", parts) + (BlockedBy.Count > 0 ? " (off for overlapping graphics mods: " + string.Join(", ", BlockedBy) + ")" : ""));
        }

        private static bool NoKeys(string guid)
        {
            foreach (var f in DarkarchonCompat.Features) if (f.OriginalGuid == guid && f.Key != null) return false;
            return true;
        }

        /// <summary>원작 EngineFixes에 넘긴 기능 id입니다(안내 문구를 원작 EngineFixes 이름으로).</summary>
        private static readonly HashSet<string> TakenByEngineFixes = new HashSet<string>();

        /// <summary>1.3.1: L2를 투숀카 안의 E3 텍스처 스트리밍에 넘겼는지.</summary>
        internal static bool TakenByE3 { get; private set; }

        /// <summary>원작 설정 한 줄의 켜짐 값. 원작이 없거나 그 줄이 없으면 null.</summary>
        private static bool? ReadBool(ConfigFile config, string section, string key)
        {
            if (config == null) return null;
            var d = new ConfigDefinition(section, key);
            return config.ContainsKey(d) && config[d].BoxedValue is bool b ? b : (bool?)null;
        }

        private static ConfigFile OriginalConfig(string guid) =>
            Chainloader.PluginInfos.TryGetValue(guid, out var info) && info.Instance is BaseUnityPlugin plugin ? plugin.Config : null;

        internal static FeatureOwner Owner(string id) => Owners.TryGetValue(id, out var o) ? o : FeatureOwner.Tushonka;

        internal static bool Ours(string id) => Owner(id) == FeatureOwner.Tushonka;

        /// <summary>F12·웹에 붙이는 안내입니다. 우리가 맡으면 빈 문자열.</summary>
        internal static string OwnerText(string id, bool korean)
        {
            var f = DarkarchonCompat.Find(id);
            switch (Owner(id))
            {
                case FeatureOwner.Original when TakenByEngineFixes.Contains(id):
                    return korean ? "원작 EngineFixes가 같은 일을 맡는 중(그쪽 설정을 따름)" : "Handled by the original EngineFixes (its own settings apply)";
                case FeatureOwner.Original:
                    return korean ? $"{f.OriginalName}가 맡는 중(그쪽 설정을 따름)" : $"Handled by {f.OriginalName} (its own settings apply)";
                case FeatureOwner.Disabled when id == "L2" && TakenByE3:
                    return korean ? "E3 텍스처 스트리밍(EngineFixes 방식)이 맡는 중 — 'E3 텍스처 스트리밍을 EngineFixes 방식으로'를 끄면 다시 L2가 맡음(재시작)"
                                  : "Handled by E3 texture streaming (EngineFixes) — turn 'Use EngineFixes texture streaming' OFF to use L2 again (restart)";
                case FeatureOwner.Disabled:
                    BlockedBy.TryGetValue(id, out var by);
                    by = by ?? "?";
                    return korean ? $"{by} 사용 중이라 끔(화면 처리가 겹침)" : $"Off because {by} is installed (overlapping rendering)";
                default:
                    return "";
            }
        }
    }
}
