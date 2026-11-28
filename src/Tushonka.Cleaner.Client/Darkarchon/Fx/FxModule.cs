// SPDX-License-Identifier: MIT
// Start order and per-feature error isolation follow FuckTheseFX 1.11.0 Plugin.Awake by rootdarkarchon (MIT, see NOTICE.md).
// Only the performance features are brought over; each is installed only when Tushonka owns it (DarkarchonGate).
using System.IO;
using BepInEx.Logging;
using Tushonka.Cleaner.Client.Darkarchon.Fx.Source.Bloom;
using Tushonka.Cleaner.Client.Darkarchon.Fx.Source.DistantShadows;
using Tushonka.Cleaner.Client.Darkarchon.Fx.Source.GlassCulling;
using Tushonka.Cleaner.Client.Darkarchon.Fx.Source.PostEffects;
using Tushonka.Cleaner.Client.Darkarchon.Fx.Source.Prism;
using Tushonka.Cleaner.Client.Darkarchon.Optics;

namespace Tushonka.Cleaner.Client.Darkarchon.Fx
{
    internal static class FxModule
    {
        private static BloomResolutionIntegration bloom;
        private static DistantShadowSamplingIntegration sampling;
        private static DistantShadowResolutionIntegration resolution;
        private static GlassCullingIntegration glassCulling;
        private static PrismExposureIntegration prismExposure;
        private static InactiveEffectsIntegration inactiveEffects;
        internal static OpticCameraGuard OpticGuard { get; private set; }

        internal static void Install(ManualLogSource log, string pluginLocation)
        {
            Plugin.MyLog = log;
            if (DarkarchonGate.Ours("F5"))
            {
                inactiveEffects = new InactiveEffectsIntegration();
                FeatureStartup.TryInitialize("Inactive screen effects", inactiveEffects.Initialize);
            }
            if (DarkarchonGate.Ours("F2"))
            {
                prismExposure = new PrismExposureIntegration();
                FeatureStartup.TryInitialize("Prism exposure", prismExposure.Initialize);
            }
            if (DarkarchonGate.Ours("F1"))
            {
                glassCulling = new GlassCullingIntegration();
                FeatureStartup.TryInitialize("Glass culling", glassCulling.Initialize);
            }
            if (DarkarchonGate.Ours("F4"))
            {
                bloom = new BloomResolutionIntegration();
                FeatureStartup.TryInitialize("Bloom", bloom.Initialize);
            }
            if (DarkarchonGate.Ours("F3"))
            {
                sampling = new DistantShadowSamplingIntegration();
                resolution = new DistantShadowResolutionIntegration();
                FeatureStartup.TryInitialize("Distant shadow sampling", () => sampling.Initialize(pluginLocation));
                FeatureStartup.TryInitialize("Distant shadow resolution", resolution.Initialize);
            }
            if (DarkarchonGate.Ours("O1"))
            {
                if (DarkarchonGate.FikaHeadless) log.LogInfo("[O1] Optic camera guard skipped: Fika headless renders no optics.");
                else OpticGuard = new OpticCameraGuard(log);
            }
            log.LogInfo("[F] darkarchon FX features ready: " + string.Join(" ", new[] { "F1", "F2", "F3", "F4", "F5", "O1" })
                + " → " + Owners());
        }

        private static string Owners()
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var id in new[] { "F1", "F2", "F3", "F4", "F5", "O1" }) parts.Add(id + "=" + DarkarchonGate.Owner(id));
            return string.Join(" ", parts);
        }

        internal static void Update()
        {
            sampling?.Update(); resolution?.Update();
            glassCulling?.Update();
        }

        internal static void OpticGuardTick() => OpticGuard?.Update();

        internal static void Suspend() => glassCulling?.Suspend();

        internal static void Dispose()
        {
            glassCulling?.Dispose();
            prismExposure?.Dispose();
            inactiveEffects?.Dispose();
            sampling?.Dispose(); resolution?.Dispose(); bloom?.Dispose();
        }
    }
}
