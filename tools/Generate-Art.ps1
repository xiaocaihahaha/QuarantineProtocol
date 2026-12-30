Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$itemsDir = Join-Path $root 'Textures\Items'
New-Item -ItemType Directory -Force -Path $itemsDir | Out-Null

function New-Canvas([int]$w, [int]$h, [string]$path, [scriptblock]$draw) {
    $bmp = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    & $draw $g
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
}

function Brush([string]$hex) { [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($hex)) }
function Rect($g, [string]$hex, [int]$x, [int]$y, [int]$w, [int]$h) {
    $b = Brush $hex; $g.FillRectangle($b, $x, $y, $w, $h); $b.Dispose()
}

# Item sprites are authored directly on a 32x32 pixel grid. The old 64px
# drawings were downscaled after layout, leaving the visible object much
# smaller than the inventory cell that its alpha mask occupied.
New-Canvas 32 32 (Join-Path $itemsDir 'respirator.png') {
    param($g)
    Rect $g '#26374A' 2 3 28 26; Rect $g '#7DC9D5' 4 5 24 22
    Rect $g '#DCE7E2' 7 8 18 15; Rect $g '#526D7B' 10 8 3 15; Rect $g '#526D7B' 19 8 3 15
    Rect $g '#F2B84B' 0 9 4 14; Rect $g '#F2B84B' 28 9 4 14
    Rect $g '#1B2635' 7 24 18 4
}
New-Canvas 32 32 (Join-Path $itemsDir 'screening_kit.png') {
    param($g)
    Rect $g '#304153' 1 1 30 30; Rect $g '#E6E4D8' 4 3 24 26
    Rect $g '#C14E51' 7 6 18 4; Rect $g '#79B9B2' 7 13 7 12; Rect $g '#E4B348' 17 13 8 3
    Rect $g '#526474' 17 18 8 3; Rect $g '#526474' 17 23 5 3
}
New-Canvas 32 32 (Join-Path $itemsDir 'vaccine_cooler.png') {
    param($g)
    Rect $g '#26394B' 7 1 18 6; Rect $g '#1E3544' 1 6 30 25
    Rect $g '#74BFC2' 3 8 26 21; Rect $g '#DCE8E1' 7 12 18 13
    Rect $g '#E2B74D' 10 15 12 3; Rect $g '#E2B74D' 15 10 3 15
    Rect $g '#C14E51' 10 23 12 4
}
New-Canvas 32 32 (Join-Path $itemsDir 'antiseptic.png') {
    param($g)
    Rect $g '#253344' 5 1 17 5; Rect $g '#253344' 18 0 11 4; Rect $g '#253344' 26 2 4 8
    Rect $g '#2B3C4C' 2 6 28 25; Rect $g '#77C6B0' 4 8 24 21
    Rect $g '#D7E6DB' 7 11 18 11; Rect $g '#E4B348' 7 15 18 4
}
New-Canvas 32 32 (Join-Path $itemsDir 'medical_pack.png') {
    param($g)
    Rect $g '#E4B348' 8 1 16 5; Rect $g '#26374A' 1 5 30 26; Rect $g '#D2D8CE' 4 8 24 19
    Rect $g '#C14E51' 12 9 8 17; Rect $g '#C14E51' 9 13 14 8
    Rect $g '#71848A' 5 25 22 3
}
New-Canvas 32 32 (Join-Path $itemsDir 'air_filter.png') {
    param($g)
    Rect $g '#243647' 1 1 30 30; Rect $g '#9CB9B5' 4 4 24 24
    Rect $g '#41596A' 7 7 4 18; Rect $g '#41596A' 14 7 4 18; Rect $g '#41596A' 21 7 4 18
    Rect $g '#E1B348' 26 9 2 14
}

$card = Join-Path $root 'Textures\quarantine_hub_card.png'
New-Canvas 296 168 $card {
    param($g)
    Rect $g '#101B27' 0 0 296 168; Rect $g '#1A2B3B' 12 12 272 144
    Rect $g '#35546A' 20 22 256 116; Rect $g '#79BFC0' 30 34 90 82
    Rect $g '#243B4D' 42 46 66 58; Rect $g '#E0B54E' 56 60 39 9; Rect $g '#E0B54E' 71 45 9 39
    Rect $g '#D6E3DC' 144 38 110 10; Rect $g '#D6E3DC' 144 59 82 8; Rect $g '#C7585A' 144 78 99 12
    Rect $g '#7BC8B1' 144 104 68 8; Rect $g '#7BC8B1' 144 120 92 8
}
