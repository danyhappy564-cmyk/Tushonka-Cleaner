using System;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using Tushonka.Cleaner.Client.External;
using UnityEngine;
using Bloom = RenderStackStructure.ImageEffects.UltimateBloomStructure.UltimateBloom;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// 화면이 달라 보이지 않으면서 그리는 일을 줄이는 기능 세 개. 같은 일을 하는 다른 제작자의 모드가 켜져 있으면
    /// 그 기능만 끄고 맡긴다(두 모드가 같은 곳을 동시에 바꾸지 않게).
    /// </summary>
    internal sealed class LighterGraphics
    {
        private static readonly string[] GlowOwners = { "enginefixes", "ftfx" };
        private static readonly string[] OrderOwners = { "enginefixes" };
        private static readonly string[] LightOwners = { "enginefixes", "com.rootdarkarchon.fuckthisculling" };

        private readonly ManualLogSource _log;
        private readonly Feature _glow;
        private readonly Feature _order;
        private readonly Feature _unlit;
        private readonly DarkLights _dark;
        private readonly BloomSizePatch _bloom = new BloomSizePatch();
        private Camera _sorted;
        private bool _sweeping;
        private bool _inRaid;

        public LighterGraphics(ManualLogSource log)
        {
            _log = log;
            _glow = new Feature("glow at half size", GlowOwners, on => { if (on) _bloom.Enable(); else _bloom.Disable(); });
            _order = new Feature("draw order by material", OrderOwners, on => { if (!on) RestoreOrder(); });
            _dark = new DarkLights(log);
            _unlit = new Feature("unlit lights", LightOwners, on => { if (on) _dark.Enable(_inRaid); else _dark.Disable(); });
        }

        /// <summary>매 프레임. 레이드에서 켜져 있을 때만 일한다.</summary>
        public void Frame()
        {
            if (!_sweeping)
            {
                return;
            }

            try
            {
                _dark.Frame();
            }
            catch (Exception ex)
            {
                _sweeping = false;
                _unlit.Fail(ex, _log); // 매 프레임 같은 오류를 내지 않게 이 기능만 끈다
            }
        }

        /// <summary>1초에 한 번, 메인 스레드에서 부른다. 끄면 패치를 빼고 카메라 값을 되돌린다.</summary>
        public void Tick(bool glow, bool order, bool unlit, bool inRaid)
        {
            _glow.Set(glow, _log);
            _order.Set(order, _log);
            _inRaid = inRaid;
            _unlit.Set(unlit, _log);
            bool sweep = _unlit.On && inRaid;
            if (_sweeping && !sweep)
            {
                _dark.Forget();
            }

            _sweeping = sweep;
            if (_order.On && inRaid)
            {
                ApplyOrder();
            }
            else if (_sorted != null)
            {
                RestoreOrder();
            }
        }

        // 가까운 것부터 그리려고 프레임마다 줄을 세우는 대신, 같은 재질끼리 모아 그린다. 다른 모드가 이미 바꾼 카메라는 건드리지 않는다.
        private void ApplyOrder()
        {
            Camera camera = Camera.main;
            if (camera == null || camera.opaqueSortMode != UnityEngine.Rendering.OpaqueSortMode.Default)
            {
                return;
            }

            camera.opaqueSortMode = UnityEngine.Rendering.OpaqueSortMode.NoDistanceSort;
            _sorted = camera;
        }

        private void RestoreOrder()
        {
            if (_sorted != null)
            {
                _sorted.opaqueSortMode = UnityEngine.Rendering.OpaqueSortMode.Default;
            }

            _sorted = null;
        }

        private sealed class Feature
        {
            private readonly string _name;
            private readonly string[] _owners;
            private readonly Action<bool> _apply;
            private string _owner;
            private bool _looked;
            private bool _failed;

            public Feature(string name, string[] owners, Action<bool> apply)
            {
                _name = name;
                _owners = owners;
                _apply = apply;
            }

            public bool On { get; private set; }

            public void Set(bool wanted, ManualLogSource log)
            {
                if (_failed)
                {
                    return;
                }

                // 모드는 게임이 켜질 때만 실리므로 한 번만 찾는다(첫 호출은 모든 모드가 실린 뒤다).
                if (!_looked)
                {
                    _looked = true;
                    _owner = _owners.Select(ExternalModBridge.LoadedName).FirstOrDefault(n => n != null);
                    if (_owner != null)
                    {
                        log.LogInfo($"[graphics] {_name}: left to {_owner}");
                    }
                }

                bool on = wanted && _owner == null;
                if (on == On)
                {
                    return;
                }

                try
                {
                    _apply(on);
                    On = on;
                    log.LogInfo($"[graphics] {_name}: {(on ? "on" : "off")}");
                }
                catch (Exception ex)
                {
                    _failed = true;
                    log.LogWarning($"[graphics] {_name}: turned off, the game changed: {ex.Message}");
                }
            }

            /// <summary>도는 중에 실패했을 때: 되돌리고 다시 켜지 않는다.</summary>
            public void Fail(Exception ex, ManualLogSource log)
            {
                Set(false, log);
                _failed = true;
                log.LogWarning($"[graphics] {_name}: turned off, the game changed: {ex.Message}");
            }
        }

        /// <summary>
        /// 빛 번짐은 밝은 곳을 뽑아 여러 번 줄이고 흐리게 만든 뒤 화면에 더한다. 시간은 화면 크기와 절반 크기의 단계들이 거의 다 쓰는데,
        /// 흐린 그림이라 그 단계들은 다시 절반으로 줄여도 화면이 같다(시간을 세우고 찍은 사진으로 확인). 단계 수와 번짐 폭을 정하는 크기 값은 원래대로 둔다.
        /// 마지막에 더하는 바탕 화면은 원래 크기 그대로다.
        /// </summary>
        private sealed class BloomSizePatch : ModulePatch
        {
            private static int _full;

            protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Bloom), nameof(Bloom.GetTemporaryRT));

            [PatchPrefix]
            private static void Prefix(Bloom __instance, ref int width, ref int height, out Vector2Int __state)
            {
                __state = default;
                int index = __instance._temporaryRtIndex;
                if (index == 0)
                {
                    _full = width; // 화면마다 첫 그림판이 화면 크기다
                }

                if (width < 2 || height < 2 || width * 2 < _full)
                {
                    return;
                }

                __state = new Vector2Int(width, height);
                width /= 2;
                height /= 2;

                // 게임은 지난번 그림판의 크기가 같으면 다시 쓴다. 아래에서 원래 크기로 적어 두었으므로 비교 전에 줄인 크기로 맞춘다.
                var pool = __instance._temporaryRts;
                if (index < pool.Count && pool[index] is { } last && last.Width == __state.x && last.Height == __state.y)
                {
                    last.Width = width;
                    last.Height = height;
                }
            }

            [PatchPostfix]
            private static void Postfix(Bloom.RTHandle __result, Vector2Int __state)
            {
                if (__state.x != 0 && __result != null)
                {
                    __result.Width = __state.x;
                    __result.Height = __state.y;
                }
            }
        }
    }
}
