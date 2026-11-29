param(
    [string]$OutFile = (Join-Path (Split-Path $PSScriptRoot -Parent) 'assets\app.ico')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$frames = @()

foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [Math]::Max(0.5, $s * 0.02)
    $bg = New-Object System.Drawing.SolidBrush([System.Drawing.ColorTranslator]::FromHtml('#15191E'))
    $g.FillEllipse($bg, [float]$pad, [float]$pad, [float]($s - 2 * $pad), [float]($s - 2 * $pad))

    $ringW = [Math]::Max(1.2, $s * 0.07)
    $ring = New-Object System.Drawing.Pen([System.Drawing.ColorTranslator]::FromHtml('#F26B21'), [float]$ringW)
    $inset = $pad + $ringW / 2 + $s * 0.08
    $g.DrawEllipse($ring, [float]$inset, [float]$inset, [float]($s - 2 * $inset), [float]($s - 2 * $inset))

    $cx = $s / 2.0
    $cy = $s / 2.0

    $handW = [Math]::Max(1.0, $s * 0.065)
    $hand = New-Object System.Drawing.Pen([System.Drawing.ColorTranslator]::FromHtml('#F6F2E9'), [float]$handW)
    $hand.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $hand.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($hand, [float]$cx, [float]$cy, [float]$cx, [float]($cy - $s * 0.22))
    $g.DrawLine($hand, [float]$cx, [float]$cy, [float]($cx + $s * 0.15), [float]($cy + $s * 0.10))

    $dotR = [Math]::Max(1.3, $s * 0.05)
    $dot = New-Object System.Drawing.SolidBrush([System.Drawing.ColorTranslator]::FromHtml('#F26B21'))
    $g.FillEllipse($dot, [float]($cx - $dotR), [float]($cy - $dotR), [float](2 * $dotR), [float](2 * $dotR))

    $g.Dispose()
    $bg.Dispose()
    $ring.Dispose()
    $hand.Dispose()
    $dot.Dispose()

    # Extract BGRA pixels (bottom-up for the ICO DIB).
    $rect = New-Object System.Drawing.Rectangle(0, 0, $s, $s)
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $data.Stride
    $pixels = New-Object byte[] ($s * $s * 4)
    for ($y = 0; $y -lt $s; $y++) {
        $src = [IntPtr]::Add($data.Scan0, ($s - 1 - $y) * $stride)
        [System.Runtime.InteropServices.Marshal]::Copy($src, $pixels, $y * $s * 4, $s * 4)
    }
    $bmp.UnlockBits($data)
    $bmp.Dispose()

    $maskRowBytes = [Math]::Floor(($s + 31) / 32) * 4
    $maskBytes = $maskRowBytes * $s

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    $bw.Write([UInt32]40)             # biSize
    $bw.Write([Int32]$s)              # biWidth
    $bw.Write([Int32]($s * 2))        # biHeight (XOR + AND)
    $bw.Write([UInt16]1)              # biPlanes
    $bw.Write([UInt16]32)             # biBitCount
    $bw.Write([UInt32]0)              # biCompression
    $bw.Write([UInt32]($s * $s * 4))  # biSizeImage
    $bw.Write([Int32]0)
    $bw.Write([Int32]0)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]0)
    $bw.Write($pixels)
    $bw.Write((New-Object byte[] $maskBytes))
    $bw.Flush()

    $frames += ,@{ Size = $s; Bytes = $ms.ToArray() }
    $ms.Dispose()
}

$out = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($out)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $s = $frame.Size
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$frame.Bytes.Length)
    $bw.Write([UInt32]$offset)
    $offset += $frame.Bytes.Length
}
foreach ($frame in $frames) { $bw.Write($frame.Bytes) }
$bw.Flush()
[System.IO.File]::WriteAllBytes($OutFile, $out.ToArray())
$bw.Dispose()
$out.Dispose()

Write-Host "Wrote $OutFile ($((Get-Item $OutFile).Length) bytes, $($frames.Count) sizes)"
