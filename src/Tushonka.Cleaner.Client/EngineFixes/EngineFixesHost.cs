// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using Tushonka.Cleaner.Client.EngineFixes.Config;
using Tushonka.Cleaner.Client.EngineFixes.Core;

namespace Tushonka.Cleaner.Client.EngineFixes
{
    /// <summary>원작 빌드가 만들던 ModInfo 대신입니다(Harmony id·로그 이름).</summary>
    internal static class ModInfo
    {
        internal const string Guid = "com.tushonka.cleaner.enginefixes";
        internal const string Name = "EngineFixes";
        internal const string Author = "ODT";
        internal const string Version = "0.26.0";
        internal const string DisplayVersion = "0.26.0 (in Tushonka Cleaner)";
    }

    /// <summary>
    /// 투숀카와 원작 EngineFixes 코드 사이의 연결부(1.3.0)입니다. 설정을 투숀카 cfg에 묶고, 원작·Smoothie가 없을 때만
    /// 원작 Plugin(이제 컴포넌트)을 붙이며, 맡지 않는 기능은 원작의 '사용 불가' 표시로 끄고 F12·웹에서 잠급니다.
    /// </summary>
    internal static class EngineFixesHost
    {
        /// <summary>텍스처 스트리밍(MipStreamingFix + 네이티브 밉 패치)을 우리가 설치하는지. L2와 같은 메서드를 고치므로 둘 중 하나만.</summary>
        internal static bool MipOurs => EngineFixesGate.Ours("E3.FixMipStreaming");

        internal static void Start(GameObject host, ConfigFile config, ManualLogSource log)
        {
            Settings.Init(config);
            if (EngineFixesGate.DetectOnly(log))
            {
                // 원작이나 Smoothie가 있음: 패치는 하나도 설치하지 않고 설정 줄만 잠가 둡니다.
                MarkLocks();
                return;
            }
            Plugin.HostLog = log;
            Plugin.HostConfig = config;
            host.AddComponent<Plugin>(); // Awake가 여기서 바로 돌며 잠금(MarkLocks)까지 끝냅니다.
        }

        /// <summary>E1~E7 설정을 투숀카 F12·웹 목록에 한국어 이름·분류로 올립니다. 잠긴 줄은 담당을, 위험 기능은 "실험"을 이름에 붙입니다.</summary>
        internal static void AdoptToMenu()
        {
            var menu = Performance.ServerSettingsMenu.Instance;
            if (menu == null) return;
            Settings.UnhideTushonkaKeys();
            int adopted = 0;
            foreach (var f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!(f.GetValue(null) is ConfigEntryBase entry))
                {
                    if (!f.IsLiteral) Plugin.HostLog?.LogInfo("[EngineFixes] menu: skipped unbound " + f.Name);
                    continue;
                }
                string section = entry.Definition.Section;
                if (section.Length < 2 || section[0] != 'E' || !EngineFixesTexts.Ko.TryGetValue(f.Name, out var t)) continue;
                adopted++;
                int cat = section[1] - '1';
                if (cat < 0 || cat >= EngineFixesTexts.Categories.Length) continue;
                string id = section.Substring(0, 2) + "." + f.Name;
                string nameKo = t.Name, nameEn = entry.Definition.Key;
                if (EngineFixesCompat.IsExperimental(id)) { nameKo += EngineFixesTexts.ExperimentalKo; nameEn += EngineFixesTexts.ExperimentalEn; }
                // 잠금 안내는 이 PC 상태라 화면 이름에만 붙입니다(빌드에 넣는 설정 목록에는 섞지 않음, 1.2.0 규칙).
                string lockKo = "", lockEn = "";
                if (!EngineFixesGate.Ours(id))
                {
                    lockKo = " — " + EngineFixesGate.OwnerText(id, true);
                    lockEn = " — " + EngineFixesGate.OwnerText(id, false);
                }
                int order = 0;
                foreach (object tag in entry.Description.Tags ?? new object[0])
                    if (tag is ConfigurationManagerAttributes a)
                    {
                        a.DispName = nameEn;
                        if (a.Order.HasValue) order = a.Order.Value;
                    }
                Performance.PerformanceModule.Instance?.AddSettings(new[] { entry });
                menu.Adopt(entry, EngineFixesTexts.Categories[cat].Ko, EngineFixesTexts.Categories[cat].En, nameKo, t.Desc + EngineFixesTexts.Credit, order, lockKo, lockEn);
                if (!menu.ClientEntries.Exists(c => ReferenceEquals(c.Entry, entry))) Plugin.HostLog?.LogWarning("[EngineFixes] menu: not listed " + f.Name);
            }
            Plugin.HostLog?.LogInfo("[EngineFixes] menu: " + adopted + " settings listed");
        }

        /// <summary>Settings의 모든 설정 줄마다 담당을 보고, 우리가 맡지 않으면 원작 방식으로 '사용 불가' + F12·웹 잠금.</summary>
        internal static void MarkLocks()
        {
            foreach (var f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!(f.GetValue(null) is ConfigEntryBase entry)) continue;
                string section = entry.Definition.Section;
                if (section.Length < 2 || section[0] != 'E') continue;
                string id = section.Substring(0, 2) + "." + f.Name;
                if (EngineFixesGate.Ours(id)) continue;
                RuntimeGate.MarkUnavailable(entry, EngineFixesGate.OwnerText(id, false));
                foreach (object tag in entry.Description.Tags ?? new object[0])
                    if (tag is ConfigurationManagerAttributes a) a.ReadOnly = true;
            }
        }
    }
}
