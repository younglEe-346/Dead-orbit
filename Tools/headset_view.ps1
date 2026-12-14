# Shows the Quest view on this PC and records it at the same time.
#   powershell -File Tools\headset_view.ps1              (live view + record)
#   -Seconds 20   short test clip      -Eye right   other eye
#   -NoAudio      if sound fails       -Zoom 0.9    crop tighter (1 = widest 16:9 of one eye)
# Close the window to stop; the file is saved in Recordings\.
param([ValidateSet('left','right')]$Eye = 'left', [double]$Zoom = 1.0, [int]$Seconds = 0, [switch]$NoAudio)

$root = Split-Path $PSScriptRoot -Parent
$dir  = Join-Path $PSScriptRoot 'scrcpy\scrcpy-win64-v5.1'
$adb  = Join-Path $dir 'adb.exe'
$env:ADB = $adb

$size = (& $adb shell wm size) -join ' '
if ($size -notmatch '(\d+)x(\d+)') { Write-Error 'No headset found. Plug it in and allow USB debugging.'; exit 1 }
$w = [math]::Max([int]$Matches[1], [int]$Matches[2])
$h = [math]::Min([int]$Matches[1], [int]$Matches[2])

# widest 16:9 rectangle inside one eye, centred
$eyeW = [math]::Floor($w / 2)
$cw = [math]::Floor($eyeW * $Zoom / 16) * 16
$ch = [math]::Floor($cw * 9 / 16 / 2) * 2
if ($ch -gt $h) { $ch = $h; $cw = [math]::Floor($ch * 16 / 9 / 16) * 16 }
$x = [math]::Floor(($eyeW - $cw) / 2); if ($Eye -eq 'right') { $x += $eyeW }
$y = [math]::Floor(($h - $ch) / 2)

$out = Join-Path $root ("Recordings\headset_{0:MMdd_HHmmss}.mp4" -f (Get-Date))
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
$opts = @("--crop=${cw}:${ch}:${x}:${y}", '--max-size=1920', '--video-bit-rate=20M', '--max-fps=60',
          "--record=$out", '--window-title=Dead Orbit - headset view')
if ($NoAudio) { $opts += '--no-audio' } else { $opts += '--audio-source=playback', '--audio-dup' }
if ($Seconds -gt 0) { $opts += "--time-limit=$Seconds" }

"Headset ${w}x${h}, crop ${cw}x${ch} at ${x},${y} -> $out"
& (Join-Path $dir 'scrcpy.exe') @opts
