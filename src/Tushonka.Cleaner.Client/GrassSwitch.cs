using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using RenderStackStructure.DetailsStructure;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// 레이드에서 풀을 그리지 않게 한다. 게임은 프레임마다 <c>DetailsRenderer.SyncCulling</c>에 풀 자료를 넘기고,
    /// 자료가 비어 있으면 그리기 준비물을 스스로 비운다. 켜져 있는 동안만 빈 자료를 넘기므로, 끄면 다음 프레임에 원래대로 돌아온다.
    /// 지형 부품(<c>DetailAuthoring</c>)을 끄는 방법은 풀이 그대로 보인다(2026-12-23 해안에서 확인).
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
    }
}
