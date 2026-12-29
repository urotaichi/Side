param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$projectType = $assembly.GetType('MasaoPlus.Project')
$runtimeType = $assembly.GetType('MasaoPlus.Runtime')
$chipType = $assembly.GetType('MasaoPlus.ChipDataClass')
$layerType = $assembly.GetType('MasaoPlus.LayerObject')
$dialogType = $assembly.GetType('MasaoPlus.Dialogs.ResetRuntime')
$flags = [Reflection.BindingFlags]'Instance,Static,NonPublic'
$dialog = [Activator]::CreateInstance($dialogType)
$methodSelector = $dialogType.GetField('ChipMethod', $flags).GetValue($dialog)
$methodSelector.SelectedIndex = 0
$copyStage = $dialogType.GetMethod('StageDataCopy', $flags)
$copyLayer = $dialogType.GetMethod('LayerDataCopy', $flags)
$copyMap = $dialogType.GetMethod('MapDataCopy', $flags)
$copySizes = $dialogType.GetMethod('CopyRuntimeSizes', $flags)
$copyLayers = $dialogType.GetMethod('CopyLayers', $flags)
$cpd = $assembly.GetType('MasaoPlus.Global').GetField('cpd').GetValue($null)

function Assert-Equal($actual, $expected, $message) {
    if ($actual -cne $expected) { throw "$message`: expected '$expected', got '$actual'" }
}

try {
    $project = $projectType::ParseXML((Resolve-Path "$PSScriptRoot\..\projects\sample\game44.spj").Path)
    $cpd.project = $project
    $cpd.runtime = $project.Runtime
    $legacyDir = "$PSScriptRoot\..\runtime\05まさおコンストラクション Version 2.81"
    $legacyChips = $chipType::ParseXML((Resolve-Path "$legacyDir\chipresolv.sdx").Path)
    $legacyRuntime = $runtimeType::ParseXML((Resolve-Path "$legacyDir.xml").Path)
    $target = [Activator]::CreateInstance($projectType)
    $target.Runtime = $legacyRuntime
    [void]$copySizes.Invoke($null, @($target, $project, $false))
    Assert-Equal $target.Runtime.Definitions.LayerSize.bytesize 0 'layerless target'
    Assert-Equal $target.Runtime.Definitions.StageSize.x 180 'preserved stage width'
    [void]$copyLayers.Invoke($null, @($target, $project))
    Assert-Equal $target.LayerData[0][0] $project.LayerData[0][0] 'preserved layer data'
    if ([object]::ReferenceEquals($target.LayerData[0], $project.LayerData[0])) { throw 'Preserved layers must be cloned.' }

    $targetCharacters = @{}
    foreach ($chip in $legacyChips.Mapchip) { $targetCharacters[$chip.character] = $true }
    $converted = $copyStage.Invoke($dialog, @($project, $project.StageData, $legacyChips.Mapchip, $legacyChips.Mapchip[0], $project.Runtime.Definitions.StageSize))
    $missing = 0
    for ($y = 0; $y -lt $project.StageData.Length; $y++) {
        Assert-Equal $converted[$y].Length 180 "game44 row $y width"
        for ($x = 0; $x -lt 180; $x++) {
            $source = $project.StageData.GetCell($y, $x, $false, 1)
            $expected = if ($targetCharacters.ContainsKey($source)) { $source } else { $missing++; $legacyChips.Mapchip[0].character }
            Assert-Equal ($converted.GetCell($y, $x, $false, 1)) $expected "game44 row $y column $x"
        }
    }
    if ($missing -eq 0) { throw 'The game44 regression case did not contain an unsupported chip.' }

    $standardChips = $chipType::ParseXML((Resolve-Path "$PSScriptRoot\..\runtime\01普通の正男\chipresolv.sdx").Path)
    $cpd.Layerchip = $standardChips.Layerchip
    $size = $project.Runtime.Definitions.LayerSize
    $size.x = 2
    $size.y = 1
    $layer = [Activator]::CreateInstance($layerType)
    $layer.Add('..zz')
    $convertedLayer = $copyLayer.Invoke($dialog, @($project, $layer, $standardChips.Layerchip, $standardChips.Layerchip[0], $size))
    Assert-Equal $convertedLayer[0] '....' 'unknown legacy layer chip'

    $map = [Activator]::CreateInstance($layerType)
    $map.Add('.~')
    $project.Runtime.Definitions.MapSize.x = 2
    $project.Runtime.Definitions.MapSize.y = 1
    $convertedMap = $copyMap.Invoke($dialog, @($project, $map, $standardChips.WorldChip, $standardChips.WorldChip[0]))
    Assert-Equal $convertedMap[0] '..' 'unknown world map chip'

    $project.Use3rdMapData = $true
    $chip = $standardChips.Mapchip[0]
    $chip.code = '0'
    $standardChips.Mapchip[0] = $chip
    $cpd.Mapchip = $standardChips.Mapchip
    $project.Runtime.Definitions.StageSize.x = 2
    $project.Runtime.Definitions.StageSize.y = 1
    $stage = [Activator]::CreateInstance($layerType)
    $stage.Add('0,999999')
    $convertedStage = $copyStage.Invoke($dialog, @($project, $stage, $standardChips.Mapchip, $standardChips.Mapchip[0], $project.Runtime.Definitions.StageSize))
    Assert-Equal $convertedStage[0] '0,0' 'unknown third-format stage chip'

    $chip = $standardChips.Layerchip[0]
    $chip.code = '0'
    $standardChips.Layerchip[0] = $chip
    $cpd.Layerchip = $standardChips.Layerchip
    $layer = [Activator]::CreateInstance($layerType)
    $layer.Add('0,999999')
    $convertedLayer = $copyLayer.Invoke($dialog, @($project, $layer, $standardChips.Layerchip, $standardChips.Layerchip[0], $size))
    Assert-Equal $convertedLayer[0] '0,0' 'unknown third-format layer chip'
    $methodSelector.SelectedIndex = 2
    $convertedLayer = $copyLayer.Invoke($dialog, @($project, $layer, $standardChips.Layerchip, $standardChips.Layerchip[0], $size))
    Assert-Equal $convertedLayer[0] '0,0' 'unknown third-format layer chip by definition order'
}
finally {
    $dialog.Dispose()
}

Write-Host 'Runtime migration tests passed.'
