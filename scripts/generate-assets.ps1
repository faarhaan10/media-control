param(
    [string]$OutputDir = (Join-Path $PSScriptRoot "..\Assets")
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

function New-RoundedRectPath {
    param(
        [float]$X,
        [float]$Y,
        [float]$Width,
        [float]$Height,
        [float]$Radius
    )

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $Radius * 2.0
    if ($d -gt $Width) { $d = $Width }
    if ($d -gt $Height) { $d = $Height }

    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $Width - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $Width - $d, $Y + $Height - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $Height - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Draw-Style6Emblem {
    param(
        [System.Drawing.Graphics]$Graphics,
        [float]$CenterX,
        [float]$CenterY,
        [float]$ScaleSize
    )

    # Normalized on a 32x32 grid centered at (CenterX, CenterY)
    $s = $ScaleSize / 32.0
    $ox = $CenterX - ($ScaleSize / 2.0)
    $oy = $CenterY - ($ScaleSize / 2.0)

    $barBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 244, 244, 246))
    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 34, 197, 94))

    try {
        $p1 = New-RoundedRectPath -X ($ox + 7.2 * $s) -Y ($oy + 7.5 * $s) -Width (5.4 * $s) -Height (17.5 * $s) -Radius (2.7 * $s)
        $p2 = New-RoundedRectPath -X ($ox + 16.0 * $s) -Y ($oy + 7.5 * $s) -Width (5.4 * $s) -Height (17.5 * $s) -Radius (2.7 * $s)
        try {
            $Graphics.FillPath($barBrush, $p1)
            $Graphics.FillPath($barBrush, $p2)
        } finally {
            $p1.Dispose()
            $p2.Dispose()
        }

        $Graphics.FillEllipse($dotBrush, [float]($ox + 22.0 * $s), [float]($oy + 4.0 * $s), [float](6.6 * $s), [float](6.6 * $s))
    } finally {
        $barBrush.Dispose()
        $dotBrush.Dispose()
    }
}

function New-IconBitmap {
    param(
        [int]$Width,
        [int]$Height,
        [bool]$RoundedPlate = $true,
        [bool]$TransparentPlate = $false,
        [float]$EmblemScaleFactor = 0.62
    )

    $bmp = New-Object System.Drawing.Bitmap($Width, $Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic

        if ($TransparentPlate) {
            $g.Clear([System.Drawing.Color]::Transparent)
        } elseif ($RoundedPlate -and $Width -eq $Height) {
            $g.Clear([System.Drawing.Color]::Transparent)
            $pad = [float]([Math]::Max(0.5, $Width * 0.04))
            $plateW = [float]($Width - ($pad * 2.0))
            $radius = [float]($plateW * 0.22)
            $strokeW = [float]([Math]::Max(1.0, $Width * 0.025))

            $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 20, 20, 24))
            $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 48, 48, 60), $strokeW)
            $platePath = New-RoundedRectPath -X $pad -Y $pad -Width $plateW -Height $plateW -Radius $radius
            try {
                $g.FillPath($bgBrush, $platePath)
                $g.DrawPath($borderPen, $platePath)
            } finally {
                $platePath.Dispose()
                $borderPen.Dispose()
                $bgBrush.Dispose()
            }
        } else {
            # Solid dark obsidian background for Store tiles / Wide / Splash
            $g.Clear([System.Drawing.Color]::FromArgb(255, 20, 20, 24))
        }

        $minDim = [Math]::Min($Width, $Height)
        Draw-Style6Emblem -Graphics $g -CenterX ($Width / 2.0) -CenterY ($Height / 2.0) -ScaleSize ($minDim * $EmblemScaleFactor)
    } finally {
        $g.Dispose()
    }

    return $bmp
}

function Save-Png {
    param(
        [string]$FileName,
        [int]$Width,
        [int]$Height,
        [bool]$RoundedPlate = $false,
        [bool]$TransparentPlate = $false,
        [float]$EmblemScaleFactor = 0.56
    )

    $path = Join-Path $OutputDir $FileName
    $bmp = New-IconBitmap -Width $Width -Height $Height -RoundedPlate $RoundedPlate -TransparentPlate $TransparentPlate -EmblemScaleFactor $EmblemScaleFactor
    try {
        $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $bmp.Dispose()
    }
    Write-Output "Generated $FileName (${Width}x${Height})"
}

function Save-MultiSizeIco {
    param(
        [string]$FileName,
        [int[]]$Sizes
    )

    $pngBytesList = New-Object System.Collections.Generic.List[byte[]]
    foreach ($sz in $Sizes) {
        $bmp = New-IconBitmap -Width $sz -Height $sz -RoundedPlate $true -TransparentPlate $false -EmblemScaleFactor 0.66
        $ms = New-Object System.IO.MemoryStream
        try {
            $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
            $pngBytesList.Add($ms.ToArray())
        } finally {
            $ms.Dispose()
            $bmp.Dispose()
        }
    }

    $icoPath = Join-Path $OutputDir $FileName
    $fs = [System.IO.File]::Open($icoPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        # ICONDIR header
        $bw.Write([uint16]0)                   # reserved
        $bw.Write([uint16]1)                   # image type: 1 = icon
        $bw.Write([uint16]$Sizes.Count)        # image count

        $offset = 6 + (16 * $Sizes.Count)
        for ($i = 0; $i -lt $Sizes.Count; $i++) {
            $sz = $Sizes[$i]
            $bytes = $pngBytesList[$i]
            $dimByte = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }

            $bw.Write($dimByte)                # width
            $bw.Write($dimByte)                # height
            $bw.Write([byte]0)                 # color palette
            $bw.Write([byte]0)                 # reserved
            $bw.Write([uint16]1)               # color planes
            $bw.Write([uint16]32)              # bits per pixel
            $bw.Write([uint32]$bytes.Length)   # image data size
            $bw.Write([uint32]$offset)         # offset from start of file

            $offset += $bytes.Length
        }

        foreach ($bytes in $pngBytesList) {
            $bw.Write($bytes)
        }
    } finally {
        $bw.Dispose()
        $fs.Dispose()
    }

    Write-Output "Generated $FileName ($($Sizes -join ', ') px)"
}

# Multi-size application icon
Save-MultiSizeIco -FileName "AppIcon.ico" -Sizes @(16, 24, 32, 48, 64, 128, 256)

# MSIX / Microsoft Store visual assets
Save-Png -FileName "Square44x44Logo.png" -Width 44 -Height 44 -RoundedPlate $true -EmblemScaleFactor 0.64
Save-Png -FileName "Square44x44Logo.scale-200.png" -Width 88 -Height 88 -RoundedPlate $true -EmblemScaleFactor 0.64
Save-Png -FileName "Square44x44Logo.targetsize-24_altform-unplated.png" -Width 24 -Height 24 -TransparentPlate $true -EmblemScaleFactor 0.88
Save-Png -FileName "Square44x44Logo.targetsize-48_altform-unplated.png" -Width 48 -Height 48 -TransparentPlate $true -EmblemScaleFactor 0.88

Save-Png -FileName "StoreLogo.png" -Width 50 -Height 50 -RoundedPlate $true -EmblemScaleFactor 0.64
Save-Png -FileName "StoreLogo.scale-200.png" -Width 100 -Height 100 -RoundedPlate $true -EmblemScaleFactor 0.64
Save-Png -FileName "StoreLogo.scale-400.png" -Width 200 -Height 200 -RoundedPlate $true -EmblemScaleFactor 0.64

Save-Png -FileName "Square150x150Logo.png" -Width 150 -Height 150 -RoundedPlate $false -EmblemScaleFactor 0.44
Save-Png -FileName "Square150x150Logo.scale-200.png" -Width 300 -Height 300 -RoundedPlate $false -EmblemScaleFactor 0.44

Save-Png -FileName "Wide310x150Logo.png" -Width 310 -Height 150 -RoundedPlate $false -EmblemScaleFactor 0.48
Save-Png -FileName "Square310x310Logo.png" -Width 310 -Height 310 -RoundedPlate $false -EmblemScaleFactor 0.36
Save-Png -FileName "SplashScreen.png" -Width 620 -Height 300 -RoundedPlate $false -EmblemScaleFactor 0.34
