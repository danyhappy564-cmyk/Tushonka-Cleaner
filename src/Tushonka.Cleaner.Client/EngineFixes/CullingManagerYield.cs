// SPDX-License-Identifier: GPL-3.0-only
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace Tushonka.Cleaner.Client.EngineFixes
{
    /// <summary>
    /// 12-07 Fuck 시리즈 제작자 공지: FuckThisCulling의 네이티브 CullingManager 상태 거울·측정 옵션이 켜져 있으면
    /// E2 '보이는지·조명 거리 판정 빠르게'(CullingManagerOpt)가 바닐라로 돌려줍니다. 그 옵션은 게임 중 바로 바뀌므로 매 프레임 봅니다.
    /// 설정 줄은 처음 한 번만 찾고, 그 뒤로는 ConfigEntry 값만 읽습니다(할당 없음).
    /// </summary>
    internal static class CullingManagerYield
    {
        // RefreshMainGate는 CullingJob 작업 스레드에서도 불림 → resolved는 모든 필드를 채운 뒤 마지막에 켠다(동시에 찾아도 결과가 같음).
        private static volatile bool resolved;
        private static bool loaded, lastYield;
        private static ConfigEntry<bool> mirror;
        private static ConfigEntry<bool>[] debug;
        internal static ManualLogSource Log;

        internal static bool Active
        {
            get
            {
                if (!resolved) Resolve();
                if (!loaded) return false;
                bool anyDebug = false;
                for (int i = 0; i < debug.Length; i++) if (debug[i] != null && debug[i].Value) { anyDebug = true; break; }
                bool y = EngineFixesCompat.CullingManagerYields(true, mirror?.Value, anyDebug);
                if (y != lastYield)
                {
                    lastYield = y;
                    Log?.LogInfo(y
                        ? "[EngineFixes] FuckThisCulling native CullingManager mirror/timing option is on: E2 'Speed up visibility and light range checks' hands CullingManager back"
                        : "[EngineFixes] FuckThisCulling native CullingManager options are off again: E2 'Speed up visibility and light range checks' resumes");
                }
                return y;
            }
        }

        private static void Resolve()
        {
            var keys = EngineFixesCompat.CullingManagerYieldKeys;
            var d = new ConfigEntry<bool>[keys.Length - 1];
            ConfigEntry<bool> m = null;
            bool l = Chainloader.PluginInfos.TryGetValue(EngineFixesCompat.CullingManagerYieldGuid, out var info) && info.Instance != null;
            if (l)
            {
                var cfg = info.Instance.Config;
                cfg.TryGetEntry(keys[0].Section, keys[0].Key, out m);
                for (int i = 1; i < keys.Length; i++) cfg.TryGetEntry(keys[i].Section, keys[i].Key, out d[i - 1]);
            }
            mirror = m; debug = d; loaded = l;
            resolved = true;
        }
    }
}
