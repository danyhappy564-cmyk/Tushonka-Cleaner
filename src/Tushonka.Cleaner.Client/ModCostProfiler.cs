using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// Measures how much main-thread time each mod costs per frame, so the overlay can say "SAIN 3.1 ms".
    ///
    /// What is timed (the places mod code actually runs every frame):
    ///  - every Harmony prefix/postfix/finalizer other mods patched into the game,
    ///  - Update / LateUpdate / FixedUpdate / OnGUI of MonoBehaviours in mod assemblies,
    ///  - BigBrain layer/logic overrides in other mods (so SAIN's bot brain counts as SAIN, not BigBrain).
    /// Times are "self" times: when mod A's code triggers mod B's patch, B's time is taken out of A's.
    ///
    /// The wrappers are installed once, in the main menu (patching ~1-3k methods takes a moment), and stay
    /// cheap while not measuring: one static bool check per call. Measuring runs in short windows.
    /// </summary>
    internal sealed class ModCostProfiler
    {
        private const int MaxDepth = 256;

        private static readonly Dictionary<MethodBase, int> s_methodMod = new Dictionary<MethodBase, int>();
        /// <summary>This plugin's own slot: never a suspect, reported apart as <see cref="OwnMs"/>.</summary>
        private const int Own = ModRegistry.MaxMods;

        private static readonly long[] s_selfTicks = new long[ModRegistry.MaxMods + 1];
        private static readonly long[] s_startStack = new long[MaxDepth];
        private static readonly long[] s_childStack = new long[MaxDepth];
        private static readonly long[] s_selfAlloc = new long[ModRegistry.MaxMods + 1];
        private static readonly long[] s_allocStartStack = new long[MaxDepth];
        private static readonly long[] s_allocChildStack = new long[MaxDepth];

        // Per-frame self time, for "which mod caused this long frame". Swapped at the end of every frame.
        private static readonly long[] s_frameTicks = new long[ModRegistry.MaxMods + 1];
        private static readonly long[] s_lastFrameTicks = new long[ModRegistry.MaxMods];
        private static int s_depth;
        private static int s_mainThreadId;
        private static volatile bool s_measuring;

        private readonly ManualLogSource _log;
        private Queue<KeyValuePair<MethodBase, int>> _toPatch;
        private int _patched;
        private int _messages;
        private int _failed;
        private int _windowFrames;
        private float _windowStart;
        private float[] _firstWindowMs;
        private float[] _firstWindowAlloc;

        public ModCostProfiler(ManualLogSource log)
        {
            _log = log;
            s_mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        public enum State
        {
            NotInstalled,
            Installing,
            Ready,
        }

        public State Status { get; private set; } = State.NotInstalled;

        public bool Measuring => s_measuring;

        public float WindowElapsed => s_measuring ? Time.realtimeSinceStartup - _windowStart : 0f;

        /// <summary>Last finished window: per-mod ms per frame, highest first.</summary>
        public List<KeyValuePair<string, float>> LastResult { get; private set; } = new List<KeyValuePair<string, float>>();

        public float LastFrameMs { get; private set; }

        /// <summary>Main-thread time this plugin itself took per frame in the last window (ms).</summary>
        public float OwnMs { get; private set; }

        public float LastResultTime { get; private set; } = -1f;

        public string Suspect { get; private set; }

        private string _lastSummary;

        public string LastSummary { get => _lastSummary ?? Loc.L("아직 측정 안 함", "not measured yet"); private set => _lastSummary = value; }

        /// <summary>Last window: managed memory each mod's code allocated, MB per minute, highest first.</summary>
        public List<KeyValuePair<string, float>> LastAlloc { get; private set; } = new List<KeyValuePair<string, float>>();

        public float LastAllocTotal { get; private set; }

        public string AllocSuspect { get; private set; }

        // ------------------------------------------------------------------ install

        private double _installMs;
        private double _installWorstMs;
        private int _installFrames;

        private IEnumerator<bool> _collect;
        private Dictionary<MethodBase, int> _targets;

        /// <summary>Starts the install. Call in the main menu; then call <see cref="InstallStep"/> every frame.</summary>
        public void BeginInstall()
        {
            if (Status != State.NotInstalled)
            {
                return;
            }

            Status = State.Installing;
            _targets = new Dictionary<MethodBase, int>();
            _collect = Collect(_targets).GetEnumerator();
        }

        /// <summary>Finds what to wrap, a small piece per step: done in one go it froze the hideout for over half a second.</summary>
        private IEnumerable<bool> Collect(Dictionary<MethodBase, int> targets)
        {
            ModRegistry.Build();
            yield return true;

            foreach (bool step in CollectHarmonyPatches(targets))
            {
                yield return step;
            }

            foreach (bool step in CollectUnityMessages(targets))
            {
                yield return step;
            }

            foreach (string name in s_unityMessages)
            {
                UnityMessageTimer.Wrap(typeof(PluginRunner), name, EnterMessage, state => Leave(state, Own));
            }

            yield return true;
            foreach (bool step in CollectBigBrainOverrides(targets))
            {
                yield return step;
            }
        }

        private void CollectStep()
        {
            try
            {
                if (_collect.MoveNext())
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                _log.LogError($"Profiler: collecting methods failed: {ex}");
            }

            _collect = null;
            _toPatch = new Queue<KeyValuePair<MethodBase, int>>(_targets);
            _log.LogInfo($"Profiler: wrapping {_targets.Count} mod methods and {_messages} Unity messages across {ModRegistry.Count} mods (in the menu, spread over frames)");
            _targets = null;
        }

        /// <summary>Patches for about this many milliseconds, at least one method. Returns true when everything is installed.</summary>
        public bool InstallStep(double budgetMs)
        {
            if (Status != State.Installing)
            {
                return Status == State.Ready;
            }

            long started = Stopwatch.GetTimestamp();
            long budget = (long)(budgetMs * Stopwatch.Frequency / 1000.0);
            _installFrames++;
            ModTimingPatch.Quietly(() =>
            {
                while (_collect != null || _toPatch.Count > 0)
                {
                    if (_collect != null)
                    {
                        CollectStep();
                    }
                    else
                    {
                        KeyValuePair<MethodBase, int> target = _toPatch.Dequeue();
                        try
                        {
                            s_methodMod[target.Key] = target.Value;
                            new ModTimingPatch(target.Key).Enable();
                            _patched++;
                        }
                        catch (Exception)
                        {
                            _failed++;
                        }
                    }

                    if (Stopwatch.GetTimestamp() - started >= budget)
                    {
                        break;
                    }
                }
            });

            double stepMs = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
            _installMs += stepMs;
            _installWorstMs = Math.Max(_installWorstMs, stepMs);

            if (_collect != null || _toPatch.Count > 0)
            {
                return false;
            }

            Status = State.Ready;
            _log.LogInfo($"Profiler: ready, {_patched} methods wrapped ({_failed} skipped), {_installMs:0} ms over {_installFrames} frames, longest {_installWorstMs:0.0} ms");
            return true;
        }

        private static IEnumerable<bool> CollectHarmonyPatches(Dictionary<MethodBase, int> targets)
        {
            foreach (MethodBase original in Harmony.GetAllPatchedMethods().ToList())
            {
                Patches info = Harmony.GetPatchInfo(original);
                if (info == null)
                {
                    continue;
                }

                foreach (Patch patch in info.Prefixes.Concat(info.Postfixes).Concat(info.Finalizers))
                {
                    if (patch.owner == ModTimingPatch.Id)
                    {
                        continue;
                    }

                    AddTarget(targets, patch.PatchMethod);
                }

                yield return true;
            }
        }

        private static readonly string[] s_unityMessages = { "Update", "LateUpdate", "FixedUpdate", "OnGUI" };

        private IEnumerable<bool> CollectUnityMessages(Dictionary<MethodBase, int> targets)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                int mod = ModRegistry.IndexOf(assembly);
                if (mod < 0)
                {
                    continue;
                }

                foreach (Type type in ModRegistry.SafeTypes(assembly))
                {
                    if (type.IsAbstract || type.ContainsGenericParameters || !typeof(MonoBehaviour).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    foreach (string name in s_unityMessages)
                    {
                        MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                            null, Type.EmptyTypes, null);
                        if (method == null)
                        {
                            continue;
                        }

                        // 게임에 이미 등록된 부품은 바깥에서 잰다: 짧은 Update는 부르는 쪽에 합쳐져서 함수에 건 패치가 불리지 않는다
                        // (12-23 시험에서 1.0ms가 0으로 나옴). 아직 등록 전이면 합쳐지기 전이라 패치로 충분하다.
                        if (UnityMessageTimer.Wrap(type, name, EnterMessage, state => Leave(state, mod)))
                        {
                            _messages++;
                        }
                        else
                        {
                            AddTarget(targets, method);
                        }
                    }

                    yield return true;
                }
            }
        }

        private static IEnumerable<bool> CollectBigBrainOverrides(Dictionary<MethodBase, int> targets)
        {
            var bases = new List<Type>();
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (string name in new[] { "DrakiaXYZ.BigBrain.Brains.CustomLayer", "DrakiaXYZ.BigBrain.Brains.CustomLogic" })
                {
                    Type type = assembly.GetType(name, false);
                    if (type != null)
                    {
                        bases.Add(type);
                    }
                }
            }

            if (bases.Count == 0)
            {
                yield break;
            }

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (ModRegistry.IndexOf(assembly) < 0 || bases.Any(b => b.Assembly == assembly))
                {
                    continue;
                }

                foreach (Type type in ModRegistry.SafeTypes(assembly))
                {
                    if (type.IsAbstract || type.ContainsGenericParameters || !bases.Any(b => b.IsAssignableFrom(type)))
                    {
                        continue;
                    }

                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (method.IsVirtual && method.GetBaseDefinition().DeclaringType != type)
                        {
                            AddTarget(targets, method);
                        }
                    }

                    yield return true;
                }
            }
        }

        private static void AddTarget(Dictionary<MethodBase, int> targets, MethodInfo method)
        {
            if (method == null || method.IsAbstract || method.ContainsGenericParameters || method.GetMethodBody() == null)
            {
                return;
            }

            int mod = ModRegistry.IndexOf(method.DeclaringType?.Assembly);
            if (mod >= 0 && !targets.ContainsKey(method))
            {
                targets[method] = mod;
            }
        }

        // ------------------------------------------------------------------ timing wrappers

        internal static void Enter(out long __state)
        {
            if (!s_measuring || s_depth >= MaxDepth || Thread.CurrentThread.ManagedThreadId != s_mainThreadId)
            {
                __state = 0;
                return;
            }

            s_allocStartStack[s_depth] = GC.GetAllocatedBytesForCurrentThread();
            s_allocChildStack[s_depth] = 0;
            long now = Stopwatch.GetTimestamp();
            s_startStack[s_depth] = now;
            s_childStack[s_depth] = 0;
            s_depth++;
            __state = now;
        }

        private static readonly Func<long> EnterMessage = () =>
        {
            Enter(out long state);
            return state;
        };

        internal static void Leave(long __state, MethodBase __originalMethod) =>
            Leave(__state, s_methodMod.TryGetValue(__originalMethod, out int mod) ? mod : -1);

        private static void Leave(long __state, int mod)
        {
            if (__state == 0 || s_depth == 0)
            {
                return;
            }

            long now = Stopwatch.GetTimestamp();
            s_depth--;
            long elapsed = now - s_startStack[s_depth];
            long self = elapsed - s_childStack[s_depth];
            long allocated = Math.Max(0, GC.GetAllocatedBytesForCurrentThread() - s_allocStartStack[s_depth]);
            long selfAllocated = allocated - s_allocChildStack[s_depth];
            if (s_depth > 0)
            {
                s_childStack[s_depth - 1] += elapsed;
                s_allocChildStack[s_depth - 1] += allocated;
            }

            if (mod >= 0)
            {
                s_selfTicks[mod] += Math.Max(0, self);
                s_frameTicks[mod] += Math.Max(0, self);
                s_selfAlloc[mod] += Math.Max(0, selfAllocated);
            }
        }

        // ------------------------------------------------------------------ per-frame attribution

        /// <summary>Call at the very end of every frame (WaitForEndOfFrame): freezes this frame's per-mod times.</summary>
        public void EndFrame()
        {
            int count = ModRegistry.Count;
            if (count == 0)
            {
                return;
            }

            Array.Copy(s_frameTicks, s_lastFrameTicks, count);
            Array.Clear(s_frameTicks, 0, count);
            s_frameTicks[Own] = 0;
        }

        /// <summary>The mod that spent the most main-thread time in the last finished frame, and all mods' total (ms).</summary>
        public bool LastFrameTop(out string mod, out float modMs, out float totalMs)
        {
            mod = null;
            modMs = 0f;
            totalMs = 0f;
            if (!s_measuring)
            {
                return false;
            }

            double toMs = 1000.0 / Stopwatch.Frequency;
            long best = 0;
            int bestIndex = -1;
            long total = 0;
            for (int i = 0; i < ModRegistry.Count; i++)
            {
                long ticks = s_lastFrameTicks[i];
                total += ticks;
                if (ticks > best)
                {
                    best = ticks;
                    bestIndex = i;
                }
            }

            totalMs = (float)(total * toMs);
            if (bestIndex >= 0)
            {
                mod = ModRegistry.Name(bestIndex);
                modMs = (float)(best * toMs);
            }

            return true;
        }

        // ------------------------------------------------------------------ measuring windows

        // The "got slower / allocates more than early in the raid" comparison needs a baseline taken once bots are
        // actually doing things: the very first window (right at the countdown) read SAIN 0 MB/min, which made every
        // later window look like "growing" (2026-10-02 log).
        private const float BaselineAfterSeconds = 180f;
        private const float MinBaselineMs = 0.5f;
        private const float MinBaselineAllocMb = 5f;
        private float _raidResetTime;

        public void ResetRaid()
        {
            _raidResetTime = Time.realtimeSinceStartup;
            _firstWindowMs = null;
            _firstWindowAlloc = null;
            Suspect = null;
            AllocSuspect = null;
        }

        public void StartWindow()
        {
            if (Status != State.Ready || s_measuring)
            {
                return;
            }

            Array.Clear(s_selfTicks, 0, s_selfTicks.Length);
            Array.Clear(s_selfAlloc, 0, s_selfAlloc.Length);
            s_depth = 0;
            _windowFrames = 0;
            _windowStart = Time.realtimeSinceStartup;
            s_measuring = true;
        }

        /// <summary>Call once per frame while measuring.</summary>
        public void CountFrame()
        {
            if (s_measuring)
            {
                _windowFrames++;
            }
        }

        public void StopWindow(float suspectMs, float suspectShare, float allocSuspectMbPerMin = 50f)
        {
            if (!s_measuring)
            {
                return;
            }

            s_measuring = false;
            float seconds = Time.realtimeSinceStartup - _windowStart;
            if (_windowFrames < 10 || seconds <= 0f)
            {
                return;
            }

            LastFrameMs = seconds * 1000f / _windowFrames;
            double toMs = 1000.0 / Stopwatch.Frequency;
            OwnMs = (float)(s_selfTicks[Own] * toMs / _windowFrames);
            var perMod = new float[ModRegistry.Count];
            var result = new List<KeyValuePair<string, float>>();
            for (int i = 0; i < ModRegistry.Count; i++)
            {
                perMod[i] = (float)(s_selfTicks[i] * toMs / _windowFrames);
                if (perMod[i] >= 0.01f)
                {
                    result.Add(new KeyValuePair<string, float>(ModRegistry.Name(i), perMod[i]));
                }
            }

            result.Sort((a, b) => b.Value.CompareTo(a.Value));
            LastResult = result;
            LastResultTime = Time.realtimeSinceStartup;

            // Suspect = the top mod when it is both big in absolute terms and a real share of the frame,
            // or a mod that got much slower since the first window of this raid (something piling up).
            Suspect = null;
            if (result.Count > 0 && result[0].Value >= suspectMs && result[0].Value >= LastFrameMs * suspectShare)
            {
                Suspect = Loc.L($"{result[0].Key} — 프레임의 {result[0].Value / LastFrameMs * 100f:0}% ({result[0].Value:0.0}ms)",
                                $"{result[0].Key} — {result[0].Value / LastFrameMs * 100f:0}% of the frame ({result[0].Value:0.0} ms)");
            }

            bool baselineReady = Time.realtimeSinceStartup - _raidResetTime >= BaselineAfterSeconds;
            if (_firstWindowMs == null)
            {
                if (baselineReady)
                {
                    _firstWindowMs = perMod;
                }
            }
            else
            {
                for (int i = 0; i < Math.Min(perMod.Length, _firstWindowMs.Length); i++)
                {
                    float before = Math.Max(_firstWindowMs[i], MinBaselineMs);
                    if (perMod[i] >= 1f && perMod[i] >= before * 2f && perMod[i] - before >= 1f)
                    {
                        string grow = Loc.L($"{ModRegistry.Name(i)} — 레이드 3분 시점 {before:0.0}ms → 지금 {perMod[i]:0.0}ms (점점 느려짐)",
                                            $"{ModRegistry.Name(i)} — {before:0.0} ms at 3 min into the raid → {perMod[i]:0.0} ms now (getting slower)");
                        Suspect = Suspect == null ? grow : Suspect + " / " + grow;
                        break;
                    }
                }
            }

            // Managed memory each mod allocated during the window, as MB per minute of play.
            double toMbPerMin = 60.0 / seconds / (1024.0 * 1024.0);
            var perModAlloc = new float[ModRegistry.Count];
            var alloc = new List<KeyValuePair<string, float>>();
            float allocTotal = 0f;
            for (int i = 0; i < ModRegistry.Count; i++)
            {
                perModAlloc[i] = (float)(s_selfAlloc[i] * toMbPerMin);
                allocTotal += perModAlloc[i];
                if (perModAlloc[i] >= 0.1f)
                {
                    alloc.Add(new KeyValuePair<string, float>(ModRegistry.Name(i), perModAlloc[i]));
                }
            }

            alloc.Sort((a, b) => b.Value.CompareTo(a.Value));
            LastAlloc = alloc;
            LastAllocTotal = allocTotal;
            AllocSuspect = null;
            if (alloc.Count > 0 && alloc[0].Value >= allocSuspectMbPerMin && alloc[0].Value >= allocTotal * 0.4f)
            {
                AllocSuspect = Loc.L($"{alloc[0].Key} — 모드 코드가 만드는 메모리의 {alloc[0].Value / Math.Max(0.01f, allocTotal) * 100f:0}% ({alloc[0].Value:0}MB/분)",
                                     $"{alloc[0].Key} — {alloc[0].Value / Math.Max(0.01f, allocTotal) * 100f:0}% of the memory mod code creates ({alloc[0].Value:0} MB/min)");
            }

            if (_firstWindowAlloc == null)
            {
                if (baselineReady)
                {
                    _firstWindowAlloc = perModAlloc;
                }
            }
            else
            {
                for (int i = 0; i < Math.Min(perModAlloc.Length, _firstWindowAlloc.Length); i++)
                {
                    float before = Math.Max(_firstWindowAlloc[i], MinBaselineAllocMb);
                    if (perModAlloc[i] >= allocSuspectMbPerMin / 2f && perModAlloc[i] >= before * 2f && perModAlloc[i] - before >= allocSuspectMbPerMin / 2f)
                    {
                        string grow = Loc.L($"{ModRegistry.Name(i)} — 메모리 생성 레이드 3분 시점 {before:0}MB/분 → 지금 {perModAlloc[i]:0}MB/분 (점점 늘어남)",
                                            $"{ModRegistry.Name(i)} — memory creation {before:0} MB/min at 3 min into the raid → {perModAlloc[i]:0} MB/min now (growing)");
                        AllocSuspect = AllocSuspect == null ? grow : AllocSuspect + " / " + grow;
                        break;
                    }
                }
            }

            string top = string.Join(", ", result.Take(8).Select(kv => $"{kv.Key} {kv.Value:0.00}ms"));
            string topAlloc = string.Join(", ", alloc.Take(8).Select(kv => $"{kv.Key} {kv.Value:0.0}"));
            _log.LogInfo($"[mods] {seconds:0}s window, {_windowFrames} frames, frame {LastFrameMs:0.0}ms ({1000f / LastFrameMs:0} fps) | " +
                         $"main-thread self time per frame: {(top.Length > 0 ? top : "(none measurable)")} | this plugin {OwnMs:0.00}ms" +
                         (Suspect != null ? $" | SUSPECT: {Suspect}" : string.Empty) +
                         $" | managed allocations MB/min (total {allocTotal:0}): {(topAlloc.Length > 0 ? topAlloc : "(none)")}" +
                         (AllocSuspect != null ? $" | MEMORY SUSPECT: {AllocSuspect}" : string.Empty));
            LastSummary = $"{DateTime.Now:HH:mm:ss} " + Loc.L("측정 — ", "measured — ") +
                          (Suspect != null ? Loc.L("의심: ", "suspect: ") + Suspect : Loc.L("뚜렷한 의심 모드 없음", "no clear suspect")) +
                          (result.Count > 0 ? Loc.L($" (1위 {result[0].Key} {result[0].Value:0.0}ms / 프레임 {LastFrameMs:0.0}ms)",
                                                    $" (top {result[0].Key} {result[0].Value:0.0} ms / frame {LastFrameMs:0.0} ms)") : string.Empty);
        }
    }
}
