param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll",
    [string]$ChipDefinitionPath = "$PSScriptRoot\..\runtime\01普通の正男\chipresolv.sdx",
    [string]$ProjectPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$serializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.ChipDataClass'))
$stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $ChipDefinitionPath).Path)
try { $chips = $serializer.Deserialize($stream) }
finally { $stream.Dispose() }

$globalType = $assembly.GetType('MasaoPlus.Global')
$state = $globalType.GetField('state').GetValue($null)
$register = $state.ChipRegister
$water = @($chips.Mapchip | Where-Object { $_.character -eq '4' -and $_.relation -eq 'WaterVisible' })
if ($water.Count -ne 1) { throw 'Expected exactly one water chip definition.' }
$water = $water[0]

if ($ProjectPath) {
    $projectSerializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.Project'))
    $stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $ProjectPath).Path)
    try { $project = $projectSerializer.Deserialize($stream) }
    finally { $stream.Dispose() }
    $project.Config.ConfigReady()
    if (!$register.ContainsKey('WaterVisible') -or !$register.ContainsKey('InvisLayer')) {
        throw 'Project is missing the water or layer configuration.'
    }
    $currentProject = $globalType.GetField('cpd').GetValue($null)
    $currentProject.project = $project
    $currentProject.runtime = $project.Runtime
    $config = $globalType.GetField('config').GetValue($null)
    $config.localSystem.OutPutInititalSourceCode = $true
    $export = $assembly.GetType('MasaoPlus.Subsystem').GetMethod('MakeHTMLCode', [type[]]@([int], [bool]))
}

function Assert-WaterVariant($layer, $setting, $expectedX) {
    # bool21 stores true for output value 1 (background layers disabled).
    $register['InvisLayer'] = if ($layer -eq '1') { 'true' } else { 'false' }
    $register['WaterVisible'] = $setting
    if ($project) {
        for ($i = 0; $i -lt $project.Config.Configurations.Length; $i++) {
            $parameter = $project.Config.Configurations[$i]
            if ($parameter.Name -eq 'layer_mode') { $parameter.Value = $register['InvisLayer'] }
            elseif ($parameter.Name -eq 'water_visible') { $parameter.Value = $setting }
            else { continue }
            $project.Config.Configurations[$i] = $parameter
        }
        $project.Config.ConfigReady()
        $output = $export.Invoke($null, @([int]0, [bool]$true)) | ConvertFrom-Json
        if ($output.params.layer_mode -ne $layer -or $output.params.water_visible -ne $setting) {
            throw "Exported parameters do not match layer_mode=$layer water_visible=$setting"
        }
    }
    $actual = $water.GetCSChip()
    if ($actual.pattern.X -ne $expectedX -or $actual.pattern.Y -ne 0) {
        throw "layer_mode=$layer water_visible=$setting`: expected pattern ($expectedX,0), got $($actual.pattern)"
    }
}

Assert-WaterVariant '1' '1' 128
Assert-WaterVariant '2' '1' 0
Assert-WaterVariant '1' '2' 128
Assert-WaterVariant '2' '2' 128

$register.Remove('InvisLayer') | Out-Null
$register['WaterVisible'] = '1'
if ($water.GetCSChip().value -ne '1') { throw 'Missing layer setting changed the fallback.' }

$other = $water
$other.relation = 'Other'
$register['Other'] = '1'
$register['InvisLayer'] = 'false'
if ($other.GetCSChip().value -ne '1') { throw 'Unrelated chip relation was changed.' }

Write-Host 'Water chip selection tests passed.'
