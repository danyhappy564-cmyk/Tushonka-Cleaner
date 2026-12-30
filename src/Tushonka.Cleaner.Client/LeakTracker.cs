using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using BepInEx.Logging;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// Diagnostic for "native memory grows ~1 GB/min and UnloadUnusedAssets frees nothing" (2026-09-29 logs):
    /// something keeps creating Unity objects and keeps them referenced. Counts every loaded Unity object by
    /// type and every scene GameObject by name, and logs what grew since the first snapshot of the raid.
    /// A mod leaking materials (Renderer.material copies), render textures, meshes or spawned effect objects
    /// shows up by type and usually by a recognisable GameObject name.
    ///
    /// A big raid holds about 3 million objects, and counting them in one go froze the game for 1.8 s. The list is
    /// taken in one frame and counted over the following ones (<see cref="Step"/>). It is opt-in and starts at quiet moments only.
    /// </summary>
    internal sealed class LeakTracker
    {
        private const int TopCount = 12;

        private readonly ManualLogSource _log;
        private Dictionary<IntPtr, int> _firstTypes;
        private Dictionary<string, int> _firstNames;
        private Dictionary<string, int> _firstRoots;
        private int _firstInactive;
        private int _firstCorpses;
        private int _firstPooledIdle;
        private Dictionary<IntPtr, int> _lastTypes;
        private int _firstObjects;
        private float _firstTime;
        private int _snapshots;
        private Walk _walk;

        /// <summary>A snapshot in progress: the object list and what has been counted so far.</summary>
        private sealed class Walk
        {
            public string Reason;
            public IntPtr[] All;
            public object Keep;
            public int Next;
            public int Frames;
            public double ListMs;
            public double WorkMs;
            public readonly Dictionary<IntPtr, int> Types = new Dictionary<IntPtr, int>(512);
            public readonly Dictionary<IntPtr, Kind> Kinds = new Dictionary<IntPtr, Kind>(512);
            public readonly Dictionary<string, int> Names = new Dictionary<string, int>(4096);
            public readonly Dictionary<string, int> Roots = new Dictionary<string, int>(1024);
            public int SceneObjects;
            public int Inactive;
            public int Corpses;
            public int PooledActive;
            public int PooledIdle;
            public long RenderTexturePixels;
            public int RenderTextures;
        }

        public bool Busy => _walk != null;

        public void Cancel() => _walk = null;

        public LeakTracker(ManualLogSource log)
        {
            _log = log;
        }

        private string _lastSummary;

        public string LastSummary { get => _lastSummary ?? Loc.L("아직 없음", "none yet"); private set => _lastSummary = value; }

        public int Snapshots => _snapshots;

        public void Reset()
        {
            _firstTypes = null;
            _firstNames = null;
            _firstRoots = null;
            _lastTypes = null;
            _snapshots = 0;
            _walk = null;
            LastSummary = null;
        }

        /// <summary>Takes the list of all objects. Counting follows in <see cref="Step"/>.</summary>
        public void Begin(string reason)
        {
            var watch = Stopwatch.StartNew();
            var walk = new Walk { Reason = reason };
            walk.All = GameObjects.All<Object>(out walk.Keep);
            walk.ListMs = walk.WorkMs = watch.Elapsed.TotalMilliseconds;
            _walk = walk;
        }

        /// <summary>Counts for about <paramref name="budgetMs"/>, then hands the frame back. Writes the result when it is through.</summary>
        public void Step(double budgetMs)
        {
            Walk walk = _walk;
            var watch = Stopwatch.StartNew();
            walk.Frames++;
            while (walk.Next < walk.All.Length)
            {
                int end = Math.Min(walk.Next + 64, walk.All.Length);
                for (; walk.Next < end; walk.Next++)
                {
                    Count(walk, walk.All[walk.Next]);
                }

                if (watch.Elapsed.TotalMilliseconds >= budgetMs)
                {
                    break;
                }
            }

            walk.WorkMs += watch.Elapsed.TotalMilliseconds;
            if (walk.Next >= walk.All.Length)
            {
                _walk = null;
                Finish(walk);
                GC.KeepAlive(walk.Keep);
            }
        }

        private static void Count(Walk walk, IntPtr obj)
        {
            // Gone since the list was taken: asking it for its name or scene would throw.
            if (obj == IntPtr.Zero || !GameObjects.Alive(obj))
            {
                return;
            }

            IntPtr type = GameObjects.ClassOf(obj);
            walk.Types.TryGetValue(type, out int count);
            walk.Types[type] = count + 1;
            if (!walk.Kinds.TryGetValue(type, out Kind kind))
            {
                walk.Kinds[type] = kind = KindOf(type);
            }

            if (kind == Kind.GameObject)
            {
                var go = new GameObject(obj);
                // Only instances living in a scene (DontDestroyOnLoad included); prefabs/assets have no scene.
                if (!go.scene.IsValid())
                {
                    return;
                }

                walk.SceneObjects++;
                if (!go.activeInHierarchy)
                {
                    walk.Inactive++;
                }

                string name = NormalizeName(go.name);
                walk.Names.TryGetValue(name, out int n);
                walk.Names[name] = n + 1;

                // Which top-level object the growth hangs under: a corpse / bot, the asset pool, the level...
                string root = NormalizeName(go.transform.root.name);
                walk.Roots.TryGetValue(root, out int r);
                walk.Roots[root] = r + 1;
            }
            else if (kind == Kind.Corpse)
            {
                walk.Corpses++;
            }
            else if (kind == Kind.Pooled)
            {
                var pooled = new EFT.AssetsManager.AssetPoolObject(obj);
                // Pool objects sitting disabled = returned to the pool and waiting for reuse.
                if (pooled.gameObject.activeInHierarchy)
                {
                    walk.PooledActive++;
                }
                else
                {
                    walk.PooledIdle++;
                }
            }
            else if (kind == Kind.RenderTexture)
            {
                var rt = new RenderTexture(obj);
                walk.RenderTextures++;
                walk.RenderTexturePixels += (long)rt.width * rt.height * Math.Max(1, rt.volumeDepth);
            }
        }

        private void Finish(Walk walk)
        {
            string reason = walk.Reason;
            Dictionary<IntPtr, int> types = walk.Types;
            Dictionary<string, int> names = walk.Names;
            Dictionary<string, int> roots = walk.Roots;
            int total = walk.All.Length;
            int sceneObjects = walk.SceneObjects;
            int inactive = walk.Inactive;
            int corpses = walk.Corpses;
            int pooledActive = walk.PooledActive;
            int pooledIdle = walk.PooledIdle;
            long renderTexturePixels = walk.RenderTexturePixels;
            int renderTextures = walk.RenderTextures;
            string cost = $"{walk.WorkMs:0}ms (list {walk.ListMs:0}ms, counted over {walk.Frames} frames)";
            _snapshots++;
            float now = Time.realtimeSinceStartup;

            if (_firstTypes == null)
            {
                _firstTypes = types;
                _firstNames = names;
                _firstRoots = roots;
                _firstInactive = inactive;
                _firstCorpses = corpses;
                _firstPooledIdle = pooledIdle;
                _firstObjects = total;
                _firstTime = now;
                _lastTypes = types;
                LastSummary = Loc.L($"{DateTime.Now:HH:mm:ss} 기준점 저장: 오브젝트 {total:N0}개, 씬 GameObject {sceneObjects:N0}개 ({walk.WorkMs:0}ms)",
                                    $"{DateTime.Now:HH:mm:ss} baseline saved: {total:N0} objects, {sceneObjects:N0} scene GameObjects ({walk.WorkMs:0} ms)");
                _log.LogInfo($"[leak] #{_snapshots} baseline ({reason}) in {cost}: objects {total}, scene GameObjects {sceneObjects}, " +
                             $"RenderTextures {renderTextures} ({renderTexturePixels / 1000000.0:0.0} MPix), inactive scene GameObjects {inactive}, " +
                             $"corpses {corpses}, pool objects active {pooledActive} / idle {pooledIdle}");
                return;
            }

            float minutes = Mathf.Max(0.1f, (now - _firstTime) / 60f);
            var sb = new StringBuilder(2048);
            sb.Append($"[leak] #{_snapshots} ({reason}) in {cost}, {minutes:0.0} min after baseline: ");
            sb.Append($"objects {total} ({Signed(total - _firstObjects)}), scene GameObjects {sceneObjects}, ");
            sb.Append($"RenderTextures {renderTextures} ({renderTexturePixels / 1000000.0:0.0} MPix), ");
            sb.Append($"inactive scene GameObjects {inactive} ({Signed(inactive - _firstInactive)}), corpses {corpses} ({Signed(corpses - _firstCorpses)}), ");
            sb.Append($"pool objects active {pooledActive} / idle {pooledIdle} ({Signed(pooledIdle - _firstPooledIdle)} idle)\n");

            sb.Append("  types grown since baseline (since last snapshot): ");
            AppendTop(sb, types, _firstTypes, GameObjects.ClassName, _lastTypes);
            sb.Append("\n  scene GameObject names grown since baseline: ");
            AppendTop(sb, names, _firstNames, s => s, null);
            sb.Append("\n  top-level (root) objects that gained children since baseline: ");
            AppendTop(sb, roots, _firstRoots, s => s, null);
            _log.LogInfo(sb.ToString());

            KeyValuePair<IntPtr, int> topType = types
                .Select(kv => new KeyValuePair<IntPtr, int>(kv.Key, kv.Value - Get(_firstTypes, kv.Key)))
                .OrderByDescending(kv => kv.Value)
                .FirstOrDefault();
            KeyValuePair<string, int> topName = names
                .Select(kv => new KeyValuePair<string, int>(kv.Key, kv.Value - Get(_firstNames, kv.Key)))
                .OrderByDescending(kv => kv.Value)
                .FirstOrDefault();
            LastSummary = Loc.L(
                $"{DateTime.Now:HH:mm:ss} {minutes:0}분 동안 오브젝트 {Signed(total - _firstObjects)}개 — " +
                $"가장 많이 는 종류 {(topType.Key != IntPtr.Zero ? GameObjects.ClassName(topType.Key) : "-")} {Signed(topType.Value)}, " +
                $"이름 '{topName.Key ?? "-"}' {Signed(topName.Value)} ({walk.WorkMs:0}ms, 자세한 건 로그의 [leak])",
                $"{DateTime.Now:HH:mm:ss} objects {Signed(total - _firstObjects)} in {minutes:0} min — " +
                $"fastest-growing type {(topType.Key != IntPtr.Zero ? GameObjects.ClassName(topType.Key) : "-")} {Signed(topType.Value)}, " +
                $"name '{topName.Key ?? "-"}' {Signed(topName.Value)} ({walk.WorkMs:0} ms, details in the log's [leak] lines)");
            _lastTypes = types;
        }

        private enum Kind
        {
            Other,
            GameObject,
            Corpse,
            Pooled,
            RenderTexture,
        }

        private static Kind KindOf(IntPtr klass)
        {
            if (klass == Il2CppClassPointerStore<GameObject>.NativeClassPtr) return Kind.GameObject;
            if (GameObjects.Inherits(klass, Il2CppClassPointerStore<EFT.Interactive.Corpse>.NativeClassPtr)) return Kind.Corpse;
            if (GameObjects.Inherits(klass, Il2CppClassPointerStore<EFT.AssetsManager.AssetPoolObject>.NativeClassPtr)) return Kind.Pooled;
            if (GameObjects.Inherits(klass, Il2CppClassPointerStore<RenderTexture>.NativeClassPtr)) return Kind.RenderTexture;
            return Kind.Other;
        }

        private static void AppendTop<TKey>(StringBuilder sb, Dictionary<TKey, int> now, Dictionary<TKey, int> baseline,
            Func<TKey, string> label, Dictionary<TKey, int> previous)
        {
            var grown = now
                .Select(kv => new { kv.Key, Delta = kv.Value - Get(baseline, kv.Key), Count = kv.Value })
                .Where(x => x.Delta > 0)
                .OrderByDescending(x => x.Delta)
                .Take(TopCount)
                .ToList();

            if (grown.Count == 0)
            {
                sb.Append("(none)");
                return;
            }

            for (int i = 0; i < grown.Count; i++)
            {
                var x = grown[i];
                if (i > 0)
                {
                    sb.Append(", ");
                }

                sb.Append(label(x.Key)).Append(' ').Append(x.Count).Append(" (").Append(Signed(x.Delta));
                if (previous != null)
                {
                    sb.Append(" / ").Append(Signed(x.Count - Get(previous, x.Key)));
                }

                sb.Append(')');
            }
        }

        private static int Get<TKey>(Dictionary<TKey, int> map, TKey key)
        {
            return map != null && map.TryGetValue(key, out int value) ? value : 0;
        }

        private static string Signed(int value)
        {
            return value >= 0 ? "+" + value : value.ToString();
        }

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "(no name)";
            }

            // "Blood_Decal(Clone)(Clone)" / "Bot 12" -> group instances of the same thing together.
            int clone = name.IndexOf("(Clone)", StringComparison.Ordinal);
            if (clone > 0)
            {
                name = name.Substring(0, clone);
            }

            string trimmed = name.TrimEnd(' ', '_', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            return trimmed.Length > 0 ? trimmed : name;
        }
    }
}
