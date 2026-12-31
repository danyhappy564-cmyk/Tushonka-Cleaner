using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using EFT.Interactive;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// 게임은 멀어진 조명의 밝기를 0으로 내리기만 하고 끄지 않는다. 그래서 스트리트처럼 조명이 많은 맵은 아무것도 비추지 않는 조명 수천 개를
    /// 화면마다 훑는다. 밝기가 0인 동안만 조명을 끄고, 게임이 밝기를 다시 올리는 바로 그때 켠다.
    /// </summary>
    internal sealed class DarkLights
    {
        private const int PerFrame = 48; // 5천 개를 2초 안에 한 바퀴. 한 화면에 쓰는 시간은 0.01ms 안팎

        // 우리가 끈 조명. 조명 주소 → 조명. 여기 없는 것은 절대 켜지 않는다(전등이 끈 조명을 되살리지 않게).
        private static readonly Dictionary<IntPtr, Light> Asleep = new Dictionary<IntPtr, Light>();

        // 게임이 밝기를 한 번이라도 계산한 조명. 맵 전체를 한꺼번에 찾으면 0.1초 멈추므로(인터체인지 8,670개) 게임이 다룰 때마다 하나씩 모은다.
        private static readonly HashSet<IntPtr> Known = new HashSet<IntPtr>();
        private static readonly List<(CullingLightObject Culling, Light Light)> Lights = new List<(CullingLightObject, Light)>();

        private readonly ManualLogSource _log;
        private readonly WakePatch _wake = new WakePatch();
        private readonly LampOffPatch _lampOff = new LampOffPatch();
        private int _next;
        private int _frames;

        public DarkLights(ManualLogSource log) => _log = log;

        /// <summary>레이드 도중에 켜면 이미 지나간 조명은 모을 수 없으므로 그때만 한꺼번에 찾는다.</summary>
        public void Enable(bool midRaid)
        {
            _wake.Enable();
            _lampOff.Enable();
            if (midRaid)
            {
                foreach (CullingLightObject culling in Object.FindObjectsOfType<CullingLightObject>())
                {
                    Learn(culling);
                }
            }
        }

        /// <summary>패치를 빼고 우리가 끈 조명을 모두 켠다.</summary>
        public void Disable()
        {
            foreach (Light light in Asleep.Values)
            {
                if (light != null)
                {
                    light.enabled = true;
                }
            }

            Forget();
            _wake.Disable();
            _lampOff.Disable();
        }

        /// <summary>레이드가 끝나면 조명이 사라지므로 목록만 비운다.</summary>
        public void Forget()
        {
            Asleep.Clear();
            Known.Clear();
            Lights.Clear();
            _next = 0;
            _frames = 0;
        }

        /// <summary>레이드에서 매 프레임. 조명 몇십 개만 보고 돌아온다.</summary>
        public void Frame()
        {
            for (int i = Math.Min(PerFrame, Lights.Count); i > 0; i--)
            {
                if (_next >= Lights.Count)
                {
                    _next = 0;
                }

                (CullingLightObject culling, Light light) = Lights[_next];
                if (culling == null || light == null)
                {
                    // 사라진 조명(은신처 등)은 맨 끝 것과 바꿔 빼낸다
                    Lights[_next] = Lights[Lights.Count - 1];
                    Lights.RemoveAt(Lights.Count - 1);
                    if (Lights.Count == 0)
                    {
                        return;
                    }

                    continue;
                }

                _next++;
                Sleep(culling, light);
            }

            if (++_frames == 600)
            {
                _log.LogInfo($"[graphics] unlit lights: {Asleep.Count} of {Lights.Count} are off now");
            }
        }

        private static void Learn(CullingLightObject culling)
        {
            // 가까워질수록 어두워지는 반대 방식의 조명은 뺀다(거리 값 0이 "꺼짐"이 아니다)
            if (culling != null && Known.Add(culling.Pointer) && culling.TryCast<CullingLightObjectInverse>() == null && culling._light is { } light)
            {
                Lights.Add((culling, light));
            }
        }

        private static void Sleep(CullingLightObject culling, Light light)
        {
            if (culling._lastMultiplier == 0f && light.enabled && light.intensity <= 0f)
            {
                light.enabled = false;
                Asleep[light.Pointer] = light;
            }
        }

        /// <summary>게임이 거리에 따른 밝기를 바꿀 때만 불린다. 0보다 커지면 바로 켠다.</summary>
        private sealed class WakePatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() =>
                AccessTools.DeclaredMethod(typeof(CullingLightObject), nameof(CullingLightObject.UpdateCullingObject));

            [PatchPostfix]
            private static void Postfix(CullingLightObject __instance, float multiplier)
            {
                Learn(__instance);
                if (multiplier > 0f && Asleep.Count != 0 && __instance._light is { } light && Asleep.Remove(light.Pointer))
                {
                    light.enabled = true;
                }
            }
        }

        /// <summary>전등이 꺼지거나 깨지면 그 조명은 이제 전등이 끈 것이다. 우리 목록에서 빼서 다시 켜지 않는다.</summary>
        private sealed class LampOffPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(LampLights), nameof(LampLights.TurnLights));

            [PatchPrefix]
            private static void Prefix(LampLights __instance, bool value)
            {
                if (value || Asleep.Count == 0 || __instance._lights is not { } lights)
                {
                    return;
                }

                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i] is { } light)
                    {
                        Asleep.Remove(light.Pointer);
                    }
                }
            }
        }
    }
}
