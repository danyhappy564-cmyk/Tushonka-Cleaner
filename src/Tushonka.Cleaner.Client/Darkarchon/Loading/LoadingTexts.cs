// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.Generic;

namespace Tushonka.Cleaner.Client.Darkarchon.Loading
{
    /// <summary>FuckThisLoadingScreen 설정의 한국어 이름·설명입니다. 영어는 원작 문구를 그대로 씁니다.</summary>
    internal static class LoadingTexts
    {
        internal const string LoadingKo = "11. 로딩 빠르게 (darkarchon)", LoadingEn = "11. Faster loading (darkarchon)";
        internal const string MipKo = "12. 텍스처 스트리밍 (darkarchon)", MipEn = "12. Texture streaming (darkarchon)";
        private const string Credit = " darkarchon(rootdarkarchon)의 FuckThisLoadingScreen에서 허락받아 가져왔습니다. FuckThisLoadingScreen이 같이 깔려 있으면 이 분류 전체를 그쪽이 맡습니다.";
        private const string Next = " 다음 레이드부터 적용됩니다.";
        private const string Restart = " 게임을 다시 켜야 적용됩니다.";

        internal static readonly Dictionary<string, (string Name, string Desc)> Ko = new Dictionary<string, (string, string)>
        {
            ["L1 Loading|Enabled"] = ("로딩 개선 전체 켜기", "이 분류의 로딩 변경 전체 스위치입니다. 로딩 옵션은 로딩을 시작할 때 고정되어 다음 레이드부터 적용되고, 텍스처 스트리밍 수정은 게임 시작 때 읽으므로 다시 켜야 적용됩니다." + Credit),
            ["L1 Loading|Integration Priority"] = ("로딩 스레드 우선순위", "맵 로딩 중 백그라운드 로딩 스레드의 우선순위입니다. Native는 게임 값 그대로, Normal·High는 맵 로딩(옵션에 따라 전리품 묶음 단계까지) 동안만 쓰고 끝나면 원래 값으로 돌립니다." + Next),
            ["L1 Loading|Extend Priority Through Loot Bundles"] = ("전리품 묶음 로딩에도 우선순위 적용", "전리품을 깔 때 기다리는 묶음·풀 로딩에도 위 우선순위를 씁니다. 끄면 맵 로딩에만 씁니다." + Next),
            ["L1 Loading|Loading Frame Cap Override"] = ("로딩 중 프레임 제한 바꾸기", "맵을 불러오는 동안만 아래 프레임 제한을 쓰고 수직동기화를 끕니다. 로딩이 끝나거나 실패하면 원래 값으로 돌립니다." + Next),
            ["L1 Loading|Loading Frame Limit"] = ("로딩 중 프레임 제한", "위 설정이 켜져 있을 때 맵 로딩 중에 쓰는 프레임 제한(FPS)입니다." + Next),
            ["L1 Loading|Reduce Bot Profile Preload Delay"] = ("봇 프로필 미리 받기 대기 줄이기", "레이드 시작 때 첫 봇 프로필 묶음을 받기 전 고정 대기를 500ms에서 1ms로 줄입니다. 끄면 500ms입니다." + Next),
            ["L1 Loading|Scoped Spawn Zone Lookup"] = ("스폰 구역 목록 재사용", "로딩 중 스폰 지점을 만들 때 게임이 이미 가진 봇 구역 목록을 다시 씁니다(같은 순서). 끄면 매번 장면에서 다시 찾습니다." + Next),
            ["L1 Loading|Skip Built-In Scene Bundle Probes"] = ("내장 장면의 번들 확인 건너뛰기", "번들 목록·모드·캐시 어디에도 없는 게임 내장 장면에 대해 하는 사전 번들 확인을 건너뜁니다. 모르는 경로와 실제 번들 로딩은 그대로입니다." + Next),
            ["L1 Loading|Stop Texture Worker Before Teardown"] = ("정리 전 데칼 텍스처 작업 멈추기", "데칼 렌더러가 등록된 텍스처를 모두 지우기 전에 데칼 텍스처 작업 스레드를 한 번 멈춰, 텍스처 스트리밍을 쓸 때 잠금 대기가 반복되는 것을 막습니다. 바로 적용됩니다."),
            ["L1 Loading|Bounded As-Ready Scene Activation"] = ("준비된 장면부터 켜기(개수 제한)", "추가 장면을 아래 개수까지만 동시에 불러오고, 준비되는 대로 켭니다. 첫 장면과 하위 묶음의 요청 순서는 그대로입니다." + Next),
            ["L1 Loading|Scene In-Flight Limit"] = ("동시에 불러올 장면 수", "위 방식에서 묶음마다 동시에 불러올 추가 장면의 최대 수입니다." + Next),
            ["L1 Loading|Larger Reader Batches"] = ("소리 데이터 크게 묶어 읽기", "레이드 맵 준비 중 소리 데이터를 읽을 때 아래 크기로 묶어 읽습니다. 끄면 게임 기본 300개입니다." + Next),
            ["L1 Loading|Reader Batch Size"] = ("소리 데이터 묶음 크기", "한 번에 읽는 소리 기록 수입니다(게임 기본 300). 크게 하면 한 번에 쓰는 메인 스레드 시간이 길어질 수 있습니다." + Next),
            ["L1 Loading|Non-Collecting Diagnostic Measurements"] = ("진단용 메모리 측정이 정리를 일으키지 않게", "로딩 진단의 메모리 측정이 가비지 컬렉션을 부르지 않게 합니다."),
            ["L2 MipStreaming|Synchronize Decal Results"] = ("데칼 결과 동기화(안전 수정)", "데칼 결과를 읽고 쓰는 부분을 짧은 잠금으로 보호합니다." + Restart + Credit),
            ["L2 MipStreaming|Resync Decal Texture Arrays"] = ("데칼이 네모로 보이는 문제 고치기", "텍스처 스트리밍 중 데칼 텍스처가 덜 올라온 채 묶음에 복사되면, 가장 선명한 단계를 요청했다가 올라오면 다시 복사합니다. 데칼이 단색 네모로 보이는 문제를 고칩니다." + Restart),
            ["L2 MipStreaming|Release Icon Mip Requests"] = ("아이템 아이콘 텍스처 요청 풀기", "아이템·플레이어 아이콘을 그릴 때 건 텍스처 요청과 임시 설정을 그 그리기가 끝나면(실패·취소 포함) 풉니다. 아이콘이 늦게 뜨거나 멈추는 문제를 고칩니다." + Restart),
            ["L2 MipStreaming|Account For Nonstreaming Textures"] = ("스트리밍 안 되는 텍스처 메모리 계산에 넣기", "게임의 맵·품질별 예산을 스트리밍 텍스처 몫으로 보고, 실제로 올라와 있는 스트리밍 불가 텍스처 메모리를 전체 예산에 더합니다(0.5초마다 갱신). 위 아이콘 수정이 켜져 있어야 합니다." + Restart),
            ["L2 MipStreaming|Apply Texture Quality With Streaming"] = ("스트리밍 중에도 텍스처 품질 적용", "텍스처 스트리밍을 켜면 게임이 텍스처 품질 제한을 0으로 바꿔 스트리밍 안 되는 텍스처가 원본 크기로 올라옵니다. 이 설정은 품질 제한(중간은 한 단계, 낮음은 두 단계)을 유지합니다. 높음 품질에서는 효과가 없습니다." + Restart),
            ["L2 MipStreaming|Mark Item Textures Streamable"] = ("아이템 텍스처를 스트리밍되게", "아이템·무기 번들을 불러올 때 조건이 맞는 텍스처를 스트리밍 가능으로 보이게 해 원본 크기로 올리지 않습니다. 디스크에는 작은 위치 색인만 한 번 만듭니다. 게임 설정에서 텍스처 스트리밍이 꺼져 있거나 Fika 헤드리스면 하지 않습니다." + Restart),
            ["L2 MipStreaming|Streaming Budget Override"] = ("스트리밍 예산 직접 정하기(MiB)", "이 그래픽카드에서 스트리밍 텍스처가 쓸 상한(MiB)을 모든 맵에 씁니다. 0이면 게임 값 그대로입니다. 가장 무거운 스트리트에서 아래 버튼으로 재 보는 것을 권합니다. '스트리밍 안 되는 텍스처 메모리 계산에 넣기'가 켜져 있어야 동작합니다. 0.5초 안에 적용됩니다."),
            ["L2 MipStreaming|Measure Streaming Budget"] = ("스트리밍 예산 재기", "게임 그래픽 설정에서 텍스처 스트리밍을 켜고 스트리트에서 버튼을 누른 뒤 60초 동안 둘러보고(조준경 포함) 적용을 누릅니다. 결과는 BepInEx/config/Tushonka-Cleaner-Loading/dumps/streaming-budget와 BepInEx/LogOutput.log에 남습니다. 웹 화면에서는 켜면 측정이 시작되고 저절로 다시 꺼집니다(레이드 안에서)."),
            ["L2 MipStreaming|Apply Measured Budget"] = ("잰 예산 적용", "마지막으로 잰 권장값을 '스트리밍 예산 직접 정하기'에 넣습니다. 웹 화면에서는 켜면 적용되고 저절로 다시 꺼집니다. 바뀐 값은 위 칸에서 보입니다."),
        };
    }
}
