using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Comfort.Common;
using EFT;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using BotTask = Il2CppSystem.Threading.Tasks.Task<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<EFT.Profile>>;
using GameTask = Il2CppSystem.Threading.Tasks.Task;

namespace Tushonka.Cleaner.Client
{
    /// <summary>모드 함수 하나의 시간을 잰다. 대상마다 한 개씩 만든다(기록은 <see cref="ModCostProfiler"/>).</summary>
    internal sealed class ModTimingPatch : ModulePatch
    {
        internal const string Id = "com.zzap.tushonka.cleaner.profiler";

        private readonly MethodBase _target;

        internal ModTimingPatch(MethodBase target) : base(Id)
        {
            _target = target;
        }

        protected override MethodBase GetTargetMethod() => _target;

        [PatchPrefix]
        private static void Prefix(out long __state) => ModCostProfiler.Enter(out __state);

        [PatchFinalizer]
        private static void Finalizer(long __state, MethodBase __originalMethod) => ModCostProfiler.Leave(__state, __originalMethod);

        /// <summary>
        /// 묶음으로 건다. 패치 하나마다 "Enabled patch"가 한 줄씩 남아 수백 줄이 되므로, 거는 동안만 그 기록을 멈춘다
        /// (주 스레드에서 바로 끝나는 구간, 실패는 우리가 센다).
        /// </summary>
        internal static void Quietly(Action install)
        {
            var source = Logger;
            bool muted = source != null && BepInEx.Logging.Logger.Sources.Remove(source);
            try
            {
                install();
            }
            finally
            {
                if (muted)
                {
                    BepInEx.Logging.Logger.Sources.Add(source);
                }
            }
        }
    }

    /// <summary>봇을 요청하고 서버가 만들어 줄 때까지 걸린 시간.</summary>
    internal sealed class BotRequestPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ClientBackendSession), nameof(ClientBackendSession.LoadBots));

        [PatchPrefix]
        private static void Prefix(out long __state) => __state = System.Diagnostics.Stopwatch.GetTimestamp();

        [PatchPostfix]
        private static void Postfix(long __state, BotTask __result, Il2CppSystem.Collections.Generic.List<CountTypeBotWave> conditions) =>
            ServerMonitor.OnBotRequest(__state, __result, conditions);
    }

    /// <summary>모드가 주 스레드에서 서버 응답을 기다린 시간(그동안 게임이 멈춘다).</summary>
    internal sealed class ServerWaitPatch : ModulePatch
    {
        private readonly string _method;

        internal ServerWaitPatch(string method)
        {
            _method = method;
        }

        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(SPTushonka.Common.Http.RequestHandler), _method);

        [PatchPrefix]
        private static void Prefix(out long __state) => __state = System.Diagnostics.Stopwatch.GetTimestamp();

        [PatchFinalizer]
        private static void Finalizer(long __state, string path) => ServerMonitor.OnServerWait(__state, path);
    }

    /// <summary>레이드 중 봇 장비 묶음을 처음 불러올 때(기록은 <see cref="HeavyItemTracker"/>).</summary>
    internal sealed class BundleLoadPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ObjectsFactory), nameof(ObjectsFactory.LoadBundlesAndCreatePools),
            new[]
            {
                typeof(ObjectsFactory.Pools), typeof(Il2CppSystem.Collections.Generic.List<ObjectsFactory.PoolResourceInfo>), typeof(ObjectsFactory.AssemblyType),
                typeof(Diz.Jobs.YieldDelegate), typeof(Il2CppSystem.IProgress<InitLevelProgress>), typeof(Il2CppSystem.Threading.CancellationToken),
            });

        [PatchPrefix]
        private static void Prefix(Il2CppSystem.Collections.Generic.List<ObjectsFactory.PoolResourceInfo> resources, out object __state) =>
            __state = HeavyItemTracker.OnLoadStart(resources);

        [PatchPostfix]
        private static void Postfix(object __state, GameTask __result) => HeavyItemTracker.OnLoadTask(__state, __result);
    }
}
