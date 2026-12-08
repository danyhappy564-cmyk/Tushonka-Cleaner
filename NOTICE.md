# 저작권과 출처

Tushonka Cleaner는 아래 원작자들의 모드를 바탕으로 R_F가 고쳐 합친 비공식 통합본입니다.
통합 배포물에는 GPL-3.0이 적용되며 전문은 `LICENSE`에 있습니다.
기존 저작자의 저작권과 각 원본에 적용되는 라이선스는 유지합니다.
아래 링크는 통합 입력 자료의 README 머리말에서 옮겼습니다.

1. **CactusPie — SPT-RamCleanerInterval**
   - 원본: https://github.com/CactusPie/SPT-RamCleanerInterval
   - 라이선스: GPL-3.0 (`LICENSE`). 메모리 정리·보고·진단 기능의 기반입니다.
2. **matsix — SPTVRAMCleaner**
   - 원본: https://github.com/matsixx/SPTVRAMCleaner
   - 라이선스: GPL-3.0 (`LICENSE`). 레이드 시작 시 에셋 정리 기능의 기반입니다.
3. **EchoStarz — CompoundingPerf**
   - 원본: https://forge.sp-tarkov.com/mod/2415/compoundingperf
   - 라이선스: MIT. 서버 최적화·설정·진단과 클라이언트 C1·C2 기능의 기반입니다.

4. **darkarchon (rootdarkarchon) — FuckThis 시리즈** (1.2.0, 원작자 허락을 받아 넣음. 진짜 정말 최고로 감사드립니다.)
   - FuckThesePhysics 1.3.0: https://github.com/rootdarkarchon/SPT-FuckThesePhysics — `Darkarchon/Physics/`
   - FuckThisLoadingScreen 1.1.1: https://github.com/rootdarkarchon/SPT-FuckThisLoadingScreen — `Darkarchon/Loading/`
   - FuckTheseFX 1.11.0 (성능 부분만): https://github.com/rootdarkarchon/SPT-FuckTheseFX — `Darkarchon/Fx/`, 셰이더 번들 `Assets/distantshadows`
   - FuckTheseOptics 0.4.3 (조준경 카메라 정리만, 배포 DLL에서 옮김): `Darkarchon/Optics/OpticCameraGuard.cs`
   - 라이선스: 넷 다 MIT, `Copyright (c) 2026 rootdarkarchon`. 전문은 아래에 있습니다. 옮긴 파일 머리에 출처와 MIT 표기를 남겼습니다.
   - 원작이 같이 설치되어 있으면 겹치는 기능은 원작이 맡습니다(원작자가 허락하며 붙인 조건).
5. **nesrak1 — AssetsTools.NET 3.0.0** (FuckThisLoadingScreen이 쓰는 라이브러리)
   - 원본: https://github.com/nesrak1/AssetsTools.NET
   - 라이선스: MIT. 전문은 아래와 zip의 `AssetsTools.NET-LICENSE.txt`에 있습니다.
6. **ODT (odt1) — SPT-EngineFixes 0.26.1** (1.3.0에서 처음 넣음 0.21.1 `4da876a` → 1.3.0 판 0.21.4 `1a728fe` → 1.3.1 판 0.26.0 `4595b74` → 1.3.2 판 0.26.1 원본 커밋 `ab82af7`)
   - 원본: https://github.com/odt1/SPT-EngineFixes
   - 라이선스: MIT, `Copyright (c) 2026 ODT`. 전문은 아래에 있습니다.
   - C# 코드는 `src/Tushonka.Cleaner.Client/EngineFixes/`로 옮겼습니다. 이름공간만 바꾸고 동작은 그대로이며, 옮긴 파일 머리에 출처와 MIT 표기를 남겼습니다. 설정은 F12·웹에서 E1~E7 분류로 보입니다.
   - 네이티브 DLL `EngineFixesNative.dll`은 원본 C 코드(`native/EngineFixes/`)를 고치지 않고 zig로 다시 빌드했습니다.
   - 원작이나 Smoothie가 같이 설치되어 있으면 E 기능은 하나도 켜지 않고 원작에 맡깁니다.
   - 원작 README가 밝힌 대로, 여러 착상은 morphox의 **Smoothie**에서 시작되었습니다: https://sp-mod.com/mod/3132/smoothie

## 그래픽 기능

그래픽 기능은 Tushonka Cleaner용으로 새로 작성했습니다. 다른 모드의 코드와 이름 목록을 사용하지 않았습니다.
작성자는 동작 명세, 게임 어셈블리, 게임에서 추출한 물체 이름만 근거로 삼았습니다(`tests/SceneCleanup/SPEC.md`, `RESULT.md`).
첫 구현은 Codex가, 후속 수정은 원본을 본 적 없는 별도 Claude 에이전트가 같은 조건으로 맡았습니다(`RESULT-FIX1.md`).
작은 장식을 가린다는 착상은 Tyrian(Xenoxia8953)의 Tyrian-DeClutterer에서 얻었습니다.
- 원본: https://github.com/Xenoxia8953/Tyrian-DeClutterer

## CompoundingPerf MIT 라이선스 전문

```text
MIT License

Copyright (c) 2026 EchoStarz

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## darkarchon FuckThis 시리즈 MIT 라이선스 전문

FuckThesePhysics, FuckThisLoadingScreen, FuckTheseFX, FuckTheseOptics에 똑같이 적용됩니다.

```text
MIT License

Copyright (c) 2026 rootdarkarchon

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## EngineFixes MIT 라이선스 전문

SPT-EngineFixes(C# 코드와 네이티브 C 코드)에 적용됩니다.

```text
MIT License

Copyright (c) 2026 ODT

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## AssetsTools.NET MIT 라이선스 전문

```text
MIT License

Copyright (c) 2020 nesrak1

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:
The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
