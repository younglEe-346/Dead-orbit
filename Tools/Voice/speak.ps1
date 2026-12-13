# Generates one WAV per line of lines.txt with the Windows Zira voice (offline, free).
param([string]$out = "$PSScriptRoot\raw")
Add-Type -AssemblyName System.Speech
New-Item -ItemType Directory -Force $out | Out-Null
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$s.SelectVoice("Microsoft Zira Desktop")
$s.Rate = -1
foreach ($l in Get-Content "$PSScriptRoot\lines.txt") {
  $k, $t = $l -split '\|', 2
  $fmt = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
  $s.SetOutputToWaveFile("$out\$k.wav", $fmt)
  $s.Speak($t)
}
$s.SetOutputToNull()
"done"
