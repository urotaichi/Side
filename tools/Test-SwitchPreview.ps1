param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$renderer = $assembly.GetType('MasaoPlus.ChipRenderer')
$chipType = $assembly.GetType('MasaoPlus.ChipData')
$chipsType = $assembly.GetType('MasaoPlus.ChipsData')
$flags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
function New-Object2([type]$type) { return , [Activator]::CreateInstance($type, $true) }
function Get-Field($target, $name) {
    $type = if ($target -is [type]) { $target } else { $target.GetType() }
    $type.GetField($name, $flags)
}
function Get-Value($target, $name) {
    (Get-Field $target $name).GetValue($(if ($target -is [type]) { $null } else { $target }))
}
function Set-Value($target, $name, $value) {
    (Get-Field $target $name).SetValue($(if ($target -is [type]) { $null } else { $target }), $value)
}
function New-Chip([int]$number, [bool]$classic = $false) {
    $chip = New-Object2 $chipType
    $chip.value = "$number"
    $chip.pattern = [Drawing.Point]::new(192, 0)
    $chips = New-Object2 $chipsType
    if ($classic) { $chips.relation = 'Fire1' } else { $chips.code = "$(1000 + $number)" }
    return @($chip, $chips)
}

foreach ($number in 191, 192, 211, 212, 217, 218) {
    $chip, $chips = New-Chip $number ($number % 2 -eq 0)
    foreach ($on in $false, $true) {
        $result = $renderer::GetSwitchPreview($chip, $chips, $on)
        $x = if ($on) { 64 } else { 32 }
        if ($result.pattern -ne [Drawing.Point]::new($x, 32) -or $result.previewHidden) {
            throw "Switch $number state $on is incorrect."
        }
    }
}
foreach ($number in 193, 194, 197, 198, 199, 200, 201, 202, 203, 204, 235, 236, 256, 257) {
    $chip, $chips = New-Chip $number
    foreach ($on in $false, $true) {
        $result = $renderer::GetSwitchPreview($chip, $chips, $on)
        $disappears = $number -in 193, 197, 199, 201, 203, 235, 256
        if ($result.previewHidden -ne ($on -eq $disappears)) { throw "Visibility $number state $on is incorrect." }
        if ($number -in 201, 202, 203, 204 -and $result.pattern -ne [Drawing.Point]::new(0, 384)) {
            throw "Barrier $number uses the wrong pattern."
        }
    }
}
foreach ($number in 195, 196) {
    $chip, $chips = New-Chip $number
    foreach ($on in $false, $true) {
        $result = $renderer::GetSwitchPreview($chip, $chips, $on)
        $expected = if ($on -eq ($number -eq 195)) { [Drawing.Point]::new(96, 64) } else { [Drawing.Point]::new(160, 0) }
        if ($result.pattern -ne $expected) { throw "Spike $number state $on is incorrect." }
    }
    foreach ($number in 219..234) {
        $chip, $chips = New-Chip $number
        $result = $renderer::GetSwitchPreview($chip, $chips, $true)
        $expected = if ($number -in 219, 225, 227, 229) { '左から' }
            elseif ($number -in 220, 226, 228, 230) { '右から' }
            elseif ($number -in 221, 222, 233, 234) { '上から' }
            else { '下から' }
        if ($result.description -ne $expected) { throw "Fire bar $number endpoint is incorrect." }
    }
    foreach ($number in 237..244) {
        $chip, $chips = New-Chip $number
        $result = $renderer::GetSwitchPreview($chip, $chips, $true)
        $expected = if ($number -in 237, 239, 242) { 'ＯＮで右' }
            elseif ($number -in 238, 240, 244) { 'ＯＮで左' }
            else { 'ＯＮで上から' }
        if ($result.description -ne $expected) { throw "Moving T $number endpoint is incorrect." }
    }
}
$chip, $chips = New-Chip 191
$chips.code = '9999'
if ($renderer::GetSwitchPreview($chip, $chips, $true).pattern -ne $chip.pattern) { throw 'Unrelated chip changed.' }

$offsets = @{
    205 = [Drawing.Point]::new(0, -128)
    206 = [Drawing.Point]::new(0, 128)
    207 = [Drawing.Point]::new(128, 0)
    208 = [Drawing.Point]::new(-128, 0)
    209 = [Drawing.Point]::new(0, -192)
    210 = [Drawing.Point]::new(192, 0)
}
foreach ($number in 205..210) {
    foreach ($classic in $false, $true) {
        $chip, $chips = New-Chip $number $classic
        if ($renderer::GetSwitchPreview($chip, $chips, $false).previewOffset -ne [Drawing.Point]::Empty -or
            $renderer::GetSwitchPreview($chip, $chips, $true).previewOffset -ne $offsets[$number]) {
            throw "Moving platform $number, classic=$classic has an incorrect endpoint."
        }
    }
}

$global = $assembly.GetType('MasaoPlus.Global')
$cpd = Get-Value $global 'cpd'
$state = Get-Value $global 'state'
$config = Get-Value $global 'config'
Set-Value (Get-Value $config 'draw') 'ExtendDraw' $false
$runtime = New-Object2 (Get-Field $cpd 'runtime').FieldType
$definitions = Get-Value $runtime 'Definitions'
Set-Value $definitions 'Package' 'CanvasMasao.js'
Set-Value $definitions 'ChipSize' ([Drawing.Size]::new(32, 32))
$stageSize = New-Object2 (Get-Field $definitions 'StageSize').FieldType
Set-Value $stageSize 'x' 16
Set-Value $stageSize 'y' 12
Set-Value $stageSize 'bytesize' 1
Set-Value $definitions 'StageSize' $stageSize
Set-Value $cpd 'runtime' $runtime
$project = New-Object2 (Get-Field $cpd 'project').FieldType
Set-Value $project 'Runtime' $runtime
Set-Value $cpd 'project' $project

function New-MapChip($character, $number, $pattern) {
    $chip = New-Object2 $chipType
    $chip.value = "$number"
    $chip.name = 'test'
    $chip.description = 'test'
    $chip.pattern = $pattern
    $chips = New-Object2 $chipsType
    $chips.character = $character
    if ($number) { $chips.relation = 'Fire1' }
    $chips.Chips = [Array]::CreateInstance($chipType, 1)
    $chips.Chips.SetValue($chip, 0)
    return $chips
}
$blank = New-MapChip '.' 0 ([Drawing.Point]::new(0, 0))
$switch = New-MapChip 'S' 191 ([Drawing.Point]::new(32, 32))
$block = New-MapChip 'B' 198 ([Drawing.Point]::new(192, 0))
$block.relation = 'Fire2'
$blockChip = $block.Chips[0]
$blockChip.repeat_x = 4
$block.Chips.SetValue($blockChip, 0)
$mapchip = [Array]::CreateInstance($chipsType, 2)
$mapchip.SetValue($blank, 0)
$mapchip.SetValue((New-MapChip 'A' 0 ([Drawing.Point]::new(0, 0))), 1)
Set-Value $cpd 'Mapchip' $mapchip
(Get-Value $state 'ChipRegister')['Fire1'] = '191'
(Get-Value $state 'ChipRegister')['Fire2'] = '198'
$stage = New-Object2 ($assembly.GetType('MasaoPlus.LayerObject'))
$stage.Add('SB..............')
for ($y = 1; $y -lt 12; $y++) { $stage.Add('.' * 16) }
Set-Value $cpd 'EditingMap' $stage
$bitmap = [Drawing.Bitmap]::new(320, 704)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$graphics.FillRectangle([Drawing.Brushes]::Red, 32, 32, 32, 32)
$graphics.FillRectangle([Drawing.Brushes]::Lime, 64, 32, 32, 32)
$graphics.FillRectangle([Drawing.Brushes]::Blue, 192, 0, 32, 32)
$graphics.FillRectangle([Drawing.Brushes]::Orange, 0, 608, 96, 32)
$graphics.Dispose()
$designer = New-Object2 ($assembly.GetType('MasaoPlus.GUIDesigner'))
$designer.DrawChipOrig = $bitmap
$designer.DrawItemRef['.'] = $blank
$designer.DrawItemRef['S'] = $switch
$designer.DrawItemRef['B'] = $block
try {
    $designer.UpdateForegroundBuffer()
    $buffer = Get-Value $designer 'ForeLayerBmp'
    if ($designer.SwitchPreviewOn -or $buffer.GetPixel(16, 16).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
        throw 'Initial OFF rendering is incorrect.'
    }
    if ($buffer.GetPixel(48, 16).A -ne 0) { throw 'Initially inactive block is visible.' }
    $designer.SetSwitchPreview($true)
    if ($buffer.GetPixel(16, 16).ToArgb() -ne [Drawing.Color]::Lime.ToArgb()) { throw 'ON did not redraw the switch.' }
    if ($buffer.GetPixel(80, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) { throw 'ON did not redraw repeated blocks.' }
    $designer.SetSwitchPreview($false)
    if ($buffer.GetPixel(16, 16).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) { throw 'OFF did not restore the switch.' }
    if ($buffer.GetPixel(80, 16).A -ne 0) { throw 'OFF did not hide repeated blocks.' }
    if ($stage.GetCell(0, 0, $false, 1) -ne 'S' -or $stage.GetCell(0, 1, $false, 1) -ne 'B') { throw 'Preview changed stage data.' }
    $menu = Get-Value $designer 'CursorContextMenu'
    $item = $menu.Items | Where-Object { $_.Text -eq '仕掛けのスイッチをONで表示' }
    $opening = [Windows.Forms.ToolStripDropDown].GetMethod('OnOpening', $flags)
    [void]$opening.Invoke($menu, [object[]]@([ComponentModel.CancelEventArgs]::new()))
    if (-not $item.Available -or $item.Checked) { throw 'Context menu does not reflect OFF.' }
    $item.PerformClick()
    [void]$opening.Invoke($menu, [object[]]@([ComponentModel.CancelEventArgs]::new()))
    if (-not $item.Checked -or -not $designer.SwitchPreviewOn) { throw 'Context menu did not turn the preview ON.' }
    Set-Value $definitions 'Package' 'CanvasMasao_v28.js'
    [void]$opening.Invoke($menu, [object[]]@([ComponentModel.CancelEventArgs]::new()))
    if ($designer.SupportsSwitchPreview -or $item.Available) { throw 'Version 2.8 unexpectedly supports the FX preview.' }

    Set-Value $definitions 'Package' 'CanvasMasao.js'
    Set-Value $cpd 'runtime' $null
    $window = New-Object2 ($assembly.GetType('MasaoPlus.MainWindow'))
    try {
        Set-Value $cpd 'runtime' $runtime
        $mainDesigner = $window.MainDesigner
        $mainDesigner.DrawChipOrig = $bitmap
        $mainDesigner.DrawItemRef['.'] = $blank
        $mainDesigner.DrawItemRef['S'] = $switch
        $mainDesigner.DrawItemRef['B'] = $block
        $updateButton = $window.GetType().GetMethod('UpdateSwitchPreviewButton', $flags)
        [void]$updateButton.Invoke($window, $null)
        $button = Get-Value $window 'switchPreviewButton'
        $toolbar = Get-Value $window 'GuiEditorTool'
        $traceButton = $toolbar.Items['PlaytestTraceButton']
        $toolMenu = Get-Value $window 'GMTool'
        $traceMenu = $toolMenu.DropDownItems | Where-Object { $_.Text -eq 'テストプレイの軌跡を表示' }
        $switchMenu = $toolMenu.DropDownItems | Where-Object { $_.Text -eq '仕掛けのスイッチをONで表示' }
        if ($toolMenu.DropDownItems.IndexOf($traceMenu) + 1 -ne $toolMenu.DropDownItems.IndexOf($switchMenu) -or
            ($toolMenu.DropDownItems | Where-Object { $_.Text -eq 'テストプレイの軌跡を消去' })) {
            throw 'The trace menu must be directly above the switch menu, without a separate clear command.'
        }
        $traceVisible = $mainDesigner.GetType().GetProperty('ShowPlaytestTrace', $flags)
        if ($null -eq $traceButton -or $toolbar.Items.IndexOf($traceButton) + 1 -ne $toolbar.Items.IndexOf($button) -or
            -not $traceButton.Checked -or -not $traceMenu.Checked -or -not $traceVisible.GetValue($mainDesigner)) {
            throw 'The trace button did not initialize to ON immediately left of the switch button.'
        }
        $zoomImage = (Get-Value $window 'StageZoom').Image
        $different = $false
        for ($y = 0; $y -lt $traceButton.Image.Height -and -not $different; $y++) {
            for ($x = 0; $x -lt $traceButton.Image.Width; $x++) {
                if ($traceButton.Image.GetPixel($x, $y).ToArgb() -ne $zoomImage.GetPixel($x, $y).ToArgb()) {
                    $different = $true
                    break
                }
            }
        }
        if (-not $different) { throw 'The trace and zoom buttons use the same icon.' }
        $traceButton.PerformClick()
        if ($traceButton.Checked -or $traceMenu.Checked -or $traceVisible.GetValue($mainDesigner)) {
            throw 'The trace button did not hide the trace and update the menu.'
        }
        $traceMenu.PerformClick()
        if (-not $traceButton.Checked -or -not $traceMenu.Checked -or -not $traceVisible.GetValue($mainDesigner)) {
            throw 'The trace menu did not show the trace and update the button.'
        }
        $trace = $assembly.GetType('MasaoPlus.PlaytestTrace')
        $traceAdd = $trace.GetMethod('Add', $flags)
        $traceClear = $trace.GetMethod('Clear', $flags)
        $traceClear.Invoke($null, @())
        foreach ($json in @(
            '{"type":"side-playtest-trace","kind":"start","stage":1,"x":10,"y":20}',
            '{"type":"side-playtest-trace","kind":"point","stage":1,"x":50,"y":20}',
            '{"type":"side-playtest-trace","kind":"start","stage":2,"x":10,"y":50}',
            '{"type":"side-playtest-trace","kind":"point","stage":2,"x":50,"y":50}'
        )) {
            $document = [System.Text.Json.JsonDocument]::Parse($json)
            try { $traceAdd.Invoke($null, @($document.RootElement)) }
            finally { $document.Dispose() }
        }
        $traceImage = [Drawing.Bitmap]::new(1024, 1024)
        $traceGraphics = [Drawing.Graphics]::FromImage($traceImage)
        try {
            $drawTrace = $mainDesigner.GetType().GetMethod('DrawPlaytestTrace', $flags)
            $scale = $mainDesigner.DeviceDpi / 96.0
            foreach ($stageIndex in 0, 1) {
                Set-Value $state 'EdittingStage' $stageIndex
                $traceGraphics.Clear([Drawing.Color]::White)
                $drawTrace.Invoke($mainDesigner, @($traceGraphics))
                $first = $traceImage.GetPixel([int](30 * $scale), [int](20 * $scale))
                $second = $traceImage.GetPixel([int](30 * $scale), [int](50 * $scale))
                if (($first.ToArgb() -eq [Drawing.Color]::White.ToArgb()) -ne ($stageIndex -eq 1) -or
                    ($second.ToArgb() -eq [Drawing.Color]::White.ToArgb()) -ne ($stageIndex -eq 0)) {
                    throw "Trace rendering did not isolate stage $($stageIndex + 1)."
                }
            }
            $traceClear.Invoke($null, @())
            foreach ($json in @(
                '{"type":"side-playtest-trace","kind":"start","stage":1,"x":10,"y":30}',
                '{"type":"side-playtest-trace","kind":"point","stage":1,"x":60,"y":30}',
                '{"type":"side-playtest-trace","kind":"death","stage":1,"x":90,"y":70}',
                '{"type":"side-playtest-trace","kind":"stuck","stage":1,"x":130,"y":70}'
            )) {
                $document = [System.Text.Json.JsonDocument]::Parse($json)
                try { $traceAdd.Invoke($null, @($document.RootElement)) }
                finally { $document.Dispose() }
            }
            Set-Value $state 'EdittingStage' 0
            foreach ($background in @([Drawing.Color]::White, [Drawing.Color]::Black, [Drawing.Color]::DeepSkyBlue, [Drawing.Color]::Red, [Drawing.Color]::Orange)) {
                $traceGraphics.Clear($background)
                $drawTrace.Invoke($mainDesigner, @($traceGraphics))
                foreach ($area in @(
                    @{ X = 35; Y = 30; Radius = 9; Color = [Drawing.Color]::DeepSkyBlue },
                    @{ X = 90; Y = 70; Radius = 9; Color = [Drawing.Color]::Red },
                    @{ X = 130; Y = 70; Radius = 9; Color = [Drawing.Color]::Orange }
                )) {
                    $colors = [Collections.Generic.HashSet[int]]::new()
                    $cx = [int]($area.X * $scale)
                    $cy = [int]($area.Y * $scale)
                    $r = [int][Math]::Ceiling($area.Radius * $scale)
                    for ($y = $cy - $r; $y -le $cy + $r; $y++) {
                        for ($x = $cx - $r; $x -le $cx + $r; $x++) {
                            [void]$colors.Add($traceImage.GetPixel($x, $y).ToArgb())
                        }
                    }
                    if (-not $colors.Contains([Drawing.Color]::White.ToArgb()) -or
                        -not $colors.Contains($area.Color.ToArgb()) -or
                        ($background.ToArgb() -ne [Drawing.Color]::Black.ToArgb() -and
                         $colors.Contains([Drawing.Color]::Black.ToArgb()))) {
                        throw "Trace element at $($area.X),$($area.Y) has an incorrect color or border on $background."
                    }
                }
            }
        }
        finally {
            $traceGraphics.Dispose()
            $traceImage.Dispose()
            $traceClear.Invoke($null, @())
            Set-Value $state 'EdittingStage' 0
        }
        Set-Value $definitions 'Package' 'CanvasMasao_v28.js'
        [void]$updateButton.Invoke($window, $null)
        if (-not $traceButton.Available -or $button.Available) { throw 'The trace button is unavailable for version 2.8.' }
        Set-Value $definitions 'Package' 'CanvasMasao.js'
        [void]$updateButton.Invoke($window, $null)
        if ($button.DisplayStyle -ne [Windows.Forms.ToolStripItemDisplayStyle]::Image) {
            throw 'The switch preview button should display only its icon.'
        }
        if (-not $button.Available -or $button.Checked -or $button.Text -ne 'SW OFF') {
            throw 'The FX toolbar button did not initialize to OFF.'
        }
        $button.PerformClick()
        if (-not $mainDesigner.SwitchPreviewOn -or -not $button.Checked -or $button.Text -ne 'SW ON') {
            throw 'The toolbar button did not turn the preview ON.'
        }
        $mainMenu = Get-Value $window 'GMTool'
        $mainItem = $mainMenu.DropDownItems | Where-Object { $_.Text -eq '仕掛けのスイッチをONで表示' }
        $mainItem.PerformClick()
        if ($mainDesigner.SwitchPreviewOn -or $button.Checked -or $button.Text -ne 'SW OFF') {
            throw 'The toolbar button did not follow the main menu.'
        }
        $context = Get-Value $mainDesigner 'CursorContextMenu'
        $contextItem = $context.Items | Where-Object { $_.Text -eq '仕掛けのスイッチをONで表示' }
        $contextItem.PerformClick()
        if (-not $button.Checked -or $button.Text -ne 'SW ON') {
            throw 'The toolbar button did not follow the context menu.'
        }
        $platform = New-MapChip 'P' 205 ([Drawing.Point]::new(0, 608))
        $platform.relation = 'VMovFloor'
        $platformChip = $platform.Chips[0]
        $platformChip.size = [Drawing.Size]::new(96, 32)
        $platformChip.xdraw = [Drawing.Point]::new(320, 352)
        $platform.Chips.SetValue($platformChip, 0)
        $mainDesigner.DrawItemRef['P'] = $platform
        (Get-Value $state 'ChipRegister')['VMovFloor'] = '205'
        $stage.SetCell(6, 6, 'P', $false, 1)
        $extension = [Drawing.Bitmap]::new(448, 384)
        $extensionGraphics = [Drawing.Graphics]::FromImage($extension)
        $extensionGraphics.FillRectangle([Drawing.Brushes]::Magenta, 320, 352, 32, 32)
        $extensionGraphics.Dispose()
        $mainDesigner.DrawExOrig = $extension
        Set-Value (Get-Value $config 'draw') 'ExtendDraw' $true
        Set-Value (Get-Value $config 'draw') 'SkipBufferedDraw' $true
        $mainDesigner.UpdateForegroundBuffer()
        $platformBuffer = Get-Value $mainDesigner 'ForeLayerBmp'
        if ($platformBuffer.GetPixel(240, 80).ToArgb() -ne [Drawing.Color]::Orange.ToArgb() -or
            $platformBuffer.GetPixel(240, 208).A -ne 0 -or
            $platformBuffer.GetPixel(208, 208).ToArgb() -ne [Drawing.Color]::Magenta.ToArgb()) {
            throw 'The ON platform endpoint or original-position marker is incorrect.'
        }
        $stage.SetCell(6, 6, '.', $false, 1)
        $mainDesigner.StageSourceToDrawBuffer()
        if ($platformBuffer.GetPixel(240, 80).A -ne 0) { throw 'Partial redraw left a stale moving platform.' }
        $stage.SetCell(6, 6, 'P', $false, 1)
        $mainDesigner.StageSourceToDrawBuffer()
        if ($platformBuffer.GetPixel(240, 80).ToArgb() -ne [Drawing.Color]::Orange.ToArgb()) { throw 'Partial redraw missed the moving platform.' }
        $mainDesigner.SetSwitchPreview($false)
        if ($platformBuffer.GetPixel(240, 80).A -ne 0 -or
            $platformBuffer.GetPixel(240, 208).ToArgb() -ne [Drawing.Color]::Orange.ToArgb()) {
            throw 'OFF did not restore the moving platform.'
        }
        foreach ($number in 205..210) {
            $platformChip.value = "$number"
            $platform.Chips.SetValue($platformChip, 0)
            $mainDesigner.DrawItemRef['P'] = $platform
            (Get-Value $state 'ChipRegister')['VMovFloor'] = "$number"
            $mainDesigner.ClearChipResolveCache()
            $mainDesigner.SetSwitchPreview($true)
            $offset = $offsets[$number]
            if ($platformBuffer.GetPixel(240 + $offset.X, 208 + $offset.Y).ToArgb() -ne [Drawing.Color]::Orange.ToArgb() -or
                $platformBuffer.GetPixel(240, 208).A -ne 0) {
                throw "Platform $number was not drawn at its ON endpoint."
            }
            $mainDesigner.SetSwitchPreview($false)
            if ($platformBuffer.GetPixel(240, 208).ToArgb() -ne [Drawing.Color]::Orange.ToArgb() -or
                $platformBuffer.GetPixel(240 + $offset.X, 208 + $offset.Y).A -ne 0) {
                throw "Platform $number was not restored to its OFF position."
            }
        }
        Set-Value (Get-Value $config 'draw') 'ExtendDraw' $false
        $mainDesigner.DrawExOrig = $null
        $extension.Dispose()
        Set-Value $state 'MapEditMode' $true
        [void]$updateButton.Invoke($window, $null)
        if ($button.Available) { throw 'The button is visible in world-map mode.' }
        Set-Value $state 'MapEditMode' $false
        Set-Value $definitions 'Package' 'CanvasMasao_v28.js'
        [void]$updateButton.Invoke($window, $null)
        if ($button.Available) { throw 'The button is visible for version 2.8.' }
    } finally { $window.Dispose() }
} finally {
    $designer.Dispose()
    $bitmap.Dispose()
}
Write-Host 'Switch preview tests passed.'
