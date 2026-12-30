param(
    [string]$AssemblyPath = "$PSScriptRoot\..\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$layerType = $assembly.GetType('MasaoPlus.LayerObject')
$historyType = $assembly.GetType('MasaoPlus.StageHistory')

function New-Layer([string[]]$rows) {
    $layer = [Activator]::CreateInstance($layerType)
    foreach ($row in $rows) { $layer.Add($row) }
    return , $layer
}
function Assert-Rows($layer, [string]$expected, [string]$name) {
    $actual = $layer.Strings -join '/'
    if ($actual -cne $expected) { throw "${name}: expected '$expected' but was '$actual'." }
}

$history = [Activator]::CreateInstance($historyType, @(3))
$stage = New-Layer '....', '....'
if (-not $history.Add($stage, $false, 1) -or $history.Count -ne 1 -or $history.Position -ne 0) { throw 'Initial state was not recorded.' }
if ($history.Add($stage, $false, 1) -or $history.Count -ne 1) { throw 'An unchanged stage must not be recorded.' }
if ($null -ne $history.Undo() -or $null -ne $history.Redo()) { throw 'There is nothing to move to.' }

$stage.SetCell(0, 0, 'a', $false, 1)
$stage.SetCell(0, 3, 'b', $false, 1)
$stage.SetCell(1, 2, 'c', $false, 1)
$null = $history.Add($stage, $false, 1)

$stage = $history.Undo()
Assert-Rows $stage '..../....' 'undo'
$stage = $history.Redo()
Assert-Rows $stage 'a..b/..c.' 'redo'

# 返した状態を編集しても履歴は変わらない
$stage.SetCell(1, 0, 'x', $false, 1)
Assert-Rows ($history.Undo()) '..../....' 'undo after external edit'
$stage = $history.Redo()
Assert-Rows $stage 'a..b/..c.' 'redo after external edit'

# 変更なしの保存ではやり直し履歴を残し、変更ありでは破棄する
$stage = $history.Undo()
$null = $history.Add($stage, $false, 1)
if ($history.Count -ne 2) { throw 'A no-op discarded the redo history.' }
$stage.SetCell(0, 1, 'd', $false, 1)
$null = $history.Add($stage, $false, 1)
if ($history.Count -ne 2 -or $null -ne $history.Redo()) { throw 'The redo history was not discarded.' }

# 行数が変わる場合
$stage.Add('eeee')
$null = $history.Add($stage, $false, 1)
Assert-Rows ($history.Undo()) '.d../....' 'undo resize'
Assert-Rows ($history.Redo()) '.d../..../eeee' 'redo resize'

# 上限を超えた古い手順は削除する
$history.Clear()
if ($history.Count -ne 0 -or $history.Position -ne 0) { throw 'History was not cleared.' }
$stage = New-Layer '00'
$null = $history.Add($stage, $false, 2)
foreach ($value in '11', '22', '33', '44', '55') {
    $stage.SetCell(0, 0, $value, $false, 2)
    $null = $history.Add($stage, $false, 2)
}
if ($history.Position -ne 3 -or $history.Count -ne 4) { throw 'The undo limit was not applied.' }
while ($history.Position -gt 0) { $stage = $history.Undo() }
Assert-Rows $stage '22' 'oldest state'

# 3rdマップデータ形式
$history.Clear()
$stage = [Activator]::CreateInstance($layerType)
$stage.Configure($true, 1)
$stage.Add('aa,b')
$null = $history.Add($stage, $true, 1)
$stage.SetCell(0, 1, 'long', $true, 1)
$null = $history.Add($stage, $true, 1)
Assert-Rows ($history.Undo()) 'aa,b' 'undo 3rd map data'
Assert-Rows ($history.Redo()) 'aa,long' 'redo 3rd map data'

# レイヤーごとの空チップと幅を維持して消去し、他レイヤーを含む操作を一度に戻す。
$fill = $layerType.GetMethod('Fill', [Reflection.BindingFlags]'Instance,NonPublic')
function Fill-Layer($layer, [string]$empty, [bool]$third, [int]$width) {
    return $fill.Invoke($layer, [object[]]@($empty, $third, $width))
}
$history.Clear()
$stage = New-Layer 'aabb', 'ccdd'
$background = New-Layer '1122', '3300'
$secondBackground = New-Layer 'ZZYY'
$stage.Configure($false, 2)
$background.Configure($false, 2)
$secondBackground.Configure($false, 2)
$null = $history.Add($stage, $false, 2)
$before = [Array]::CreateInstance($layerType, 2)
$targets = [Array]::CreateInstance($layerType, 2)
$targets[0] = $background; $targets[1] = $secondBackground
$before[0] = $background.Clone(); $before[1] = $secondBackground.Clone()
if (!(Fill-Layer $stage '..' $false 2) -or !(Fill-Layer $background '00' $false 2) -or !(Fill-Layer $secondBackground '00' $false 2)) {
    throw 'Expected each layer to change.'
}
if (!$history.AddWithLayers($stage, $false, 2, $targets, $before)) { throw 'Clear all was not recorded.' }
Assert-Rows $stage '..../....' 'cleared stage'
Assert-Rows $background '0000/0000' 'cleared background'
Assert-Rows $secondBackground '0000' 'cleared second background'
$stage = $history.Undo()
Assert-Rows $stage 'aabb/ccdd' 'undo clear stage'
Assert-Rows $background '1122/3300' 'undo clear background'
Assert-Rows $secondBackground 'ZZYY' 'undo clear second background'
$stage = $history.Redo()
Assert-Rows $stage '..../....' 'redo clear stage'
Assert-Rows $background '0000/0000' 'redo clear background'
if (Fill-Layer $stage '..' $false 2) { throw 'An already empty layer was reported as changed.' }

# 編集中のレイヤーに変更がなくても、他レイヤーの消去は履歴に残す。
$background.SetCell(0, 0, '77', $false, 2)
$before[0] = $background.Clone()
$targets = [Array]::CreateInstance($layerType, 1)
$targets[0] = $background
$oneBefore = [Array]::CreateInstance($layerType, 1)
$oneBefore[0] = $before[0]
$null = Fill-Layer $background '00' $false 2
if (!$history.AddWithLayers($stage, $false, 2, $targets, $oneBefore)) { throw 'Other-layer-only clear was not recorded.' }
$stage = $history.Undo()
Assert-Rows $background '7700/0000' 'undo other-layer-only clear'
$stage = $history.Redo()
Assert-Rows $background '0000/0000' 'redo other-layer-only clear'

$third = New-Layer '123,custom,0', 'other,99,1'
$third.Configure($true, 1)
if (!(Fill-Layer $third '0' $true 1)) { throw 'Third-format clear was not recorded.' }
Assert-Rows $third '0,0,0/0,0,0' 'third-format clear'

Write-Host 'Stage history tests passed.'
