# 1.3.0 인게임 시험 기록 (EngineFixes 통합)

2026-12-06, SPT 4.1.6, 시험 프로필(dsa), 모드 설치 상태는 평소 게임과 같음(SAIN·ORBIT·Ladders·Icebreaker·Bright Lasers 등 포함).

## ① 오프라인 시험

- 단위 시험 117개 통과, 원작 시험 13/13(대상 175개) 통과. 빌드 경고 0(Release·Bench).

## ② 성능 (보류)

- 첫 측정(`ef-130`)은 무효: LosslessScaling의 타르코프 프로필이 자동으로 붙은 상태라 모든 값이 14.7ms(68fps)로 막혀 있었다.
- 다시 잴 때는 LosslessScaling을 끈 뒤. 측정 도구가 이제 켜져 있으면 시작하지 않고, 막힌 값을 보면 멈춘다.

## ③ 안정성

자동 레이드(봇끼리 싸우는 시뮬, 관전자 무적) 기본값(E 실험 8개 끔) 그대로.

| 판 | 맵 | 길이 | 결과 | 투숀카·EngineFixes 오류 |
|---|---|---|---|---|
| 1 | 공장(낮) | 20분 | 시간 만료로 정상 종료, 봇 82명 등장·76명 사망, 멈춤 0 | 0 |
| 2 | 세관 | 20분 | 정상 종료, 봇 84명·76명 사망, 멈춤 0 | 0 |
| 3 | 스트리트 | 42분 | 정상 종료, 봇 23명·15명 사망 | 0 |

- 판마다 레이드 → 메뉴 → 다음 레이드로 이어져 복귀도 확인.
- 스트리트 42분 동안 게임 작업 메모리 39.3 → 40.9GB(5분 간격 9번, `stability/streets-42min-perf.csv`), 관리 메모리는 3.9~5.5GB 사이를 오르내림(꾸준히 새는 모습 없음).
- 게임 오류 로그의 NullReferenceException 두 종류는 1.3.0과 무관함을 확인:
  - 레이드 끝 `BaseLocalGame.CleanUp`: 1.3.0 이전(12-04) 시뮬 판에도 같은 오류(44·20건).
  - 스트리트 `OfflinePlayerCulling.ApplyVisibleState`(9건, 봇 1명): 게임 원본이 지난번에 담아 둔 렌더러 목록을 다시 쓰는데 그사이 봇 장비 렌더러가 없어진 경우. 스택에 보이는 EngineFixes 틱 함수(`FrameAllocOpt`)는 게임 원본 람다(GameWorld.PlayerTick)와 같은 일을 하는 자리일 뿐이고, EngineFixes에는 플레이어 렌더러를 없애는 코드가 없다.

## ④ 봇 행동 비교 (같은 SAIN 빌드, E 끔 ↔ 켬)

E를 끈 판은 F12 26번 "E1~E6 전부 끄기(비교 시험용)"를 켜서 돌렸다.

| 판 | 등장 | 사망 | 멈춤 | 벽 보기(표본) | 끌어오기 |
|---|---|---|---|---|---|
| E 끔, 공장 | 69 | 62 | 0 | 116/3620 | — |
| E 끔, 세관 | 86 | 78 | 0 | 135/4199 | 5 |
| E 켬, 세관(다시) | 93 | 82 | 0 | 134/4311 | 11 |

- 첫 E 켬 세관 판의 끌어오기 45회는 다시 돌린 판에서 11회 → 판마다 크게 흔들리는 값(경기장 밖에 15초 넘게 있던 비전투 봇을 되돌린 횟수)이라 회귀로 보지 않음. 벽 보기 비율·멈춤은 같다.

## ⑤ 화면 확인

- 로그·자동 레이드로 판단이 끝나 촬영은 하지 않았다. 판 시작 화면만 `stability/*.png`.
- UIFixes 아이템 태그와 E6 아이템 불러오기 빠르게의 공존은 코드로 확인(Harmony는 prefix가 원본을 건너뛰어도 postfix를 실행). 시험 프로필에 태그 붙은 아이템이 없어 화면 확인은 못 함.

## ⑥ 메뉴 끊김 시간 (E6 메뉴·창고·상인 끔 ↔ 켬)

2026-12-07 00:30, 원작 0.21.1 이식 판, LosslessScaling 끔. 게임을 두 번 켜서 화면마다 처음 열기 2번·다시 열기 4번(`perfprobe/menu-bench.ps1`, 결과 `results/menu-130`).

| 화면 | 열기 | 최대 멈춤 ms E6 끔 → 켬 | 50ms 넘는 프레임 끔 → 켬 |
|---|---|---:|---:|
| 창고 | 처음 | 239 → 172 | 2.5 → 2.5 |
| 창고 | 다시 | 37 → 36 | 0 → 0 |
| 상인 | 처음 | 61 → 52 | 1.0 → 0.5 |
| 상인 | 다시 | 27 → 25 | 0 → 0 |
| 벼룩시장 | 처음 | 252 → 126 | 3.5 → 3.0 |
| 벼룩시장 | 다시 | 86 → 96 | 1.0 → 1.0 |

- 처음 여는 순간의 가장 긴 멈춤이 창고 약 −28%, 벼룩시장 약 −50% 줄었다. 다시 열 때는 차이가 측정 흔들림 안이다.
- 표본이 화면마다 2~4번뿐이라 "처음 열기에서 줄어듦" 정도로만 쓴다.

## ⑦ 원작 EngineFixes 공존

- 원작 0.21.1(4da876a 빌드)을 같이 깔고 시작: 원작 초기화(Native=True, Caves=19), 투숀카 `[EngineFixes] original EngineFixes 0.21.1 detected: it handles all of E1-E7, Tushonka installs none of them`.
- **찾은 구멍**: 원작은 BetterClimbing·Smoothie 말고는 양보하지 않아, 투숀카 기존 기능 P1(에어드랍)·P4(꺼진 충돌체)·L2(텍스처 스트리밍)·F3(먼 그림자)·F5(화면 효과)가 원작과 같은 함수에 두 번 설치되고 있었다(로그 `feature owners: P1=Tushonka … L2=Tushonka … F3=Tushonka`).
- **수정(8e9ab1a)**: 원작 쪽 그 기능·분류 스위치가 켜져 있으면 투숀카가 양보. 다시 시작한 로그: `original EngineFixes handles the same work, Tushonka steps aside for: P1 P4 L2 F3`, `Texture streaming fixes (L2) left to the original EngineFixes.` (F5는 Hollywood FX 때문에 원래 꺼짐). 투숀카·EngineFixes 오류 0.
- 원작을 같이 깐 채 세관 20분 자동 레이드(`stability/customs-with-original-ef-start.png`): 시간 만료로 정상 종료, 봇 79명 등장·69명 사망, 멈춤 0, 벽 보기 180/4654, 끌어오기 17, 평균 65fps. 투숀카·EngineFixes 오류 0. 게임 오류 로그는 레이드 끝 `BaseLocalGame.CleanUp`(65건)과 봇 구급 `BotFirstAid.CG_ApplyToSelf`(2건) — 둘 다 12-04 로그에도 있던 것. SimLab 오류 4건은 MagCheckInterrupt가 Fika를 찾는 경고.
