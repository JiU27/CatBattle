function Get-WavPeaks($path) {
  $fs = [System.IO.File]::OpenRead($path)
  try {
    $br = New-Object System.IO.BinaryReader($fs)
    $null = $br.ReadBytes(4)
    $null = $br.ReadUInt32()
    $null = $br.ReadBytes(4)
    $channels = 1; $sampleRate = 44100; $bits = 16; $dataSize = 0
    while ($fs.Position -lt $fs.Length) {
      $id = [System.Text.Encoding]::ASCII.GetString($br.ReadBytes(4))
      $size = $br.ReadUInt32()
      $start = $fs.Position
      if ($id -eq 'fmt ') {
        $null = $br.ReadUInt16()
        $channels = $br.ReadUInt16()
        $sampleRate = $br.ReadUInt32()
        $null = $br.ReadUInt32()
        $null = $br.ReadUInt16()
        $bits = $br.ReadUInt16()
      } elseif ($id -eq 'data') {
        $dataSize = $size
        break
      }
      $fs.Position = $start + $size + ($size % 2)
    }
    $bytesPerSample = [Math]::Max(1, $bits / 8)
    $frameCount = [int]($dataSize / ($bytesPerSample * $channels))
    $window = [Math]::Max(1, [int]($sampleRate * 0.01))
    $peaks = New-Object System.Collections.Generic.List[double]
    $maxPeak = 0.0
    $maxAt = 0.0
    $onset = -1.0
    $tail = 0.0
    $threshold = 0.08
    for ($i = 0; $i -lt $frameCount; $i += $window) {
      $localMax = 0.0
      $end = [Math]::Min($frameCount, $i + $window)
      for ($f = $i; $f -lt $end; $f++) {
        $sum = 0.0
        for ($c = 0; $c -lt $channels; $c++) {
          if ($bits -eq 16) {
            $v = $br.ReadInt16() / 32768.0
          } elseif ($bits -eq 24) {
            $b0 = $br.ReadByte(); $b1 = $br.ReadByte(); $b2 = $br.ReadByte()
            $n = $b0 + ($b1 -shl 8) + ($b2 -shl 16)
            if ($n -ge 8388608) { $n -= 16777216 }
            $v = $n / 8388608.0
          } else {
            $v = 0
            $null = $br.ReadBytes($bytesPerSample)
          }
          $sum += [Math]::Abs($v)
        }
        $a = $sum / $channels
        if ($a -gt $localMax) { $localMax = $a }
      }
      $t = $i / [double]$sampleRate
      if ($localMax -gt $maxPeak) { $maxPeak = $localMax; $maxAt = $t }
      if ($onset -lt 0 -and $localMax -ge $threshold) { $onset = $t }
      if ($localMax -ge $threshold) { $tail = $t + 0.01 }
    }
    [pscustomobject]@{
      File = [IO.Path]::GetFileName($path)
      Duration = [Math]::Round($frameCount / [double]$sampleRate, 3)
      Onset = [Math]::Round($onset, 3)
      Peak = [Math]::Round($maxAt, 3)
      Tail = [Math]::Round($tail, 3)
      PeakAmp = [Math]::Round($maxPeak, 3)
    }
  } finally { $fs.Close() }
}

$files = @(
  'Assets\Audio\CatHeroes\鼠王普攻.wav',
  'Assets\Audio\CatHeroes\鼠王charge.wav',
  'Assets\Audio\CatHeroes\鼠王重击.wav',
  'Assets\Audio\CatHeroes\火焰爪.wav',
  'Assets\Audio\CatHeroes\猫战士&刺客 爪机.wav'
)
$files | ForEach-Object { Get-WavPeaks (Join-Path (Get-Location) $_) } | Format-Table -AutoSize | Out-String -Width 160
