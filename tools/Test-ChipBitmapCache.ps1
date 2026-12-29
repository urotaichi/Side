param(
    [string]$AssemblyPath = "$PSScriptRoot\..\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$type = $assembly.GetType('MasaoPlus.ChipBitmapCache')
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$cache = [Activator]::CreateInstance($type, $true)
$draw = $type.GetMethod('Draw', $flags)
$clear = $type.GetMethod('Clear', $flags)
$entries = $type.GetField('entries', $flags)
$source = [Drawing.Bitmap]::new(32, 32)

try {
    for ($y = 0; $y -lt 32; $y++) {
        for ($x = 0; $x -lt 32; $x++) {
            $alpha = if (($x + $y) % 4 -eq 0) { 0 } elseif ($x -lt 16) { 255 } else { 128 }
            $source.SetPixel($x, $y, [Drawing.Color]::FromArgb($alpha, $x * 7, $y * 7, 42))
        }
    }

    foreach ($size in @(32, 48)) {
        foreach ($rotation in @(0, 90, -90, 180, 270)) {
            foreach ($flip in @($false, $true)) {
                foreach ($water in @($null, [single]0, [single]128, [single]255)) {
                  foreach ($background in @([Drawing.Color]::FromArgb(0, 0, 0, 0), [Drawing.Color]::FromArgb(255, 31, 83, 117))) {
                   foreach ($location in @([Drawing.Point]::new(0, 0), [Drawing.Point]::new(4, 6), [Drawing.Point]::new(11, 13))) {
                    $reference = [Drawing.Bitmap]::new(64, 64)
                    $actual = [Drawing.Bitmap]::new(64, 64)
                    $referenceGraphics = [Drawing.Graphics]::FromImage($reference)
                    $actualGraphics = [Drawing.Graphics]::FromImage($actual)
                    try {
                        foreach ($g in @($referenceGraphics, $actualGraphics)) {
                            $g.Clear($background)
                            $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
                            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
                        }
                        $destination = [Drawing.Rectangle]::new($location.X, $location.Y, $size, $size)
                        $sourceRect = [Drawing.Rectangle]::new(0, 0, 32, 32)
                        $referenceGraphics.TranslateTransform($location.X + $size / 2, $location.Y + $size / 2)
                        if ($flip) { $referenceGraphics.ScaleTransform(-1, 1) }
                        $referenceGraphics.RotateTransform($rotation)
                        $bounds = [Drawing.Rectangle]::new(-$size / 2, -$size / 2, $size, $size)
                        if ($null -ne $water) {
                            $assembly.GetType('MasaoPlus.ChipRenderer')::ApplyWaterTransparency(
                                $referenceGraphics, $source, $bounds, $sourceRect.Location, $sourceRect.Size, $water)
                        } else {
                            $referenceGraphics.DrawImage($source, $bounds, $sourceRect, [Drawing.GraphicsUnit]::Pixel)
                        }
                        $args = @($actualGraphics, $source, $sourceRect, $destination, $rotation, $flip, $water)
                        $result = $draw.Invoke($cache, $args)
                        if ($size -ne 32 -and $rotation -ne 0) {
                            if ($result) { throw 'Scaled rotations must use direct drawing.' }
                            continue
                        }
                        if (-not $result) { throw 'Expected a cacheable sprite.' }
                        for ($y = 0; $y -lt 64; $y++) {
                            for ($x = 0; $x -lt 64; $x++) {
                                if ($reference.GetPixel($x, $y).ToArgb() -ne $actual.GetPixel($x, $y).ToArgb()) {
                                    throw "Pixel mismatch at $x,$y size=$size rotation=$rotation flip=$flip water=$water background=$background"
                                }
                            }
                        }
                        $count = $entries.GetValue($cache).Count
                        if (-not $draw.Invoke($cache, $args) -or $entries.GetValue($cache).Count -ne $count) {
                            throw 'The second draw should reuse the cached bitmap.'
                        }
                    } finally {
                        $referenceGraphics.Dispose()
                        $actualGraphics.Dispose()
                        $reference.Dispose()
                        $actual.Dispose()
                    }
                   }
                  }
                }
            }
        }
    }

    $clear.Invoke($cache, @())
    if ($entries.GetValue($cache).Count -ne 0) { throw 'Cache was not cleared.' }

    $layerExpected = [Drawing.Bitmap]::new(64, 64)
    $layerActual = [Drawing.Bitmap]::new(64, 64)
    $layerExpectedGraphics = [Drawing.Graphics]::FromImage($layerExpected)
    $layerActualGraphics = [Drawing.Graphics]::FromImage($layerActual)
    try {
        foreach ($g in @($layerExpectedGraphics, $layerActualGraphics)) {
            $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
        }
        $src = [Drawing.Rectangle]::new(0, 0, 32, 32)
        $dst = [Drawing.Rectangle]::new(3, 5, 48, 48)
        $layerExpectedGraphics.DrawImage($source, $dst, $src, [Drawing.GraphicsUnit]::Pixel)
        if (-not $draw.Invoke($cache, @($layerActualGraphics, $source, $src, $dst, 0, $false, $null))) {
            throw 'Expected a cacheable layer sprite.'
        }
        for ($y = 0; $y -lt 64; $y++) {
            for ($x = 0; $x -lt 64; $x++) {
                if ($layerExpected.GetPixel($x, $y).ToArgb() -ne $layerActual.GetPixel($x, $y).ToArgb()) {
                    throw "Layer pixel mismatch at $x,$y"
                }
            }
        }
    } finally {
        $layerExpectedGraphics.Dispose()
        $layerActualGraphics.Dispose()
        $layerExpected.Dispose()
        $layerActual.Dispose()
    }

    $target = [Drawing.Bitmap]::new(32, 32)
    $graphics = [Drawing.Graphics]::FromImage($target)
    try {
        $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
        $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
        $rectangle = [Drawing.Rectangle]::new(0, 0, 32, 32)
        $source.SetPixel(0, 0, [Drawing.Color]::Red)
        $arguments = @($graphics, $source, $rectangle, $rectangle, 0, $false, $null)
        if (-not $draw.Invoke($cache, $arguments)) { throw 'Expected a cacheable sprite.' }
        $source.SetPixel(0, 0, [Drawing.Color]::Lime)
        $clear.Invoke($cache, @())
        $graphics.Clear([Drawing.Color]::Transparent)
        if (-not $draw.Invoke($cache, $arguments) -or $target.GetPixel(0, 0).ToArgb() -ne [Drawing.Color]::Lime.ToArgb()) {
            throw 'Cache invalidation did not reflect the updated image.'
        }
        $arguments[4] = 45
        if ($draw.Invoke($cache, $arguments)) { throw 'Non-right-angle rotations must use direct drawing.' }
        $arguments[4] = 0
        $graphics.TranslateTransform(1, 0)
        if ($draw.Invoke($cache, $arguments)) { throw 'Transformed graphics must use direct drawing.' }
    } finally {
        $graphics.Dispose()
        $target.Dispose()
    }

    # キャッシュ描画した前景チップが背景レイヤーの描画に進まないこと
    $anyFlags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
    $global = $assembly.GetType('MasaoPlus.Global')
    $cpd = $global.GetField('cpd', $anyFlags).GetValue($null)
    $runtimeField = $cpd.GetType().GetField('runtime', $anyFlags)
    $runtime = [Activator]::CreateInstance($runtimeField.FieldType, $true)
    $runtime.Definitions.ChipSize = [Drawing.Size]::new(32, 32)
    $runtimeField.SetValue($cpd, $runtime)
    $mapchipField = $cpd.GetType().GetField('Mapchip', $anyFlags)
    $mapchip = [Array]::CreateInstance($mapchipField.FieldType.GetElementType(), 2)
    $mapchipField.SetValue($cpd, $mapchip)

    $designerType = $assembly.GetType('MasaoPlus.GUIDesigner')
    $designer = [Activator]::CreateInstance($designerType, $true)
    $target = [Drawing.Bitmap]::new(32, 32)
    $graphics = [Drawing.Graphics]::FromImage($target)
    try {
        $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
        $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
        $designerType.GetField('DrawChipOrig', $anyFlags).SetValue($designer, $source)
        $chip = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.ChipData'))
        $chip.name = 'pipe'
        $chip.rotate = 90
        $designerType.GetMethod('DrawNormalSizeMap', $anyFlags).Invoke(
            $designer, @($chip, $graphics, [Drawing.Point]::new(0, 0), $true, 'x', 0, -1))
        if ($target.GetPixel(20, 10).A -eq 0) { throw 'The rotated chip was not drawn.' }
    } finally {
        $designerType.GetField('DrawChipOrig', $anyFlags).SetValue($designer, $null)
        $graphics.Dispose()
        $target.Dispose()
        $designer.Dispose()
    }
} finally {
    $cache.Dispose()
    $source.Dispose()
}

Write-Host 'Chip bitmap cache tests passed.'
