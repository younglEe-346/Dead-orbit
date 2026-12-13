# Adds transitions and entrance animations with PowerPoint itself, then renders PNG + PDF.
$ErrorActionPreference = 'Stop'
$dir = 'C:\Users\soula\VR_01\Presentation'
$deck = "$dir\DeadOrbit_Defense.pptx"
$wasRunning = [bool](Get-Process POWERPNT -ErrorAction SilentlyContinue)
$app = New-Object -ComObject PowerPoint.Application
$pres = $app.Presentations.Open($deck, 0, 0, 0)
try {
  foreach ($slide in $pres.Slides) {
    $t = $slide.SlideShowTransition
    $t.EntryEffect = 3849          # fade smoothly
    $t.Duration = 0.7
    $seq = $slide.TimeLine.MainSequence
    $groups = @{}
    foreach ($sh in $slide.Shapes) {
      if ($sh.Name -match '^a(\d+)_') {
        $g = [int]$Matches[1]
        if (-not $groups.ContainsKey($g)) { $groups[$g] = New-Object System.Collections.ArrayList }
        [void]$groups[$g].Add($sh)
      }
    }
    foreach ($g in ($groups.Keys | Sort-Object)) {
      $first = $true
      foreach ($sh in $groups[$g]) {
        $trigger = 2; if ($first) { $trigger = 3 }     # after previous, then with previous
        $e = $seq.AddEffect($sh, 10, 0, $trigger)      # fade
        $e.Timing.Duration = 0.45
        $first = $false
      }
    }
    foreach ($sh in $slide.Shapes) {
      if ($sh.Name -eq 'video') {
        $sh.AnimationSettings.PlaySettings.PlayOnEntry = -1
        foreach ($e in $seq) { if ($e.Shape.Name -eq 'video') { $e.Timing.TriggerType = 3 } }
        foreach ($e in $seq) { "video effect type=$($e.EffectType) trigger=$($e.Timing.TriggerType) length_ms=$($sh.MediaFormat.Length)" }
      }
    }
    "slide $($slide.SlideIndex): $($seq.Count) animations"
  }
  $pres.Save()
  $png = "$dir\build\render"
  New-Item -ItemType Directory -Force $png | Out-Null
  $pres.Export($png, 'PNG', 1600, 900)
  $pres.SaveCopyAs("$dir\DeadOrbit_Defense.pdf", 32)
}
finally {
  $pres.Close()
  if (-not $wasRunning) { $app.Quit() }
}
