param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$runtimeSerializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.Runtime'))
$chipSerializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.ChipDataClass'))
$originalCulture = [Globalization.CultureInfo]::CurrentUICulture

function Assert-Equal($actual, $expected, $message) {
    if ($actual -cne $expected) {
        throw "${message}: expected '$expected', got '$actual'"
    }
}

function Read-XmlObject($serializer, $path) {
    $stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    try { return $serializer.Deserialize($stream) }
    finally { $stream.Dispose() }
}

try {
    foreach ($file in Get-ChildItem "$PSScriptRoot\..\runtime" -Filter '*.xml') {
        $runtime = Read-XmlObject $runtimeSerializer $file.FullName
        $chips = Read-XmlObject $chipSerializer (Join-Path $file.DirectoryName "$($file.BaseName)\$($runtime.Definitions.ChipDefinition)")
        [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')
        if ($runtime.Definitions.DisplayName -eq $runtime.Definitions.Name) { throw "No English runtime name: $file" }
        Assert-Equal $chips.Mapchip[0].Chips[0].DisplayName 'Empty' 'English chip name'
        Assert-Equal $chips.Mapchip[0].Chips[0].DisplayDescription 'Nothing' 'English chip description'
        Assert-Equal $chips.Mapchip[0].Chips[0].name '空白' 'Original chip name'
        [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('ja-JP')
        Assert-Equal $runtime.Definitions.DisplayName $runtime.Definitions.Name 'Japanese runtime name'
        Assert-Equal $chips.Mapchip[0].Chips[0].DisplayName '空白' 'Japanese chip name'
    }

    $legacy = Read-XmlObject $chipSerializer "$PSScriptRoot\..\projects\sample\chipresolv.sdx"
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')
    Assert-Equal $legacy.Mapchip[0].Chips[0].DisplayName $legacy.Mapchip[0].Chips[0].name 'Existing project fallback'

    $xml = '<ChipDefinition><Mapchip><chips char="."><chip><name>original</name><description>original description</description><translations><text lang="en"><name>parent</name><description>parent description</description></text><text lang="EN-us"><name>specific</name></text></translations></chip><chip><name>legacy</name><description>legacy description</description></chip></chips></Mapchip></ChipDefinition>'
    $reader = [IO.StringReader]::new($xml)
    try { $chips = $chipSerializer.Deserialize($reader) }
    finally { $reader.Dispose() }
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')
    Assert-Equal $chips.Mapchip[0].Chips[0].DisplayName 'specific' 'Specific culture'
    Assert-Equal $chips.Mapchip[0].Chips[0].DisplayDescription 'parent description' 'Per-field parent fallback'
    Assert-Equal $chips.Mapchip[0].Chips[1].DisplayName 'legacy' 'Legacy definition'
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('fr-FR')
    Assert-Equal $chips.Mapchip[0].Chips[0].DisplayName 'original' 'Missing translation fallback'

    $writer = [IO.StringWriter]::new()
    try {
        $chipSerializer.Serialize($writer, $chips)
        $reader = [IO.StringReader]::new($writer.ToString())
        try { $roundtrip = $chipSerializer.Deserialize($reader) }
        finally { $reader.Dispose() }
    }
    finally { $writer.Dispose() }
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')
    Assert-Equal $roundtrip.Mapchip[0].Chips[0].DisplayName 'specific' 'Translation round trip'
    Assert-Equal $roundtrip.Mapchip[0].Chips[0].name 'original' 'Original value round trip'

    $itemType = $assembly.GetType('MasaoPlus.Controls.CustomPartsConfigList+BasePartsItem')
    $first = [Activator]::CreateInstance($itemType, @('same label'))
    $second = [Activator]::CreateInstance($itemType, @('same label'))
    $grid = [Windows.Forms.DataGridView]::new()
    try {
        [void]$grid.Columns.Add([Windows.Forms.DataGridViewComboBoxColumn]::new())
        [void]$grid.Rows.Add()
        $cell = $grid[0, 0]
        [void]$cell.Items.Add($first)
        [void]$cell.Items.Add($second)
        $cell.Value = $second
        $grid.CreateControl()
        Assert-Equal $cell.FormattedValue 'same label' 'Translated part label'
        Assert-Equal $cell.Items.IndexOf($cell.Value) 1 'Duplicate translated part selection'
    }
    finally { $grid.Dispose() }
    Write-Host 'Runtime localization checks passed.'
}
finally {
    [Globalization.CultureInfo]::CurrentUICulture = $originalCulture
}
