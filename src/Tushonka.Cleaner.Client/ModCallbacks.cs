using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// A mod function handed to the game (an event handler, a value shown in an item window, a finished task) becomes a game
    /// delegate. Il2CppInterop remembers that pair so the mod can unsubscribe later, but the two sides then hold each other
    /// and neither garbage collector can ever free them, nor what the function uses: a weapon, a raid's item tree, a result.
    ///
    /// In the menu after a raid: put every remembered pair on weak handles, let both collectors run, and remember again the
    /// ones the game still uses. A pair that is still subscribed keeps its identity, so unsubscribing works as before.
    /// </summary>
    internal static class ModCallbacks
    {
        private const string ReferenceName = "Il2CppToMonoDelegateReference";

        private static readonly FieldInfo Handle = typeof(Il2CppObjectBase).GetField("myGcHandle", BindingFlags.Instance | BindingFlags.NonPublic);

        private sealed class Pair
        {
            public WeakReference<object> Owner;
            public MethodInfo Method;
            public Type Type;
            public WeakReference<Il2CppObjectBase> Wrapper;
            public Type WrapperType;
            public nint Native;
        }

        public static void Release(ManualLogSource log)
        {
            var watch = Stopwatch.StartNew();
            Type support = typeof(DelegateSupport);
            const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
            var byTarget = support.GetField("ConvertedByTarget", Hidden)?.GetValue(null)
                as ConditionalWeakTable<object, ConcurrentDictionary<(MethodInfo, Type), Il2CppObjectBase>>;
            var byDelegate = support.GetField("ConvertedDelegates", Hidden)?.GetValue(null)
                as ConditionalWeakTable<Delegate, ConcurrentDictionary<Type, Il2CppObjectBase>>;
            if (byTarget == null || byDelegate == null || Handle == null || Handle.FieldType != typeof(nint))
            {
                log.LogInfo("[mod callbacks] this SPT build keeps them differently, left alone");
                return;
            }

            var pairs = new List<Pair>();
            try
            {
                Take(byTarget, byDelegate, pairs);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                DropAssetRoot();
                Il2CppSystem.GC.Collect();
                Il2CppSystem.GC.WaitForPendingFinalizers();
            }
            finally
            {
                int kept = Restore(byTarget, byDelegate, pairs);
                log.LogInfo($"[mod callbacks] {pairs.Count} remembered, {kept} still used by the game, {pairs.Count - kept} let go, {watch.ElapsedMilliseconds} ms");
            }

            // What the freed functions held becomes garbage only now; the after-raid GC that follows frees it.
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        /// <summary>
        /// Whenever the engine unloads unused assets, Il2CppInterop puts every game object a mod's wrapper points at into one
        /// array. Only that unload reads it, but it stays rooted until the next one and keeps everything in it alive.
        /// </summary>
        private static void DropAssetRoot()
        {
            FieldInfo root = typeof(Il2CppObjectBase).Assembly.GetType("Il2CppInterop.Runtime.Injection.ManagedReferenceRoots")
                ?.GetField("s_RootHandle", BindingFlags.Static | BindingFlags.NonPublic);
            if (root?.GetValue(null) is nint handle && handle != 0)
            {
                root.SetValue(null, (nint)0);
                IL2CPP.il2cpp_gchandle_free(handle);
            }
        }

        // Not inlined: no local of this method may still point at a wrapper while the collectors run.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Take(ConditionalWeakTable<object, ConcurrentDictionary<(MethodInfo, Type), Il2CppObjectBase>> byTarget,
            ConditionalWeakTable<Delegate, ConcurrentDictionary<Type, Il2CppObjectBase>> byDelegate, List<Pair> pairs)
        {
            foreach (KeyValuePair<object, ConcurrentDictionary<(MethodInfo, Type), Il2CppObjectBase>> entry in byTarget)
            {
                foreach (KeyValuePair<(MethodInfo, Type), Il2CppObjectBase> one in entry.Value)
                {
                    pairs.Add(Weak(entry.Key, one.Key.Item1, one.Key.Item2, one.Value));
                    Loosen(one.Value);
                }

                // Emptied one by one: after Clear() on the table, .NET keeps its old content alive for two more collections.
                entry.Value.Clear();
            }

            foreach (KeyValuePair<Delegate, ConcurrentDictionary<Type, Il2CppObjectBase>> entry in byDelegate)
            {
                foreach (KeyValuePair<Type, Il2CppObjectBase> one in entry.Value)
                {
                    pairs.Add(Weak(entry.Key, null, one.Key, one.Value));
                }

                entry.Value.Clear();
            }

            byTarget.Clear();
            byDelegate.Clear();
        }

        private static Pair Weak(object owner, MethodInfo method, Type type, Il2CppObjectBase wrapper) => new Pair
        {
            Owner = new WeakReference<object>(owner),
            Method = method,
            Type = type,
            Wrapper = new WeakReference<Il2CppObjectBase>(wrapper),
            WrapperType = wrapper.GetType(),
            Native = IL2CPP.il2cpp_gchandle_new_weakref(wrapper.Pointer, false),
        };

        /// <summary>
        /// The game delegate's target is a small game object that holds the mod's function, and its wrapper holds that game
        /// object in return. The game delegate alone should decide how long it lives, so the way back becomes weak.
        /// </summary>
        private static void Loosen(Il2CppObjectBase wrapper)
        {
            Il2CppObjectBase target = (wrapper as Il2CppSystem.Delegate)?.m_target;
            if (target == null || target.GetType().Name != ReferenceName) return;

            var strong = (nint)Handle.GetValue(target);
            if (IL2CPP.il2cpp_gchandle_get_target(strong) != target.Pointer) return;
            Handle.SetValue(target, IL2CPP.il2cpp_gchandle_new_weakref(target.Pointer, false));
            IL2CPP.il2cpp_gchandle_free(strong);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Restore(ConditionalWeakTable<object, ConcurrentDictionary<(MethodInfo, Type), Il2CppObjectBase>> byTarget,
            ConditionalWeakTable<Delegate, ConcurrentDictionary<Type, Il2CppObjectBase>> byDelegate, List<Pair> pairs)
        {
            int kept = 0;
            foreach (Pair pair in pairs)
            {
                IntPtr native = IL2CPP.il2cpp_gchandle_get_target(pair.Native);
                if (native != IntPtr.Zero && pair.Owner.TryGetTarget(out object owner))
                {
                    if (!pair.Wrapper.TryGetTarget(out Il2CppObjectBase wrapper))
                    {
                        wrapper = (Il2CppObjectBase)Activator.CreateInstance(pair.WrapperType, native);
                    }

                    // Something converted again in the meantime wins: the mod may already have subscribed it.
                    if (pair.Method != null)
                    {
                        byTarget.GetValue(owner, _ => new ConcurrentDictionary<(MethodInfo, Type), Il2CppObjectBase>()).TryAdd((pair.Method, pair.Type), wrapper);
                    }
                    else
                    {
                        byDelegate.GetValue((Delegate)owner, _ => new ConcurrentDictionary<Type, Il2CppObjectBase>()).TryAdd(pair.Type, wrapper);
                    }

                    kept++;
                }

                IL2CPP.il2cpp_gchandle_free(pair.Native);
            }

            return kept;
        }
    }
}
