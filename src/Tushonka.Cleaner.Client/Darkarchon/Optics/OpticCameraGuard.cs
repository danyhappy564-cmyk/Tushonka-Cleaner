// SPDX-License-Identifier: MIT
// FuckTheseOptics 0.4.3 by rootdarkarchon, Copyright (c) 2026 rootdarkarchon, MIT License (full text in NOTICE.md).
// Ported into Tushonka Cleaner with his permission from the released DLL (no public source). The correction logic is
// unchanged; its debug diagnostics were left out and the frame count lives in Shared/OpticGuardCounter.cs (unit tested).
//
// The optic (scope) camera renders the whole scene a second time. When the sight it belongs to is gone or disabled
// (weapon swapped or dropped, death while aiming) EFT can leave that camera on. After 3 such frames in a row this turns
// it off the way the game does when a sight is disabled.
using System;
using BepInEx.Logging;
using EFT.CameraControl;
using UnityEngine;

namespace Tushonka.Cleaner.Client.Darkarchon.Optics
{
    internal sealed class OpticCameraGuard
    {
        private readonly OpticGuardCounter counter = new OpticGuardCounter();
        private readonly ManualLogSource log;
        private bool failed;

        /// <summary>바로잡은 횟수(이번 게임 실행 동안). F12 상태와 레이드 끝 기록에 씁니다.</summary>
        internal int Corrections { get; private set; }
        internal int RaidCorrections { get; set; }

        internal OpticCameraGuard(ManualLogSource log) { this.log = log; }

        internal void Update()
        {
            if (failed) return;
            try { Tick(); }
            catch (Exception ex)
            {
                failed = true;
                log.LogError("[O1] Optic camera guard failed and is disabled: " + ex);
            }
        }

        private void Tick()
        {
            if (!CameraManager.Exist) { counter.Reset(); return; }
            OpticCameraManager manager = CameraManager.Instance.OpticCameraManager;
            Camera camera = manager == null ? null : manager.Camera;
            if (camera == null || !camera.gameObject.activeSelf) { counter.Reset(); return; }
            OpticSight sight = manager.CurrentOpticSight;
            bool usable = sight != null && sight.isActiveAndEnabled;
            if (!counter.Step(usable)) return;
            manager.OnOpticSightDisabled(sight);
            if (camera.gameObject.activeSelf) camera.gameObject.SetActive(false);
            Corrections++;
            RaidCorrections++;
            if (Corrections <= 5 || Corrections % 50 == 0)
                log.LogInfo($"[O1] optic camera was left on without a usable sight for {OpticGuardCounter.BadFramesBeforeCorrection} frames, turned it off (total {Corrections})");
        }
    }
}
