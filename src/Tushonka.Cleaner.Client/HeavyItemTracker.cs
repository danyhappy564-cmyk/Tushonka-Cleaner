using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BepInEx.Logging;
using EFT;
using UnityEngine;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// EXPERIMENTAL: which item bundles cost the most memory when they are loaded for the first time in a raid.
    ///
    /// <para>When a bot spawns, the game loads the bundles of everything it carries through
    /// <c>ObjectsFactory.LoadBundlesAndCreatePools</c>. This measures the game's committed memory before the call and
    /// after its Task finishes, and splits the difference over the bundles that were new this raid. SPT's
    /// <c>BundleManager</c> (bundle key → mod folder) says which mod a bundle belongs to; anything not in it is the
    /// game's own. The result is a ranking of mods and bundles by first-load memory - the candidates to remove from a
    /// bot gear mod (APBS) when memory per death is high.</para>
    ///
    /// <para>Why it is experimental: loading is asynchronous and other things allocate at the same time, so each number
    /// is noisy; loads that overlapped another load are marked. Trust repeated, large numbers, not single ones.
    /// Loads during raid loading are ignored (the whole map loads then).</para>
    /// </summary>
    internal sealed class HeavyItemTracker
    {
        private const long Mb = 1024L * 1024L;

        private static HeavyItemTracker s_instance;

        private readonly ManualLogSource _log;
        private readonly object _gate = new object();
        private readonly HashSet<string> _seenThisRaid = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<Pending> _running = new List<Pending>();
        private readonly ConcurrentQueue<Pending> _done = new ConcurrentQueue<Pending>();
        private readonly Dictionary<string, Stat> _bundles = new Dictionary<string, Stat>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Stat> _mods = new Dictionary<string, Stat>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _bundleMods;
        private bool _installed;

        private sealed class Pending
        {
            public string[] Paths;
            public long Start;
            public long Delta;
            public bool Overlapped;
        }

        public sealed class Stat
        {
            public string Name;
            public string Mod;
            public double Mb;
            public int Count;
            public int Overlapped;
        }

        public HeavyItemTracker(ManualLogSource log)
        {
            _log = log;
            s_instance = this;
        }

        /// <summary>Set every second: enabled and in a raid past its loading phase.</summary>
        public volatile bool Active;

        private string _status;

        public string Status { get => _status ?? Loc.L("꺼짐", "off"); private set => _status = value; }

        public int Loads { get; private set; }

        public void Install()
        {
            if (_installed)
            {
                return;
            }

            _installed = true;
            try
            {
                new BundleLoadPatch().Enable();
                Status = Loc.L("설치됨 — 레이드 중 봇 장비 로드를 측정", "installed — measuring bot gear loads in raid");
                _log.LogInfo("[heavy items] experimental bundle-load measurement installed");
            }
            catch (Exception ex)
            {
                Status = Loc.L("설치 실패: ", "install failed: ") + ex.Message;
                _log.LogWarning($"[heavy items] install failed: {ex}");
            }
        }

        internal static object OnLoadStart(Il2CppSystem.Collections.Generic.List<ObjectsFactory.PoolResourceInfo> resources)
        {
            HeavyItemTracker self = s_instance;
            if (self == null || !self.Active || resources == null)
            {
                return null;
            }

            try
            {
                return self.Begin(resources);
            }
            catch (Exception)
            {
                return null; // measurement only
            }
        }

        internal static void OnLoadTask(object state, Il2CppSystem.Threading.Tasks.Task result)
        {
            HeavyItemTracker self = s_instance;
            if (self == null || state is not Pending pending || result == null)
            {
                return;
            }

            try
            {
                result.AsManaged().ContinueWith(_ => self.End(pending), TaskContinuationOptions.ExecuteSynchronously);
            }
            catch (Exception)
            {
                self.End(pending);
            }
        }

        private Pending Begin(Il2CppSystem.Collections.Generic.List<ObjectsFactory.PoolResourceInfo> resources)
        {
            var fresh = new List<string>();
            lock (_gate)
            {
                for (int i = 0; i < resources.Count; i++)
                {
                    string path = resources[i].ResourceKey?.path;
                    if (!string.IsNullOrEmpty(path) && _seenThisRaid.Add(path))
                    {
                        fresh.Add(path);
                    }
                }

                if (fresh.Count == 0)
                {
                    return null;
                }

                var pending = new Pending { Paths = fresh.ToArray(), Start = MemoryStats.ReadPrivateBytes() };
                if (pending.Start <= 0)
                {
                    return null;
                }

                if (_running.Count > 0)
                {
                    pending.Overlapped = true;
                    foreach (Pending other in _running)
                    {
                        other.Overlapped = true;
                    }
                }

                _running.Add(pending);
                return pending;
            }
        }

        private void End(Pending pending)
        {
            long end = MemoryStats.ReadPrivateBytes();
            lock (_gate)
            {
                _running.Remove(pending);
            }

            pending.Delta = end > 0 ? end - pending.Start : 0;
            _done.Enqueue(pending);
        }

        /// <summary>Fold finished measurements into the ranking (main thread, once per second).</summary>
        public void Drain()
        {
            while (_done.TryDequeue(out Pending pending))
            {
                Loads++;
                double each = Math.Max(0, pending.Delta) / (double)Mb / pending.Paths.Length;
                foreach (string path in pending.Paths)
                {
                    string mod = ModOf(path);
                    Add(_bundles, path, Path.GetFileNameWithoutExtension(path), mod, each, pending.Overlapped);
                    Add(_mods, mod, mod, mod, each, pending.Overlapped);
                }
            }
        }

        private static void Add(Dictionary<string, Stat> table, string key, string name, string mod, double mb, bool overlapped)
        {
            if (!table.TryGetValue(key, out Stat stat))
            {
                stat = new Stat { Name = name, Mod = mod };
                table[key] = stat;
            }

            stat.Mb += mb;
            stat.Count++;
            if (overlapped)
            {
                stat.Overlapped++;
            }
        }

        /// <summary>The language changed: the game's own files are ranked under a translated name.</summary>
        public void Relabel()
        {
            foreach (Stat bundle in _bundles.Values)
            {
                bundle.Mod = Loc.Relabel(bundle.Mod);
            }

            foreach (string key in _mods.Keys.ToList())
            {
                string name = Loc.Relabel(key);
                if (name == key)
                {
                    continue;
                }

                Stat old = _mods[key];
                _mods.Remove(key);
                old.Name = old.Mod = name;
                if (_mods.TryGetValue(name, out Stat same))
                {
                    same.Mb += old.Mb;
                    same.Count += old.Count;
                    same.Overlapped += old.Overlapped;
                }
                else
                {
                    _mods[name] = old;
                }
            }
        }

        public void ResetRaid()
        {
            lock (_gate)
            {
                _seenThisRaid.Clear();
                _running.Clear();
            }

            while (_done.TryDequeue(out _))
            {
            }
        }

        /// <summary>Mods by first-load memory over the whole session, biggest first.</summary>
        public List<Stat> TopMods(int count) => _mods.Values.OrderByDescending(x => x.Mb).Take(count).ToList();

        /// <summary>Bundles by first-load memory per load, biggest first (only bundles seen at least once).</summary>
        public List<Stat> TopBundles(int count) => _bundles.Values.OrderByDescending(x => x.Mb / Math.Max(1, x.Count)).Take(count).ToList();

        /// <summary>Bundle key → mod folder name from SPT's BundleManager; "게임 기본" for anything not listed.</summary>
        private string ModOf(string path)
        {
            if (_bundleMods == null)
            {
                _bundleMods = LoadBundleMods();
            }

            return _bundleMods.TryGetValue(path, out string mod) ? mod : Loc.L("게임 기본", "base game");
        }

        private Dictionary<string, string> LoadBundleMods()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var bundle in SPTushonka.Custom.Utils.BundleManager.Bundles)
                {
                    string modPath = bundle.Value.ModPath;
                    if (!string.IsNullOrEmpty(modPath))
                    {
                        map[bundle.Key] = Path.GetFileName(modPath.TrimEnd('/', '\\'));
                    }
                }

                _log.LogInfo($"[heavy items] {map.Count} mod bundles known from SPT's BundleManager");
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[heavy items] could not read SPT's bundle list: {ex.Message}");
            }

            return map;
        }

        public string DescribeForLog(int count)
        {
            if (_mods.Count == 0)
            {
                return "no first-time bundle loads measured yet";
            }

            return "mods: " + string.Join(", ", TopMods(count).Select(x => $"{x.Mod} {x.Mb:0} MB/{x.Count} bundles" + (x.Overlapped > 0 ? $" ({x.Overlapped} overlapped)" : string.Empty))) +
                   " | bundles: " + string.Join(", ", TopBundles(count).Select(x => $"{x.Name} [{x.Mod}] {x.Mb / Math.Max(1, x.Count):0} MB"));
        }
    }
}
