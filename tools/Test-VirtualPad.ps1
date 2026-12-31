param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
if (-not ('VirtualPadNativeCombo' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class VirtualPadNativeCombo
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    public struct Info
    {
        public int Size;
        public Rect Item, Button;
        public int ButtonState;
        public IntPtr Combo, Edit, List;
    }
    [DllImport("user32.dll")] public static extern bool GetComboBoxInfo(IntPtr handle, ref Info info);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr handle, out Rect rect);
}
'@
}
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$projectType = $assembly.GetType('MasaoPlus.Project')
$padType = $assembly.GetType('MasaoPlus.VirtualPad')
$subsystem = $assembly.GetType('MasaoPlus.Subsystem')
$global = $assembly.GetType('MasaoPlus.Global')
$flags = [Reflection.BindingFlags]'Static,Public,NonPublic'
$cpd = $global.GetField('cpd', $flags).GetValue($null)
$project = $projectType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\sample.spj'))
if ($null -eq $project -or $null -ne $project.VirtualPad) { throw 'Existing project did not load without a custom pad.' }
$cpd.project = $project
$cpd.runtime = $project.Runtime
$baseline = $subsystem::MakeHTMLCode(0)
if ($baseline.Contains('CanvasMasao.Game.pad = ')) { throw 'Unmodified project changes the default pad.' }

$project.VirtualPad = $padType::CreateDefault()
$project.VirtualPad.Buttons[0].Label = 'A"} ,] </script> 日本語'
$project.VirtualPad.Buttons[0].KeyCode = 65
$project.VirtualPad.Buttons[0].Points[0].X = 399
$project.VirtualPad.Background.A = 47
$project.VirtualPad.Rate = 0.63
$project.VirtualPad.AvoidAD = $true

$serializer = [System.Xml.Serialization.XmlSerializer]::new($projectType)
$writer = [IO.StringWriter]::new()
try {
    $serializer.Serialize($writer, $project)
    $xml = $writer.ToString()
}
finally { $writer.Dispose() }
$reader = [IO.StringReader]::new($xml)
try { $loaded = $serializer.Deserialize($reader) }
finally { $reader.Dispose() }
if ($loaded.VirtualPad.Buttons[0].Label -cne $project.VirtualPad.Buttons[0].Label -or
    $loaded.VirtualPad.Buttons[0].Points[0].X -ne 399 -or
    $loaded.VirtualPad.Background.A -ne 47 -or
    $loaded.VirtualPad.Rate -ne 0.63 -or !$loaded.VirtualPad.AvoidAD) {
    throw 'Virtual pad XML round trip failed.'
}

$html = $subsystem::MakeHTMLCode(0)
$match = [regex]::Match($html, 'CanvasMasao\.Game\.pad = ([^\r\n]+);')
if (!$match.Success -or $match.Index -gt $html.IndexOf('new JSMasao(')) { throw 'Pad must be configured before game initialization.' }
$outputPad = $match.Groups[1].Value | ConvertFrom-Json
if ($outputPad.chars[0] -cne $project.VirtualPad.Buttons[0].Label -or
    $outputPad.coords[0][0] -ne 399 -or $outputPad.codes[0] -ne 65 -or
    $outputPad.style.rate -ne 0.63 -or !$outputPad.avoidAD) {
    throw 'Generated JavaScript did not preserve the pad settings.'
}
if ($match.Value.Contains('</script>')) { throw 'A label escaped its script element.' }
$parseArgs = [object[]]@($html, $null)
$parseMethod = $padType.GetMethod('TryParseJavaScript', [Reflection.BindingFlags]'Static,Public')
if (!$parseMethod.Invoke($null, $parseArgs)) { throw 'Generated HTML did not yield a virtual pad.' }
$parsedPad = $parseArgs[1]
if ($parsedPad.Buttons[0].Label -cne $project.VirtualPad.Buttons[0].Label -or
    $parsedPad.Buttons[0].KeyCode -ne 65 -or $parsedPad.Buttons[0].Points[0].X -ne 399 -or
    $parsedPad.Background.A -ne 47 -or $parsedPad.Rate -ne 0.63 -or !$parsedPad.AvoidAD -or
    $parsedPad.BorderColor.R -ne $project.VirtualPad.BorderColor.R) {
    throw 'Virtual pad JavaScript parsing did not preserve the configuration.'
}
$standaloneJsArgs = [object[]]@($project.VirtualPad.ToJavaScript(), $null)
if (!$parseMethod.Invoke($null, $standaloneJsArgs) -or
    $standaloneJsArgs[1].Buttons[0].Label -cne $project.VirtualPad.Buttons[0].Label) {
    throw 'Standalone JavaScript did not yield a virtual pad.'
}
$missingPadArgs = [object[]]@('new JSMasao({});', $null)
if ($parseMethod.Invoke($null, $missingPadArgs)) { throw 'A source without a virtual pad must not produce one.' }
try {
    $invalidPadArgs = [object[]]@('CanvasMasao.Game.pad = { broken };', $null)
    $parseMethod.Invoke($null, $invalidPadArgs) | Out-Null
    $invalidPadRejected = $false
}
catch {
    $parseException = $_.Exception
    while ($null -ne $parseException.InnerException) { $parseException = $parseException.InnerException }
    if ($parseException -isnot [IO.InvalidDataException] -and
        $parseException -isnot [System.Text.Json.JsonException]) { throw }
    $invalidPadRejected = $true
}
if (!$invalidPadRejected) { throw 'Malformed virtual pad data must be rejected.' }
$project.VirtualPad.Enabled = $false
if ($subsystem::MakeHTMLCode(0) -cne $baseline) { throw 'Disabled pad must leave HTML unchanged.' }
$project.VirtualPad.Enabled = $true
$header = $cpd.runtime.DefaultConfigurations.HeaderHTML
try {
    foreach ($unsupported in @('<script>unsupported({', "<script>`nvar game = new JSMasao({")) {
        $cpd.runtime.DefaultConfigurations.HeaderHTML = $unsupported
        try {
            $null = $subsystem::MakeHTMLCode(0)
            throw 'Unsupported templates must fail instead of dropping the pad.'
        }
        catch [InvalidOperationException] { }
    }
}
finally { $cpd.runtime.DefaultConfigurations.HeaderHTML = $header }

$currentProject = $projectType::ParseXML((Join-Path $PSScriptRoot '..\projects\sample\game16.spj'))
$currentProject.VirtualPad = $project.VirtualPad
$cpd.project = $currentProject
$cpd.runtime = $currentProject.Runtime
$currentHtml = $subsystem::MakeHTMLCode(0)
if (!$currentHtml.Contains($project.VirtualPad.ToJavaScript()) -or
    $currentHtml.IndexOf('CanvasMasao.Game.pad = ') -gt $currentHtml.IndexOf('new JSMasao(')) {
    throw 'Current Canvas Masao output does not configure the pad before initialization.'
}
$cpd.project = $project
$cpd.runtime = $project.Runtime

$editorType = $assembly.GetType('MasaoPlus.Controls.VirtualPadEditor')
$localization = $assembly.GetType('MasaoPlus.Localization')
$localization.GetMethod('SetLanguage').Invoke($null, @('ja-JP'))
$editor = [Activator]::CreateInstance($editorType, $true)
try {
    $editor.Size = [Drawing.Size]::new(520, 220)
    $editor.CreateControl()
    $editorType.GetMethod('Bind').Invoke($editor, @())
    $instanceFlags = [Reflection.BindingFlags]'Instance,NonPublic'
    $canvas = $editorType.GetField('canvas', $instanceFlags).GetValue($editor)
    $getStyle = [Windows.Forms.Control].GetMethod('GetStyle', $instanceFlags)
    if (!$getStyle.Invoke($canvas, @([Windows.Forms.ControlStyles]::OptimizedDoubleBuffer))) {
        throw 'The canvas itself must be double-buffered to avoid flicker.'
    }
    $keyInput = $editorType.GetField('key', $instanceFlags).GetValue($editor)
    $buttonList = $editorType.GetField('buttons', $instanceFlags).GetValue($editor)
    if ($keyInput.DropDownStyle -ne [Windows.Forms.ComboBoxStyle]::DropDownList) { throw 'Keys must be selected rather than entered numerically.' }
    $changes = [int[]]@(0)
    $changeHandler = [EventHandler]{ $changes[0]++ }
    $editor.add_Changed($changeHandler)
    foreach ($case in @(@(65, 'A'), @(37, '←'), @(104, 'テンキー 8'), @(112, 'F1'), @(0, '未定義'), @(32, 'Space'), @(188, ','))) {
        $item = @($keyInput.Items | Where-Object { $_.ToString() -ceq $case[1] })
        if ($item.Count -ne 1) { throw "Expected a unique key option for $($case[1])." }
        $keyInput.SelectedItem = $item[0]
        if ($project.VirtualPad.Buttons[0].KeyCode -ne $case[0] -or !$buttonList.SelectedItem.ToString().Contains("($($case[1]))")) {
            throw "Selecting $($case[1]) did not assign key code $($case[0])."
        }
    }
    if ($changes[0] -ne 6) { throw 'Changing a key must mark the project as changed, without marking an unchanged selection.' }
    $writer = [IO.StringWriter]::new()
    try { $serializer.Serialize($writer, $project); $selectedXml = $writer.ToString() }
    finally { $writer.Dispose() }
    $reader = [IO.StringReader]::new($selectedXml)
    try { $selectedProject = $serializer.Deserialize($reader) }
    finally { $reader.Dispose() }
    if ($selectedProject.VirtualPad.Buttons[0].KeyCode -ne 188 -or
        (($selectedProject.VirtualPad.ToJavaScript() -replace '^CanvasMasao\.Game\.pad = ', '' -replace ';$', '') | ConvertFrom-Json).codes[0] -ne 188) {
        throw 'Selected key did not survive XML and JavaScript output.'
    }
    $project.VirtualPad.Buttons[0].KeyCode = 255
    $beforeBind = $changes[0]
    $editorType.GetMethod('Bind').Invoke($editor, @())
    if ($keyInput.SelectedItem.ToString() -cne '対応キー不明（コード 255）' -or
        $project.VirtualPad.Buttons[0].KeyCode -ne 255 -or $changes[0] -ne $beforeBind) {
        throw 'Binding an unknown legacy key must preserve it without marking the project changed.'
    }
    $unknownWidth = [Windows.Forms.TextRenderer]::MeasureText($keyInput.SelectedItem.ToString(), $keyInput.Font,
        [Drawing.Size]::Empty, [Windows.Forms.TextFormatFlags]'SingleLine,NoPadding').Width
    if ($keyInput.Width -lt $unknownWidth + [Windows.Forms.SystemInformation]::VerticalScrollBarWidth) {
        throw 'The unknown key name does not fit in the combo box.'
    }
    $buttonList.SelectedIndex = 1
    if ($keyInput.SelectedItem.ToString() -cne 'Z') { throw 'Selecting a different button did not update its key.' }
    $buttonList.SelectedIndex = 0
    if ($keyInput.SelectedItem.ToString() -cne '対応キー不明（コード 255）' -or $project.VirtualPad.Buttons[0].KeyCode -ne 255) {
        throw 'Switching buttons lost an unknown key code.'
    }
    $writer = [IO.StringWriter]::new()
    try { $serializer.Serialize($writer, $project); $unknownXml = $writer.ToString() }
    finally { $writer.Dispose() }
    $reader = [IO.StringReader]::new($unknownXml)
    try { $unknownProject = $serializer.Deserialize($reader) }
    finally { $reader.Dispose() }
    if ($unknownProject.VirtualPad.Buttons[0].KeyCode -ne 255 -or
        (($unknownProject.VirtualPad.ToJavaScript() -replace '^CanvasMasao\.Game\.pad = ', '' -replace ';$', '') | ConvertFrom-Json).codes[0] -ne 255) {
        throw 'Unknown key code did not survive XML and JavaScript output.'
    }
    $keyInput.SelectedItem = @($keyInput.Items | Where-Object { $_.ToString() -ceq 'A' })[0]
    if ($project.VirtualPad.Buttons[0].KeyCode -ne 65) { throw 'Selecting a known key did not replace the unknown value.' }

    $properties = $editorType.GetField('properties', $instanceFlags).GetValue($editor)
    $labelInput = $editorType.GetField('label', $instanceFlags).GetValue($editor)
    $properties.Size = [Drawing.Size]::new(180, 400)
    $properties.CreateControl()
    $minimumKeyWidth = [int][Math]::Round(240 * $editor.DeviceDpi / 96.0)
    if ($keyInput.Width -lt $minimumKeyWidth) { throw 'The key selection control is too narrow.' }
    $originalLabel = $labelInput.Text
    $labelInput.Text = 'Very long button label for sizing'
    $buttonText = $buttonList.SelectedItem.ToString()
    $textFlags = [Windows.Forms.TextFormatFlags]'SingleLine,NoPadding'
    $selectedWidth = [Windows.Forms.TextRenderer]::MeasureText($buttonText, $buttonList.Font, [Drawing.Size]::Empty, $textFlags).Width
    if ($buttonList.Width -lt $selectedWidth + [Windows.Forms.SystemInformation]::VerticalScrollBarWidth) {
        throw 'The selected button text does not fit in the combo box.'
    }
    $properties.PerformLayout()
    if (-not $properties.HorizontalScroll.Visible) { throw 'The widened combo box cannot be scrolled into view.' }
    $dropDown = [Windows.Forms.ComboBox].GetMethod('OnDropDown', $instanceFlags)
    $dropDown.Invoke($buttonList, @([EventArgs]::Empty))
    if ($buttonList.DropDownWidth -lt $selectedWidth + [Windows.Forms.SystemInformation]::VerticalScrollBarWidth) {
        throw 'The expanded button list does not fit its longest item.'
    }
    $buttonList.SelectedIndex = 1
    $dropDown.Invoke($buttonList, @([EventArgs]::Empty))
    if ($buttonList.DropDownWidth -lt $selectedWidth + [Windows.Forms.SystemInformation]::VerticalScrollBarWidth) {
        throw 'An unselected long button name does not fit in the expanded list.'
    }
    $buttonList.SelectedIndex = 0
    $dropDown.Invoke($keyInput, @([EventArgs]::Empty))
    foreach ($item in $keyInput.Items) {
        $itemWidth = [Windows.Forms.TextRenderer]::MeasureText($item.ToString(), $keyInput.Font, [Drawing.Size]::Empty, $textFlags).Width
        if ($keyInput.DropDownWidth -lt $itemWidth + [Windows.Forms.SystemInformation]::VerticalScrollBarWidth) {
            throw "Key list item '$item' does not fit."
        }
    }
    $labelInput.Text = 'A'
    $properties.Size = [Drawing.Size]::new(300, 400)
    $properties.PerformLayout()
    if ($properties.HorizontalScroll.Visible) { throw 'Short selections unnecessarily require horizontal scrolling.' }
    $labelInput.Text = $originalLabel
    $properties.Size = [Drawing.Size]::new(450, 400)
    if ($keyInput.Width -lt 400) { throw 'Combo boxes did not expand when the sidebar was widened.' }

    $hostForm = [Windows.Forms.Form]::new()
    $largeFont = [Drawing.Font]::new($keyInput.Font.FontFamily, $keyInput.Font.Size * 1.6, $keyInput.Font.Style)
    try {
        $hostForm.ClientSize = [Drawing.Size]::new(80, 400)
        $hostForm.Controls.Add($properties)
        $null = $hostForm.Handle
        foreach ($useLargeFont in @($false, $true)) {
            if ($useLargeFont) { $keyInput.Font = $largeFont }
            $comboInfo = [VirtualPadNativeCombo+Info]::new()
            $comboInfo.Size = [Runtime.InteropServices.Marshal]::SizeOf($comboInfo)
            if (-not [VirtualPadNativeCombo]::GetComboBoxInfo($keyInput.Handle, [ref]$comboInfo)) {
                throw 'Could not inspect the native key dropdown.'
            }
            $keyInput.DroppedDown = $true
            $listRect = [VirtualPadNativeCombo+Rect]::new()
            if (-not [VirtualPadNativeCombo]::GetWindowRect($comboInfo.List, [ref]$listRect)) {
                throw 'Could not measure the native key dropdown.'
            }
            $listHeight = $listRect.Bottom - $listRect.Top
            if ($listHeight -lt 9 * $keyInput.ItemHeight -or $listHeight -gt 10 * $keyInput.ItemHeight + 4) {
                throw "Key dropdown height $listHeight does not show approximately ten items."
            }
            $longestKey = ($keyInput.Items | ForEach-Object {
                [Windows.Forms.TextRenderer]::MeasureText($_.ToString(), $keyInput.Font, [Drawing.Size]::Empty, $textFlags).Width
            } | Measure-Object -Maximum).Maximum
            $listWidth = $listRect.Right - $listRect.Left
            if ($listWidth -lt $keyInput.Width -or
                $listWidth -lt $longestKey + [Windows.Forms.SystemInformation]::VerticalScrollBarWidth) {
                throw 'The native key dropdown clips its longest item.'
            }
            $keyInput.DroppedDown = $false
        }
    }
    finally {
        $keyInput.DroppedDown = $false
        $keyInput.ResetFont()
        $largeFont.Dispose()
        $hostForm.Controls.Remove($properties)
        $hostForm.Dispose()
    }

    $localization.GetMethod('SetLanguage').Invoke($null, @('en-US'))
    $englishEditor = [Activator]::CreateInstance($editorType, $true)
    try {
        $englishEditor.GetType().GetMethod('Bind').Invoke($englishEditor, @())
        $englishKey = $editorType.GetField('key', $instanceFlags).GetValue($englishEditor)
        if (@($englishKey.Items | Where-Object { $_.ToString() -ceq 'Numpad 8' }).Count -ne 1) {
            throw 'The key list must use the active UI language.'
        }
        $englishReset = $editorType.GetField('resetButton', $instanceFlags).GetValue($englishEditor)
        if ($englishReset.Text -cne 'Reset all') { throw 'The reset button must use the active UI language.' }
    }
    finally { $englishEditor.Dispose() }
    $localization.GetMethod('SetLanguage').Invoke($null, @('ja-JP'))
    $selectionEvents = [int[]]@(0)
    $handler = [EventHandler]{ $selectionEvents[0]++ }
    $buttonList.add_SelectedIndexChanged($handler)
    $onDown = [Windows.Forms.Control].GetMethod('OnMouseDown', $instanceFlags)
    $onMove = [Windows.Forms.Control].GetMethod('OnMouseMove', $instanceFlags)
    $onUp = [Windows.Forms.Control].GetMethod('OnMouseUp', $instanceFlags)
    $onKeyDown = [Windows.Forms.Control].GetMethod('OnKeyDown', $instanceFlags)
    $before = $project.VirtualPad.Buttons[0].Points[0].X
    $onDown.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 1, 460, 110, 0)))
    $onKeyDown.Invoke($canvas, @([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Right)))
    if ($project.VirtualPad.Buttons[0].Points[0].X -ne $before) { throw 'Keyboard input must not interrupt a drag.' }
    $onMove.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 0, 470, 115, 0)))
    $onMove.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 0, 475, 120, 0)))
    $onMove.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 0, 470, 115, 0)))
    $onUp.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 1, 470, 115, 0)))
    if ($project.VirtualPad.Buttons[0].Points[0].X -ne $before + 10) { throw 'Dragging the pad button did not update its coordinates.' }
    if ($selectionEvents[0] -ne 0) { throw 'Dragging rebuilt the button selector.' }
    $x = $editorType.GetField('x', $instanceFlags).GetValue($editor)
    $y = $editorType.GetField('y', $instanceFlags).GetValue($editor)
    $vertexX = $editorType.GetField('vertexX', $instanceFlags).GetValue($editor)
    $vertexY = $editorType.GetField('vertexY', $instanceFlags).GetValue($editor)
    if ($x.Value -ne ($project.VirtualPad.Buttons[0].Points | Measure-Object X -Minimum).Minimum -or
        $vertexX.Value -ne $project.VirtualPad.Buttons[0].Points[0].X) {
        throw 'Dragging did not update the coordinate controls.'
    }
    $rightBefore = $project.VirtualPad.Buttons[0].Points[1].X
    $onDown.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 1, 510, 185, 0)))
    $onMove.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 0, 495, 165, 0)))
    $onUp.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 1, 495, 165, 0)))
    if ($project.VirtualPad.Buttons[0].Points[1].X -ne $rightBefore - 15) { throw 'Resizing did not update the button geometry.' }
    if ($selectionEvents[0] -ne 0) { throw 'Resizing rebuilt the button selector.' }
    $x.Value = 100
    if (($project.VirtualPad.Buttons[0].Points | Measure-Object X -Minimum).Minimum -ne 100) { throw 'Numeric coordinates did not update the button.' }
    if ($vertexX.Value -ne $project.VirtualPad.Buttons[0].Points[0].X) { throw 'Numeric coordinates did not update the vertex display.' }

    $isInputKey = $canvas.GetType().GetMethod('IsInputKey', $instanceFlags)
    if (!$getStyle.Invoke($canvas, @([Windows.Forms.ControlStyles]::Selectable))) { throw 'The canvas must accept keyboard focus.' }
    $otherButtonX = $project.VirtualPad.Buttons[1].Points[0].X
    foreach ($case in @(@('Left', -1, 0), @('Right', 1, 0), @('Up', 0, -1), @('Down', 0, 1))) {
        $keyCode = [Windows.Forms.Keys]$case[0]
        if (!$isInputKey.Invoke($canvas, @($keyCode))) { throw "$keyCode is not routed to the canvas." }
        $beforePoints = @($project.VirtualPad.Buttons[0].Points | ForEach-Object { [Drawing.Point]::new($_.X, $_.Y) })
        $beforeChanges = $changes[0]
        $args = [Windows.Forms.KeyEventArgs]::new($keyCode)
        $onKeyDown.Invoke($canvas, @($args))
        for ($i = 0; $i -lt $beforePoints.Count; $i++) {
            $point = $project.VirtualPad.Buttons[0].Points[$i]
            if ($point.X -ne $beforePoints[$i].X + $case[1] -or $point.Y -ne $beforePoints[$i].Y + $case[2]) {
                throw "$keyCode did not move every vertex by one pixel."
            }
        }
        if (!$args.Handled -or $changes[0] -ne $beforeChanges + 1 -or $selectionEvents[0] -ne 0 -or
            $project.VirtualPad.Buttons[1].Points[0].X -ne $otherButtonX -or
            $x.Value -ne ($project.VirtualPad.Buttons[0].Points | Measure-Object X -Minimum).Minimum -or
            $y.Value -ne ($project.VirtualPad.Buttons[0].Points | Measure-Object Y -Minimum).Minimum -or
            $vertexX.Value -ne $project.VirtualPad.Buttons[0].Points[0].X -or
            $vertexY.Value -ne $project.VirtualPad.Buttons[0].Points[0].Y) {
            throw "$keyCode did not update the selected button and its controls correctly."
        }
    }
    $beforeX = $project.VirtualPad.Buttons[0].Points[0].X
    $beforeChanges = $changes[0]
    $args = [Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]'Control,Right')
    $onKeyDown.Invoke($canvas, @($args))
    if ($args.Handled -or $changes[0] -ne $beforeChanges -or $project.VirtualPad.Buttons[0].Points[0].X -ne $beforeX) {
        throw 'Modified arrow keys must not move the button.'
    }
    $onKeyDown.Invoke($canvas, @([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Right)))
    $writer = [IO.StringWriter]::new()
    try { $serializer.Serialize($writer, $project); $movedXml = $writer.ToString() }
    finally { $writer.Dispose() }
    $reader = [IO.StringReader]::new($movedXml)
    try { $movedProject = $serializer.Deserialize($reader) }
    finally { $reader.Dispose() }
    $movedPad = ($project.VirtualPad.ToJavaScript() -replace '^CanvasMasao\.Game\.pad = ', '' -replace ';$', '') | ConvertFrom-Json
    if ($movedProject.VirtualPad.Buttons[0].Points[0].X -ne $beforeX + 1 -or $movedPad.coords[0][0] -ne $beforeX + 1) {
        throw 'Keyboard movement was not preserved in XML and JavaScript output.'
    }
    $onKeyDown.Invoke($canvas, @([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Left)))
    $savedPointX = $project.VirtualPad.Buttons[0].Points[1].X
    try {
        $project.VirtualPad.Buttons[0].Points[1].X = [int]::MaxValue
        $beforeChanges = $changes[0]
        $onKeyDown.Invoke($canvas, @([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Right)))
        if ($changes[0] -ne $beforeChanges -or $project.VirtualPad.Buttons[0].Points[0].X -ne $beforeX -or
            $project.VirtualPad.Buttons[0].Points[1].X -ne [int]::MaxValue) {
            throw 'Keyboard movement must not overflow a vertex coordinate.'
        }
    }
    finally { $project.VirtualPad.Buttons[0].Points[1].X = $savedPointX }

    $enabled = $editorType.GetField('enabled', $instanceFlags).GetValue($editor)
    $enabled.Checked = $false
    $beforeChanges = $changes[0]
    $onKeyDown.Invoke($canvas, @([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Right)))
    if ($changes[0] -ne $beforeChanges -or $project.VirtualPad.Buttons[0].Points[0].X -ne $beforeX) {
        throw 'Keyboard input must not move a disabled pad.'
    }
    $enabled.Checked = $true
    if ($project.VirtualPad.Buttons[0].Points[0].X -ne 100) { throw 'Disabling the pad discarded the edited layout.' }
    $onDown.Invoke($canvas, @([Windows.Forms.MouseEventArgs]::new('Left', 1, 11, 11, 0)))
    if ($null -ne $editorType.GetField('selected', $instanceFlags).GetValue($editor)) { throw 'Clicking empty canvas did not clear the selection.' }
    $beforeChanges = $changes[0]
    $onKeyDown.Invoke($canvas, @([Windows.Forms.KeyEventArgs]::new([Windows.Forms.Keys]::Right)))
    if ($changes[0] -ne $beforeChanges -or $project.VirtualPad.Buttons[0].Points[0].X -ne $beforeX) {
        throw 'Keyboard input must not move a button when none is selected.'
    }

    $resetButton = $editorType.GetField('resetButton', $instanceFlags).GetValue($editor)
    if ($resetButton.Text -cne 'すべて初期化') { throw 'The reset button must be visible in Japanese.' }
    $previousPad = $project.VirtualPad
    $project.VirtualPad = $null
    $editorType.GetMethod('Bind').Invoke($editor, @())
    if ($resetButton.Enabled) { throw 'Reset must be unavailable when the project has no custom pad.' }
    $project.VirtualPad = $previousPad
    $previousPad.Buttons[0].Label = 'Custom'
    $previousPad.Buttons[0].KeyCode = 255
    $previousPad.Buttons.Add($padType::Rectangle('Extra', 65, 1, 2, 3, 4))
    $previousPad.Background.R = 11
    $previousPad.ButtonColor.G = 12
    $previousPad.ActiveColor.B = 13
    $previousPad.TextColor.A = 14
    $previousPad.BorderColor.R = 15
    $previousPad.Rate = 1.5
    $previousPad.AvoidAD = $true
    $editorType.GetMethod('Bind').Invoke($editor, @())
    $buttonList.SelectedIndex = 1
    $colorsInput = $editorType.GetField('colors', $instanceFlags).GetValue($editor)
    $colorsInput.SelectedIndex = 1
    $resetPad = $editorType.GetMethod('ResetPad', $instanceFlags)
    $beforeChanges = $changes[0]
    $resetPad.Invoke($editor, @())
    $defaultPad = $padType::CreateDefault()
    if ([object]::ReferenceEquals($project.VirtualPad, $previousPad) -or
        $project.VirtualPad.ToJavaScript() -cne $defaultPad.ToJavaScript() -or
        !$project.VirtualPad.Enabled -or $changes[0] -ne $beforeChanges + 1) {
        throw 'Reset did not replace all custom pad settings with defaults and mark the project changed.'
    }
    $rateInput = $editorType.GetField('rate', $instanceFlags).GetValue($editor)
    $avoidAdInput = $editorType.GetField('avoidAd', $instanceFlags).GetValue($editor)
    $alphaInput = $editorType.GetField('alpha', $instanceFlags).GetValue($editor)
    $colorButton = $editorType.GetField('colorButton', $instanceFlags).GetValue($editor)
    if ($buttonList.Items.Count -ne $defaultPad.Buttons.Count -or $buttonList.SelectedIndex -ne 0 -or
        $keyInput.SelectedItem.ToString() -cne 'X' -or
        $x.Value -ne $defaultPad.Buttons[0].Points[0].X -or $y.Value -ne $defaultPad.Buttons[0].Points[0].Y -or
        $vertexX.Value -ne $defaultPad.Buttons[0].Points[0].X -or
        $vertexY.Value -ne $defaultPad.Buttons[0].Points[0].Y -or
        $rateInput.Value -ne [decimal]$defaultPad.Rate -or $avoidAdInput.Checked -or
        $alphaInput.Value -ne $defaultPad.ButtonColor.A -or
        $colorButton.BackColor.ToArgb() -ne [Drawing.Color]::FromArgb($defaultPad.ButtonColor.R, $defaultPad.ButtonColor.G, $defaultPad.ButtonColor.B).ToArgb()) {
        throw 'Reset did not refresh the pad property controls.'
    }
    $writer = [IO.StringWriter]::new()
    try { $serializer.Serialize($writer, $project); $resetXml = $writer.ToString() }
    finally { $writer.Dispose() }
    $reader = [IO.StringReader]::new($resetXml)
    try { $resetProject = $serializer.Deserialize($reader) }
    finally { $reader.Dispose() }
    if ($resetProject.VirtualPad.ToJavaScript() -cne $defaultPad.ToJavaScript() -or
        !$subsystem::MakeHTMLCode(0).Contains($defaultPad.ToJavaScript())) {
        throw 'Reset settings were not preserved in XML and HTML output.'
    }
    $enabled.Checked = $false
    $project.VirtualPad.Rate = 2.0
    if (!$resetButton.Enabled) { throw 'Reset must remain available for an existing disabled pad.' }
    $beforeChanges = $changes[0]
    $resetPad.Invoke($editor, @())
    if ($project.VirtualPad.Enabled -or $enabled.Checked -or
        $project.VirtualPad.ToJavaScript() -cne $defaultPad.ToJavaScript() -or $changes[0] -ne $beforeChanges + 1 -or
        $subsystem::MakeHTMLCode(0).Contains('CanvasMasao.Game.pad = ')) {
        throw 'Reset of a disabled pad did not preserve its disabled state.'
    }
}
finally { $editor.Dispose() }

$mainWindowType = $assembly.GetType('MasaoPlus.MainWindow')
$savedRuntime = $cpd.runtime
try {
    $cpd.runtime = $null
    $mainWindow = [Activator]::CreateInstance($mainWindowType, $true)
}
finally { $cpd.runtime = $savedRuntime }
try {
    $mainWindow.Size = [Drawing.Size]::new(900, 600)
    $null = $mainWindow.Handle
    $split = $mainWindowType.GetField('MainSplit', $instanceFlags).GetValue($mainWindow)
    $sideTabs = $mainWindowType.GetField('SideTab', $instanceFlags).GetValue($mainWindow)
    $editTabs = $mainWindowType.GetField('EditTab', $instanceFlags).GetValue($mainWindow)
    $padPage = $mainWindowType.GetField('virtualPadPropertiesPage', $instanceFlags).GetValue($mainWindow)
    $padEditor = $mainWindowType.GetField('virtualPadEditor', $instanceFlags).GetValue($mainWindow)
    $padProperties = $padEditor.PropertiesPanel
    $padKey = $editorType.GetField('key', $instanceFlags).GetValue($padEditor)
    $null = $sideTabs.Handle
    foreach ($reverse in @($false, $true)) {
        $sideTabs.SelectedIndex = 0
        if ($reverse) {
            $editTabs.Parent = $split.Panel1
            $sideTabs.Parent = $split.Panel2
            $split.SplitterDistance = $split.ClientSize.Width - $split.SplitterWidth - 185
        }
        else {
            $split.SplitterDistance = 185
        }
        $sideTabs.SelectedTab = $padPage
        $padProperties.PerformLayout()
        if ($sideTabs.ClientSize.Width -lt $padEditor.PreferredPropertiesWidth -or
            $padKey.Right + $padKey.Margin.Right -gt $padProperties.ClientSize.Width) {
            throw "Virtual pad key control does not fit in the $(if ($reverse) { 'right' } else { 'left' }) sidebar."
        }
    }
}
finally { $mainWindow.Dispose() }

Write-Host 'Virtual pad tests passed.'
