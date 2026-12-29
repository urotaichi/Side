param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$chipDataClass = $assembly.GetType('MasaoPlus.ChipDataClass')
$register = $assembly.GetType('MasaoPlus.Global').GetField('state').GetValue($null).ChipRegister
$definitions = @(
    '..\runtime\01普通の正男\chipresolv.sdx',
    '..\runtime\02ロードランナー正男\chipresolv.sdx',
    '..\runtime\03シューティング正男\chipresolv.sdx',
    '..\runtime\04ドットイート正男\chipresolv.sdx',
    '..\runtime\06普通の正男(640×480)\chipresolv.sdx',
    '..\projects\sample\chipresolv.sdx'
)

foreach ($runtimeName in $definitions) {
    $path = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot $runtimeName)).Path
    $definition = $chipDataClass::ParseXML($path)
    if (!$definition) { throw "$runtimeName`: failed to load chip definition" }

    $marked = @($definition.Mapchip | Where-Object modeItem)
    if ($marked.Count -ne 11 -or @($definition.WorldChip | Where-Object modeItem).Count -ne 0) {
        throw "$runtimeName`: unexpected mode-item definitions"
    }

    $legacyPath = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\runtime\05まさおコンストラクション Version 2.81\chipresolv.sdx')).Path
    $legacy = $chipDataClass::ParseXML($legacyPath)
    if (!$legacy -or @($legacy.Mapchip | Where-Object modeItem).Count -ne 0) {
        throw 'Unrelated legacy runtime was changed.'
    }

    foreach ($character in @('k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'y')) {
        $chip = @($marked | Where-Object character -eq $character)
        if ($chip.Count -ne 1) { throw "$runtimeName`: missing chip $character" }
        $chip = $chip[0]
        $register['coin1'] = '1'
        $register['coin3'] = '1'
        $register['tokugi'] = '1'
        $normal = $chip.GetCSChip()
        if ($normal.xdraw.IsEmpty) { throw "$runtimeName $character`: normal block marker is missing" }

        foreach ($mode in @('14', '15')) {
            $register['tokugi'] = $mode
            $actual = $chip.GetCSChip()
            $expected = $normal.pattern
            if ($mode -eq '14' -and $character -eq 'k') { $expected = [Drawing.Point]::new(288, 320) }
            if ($mode -eq '14' -and $character -eq 'l') { $expected = [Drawing.Point]::new(224, 320) }
            if ($actual.pattern -ne $expected -or !$actual.xdraw.IsEmpty -or $actual.xdbackgrnd) {
                throw "$runtimeName $character mode=$mode`: wrong item appearance"
            }
        }
    }

    foreach ($relation in @('coin1', 'coin3')) {
        $chip = @($marked | Where-Object relation -eq $relation)[0]
        foreach ($setting in @('2', '9999')) {
            $register[$relation] = $setting
            $register['tokugi'] = '1'
            $normal = $chip.GetCSChip()
            foreach ($mode in @('14', '15')) {
                $register['tokugi'] = $mode
                $actual = $chip.GetCSChip()
                if ($actual.pattern -ne $normal.pattern -or $actual.xdraw -ne $normal.xdraw -or $actual.size -ne $normal.size) {
                    throw "$runtimeName $relation setting=$setting mode=$mode`: replacement mechanism changed"
                }
            }
        }
    }
}

$register.Remove('tokugi') | Out-Null
$register['coin1'] = '1'
$chip = @($marked | Where-Object relation -eq 'coin1')[0]
if ($chip.GetCSChip().xdraw.IsEmpty) { throw 'Missing mode should retain the normal block marker.' }
$register['tokugi'] = '14'
$chip.modeItem = $false
if ($chip.GetCSChip().xdraw.IsEmpty) { throw 'An unmarked chip should not change appearance.' }
Write-Host 'Mode item chip selection tests passed.'
