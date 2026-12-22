param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe',
    [string]$Ffmpeg = 'D:\JianyingPro\11.8.0.14778\ffmpeg.exe',
    [switch]$SkipBuild,
    [switch]$ShowUI
)
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$output = Join-Path $project 'output\promo-test'
$player = Join-Path $output 'player\NinelifeCatPromo.exe'
New-Item -ItemType Directory -Path $output -Force | Out-Null
if (!(Test-Path -LiteralPath $Ffmpeg)) { throw 'Set -Ffmpeg to an installed FFmpeg executable.' }
if (!$SkipBuild) {
    $buildLog = Join-Path $output 'build.log'
    $editorOpen = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Where-Object { $_.CommandLine -match [regex]::Escape($project) -and $_.CommandLine -notmatch '-batchmode|-batchMode|-adb2' }
    if ($editorOpen) {
        $buildResult = Join-Path $output 'build.result'
        if (Test-Path -LiteralPath $buildResult) { Remove-Item -LiteralPath $buildResult }
        Set-Content -LiteralPath (Join-Path $output 'build.request') -Value 'build'
        $deadline = (Get-Date).AddMinutes(5)
        while (!(Test-Path -LiteralPath $buildResult)) {
            if ((Get-Date) -gt $deadline) { throw 'Timed out waiting for the open Unity editor to build the capture player.' }
            Start-Sleep -Seconds 1
        }
        if ((Get-Content -LiteralPath $buildResult -Raw).Trim() -ne 'success') { throw (Get-Content -LiteralPath $buildResult -Raw) }
    } else {
    $build = Start-Process -FilePath $Unity -ArgumentList @('-batchmode', '-projectPath', ('"' + $project + '"'), '-executeMethod', 'CasinoPromoBuild.Build', '-quit', '-logFile', ('"' + $buildLog + '"')) -WindowStyle Hidden -Wait -PassThru
    if ($build.ExitCode -ne 0) { throw "Unity build failed. See $buildLog" }
    }
}
if (!(Test-Path -LiteralPath $player)) { throw "Player missing: $player" }
$take = Join-Path $output ('take-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $take | Out-Null
$captureLog = Join-Path $take 'player.log'
# Clean gameplay is the default. Pass -ShowUI for a take that needs the interface.
$captureArguments = @('-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0', '-force-d3d11', '-logFile', ('"' + $captureLog + '"'), '--promo-capture', ('"' + $take + '"'))
if ($ShowUI) { $captureArguments += '--promo-show-ui' }
$capture = Start-Process -FilePath $player -ArgumentList $captureArguments -PassThru
if (!$capture.WaitForExit(180000)) {
    Stop-Process -Id $capture.Id
    throw "Capture timed out. See $captureLog"
}
if (!(Test-Path -LiteralPath (Join-Path $take 'capture.json'))) { throw "Capture did not finish. See $captureLog" }
$info = Get-Content -LiteralPath (Join-Path $take 'capture.json') -Raw | ConvertFrom-Json
$frames = @(Get-ChildItem -LiteralPath $take -Filter 'frame_*.png')
if ($info.frames -ne 250 -or $frames.Count -ne 250) { throw 'Expected exactly 250 frames at 25 fps.' }
$gif = Join-Path $output 'weapon-switch-combat-10s.gif'
$video = Join-Path $output 'weapon-switch-combat-10s.mp4'
$inputFrames = Join-Path $take 'frame_%04d.png'
& $Ffmpeg -hide_banner -loglevel error -y -framerate 25 -i $inputFrames -filter_complex '[0:v]scale=960:540:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=3' -loop 0 $gif
if ($LASTEXITCODE -ne 0) { throw 'GIF encoding failed.' }
& $Ffmpeg -hide_banner -loglevel error -y -framerate 25 -i $inputFrames -c:v h264_nvenc -b:v 6000k -pix_fmt yuv420p -movflags +faststart $video
if ($LASTEXITCODE -ne 0) { Write-Warning 'MP4 encoding failed; the GIF is available.' }
Write-Output $gif
Write-Output $take
