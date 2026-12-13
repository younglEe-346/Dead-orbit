# Adds animations, embeds fonts, sets the video to start by itself, then exports PNG previews and a PDF backup.
# Every effect runs "with previous" at an absolute delay, so looping motion (spins, flows) can start
# as soon as its group appears without blocking what comes after.
# Shape name rules: aN_ = entrance group N (fade). _wipe = grows from the left. _tlNN = timeline pop at step NN.
# _spin_cw|ccw_SECONDS = endless rotation. _flow_dx_dy_delay = endless motion by (dx, dy) in slide fractions.
param([string]$Raw = 'DeadOrbit_raw.pptx', [string]$Name = 'DeadOrbit_Defense_final', [string]$Shots = 'shots')
$ErrorActionPreference = 'Stop'
$dir = 'C:\Users\soula\VR_01\Presentation'
$raw = "$dir\build\final\$Raw"
$out = "$dir\$Name.pptx"

$wasRunning = [bool](Get-Process POWERPNT -ErrorAction SilentlyContinue)
$app = New-Object -ComObject PowerPoint.Application
$pres = $app.Presentations.Open($raw, 0, 0, 0)
try {
  foreach ($slide in $pres.Slides) {
    $seq = $slide.TimeLine.MainSequence
    $groups = @{}
    foreach ($sh in $slide.Shapes) {
      if ($sh.Name -match '^a(\d+)_') {
        $g = [int]$Matches[1]
        if (-not $groups.ContainsKey($g)) { $groups[$g] = New-Object System.Collections.ArrayList }
        [void]$groups[$g].Add($sh)
      }
    }
    $t = 0.3
    foreach ($g in ($groups.Keys | Sort-Object)) {
      $start = $t; $end = $t
      foreach ($sh in $groups[$g]) {
        $dur = 0.6; $delay = $start
        if ($sh.Name -match '_wipe') {
          $e = $seq.AddEffect($sh, 22, 0, 2)
          $e.EffectParameters.Direction = 4
          $dur = 3.6
          $e.Timing.SmoothStart = 0; $e.Timing.SmoothEnd = 0
        } else {
          $e = $seq.AddEffect($sh, 10, 0, 2)
        }
        if ($sh.Name -match '_tl(\d+)') { $dur = 0.3; $delay = $start + 0.05 + [int]$Matches[1] * 0.225 }
        $e.Timing.Duration = $dur
        $e.Timing.TriggerDelayTime = $delay
        if ($delay + $dur -gt $end) { $end = $delay + $dur }

        if ($sh.Name -match '_spin_(c?cw)_(\d+)') {
          $e = $seq.AddEffect($sh, 61, 0, 2)          # msoAnimEffectSpin (emphasis, rotation only)
          $e.Timing.Duration = [double]$Matches[2]
          $e.Timing.TriggerDelayTime = $start
          $e.Timing.SmoothStart = 0; $e.Timing.SmoothEnd = 0
          $e.Timing.RepeatCount = 999
          if ($Matches[1] -eq 'ccw') { $e.Behaviors.Item(1).RotationEffect.By = -360 }
        }
        elseif ($sh.Name -match '_flow_(-?[\d.]+)_(-?[\d.]+)_([\d.]+)') {
          $e = $seq.AddEffect($sh, 127, 0, 2)
          $e.Behaviors.Item(1).MotionEffect.Path = "M 0 0 L $($Matches[1]) $($Matches[2]) E"
          $e.Timing.Duration = 1.4
          $e.Timing.TriggerDelayTime = $start + 0.3 + [double]$Matches[3]
          $e.Timing.SmoothStart = 0; $e.Timing.SmoothEnd = 0
          $e.Timing.RepeatCount = 999
        }
      }
      $t = $end + 0.15
    }
    foreach ($sh in $slide.Shapes) {
      if ($sh.Name -eq 'video') {
        $sh.AnimationSettings.PlaySettings.PlayOnEntry = -1
        foreach ($e in $seq) { if ($e.Shape.Name -eq 'video') { $e.Timing.TriggerType = 2; $e.Timing.TriggerDelayTime = $t } }
      }
    }
    "slide $($slide.SlideIndex): transition=$($slide.SlideShowTransition.EntryEffect) anims=$($seq.Count) hidden=$($slide.SlideShowTransition.Hidden)"
  }
  $pres.SaveAs($out, 24, -1)     # pptx, embed TrueType fonts
  $png = "$dir\build\final\$Shots"
  New-Item -ItemType Directory -Force $png | Out-Null
  Get-ChildItem $png -Filter *.PNG | Remove-Item
  $pres.Export($png, 'PNG', 1600, 900)
  $pres.SaveCopyAs("$dir\$Name.pdf", 32)
}
finally {
  $pres.Close()
  if (-not $wasRunning) { $app.Quit() }
}
