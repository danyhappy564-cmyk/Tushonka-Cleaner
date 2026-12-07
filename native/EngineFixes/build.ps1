# EngineFixesNative.dll 빌드 — 원작 Native/build.sh(gcc/mingw)와 같은 플래그를 zig cc로(-Wl,--kill-at은 x64에 이름 장식이 없어 뺌 — lld가 거부).
# 사용: pwsh -File native/EngineFixes/build.ps1  (zig 경로는 -Zig 로 바꿀 수 있음)
param([string]$Zig = 'F:\코딩\Index\tools\zig\zig.exe')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& $Zig cc -target x86_64-windows-gnu -std=c11 -O2 -Wall -Wextra -Werror -ffp-contract=off `
    -shared -s -o EngineFixesNative.dll patchmem.c lodcull.c dxgi_vram.c mipcombine.c -lkernel32
if ($LASTEXITCODE -ne 0) { throw "zig cc 실패 ($LASTEXITCODE)" }
Remove-Item -ErrorAction SilentlyContinue EngineFixesNative.lib, EngineFixesNative.pdb
Get-Item EngineFixesNative.dll | Select-Object Name, Length
