using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using RenderStackStructure.DetailsStructure;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// 레이드에서 풀을 그리지 않게 한다. 게임은 프레임마다 <c>DetailsRenderer.SyncCulling</c>에 풀 자료를 넘긴다.
    /// 빈 자료를 넘기면 "무엇이 보이는지 계산하는 요청"만 없어지고, 마지막으로 보인 풀 목록과 녹화해 둔 그리기 명령은 남아서
    /// 풀이 그대로 보인다(2026-12-23 해안에서 확인). 그래서 그 목록과 명령까지 비운다.
    /// 끄면 게임이 다음 프레임에 요청과 목록을 새로 만든다.
    /// </summary>
    internal sealed class GrassSwitch : ModulePatch
    {
        private readonly ManualLogSource _log;
        private bool _hiding;
        private bool _failed;

        public GrassSwitch(ManualLogSource log) => _log = log;

        /// <summary>1초에 한 번, 메인 스레드에서 부른다. 켤 때만 패치를 걸고 끄면 뺀다(평소에는 부담 0).</summary>
        public void Tick(bool hide)
        {
            if (hide == _hiding || _failed)
            {
                return;
            }

            try
            {
                if (hide)
                {
                    Enable();
                }
                else
                {
                    Disable();
                }

                _hiding = hide;
            }
            catch (Exception ex)
            {
                _failed = true;
                _log.LogWarning($"[grass] could not change grass drawing: {ex.Message}");
            }
        }

        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(DetailsRenderer), nameof(DetailsRenderer.SyncCulling));

        [PatchPrefix]
        private static void Prefix(ref DetailsResources resources) => resources = null;

        /// <summary>요청이 없어진 뒤에 비운다. 목록이 없으면 게임의 그리기·그림자 함수가 스스로 건너뛴다.</summary>
        [PatchPostfix]
        private static void Postfix(DetailsRenderer __instance)
        {
            if (__instance._recorded)
            {
                __instance._cmd.Clear();
                __instance._recorded = false;
            }

            __instance.ClearMotionRecord();
            if (__instance._args != null)
            {
                __instance.ReleaseVisibility();
            }
        }
    }
}
