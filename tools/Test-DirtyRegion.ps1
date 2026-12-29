param(
    [string]$AssemblyPath = "$PSScriptRoot\..\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$flags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'

function Get-Member2($target, [string]$name) {
    $type = if ($target -is [type]) { $target } else { $target.GetType() }
    $field = $type.GetField($name, $flags)
    if ($field) { return $field }
    return $type.GetProperty($name, $flags)
}
function Get-Value($target, [string]$name) {
    $instance = if ($target -is [type]) { $null } else { $target }
    return , (Get-Member2 $target $name).GetValue($instance)
}
function Set-Value($target, [string]$name, $value) {
    $instance = if ($target -is [type]) { $null } else { $target }
    (Get-Member2 $target $name).SetValue($instance, $value)
}
function New-Instance([type]$type) { return , [Activator]::CreateInstance($type, $true) }

# 20x15の前景ステージだけを持つ最小構成
$global = $assembly.GetType('MasaoPlus.Global')
$cpd = Get-Value $global 'cpd'
$state = Get-Value $global 'state'
$config = Get-Value $global 'config'
Set-Value (Get-Value $config 'draw') 'SkipBufferedDraw' $true

$runtime = New-Instance (Get-Member2 $cpd 'runtime').FieldType
$definitions = Get-Value $runtime 'Definitions'
Set-Value $definitions 'ChipSize' ([Drawing.Size]::new(32, 32))
$stageSize = New-Instance (Get-Member2 $definitions 'StageSize').FieldType
Set-Value $stageSize 'x' 20
Set-Value $stageSize 'y' 15
Set-Value $stageSize 'bytesize' 1
Set-Value $definitions 'StageSize' $stageSize
Set-Value $cpd 'runtime' $runtime
$project = New-Instance (Get-Member2 $cpd 'project').FieldType
Set-Value $project 'Runtime' $runtime
Set-Value $cpd 'project' $project

$chipsDataType = $assembly.GetType('MasaoPlus.ChipsData')
$chipType = $assembly.GetType('MasaoPlus.ChipData')
function New-ChipsData([string]$character, [int]$size, [Drawing.Point]$pattern) {
    $chip = New-Instance $chipType
    Set-Value $chip 'name' 'test'
    Set-Value $chip 'description' 'test'
    Set-Value $chip 'pattern' $pattern
    if ($size -ne 32) { Set-Value $chip 'size' ([Drawing.Size]::new($size, $size)) }
    $chips = [Array]::CreateInstance($chipType, 1)
    $chips.SetValue($chip, 0)
    $data = New-Instance $chipsDataType
    Set-Value $data 'character' $character
    Set-Value $data 'Chips' $chips
    return , $data
}

$blank = New-ChipsData '.' 32 ([Drawing.Point]::new(0, 0))
$mapchip = [Array]::CreateInstance($chipsDataType, 2)
$mapchip.SetValue($blank, 0)
$mapchip.SetValue((New-ChipsData 'Z' 32 ([Drawing.Point]::new(0, 0))), 1)
Set-Value $cpd 'Mapchip' $mapchip

$layerType = $assembly.GetType('MasaoPlus.LayerObject')
$stage = New-Instance $layerType
for ($y = 0; $y -lt 15; $y++) { $stage.Add('.' * 20) }
Set-Value $cpd 'EditingMap' $stage
$setCell = { param($x, $y, $c) $stage.SetCell($y, $x, $c, $false, 1) }

$source = [Drawing.Bitmap]::new(128, 64)
$graphics = [Drawing.Graphics]::FromImage($source)
$graphics.Clear([Drawing.Color]::Transparent)
$graphics.FillEllipse([Drawing.Brushes]::Red, 0, 0, 32, 32)
$graphics.FillEllipse([Drawing.Brushes]::Blue, 32, 0, 64, 64)
$graphics.Dispose()

$designerType = $assembly.GetType('MasaoPlus.GUIDesigner')
$designer = New-Instance $designerType
Set-Value $designer 'DrawChipOrig' $source
$itemRef = Get-Value $designer 'DrawItemRef'
$itemRef['.'] = $blank
$itemRef['a'] = New-ChipsData 'a' 32 ([Drawing.Point]::new(0, 0))
$itemRef['b'] = New-ChipsData 'b' 64 ([Drawing.Point]::new(32, 0))

function Get-Pixels([Drawing.Bitmap]$bitmap) {
    $stream = [IO.MemoryStream]::new()
    $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Bmp)
    $result = [Convert]::ToBase64String($stream.ToArray())
    $stream.Dispose()
    return $result
}

function Assert-PartialRedraw([string]$name, [scriptblock]$edit) {
    $buffer = Get-Value $designer 'ForeLayerBmp'
    $sentinel = [Drawing.Color]::Lime
    $sx = $buffer.Width - 1
    $sy = $buffer.Height - 1
    $original = $buffer.GetPixel($sx, $sy)
    $buffer.SetPixel($sx, $sy, $sentinel)
    & $edit
    $designer.StageSourceToDrawBuffer()
    if ($buffer.GetPixel($sx, $sy).ToArgb() -ne $sentinel.ToArgb()) { throw "${name}: the whole stage was redrawn." }
    $buffer.SetPixel($sx, $sy, $original)
    $partial = Get-Pixels $buffer
    $designer.InvalidateDrawnSources()
    $designer.StageSourceToDrawBuffer()
    if ($partial -cne (Get-Pixels $buffer)) { throw "${name}: partial redraw differs from full redraw." }
}

try {
    & $setCell 1 1 'a'
    & $setCell 5 5 'b'
    $designer.StageSourceToDrawBuffer()

    Assert-PartialRedraw 'add normal chip' { & $setCell 8 8 'a' }
    Assert-PartialRedraw 'remove normal chip' { & $setCell 8 8 '.' }
    Assert-PartialRedraw 'add large chip' { & $setCell 10 3 'b' }
    Assert-PartialRedraw 'remove large chip' { & $setCell 10 3 '.' }
    # 範囲外を起点とする大きなチップが重なる位置
    Assert-PartialRedraw 'edit under large chip' { & $setCell 6 6 'a' }
    Assert-PartialRedraw 'clear under large chip' { & $setCell 6 6 '.' }
    Assert-PartialRedraw 'multiple cells' { & $setCell 2 2 'b'; & $setCell 3 9 'a'; & $setCell 1 1 '.' }
    Assert-PartialRedraw 'no change' { }
} finally {
    Set-Value $designer 'DrawChipOrig' $null
    $designer.Dispose()
    $source.Dispose()
}

Write-Host 'Dirty region tests passed.'
