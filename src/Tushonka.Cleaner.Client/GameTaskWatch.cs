using System;
using System.Collections.Generic;
using Il2CppTask = Il2CppSystem.Threading.Tasks.Task;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// "Tell me when this game task is done" without giving the task a callback. A managed callback inside a game object and
    /// the wrapper it holds keep each other alive for good, together with the task's result (every bot profile of the raid).
    /// </summary>
    internal static class GameTaskWatch
    {
        private static readonly object Gate = new object();
        private static readonly List<(Il2CppTask Task, Action Done)> Waiting = new List<(Il2CppTask, Action)>();

        public static void WhenDone(Il2CppTask task, Action done)
        {
            if (task.IsCompleted)
            {
                done();
                return;
            }

            lock (Gate)
            {
                Waiting.Add((task, done));
            }
        }

        /// <summary>Every frame, on the main thread.</summary>
        public static void Tick()
        {
            if (Waiting.Count == 0)
            {
                return;
            }

            List<Action> finished = null;
            lock (Gate)
            {
                for (int i = Waiting.Count - 1; i >= 0; i--)
                {
                    if (!Waiting[i].Task.IsCompleted) continue;
                    (finished ??= new List<Action>()).Add(Waiting[i].Done);
                    Waiting.RemoveAt(i);
                }
            }

            if (finished == null) return;
            foreach (Action done in finished)
            {
                try { done(); }
                catch (Exception) { /* measurement only */ }
            }
        }
    }
}
