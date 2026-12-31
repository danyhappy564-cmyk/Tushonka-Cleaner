<p align="center">
  <a href="README.md"><img alt="한국어 (현재 문서)" src="https://img.shields.io/badge/%ED%95%9C%EA%B5%AD%EC%96%B4-%ED%98%84%EC%9E%AC%20%EB%AC%B8%EC%84%9C-1f6feb?style=for-the-badge"></a>
  <a href="README.en.md"><img alt="English" src="https://img.shields.io/badge/English-Read%20in%20English-6e7681?style=for-the-badge"></a>
</p>

<p align="center">
  <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/"><img src="site/img/og-ko.jpg" alt="Tushonka Cleaner 소개 사이트" width="820"></a>
</p>

<h2 align="center">📖 <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/">설명은 전부 소개 사이트에 있습니다 →</a></h2>
<p align="center">현황 화면 · 원인 찾기 · 왼쪽 위 창 읽는 법 · 설치와 주의할 점을 화면 사진과 함께 한 페이지에 정리했습니다.</p>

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
- **License of This Build:** GPL-3.0. See [NOTICE.md](NOTICE.md) and [LICENSE](LICENSE).
- **This Port By:** R_F (danyhappy564-cmyk) — unofficial, AI-assisted port. Not affiliated with or endorsed by the original authors.

1. **Reflection & Take-Downs:** I deeply reflect on the ECOT incident. As an AI-assisted "vibe coder," I will immediately delete files if the original authors ask.
2. **No Re-Distribution:** These ported builds are unverified, temporary fixes. Please do NOT re-upload or share them anywhere else.
3. **Do Not Pester Original Authors:** Never report bugs or pester original modders regarding issues from my unofficial ports.
4. **Full Credit & Respect:** I will always credit original creators on GitHub and prioritize their decisions above all else.
5. **Support Original Creators:** Instead of using my ports, please visit the original authors' Forge pages to leave kind words or tips.

---

## 변경 이력

전체 변경 이력 29개는 [`changelog/`](changelog/) 폴더에 10개씩 나눠 있습니다 (번호가 클수록 최신, 최신 파일: [`CHANGELOG-003.md`](changelog/CHANGELOG-003.md)). 릴리즈별 요약은 [Releases](../../releases).

## 포함 기능

SPT 5.0(5.0.0) 전용입니다. 게임이 느려지거나 끊기거나 튕길 때 **무엇 때문인지 보여 주는** 모드입니다.

- **현황**: FPS와 끊김, 게임·모드·그래픽카드 메모리, SPT 서버 상태, 튕김 한도까지 남은 여유를 한 화면에서 봅니다. 게임 메모리와 모드 메모리는 따로 잽니다.
- **원인 찾기**: 끊긴 순간의 원인(메모리 청소, 봇 스폰, 서버 대기, 모드), 모드별 부하(프레임당 ms)와 메모리 생성량, 판마다 쌓이는 메모리의 의심 모드를 순위로 보여 줍니다.
- **기록**: 레이드가 끝나면 보고서를 남깁니다. 설정을 바꾼 시점이 그래프에 세로줄로 표시됩니다.
- **정리**: 메뉴로 돌아올 때 쓰지 않는 그림·모델과 메모리를 정리하고, 메모리가 부족해지면 알립니다. 게임이 레이드마다 새로 만들고 놓지 않는 지난 레이드 자료도 메뉴에서 놓아주어, 여러 판을 이어서 해도 메모리가 덜 쌓입니다. 레이드 중에는 게임이 스스로 청소하므로 자동 정리는 기본으로 꺼져 있습니다.
- **서버 응답 압축**: 서버가 큰 응답을 압축하는 시간을 줄입니다. 아이템 목록 기준 262ms에서 176ms로 줄고, 크기는 16% 커집니다(같은 PC에서 측정).
- **풀 끄기**: 레이드에서 풀을 그리지 않습니다. 기본은 꺼짐이고 레이드 중에 바꿔도 바로 적용됩니다.
- **가볍게 그리기**: 화면은 그대로 두고 그리는 일만 줄입니다. 기본으로 켜져 있고 하나씩 끌 수 있습니다.
  - 빛 번짐 가볍게 그리기: 빛 번짐을 만드는 흐린 그림을 더 작게 그립니다.
  - 같은 재질끼리 모아 그리기: 물체를 거리 순서로 줄 세우지 않고 재질별로 모아 그립니다.
  - 밝기가 0인 조명 끄기: 멀어서 아무것도 비추지 않는 조명을 끄고, 가까이 가면 바로 다시 켭니다.

  프레임 제한을 풀고 한 PC(RTX 4080, 2560×1440)에서 재니 화면 한 장을 그리는 시간이 스트리트에서 약 13%, 인터체인지에서 약 5% 줄었습니다. 자리와 PC에 따라 다르고, 프레임 제한에 이미 닿아 있으면 숫자는 그대로입니다.

메모리 모드는 평소·간단 확인·집중 분석·누수 추적·꺼짐 다섯 가지입니다. 게임 안에서 Ctrl+F9로 바꿉니다.

### 다른 최적화 모드의 설정

ODT님의 SPT EngineFixes, darkarchon님의 FuckTheseFX·FuckTheseOptics를 **설치하면** 관리 페이지의 탭에 그 모드의 설정이 뜨고, 거기서 바꿀 수 있습니다. 설치하지 않은 모드는 "설치 안 됨"과 제작자 페이지 주소만 보입니다. 이 모드들의 코드나 파일은 들어 있지 않습니다. 각 제작자 페이지에서 받으십시오. 5.0용이 아직 나오지 않은 모드는 나온 뒤에 쓸 수 있습니다.

'가볍게 그리기'와 같은 일을 하는 모드가 켜져 있으면 겹치는 기능만 스스로 끄고 그 모드에 맡깁니다. EngineFixes에는 세 기능 모두, FuckTheseFX에는 빛 번짐, FuckThisCulling에는 조명을 맡깁니다.

### 1.x에서 바뀐 점

- 1.x에 들어 있던 EngineFixes와 FuckThis 시리즈 코드를 모두 뺐습니다. 그 기능이 필요하면 원작을 설치합니다.
- 작은 장식 가리기, 물체 거리 조절처럼 화면이 달라지는 그래픽 기능을 뺐습니다. 풀 끄기만 남겼습니다. 2.1.0의 '가볍게 그리기'는 새로 만든 기능입니다.
- 메모리 모드 '자동 정리'의 이름이 '평소'로 바뀌었습니다.

게임이 꺼져 있어도 같은 관리 페이지가 열리며, 그 자리에서 설정을 바꿀 수 있습니다.

[메모리 기능](docs/ram-cleaner.md)과 [서버 기능](docs/server-optimizations.md) 문서는 1.x 때의 기록입니다.

## 빌드와 테스트

게임 참조 DLL이 있는 SPT 경로와 .NET 10 SDK가 필요합니다. 빌드는 게임 폴더로 복사하지 않습니다.

```powershell
dotnet build Tushonka.Cleaner.sln -c Release -p:DeployPlugin=false -p:SkipDeploy=true
dotnet test tests/Tushonka.Cleaner.Tests/Tushonka.Cleaner.Tests.csproj -c Release -p:SkipPackage=true -p:DeployPlugin=false -p:SkipDeploy=true
```

다른 게임 경로는 `-p:SptRoot="경로"`로 지정합니다. Release 빌드는 `release/Tushonka-Cleaner-2.1.0.zip`을 생성하도록 구성되어 있습니다.

```text
BepInEx/plugins/Tushonka-Cleaner/Tushonka.Cleaner.dll
SPT_Runtime/user/mods/Tushonka-Cleaner/Tushonka.Cleaner.Server.dll
SPT_Runtime/user/mods/Tushonka-Cleaner/config.default.json
LICENSE
NOTICE.md
```

설정 파일은 `BepInEx/config/com.zzap.tushonka.cleaner.cfg`입니다. 웹 페이지는 게임 실행 중 `http://127.0.0.1:6977/`에서 열립니다. 게임이 꺼져 있으면 SPT 서버의 `/tushonka-cleaner/`에서 같은 화면이 열립니다.

