param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$renderer = $assembly.GetType('MasaoPlus.ChipRenderer')
$chipType = $assembly.GetType('MasaoPlus.ChipData')
$size = [Drawing.Size]::new(32, 32)
$pattern = [Drawing.Bitmap]::new(160, 160)
$extension = [Drawing.Bitmap]::new((Resolve-Path -LiteralPath "$PSScriptRoot\..\runtime\01普通の正男\ex.png").Path)

try {
    for ($y = 0; $y -lt 32; $y++) {
        for ($x = 0; $x -lt 32; $x++) {
            $pattern.SetPixel(32 + $x, 128 + $y, [Drawing.Color]::FromArgb(255, $x * 7, $y * 7, 42))
            $pattern.SetPixel(128 + $x, $y, [Drawing.Color]::FromArgb(255, 13, $x * 7, $y * 7))
        }
    }
    $pattern.SetPixel(40, 136, [Drawing.Color]::Transparent)
    $pattern.SetPixel(140, 20, [Drawing.Color]::Transparent)
    $result = $renderer::CreatePatternExtensions($pattern, $extension, $size)
    try {
        $markerPixels = 0
        for ($y = 0; $y -lt 32; $y++) {
            for ($x = 0; $x -lt 32; $x++) {
                $item = $pattern.GetPixel(32 + $x, 128 + $y)
                $actualItem = $result.GetPixel($x, $y)
                if ($actualItem.A -ne $item.A -or ($item.A -ne 0 -and $actualItem.ToArgb() -ne $item.ToArgb())) {
                    throw "Item pattern mismatch at $x,$y"
                }
                $marked = $x -lt 31 -and $y -lt 31 -and
                    $extension.GetPixel(161 + $x, $y + 1).ToArgb() -ne $extension.GetPixel(193 + $x, $y + 1).ToArgb()
                $expected = if ($marked) {
                    $markerPixels++
                    $extension.GetPixel(193 + $x, $y + 1)
                } else { $item }
                $actual = $result.GetPixel(32 + $x, $y)
                if ($actual.A -ne $expected.A -or ($expected.A -ne 0 -and $actual.ToArgb() -ne $expected.ToArgb())) {
                    throw "Three-coin marker mismatch at $x,$y"
                }
                $actual = $result.GetPixel(64 + $x, $y)
                if ($x + $y -ge 31) {
                    $water = $pattern.GetPixel(128 + $x, $y)
                    if ($actual.A -ne $water.A -or ($water.A -ne 0 -and $actual.ToArgb() -ne $water.ToArgb())) {
                        throw "Water pattern mismatch at $x,$y"
                    }
                } elseif ($actual.A -ne 0) {
                    throw "Water triangle is not transparent at $x,$y"
                }
            }
        }
        if ($markerPixels -eq 0) { throw 'Three-coin marker was not found.' }
    } finally { $result.Dispose() }

    $pattern.SetPixel(32, 128, [Drawing.Color]::Lime)
    $pattern.SetPixel(159, 0, [Drawing.Color]::Orange)
    $result = $renderer::CreatePatternExtensions($pattern, $extension, $size)
    try {
        if ($result.GetPixel(0, 0).ToArgb() -ne [Drawing.Color]::Lime.ToArgb() -or
            $result.GetPixel(95, 0).ToArgb() -ne [Drawing.Color]::Orange.ToArgb()) {
            throw 'Changed pattern image was not reflected in the generated tiles.'
        }
    } finally { $result.Dispose() }

    $chip = [Activator]::CreateInstance($chipType)
    $chip.xdraw = [Drawing.Point]::new(160, 0)
    $chip.xdbackgrnd = $true
    if ($renderer::GetPatternExtensionSource($chip, $size, $true, $false) -ne [Drawing.Rectangle]::new(0, 0, 32, 32) -or
        $renderer::GetPatternExtensionSource($chip, $size, $false, $false)) {
        throw 'Item background selection is incorrect.'
    }
    $chip.xdraw = [Drawing.Point]::new(192, 0)
    if ($renderer::GetPatternExtensionSource($chip, $size, $true, $false) -ne [Drawing.Rectangle]::new(32, 0, 32, 32)) {
        throw 'Three-coin background selection is incorrect.'
    }
    $chip.xdraw = [Drawing.Point]::new(224, 0)
    $chip.xdbackgrnd = $false
    if ($renderer::GetPatternExtensionSource($chip, $size, $true, $true) -ne [Drawing.Rectangle]::new(64, 0, 32, 32) -or
        $renderer::GetPatternExtensionSource($chip, $size, $true, $false)) {
        throw 'Water triangle selection is incorrect.'
    }
    if ($renderer::CreatePatternExtensions($pattern, $extension, [Drawing.Size]::new(16, 16))) {
        throw 'Unrelated chip sizes should retain their extension image.'
    }
} finally {
    $pattern.Dispose()
    $extension.Dispose()
}

Write-Host 'Pattern extension tests passed.'
