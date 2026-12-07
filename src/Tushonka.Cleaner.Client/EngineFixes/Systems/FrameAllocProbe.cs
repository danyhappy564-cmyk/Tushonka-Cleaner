// [Tushonka 1.3.0] 진단 전용(원작에 없음). 12-07 공장(factory4_day)에서 늘 켜지는 E5 묶음만 켜도 평균 FPS −1.8%(ef-130j SEC5),
// 세관·스트리트에서는 없음. E5에서 매 프레임 도는 것은 FrameAllocOpt의 "Remove redundant per-frame memory allocations"(4a~4e)라
// 어느 대체 경로가 원본보다 느린지 추측으로 고치지 않고 재려고 넣었다:
//   4d AmbientLight.DrawStencilShadow(전체·한 개), 4e GameWorld.PlayerTick·AfterPlayerTick·DoOtherWorldTick, 4a Weapon.GetUnderbarrelWeapon.
// 각 메서드의 한 프레임 몫 시간(원본/대체 경로 모두, 다른 패치 포함)을 5초마다 기록한다.
// "Write detailed startup diagnostics to log"(E7)가 켜졌을 때만 잰다 — 꺼져 있으면 비용은 bool 하나 읽기.
#nullable enable
using System;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using Tushonka.Cleaner.Client.EngineFixes.Config;
using Tushonka.Cleaner.Client.EngineFixes.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tushonka.Cleaner.Client.EngineFixes.Systems;

internal static class FrameAllocProbe
{
    private const float ReportSeconds = 5f;

    private static ManualLogSource? _log;
    private static MethodBase?[] _targets = Array.Empty<MethodBase?>();
    private static string[] _names = Array.Empty<string>();
    private static long[] _sum = Array.Empty<long>();
    private static long[] _max = Array.Empty<long>();
    private static int[] _calls = Array.Empty<int>();
    private static int _fastFrames;
    private static int _frames;
    private static int _lastFrame = -1;
    private static float _nextReport = -1f;
    private static readonly StringBuilder Sb = new(256);

    internal static void Init(Harmony harmony, ManualLogSource log)
    {
        _log = log;
        var floatArg = new[] { typeof(float) };
        var list = new (string name, MethodBase? m)[]
        {
            ("4dAll", AccessTools.Method(typeof(AmbientLight), nameof(AmbientLight.DrawStencilShadow), new[] { typeof(CommandBuffer), typeof(Vector3), typeof(Plane[]) })),
            ("4dUnit", AccessTools.Method(typeof(AmbientLight), nameof(AmbientLight.DrawStencilShadow), new[] { typeof(CommandBuffer), typeof(StencilShadow), typeof(Vector3), typeof(bool) })),
            ("4ePlayerTick", AccessTools.Method(typeof(GameWorld), nameof(GameWorld.PlayerTick), floatArg)),
            ("4eAfterTick", AccessTools.Method(typeof(GameWorld), nameof(GameWorld.AfterPlayerTick), floatArg)),
            ("4eOtherTick", AccessTools.Method(typeof(GameWorld), nameof(GameWorld.DoOtherWorldTick), floatArg)),
            ("4aUnderbarrel", AccessTools.Method(typeof(Weapon), nameof(Weapon.GetUnderbarrelWeapon), Type.EmptyTypes)),
            // 12-07 2차: 1차(ef-130m)에서 4d는 대체가 더 빠르고(11.5 대 19us/f) 4e는 같아 −1.9%를 설명 못 함 → 나머지 항목도 잰다.
            ("4aLauncherSlot", AccessTools.Method(typeof(Weapon), nameof(Weapon.GetLauncherSlot), Type.EmptyTypes)),
            ("4bIsNullOrEmptyChar", FindIsNullOrEmptyChar()),
            ("4cImprovement", AccessTools.Method(typeof(EFT.Hideout.ImprovementController), nameof(EFT.Hideout.ImprovementController.Update), floatArg)),
        };
        _targets = new MethodBase?[list.Length];
        _names = new string[list.Length];
        _sum = new long[list.Length];
        _max = new long[list.Length];
        _calls = new int[list.Length];
        var pre = new HarmonyMethod(typeof(FrameAllocProbe), nameof(Begin)) { priority = Priority.First };
        var post = new HarmonyMethod(typeof(FrameAllocProbe), nameof(End)) { priority = Priority.Last };
        for (int i = 0; i < list.Length; i++)
        {
            _names[i] = list[i].name;
            _targets[i] = list[i].m;
            if (list[i].m == null)
            {
                log.LogWarning($"[FrameAllocProbe] target missing: {list[i].name}");
                continue;
            }
            try
            {
                harmony.Patch(list[i].m, prefix: pre, postfix: post);
            }
            catch (Exception ex)
            {
                _targets[i] = null;
                log.LogWarning($"[FrameAllocProbe] patch failed {list[i].name}: {ex.Message}");
            }
        }
    }

    private static MethodBase? FindIsNullOrEmptyChar()
    {
        foreach (var m in typeof(MyExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (m.Name == nameof(MyExtensions.IsNullOrEmpty) && m.IsGenericMethodDefinition
                && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1)
                return m.MakeGenericMethod(typeof(char));
        }
        return null;
    }

    private static void Begin(out long __state)
    {
        __state = Settings.DetailedPatchLogging != null && Settings.DetailedPatchLogging.Value ? Stopwatch.GetTimestamp() : 0L;
    }

    private static void End(long __state, MethodBase __originalMethod)
    {
        if (__state == 0L) return;
        long dt = Stopwatch.GetTimestamp() - __state;
        int idx = -1;
        for (int i = 0; i < _targets.Length; i++)
        {
            if (ReferenceEquals(_targets[i], __originalMethod)) { idx = i; break; }
        }
        if (idx < 0) return;
        _sum[idx] += dt;
        if (dt > _max[idx]) _max[idx] = dt;
        _calls[idx]++;

        int frame = Time.frameCount;
        if (frame != _lastFrame)
        {
            _lastFrame = frame;
            _frames++;
            if (RuntimeGate.GateTrimVanillaFrameAllocs) _fastFrames++;
        }

        float now = Time.unscaledTime;
        if (_nextReport < 0f) _nextReport = now + ReportSeconds;
        if (now < _nextReport) return;
        _nextReport = now + ReportSeconds;

        double usPerTick = 1_000_000.0 / Stopwatch.Frequency;
        string path = _fastFrames == _frames ? "fast" : _fastFrames == 0 ? "vanilla" : "mixed";
        Sb.Clear();
        Sb.Append("[FrameAllocProbe] path=").Append(path).Append(" frames=").Append(_frames);
        for (int i = 0; i < _targets.Length; i++)
        {
            if (_targets[i] == null) continue;
            Sb.Append(' ').Append(_names[i]).Append("=")
              .Append((_sum[i] * usPerTick / Math.Max(_frames, 1)).ToString("F1")).Append("us/f,")
              .Append(_calls[i]).Append("calls,max")
              .Append((_max[i] * usPerTick).ToString("F0")).Append("us");
            _sum[i] = 0; _max[i] = 0; _calls[i] = 0;
        }
        _log?.LogInfo(Sb.ToString());
        _frames = 0;
        _fastFrames = 0;
    }
}
