param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$trace = $assembly.GetType('MasaoPlus.PlaytestTrace')
$clear = $trace.GetMethod('Clear', $flags)
$add = $trace.GetMethod('Add', $flags)
$entries = $trace.GetProperty('Entries', $flags)
$clear.Invoke($null, @())
foreach ($json in @(
    '{"type":"side-playtest-trace","kind":"start","stage":2,"x":16,"y":32}',
    '{"type":"side-playtest-trace","kind":"death","stage":2,"x":16,"y":32}',
    '{"type":"side-playtest-trace","kind":"point","stage":"2","x":16,"y":32}',
    '{"type":"side-playtest-trace","kind":"point","stage":5,"x":16,"y":32}',
    '{"type":"unrelated","kind":"point","stage":1,"x":16,"y":32}'
)) {
    $document = [System.Text.Json.JsonDocument]::Parse($json)
    try { $add.Invoke($null, @($document.RootElement)) }
    finally { $document.Dispose() }
}
$result = $entries.GetValue($null)
if ($result.Count -ne 2 -or $result[0].Stage -ne 2 -or $result[1].Kind -ne 'death') {
    throw 'Playtest trace validation failed.'
}
$clear.Invoke($null, @())

$subsystem = $assembly.GetType('MasaoPlus.Subsystem')
$inject = $subsystem.GetMethod('AddPlaytestTrace', $flags)
$html = '<html><head><script src="CanvasMasao.js"></script></head></html>'
$output = $inject.Invoke($null, @($html))
if (!$output.Contains('side-playtest-trace') -or $output.IndexOf('side-playtest-trace') -gt $output.IndexOf('CanvasMasao.js')) {
    throw 'Playtest trace was not injected before the runtime.'
}
$global = $assembly.GetType('MasaoPlus.Global')
$config = $global.GetField('config').GetValue($null)
$config.testRun.UseIntegratedBrowser = $false
try {
    if ($inject.Invoke($null, @($html)) -ne $html) { throw 'External browser HTML was modified.' }
}
finally { $config.testRun.UseIntegratedBrowser = $true }
Write-Output 'Playtest trace ingestion and injection passed.'
