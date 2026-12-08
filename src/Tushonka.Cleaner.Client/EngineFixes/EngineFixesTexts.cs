// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.Generic;

namespace Tushonka.Cleaner.Client.EngineFixes
{
    /// <summary>EngineFixes(E1~E7) 설정의 한국어 분류·이름·설명입니다. 영어는 원작 문구를 그대로 씁니다. 키는 원작 Settings 필드 이름.</summary>
    internal static class EngineFixesTexts
    {
        internal static readonly (string Ko, string En)[] Categories =
        {
            ("20. E1 엔진 코어 빠르게 (EngineFixes)", "20. E1 Engine core speedups (EngineFixes)"),
            ("21. E2 안 보이는 것·조명·그림자 (EngineFixes)", "21. E2 Visibility, lights and shadows (EngineFixes)"),
            ("22. E3 그래픽·텍스처·레이드 수정 (EngineFixes)", "22. E3 Graphics, textures and raid fixes (EngineFixes)"),
            ("23. E4 물리·이동 (EngineFixes)", "23. E4 Physics and movement (EngineFixes)"),
            ("24. E5 메모리·끊김 (EngineFixes)", "24. E5 Memory and stutter (EngineFixes)"),
            ("25. E6 메뉴·UI 빠르게 (EngineFixes)", "25. E6 Menu and UI speedups (EngineFixes)"),
            ("26. E7 문제 해결 (EngineFixes)", "26. E7 Troubleshooting (EngineFixes)"),
        };

        internal const string Credit = " odt1의 SPT-EngineFixes(MIT)에서 가져왔습니다. 원작이 같이 깔려 있으면 E1~E7 전부를 원작이 맡습니다.";
        internal const string ExperimentalKo = " (실험)";
        internal const string ExperimentalEn = " (experimental)";

        internal static readonly Dictionary<string, (string Name, string Desc)> Ko = new Dictionary<string, (string, string)>
        {
            // E1 엔진 코어
            ["EnableNativePatches"] = ("엔진 코어 빠르게 전체 켜기", "게임 엔진 파일(UnityPlayer·Mono) 안의 느린 반복 코드를 빠른 CPU 명령으로 바꿉니다. 게임 빌드와 바이트가 정확히 맞을 때만 적용하고, 하나라도 다르면 건드리지 않습니다. 레이드·메뉴 FPS가 오릅니다."),
            ["JobWorkerThreads"] = ("작업 스레드 수 (0 = 게임 기본)", "보이는지 판정·조명 같은 병렬 작업에 쓰는 CPU 스레드 수입니다. 0이면 게임이 정합니다. 대부분 0이 가장 좋습니다."),
            ["FastMonoWriteBarriers"] = ("스크립트 메모리 추적 빠르게", "모드·게임 스크립트가 값을 쓸 때마다 도는 메모리 추적 코드를 짧게 바꿉니다."),
            ["SkipMonoCoopGcStubs"] = ("쓰지 않는 스크립트 스레드 검사 건너뛰기", "이 게임에서 쓰지 않는 스레드 협력 검사 코드를 건너뜁니다."),
            ["FastUnityMipStreaming"] = ("텍스처 스트리밍 거리·합치기 계산 빠르게", "멀리 있는 봇이 손에 든 무기의 텍스처 순서를 빼앗던 엔진 버그를 고치고, 텍스처 스트리밍 합치기 계산을 빠른 CPU 명령으로 바꿉니다. 결과는 같습니다. 이 설정과 '텍스처 스트리밍 고치기'가 모두 켜져 있고 게임 그래픽 설정의 'MIP Streaming'이 켜져 있을 때만 동작합니다."),
            ["FastUnityCoreLoops"] = ("엔진 보이는지·AI 장애물 반복 빠르게", "엔진이 매 프레임 도는 보이는지 판정과 봇 길 장애물 반복을 빠른 명령으로 바꿉니다. 결과는 같습니다."),
            ["FastUnityLodLoopV2"] = ("물체 세부 단계 거리 계산 빠르게", "물체마다 어떤 세부 단계(LOD)를 쓸지 거리 계산을 빠르게 합니다."),
            ["FastUnityShaderProps"] = ("재질·셰이더 값 찾기 빠르게", "그릴 때마다 하는 재질 값 찾기를 빠르게 합니다."),
            ["FastUnityLightLoops"] = ("켜진 조명 찾기 빠르게", "화면에 영향을 주는 조명을 찾는 반복을 빠르게 합니다."),
            ["FastUnityUiPass"] = ("필요 없는 HUD 배치 다시 계산 막기", "바뀐 것이 없는데 화면 UI 배치를 다시 계산하는 것을 막습니다."),
            ["FastUnityJobWait"] = ("엔진 스레드 대기 시계 캐시", "스레드가 서로 기다릴 때 매번 읽는 시계를 한 번만 읽습니다."),
            ["JobWaitSpinUs"] = ("스레드 대기 회전 시간 (마이크로초, 음수 = 기본)", "스레드가 잠들기 전에 기다리는 시간입니다. 기본값을 권장합니다."),
            // E2 안 보이는 것·조명·그림자
            ["EnableCullingAndShadows"] = ("안 보이는 것·조명·그림자 줄이기 전체 켜기", "이 분류 전체 스위치입니다."),
            ["CullerWarmupMode"] = ("레이드 시작 미리 계산 속도 (처음 몇 초 끊김)", "레이드에 들어온 직후 먼 물체·그림자 줄이기 계산을 한 번 미리 해 둡니다. Aggressive(기본)는 처음 5~8초 안에 몰아서 끝내 출발 전에 제 속도를 냅니다. Balanced는 9~14초, Smooth는 8초 뒤부터 15~24초에 걸쳐 나눠 처음 몇 초가 가장 부드럽습니다. 레이드 중 FPS는 셋 다 같습니다."),
            ["StaticLodCull"] = ("멀거나 화면 밖 물체 세부 갱신 건너뛰기", "멀리 있거나 화면 밖에 있는 고정 물체의 세부 단계 갱신을 건너뜁니다. 물체를 지우지는 않습니다."),
            ["OptimizeCullingManager"] = ("보이는지·조명 거리 판정 빠르게", "게임의 보이는지 관리자가 하는 거리·범위 판정을 빠르게 다시 짭니다."),
            ["OptimizeLightSystems"] = ("맵 조명·램프 갱신 빠르게", "변하지 않는 램프는 매 프레임 갱신하지 않고, 바뀌면 바로 반영합니다."),
            ["CullShadowProxies"] = ("범위 밖 그림자 전용 메시 건너뛰기", "그림자만 만드는 보이지 않는 메시 중 그림자 거리 밖에 있는 것을 그리지 않습니다."),
            ["ShadowProxyMinSize"] = ("이보다 작은 그림자 전용 메시 건너뛰기 (m)", "아주 작은 그림자 전용 메시를 그리지 않는 크기 기준입니다."),
            ["PauseIdleDistantShadows"] = ("가만히 있을 때 먼 지형 그림자 다시 그리기 멈춤", "플레이어와 해가 거의 움직이지 않으면 먼 지형 그림자를 다시 그리지 않습니다."),
            ["DistantShadowMoveMeters"] = ("먼 그림자 다시 그리는 이동 거리 (m)", "이만큼 움직이면 먼 그림자를 다시 그립니다."),
            ["DistantShadowSunDeg"] = ("먼 그림자 다시 그리는 해 움직임 (도)", "해가 이만큼 움직이면 먼 그림자를 다시 그립니다."),
            // E3 그래픽·텍스처·레이드 수정
            ["EnableRenderingAndRaidFixes"] = ("그래픽·레이드 수정 전체 켜기", "이 분류 전체 스위치입니다."),
            ["PauseHiddenMenuVideos"] = ("레이드 중 숨은 메뉴 배경 영상 멈춤", "레이드 중 보이지 않는 메인 메뉴 배경 영상을 멈춥니다."),
            ["FixAmbientAndSpawnLeaks"] = ("화면 밖 주변광 건너뛰기·레이드 누수 고침", "화면 밖 주변광 계산을 건너뛰고, 스폰 대기·에어드랍이 레이드 뒤에 남는 것을 정리합니다."),
            ["TrimIdleGpuPasses"] = ("꺼진 화면 효과·끝난 그림자 섞기 건너뛰기", "효과가 0인 화면 효과와 이미 끝난 그림자 섞기 작업을 GPU에 보내지 않습니다."),
            ["OptimizeVolumetricLights"] = ("안 쓰는 빛줄기 건너뛰기·조준경 빛 텍스처 고침", "보이지 않는 볼류메트릭 빛을 건너뛰고 조준경 화면의 빛 텍스처를 다시 만들지 않게 합니다."),
            ["UseEngineFixesTextureStreaming"] = ("텍스처 스트리밍을 EngineFixes 방식으로", "켬(기본): 아래 E3 텍스처 스트리밍 수정이 맡고, 투숀카의 'L2 텍스처 스트리밍'은 쉽니다. 끔: 1.3.0과 같이 L2가 맡고 E3 텍스처 수정은 쉽니다. 둘은 같은 게임 코드를 고쳐서 하나만 돕니다. 게임 그래픽 설정의 'MIP Streaming'이 켜져 있어야 효과가 있고, 바꾼 뒤에는 게임을 다시 켜야 합니다."),
            ["FixMipStreaming"] = ("텍스처 스트리밍 고치기", "게임의 'MIP Streaming' 설정을 따르면서(꺼져 있으면 아무것도 안 함) 맵마다 작게 정해진 텍스처 예산을 그래픽카드 메모리에 맞게 정하고, 손에 든 무기·부착물·손을 늘 선명하게, 아이템 아이콘·살펴보기 창이 흐린 문제와 데칼 오류를 고칩니다. 업스케일러(DLSS·FSR) 선명도도 바로잡습니다."),
            ["MipStreamingVramBudgetPercent"] = ("텍스처 스트리밍 VRAM 비율 (%)", "텍스처 스트리밍에 쓰는 그래픽 메모리 비율입니다."),
            ["MipStreamingMemoryBudgetMb"] = ("텍스처 스트리밍 VRAM 직접 지정 (MB, 0 = 자동)", "0이 아니면 위 비율 대신 이 값을 씁니다."),
            ["MipStreamingRenderersPerFrame"] = ("프레임당 확인하는 물체 수", "텍스처 단계를 다시 정할 물체를 프레임마다 몇 개 볼지입니다."),
            ["MipStreamingUploadTimeSliceMs"] = ("프레임당 텍스처 올리기 시간 (ms)", "한 프레임에 텍스처를 그래픽 카드로 올리는 시간 한도입니다."),
            ["MipStreamingUploadBufferMb"] = ("텍스처 올리기 RAM 버퍼 (MB, 0 = 자동)", "텍스처를 올리기 전에 잠시 담아 두는 RAM 크기입니다."),
            ["MipStreamingMaxIoRequests"] = ("동시 디스크 읽기 수 (0 = 자동)", "텍스처를 디스크에서 동시에 읽는 개수입니다."),
            ["ProtectFirstPersonWeaponMips"] = ("손에 든 무기·부착물·손 선명하게 유지", "1인칭 무기 텍스처가 흐려지지 않게 지킵니다."),
            ["OpticCameraMipBiasOffset"] = ("조준경 화면 텍스처 선명도 보정", "조준경 안 화면의 텍스처 선명도를 조절합니다."),
            ["MipStreamingUseDxgiBudget"] = ("윈도 실시간 VRAM 예산 쓰기", "1초마다 윈도에 남은 그래픽 메모리를 물어 텍스처 예산을 맞춥니다. 브라우저·방송 프로그램이 VRAM을 쓰면 그만큼 줄입니다. 'VRAM 직접 지정'이 0보다 크면 쓰지 않습니다. 리눅스·Proton이나 ReShade·RTSS 같은 오버레이에서 값이 이상하면 끄십시오(그래픽카드 메모리의 80%를 상한으로 씀)."),
            ["MipStreamingRetainUnusedMips"] = ("고개를 돌려도 불러온 텍스처 유지", "이미 불러온 텍스처를 예산 안에서 그래픽 메모리에 남겨, 뒤를 돌아볼 때 텍스처가 흐려졌다 선명해지는 것과 끊김을 없앱니다. 예산이 차면 먼 텍스처부터 비웁니다. 6~8GB 그래픽카드에서 VRAM이 모자라면 끄십시오."),
            ["FixGpuDrivenMipStreaming"] = ("풀·작은 돌·창문 텍스처 선명하게", "한꺼번에 그리는 풀·작은 돌·창문은 게임의 텍스처 관리에서 빠져 바로 앞에서도 두 단계 흐리게 보입니다. 이 물체들의 텍스처 단계를 직접 정해 선명하게 합니다. VRAM을 맵당 약 7~25MB 더 쓰고, VRAM이 적은 그래픽카드에서는 스스로 줄입니다."),
            ["MainCameraMipBiasOffset"] = ("월드 텍스처 선명도 보정", "텍스처 스트리밍이 켜져 있을 때 화면 전체 텍스처 선명도를 조절합니다. 0이면 원래 선명도(DLSS·FSR 포함), 음수(-0.5)는 더 선명하게(VRAM 조금 더), 양수(+0.5)는 VRAM 절약(6~8GB 그래픽카드)입니다. 보통 0이 좋습니다."),
            ["SortOpaqueByMaterial"] = ("불투명 지형을 재질별로 묶어 그리기", "같은 재질끼리 묶어 그려 그리기 전환을 줄입니다."),
            ["DisableOtherMuzzleShadows"] = ("다른 캐릭터 총구 화염 그림자 끄기", "다른 캐릭터가 쏠 때 생기는 총구 불빛의 그림자를 끕니다."),
            ["CacheCloudCommandBuffers"] = ("하늘 구름 그리기 명령 캐시", "구름 그리기 명령을 매 프레임 새로 만들지 않습니다."),
            // E4 물리·이동
            ["EnablePhysicsAndMovement"] = ("물리·이동 수정 전체 켜기", "이 분류 전체 스위치입니다."),
            ["CapRaidPhysics60Hz"] = ("레이드 물리 계산 60Hz 제한", "프레임이 60보다 높을 때 레이드 물리 계산을 초당 60번으로 제한해 CPU 부담을 줄입니다. 원작처럼 기본 끔입니다(투숀카 1.3.0 봇 없는 측정에서 이득이 오차 안). 주사율이 높은 모니터에서는 움직임 느낌이 조금 다를 수 있습니다. 90fps 넘게 쓰고 CPU 여유가 더 필요하면 켜 보십시오."),
            ["FinerPhysicsBroadphase"] = ("맵 충돌 격자 촘촘하게 (16×16)", "충돌 후보를 찾는 격자를 촘촘하게 나눠 불필요한 충돌 검사를 줄입니다."),
            ["SkipUnusedHitTriggers"] = ("쓰지 않는 충돌 트리거 검사 건너뛰기", "아무도 듣지 않는 피격 트리거 검사를 건너뜁니다. 트리거를 쓰는 모드가 있으면 스스로 물러납니다."),
            ["FixVaultingRaycasts"] = ("지나친 뛰어넘기 장애물 검사 고침", "평지에서도 계속 도는 뛰어넘기 장애물 광선 검사를 줄입니다."),
            ["AutoVaultScanHz"] = ("자동 뛰어넘기 검사 횟수 (초당)", "자동 뛰어넘기가 켜져 있을 때 장애물을 확인하는 빈도입니다."),
            ["OptimizeCombatPhysics"] = ("죽은 봇 충돌체·레이저·BTR 물리 고침", "죽은 봇 충돌 계산, 레이저 그리기 반복, 탄피·BTR 물리 낭비를 줄입니다."),
            ["ShellPhysicsMaxDistance"] = ("탄피 튕김 물리 거리 (m, 0 = 기본)", "이 거리 밖의 탄피는 물리 계산을 하지 않습니다."),
            // E5 메모리·끊김
            ["EnableMemoryAndAllocOpt"] = ("메모리·끊김 줄이기 전체 켜기", "이 분류 전체 스위치입니다."),
            ["PauseRaidGc"] = ("레이드 중 GC 멈춤 (RAM 많은 PC)", "레이드 중 메모리 정리(GC)를 멈추고 RAM이 많이 늘면 한 번에 정리합니다. 원작도 기본 끔이고, 투숀카 RAM 정리 GC가 이 일을 맡습니다."),
            ["RaidGcHeadroomGb"] = ("이만큼 RAM이 늘면 레이드 중 정리 (GB)", "GC 멈춤을 켰을 때 정리하는 기준입니다."),
            ["CoordinateInventoryGc"] = ("인벤토리 열 때 작은 메모리 정리", "인벤토리를 여는 순간처럼 끊겨도 티가 안 나는 때에 작은 정리를 합니다."),
            ["InventoryGcMinGrowthMb"] = ("인벤토리 정리 최소 RAM 증가 (MB)", "이만큼 늘었을 때만 정리합니다."),
            ["InventoryGcCooldownSec"] = ("인벤토리 정리 간격 (초)", "정리 사이의 최소 간격입니다."),
            ["ReuseTlsBuffers"] = ("암호화 통신 버퍼 다시 쓰기", "서버 통신 때마다 새 버퍼를 만들지 않습니다."),
            ["ReuseEmptyGuiLayout"] = ("빈 모드 오버레이 배치 메모리 다시 쓰기", "아무것도 그리지 않는 모드 화면이 매 프레임 메모리를 만들지 않게 합니다."),
            ["TrimVanillaFrameAllocs"] = ("매 프레임 불필요한 메모리 할당 줄이기", "게임이 매 프레임 버리는 작은 할당을 없앱니다."),
            // E6 메뉴·UI
            ["EnableMenuAndUiOpt"] = ("메뉴·창고·상인 빠르게 전체 켜기", "이 분류 전체 스위치입니다."),
            ["FastMongoIdParse"] = ("아이템 ID 읽기·상인 분류 확인 빠르게", "아이템 ID 해석과 상인 분류 확인을 빠르게 합니다."),
            ["FastItemDeserializer"] = ("서버 아이템 데이터 불러오기 빠르게", "서버에서 받은 아이템 데이터를 빠르게 읽습니다."),
            ["FastWishlistEvents"] = ("아이템 많을 때 위시리스트 느려짐 고침", "아이템을 많이 볼 때 위시리스트 이벤트가 쌓여 느려지는 것을 고칩니다."),
            ["FastHandbookLookup"] = ("아이템 분류·핸드북 찾기 빠르게", "핸드북·분류 찾기를 빠르게 합니다."),
            ["FastFilterPanel"] = ("창고·플리·상인 필터 탭 빠르게", "필터 탭을 누를 때의 반복 계산을 줄입니다."),
            ["TrimTradingItemViewRebuilds"] = ("상인·위시리스트 아이콘 다시 그리기 줄이기", "바뀌지 않은 아이콘을 다시 그리지 않습니다."),
            ["FastCompoundExtraSize"] = ("가방·리그 크기 계산 빠르게", "가방·리그 안 아이템 크기 계산을 빠르게 합니다."),
            ["FastUiBindableEvents"] = ("메뉴 UI 이벤트 빠르게", "메뉴 UI 이벤트 연결·해제를 빠르게 합니다."),
            // E7 문제 해결
            ["DisableAllFixes"] = ("E1~E6 전부 끄기 (비교 시험용)", "켜면 E1~E6을 모두 끕니다. 게임을 다시 켜면 자동으로 꺼집니다(실수로 계속 꺼 두지 않도록)."),
            ["DetailedPatchLogging"] = ("시작 진단을 자세히 로그에 쓰기", "문제를 찾을 때만 켭니다."),
        };
    }
}
