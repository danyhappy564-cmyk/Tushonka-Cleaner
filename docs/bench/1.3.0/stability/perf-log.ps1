# 긴 레이드 동안 5분마다 게임 메모리·프레임(브릿지 performance)을 CSV로 남긴다. 레이드가 끝나 메뉴로 오면 멈춘다.
param([string]$Out = "$PSScriptRoot\streets-42min-perf.csv", [int]$Every = 300)
. 'F:\코딩\레포\Cluade_For_spt\tools\spt-ingame-sim\bridge.ps1'
'time,scene,ws_mb,private_mb,perf_json' | Set-Content -LiteralPath $Out
while ($true) {
    $g = Get-Process EscapeFromTarkov -ErrorAction SilentlyContinue
    if (-not $g) { 'GAME_EXITED'; break }
    $st = (Get-BridgeStatus).client
    $perf = try { (Invoke-Bridge client performance @{} 30) | ConvertTo-Json -Depth 6 -Compress } catch { 'ERR ' + $_.Exception.Message }
    "$(Get-Date -Format HH:mm:ss),$($st.scene),$([int]($g.WorkingSet64/1MB)),$([int]($g.PrivateMemorySize64/1MB)),`"$($perf -replace '"','''')`"" | Add-Content -LiteralPath $Out
    if ($st.mainMenuReady) { 'MENU'; break }
    Start-Sleep $Every
}
