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

Write-Host 'Stage history tests passed.'
