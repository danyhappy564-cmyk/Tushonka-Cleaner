// SPDX-License-Identifier: MIT
// Install order and error handling follow FuckThesePhysics 1.3.0 Plugin.Awake by rootdarkarchon (MIT, see NOTICE.md).
// Each feature is installed only when Tushonka owns it (DarkarchonGate); when FuckThesePhysics is installed it keeps its own.
using System;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace Tushonka.Cleaner.Client.Darkarchon.PhysicsFixes
{
    internal static class PhysicsModule
    {
        internal static ManualLogSource Log;
        private const string HarmonyBase = "com.zzap.tushonka.cleaner.darkarchon.physics";
        private static ConfigEntry<bool> logGate;
        private static bool installed;

        internal static void Install(ManualLogSource log, ConfigEntry<bool> airdrop, ConfigEntry<bool> btr, ConfigEntry<bool> tripwire,
            ConfigEntry<bool> extrusion, ConfigEntry<bool> viewmodel, ConfigEntry<bool> gateLog, ConfigEntry<bool> verifyExtrusion, ConfigEntry<bool> tracePose)
        {
            Log = log;
            logGate = gateLog;
            bool any = DarkarchonGate.Ours("P1") || DarkarchonGate.Ours("P2") || DarkarchonGate.Ours("P3") || DarkarchonGate.Ours("P4") || DarkarchonGate.Ours("P5");
            if (!any) { Log.LogInfo("[P] FuckThesePhysics handles every physics feature, nothing installed here."); return; }
            installed = true;
            // The step timer only measures; FuckThesePhysics installs its own when present, ours runs only if it is absent.
            if (!BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(DarkarchonCompat.PhysicsGuid))
            {
                try { SimulateTimer.Install(HarmonyBase); }
                catch (Exception error) { Log.LogWarning("[P] Physics step timer unavailable: " + error.Message); }
            }
            if (DarkarchonGate.Ours("P1"))
            {
                try { AirdropRelease.Install(HarmonyBase, airdrop); }
                catch (Exception error) { Log.LogWarning("[P1] Airdrop release unavailable: " + error.Message); }
            }
            if (DarkarchonGate.Ours("P2"))
            {
                try { BtrSuspensionRelease.Install(HarmonyBase, btr); }
                catch (Exception error) { Log.LogWarning("[P2] BTR suspension release unavailable: " + error.Message); }
            }
            if (DarkarchonGate.Ours("P3"))
            {
                try { TripwireRelease.Install(HarmonyBase, tripwire, gateLog); }
                catch (Exception error) { Log.LogWarning("[P3] Tripwire release unavailable: " + error.Message); }
            }
            if (DarkarchonGate.Ours("P4"))
            {
                try { DisabledExtrusionSkip.Install(HarmonyBase + ".extrusionskip", extrusion, verifyExtrusion); }
                catch (Exception error) { Log.LogWarning("[P4] Disabled-collider extrusion skip unavailable: " + error.Message); }
            }
            if (DarkarchonGate.Ours("P5"))
            {
                if (DarkarchonGate.FikaHeadless)
                    Log.LogInfo("[P5] Viewmodel interpolation skipped: Fika headless has no first-person viewmodel.");
                else
                {
                    const string interpolationId = HarmonyBase + ".viewmodelinterp";
                    try { ViewmodelInterpolation.Install(interpolationId, viewmodel); }
                    catch (Exception error) { Log.LogWarning("[P5] Viewmodel interpolation unavailable: " + error.Message); }
                    try { ViewmodelPoseTrace.Install(HarmonyBase + ".viewmodelpose", interpolationId, tracePose); }
                    catch (Exception error) { Log.LogWarning("[P5] Viewmodel pose trace unavailable: " + error.Message); }
                }
            }
            Log.LogInfo("[P] darkarchon physics features ready.");
        }

        internal static void Tick()
        {
            if (!installed || logGate == null) return;
            if (logGate.Value) GateLog.Tick(); else GateLog.Reset();
        }

        internal static void Uninstall()
        {
            if (!installed) return;
            ViewmodelPoseTrace.Uninstall();
            ViewmodelInterpolation.Uninstall();
            DisabledExtrusionSkip.Uninstall();
            TripwireRelease.Uninstall();
            BtrSuspensionRelease.Uninstall();
            AirdropRelease.Uninstall();
            SimulateTimer.Uninstall();
        }

        /// <summary>F12 상태·레이드 끝 기록에 쓰는 물리 단계 시간 요약(원작 보고서의 앞부분).</summary>
        internal static string Report()
        {
            if (!installed) return "";
            var sb = new System.Text.StringBuilder();
            try { SimulateTimer.Write(sb); } catch (Exception error) { sb.Append("timer: ").Append(error.Message); }
            return sb.ToString();
        }
    }
}
