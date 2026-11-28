// SPDX-License-Identifier: MIT
// FuckTheseFX 1.11.0 by rootdarkarchon, Copyright (c) 2026 rootdarkarchon, MIT License (full text in NOTICE.md).
// Ported into Tushonka Cleaner with his permission. Logic unchanged; namespace, logging and settings wiring adapted.
using System;

namespace Tushonka.Cleaner.Client.Darkarchon.Fx.Source.Prism
{
    internal static class ExposureResolutionPolicy
    {
        internal static int Scale(int nativeSide, int percent)
        {
            percent = Math.Max(1, Math.Min(100, percent));
            // Preserve the game's integer division exactly at 100%, including
            // its optional median-DOF input. Only the exposure grid is scaled.
            if (percent == 100) return nativeSide;
            return Math.Max(1, (int)Math.Floor(nativeSide * (double)percent / 100.0));
        }
    }
}
