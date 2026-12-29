param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$projectType = $assembly.GetType('MasaoPlus.Project')
$layerType = $assembly.GetType('MasaoPlus.LayerObject')
$subsystem = $assembly.GetType('MasaoPlus.Subsystem')
$designer = $assembly.GetType('MasaoPlus.GUIDesigner')
$binding = [Reflection.BindingFlags]'Static,NonPublic'
$copyRow = $designer.GetMethod('CopyChipRow', $binding)
$pasteRow = $designer.GetMethod('PasteChipRow', $binding)
$serializer = [System.Xml.Serialization.XmlSerializer]::new($projectType)
$loadingType = $assembly.GetType('MasaoPlus.Dialogs.ProjectLoading')
$chipType = $assembly.GetType('MasaoPlus.ChipDataClass')

function Assert-Equal($actual, $expected, $message) {
    if ($actual -cne $expected) { throw "$message`: expected '$expected', got '$actual'" }
}

function Save-Xml($project) {
    $writer = [IO.StringWriter]::new()
    try {
        $serializer.Serialize($writer, $project)
        return $writer.ToString()
    }
    finally { $writer.Dispose() }
}

function Assert-MapXml($before, $after, $label) {
    foreach ($name in @('StageData', 'StageData2', 'StageData3', 'StageData4', 'MapData',
                        'LayerData', 'LayerData2', 'LayerData3', 'LayerData4')) {
        $left = @($before.SelectNodes("/MasaoProject/$name//string") | ForEach-Object InnerText)
        $right = @($after.SelectNodes("/MasaoProject/$name//string") | ForEach-Object InnerText)
        Assert-Equal $right.Count $left.Count "$label $name row count"
        for ($i = 0; $i -lt $left.Count; $i++) {
            Assert-Equal $right[$i] $left[$i] "$label $name row $i"
        }
    }
}

$chips = $chipType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\chipresolv.sdx'))
$sampleProject = $projectType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\game55.spj'))
$loadingType::ValidateLayerChipDefinition($chips, $sampleProject.Runtime, 'valid.sdx')
$emptyChips = [Activator]::CreateInstance($chipType)
try {
    $loadingType::ValidateLayerChipDefinition($emptyChips, $sampleProject.Runtime, 'missing-layer.sdx')
    throw 'Missing layer definitions were accepted.'
}
catch [IO.InvalidDataException] {
    if (!$_.Exception.Message.Contains('missing-layer.sdx')) { throw 'The error must identify the tile definition file.' }
}
$noLayerProject = $projectType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\sample.spj'))
$loadingType::ValidateLayerChipDefinition($emptyChips, $noLayerProject.Runtime, 'no-layer.sdx')

$samples = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot '..\projects\sample') -Filter '*.spj'
foreach ($sample in $samples) {
    $project = $projectType::ParseXML($sample.FullName)
    if ($null -eq $project) { throw "Failed to load $($sample.Name)" }
    $source = [xml][IO.File]::ReadAllText($sample.FullName)
    $saved = [xml](Save-Xml $project)
    Assert-MapXml $source $saved $sample.Name
}

$legacyXml = [xml][IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\projects\sample\game16.spj'))
$legacyXml.MasaoProject.ProjVer = '1'
foreach ($name in @('LayerData', 'LayerData2', 'LayerData3', 'LayerData4')) {
    $container = $legacyXml.MasaoProject.SelectSingleNode($name)
    if ($null -ne $container) {
        $nested = $container.SelectSingleNode('LayerObject')
        if ($null -ne $nested) {
            foreach ($row in @($nested.SelectNodes('string'))) {
                [void]$container.AppendChild($row.CloneNode($true))
            }
            [void]$container.RemoveChild($nested)
        }
    }
}
$legacyFile = [IO.Path]::GetTempFileName()
try {
    $legacyXml.Save($legacyFile)
    $legacyProject = $projectType::ParseXML($legacyFile)
    if ($null -eq $legacyProject) { throw 'Failed to load legacy project.' }
    Assert-Equal $legacyProject.StageData[0] $legacyXml.MasaoProject.StageData.string[0] 'legacy project stage'
    Assert-Equal $legacyProject.LayerData[0][0] $legacyXml.MasaoProject.LayerData.string[0] 'legacy project layer'
}
finally { Remove-Item -LiteralPath $legacyFile }

$savedFile = [IO.Path]::GetTempFileName()
try {
    $current = $projectType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\game16.spj'))
    $current.Use3rdMapData = $true
    $current.StageData[0] = '0,99,custom_part,0'
    $current.LayerData[0][0] = '1,2,3,4'
    $current.ConfigureStageStorage()
    $current.SaveXML($savedFile)
    $loaded = $projectType::ParseXML($savedFile)
    Assert-Equal $loaded.StageData.GetCell(0, 2, $true, 1) 'custom_part' 'third-format saved project'
    Assert-Equal $loaded.LayerData[0].GetCell(0, 3, $true, 1) '4' 'third-format saved layer'
}
finally { Remove-Item -LiteralPath $savedFile }

$layer = [Activator]::CreateInstance($layerType)
$layer.Add('..00aabb')
$layer.Configure($false, 2)
Assert-Equal $layer.GetCell(0, 2, $false, 2) 'aa' 'two-character chip'
$clone = $layer.Clone()
$layer.SetCell(0, 1, 'FF', $false, 2)
Assert-Equal $layer[0] '..FFaabb' 'legacy row'
Assert-Equal $clone[0] '..00aabb' 'independent undo snapshot'
$cells = $layer.GetCells(0, $false, 2)
$cells[2] = 'CC'
Assert-Equal $layer[0] '..FFaabb' 'row copy isolation'
$layer.SetCells(0, $cells, $false, 2)
Assert-Equal $layer[0] '..FFCCbb' 'legacy pasted row'
Assert-Equal ($copyRow.Invoke($null, @($layer, 0, 1, 2, $false, 2))) 'FFCC' 'legacy copy'
[void]$pasteRow.Invoke($null, @($layer, 0, 2, 2, '1122', 4, $false, 2))
Assert-Equal $layer[0] '..FF1122' 'legacy paste'
[void]$pasteRow.Invoke($null, @($layer, 0, 3, 2, '3344', 4, $false, 2))
Assert-Equal $layer[0] '..FF1133' 'clipped legacy paste'
$partial = [Activator]::CreateInstance($layerType)
$partial.Add('abc')
$partial.Configure($false, 2)
Assert-Equal $partial[0] 'abc' 'incomplete row preservation'
$rejected = $false
try { [void]$partial.GetCell(0, 1, $false, 2) }
catch [System.ArgumentOutOfRangeException] { $rejected = $true }
if (!$rejected) { throw 'Incomplete legacy chip must not be silently accepted.' }

$project = [Activator]::CreateInstance($projectType)
$project.Use3rdMapData = $true
$project.StageData.Add('0,12,custom_part,0')
$project.LayerData.Add([Activator]::CreateInstance($layerType))
$project.LayerData[0].Add('0,34,0,56')
$project.LayerData.Add([Activator]::CreateInstance($layerType))
$project.LayerData[1].Add('5,4,3,2')
$project.MapData.Add('abcd')
$project.ConfigureStageStorage()
Assert-Equal $project.StageData.GetCell(0, 2, $true, 1) 'custom_part' 'custom part'
Assert-Equal ($copyRow.Invoke($null, @($project.StageData, 0, 1, 2, $true, 1))) '12,custom_part' 'third-format copy'
$clipboardTarget = $project.StageData.Clone()
[void]$pasteRow.Invoke($null, @($clipboardTarget, 0, 2, 2, '77,custom_part', 4, $true, 1))
Assert-Equal $clipboardTarget[0] '0,12,77,custom_part' 'third-format paste'
[void]$pasteRow.Invoke($null, @($clipboardTarget, 0, -1, 2, '88,99', 4, $true, 1))
Assert-Equal $clipboardTarget[0] '99,12,77,custom_part' 'clipped third-format paste'
Assert-Equal $project.MapData.GetCell(0, 1, $false, 1) 'b' 'world map'
$snapshot = $project.StageData.Clone()
$project.StageData.SetCell(0, 1, '99', $true, 1)
Assert-Equal $snapshot[0] '0,12,custom_part,0' 'third-format snapshot'
$thirdXml = Save-Xml $project
$reader = [IO.StringReader]::new($thirdXml)
try { $roundtrip = $serializer.Deserialize($reader) }
finally { $reader.Dispose() }
$roundtrip.ConfigureStageStorage()
Assert-Equal $roundtrip.StageData[0] '0,99,custom_part,0' 'third-format XML row'
Assert-Equal $roundtrip.LayerData[0][0] '0,34,0,56' 'third-format layer XML row'
Assert-Equal $roundtrip.LayerData[1][0] '5,4,3,2' 'second layer XML row'
Assert-Equal $roundtrip.MapData[0] 'abcd' 'world map XML row'

$global = $assembly.GetType('MasaoPlus.Global')
$global.GetField('cpd').GetValue($null).project = $project
$global.GetField('config').GetValue($null).localSystem.OutPutInititalSourceCode = $true
$output = $subsystem::MakeStage3rdMapData($project.Runtime.Definitions.StageSize, $project.StageData)
if (!$output.Contains('[0,99,"custom_part",0]')) { throw 'Third-format HTML output changed.' }
$layerOutput = $subsystem::MakeStage3rdMapData($project.Runtime.Definitions.LayerSize, $project.StageData, $project.LayerData)
if (!$layerOutput.Contains('[0,34,0,56]') -or !$layerOutput.Contains('[5,4,3,2]')) {
    throw 'Multilayer HTML output changed.'
}

Write-Host "Layer storage tests passed ($($samples.Count) sample projects)."
param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$projectType = $assembly.GetType('MasaoPlus.Project')
$layerType = $assembly.GetType('MasaoPlus.LayerObject')
$subsystem = $assembly.GetType('MasaoPlus.Subsystem')
$designer = $assembly.GetType('MasaoPlus.GUIDesigner')
$binding = [Reflection.BindingFlags]'Static,NonPublic'
$copyRow = $designer.GetMethod('CopyChipRow', $binding)
$pasteRow = $designer.GetMethod('PasteChipRow', $binding)
$serializer = [System.Xml.Serialization.XmlSerializer]::new($projectType)

function Assert-Equal($actual, $expected, $message) {
    if ($actual -cne $expected) { throw "$message`: expected '$expected', got '$actual'" }
}

function Save-Xml($project) {
    $writer = [IO.StringWriter]::new()
    try {
        $serializer.Serialize($writer, $project)
        return $writer.ToString()
    }
    finally { $writer.Dispose() }
}

function Assert-MapXml($before, $after, $label) {
    foreach ($name in @('StageData', 'StageData2', 'StageData3', 'StageData4', 'MapData',
                        'LayerData', 'LayerData2', 'LayerData3', 'LayerData4')) {
        $left = @($before.SelectNodes("/MasaoProject/$name//string") | ForEach-Object InnerText)
        $right = @($after.SelectNodes("/MasaoProject/$name//string") | ForEach-Object InnerText)
        Assert-Equal $right.Count $left.Count "$label $name row count"
        for ($i = 0; $i -lt $left.Count; $i++) {
            Assert-Equal $right[$i] $left[$i] "$label $name row $i"
        }
    }
}

$samples = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot '..\projects\sample') -Filter '*.spj'
foreach ($sample in $samples) {
    $project = $projectType::ParseXML($sample.FullName)
    if ($null -eq $project) { throw "Failed to load $($sample.Name)" }
    $source = [xml][IO.File]::ReadAllText($sample.FullName)
    $saved = [xml](Save-Xml $project)
    Assert-MapXml $source $saved $sample.Name
}

$legacyXml = [xml][IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\projects\sample\game16.spj'))
$legacyXml.MasaoProject.ProjVer = '1'
foreach ($name in @('LayerData', 'LayerData2', 'LayerData3', 'LayerData4')) {
    $container = $legacyXml.MasaoProject.SelectSingleNode($name)
    if ($null -ne $container) {
        $nested = $container.SelectSingleNode('LayerObject')
        if ($null -ne $nested) {
            foreach ($row in @($nested.SelectNodes('string'))) {
                [void]$container.AppendChild($row.CloneNode($true))
            }
            [void]$container.RemoveChild($nested)
        }
    }
}
$legacyFile = [IO.Path]::GetTempFileName()
try {
    $legacyXml.Save($legacyFile)
    $legacyProject = $projectType::ParseXML($legacyFile)
    if ($null -eq $legacyProject) { throw 'Failed to load legacy project.' }
    Assert-Equal $legacyProject.StageData[0] $legacyXml.MasaoProject.StageData.string[0] 'legacy project stage'
    Assert-Equal $legacyProject.LayerData[0][0] $legacyXml.MasaoProject.LayerData.string[0] 'legacy project layer'
}
finally { Remove-Item -LiteralPath $legacyFile }

$savedFile = [IO.Path]::GetTempFileName()
try {
    $current = $projectType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\game16.spj'))
    $current.Use3rdMapData = $true
    $current.StageData[0] = '0,99,custom_part,0'
    $current.LayerData[0][0] = '1,2,3,4'
    $current.ConfigureStageStorage()
    $current.SaveXML($savedFile)
    $loaded = $projectType::ParseXML($savedFile)
    Assert-Equal $loaded.StageData.GetCell(0, 2, $true, 1) 'custom_part' 'third-format saved project'
    Assert-Equal $loaded.LayerData[0].GetCell(0, 3, $true, 1) '4' 'third-format saved layer'
}
finally { Remove-Item -LiteralPath $savedFile }

$layer = [Activator]::CreateInstance($layerType)
$layer.Add('..00aabb')
$layer.Configure($false, 2)
Assert-Equal $layer.GetCell(0, 2, $false, 2) 'aa' 'two-character chip'
$clone = $layer.Clone()
$layer.SetCell(0, 1, 'FF', $false, 2)
Assert-Equal $layer[0] '..FFaabb' 'legacy row'
Assert-Equal $clone[0] '..00aabb' 'independent undo snapshot'
$cells = $layer.GetCells(0, $false, 2)
$cells[2] = 'CC'
Assert-Equal $layer[0] '..FFaabb' 'row copy isolation'
$layer.SetCells(0, $cells, $false, 2)
Assert-Equal $layer[0] '..FFCCbb' 'legacy pasted row'
Assert-Equal ($copyRow.Invoke($null, @($layer, 0, 1, 2, $false, 2))) 'FFCC' 'legacy copy'
[void]$pasteRow.Invoke($null, @($layer, 0, 2, 2, '1122', 4, $false, 2))
Assert-Equal $layer[0] '..FF1122' 'legacy paste'
[void]$pasteRow.Invoke($null, @($layer, 0, 3, 2, '3344', 4, $false, 2))
Assert-Equal $layer[0] '..FF1133' 'clipped legacy paste'
$partial = [Activator]::CreateInstance($layerType)
$partial.Add('abc')
$partial.Configure($false, 2)
Assert-Equal $partial[0] 'abc' 'incomplete row preservation'
$rejected = $false
try { [void]$partial.GetCell(0, 1, $false, 2) }
catch [System.ArgumentOutOfRangeException] { $rejected = $true }
if (!$rejected) { throw 'Incomplete legacy chip must not be silently accepted.' }

$project = [Activator]::CreateInstance($projectType)
$project.Use3rdMapData = $true
$project.StageData.Add('0,12,custom_part,0')
$project.LayerData.Add([Activator]::CreateInstance($layerType))
$project.LayerData[0].Add('0,34,0,56')
$project.LayerData.Add([Activator]::CreateInstance($layerType))
$project.LayerData[1].Add('5,4,3,2')
$project.MapData.Add('abcd')
$project.ConfigureStageStorage()
Assert-Equal $project.StageData.GetCell(0, 2, $true, 1) 'custom_part' 'custom part'
Assert-Equal ($copyRow.Invoke($null, @($project.StageData, 0, 1, 2, $true, 1))) '12,custom_part' 'third-format copy'
$clipboardTarget = $project.StageData.Clone()
[void]$pasteRow.Invoke($null, @($clipboardTarget, 0, 2, 2, '77,custom_part', 4, $true, 1))
Assert-Equal $clipboardTarget[0] '0,12,77,custom_part' 'third-format paste'
[void]$pasteRow.Invoke($null, @($clipboardTarget, 0, -1, 2, '88,99', 4, $true, 1))
Assert-Equal $clipboardTarget[0] '99,12,77,custom_part' 'clipped third-format paste'
Assert-Equal $project.MapData.GetCell(0, 1, $false, 1) 'b' 'world map'
$snapshot = $project.StageData.Clone()
$project.StageData.SetCell(0, 1, '99', $true, 1)
Assert-Equal $snapshot[0] '0,12,custom_part,0' 'third-format snapshot'
$thirdXml = Save-Xml $project
$reader = [IO.StringReader]::new($thirdXml)
try { $roundtrip = $serializer.Deserialize($reader) }
finally { $reader.Dispose() }
$roundtrip.ConfigureStageStorage()
Assert-Equal $roundtrip.StageData[0] '0,99,custom_part,0' 'third-format XML row'
Assert-Equal $roundtrip.LayerData[0][0] '0,34,0,56' 'third-format layer XML row'
Assert-Equal $roundtrip.LayerData[1][0] '5,4,3,2' 'second layer XML row'
Assert-Equal $roundtrip.MapData[0] 'abcd' 'world map XML row'

$global = $assembly.GetType('MasaoPlus.Global')
$global.GetField('cpd').GetValue($null).project = $project
$global.GetField('config').GetValue($null).localSystem.OutPutInititalSourceCode = $true
$output = $subsystem::MakeStage3rdMapData($project.Runtime.Definitions.StageSize, $project.StageData)
if (!$output.Contains('[0,99,"custom_part",0]')) { throw 'Third-format HTML output changed.' }
$layerOutput = $subsystem::MakeStage3rdMapData($project.Runtime.Definitions.LayerSize, $project.StageData, $project.LayerData)
if (!$layerOutput.Contains('[0,34,0,56]') -or !$layerOutput.Contains('[5,4,3,2]')) {
    throw 'Multilayer HTML output changed.'
}

Write-Host "Layer storage tests passed ($($samples.Count) sample projects)."
