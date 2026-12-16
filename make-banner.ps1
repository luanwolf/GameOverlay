# Gera assets/banner.png do README: ícone do app, nome e uma linha sobre o que ele faz.
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$w = 1040; $h = 300
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'; $g.InterpolationMode = 'HighQualityBicubic'

function Col([string]$hex, [int]$a = 255) { [System.Drawing.Color]::FromArgb($a, [System.Drawing.ColorTranslator]::FromHtml($hex)) }
function Round([float]$x, [float]$y, [float]$cw, [float]$ch, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $cw - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $cw - $d, $y + $ch - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $ch - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}

# fundo escuro com um brilho azul atras do icone, cantos arredondados
$card = Round 0 0 $w $h 28
$g.FillPath((New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point $w, $h), (Col '#16222E'), (Col '#0E141B')), $card)
$glow = New-Object System.Drawing.Drawing2D.GraphicsPath; $glow.AddEllipse(-60, -90, 460, 480)
$pb = New-Object System.Drawing.Drawing2D.PathGradientBrush $glow
$pb.CenterColor = Col '#2F8CFF' 95; $pb.SurroundColors = @((Col '#2F8CFF' 0))
$g.SetClip($card); $g.FillPath($pb, $glow); $g.ResetClip()

# o .ico guarda o tamanho 256 em PNG e o System.Drawing nao le esse: tira o PNG de dentro do .ico
$ico = [IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'GameOverlay\Assets\app.ico'))
$img = $null
for ($i = 0; $i -lt [BitConverter]::ToUInt16($ico, 4); $i++) {
    $e = 6 + 16 * $i
    if ($ico[$e] -eq 0) { $img = [System.Drawing.Image]::FromStream((New-Object IO.MemoryStream (, $ico[[BitConverter]::ToInt32($ico, $e + 12)..($ico.Length - 1)]))) }
}
$g.DrawImage($img, 54, 50, 200, 200)

$title = New-Object System.Drawing.Font 'Segoe UI Variable Display Semibold', 54
$sub = New-Object System.Drawing.Font 'Segoe UI Variable Text', 17
$g.DrawString('GameOverlay', $title, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)), 290, 70)
$g.DrawString("QPS, tempo de quadro, CPU, GPU, memória e temperaturas`npor cima do jogo, leve e no estilo da Steam", $sub, (New-Object System.Drawing.SolidBrush (Col '#B8C7D1')), 296, 160)

$dir = Join-Path $PSScriptRoot 'assets'; New-Item -ItemType Directory -Force $dir | Out-Null
$bmp.Save((Join-Path $dir 'banner.png'), [System.Drawing.Imaging.ImageFormat]::Png)
"ok: assets\banner.png"
