param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll",
    [switch]$RequireComplete
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path $AssemblyPath).Path)
$runtimeSerializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.Runtime'))
$chipSerializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.ChipDataClass'))
$configSerializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('MasaoPlus.ConfigurationOwner'))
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
    $japanese = '[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}\uFF66-\uFF9D]'
    foreach ($file in Get-ChildItem "$PSScriptRoot\..\runtime" -Filter '*.xml') {
        $runtime = Read-XmlObject $runtimeSerializer $file.FullName
        $runtimeDir = Join-Path $file.DirectoryName $file.BaseName
        $chips = Read-XmlObject $chipSerializer (Join-Path $runtimeDir $runtime.Definitions.ChipDefinition)
        $settings = Read-XmlObject $configSerializer (Join-Path $runtimeDir $runtime.Definitions.Configurations)
        [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')
        if ($runtime.Definitions.DisplayName -eq $runtime.Definitions.Name) { throw "No English runtime name: $file" }
        Assert-Equal $chips.Mapchip[0].Chips[0].DisplayName 'Empty' 'English chip name'
        Assert-Equal $chips.Mapchip[0].Chips[0].DisplayDescription 'Nothing' 'English chip description'
        Assert-Equal $chips.Mapchip[0].Chips[0].name '空白' 'Original chip name'
        $characterNames = @{
            'グラーダ' = 'Grounder'; 'カイオール' = 'Kaiole'; 'センクウザ' = 'Senkuuza'
            'ピカチー' = 'Pikachie'; 'ヤチャモ' = 'Yachamo'
            'ポッピー' = 'Poppie'; 'チコリン' = 'Chikorin'; 'ミズタロウ' = 'Mizutaro'
            'マリリ' = 'Mariri'; 'エアームズ' = 'Airms'; 'タイキング' = 'Taiking'; 'クラゲッソ' = 'Kuragesso'
        }
        $foundNames = @{}
        foreach ($group in @($chips.Mapchip) + @($chips.Layerchip) + @($chips.WorldChip) + @($chips.VarietyChip)) {
            foreach ($chip in $group.Chips) {
                if ($chip.name -and $characterNames.ContainsKey($chip.name)) {
                    Assert-Equal $chip.DisplayName $characterNames[$chip.name] 'English character name'
                    $foundNames[$chip.name] = $true
                }
            }
        }
        foreach ($name in $characterNames.Keys) {
            if (!$foundNames.ContainsKey($name)) { throw "Missing character '$name' in $file" }
        }
        $grounderAttack = $settings.Configurations | Where-Object Description -eq 'グラーダ攻撃パターン' | Select-Object -First 1
        if ($grounderAttack) {
            Assert-Equal $grounderAttack.DisplayDescription 'Grounder Attack Pattern' 'Grounder setting name'
        }
        $ability = $settings.Configurations | Where-Object Name -eq 'j_tokugi' | Select-Object -First 1
        if ($ability) {
            Assert-Equal $ability.DisplayDescription 'Player Ability' 'Bundled setting description'
            Assert-Equal $ability.DisplayCategory 'System' 'Bundled setting category'
            Assert-Equal $ability.GetDisplayListItem(0) 'None' 'Bundled setting choice'
        }
        $longList = $settings.Configurations | Where-Object Name -eq 'dossunsun_type' | Select-Object -First 1
        if ($longList -and $longList.ListItems.Length -eq 513) {
            Assert-Equal $longList.GetDisplayListItem(0) 'Dossunsun' 'First long-list choice'
            Assert-Equal $longList.GetDisplayListItem(2) 'Platform That Falls After Being Stood On for a While' 'Delayed platform choice'
            Assert-Equal $longList.GetDisplayListItem(246) 'Door opened by KEY1' 'KEY1 door choice'
            Assert-Equal $longList.GetDisplayListItem(247) 'Door opened by KEY2' 'KEY2 door choice'
            Assert-Equal $longList.GetDisplayListItem(256) 'Switch-controlled four vertical blocks: appears when ON' 'Middle long-list choice'
            Assert-Equal $longList.GetDisplayListItem(410) 'Poppie 1' 'Character long-list choice'
            Assert-Equal $longList.GetDisplayListItem(512) 'Senkuuza, bottom right' 'Last long-list choice'
            Assert-Equal $longList.ListItems[512] 'センクウザの右下' 'Original long-list choice'
        }
        if ($RequireComplete) {
            foreach ($group in @($chips.Mapchip) + @($chips.Layerchip) + @($chips.WorldChip) + @($chips.VarietyChip)) {
                foreach ($chip in $group.Chips) {
                    if ($chip.name -match $japanese -and (!$chip.DisplayName -or $chip.DisplayName -match $japanese)) {
                        throw "Untranslated chip name in $file`: $($chip.name)"
                    }
                    if ($chip.description -match $japanese -and (!$chip.DisplayDescription -or $chip.DisplayDescription -match $japanese)) {
                        throw "Untranslated chip description in $file`: $($chip.description)"
                    }
                }
            }
            foreach ($setting in $settings.Configurations) {
                if ($setting.Description -match $japanese -and (!$setting.DisplayDescription -or $setting.DisplayDescription -match $japanese)) {
                    throw "Untranslated setting in $file`: $($setting.Name)"
                }
                if ($setting.Category -match $japanese -and (!$setting.DisplayCategory -or $setting.DisplayCategory -match $japanese)) {
                    throw "Untranslated category in $file`: $($setting.Category)"
                }
                for ($i = 0; $i -lt $setting.ListItems.Length; $i++) {
                    if ($setting.ListItems[$i] -match $japanese -and (!$setting.GetDisplayListItem($i) -or $setting.GetDisplayListItem($i) -match $japanese)) {
                        throw "Untranslated choice in $file`: $($setting.Name), index $i"
                    }
                }
            }
        }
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

    # Custom parts keep a Japanese description copied from the base part
    $cpd = $assembly.GetType('MasaoPlus.Global').GetField('cpd', [Reflection.BindingFlags]'Static,Public').GetValue($null)
    $previousVariety = $cpd.VarietyChip
    try {
        $xml = '<ChipDefinition><VarietyChip><chips code="5001"><chip><name>亀</name><description>左向き</description><translations><text lang="en-US"><name>Turtle</name><description>Facing Left</description></text></translations></chip></chips><chips code="custom" basecode="5001"><chip><name>mine</name><description>亀 左向き</description></chip></chips><chips code="imported" basecode="5001"><chip><name>mine</name><description>左向き</description></chip></chips></VarietyChip></ChipDefinition>'
        $reader = [IO.StringReader]::new($xml)
        try { $parts = $chipSerializer.Deserialize($reader).VarietyChip }
        finally { $reader.Dispose() }
        $cpd.VarietyChip = $parts
        Assert-Equal $parts[1].DisplayDescription 'Turtle Facing Left' 'Custom part description'
        Assert-Equal $parts[2].DisplayDescription 'Facing Left' 'Imported custom part description'
        Assert-Equal $parts[1].Chips[0].description '亀 左向き' 'Stored custom part description'
    }
    finally { $cpd.VarietyChip = $previousVariety }

    $configXml = '<Configurations><param name="p" desc="original setting" category="original category" type="list" value="2"><list>first</list><list>second</list><translations><text lang="en-US"><description>translated setting</description><category>translated category</category><list>same</list><list>same</list></text></translations></param><param name="partial" desc="original" category="other" type="list" value="1"><list>first</list><list>second</list><translations><text lang="en"><list>parent first</list><list>parent second</list></text><text lang="en-US"><list>specific first</list></text></translations></param><param name="athletic" desc="athletic" category="other" type="list_athletic" value="1001"><list>first</list><list>second</list><list>third</list><list>fourth</list><translations><text lang="en-US"><list>same</list><list>same</list><list>same</list><list>same</list></text></translations></param></Configurations>'
    $reader = [IO.StringReader]::new($configXml)
    try { $configuration = $configSerializer.Deserialize($reader) }
    finally { $reader.Dispose() }
    Assert-Equal $configuration.Configurations[0].DisplayDescription 'translated setting' 'Setting description'
    Assert-Equal $configuration.Configurations[0].DisplayCategory 'translated category' 'Setting category'
    Assert-Equal $configuration.Configurations[0].GetDisplayListItem(1) 'same' 'Setting choice'
    Assert-Equal $configuration.Configurations[0].ListItems[1] 'second' 'Original choice'
    Assert-Equal $configuration.Configurations[1].GetDisplayListItem(0) 'specific first' 'Specific choice'
    Assert-Equal $configuration.Configurations[1].GetDisplayListItem(1) 'parent second' 'Missing choice fallback'
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('ja-JP')
    Assert-Equal $configuration.Configurations[0].DisplayDescription 'original setting' 'Legacy setting fallback'
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('en-US')

    $globalType = $assembly.GetType('MasaoPlus.Global')
    $cpd = $globalType.GetField('cpd', [Reflection.BindingFlags]'Static,Public').GetValue($null)
    $stateField = $globalType.GetField('state', [Reflection.BindingFlags]'Static,Public')
    $mainWindowField = $globalType.GetField('MainWnd', [Reflection.BindingFlags]'Static,Public')
    $oldState, $oldMainWindow = $stateField.GetValue($null), $mainWindowField.GetValue($null)
    $oldProject, $oldRuntime = $cpd.project, $cpd.runtime
    $oldVariety, $oldCustomParts = $cpd.VarietyChip, $cpd.CustomPartsChip
    $mainWindow = $null
    try {
        $stateField.SetValue($null, [Activator]::CreateInstance($assembly.GetType('MasaoPlus.State')))
        $cpd.project = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.Project'))
        $cpd.runtime = $null
        $mainWindow = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.MainWindow'))
        $cpd.runtime = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.Runtime'))
        $cpd.runtime.Definitions.MaxAthleticNumber = 2
        [void]$configuration.Categories.Add('original category')
        $cpd.project.Config = $configuration
        $controlType = $assembly.GetType('MasaoPlus.Controls.ConfigList')
        $control = [Activator]::CreateInstance($controlType)
        $form = [Windows.Forms.Form]::new()
        try {
            $control.Prepare()
            $control.Dock = [Windows.Forms.DockStyle]::Fill
            $form.Controls.Add($control)
            $errors = [Collections.Generic.List[string]]::new()
            $onDataError = {
                param($sender, $eventArgs)
                $errors.Add($eventArgs.Exception.Message)
                $eventArgs.ThrowException = $false
            }.GetNewClosure()
            $control.ConfView.add_DataError($onDataError)
            $form.Show()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $control.ConfigSelector.Items[1] 'translated category' 'Category selector'
            Assert-Equal $control.ConfView[0, 0].Value 'translated setting' 'Configuration row'
            $cell = $control.ConfView[1, 0]
            Assert-Equal $cell.Value 1 'Initial duplicate choice'
            $control.ConfView.CurrentCell = $cell
            if (!$control.ConfView.BeginEdit($true)) { throw 'Could not edit duplicate choice' }
            Assert-Equal $control.ConfView.EditingControl.SelectedIndex 1 'Initial duplicate editor selection'
            Assert-Equal $cell.Value 1 'Value unchanged on edit start'
            [void]$control.ConfView.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $cpd.project.Config.Configurations[0].Value '2' 'Choice unchanged without selection'
            Assert-Equal $stateField.GetValue($null).EditFlag $false 'Edit start does not mark project modified'
            if (!$control.ConfView.BeginEdit($true)) { throw 'Could not reopen duplicate choice' }
            $control.ConfView.EditingControl.SelectedIndex = 0
            [void]$control.ConfView.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $errors.Count 0 'Duplicate choice editing errors'
            $partial = $control.ConfView[1, 1]
            $control.ConfView.CurrentCell = $partial
            if (!$control.ConfView.BeginEdit($true)) { throw 'Could not edit unique choice' }
            $control.ConfView.EditingControl.SelectedIndex = 1
            [void]$control.ConfView.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $errors.Count 0 'Unique choice editing errors'
            Assert-Equal $cpd.project.Config.Configurations[1].Value '2' 'Saved unique choice index'
            Assert-Equal $cpd.project.Config.Configurations[0].Value '1' 'Saved choice index'
            $athletic = $control.ConfView[1, 2]
            Assert-Equal $athletic.Value 2 'Initial athletic choice index'
            $control.ConfView.CurrentCell = $athletic
            if (!$control.ConfView.BeginEdit($true)) { throw 'Could not edit athletic choice' }
            $control.ConfView.EditingControl.SelectedIndex = 3
            [void]$control.ConfView.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $errors.Count 0 'Athletic choice editing errors'
            Assert-Equal $cpd.project.Config.Configurations[2].Value '1002' 'Saved athletic choice index'
            $control.ConfView.CurrentCell = $cell
            if (!$control.ConfView.BeginEdit($true)) { throw 'Could not revisit duplicate choice' }
            Assert-Equal $control.ConfView.EditingControl.SelectedIndex 0 'Revisited duplicate selection'
            $control.ConfView.EditingControl.SelectedIndex = 1
            [void]$control.ConfView.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $cpd.project.Config.Configurations[0].Value '2' 'Saved second duplicate choice'
            $control.ConfView.CurrentCell = $athletic
            if (!$control.ConfView.BeginEdit($true)) { throw 'Could not revisit athletic choice' }
            $control.ConfView.EditingControl.SelectedIndex = 0
            [void]$control.ConfView.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $cpd.project.Config.Configurations[2].Value '1' 'Saved basic athletic choice'
            Assert-Equal $errors.Count 0 'Revisited choice editing errors'
            $control.ConfigSelector.SelectedIndex = 1
            Assert-Equal $control.ConfView.Rows.Count 1 'Original category filtering'
        }
        finally {
            $form.Dispose()
            $control.Dispose()
        }

        $customXml = '<ChipDefinition><VarietyChip><chips code="5701"><chip><name>same</name><description>same</description></chip></chips><chips code="5991"><chip><name>same</name><description>same</description></chip></chips></VarietyChip></ChipDefinition>'
        $reader = [IO.StringReader]::new($customXml)
        try { $customChips = $chipSerializer.Deserialize($reader) }
        finally { $reader.Dispose() }
        $cpd.VarietyChip = $customChips.VarietyChip
        $currentPart = $customChips.VarietyChip[1]
        $currentPart.basecode = $currentPart.code
        $currentPart.code = '10000'
        $custom = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.Controls.CustomPartsConfigList'))
        $cpd.CustomPartsChip = @($currentPart)
        $cpd.project.Use3rdMapData = $true
        $state = $stateField.GetValue($null)
        $state.GetType().GetField('CurrentCustomPartsChipData', [Reflection.BindingFlags]'Instance,NonPublic').SetValue($state, $currentPart)
        $form = [Windows.Forms.Form]::new()
        try {
            $custom.Prepare()
            $custom.ConfigSelector_SelectedIndexChanged()
            $custom.Dock = [Windows.Forms.DockStyle]::Fill
            $form.Controls.Add($custom)
            $form.Show()
            [Windows.Forms.Application]::DoEvents()
            $grid = $custom.ConfView
            $grid.add_DataError({ param($sender, $eventArgs) throw $eventArgs.Exception })
            $baseCell = $grid[1, 1]
            Assert-Equal $baseCell.Value 1 'Initial custom part base'
            [void]$grid.Rows.Add(@('sentinel', 'unchanged'))
            $grid.EditMode = [Windows.Forms.DataGridViewEditMode]::EditProgrammatically
            $grid.CurrentCell = $baseCell
            if (!$grid.IsCurrentCellInEditMode -and !$grid.BeginEdit($true)) { throw 'Could not begin custom part edit' }
            Assert-Equal $grid.EditingControl.SelectedIndex 1 'Initial custom part selection with real handlers'
            Assert-Equal $grid.Rows.Count 3 'Starting custom part edit preserves rows'
            [void]$grid.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $baseCell.Value 1 'Unchanged custom part base'
            Assert-Equal $grid.Rows.Count 3 'Ending unchanged custom part edit preserves rows'
            $currentPart.basecode = '5701'
            $state.GetType().GetField('CurrentCustomPartsChipData', [Reflection.BindingFlags]'Instance,NonPublic').SetValue($state, $currentPart)
            if (!$grid.BeginEdit($true)) { throw 'Could not reopen custom part edit' }
            $grid.EditingControl.SelectedIndex = 0
            [void]$grid.EndEdit()
            [Windows.Forms.Application]::DoEvents()
            Assert-Equal $baseCell.Value 0 'Custom part selection committed'
            Assert-Equal $grid.Rows.Count 2 'Custom part selection rebuilds parameter rows'
            $cpd.CustomPartsChip = @()
            $custom.ConfigSelector_SelectedIndexChanged()
            if ($null -ne $baseCell.Value) { throw 'Empty custom parts must not select a base' }
        }
        finally {
            $form.Dispose()
            $custom.Dispose()
        }
    }
    finally {
        if ($mainWindow) { $mainWindow.Dispose() }
        $cpd.project, $cpd.runtime = $oldProject, $oldRuntime
        $cpd.VarietyChip, $cpd.CustomPartsChip = $oldVariety, $oldCustomParts
        $stateField.SetValue($null, $oldState)
        $mainWindowField.SetValue($null, $oldMainWindow)
    }

    $itemType = $assembly.GetType('MasaoPlus.Controls.ConfigList+ListItem')
    $cellType = $assembly.GetType('MasaoPlus.Controls.ConfigList+ListCell')
    $first = [Activator]::CreateInstance($itemType, @(0, 'same label'))
    $second = [Activator]::CreateInstance($itemType, @(1, 'same label'))
    $custom = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.Controls.CustomPartsConfigList'))
    $form = [Windows.Forms.Form]::new()
    try {
        $grid = $custom.ConfView
        $cell = [Activator]::CreateInstance($cellType)
        [void]$cell.Items.Add($first)
        [void]$cell.Items.Add($second)
        $cell.Value = 1
        $grid[1, 1] = $cell
        $cell.ReadOnly = $false
        $flags = [Reflection.BindingFlags]'Instance,NonPublic'
        $dirtyMethod = $custom.GetType().GetMethod('ConfView_CurrentCellDirtyStateChanged', $flags)
        $dirtyHandler = [Delegate]::CreateDelegate([EventHandler], $custom, $dirtyMethod)
        $grid.remove_CurrentCellDirtyStateChanged($dirtyHandler)
        $valueMethod = $custom.GetType().GetMethod('ConfView_CellValueChanged', $flags)
        $valueHandler = [Delegate]::CreateDelegate([Windows.Forms.DataGridViewCellEventHandler], $custom, $valueMethod)
        $grid.remove_CellValueChanged($valueHandler)
        $errors = [Collections.Generic.List[string]]::new()
        $onDataError = {
            param($sender, $eventArgs)
            $errors.Add($eventArgs.Exception.Message)
            $eventArgs.ThrowException = $false
        }.GetNewClosure()
        $grid.add_DataError($onDataError)
        $custom.Dock = [Windows.Forms.DockStyle]::Fill
        $form.Controls.Add($custom)
        $form.Show()
        [Windows.Forms.Application]::DoEvents()
        Assert-Equal $cell.FormattedValue 'same label' 'Translated part label'
        $grid.CurrentCell = $cell
        if (!$grid.BeginEdit($true)) { throw 'Could not edit custom part choice' }
        Assert-Equal $grid.EditingControl.SelectedIndex 1 'Initial custom part editor selection'
        $grid.EditingControl.SelectedIndex = 0
        [void]$grid.CommitEdit([Windows.Forms.DataGridViewDataErrorContexts]::Commit)
        [void]$grid.EndEdit()
        [Windows.Forms.Application]::DoEvents()
        Assert-Equal $errors.Count 0 'Custom part choice editing errors'
        Assert-Equal $cell.Value 0 'Duplicate translated part selection'
        $clone = $cell.Clone()
        Assert-Equal $clone.GetType() $cellType 'Indexed cell clone type'
    }
    finally {
        $form.Dispose()
        $custom.Dispose()
    }
    Write-Host 'Runtime localization checks passed.'
}
finally {
    [Globalization.CultureInfo]::CurrentUICulture = $originalCulture
}
