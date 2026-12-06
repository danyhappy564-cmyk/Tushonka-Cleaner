// [Tushonka 1.3.0] 진단 전용(원작에 없음). 12-07 스트리트 측정에서 "Speed up visibility and light range checks"(E2 CullingManagerOpt)를
// 켜면 평균 FPS는 +3.6%인데 1% low가 −24.9%였다. 원인을 추측으로 고치지 않으려고 CullingManager.Update 한 번에 드는 시간을
// 최적화 경로·원본 경로 양쪽에서 재고, 스냅샷 재생성·전체 훑기 횟수를 함께 5초마다 기록한다.
// "Write detailed startup diagnostics to log"(E7)가 켜졌을 때만 잰다 — 꺼져 있으면 비용은 bool 하나 읽기.
#nullable enable
using System.Diagnostics;
using BepInEx.Logging;
using HarmonyLib;
using Tushonka.Cleaner.Client.EngineFixes.Config;
using UnityEngine;

namespace Tushonka.Cleaner.Client.EngineFixes.Systems;

internal static class CullingManagerProbe
{
    private const float ReportSeconds = 5f;

    internal static int SyncCount;
    internal static int FullScanCount;

    private static ManualLogSource? _log;
    private static long _start;
    private static bool _timing;
    private static long _sumTicks;
    private static long _maxTicks;
    private static int _frames;
    private static int _optFrames;
    private static float _nextReport = -1f;

    internal static void Init(Harmony harmony, ManualLogSource log)
    {
        _log = log;
        var m = AccessTools.Method(typeof(CullingManager), nameof(CullingManager.Update), System.Type.EmptyTypes);
        if (m == null) return;
        harmony.Patch(m,
            prefix: new HarmonyMethod(typeof(CullingManagerProbe), nameof(Begin)) { priority = Priority.First },
            postfix: new HarmonyMethod(typeof(CullingManagerProbe), nameof(End)) { priority = Priority.Last });
    }

    private static void Begin()
    {
        _timing = Settings.DetailedPatchLogging != null && Settings.DetailedPatchLogging.Value;
        if (_timing) _start = Stopwatch.GetTimestamp();
    }

    private static void End()
    {
        if (!_timing) return;
        long dt = Stopwatch.GetTimestamp() - _start;
        _sumTicks += dt;
        if (dt > _maxTicks) _maxTicks = dt;
        _frames++;
        if (CullingManagerOpt.GateEnabled) _optFrames++;

        float now = Time.unscaledTime;
        if (_nextReport < 0f) _nextReport = now + ReportSeconds;
        if (now < _nextReport) return;
        _nextReport = now + ReportSeconds;

        double usPerTick = 1_000_000.0 / Stopwatch.Frequency;
        string path = _optFrames == _frames ? "opt" : _optFrames == 0 ? "vanilla" : "mixed";
        _log?.LogInfo($"[CullingProbe] path={path} frames={_frames} avg={_sumTicks * usPerTick / _frames:F1}us max={_maxTicks * usPerTick:F0}us "
            + $"sync={SyncCount} fullScan={FullScanCount}");
        _sumTicks = 0;
        _maxTicks = 0;
        _frames = 0;
        _optFrames = 0;
        SyncCount = 0;
        FullScanCount = 0;
    }
}
