// SPDX-License-Identifier: MIT
// FuckTheseFX 1.11.0 by rootdarkarchon, Copyright (c) 2026 rootdarkarchon, MIT License (full text in NOTICE.md).
// Ported into Tushonka Cleaner with his permission. Logic unchanged; namespace, logging and settings wiring adapted.
using System;

namespace Tushonka.Cleaner.Client.Darkarchon.Fx.Source.Bloom
{
    internal static class BloomResolutionPolicy
    {
        internal static void Resolve(int sourceWidth, int sourceHeight, float scale, out int width, out int height)
        {
            width = sourceWidth;
            height = sourceHeight;
            if (float.IsNaN(scale) || float.IsInfinity(scale)) scale = 1f;
            scale = Math.Max(.25f, Math.Min(1f, scale));
            width = Math.Max(1, (int)Math.Round(sourceWidth * (double)scale, MidpointRounding.AwayFromZero));
            height = Math.Max(1, (int)Math.Round(sourceHeight * (double)scale, MidpointRounding.AwayFromZero));
        }
    }
}
