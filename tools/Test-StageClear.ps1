param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$global = $assembly.GetType('MasaoPlus.Global')
$cpd = $global.GetField('cpd').GetValue($null)
$state = $global.GetField('state').GetValue($null)
$project = $assembly.GetType('MasaoPlus.Project')::ParseXML((Resolve-Path "$PSScriptRoot\..\projects\sample\game55.spj"))
$chips = $assembly.GetType('MasaoPlus.ChipDataClass')::ParseXML((Resolve-Path "$PSScriptRoot\..\projects\sample\chipresolv.sdx"))
$layerType = $assembly.GetType('MasaoPlus.LayerObject')
$historyType = $assembly.GetType('MasaoPlus.StageHistory')
$clear = $assembly.GetType('MasaoPlus.GUIDesigner').GetMethod('ClearStageData', [Reflection.BindingFlags]'Static,NonPublic')
$cpd.project = $project
$cpd.runtime = $project.Runtime
$cpd.Mapchip = $chips.Mapchip
$cpd.Layerchip = $chips.Layerchip
$cpd.Worldchip = $chips.WorldChip
$state.EdittingStage = 0
$state.EdittingLayerIndex = 0

function New-Layer([string]$row, [bool]$third, [int]$width) {
    $layer = [Activator]::CreateInstance($layerType)
    $layer.Configure($third, $width)
    $layer.Add($row)
    return , $layer
}
function Assert-Row($layer, [string]$expected, [string]$name) {
    if ($layer[0] -cne $expected) { throw "$name`: expected '$expected', got '$($layer[0])'." }
}
function New-History($active) {
    $history = [Activator]::CreateInstance($historyType, @(10))
    $null = $history.Add($active, $state.Use3rdMapDataCurrently, $state.GetCByte)
    return $history
}
function Clear-Data($history, [bool]$all) {
    return $clear.Invoke($null, [object[]]@($history, $all))
}

$project.Use3rdMapData = $false
$state.MapEditMode = $false
$stageEmpty = $cpd.Mapchip[0].character.Substring(0, 1)
$layerEmpty = $cpd.Layerchip[0].character.Substring(0, 2)
$project.StageData = New-Layer 'xyz' $false 1
$project.LayerData.Clear()
$project.LayerData.Add((New-Layer '112233' $false 2))
$project.LayerData.Add((New-Layer '445566' $false 2))
$cpd.EditingMap = $project.StageData
$cpd.EditingLayer = $project.LayerData[0]
$state.EditingForeground = $false
$history = New-History $cpd.EditingLayer
if (!(Clear-Data $history $false)) { throw 'Current background was not cleared.' }
Assert-Row $cpd.EditingMap 'xyz' 'current layer preserves foreground'
Assert-Row $project.LayerData[0] ($layerEmpty * 3) 'current background'
Assert-Row $project.LayerData[1] '445566' 'current layer preserves other background'
Assert-Row ($history.Undo()) '112233' 'undo current background'

$project.LayerData[0] = New-Layer '112233' $false 2
$cpd.EditingLayer = $project.LayerData[0]
$state.EditingForeground = $true
$history = New-History $cpd.EditingMap
if (!(Clear-Data $history $true)) { throw 'All layers were not cleared.' }
Assert-Row $cpd.EditingMap ($stageEmpty * 3) 'all foreground'
Assert-Row $project.LayerData[0] ($layerEmpty * 3) 'all background'
Assert-Row $project.LayerData[1] ($layerEmpty * 3) 'all second background'
Assert-Row ($history.Undo()) 'xyz' 'undo all foreground'
Assert-Row $project.LayerData[0] '112233' 'undo all background'
Assert-Row $project.LayerData[1] '445566' 'undo all second background'
Assert-Row ($history.Redo()) ($stageEmpty * 3) 'redo all foreground'
Assert-Row $project.LayerData[1] ($layerEmpty * 3) 'redo all second background'

$project.StageData = New-Layer 'uvw' $false 1
$project.LayerData[0] = New-Layer '112233' $false 2
$project.LayerData[1] = New-Layer '445566' $false 2
$cpd.EditingMap = $project.StageData
$cpd.EditingLayer = $project.LayerData[0]
$state.EditingForeground = $false
$history = New-History $cpd.EditingLayer
if (!(Clear-Data $history $true)) { throw 'All layers from a background were not cleared.' }
Assert-Row $cpd.EditingMap ($stageEmpty * 3) 'background active clears foreground'
Assert-Row ($history.Undo()) '112233' 'undo all active background'
Assert-Row $cpd.EditingMap 'uvw' 'undo all foreground from background'
Assert-Row $project.LayerData[1] '445566' 'undo all other background'
Assert-Row ($history.Redo()) ($layerEmpty * 3) 'redo all active background'
Assert-Row $cpd.EditingMap ($stageEmpty * 3) 'redo all foreground from background'
if (Clear-Data $history $true) { throw 'An already empty stage created a history entry.' }

$project.Use3rdMapData = $true
$project.StageData = New-Layer 'custom,1,7' $true 1
$project.LayerData[0] = New-Layer '4,5,6' $true 1
$project.LayerData[1] = New-Layer '8,9,10' $true 1
$cpd.EditingMap = $project.StageData
$cpd.EditingLayer = $project.LayerData[0]
$state.EditingForeground = $true
$history = New-History $cpd.EditingMap
if (!(Clear-Data $history $true)) { throw 'Third-format layers were not cleared.' }
Assert-Row $cpd.EditingMap (($cpd.Mapchip[0].code, $cpd.Mapchip[0].code, $cpd.Mapchip[0].code) -join ',') 'third foreground'
Assert-Row $project.LayerData[1] (($cpd.Layerchip[0].code, $cpd.Layerchip[0].code, $cpd.Layerchip[0].code) -join ',') 'third background'
Assert-Row ($history.Undo()) 'custom,1,7' 'undo third foreground'
Assert-Row $project.LayerData[1] '8,9,10' 'undo third background'

$state.MapEditMode = $true
$state.EdittingStage = 4
$project.MapData = New-Layer 'abc' $false 1
$cpd.EditingMap = $project.MapData
$history = New-History $cpd.EditingMap
if (!(Clear-Data $history $true)) { throw 'World map was not cleared.' }
Assert-Row $cpd.EditingMap ($cpd.Worldchip[0].character.Substring(0, 1) * 3) 'world map'
Assert-Row ($history.Undo()) 'abc' 'undo world map'

Write-Host 'Stage clear tests passed.'
