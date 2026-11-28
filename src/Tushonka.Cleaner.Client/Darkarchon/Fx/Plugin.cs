// SPDX-License-Identifier: MIT
// Stands in for the static members of FuckTheseFX 1.11.0's Plugin (rootdarkarchon, MIT, see NOTICE.md) that the ported
// performance features read, so their code stays as written. The entries are bound in Tushonka's config (13. section).
using BepInEx.Configuration;
using BepInEx.Logging;
using Tushonka.Cleaner.Client.Darkarchon.Fx.Source.DistantShadows;

namespace Tushonka.Cleaner.Client.Darkarchon.Fx
{
    internal static class Plugin
    {
        internal static ManualLogSource MyLog;
        internal static ConfigEntry<bool> GlassCullingEnabled, SkipInactiveEffects, DistantShadowsEnabled, DistantShadowSamplingEnabled;
        internal static ConfigEntry<int> BloomInputScale, PrismExposurePercent;
        internal static ConfigEntry<DistantShadowMaskResolution> DistantShadowResolution;
        internal static ConfigEntry<int> DistantShadowQuarterSamples, DistantShadowHalfSamples, DistantShadowFullSamples;

        private const string HiZCullingGuid = "com.rootdarkarchon.fuckthisculling";
        private static ConfigEntry<bool> hiZCullingSetting;
        private static bool hiZCullingResolved;

        // FuckThisCulling's persisted "Controls/EnableHiZCulling": while it is on, Hi-Z culls the Streets glass itself.
        internal static bool HiZCullingEnabled
        {
            get
            {
                if (!hiZCullingResolved)
                {
                    hiZCullingResolved = true;
                    if (BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(HiZCullingGuid, out var info) && info.Instance != null)
                        info.Instance.Config.TryGetEntry("Controls", "EnableHiZCulling", out hiZCullingSetting);
                }
                return hiZCullingSetting != null && hiZCullingSetting.Value;
            }
        }
    }
}
