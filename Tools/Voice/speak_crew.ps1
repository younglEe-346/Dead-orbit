# Crew voice logs (male voice, a bit slower) -> raw_crew\*.wav; then run radio.py with SRC=raw_crew
param([string]$out = "$PSScriptRoot\raw_crew")
Add-Type -AssemblyName System.Speech
New-Item -ItemType Directory -Force $out | Out-Null
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$s.SelectVoice("Microsoft David Desktop")
$s.Rate = -2
foreach ($l in Get-Content "$PSScriptRoot\crew_logs.txt") {
  $k, $t = $l -split '\|', 2
  $fmt = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
  $s.SetOutputToWaveFile("$out\$k.wav", $fmt)
  $s.Speak($t)
}
$s.SetOutputToNull()
"done"
