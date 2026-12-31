param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$dialogType = $assembly.GetType('MasaoPlus.Dialogs.HTMLInheritance')
$readText = $dialogType.GetMethod('ReadImportedText', [Reflection.BindingFlags]'Static,NonPublic')

function Assert-Equal($actual, $expected, $message) {
    if ($actual -cne $expected) { throw "${message}: expected '$expected', got '$actual'" }
}

$expected = @{
    'serifu_key1_on-8' = @('先へ進む道が、開けました。', '勇者殿、', 'お気を付けて。')
    'serifu_key2_on-8' = @('３つのＫＥＹ２、受け取ったぜ。', 'これで、先へ進めるようになったな。', '0')
}
$parameters = [Collections.Generic.Dictionary[string,string]]::new()
foreach ($name in $expected.Keys) {
    $prefix = $name -replace '-8$', ''
    for ($i = 0; $i -lt 3; $i++) {
        $parameters["$prefix-$($i + 8)"] = $expected[$name][$i]
    }
}

[xml]$sample = Get-Content -Raw -Encoding UTF8 "$PSScriptRoot\..\projects\sample\game56.spj"
$configs = Get-ChildItem "$PSScriptRoot\..\runtime" -Filter config.sdx -Recurse |
    Where-Object { $_.FullName -notlike '*05まさおコンストラクション Version 2.81*' }
foreach ($name in $expected.Keys) {
    $value = $expected[$name] -join "`r`n"
    $param = $sample.SelectSingleNode("//Config/param[@name='$name']")
    Assert-Equal $param.value $value "$name sample value"
    Assert-Equal $param.row '3' "$name sample rows"
    foreach ($file in $configs) {
        [xml]$config = Get-Content -Raw -Encoding UTF8 $file.FullName
        $setting = $config.SelectSingleNode("//param[@name='$name']")
        if ($null -eq $setting) { throw "Missing $name in $file" }
        Assert-Equal $setting.row '3' "$name rows in $file"
        $imported = $readText.Invoke($null, @($name, [int]$setting.row, $parameters))
        Assert-Equal $imported $value "$name imported from $file"
    }
}

$parameters['dialog-1'] = 'first'
$parameters['dialog-2'] = 'second'
Assert-Equal ($readText.Invoke($null, @('dialog', 3, $parameters))) "first`r`nsecond`r`n0" 'padding'
Assert-Equal ($readText.Invoke($null, @('dialog', 1, $parameters))) 'first' 'truncation'
if ($null -ne $readText.Invoke($null, @('missing-8', 3, $parameters))) { throw 'Missing dialogue should not replace its default.' }
Write-Host 'KEY-on dialogue import checks passed.'
