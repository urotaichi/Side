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

    # 画面合成は表示範囲だけを処理し、残りは表示される時に合成する。
    $designerType.GetMethod('UpdateForegroundBuffer').Invoke($designer, $null)
    $source2 = Get-Value $designer 'ForeLayerBmp'
    $composed = Get-Value $designer 'ForegroundBuffer'
    Set-Value $designer 'ForegroundBuffer' ([Drawing.Bitmap]::new($source2.Width, $source2.Height, [Drawing.Imaging.PixelFormat]::Format24bppRgb))
    $composed.Dispose()
    $composed = Get-Value $designer 'ForegroundBuffer'
    $stale = Get-Value $designer 'staleBufferRegion'
    $all = [Drawing.Rectangle]::new(0, 0, $composed.Width, $composed.Height)
    $compose = $designerType.GetMethod('ComposeBuffer', $flags)
    function Invoke-Compose([Drawing.Rectangle]$rect) { [void]$compose.Invoke($designer, [object[]]@($rect)) }
    function Reset-Stale { $stale.MakeEmpty(); $stale.Union($all) }
    Reset-Stale
    Invoke-Compose $all
    $expected = Get-Pixels $composed

    $graphics = [Drawing.Graphics]::FromImage($composed)
    $graphics.Clear([Drawing.Color]::Lime)
    $graphics.Dispose()
    Reset-Stale
    Invoke-Compose ([Drawing.Rectangle]::new(37, 41, 200, 150))
    if ($composed.GetPixel($all.Width - 1, $all.Height - 1).ToArgb() -ne [Drawing.Color]::Lime.ToArgb()) { throw 'Composed outside the visible area.' }
    if ($composed.GetPixel(37, 41).ToArgb() -eq [Drawing.Color]::Lime.ToArgb()) { throw 'Visible area was not composed.' }
    Invoke-Compose ([Drawing.Rectangle]::new(150, 100, 300, 250))
    Invoke-Compose $all
    if ($expected -cne (Get-Pixels $composed)) { throw 'Incremental composition differs from full composition.' }

    # スクロール位置を指定して実際のOnPaintを呼び、2つの転送方式が一致することを確認する。
    Set-Value $state '_Background' ([Drawing.Color]::White)
    $draw = Get-Value $config 'draw'
    Set-Value $draw 'UseBufferingDraw' $true
    Set-Value $draw 'DrawGrid' $false
    Set-Value $draw 'ZoomIndex' ([double]1)
    $mapPoint = $state.GetType().GetField('MapPoint', $flags)
    $designer.Size = [Drawing.Size]::new(300, 200)
    $onPaint = $designerType.GetMethod('OnPaint', $flags)
    function Get-Painted([bool]$memory, [Drawing.Point]$scroll) {
        Set-Value $draw 'UseBufferingMemoryDraw' $memory
        $mapPoint.SetValue($state, $scroll)
        $target = [Drawing.Bitmap]::new(300, 200, [Drawing.Imaging.PixelFormat]::Format32bppRgb)
        $g = [Drawing.Graphics]::FromImage($target)
        $paint = [Windows.Forms.PaintEventArgs]::new($g, [Drawing.Rectangle]::new(0, 0, 300, 200))
        [void]$onPaint.Invoke($designer, [object[]]@($paint))
        $g.Dispose()
        $result = Get-Pixels $target
        $target.Dispose()
        return $result
    }
    foreach ($scroll in [Drawing.Point]::new(0, 0), [Drawing.Point]::new(131, 87), [Drawing.Point]::new(340, 280)) {
        if ((Get-Painted $false $scroll) -cne (Get-Painted $true $scroll)) { throw "Memory draw differs at $scroll." }
    }
} finally {
    Set-Value $designer 'DrawChipOrig' $null
    $designer.Dispose()
    $source.Dispose()
}

Write-Host 'Dirty region tests passed.'
