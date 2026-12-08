<p align="center">
  <a href="README.md"><img alt="한국어 (현재 문서)" src="https://img.shields.io/badge/%ED%95%9C%EA%B5%AD%EC%96%B4-%ED%98%84%EC%9E%AC%20%EB%AC%B8%EC%84%9C-1f6feb?style=for-the-badge"></a>
  <a href="README.en.md"><img alt="English" src="https://img.shields.io/badge/English-Read%20in%20English-6e7681?style=for-the-badge"></a>
</p>

<p align="center">
  <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/"><img src="site/img/og-ko.jpg" alt="Tushonka Cleaner 소개 사이트" width="820"></a>
</p>

<h2 align="center">📖 <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/">설명은 전부 소개 사이트에 있습니다 →</a></h2>
<p align="center">맵별 성능 비교 · 왼쪽 위 창 읽는 법 · 기능별 검증 · 설치와 주의사항을 GIF와 함께 한 페이지에 정리했습니다.</p>

<p align="center">
  <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/"><img alt="소개 사이트 열기" src="https://img.shields.io/badge/%EC%86%8C%EA%B0%9C%20%EC%82%AC%EC%9D%B4%ED%8A%B8-%EC%97%B4%EA%B8%B0-913e27?style=for-the-badge"></a>
  <a href="https://github.com/danyhappy564-cmyk/Tushonka-Cleaner/releases/latest"><img alt="최신 버전 받기" src="https://img.shields.io/badge/%EC%B5%9C%EC%8B%A0%20%EB%B2%84%EC%A0%84-%EB%B0%9B%EA%B8%B0-2ea043?style=for-the-badge&logo=github&logoColor=white"></a>
</p>

---

### ⚠️ IMPORTANT NOTICE / DISCLAIMER

- **Original Author:** CactusPie
  - **Original Repository:** SPT-RamCleanerInterval
  - **Original Link:** https://github.com/CactusPie/SPT-RamCleanerInterval
  - **License:** GPL-3.0
- **Original Author:** matsix
  - **Original Repository:** SPTVRAMCleaner
  - **Original Link:** https://github.com/matsixx/SPTVRAMCleaner
  - **License:** GPL-3.0
- **Original Author:** EchoStarz
  - **Original Repository:** CompoundingPerf
  - **Original Link:** https://forge.sp-tarkov.com/mod/2415/compoundingperf
  - **License:** MIT
- **Idea Source:** Tyrian (Xenoxia8953)
  - **Original Repository:** Tyrian-DeClutterer
  - **Original Link:** https://github.com/Xenoxia8953/Tyrian-DeClutterer
  - **Note:** 작은 장식을 가린다는 착상을 참고했습니다. 코드는 사용하지 않았습니다.
- **Original Author:** darkarchon (rootdarkarchon)
  - **Original Repository:** FuckThesePhysics, FuckThisLoadingScreen, FuckTheseFX, FuckTheseOptics
  - **Original Link:** https://github.com/rootdarkarchon
  - **License:** MIT (included with permission, 1.2.0)
- **Original Author:** ODT (odt1)
  - **Original Repository:** SPT-EngineFixes 0.26.0
  - **Original Link:** https://github.com/odt1/SPT-EngineFixes
  - **License:** MIT (1.3.0)
  - **Note:** 원작 README에 따르면 여러 착상은 morphox님의 Smoothie(https://sp-mod.com/mod/3132/smoothie)에서 시작되었습니다.
- **License of This Build:** GPL-3.0. See [NOTICE.md](NOTICE.md) and [LICENSE](LICENSE).
- **This Port By:** R_F (danyhappy564-cmyk) — unofficial, AI-assisted port. Not affiliated with or endorsed by the original authors.

1. **Reflection & Take-Downs:** I deeply reflect on the ECOT incident. As an AI-assisted "vibe coder," I will immediately delete files if the original authors ask.
2. **No Re-Distribution:** These ported builds are unverified, temporary fixes. Please do NOT re-upload or share them anywhere else.
3. **Do Not Pester Original Authors:** Never report bugs or pester original modders regarding issues from my unofficial ports.
4. **Full Credit & Respect:** I will always credit original creators on GitHub and prioritize their decisions above all else.
5. **Support Original Creators:** Instead of using my ports, please visit the original authors' Forge pages to leave kind words or tips.

---

## 변경 이력

전체 변경 이력 20개는 [`changelog/`](changelog/) 폴더에 10개씩 나눠 있습니다 (번호가 클수록 최신, 최신 파일: [`CHANGELOG-002.md`](changelog/CHANGELOG-002.md)). 릴리즈별 요약은 [Releases](../../releases).

## 포함 기능

- RAM 클리너의 자동 정리·간단 확인·집중 분석·누수 추적·꺼짐 모드와 직접 설정, 웹·보고서·진단 기능을 유지합니다.
- CompoundingPerf에서는 측정으로 효과가 확인된 S9(응답 압축), S12(봇 장비 오류 수정), C1(숨겨진 메뉴 영상 일시정지)만 유지합니다. C2(착지한 에어드랍 물리 정리)는 1.2.0부터 darkarchon님의 FuckThesePhysics 코드로 바꿨습니다. 1.1.0에서 효과가 없거나 위험한 기능을 뺐으며, 기능별 수치는 [서버 기능](docs/server-optimizations.md)과 [메모리 기능](docs/ram-cleaner.md) 맨 위에 있습니다.
- 이전 모드(RAM Cleaner, CompoundingPerf, DeClutter)는 서버를 켤 때 게임 폴더의 `Tushonka-Cleaner-OldMods`로 자동으로 옮깁니다. 지우지 않으므로 필요하면 되돌릴 수 있습니다. 옮긴 첫 실행에서는 겹치는 기능이 멈추므로 서버를 한 번 다시 켜야 합니다. 새 cfg가 없을 때 구형 RAM cfg의 같은 절·키를 한 번 이전합니다.
- **Smoothie 모드와 함께 쓰지 마십시오.** 같은 게임 기능을 건드려 효과가 겹치거나 오류가 날 수 있습니다. 함께 설치되어 있으면 서버 콘솔과 메뉴 화면에 경고를 표시하고, 1.3.0의 E1~E7 기능은 하나도 켜지 않습니다. Smoothie 파일은 건드리지 않습니다.
- 그래픽 기능은 게임 진행과 무관한 작은 장식을 가리고 그래픽 값을 조정합니다. 기본값은 꺼짐이고 권장 단계는 없습니다. 프레임을 크게 올리는 단계는 많이 가림입니다. 다른 모드의 코드 없이 새로 작성했으며 근거 자료는 `tests/SceneCleanup/`에 있습니다.

- **darkarchon(rootdarkarchon)님의 FuckThis 시리즈를 허락받아 넣었습니다(1.2.0).** 진짜 정말 최고로 감사드립니다. 원작자가 직접 측정해서 만든 코드를 그대로 옮겼습니다.
  - FuckThesePhysics 1.3.0: 착지한 에어드랍·멈춘 BTR·설치된 트립와이어가 맵 전체 물리 계산을 계속 돌리는 문제, 꺼진 머리 충돌체 계산 건너뛰기, 1인칭 총·손 움직임 50Hz 보간(F12 10번 분류, C2).
  - FuckThisLoadingScreen 1.1.1: 레이드 로딩 개선과 텍스처 스트리밍 수정(11·12번 분류).
  - FuckTheseFX 1.11.0의 성능 부분만: 스트리트 유리 가림 수정, 자동 노출·먼 그림자·블룸 입력 해상도, 아무 변화 없는 화면 효과 건너뛰기(13번 분류). 먼 그림자 수정은 화질 수정이라(켜면 맵에 따라 0~6% 손해, 1.3.0 측정) 기본 끔입니다. 화질을 바꾸는 기능은 넣지 않았습니다. 블룸 입력 축소와 화면 효과 건너뛰기는 할리우드 FX·그래픽이 깔려 있으면 꺼집니다. 먼 그림자 수정은 TraceSix가 깔려 있으면 꺼집니다(TraceSix가 원래 크기의 먼 그림자 마스크를 씁니다). 이렇게 꺼진 기능은 F12·웹 스위치가 잠기고 이유가 표시됩니다.
  - FuckTheseOptics 0.4.3의 남은 조준경 카메라 끄기 하나(13번 분류). 1.2.1부터 PiP-Disabler가 켜져 있는 동안에는 쉽니다(그 모드가 조준경 카메라를 직접 관리하며, 같이 돌면 조준 화면이 돌리는 방향을 따라오지 못했습니다).
  - **원작 모드를 같이 깔아도 됩니다.** 원작이 깔려 있으면 겹치는 기능은 원작이 맡고, 투숀카 쪽은 그 기능을 아예 설치하지 않으며 F12·웹 스위치를 잠급니다. FuckThisCulling·FuckThisJIT도 같이 써도 됩니다. FuckThisCulling의 네이티브 CullingManager 상태 거울이나 그 측정·로그 옵션을 켜면, 투숀카의 "보이는지·조명 거리 판정 빠르게"가 그동안 알아서 비켜 줍니다.
  - **다른 그래픽 모드와도 함께 쓸 수 있습니다.** Amands's Graphics, CloudSix, FogSix, POMSix, AOSix, ReflectSix, TraceSix, Project Refresh의 코드를 확인했습니다. 겹치는 곳은 TraceSix와 먼 그림자 수정 하나라 그 기능만 꺼집니다. 스트리트 유리 가림은 Project Refresh가 바꾼 창문 셰이더도 유리로 알아봅니다. 웹 설정의 **'감지한 다른 모드'** 칸(빠른 설정·서버·그래픽 탭)에 깔려 있는 원작·그래픽 모드와, 그 때문에 꺼지거나 넘어간 기능이 표시됩니다.
- **ODT(odt1)님의 SPT-EngineFixes를 넣었습니다(1.3.0부터, 1.3.1에서 0.26.0으로 갱신, MIT).** 원작 코드를 이름공간만 바꿔 그대로 옮겼고, 네이티브 DLL은 원작 C 코드를 그대로 다시 빌드했습니다. F12·웹의 E1~E7 분류(20~26번)에 있습니다.
  - E1 엔진 핵심(네이티브), E2 가시성·조명·그림자, E3 그래픽·레이드 버그 수정, E4 물리·이동, E5 메모리·끊김, E6 메뉴·창고·상인, E7 문제 해결.
  - 게임 엔진·맵 전체에 손대는 8개는 기능마다 따로 재서 정했습니다. 6개는 어느 맵도 1%보다 느려지지 않고 봇 자동 레이드 42분에서 오류·멈춤이 없어 기본 켬입니다. **레이드 물리 60Hz 제한**은 시험은 통과했지만 이득이 측정 오차 안이라 원작처럼 기본 끔입니다(90fps 넘게 쓰면 켜 볼 수 있습니다). **레이드 중 GC 멈춤**만 RAM 크기에 따라 결과가 달라 **(실험)** 표시와 함께 기본 꺼짐입니다. 나머지는 원작 기본값을 따릅니다.
  - **원작 EngineFixes를 같이 깔아도 됩니다.** 원작이 깔려 있으면 E 기능은 하나도 설치하지 않고 원작에 맡기며, F12·웹 스위치를 잠급니다. 원작에서 켜 둔 같은 일(에어드랍 물리·꺼진 충돌체·텍스처 스트리밍·먼 그림자 멈춤·화면 효과 건너뛰기)은 투숀카 기존 기능도 원작에 넘겨 두 번 고치지 않습니다.
  - 투숀카에 이미 있는 같은 기능(메뉴 영상 일시정지, 에어드랍 물리, 꺼진 충돌체, 먼 그림자 멈춤, 화면 효과 건너뛰기, GC 관리 등)은 기존 투숀카 쪽이 맡고 E 쪽 스위치는 잠깁니다.
  - **텍스처 스트리밍은 1.3.1부터 E3(원작 EngineFixes 코드)이 맡고, 투숀카의 L2 텍스처 스트리밍은 쉽니다.** E3의 '텍스처 스트리밍을 EngineFixes 방식으로'를 끄면 1.3.0처럼 L2가 맡습니다(게임 재시작). 둘 다 게임 그래픽 설정의 MIP Streaming이 켜져 있어야 효과가 있습니다.
  - 같은 게임 코드를 고치는 다른 모드가 깔려 있으면 그 부분만 꺼집니다: tarkin 사다리 → 뛰어넘기 검사 수정, Bright Lasers → 레이저 부분. Manimal Icebreaker를 깔아도 더 촘촘한 충돌 격자는 쇄빙선 맵에서만 쉬고(그 맵은 모드가 격자를 직접 깝니다) 다른 맵에서는 그대로 씁니다. 꺼진 이유는 F12·웹 스위치 옆과 '감지한 다른 모드' 칸에 표시됩니다.
- 1.3.0부터 먼 물체 거리는 모든 단계에서 원래 거리(100%)입니다. 1.2.x의 85%·67%는 맨눈으로 볼 때 드럼통 같은 물체가 사라지거나 각지게 보여 되돌렸습니다. 직접 줄이려면 웹 고급 설정에서 50~100%로 정할 수 있고, **85%를 권합니다** — 세관·스트리트·숲 측정에서 80%까지는 100%와 화면 차이가 보이지 않았고, 67%에서는 약 15m 앞 드럼통이 각진 모양으로 바뀌었습니다. 프레임 이득은 맵에 따라 0~4% 정도입니다.
- 1.2.0부터 많이 가림이 그림자 분할 수를 바꾸지 않습니다. 플레이어 주변에 그림자 경계 원이 보인다는 제보에 따른 수정입니다.

게임이 꺼져 있어도 웹 설정 페이지는 켜져 있을 때와 같은 화면이며, 그 자리에서 설정을 바꿀 수 있습니다.

통합 전의 상세 기능 설명은 [메모리 기능](docs/ram-cleaner.md)과 [서버 기능](docs/server-optimizations.md)에 보존했습니다. 그 문서의 구형 설치·빌드 경로는 현재 배포 경로로 사용하지 않습니다.

## 측정 결과

맵별 FPS 표, GIF, 비교 사진, 기능별 검증 표는 [소개 사이트](https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/)에 있습니다. 그래픽은 취향을 많이 타서 권장 단계가 없습니다. 사이트의 비교를 보고 고르십시오.

## 빌드와 테스트

게임 참조 DLL이 있는 SPT 경로와 .NET 10 SDK가 필요합니다. 빌드는 게임 폴더로 복사하지 않습니다.

```powershell
dotnet build Tushonka.Cleaner.sln -c Release -p:DeployPlugin=false -p:SkipDeploy=true
dotnet test tests/Tushonka.Cleaner.Tests/Tushonka.Cleaner.Tests.csproj -c Release -p:SkipPackage=true -p:DeployPlugin=false -p:SkipDeploy=true
```

다른 게임 경로는 `-p:SptRoot="경로"`로 지정합니다. Release 빌드는 `release/Tushonka-Cleaner-1.3.0.zip`을 생성하도록 구성되어 있습니다. 네이티브 DLL을 다시 빌드하려면 `native/EngineFixes/build.ps1`(zig 필요)을 씁니다.

```text
BepInEx/plugins/Tushonka-Cleaner/Tushonka.Cleaner.dll
BepInEx/plugins/Tushonka-Cleaner/EngineFixesNative.dll
BepInEx/plugins/Tushonka-Cleaner/AssetsTools.NET.dll
BepInEx/plugins/Tushonka-Cleaner/AssetsTools.NET-LICENSE.txt
BepInEx/plugins/Tushonka-Cleaner/Assets/distantshadows
BepInEx/plugins/Tushonka-Cleaner/scene-rules.json
BepInEx/plugins/Tushonka-Cleaner/tushonka-exclude.example.txt
SPT_Runtime/user/mods/Tushonka-Cleaner/Tushonka.Cleaner.Server.dll
SPT_Runtime/user/mods/Tushonka-Cleaner/config.default.json
LICENSE
NOTICE.md
```

설정 파일은 `BepInEx/config/com.zzap.tushonka.cleaner.cfg`입니다. 웹 페이지는 게임 실행 중 `http://127.0.0.1:6977/`에서 열립니다. 게임이 꺼져 있으면 SPT 서버의 `/tushonka-cleaner/`에서 같은 화면이 열립니다, 서버 최적화 전용 화면은 `/tushonka-cleaner/performance`입니다.

