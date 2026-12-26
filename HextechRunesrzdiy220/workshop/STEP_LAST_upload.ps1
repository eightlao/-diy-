# 最后一步：官方 ModUploader 上传（需要你的 Steam 登录）
param([switch]$Status)
$ErrorActionPreference = "Stop"
$ws = $PSScriptRoot
$candidates = @(

    (Join-Path $env:USERPROFILE "Desktop\要求文档\ModUploader_官方上传器_v0.4.0_win-x64\ModUploader.exe"),
    (Join-Path $PSScriptRoot "ModUploader.exe"),
    (Join-Path (Split-Path $PSScriptRoot -Parent) "ModUploader.exe"),
    (Join-Path $env:USERPROFILE "Downloads\ModUploader.exe"),
    (Join-Path $env:USERPROFILE "Desktop\ModUploader.exe")
)
$exe = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $exe) {
    Write-Host "未找到 ModUploader.exe。请在 要求文档\ModUploader_官方上传器_v0.4.0_win-x64\ 里确认存在；更推荐直接双击 要求文档\上传创意工坊_一键助手\上传助手.bat。" -ForegroundColor Yellow
    exit 1
}
if ($Status) { & $exe status -w $ws } else { & $exe upload -w $ws }
Write-Host "exit=$LASTEXITCODE"
if (Test-Path (Join-Path $ws "mod_id.txt")) { Get-Content (Join-Path $ws "mod_id.txt") }
