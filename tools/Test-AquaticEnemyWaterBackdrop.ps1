param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll",
    [string]$ChipDefinitionPath = "$PSScriptRoot\..\runtime\03シューティング正男\chipresolv.sdx"
)

$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$serializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.ChipDataClass'))
$stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $ChipDefinitionPath).Path)
try { $chips = $serializer.Deserialize($stream) }
finally { $stream.Dispose() }

$globalType = $assembly.GetType('MasaoPlus.Global')
$state = $globalType.GetField('state').GetValue($null)
$state.ChipRegister['tokugi'] = '14'

function Assert-NoWaterBackdrop($character) {
    $definition = @($chips.Mapchip | Where-Object { $_.character -eq $character })[0]
    $state.ChipRegister['tokugi'] = '14'
    $resolved = $definition.GetCSChip()
    if ($resolved.xdraw -ne [Drawing.Point]::Empty -or $resolved.xdbackgrnd) {
        throw "$character retained its underwater background in shooting mode."
    }

    $state.ChipRegister['tokugi'] = '15'
    $resolved = $definition.GetCSChip()
    if ($resolved.xdraw -ne [Drawing.Point]::Empty -or $resolved.xdbackgrnd) {
        throw "$character retained its underwater background in four-way mode."
    }

    $state.ChipRegister['tokugi'] = '1'
    $resolved = $definition.GetCSChip()
    if ($resolved.xdraw -ne [Drawing.Point]::new(224, 0) -or !$resolved.xdbackgrnd) {
        throw "$character lost its underwater background outside special movement modes."
    }
}

Assert-NoWaterBackdrop 'W'
Assert-NoWaterBackdrop 'X'

$state.ChipRegister['tokugi'] = '14'
$state.ChipRegister['TaikingA'] = '2'
$taiking = @($chips.Mapchip | Where-Object { $_.character -eq 'W' })[0].GetCSChip()
if ($taiking.xdraw -ne [Drawing.Point]::new(0, 32)) {
    throw 'The non-underwater Taiking variant was changed.'
}

Write-Host 'Aquatic enemy water backdrop tests passed.'
