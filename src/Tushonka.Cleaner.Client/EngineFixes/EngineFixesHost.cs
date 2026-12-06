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
        internal const string Version = "0.21.1";
        internal const string DisplayVersion = "0.21.1 (in Tushonka Cleaner)";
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
            host.AddComponent<Plugin>();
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
