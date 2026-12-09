# アプリアイコン (src/TransparentWhileMoving/app.ico) を生成する。
# デザイン: 2 枚のウィンドウが重なり、手前の 1 枚が半透明で後ろが透けて見える。
# 使い方: pwsh tools/generate-icon.ps1 [-PreviewPath preview.png]
param(
    [string]$OutPath = (Join-Path $PSScriptRoot '..\src\TransparentWhileMoving\app.ico'),
    [string]$PreviewPath
)

Add-Type -AssemblyName System.Drawing

$sizes = 16, 20, 24, 32, 40, 48, 64, 256

function C([int]$a, [string]$hex) {
    $rgb = [Convert]::ToInt32($hex.TrimStart('#'), 16)
    [System.Drawing.Color]::FromArgb($a, ($rgb -shr 16) -band 255, ($rgb -shr 8) -band 255, $rgb -band 255)
}

# 色
$backBody   = C 255 '#9AA8BA'   # 後ろのウィンドウ本体
$backTitle  = C 255 '#5E6C7E'   # 後ろのタイトルバー
$backEdge   = C 255 '#56657A'
$frontBody  = C 130 '#4C94F5'   # 手前のウィンドウ本体 (半透明)
$frontTitle = C 230 '#2D7BE8'   # 手前のタイトルバー
$frontEdge  = C 255 '#2D7BE8'

function Add-WindowShape($g, [float]$x, [float]$y, [float]$w, [float]$h, [float]$title, [float]$edge, $body, $bar, $line) {
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $body), $x, $y, $w, $h)
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $bar), $x, $y, $w, $title)
    $pen = New-Object System.Drawing.Pen $line, $edge
    $pen.Alignment = [System.Drawing.Drawing2D.PenAlignment]::Inset
    $g.DrawRectangle($pen, $x, $y, $w, $h)
}

function Render([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $small = $s -le 24
    $g.SmoothingMode = if ($small) { 'None' } else { 'AntiAlias' }
    $g.PixelOffsetMode = 'Half'

    # 小さいサイズは整数ピクセルに揃える
    $u = $s / 16.0
    function P([float]$v) { if ($small) { [Math]::Round($v * $u) } else { $v * $u } }
    $edge = if ($small) { 1 } else { [Math]::Max(1.5, $u * 0.6) }

    # 後ろ: 左上、手前: 右下にずらして重ねる
    Add-WindowShape $g (P 0) (P 1) (P 11) (P 10) (P 3) $edge $backBody $backTitle $backEdge
    Add-WindowShape $g (P 5) (P 5) (P 11) (P 10) (P 3) $edge $frontBody $frontTitle $frontEdge

    $g.Dispose()
    $bmp
}

# ICO 書き出し: 256 は PNG、それ以外は 32bpp DIB (古い読み込み側でも確実に読める)
function Get-DibBytes($bmp) {
    $s = $bmp.Width
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([int]40); $bw.Write([int]$s); $bw.Write([int]($s * 2))
    $bw.Write([int16]1); $bw.Write([int16]32); $bw.Write([int]0)
    $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $s - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $s; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $bw.Write([byte]$c.B); $bw.Write([byte]$c.G); $bw.Write([byte]$c.R); $bw.Write([byte]$c.A)
        }
    }
    $maskStride = [Math]::Ceiling($s / 32) * 4
    $bw.Write((New-Object byte[] ($maskStride * $s)))   # AND マスク (アルファで透過するので全 0)
    $bw.Flush(); , $ms.ToArray()   # 先頭のカンマで配列が要素にばらされるのを防ぐ
}

$images = foreach ($s in $sizes) {
    $bmp = Render $s
    if ($s -ge 256) {
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        [byte[]]$bytes = $ms.ToArray()
    } else {
        [byte[]]$bytes = Get-DibBytes $bmp
    }
    $bmp.Dispose()
    [pscustomobject]@{ Size = $s; Bytes = $bytes }
}

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($img in $images) {
    $dim = if ($img.Size -ge 256) { 0 } else { $img.Size }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32)
    $w.Write([int]$img.Bytes.Length); $w.Write([int]$offset)
    $offset += $img.Bytes.Length
}
foreach ($img in $images) { $w.Write([byte[]]$img.Bytes) }
$w.Flush()
[System.IO.File]::WriteAllBytes([System.IO.Path]::GetFullPath($OutPath), $out.ToArray())
"wrote $OutPath ($($images.Count) sizes)"

# プレビュー: 明るい背景と暗い背景に、各サイズを実寸と 8 倍拡大 (16px) で並べる
if ($PreviewPath) {
    $W = 760; $H = 420
    $pv = New-Object System.Drawing.Bitmap $W, $H
    $g = [System.Drawing.Graphics]::FromImage($pv)
    $g.InterpolationMode = 'NearestNeighbor'
    $g.PixelOffsetMode = 'Half'
    $bgs = (C 255 '#F3F3F3'), (C 255 '#202020')
    for ($row = 0; $row -lt 2; $row++) {
        $top = $row * ($H / 2)
        $g.FillRectangle((New-Object System.Drawing.SolidBrush $bgs[$row]), 0, $top, $W, $H / 2)
        $x = 16
        foreach ($s in 16, 24, 32, 48) {
            $b = Render $s; $g.DrawImage($b, $x, $top + 20, $s, $s); $b.Dispose(); $x += $s + 16
        }
        $b = Render 16; $g.DrawImage($b, 16, $top + 80, 128, 128); $b.Dispose()
        $b = Render 256; $g.InterpolationMode = 'HighQualityBicubic'
        $g.DrawImage($b, 200, $top + 20, 170, 170); $b.Dispose(); $g.InterpolationMode = 'NearestNeighbor'
        $b = Render 256; $g.DrawImage($b, 420, $top + 10, 190, 190); $b.Dispose()
    }
    $g.Dispose()
    $pv.Save([System.IO.Path]::GetFullPath($PreviewPath), [System.Drawing.Imaging.ImageFormat]::Png)
    $pv.Dispose()
    "wrote $PreviewPath"
}
