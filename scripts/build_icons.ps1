param(
    [string]$AssetsDirectory = (Join-Path $PSScriptRoot "..\assets")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$assets = (Resolve-Path -LiteralPath $AssetsDirectory).Path
$work = Join-Path $assets "icon-work"
New-Item -ItemType Directory -Force -Path $work | Out-Null

function New-RoundedPath {
    param([float]$X, [float]$Y, [float]$Width, [float]$Height, [float]$Radius)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $diameter = $Radius * 2
    $path.AddArc($X, $Y, $diameter, $diameter, 180, 90)
    $path.AddArc($X + $Width - $diameter, $Y, $diameter, $diameter, 270, 90)
    $path.AddArc($X + $Width - $diameter, $Y + $Height - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($X, $Y + $Height - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function Draw-Logo {
    $bitmap = New-Object System.Drawing.Bitmap 1024, 1024, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $backgroundPath = New-RoundedPath 32 32 960 960 224
    $backgroundRect = New-Object System.Drawing.RectangleF 32, 32, 960, 960
    $backgroundBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $backgroundRect,
        [System.Drawing.Color]::FromArgb(255, 7, 21, 35),
        [System.Drawing.Color]::FromArgb(255, 10, 82, 96),
        45.0)
    $graphics.FillPath($backgroundBrush, $backgroundPath)

    $softBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(14, 83, 229, 213))
    $graphics.FillEllipse($softBrush, 147, 117, 730, 730)
    $softBrush2 = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(11, 125, 185, 255))
    $graphics.FillEllipse($softBrush2, 234, 204, 556, 556)

    function Draw-Wave {
        param(
            [float[]]$Points,
            [int]$StartR,
            [int]$StartG,
            [int]$StartB,
            [int]$EndR,
            [int]$EndG,
            [int]$EndB,
            [int]$Width,
            [int]$Alpha = 255
        )
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddBezier($Points[0], $Points[1], $Points[2], $Points[3], $Points[4], $Points[5], $Points[6], $Points[7])
        $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            (New-Object System.Drawing.RectangleF 250, 230, 524, 450),
            [System.Drawing.Color]::FromArgb($Alpha, $StartR, $StartG, $StartB),
            [System.Drawing.Color]::FromArgb($Alpha, $EndR, $EndG, $EndB),
            0.0)
        $pen = New-Object System.Drawing.Pen $brush, $Width
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $graphics.DrawPath($pen, $path)
        $pen.Dispose()
        $brush.Dispose()
        $path.Dispose()
    }

    Draw-Wave -Points @(277, 470, 359, 247, 665, 247, 747, 470) -StartR 56 -StartG 241 -StartB 208 -EndR 63 -EndG 169 -EndB 255 -Width 66
    Draw-Wave -Points @(319, 505, 393, 330, 631, 330, 705, 505) -StartR 120 -StartG 242 -StartB 228 -EndR 120 -EndG 242 -EndB 228 -Width 38 -Alpha 245
    Draw-Wave -Points @(361, 530, 423, 423, 601, 423, 663, 530) -StartR 255 -StartG 198 -StartB 109 -EndR 255 -EndG 198 -EndB 109 -Width 30
    Draw-Wave -Points @(405, 548, 453, 482, 571, 482, 619, 548) -StartR 255 -StartG 255 -StartB 255 -EndR 255 -EndG 255 -EndB 255 -Width 18 -Alpha 214

    $shadowBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(48, 2, 10, 17))
    $graphics.FillEllipse($shadowBrush, 90, 430, 290, 290)
    $graphics.FillEllipse($shadowBrush, 644, 430, 290, 290)

    $leftBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.RectangleF 108, 385, 254, 254),
        [System.Drawing.Color]::White,
        [System.Drawing.Color]::FromArgb(255, 217, 245, 240),
        55.0)
    $rightBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.RectangleF 662, 385, 254, 254),
        [System.Drawing.Color]::White,
        [System.Drawing.Color]::FromArgb(255, 229, 242, 255),
        55.0)
    $graphics.FillEllipse($leftBrush, 108, 385, 254, 254)
    $graphics.FillEllipse($rightBrush, 662, 385, 254, 254)

    $navy = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 13, 49, 71))
    foreach ($bar in @(@(181, 492, 24, 40), @(222, 458, 24, 108), @(263, 480, 24, 64))) {
        $barBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 13, 49, 71))
        $graphics.FillRectangle($barBrush, $bar[0], $bar[1], $bar[2], $bar[3])
        $barBrush.Dispose()
    }

    $navyPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 13, 49, 71)), 17
    $navyPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $navyPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $navyPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $speaker = New-Object System.Drawing.Drawing2D.GraphicsPath
    $speaker.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(753, 490),
        [System.Drawing.PointF]::new(783, 490),
        [System.Drawing.PointF]::new(820, 458),
        [System.Drawing.PointF]::new(820, 566),
        [System.Drawing.PointF]::new(783, 534),
        [System.Drawing.PointF]::new(753, 534)
    ))
    $graphics.FillPath($navy, $speaker)
    $arc1 = New-Object System.Drawing.Drawing2D.GraphicsPath
    $arc1.AddBezier(844, 486, 873, 511, 873, 538, 844, 563)
    $graphics.DrawPath($navyPen, $arc1)
    $arc2 = New-Object System.Drawing.Drawing2D.GraphicsPath
    $arc2.AddBezier(874, 462, 920, 500, 920, 549, 874, 587)
    $graphics.DrawPath($navyPen, $arc2)

    $dotBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(230, 255, 255, 255))
    $graphics.FillEllipse($dotBrush, 494, 758, 36, 36)
    $ringPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(46, 255, 255, 255)), 8
    $graphics.DrawEllipse($ringPen, 470, 734, 84, 84)

    $saved = $bitmap
    $graphics.Dispose()
    return $saved
}

function Save-ScaledPng {
    param(
        [System.Drawing.Bitmap]$Source,
        [int]$Size,
        [string]$Path
    )
    $target = New-Object System.Drawing.Bitmap $Size, $Size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($target)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.DrawImage($Source, 0, 0, $Size, $Size)
    $graphics.Dispose()
    $target.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $target.Dispose()
}

$logo = Draw-Logo
$logo.Save((Join-Path $assets "logo-1024.png"), [System.Drawing.Imaging.ImageFormat]::Png)
Save-ScaledPng -Source $logo -Size 32 -Path (Join-Path $assets "logo-32.png")
foreach ($size in @(16, 32, 48, 64, 128, 256, 512, 1024)) {
    Save-ScaledPng -Source $logo -Size $size -Path (Join-Path $work "icon-$size.png")
}
$logo.Dispose()

python (Join-Path $PSScriptRoot "pack_icons.py") $work $assets
