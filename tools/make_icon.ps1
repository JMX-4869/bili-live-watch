Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Drawing.Common -ErrorAction SilentlyContinue

$out = 'D:\bilibilizhibou\app.ico'
$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)

function New-IconPng([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap $S, $S, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # 圆角方底
    $pad = [Math]::Max(0.5, $S * 0.02)
    $rect = New-Object System.Drawing.RectangleF $pad, $pad, ($S - 2 * $pad), ($S - 2 * $pad)
    $r = $S * 0.23
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $c1 = [System.Drawing.Color]::FromArgb(255, $(if ($S -le 24) { 249 } else { 251 }), $(if ($S -le 24) { 86 } else { 114 }), 153)
    $c2 = [System.Drawing.Color]::FromArgb(255, 255, 148, 182)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, $c1, $c2, 55.0
    $g.FillPath($brush, $path)

    # 顶部柔光
    $glow = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glow.AddEllipse(($S * 0.05), ($S * -0.35), ($S * 0.9), ($S * 0.8))
    $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush $glow
    $pgb.CenterColor = [System.Drawing.Color]::FromArgb(52, 255, 255, 255)
    $pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 255, 255, 255))
    $g.FillPath($pgb, $glow)

    # 直播信号：中心点 + 两侧弧线
    $cx = $S * 0.5
    $cy = $S * 0.5
    $white = [System.Drawing.Color]::White
    $dotB = New-Object System.Drawing.SolidBrush $white

    # 小尺寸只画一对弧线 + 更大的点，否则缩到 16px 会糊成一团
    if ($S -le 24) {
        $dr = $S * 0.135
        $g.FillEllipse($dotB, ($cx - $dr), ($cy - $dr), ($dr * 2), ($dr * 2))
        $penW = [Math]::Max(1.8, $S * 0.125)
        $rr = $S * 0.295
        $pen = New-Object System.Drawing.Pen $white, $penW
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $arcRect = New-Object System.Drawing.RectangleF ($cx - $rr), ($cy - $rr), ($rr * 2), ($rr * 2)
        $g.DrawArc($pen, $arcRect, -42, 84)
        $g.DrawArc($pen, $arcRect, 138, 84)
        $pen.Dispose()
    }
    else {
        $dr = $S * 0.082
        $g.FillEllipse($dotB, ($cx - $dr), ($cy - $dr), ($dr * 2), ($dr * 2))
        $penW = [Math]::Max(1.2, $S * 0.066)
        foreach ($rad in @(0.185, 0.300)) {
            $rr = $S * $rad
            $pen = New-Object System.Drawing.Pen $white, $penW
            $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
            $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
            $arcRect = New-Object System.Drawing.RectangleF ($cx - $rr), ($cy - $rr), ($rr * 2), ($rr * 2)
            $g.DrawArc($pen, $arcRect, -47, 94)
            $g.DrawArc($pen, $arcRect, 133, 94)
            $pen.Dispose()
        }
    }

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()
    $ms.Dispose(); $bmp.Dispose()
    return ,$bytes
}

# 组装 ICO（PNG 压缩条目，Vista+ 支持）
$pngs = @()
foreach ($s in $sizes) { $pngs += ,(New-IconPng $s) }

$fs = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0)          # reserved
$bw.Write([UInt16]1)          # type = icon
$bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $b = $pngs[$i]
    $bw.Write([Byte]$(if ($s -ge 256) { 0 } else { $s }))
    $bw.Write([Byte]$(if ($s -ge 256) { 0 } else { $s }))
    $bw.Write([Byte]0)        # palette
    $bw.Write([Byte]0)        # reserved
    $bw.Write([UInt16]1)      # planes
    $bw.Write([UInt16]32)     # bpp
    $bw.Write([UInt32]$b.Length)
    $bw.Write([UInt32]$offset)
    $offset += $b.Length
}
foreach ($b in $pngs) { $bw.Write($b) }
$bw.Flush()
[System.IO.File]::WriteAllBytes($out, $fs.ToArray())
$bw.Dispose(); $fs.Dispose()
Write-Output "ico: $out  $((Get-Item $out).Length) bytes  sizes=$($sizes -join ',')"

# 预览：放大 256 与 32
foreach ($s in @(256, 48, 32, 16)) {
    $b = $pngs[$sizes.IndexOf($s)]
    $p = "D:\bilibilizhibou\_dev\icon_$s.png"
    [System.IO.File]::WriteAllBytes($p, $b)
    Write-Output "preview: $p"
}
