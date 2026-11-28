// SPDX-License-Identifier: MIT
// FuckTheseFX 1.11.0 by rootdarkarchon, Copyright (c) 2026 rootdarkarchon, MIT License (full text in NOTICE.md).
// Ported into Tushonka Cleaner with his permission. Logic unchanged; namespace, logging and settings wiring adapted.
using System;
using System.Diagnostics;
using System.Globalization;

namespace Tushonka.Cleaner.Client.Darkarchon.Fx
{
    internal static class FeatureStartup
    {
        internal static bool TryInitialize(string feature, Action initialize)
        {
            var timer = Stopwatch.StartNew();
            try { initialize(); return true; }
            catch (Exception error)
            {
                Plugin.MyLog.LogError(feature + " initialization failed; continuing with the other FX controls. " + error);
                return false;
            }
            finally { Report(feature, timer); }
        }

        internal static void Report(string stage, Stopwatch timer) =>
            Plugin.MyLog.LogInfo("FTFX startup: " + stage + " = " +
                timer.Elapsed.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture) + " ms (inclusive wall time)");
    }
}
