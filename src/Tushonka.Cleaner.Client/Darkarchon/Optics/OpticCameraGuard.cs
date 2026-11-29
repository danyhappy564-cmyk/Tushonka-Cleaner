// SPDX-License-Identifier: MIT
// FuckTheseOptics 0.4.3 by rootdarkarchon, Copyright (c) 2026 rootdarkarchon, MIT License (full text in NOTICE.md).
// Ported into Tushonka Cleaner with his permission from the released DLL (no public source). The correction logic is
// unchanged; its debug diagnostics were left out and the frame count lives in Shared/OpticGuardCounter.cs (unit tested).
//
// The optic (scope) camera renders the whole scene a second time. When the sight it belongs to is gone or disabled
// (weapon swapped or dropped, death while aiming) EFT can leave that camera on. After 3 such frames in a row this turns
// it off the way the game does when a sight is disabled.
//
// 1.2.1: PiP-Disabler disables the OpticSight on purpose while aiming and keeps the camera object alive, so the check
// above misfired on every aim and broke its scope view. While PiP-Disabler is on, this guard steps aside (OpticGuardPolicy).
using System;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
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

        // PiP-Disabler 설정은 첫 확인 때 한 번 찾아 둡니다(그때는 모든 플러그인이 올라와 있습니다).
        private bool pipResolved, pipLoaded, pipStepAsideLogged;
        private ConfigEntry<bool> pipEnabled;

        /// <summary>PiP-Disabler가 조준경을 맡고 있어 O1이 쉬는 중인지입니다.</summary>
        internal bool SteppingAside { get; private set; }

        private bool PipDisablerOn()
        {
            if (!pipResolved)
            {
                pipResolved = true;
                if (Chainloader.PluginInfos.TryGetValue(OpticGuardPolicy.PipDisablerGuid, out PluginInfo info))
                {
                    pipLoaded = true;
                    ConfigFile config = info.Instance == null ? null : info.Instance.Config;
                    if (config != null) config.TryGetEntry("General", "Mod Enabled", out pipEnabled);
                    log.LogInfo("[O1] PiP-Disabler found" + (pipEnabled == null ? " (its on/off setting was not found, O1 stays off)" : "") + ": O1 steps aside while it is on.");
                }
            }
            return OpticGuardPolicy.StepAside(pipLoaded, pipEnabled == null ? (bool?)null : pipEnabled.Value);
        }

        private void Tick()
        {
            SteppingAside = PipDisablerOn();
            if (SteppingAside)
            {
                counter.Reset();
                if (!pipStepAsideLogged) { pipStepAsideLogged = true; log.LogInfo("[O1] PiP-Disabler is on: optic camera guard paused."); }
                return;
            }
            pipStepAsideLogged = false;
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
