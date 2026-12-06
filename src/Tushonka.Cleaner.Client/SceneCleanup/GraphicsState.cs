// SPDX-License-Identifier: GPL-3.0-only
using System;
using UnityEngine;

namespace Tushonka.Cleaner.SceneCleanup
{
    // LOD 거리 배율: 조금 더 가림 LodBalancedPercent·많이 가림 LodMaxPercent(1.3.0부터 기본 100% = 원래 거리, 1.2.x는 85%·67%), 나머지는 원래 값.
    // 그림자 해상도·거리·분할 수는 읽지도 쓰지도 않습니다. 1.1.0까지 많이 가림이 분할을 2로 줄였는데, 4분할 프리셋은 2분할 위치 값이 0이라
    // 게임이 쓰지 않는 조합이 되어 플레이어 주변에 그림자 경계 원이 생긴다는 제보가 있었습니다(1.2.0에서 뺌).
    // 레이드 중 게임 설정 화면에서 값을 바꾸면 그 값을 새 원래 값으로 받아들입니다. 마지막으로 쓴 값과 다르면 다른 쪽이 바꾼 것입니다.
    // LOD는 받아들이지 않습니다. 게임의 CameraLodBiasController가 그리는 동안 값을 잠시 바꿉니다.
    internal sealed class GraphicsState
    {
        internal const int SlotCount=8;
        private const int MinParticleBudget=4;
        private bool captured;
        private int particleBudget,pixelLights;
        private float lodBias;
        private bool softParticles,softVegetation,reflections;
        private ShadowQuality shadows;
        private int lastBudget,lastLights;
        private bool lastSoftParticles,lastSoftVegetation,lastReflections;
        private ShadowQuality lastShadows;
        internal void Capture()
        {
            if(captured) return;
            particleBudget=QualitySettings.particleRaycastBudget; pixelLights=QualitySettings.pixelLightCount;
            softParticles=QualitySettings.softParticles; softVegetation=QualitySettings.softVegetation;
            reflections=QualitySettings.realtimeReflectionProbes; shadows=QualitySettings.shadows;
            lodBias=QualitySettings.lodBias; captured=true;
            lastBudget=particleBudget; lastLights=pixelLights; lastSoftParticles=softParticles;
            lastSoftVegetation=softVegetation; lastReflections=reflections; lastShadows=shadows;
        }
        // 한 Tick에 한 속성만 적용하여 설정 변경을 분산합니다.
        internal void Apply(int slot,CleanupSettings s,SceneCleanupLevel level)
        {
            if(!captured) return;
            bool active=level>=SceneCleanupLevel.Balanced; bool max=level==SceneCleanupLevel.Max;
            switch(slot)
            {
                case 0: Adopt(ref particleBudget,lastBudget,QualitySettings.particleRaycastBudget); lastBudget=QualitySettings.particleRaycastBudget=active&&s.Particles.Value?Math.Max(particleBudget/(max?4:2),MinParticleBudget):particleBudget; break;
                case 1: Adopt(ref softParticles,lastSoftParticles,QualitySettings.softParticles); lastSoftParticles=QualitySettings.softParticles=active&&s.SoftParticles.Value?false:softParticles; break;
                case 2: Adopt(ref softVegetation,lastSoftVegetation,QualitySettings.softVegetation); lastSoftVegetation=QualitySettings.softVegetation=active&&s.SoftVegetation.Value?false:softVegetation; break;
                case 3: Adopt(ref reflections,lastReflections,QualitySettings.realtimeReflectionProbes); lastReflections=QualitySettings.realtimeReflectionProbes=active&&s.Reflections.Value?false:reflections; break;
                case 4: Adopt(ref shadows,lastShadows,QualitySettings.shadows); WriteShadows(max&&s.Shadows.Value&&shadows==ShadowQuality.All?ShadowQuality.HardOnly:shadows); break;
                case 5: break; // 예전 그림자 분할 칸. 분할은 건드리지 않습니다.
                case 6: Adopt(ref pixelLights,lastLights,QualitySettings.pixelLightCount); lastLights=QualitySettings.pixelLightCount=max&&s.Lights.Value?Math.Max(pixelLights/2,0):pixelLights; break;
                case 7: QualitySettings.lodBias=lodBias*LodFactor(level,s); break;
            }
        }
        // 간단하게만·끔은 원래 거리, 조금 더 가림과 많이 가림은 설정한 비율(1.3.0부터 기본 100%).
        private static float LodFactor(SceneCleanupLevel level,CleanupSettings s)
        {
            if(!s.Lod.Value) return 1f;
            int pct=level==SceneCleanupLevel.Max?s.LodMax.Value:level==SceneCleanupLevel.Balanced?s.LodBalanced.Value:100;
            return Math.Max(50,Math.Min(100,pct))/100f;
        }
        internal void Restore()
        {
            if(!captured) return;
            Adopt(ref particleBudget,lastBudget,QualitySettings.particleRaycastBudget); QualitySettings.particleRaycastBudget=particleBudget;
            Adopt(ref pixelLights,lastLights,QualitySettings.pixelLightCount); QualitySettings.pixelLightCount=pixelLights;
            Adopt(ref softParticles,lastSoftParticles,QualitySettings.softParticles); QualitySettings.softParticles=softParticles;
            Adopt(ref softVegetation,lastSoftVegetation,QualitySettings.softVegetation); QualitySettings.softVegetation=softVegetation;
            Adopt(ref reflections,lastReflections,QualitySettings.realtimeReflectionProbes); QualitySettings.realtimeReflectionProbes=reflections;
            Adopt(ref shadows,lastShadows,QualitySettings.shadows); WriteShadows(shadows);
            QualitySettings.lodBias=lodBias; captured=false;
        }
        private static void Adopt<T>(ref T original,T last,T current) where T:struct,IEquatable<T> { if(!current.Equals(last)) original=current; }
        private static void Adopt(ref ShadowQuality original,ShadowQuality last,ShadowQuality current) { if(current!=last) original=current; }
        // 게임 값이 Disable이면 이 값을 바꾼 적이 없으므로 쓸 일도 없습니다.
        private void WriteShadows(ShadowQuality value) { if(value!=ShadowQuality.Disable) QualitySettings.shadows=value; lastShadows=QualitySettings.shadows; }
        internal void ForgetSnapshot() { captured=false; }
    }
}
