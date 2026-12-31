param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$flags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
function New-Object2([type]$type) { return , [Activator]::CreateInstance($type, $true) }
function Get-Field($target, $name) {
    $type = if ($target -is [type]) { $target } else { $target.GetType() }
    return $type.GetField($name, $flags)
}
function Get-Value($target, $name) {
    return (Get-Field $target $name).GetValue($(if ($target -is [type]) { $null } else { $target }))
}
function Set-Value($target, $name, $value) {
    (Get-Field $target $name).SetValue($(if ($target -is [type]) { $null } else { $target }), $value)
}

$configType = $assembly.GetType('MasaoPlus.Config')
$serializer = [Xml.Serialization.XmlSerializer]::new($configType)
$oldSettings = [IO.StringReader]::new('<Config><draw /></Config>')
try { $config = $serializer.Deserialize($oldSettings) } finally { $oldSettings.Dispose() }
if (!$config.draw.ObjectPreview) { throw 'Existing settings should leave object preview enabled by default.' }
$config.draw.ObjectPreview = $false
$settingsXml = [IO.StringWriter]::new()
try {
    $serializer.Serialize($settingsXml, $config)
    $reader = [IO.StringReader]::new($settingsXml.ToString())
    try { $restoredConfig = $serializer.Deserialize($reader) } finally { $reader.Dispose() }
} finally { $settingsXml.Dispose() }
if ($restoredConfig.draw.ObjectPreview) { throw 'Disabled object preview setting did not persist.' }
$settingsDialog = New-Object2 ($assembly.GetType('MasaoPlus.SideConfig'))
try {
    $previewCheckbox = Get-Value $settingsDialog 'ObjectPreview'
    if (!$previewCheckbox -or $previewCheckbox.Parent.Name -ne 'tabPage2' -or !$previewCheckbox.Text) {
        throw 'Object preview setting is missing from the graphical designer tab.'
    }
} finally { $settingsDialog.Dispose() }

$preview = $assembly.GetType('MasaoPlus.ObjectAnimationPreview')
$kindType = $assembly.GetType('MasaoPlus.ObjectAnimationPreview+Kind')
$chipsType = $assembly.GetType('MasaoPlus.ChipsData')
$chipType = $assembly.GetType('MasaoPlus.ChipData')
$kindMethod = $preview.GetMethod('GetKind', $flags)
$frameMethod = $preview.GetMethod('GetFrame', $flags)
function Check-Kind($character, $code, $relation, $value, $expected) {
    $chips = New-Object2 $chipsType
    $chips.character = $character
    $chips.code = $code
    $chips.relation = $relation
    $chip = New-Object2 $chipType
    $chip.value = $value
    if ($kindMethod.Invoke($null, @($chips, $chip)).ToString() -ne $expected) {
        throw "Wrong animation kind for $character/$code/$value"
    }
}
Check-Kind 'Y' '89' $null $null 'WaterPlant'
Check-Kind $null '55' $null $null 'Candle'
Check-Kind '9' '57' $null $null 'Coin'
Check-Kind $null '57' $null $null 'Coin'
foreach ($code in 107..116 + @(121)) {
    Check-Kind $null "$code" $null $null 'QuestionBlock'
}
Check-Kind 'k' '107' 'coin1' '1' 'QuestionBlock'
Check-Kind 'k' '107' 'coin1' '0' 'QuestionBlock'
Check-Kind 'l' '108' 'coin3' '1' 'QuestionBlock'
Check-Kind 'k' '107' 'coin1' '22' 'QuestionBlock'
Check-Kind 'l' '108' 'coin3' '2' 'FallingPlatform'
foreach ($number in 22, 23, 24, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 87, 88, 89, 91, 92, 93, 94, 95, 182) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'QuestionBlock'
    Check-Kind $null "$(1000 + $number)" $null $null 'QuestionBlock'
}
foreach ($number in 47..52 + 63..66) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'FireWall'
    Check-Kind $null "$(1000 + $number)" $null $null 'FireWall'
}
foreach ($number in 127..130) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'ArtificialSun'
    Check-Kind $null "$(1000 + $number)" $null $null 'ArtificialSun'
}
foreach ($number in 131, 132, 142, 143, 144, 145) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'FireRing'
    Check-Kind $null "$(1000 + $number)" $null $null 'FireRing'
}
foreach ($number in 133, 134, 135, 136, 137) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'MovingSemicircle'
    Check-Kind $null "$(1000 + $number)" $null $null 'MovingSemicircle'
}
foreach ($number in 171, 172) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'BouncingCircle'
    Check-Kind $null "$(1000 + $number)" $null $null 'BouncingCircle'
}
foreach ($number in 146, 147, 150) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'Dossunsun'
    Check-Kind $null "$(1000 + $number)" $null $null 'Dossunsun'
}
foreach ($number in 249, 250) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'FallingKey'
    Check-Kind $null "$(1000 + $number)" $null $null 'FallingKey'
}
foreach ($number in 247, 248, 251, 252) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'KeyDoor'
    Check-Kind $null "$(1000 + $number)" $null $null 'KeyDoor'
}
Check-Kind 'k' '107' 'coin1' '43' 'QuestionBlock'
Check-Kind 'l' '108' 'coin3' '43' 'QuestionBlock'
Check-Kind '8' '56' $null $null 'FaceStar'
Check-Kind $null '56' $null $null 'FaceStar'
Check-Kind 'U' '85' 'Fire1' '1008' 'FaceStar'
Check-Kind $null '2008' $null $null 'FaceStar'
Check-Kind $null '2098' $null $null 'None'
Check-Kind 'U' '85' 'Fire1' '1009' 'Coin'
Check-Kind 'k' '107' 'coin1' '1009' 'Coin'
Check-Kind $null '2009' $null $null 'Coin'
Check-Kind 'U' '85' 'Fire1' '1090' 'None'
Check-Kind $null '2090' $null $null 'None'
foreach ($number in 211, 212, 217, 218) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'SwitchStatic'
    Check-Kind $null "$(1000 + $number)" $null $null 'SwitchStatic'
}
Check-Kind 'H' '72' $null $null 'PoppieUpDown'
Check-Kind 'U' '85' 'Fire1' '1007' 'Candle'
Check-Kind $null '1158' $null $null 'Goal'
Check-Kind 'B' '66' $null $null 'Turtle'
Check-Kind $null '67' $null $null 'Turtle'
Check-Kind 'D' '68' $null $null 'Turtle'
Check-Kind '{' '123' $null $null 'ChasingTurtle'
Check-Kind $null '123' $null $null 'ChasingTurtle'
Check-Kind 'G' '71' $null $null 'Hinorarashi'
Check-Kind $null '71' $null $null 'Hinorarashi'
Check-Kind $null '5100' $null $null 'Turtle'
Check-Kind $null '5110' $null $null 'Turtle'
Check-Kind $null '6200' $null $null 'ChasingTurtle'
Check-Kind $null '5400' $null $null 'Hinorarashi'
Check-Kind $null '5500' $null $null 'PoppieUpDown'
foreach ($number in 1..5) { Check-Kind 'E' '69' 'PikachiA' "$number" 'Pikachie' }
foreach ($code in '5200', '5201', '5202', '5203') { Check-Kind $null $code $null $null 'Pikachie' }
Check-Kind '}' '125' $null $null 'ChasingPikachie'
Check-Kind $null '6400' $null $null 'ChasingPikachie'
foreach ($number in 1..5) { Check-Kind 'O' '79' 'MaririA' "$number" 'Mariri' }
foreach ($number in 1..9) { Check-Kind 'P' '80' 'YachamoA' "$number" 'Yachamo' }
foreach ($number in 1..9) { Check-Kind 'F' '70' 'ChikorinA' "$number" 'Chikorin' }
foreach ($code in '5700', '5701', '5702', '5703', '5704', '5710', '5711', '5720', '5725') {
    Check-Kind $null $code $null $null 'Yachamo'
}
Check-Kind 'Q' '81' 'MizutaroA' '5' 'Mizutaro'
foreach ($number in 1..5) {
    Check-Kind 'R' '82' 'AirmsA' "$number" 'Airms'
    Check-Kind 'W' '87' 'TaikingA' "$number" 'Taiking'
    Check-Kind 'X' '88' 'KuragessoA' "$number" 'Kuragesso'
}
foreach ($number in 0..4) { Check-Kind $null "$(5800 + $number)" $null $null 'Mizutaro' }
foreach ($code in '6000', '6050', '6060', '6070', '6080') { Check-Kind $null $code $null $null 'Taiking' }
foreach ($code in '6100', '6150', '6160', '6170', '6180') { Check-Kind $null $code $null $null 'Kuragesso' }
Check-Kind 'S' '83' 'GrounderA' '1' 'BossGrounderEruption'
Check-Kind 'S' '83' 'GrounderA' '2' 'BossGrounderTurtle'
Check-Kind 'S' '83' 'GrounderA' '3' 'BossGrounderHinorarashi'
Check-Kind 'S' '83' 'GrounderA' '4' 'BossGrounderMariri'
Check-Kind 'S' '83' 'GrounderA' '5' 'BossGrounderCannon'
Check-Kind 'T' '84' 'KaioleA' '2' 'BossKaioleBubble'
Check-Kind 'T' '84' 'KaioleA' '3' 'BossKaioleWhirlpool'
Check-Kind 'T' '84' 'KaioleA' '4' 'BossKaioleRapid'
Check-Kind $null '84' 'KaioleA' '5' 'BossKaioleHurricane'
Check-Kind 'T' '84' 'KaioleA' '6' 'BossKaioleRotate'
Check-Kind 'T' '84' 'KaioleA' '1' 'BossKaioleWave'
Check-Kind 'T' '84' 'KaioleA' '8' 'BossKaioleStraightWave'
Check-Kind 'T' '84' 'KaioleA' '7' 'None'
Check-Kind 'Z' '90' 'SenkuuzaA' '1' 'BossSenkuuzaGrenade'
Check-Kind 'Z' '90' 'SenkuuzaA' '5' 'BossSenkuuzaMeteor'
Check-Kind 'Z' '90' 'SenkuuzaA' '2' 'BossSenkuuzaBarrier'
Check-Kind 'Z' '90' 'SenkuuzaA' '3' 'BossSenkuuzaFastBarrier'
Check-Kind 'Z' '90' 'SenkuuzaA' '4' 'BossSenkuuzaJumpBarrier'
Check-Kind 'Z' '90' 'SenkuuzaA' '6' 'BossSenkuuzaRotate'
Check-Kind 'Z' '90' 'SenkuuzaA' '7' 'BossSenkuuzaFastRotate'
Check-Kind 'Z' '90' 'SenkuuzaA' '8' 'BossSenkuuzaJumpRotate'
Check-Kind 'K' '75' 'VMovFloor' '1' 'VerticalPlatform'
Check-Kind 'L' '76' 'HMovFloor' '1' 'HorizontalPlatform'
Check-Kind 'M' '77' 'DMovFloor' '1' 'DoublePlatform'
Check-Kind 'K' '75' 'VMovFloor' '2' 'FallingPlatform'
Check-Kind 'K' '75' 'VMovFloor' '4' 'CounterclockwisePlatform'
Check-Kind $null '1005' $null $null 'ClockwisePlatform'
Check-Kind 'K' '75' 'VMovFloor' '205' 'SwitchUp'
Check-Kind $null '1210' $null $null 'SwitchLongRight'
Check-Kind 'U' '85' 'Fire1' '1' 'FireBar'
Check-Kind 'V' '86' 'Fire2' '1' 'FireBar'
Check-Kind 'U' '85' $null $null 'FireBar'
Check-Kind $null '86' $null $null 'FireBar'
Check-Kind 'U' '85' 'Fire1' '2' 'FallingPlatform'
Check-Kind 'U' '85' 'Fire1' '56' 'Volcano'
Check-Kind 'U' '85' 'Fire1' '57' 'InverseVolcano'
Check-Kind $null '1056' $null $null 'Volcano'
Check-Kind $null '1057' $null $null 'InverseVolcano'
foreach ($number in 18, 19, 20, 32, 33, 219, 226, 227, 234) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'FireBar'
    Check-Kind $null "$(1000 + $number)" $null $null 'FireBar'
}
Check-Kind $null '1035' $null $null 'QuestionBlock'
Check-Kind 'N' '78' 'Dossunsun' '1' 'Dossunsun'
Check-Kind 'I' '73' 'PoppieA' '1' 'PoppieStraight'
Check-Kind 'I' '73' 'PoppieA' '2' 'PoppieFire'
Check-Kind $null '5520' $null $null 'PoppieFire'
Check-Kind 'I' '73' 'PoppieA' '3' 'PoppieFire3'
Check-Kind $null '5530' $null $null 'PoppieFire3'
Check-Kind 'U' '85' 'Fire1' '62' 'None'
Check-Kind $null '1062' $null $null 'None'
Check-Kind 'I' '73' 'PoppieA' '4' 'PoppieBubble'
Check-Kind $null '5540' $null $null 'PoppieBubble'
Check-Kind 'I' '73' 'PoppieA' '5' 'PoppieHurricane'
Check-Kind $null '5550' $null $null 'PoppieHurricane'
Check-Kind 'J' '74' $null $null 'PoppieStraight'
Check-Kind $null '5510' $null $null 'PoppieStraight'
foreach ($number in 2, 3) { Check-Kind 'U' '85' 'Fire1' "$number" 'FallingPlatform' }
foreach ($number in 7, 76, 77, 78) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'Springboard'
    Check-Kind $null "$(1000 + $number)" $null $null 'Springboard'
}
foreach ($number in 96..99) {
    Check-Kind 'U' '85' 'Fire1' "$number" 'RotatingDossunsun'
    Check-Kind $null "$(1000 + $number)" $null $null 'RotatingDossunsun'
}
foreach ($number in 84, 85, 86) { Check-Kind $null "$(1000 + $number)" $null $null 'Seaweed' }
foreach ($number in 67, 68, 69, 70) { Check-Kind 'U' '85' 'Fire1' "$number" 'Door' }
Check-Kind 'U' '85' 'Fire1' '253' 'BreakingBlock'
foreach ($number in 201..204) { Check-Kind 'U' '85' 'Fire1' "$number" 'SwitchBarrier' }

$initialAngle = $preview.GetMethod('FireBarInitialAngle', $flags)
$velocity = $preview.GetMethod('FireBarVelocity', $flags)
$advance = $preview.GetMethod('AdvanceFireBar', $flags)
foreach ($case in @(
    @{ Variant = 35; Start = -3; Next = 354 },
    @{ Variant = 36; Start = 3; Next = 6 },
    @{ Variant = 18; Start = -2; Next = 356 },
    @{ Variant = 19; Start = -2; Next = 356 },
    @{ Variant = 20; Start = 2; Next = 4 },
    @{ Variant = 32; Start = 162; Next = 164 },
    @{ Variant = 33; Start = 378; Next = 376 }
)) {
    $args2 = [object[]]@($case.Variant, $case.Start, $velocity.Invoke($null, @($case.Variant)), 0, $false)
    if ($initialAngle.Invoke($null, @($case.Variant)) -ne $case.Start) { throw 'Incorrect initial fire bar angle.' }
    [void]$advance.Invoke($null, $args2)
    if ($args2[1] -ne $case.Next) { throw "Incorrect rotation for fire bar $($case.Variant)." }
}
$switchStarts = @(270, 270, 180, 360, 180, 0, 90, 90, 360, 180, 0, 180, 270, 270, 90, 90)
$switchTargets = @(180, 360, 270, 270, 90, 90, 180, 0, 180, 360, 180, 0, 90, 450, 270, -90)
foreach ($variant in 219..234) {
    $startAngle = $initialAngle.Invoke($null, @($variant))
    if ($startAngle -ne $switchStarts[$variant - 219]) { throw "Incorrect OFF angle for switch fire bar $variant." }
    $args2 = [object[]]@($variant, $startAngle, 2, 0, $false)
    [void]$advance.Invoke($null, $args2)
    if ($args2[1] -ne $startAngle) { throw "Switch fire bar $variant moved while OFF." }
    $args2[4] = $true
    for ($i = 0; $i -lt 95; $i++) { [void]$advance.Invoke($null, $args2) }
    if ($args2[3] -ne 2 -or $args2[1] -ne $switchTargets[$variant - 219]) {
        throw "Switch fire bar $variant did not reach its ON position."
    }
    $args2[4] = $false
    for ($i = 0; $i -lt 95; $i++) { [void]$advance.Invoke($null, $args2) }
    if ($args2[3] -ne 0 -or $args2[1] -ne $startAngle) {
        throw "Switch fire bar $variant did not return to its OFF position."
    }
}
foreach ($variant in 32, 33) {
    $minimum = if ($variant -eq 32) { 110 } else { 290 }
    $maximum = $minimum + 140
    $args2 = [object[]]@($variant, ($maximum - 2), 2, 0, $false)
    [void]$advance.Invoke($null, $args2)
    [void]$advance.Invoke($null, $args2)
    if ($args2[1] -ne ($maximum - 2) -or $args2[2] -ne -2) { throw "Swing fire bar $variant did not reverse." }
}

$chip = New-Object2 $chipType
foreach ($frame in 0..7) {
    $water = $frameMethod.Invoke($null, @($chip, [Enum]::Parse($kindType, 'WaterPlant'), $frame, 0))
    $candle = $frameMethod.Invoke($null, @($chip, [Enum]::Parse($kindType, 'Candle'), $frame, 0))
    $goal = $frameMethod.Invoke($null, @($chip, [Enum]::Parse($kindType, 'Goal'), $frame, 0))
    $waterX = if ($frame -ge 4) { 256 } else { 192 }
    $candleX = if ($frame -in 1, 2, 5, 6) { 224 } else { 192 }
    if ($water.pattern -ne [Drawing.Point]::new($waterX, 224) -or
        $candle.pattern -ne [Drawing.Point]::new($candleX, 288) -or
        $goal.previewHidden -ne ($frame -lt 3)) {
        throw "Incorrect animation frame $frame."
    }
}
foreach ($number in 77, 78) {
    foreach ($frame in 0, 5) {
        $spring = $frameMethod.Invoke($null, @($chip, [Enum]::Parse($kindType, 'Springboard'), $frame, $number))
        if ($spring.pattern.X -ne $(if ($frame -eq 0) { 64 } else { 96 }) -or
            $spring.rotate -ne $(if ($number -eq 77) { -90 } else { 90 })) {
            throw "Horizontal spring $number has an incorrect frame or direction."
        }
    }
}

$global = $assembly.GetType('MasaoPlus.Global')
$cpd = Get-Value $global 'cpd'
$state = Get-Value $global 'state'
$runtime = New-Object2 (Get-Field $cpd 'runtime').FieldType
$definitions = Get-Value $runtime 'Definitions'
Set-Value $definitions 'Package' 'CanvasMasao.js'
Set-Value $definitions 'ChipSize' ([Drawing.Size]::new(32, 32))
$stageSize = New-Object2 (Get-Field $definitions 'StageSize').FieldType
Set-Value $stageSize 'x' 40
Set-Value $stageSize 'y' 8
Set-Value $stageSize 'bytesize' 1
Set-Value $definitions 'StageSize' $stageSize
Set-Value $cpd 'runtime' $runtime
$project = New-Object2 (Get-Field $cpd 'project').FieldType
Set-Value $project 'Runtime' $runtime
Set-Value $cpd 'project' $project

function New-MapChip($character, $name, $pattern, $size) {
    $data = New-Object2 $chipType
    $data.name = $name
    $data.pattern = $pattern
    $data.size = $size
    $chips = New-Object2 $chipsType
    $chips.character = $character
    $chips.Chips = [Array]::CreateInstance($chipType, 1)
    $chips.Chips.SetValue($data, 0)
    return $chips
}
$blank = New-MapChip '.' 'empty' ([Drawing.Point]::Empty) ([Drawing.Size]::Empty)
$player = New-MapChip 'A' 'player' ([Drawing.Point]::Empty) ([Drawing.Size]::Empty)
$water = New-MapChip 'Y' 'water' ([Drawing.Point]::new(192, 224)) ([Drawing.Size]::new(64, 64))
$mapchip = [Array]::CreateInstance($chipsType, 2)
$mapchip.SetValue($blank, 0)
$mapchip.SetValue($player, 1)
Set-Value $cpd 'Mapchip' $mapchip
$stage = New-Object2 ($assembly.GetType('MasaoPlus.LayerObject'))
$stage.Add('.Y' + ('.' * 38))
for ($y = 1; $y -lt 8; $y++) { $stage.Add('.' * 40) }
Set-Value $cpd 'EditingMap' $stage
$bitmap = [Drawing.Bitmap]::new(320, 800)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$graphics.FillRectangle([Drawing.Brushes]::Red, 192, 224, 64, 64)
$graphics.FillRectangle([Drawing.Brushes]::Lime, 256, 224, 64, 64)
$graphics.Dispose()
$designer = New-Object2 ($assembly.GetType('MasaoPlus.GUIDesigner'))
$designer.DrawChipOrig = $bitmap
$designer.DrawItemRef['.'] = $blank
$designer.DrawItemRef['Y'] = $water
try {
    $designer.UpdateForegroundBuffer()
    $buffer = Get-Value $designer 'ForeLayerBmp'
    $designer.CurrentTool = [Enum]::Parse($designer.GetType().GetNestedType('EditTool'), 'Cursor')
    Set-Value (Get-Value (Get-Value $global 'config') 'draw') 'RightClickMenu' $true
    $mouseDown = $designer.GetType().GetMethod('GUIDesigner_MouseDown', $flags)
    $mouseUp = $designer.GetType().GetMethod('GUIDesigner_MouseUp', $flags)
    $stop = $designer.GetType().GetMethod('StopObjectPreview', $flags)
    $tick = $designer.GetType().GetMethod('ObjectPreviewTimer_Tick', $flags)
    $elapsedTick = $designer.GetType().GetMethod('ObjectPreviewTimer_Elapsed', $flags)
    $previewInterval = $designer.GetType().GetMethod('GetObjectPreviewInterval', $flags)
    $hoverMove = $designer.GetType().GetMethod('GUIDesigner_MouseMove', $flags)
    $hoverTick = $designer.GetType().GetMethod('HoverPreviewTimer_Tick', $flags)
    $hoverStop = $designer.GetType().GetMethod('StopHoverPreview', $flags)
    $updateHover = $designer.GetType().GetMethod('UpdateHoverPreview', $flags)
    $mouseLeave = $designer.GetType().GetMethod('OnMouseLeave', $flags)
    function Start-Hover([int]$x, [int]$y) {
        $move = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, $x, $y, 0)
        [void]$hoverMove.Invoke($designer, @($designer, $move))
        if (!(Get-Value $designer 'hoverProject')) { throw 'Hover target was not detected.' }
        if (!(Get-Value $designer 'messageOverlay') -and
            (Get-Value $designer 'objectPreviewKind').ToString() -eq 'None') {
            throw 'Hover preview did not start immediately.'
        }
        if ($designer.Cursor -ne [Windows.Forms.Cursors]::Hand) {
            throw 'Preview target did not show the hand cursor.'
        }
    }
    $designer.Cursor = [Windows.Forms.Cursors]::Cross
    Start-Hover 80 48
    [void]$hoverMove.Invoke($designer, @($designer, [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 5, 5, 0)))
    if ($designer.Cursor -ne [Windows.Forms.Cursors]::Cross) { throw 'Cursor was not restored after leaving a preview target.' }
    Start-Hover 80 48
    [void]$updateHover.Invoke($designer, @([Drawing.Point]::new(80, 48), [Windows.Forms.MouseButtons]::Left))
    if ($designer.Cursor -ne [Windows.Forms.Cursors]::Cross) { throw 'Cursor was not restored while dragging.' }
    Start-Hover 80 48
    [void]$mouseLeave.Invoke($designer, @([EventArgs]::Empty))
    if ($designer.Cursor -ne [Windows.Forms.Cursors]::Cross) { throw 'Cursor was not restored after leaving the designer.' }
    $designer.ResetCursor()
    $rightClick = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::Right, 1, 80, 48, 0)
    $menu = Get-Value $designer 'CursorContextMenu'
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        [void]$mouseDown.Invoke($designer, @($designer, $rightClick))
        if (!$menu.Visible) { throw "Right-click did not open the context menu for $package." }
        [void]$mouseUp.Invoke($designer, @($designer, $rightClick))
        if (!$menu.Visible) { throw "The context menu closed on right mouse release for $package." }
        $menu.Close()
        Start-Hover 80 48
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'WaterPlant') {
            throw "Water plant hover preview is unavailable for $package."
        }
        $inside = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 48, 16, 0)
        [void]$hoverMove.Invoke($designer, @($designer, $inside))
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'WaterPlant') {
            throw 'Moving within a wide object stopped its preview.'
        }
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Lime.ToArgb()) {
            throw "Water plant did not animate for $package."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
            throw "Water plant did not return to its original frame for $package."
        }
    }
    $drawSettings = Get-Value (Get-Value $global 'config') 'draw'
    $applyPreviewSetting = $designer.GetType().GetMethod('ApplyPreviewSetting', $flags)
    $startAt = $designer.GetType().GetMethod('StartObjectPreviewAt', $flags)
    Start-Hover 80 48
    for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    $drawSettings.ObjectPreview = $false
    [void]$applyPreviewSetting.Invoke($designer, @())
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None' -or
        $buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
        $designer.Cursor -eq [Windows.Forms.Cursors]::Hand) {
        throw 'Disabling preview did not stop and restore the active animation.'
    }
    $inside = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 80, 48, 0)
    [void]$hoverMove.Invoke($designer, @($designer, $inside))
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(1, 0)))
    if ((Get-Value $designer 'hoverProject') -or (Get-Value $designer 'objectPreviewKind').ToString() -ne 'None' -or
        $designer.Cursor -eq [Windows.Forms.Cursors]::Hand) {
        throw 'Disabled object preview still starts.'
    }
    $drawSettings.ObjectPreview = $true
    Start-Hover 80 48
    [void]$hoverStop.Invoke($designer, @())
    $supportedKind = $designer.GetType().GetMethod('GetObjectPreviewKind', $flags)
    $sampleDirectory = Join-Path $PSScriptRoot '..\projects\sample'
    $samplePath = (Resolve-Path -LiteralPath (Join-Path $sampleDirectory 'game3.spj')).Path
    $sample = $assembly.GetType('MasaoPlus.Project').GetMethod('ParseXML').Invoke($null, @($samplePath))
    $sampleChipPath = (Resolve-Path -LiteralPath (Join-Path $sampleDirectory $sample.Runtime.Definitions.ChipDefinition)).Path
    $sampleChips = $assembly.GetType('MasaoPlus.ChipDataClass').GetMethod('ParseXML').Invoke($null, @($sampleChipPath))
    $sampleWater = $sampleChips.Mapchip | Where-Object { $_.character -eq 'Y' } | Select-Object -First 1
    $sampleCoin = $sampleChips.Mapchip | Where-Object { $_.character -eq '9' } | Select-Object -First 1
    $sampleStar = $sampleChips.Mapchip | Where-Object { $_.character -eq '8' } | Select-Object -First 1
    if ($sample.Runtime.Definitions.Package -ne 'CanvasMasao_v28.js' -or
        $supportedKind.Invoke($designer, @($sampleWater, $sampleWater.Chips[0])).ToString() -ne 'WaterPlant') {
        throw 'The game3 sample water plant is not eligible for preview.'
    }
    $projectConfig = Get-Value $project 'Config'
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    $messageChip = $sampleChips.Mapchip | Where-Object { $_.character -eq '+' } | Select-Object -First 1
    $designer.DrawItemRef['+'] = $messageChip
    $stage.SetCell(0, 1, '+', $false, 1)
    $designer.UpdateForegroundBuffer()
    foreach ($tool in 'Cursor', 'Pen') {
        $designer.CurrentTool = [Enum]::Parse($designer.GetType().GetNestedType('EditTool'), $tool)
        foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
            Set-Value $definitions 'Package' $package
            Start-Hover 48 16
            if (!(Get-Value $designer 'messageOverlay')) {
                throw "Short message hover preview is unavailable for $package in $tool mode."
            }
            $canvas = [Drawing.Bitmap]::new($designer.Width, $designer.Height)
            $graphics = [Drawing.Graphics]::FromImage($canvas)
            try {
                $paint = $designer.GetType().GetMethod('OnPaint', $flags)
                $paintArgs = [Windows.Forms.PaintEventArgs]::new($graphics, $designer.ClientRectangle)
                [void]$paint.Invoke($designer, @($paintArgs))
                if ($canvas.GetPixel(0, 36).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                    throw "Message overlay was not painted on the designer for $package in $tool mode."
                }
            } finally { $graphics.Dispose(); $canvas.Dispose() }
            $away = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 5, 5, 0)
            [void]$hoverMove.Invoke($designer, @($designer, $away))
            if (Get-Value $designer 'messageOverlay') { throw 'Message did not disappear on mouse exit.' }
        }
    }
    Start-Hover 48 16
    $drawSettings.ObjectPreview = $false
    [void]$applyPreviewSetting.Invoke($designer, @())
    if (Get-Value $designer 'messageOverlay') { throw 'Disabling preview did not dismiss the active message.' }
    [void]$hoverMove.Invoke($designer, @($designer, [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 48, 16, 0)))
    if (Get-Value $designer 'hoverProject') { throw 'Disabled message preview still starts.' }
    $drawSettings.ObjectPreview = $true
    Set-Value $definitions 'Package' 'CanvasMasao_v28.js'
    $move = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 48, 16, 0)
    [void]$hoverMove.Invoke($designer, @($designer, $move))
    if (!(Get-Value $designer 'messageOverlay')) { throw 'Message hover did not activate immediately.' }
    [void]$hoverStop.Invoke($designer, @())

    Set-Value $projectConfig 'RelIndex' ([int[]](Get-Value $sample.Config 'RelIndex'))
    $projectConfig.Firebar1 = [Drawing.Color]::Red
    $projectConfig.Firebar2 = [Drawing.Color]::Yellow
    $legacyU = $sampleChips.Mapchip | Where-Object { $_.character -eq 'U' } | Select-Object -First 1
    $legacyV = $sampleChips.Mapchip | Where-Object { $_.character -eq 'V' } | Select-Object -First 1
    $modernChips = $assembly.GetType('MasaoPlus.ChipDataClass').GetMethod('ParseXML').Invoke(
        $null, @((Resolve-Path -LiteralPath (Join-Path $sampleDirectory 'chipresolv.sdx')).Path))
    $modernU = $modernChips.Mapchip | Where-Object { $_.character -eq 'U' } | Select-Object -First 1
    foreach ($code in '1001', '1018', '1019', '1020', '1032', '1033', '1219', '1227', '1234') {
        $variety = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
        if (!$variety -or $kindMethod.Invoke($null, @($variety, $variety.Chips[0])).ToString() -ne 'FireBar') {
            throw "Third-map fire bar $code was not recognized."
        }
        $enemyVariantMethod = $preview.GetMethod('GetEnemyVariant', $flags)
        foreach ($case in @(
            @{ Codes = @('5800', '5801', '5802', '5803', '5804'); Kind = 'Mizutaro' },
            @{ Codes = @('5900', '5950', '5920', '5921', '5930'); Kind = 'Airms' },
            @{ Codes = @('5600', '5601', '5602', '5660', '5670'); Kind = 'Mariri' },
            @{ Codes = @('6000', '6050', '6060', '6070', '6080'); Kind = 'Taiking' },
            @{ Codes = @('6100', '6150', '6160', '6170', '6180'); Kind = 'Kuragesso' }
        )) {
            for ($i = 0; $i -lt 5; $i++) {
                $data = $modernChips.VarietyChip | Where-Object { $_.code -eq $case.Codes[$i] } | Select-Object -First 1
                if (!$data -or $kindMethod.Invoke($null, @($data, $data.Chips[0])).ToString() -ne $case.Kind -or
                    $enemyVariantMethod.Invoke($null, @($data, $data.Chips[0])) -ne $i + 1) {
                    throw "Incorrect third-map preview mapping for $($case.Codes[$i])."
                }
            }
        }
    }
    $drawConfig = Get-Value (Get-Value $global 'config') 'draw'
    $extendDraw = Get-Value $drawConfig 'ExtendDraw'
    Set-Value $drawConfig 'ExtendDraw' $false
    $designer.Size = [Drawing.Size]::new(500, 300)
    $stage.SetCell(0, 1, '.', $false, 1)
    $stage.SetCell(3, 4, 'U', $false, 1)
    function Get-ImageDigest($image) {
        $stream = [IO.MemoryStream]::new()
        try {
            $image.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
            return [Convert]::ToBase64String([Security.Cryptography.SHA256]::HashData($stream.ToArray()))
        } finally { $stream.Dispose() }
    }
    $savedPatterns = $bitmap.Clone()
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    foreach ($pattern in @(
        @{ Index = 23; Color = [Drawing.Color]::Blue },
        @{ Index = 40; Color = [Drawing.Color]::Blue },
        @{ Index = 41; Color = [Drawing.Color]::Red },
        @{ Index = 42; Color = [Drawing.Color]::Green },
        @{ Index = 59; Color = [Drawing.Color]::Purple },
        @{ Index = 90; Color = [Drawing.Color]::Yellow },
        @{ Index = 91; Color = [Drawing.Color]::Yellow },
        @{ Index = 92; Color = [Drawing.Color]::Yellow },
        @{ Index = 93; Color = [Drawing.Color]::Yellow },
        @{ Index = 107; Color = [Drawing.Color]::Cyan },
        @{ Index = 109; Color = [Drawing.Color]::Magenta }
    )) {
        $brush = [Drawing.SolidBrush]::new($pattern.Color)
        try { $graphics.FillRectangle($brush, 32 * ($pattern.Index % 10), 32 * [Math]::Floor($pattern.Index / 10), 32, 32) }
        finally { $brush.Dispose() }
    }
    $graphics.Dispose()
    $register = Get-Value $state 'ChipRegister'
    $register['coin1'] = '1'
    $register['coin3'] = '1'
    foreach ($case in @(
        @{ Package = 'CanvasMasao.js'; Cell = 'k'; Ability = '1'; Item = [Drawing.Color]::Yellow },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'l'; Ability = '1'; Item = [Drawing.Color]::Yellow },
        @{ Package = 'CanvasMasao.js'; Cell = 'm'; Ability = '1'; Item = [Drawing.Color]::Green },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'y'; Ability = '1'; Item = [Drawing.Color]::Purple },
        @{ Package = 'CanvasMasao.js'; Cell = 'k'; Ability = '14'; Item = [Drawing.Color]::Magenta },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'l'; Ability = '14'; Item = [Drawing.Color]::Cyan },
        @{ Package = 'CanvasMasao.js'; Cell = 'l'; Ability = '15'; Item = [Drawing.Color]::Yellow },
        @{ Package = 'CanvasMasao.js'; Cell = 'm'; Ability = '15'; Item = [Drawing.Color]::Green }
    )) {
        $question = New-MapChip $case.Cell 'question' ([Drawing.Point]::new(0, 128)) ([Drawing.Size]::Empty)
        if ($case.Cell -eq 'k') { $question.relation = 'coin1' }
        if ($case.Cell -eq 'l') { $question.relation = 'coin3' }
        $designer.DrawItemRef[$case.Cell] = $question
        $stage.SetCell(6, 4, $case.Cell, $false, 1)
        $register['tokugi'] = $case.Ability
        Set-Value $definitions 'Package' $case.Package
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 208
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'QuestionBlock') {
            throw "Question block $($case.Cell) did not start for $($case.Package)."
        }
        if ($case.Ability -in '14', '15') {
            if ($buffer.GetPixel(144, 208).ToArgb() -ne $case.Item.ToArgb()) {
                throw "Question block $($case.Cell) did not show the direct item for ability $($case.Ability)."
            }
        } else {
            if ($buffer.GetPixel(144, 208).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
                throw 'Question block did not initially show its unhit image.'
            }
            for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ($buffer.GetPixel(144, 208).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
                $buffer.GetPixel(144, 176).ToArgb() -ne $case.Item.ToArgb()) {
                throw "Question block $($case.Cell) did not display its item and empty block."
            }
            if ($case.Cell -eq 'l') {
                for ($i = 0; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                foreach ($pixelY in 60, 84, 116) {
                    if ($buffer.GetPixel(144, $pixelY).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb()) {
                        throw 'Three-coin block did not render all three coin trajectories.'
                    }
                }
            }
            if ($case.Cell -eq 'k') {
                $register['tokugi'] = '14'
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                if ($buffer.GetPixel(144, 208).ToArgb() -ne [Drawing.Color]::Magenta.ToArgb()) {
                    throw 'Question block did not update after changing the game mode.'
                }
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $stage.GetCell(6, 4, $false, 1) -ne $case.Cell) {
            throw "Question block $($case.Cell) did not restore its image and map."
        }
    }
    $stage.SetCell(6, 4, '.', $false, 1)
    $startAt = $designer.GetType().GetMethod('StartObjectPreviewAt', $flags)
    $designer.DrawItemRef['d'] = New-MapChip 'd' 'block 4' ([Drawing.Point]::new(0, 128)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['a'] = New-MapChip 'a' 'block 1' ([Drawing.Point]::new(32, 128)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['U'] = $modernU
    $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
    foreach ($cell in 'k', 'l') {
        $designer.DrawItemRef[$cell] = $modernChips.Mapchip | Where-Object { $_.character -ceq $cell } | Select-Object -First 1
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $register['tokugi'] = '14'
    $hadFire2 = $register.ContainsKey('Fire2')
    $savedFire2 = $register['Fire2']
    $register['Fire2'] = '1023'
    foreach ($case in @(
        @{ Cell = 'U'; Setting = 'Fire1' },
        @{ Cell = 'k'; Setting = 'coin1' },
        @{ Cell = 'l'; Setting = 'coin3' }
    )) {
        $register[$case.Setting] = '43'
        $stage.SetCell(3, 12, $case.Cell, $false, 1)
        foreach ($x in 2, 22, 23) { $stage.SetCell(3, $x, 'd', $false, 1) }
        $stage.SetCell(2, 2, 'd', $false, 1)
        $stage.SetCell(2, 11, 'V', $false, 1)
        $stage.SetCell(2, 12, 'a', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
        for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($buffer.GetPixel(80, 112).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
            throw 'Block 4 disappeared before the question block was hit.'
        }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ($buffer.GetPixel(80, 112).A -ne 0 -or $buffer.GetPixel(80, 80).A -ne 0 -or
            $buffer.GetPixel(368, 80).A -ne 0 -or $buffer.GetPixel(720, 112).A -ne 0 -or
            $buffer.GetPixel(752, 112).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
            $buffer.GetPixel(400, 80).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
            $buffer.GetPixel(400, 112).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
            throw "Block 4 erase preview for $($case.Cell) failed: cell=$($stage.GetCell(3, 12, $false, 1)), preview=$((Get-Value $designer 'objectPreviewCell')), kind=$((Get-Value $designer 'objectPreviewKind')), variant=$((Get-Value $designer 'objectPreviewVariant')), pixels=$($buffer.GetPixel(80, 112)), $($buffer.GetPixel(720, 112)), $($buffer.GetPixel(752, 112)), $($buffer.GetPixel(400, 80)), $($buffer.GetPixel(400, 112))."
        }
        foreach ($x in 2, 22, 23) {
            if ($stage.GetCell(3, $x, $false, 1) -cne 'd') { throw 'Erase preview changed the map.' }
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Erase preview did not restore the map image.' }
        $stage.SetCell(3, 12, '.', $false, 1)
        foreach ($x in 2, 22, 23) { $stage.SetCell(3, $x, '.', $false, 1) }
        $stage.SetCell(2, 2, '.', $false, 1)
        $stage.SetCell(2, 11, '.', $false, 1)
        $stage.SetCell(2, 12, '.', $false, 1)
    }
    function Test-QuestionMapEffects($map, [bool]$third) {
        $empty = if ($third) { '0' } else { '.' }
        $waterCell = if ($third) { '52' } else { '4' }
        $spike = if ($third) { '53' } else { '5' }
        $downSpike = if ($third) { '54' } else { '6' }
        $block = if ($third) { '97' } else { 'a' }
        $alias = if ($third) { '2005' } else { 'V' }
        $savedCells = @{}
        for ($y = 0; $y -lt 8; $y++) {
            for ($x = 2; $x -le 23; $x++) {
                $savedCells["$x,$y"] = $map.GetCell($y, $x, $third, 1)
                $map.SetCell($y, $x, $empty, $third, 1)
            }
        }
        $savedArt = $bitmap.Clone()
        $g = [Drawing.Graphics]::FromImage($bitmap)
        $g.FillRectangle([Drawing.Brushes]::Magenta, 160, 0, 32, 32)
        $g.FillRectangle([Drawing.Brushes]::Green, 192, 0, 32, 32)
        $g.FillRectangle([Drawing.Brushes]::Cyan, 0, 64, 32, 32)
        $g.FillRectangle([Drawing.Brushes]::Purple, 0, 32, 32, 32)
        $g.FillRectangle([Drawing.Brushes]::Blue, 0, 96, 32, 32)
        $g.FillRectangle([Drawing.Brushes]::Yellow, 0, 288, 128, 32)
        $g.FillRectangle([Drawing.Brushes]::Green, 96, 128, 16, 32)
        $g.FillRectangle([Drawing.Brushes]::Orange, 224, 416, 64, 32)
        $g.Dispose()
        foreach ($entry in @(
            @{ Cell = $waterCell; Character = '4'; Pattern = [Drawing.Point]::new(128, 0) },
            @{ Cell = $spike; Character = '5'; Pattern = [Drawing.Point]::new(160, 0) },
            @{ Cell = $downSpike; Character = '6'; Pattern = [Drawing.Point]::new(192, 0) },
            @{ Cell = $block; Character = 'a'; Pattern = [Drawing.Point]::new(0, 64) }
        )) {
            $tile = New-MapChip $entry.Character 'map effect test' $entry.Pattern ([Drawing.Size]::Empty)
            if ($third) { $tile.code = $entry.Cell; $designer.DrawItemCodeRef[$entry.Cell] = $tile }
            else { $designer.DrawItemRef[$entry.Cell] = $tile }
        }
        if ($third) {
            $spikeAlias = New-MapChip '' 'spike alias' ([Drawing.Point]::new(160, 0)) ([Drawing.Size]::Empty)
            $spikeAlias.code = '2005'
            $designer.DrawItemCodeRef['2005'] = $spikeAlias
        } else {
            $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
            $register['Fire2'] = '1005'
        }
        foreach ($case in @(
            @{ Number = 22; Dx = 1; Dy = 0; Count = 10 },
            @{ Number = 23; Dx = -1; Dy = 0; Count = 10 },
            @{ Number = 24; Dx = 0; Dy = -1; Count = 5 },
            @{ Number = 34; Dx = 0; Dy = -1; Count = 5 },
            @{ Number = 35; Dx = 0; Dy = -1; Count = 2 },
            @{ Number = 36; Dx = 1; Dy = 0; Count = 2 },
            @{ Number = 37; Dx = -1; Dy = 0; Count = 2 }
        )) {
            $question = if ($third) { [string](1000 + $case.Number) } else { 'U' }
            if ($third) {
                $designer.DrawItemCodeRef[$question] = $modernChips.VarietyChip | Where-Object { $_.code -eq $question } | Select-Object -First 1
            } else { $register['Fire1'] = [string]$case.Number }
            $map.SetCell(5, 12, $question, $third, 1)
            $map.SetCell((5 + $case.Dy), (12 + $case.Dx), $waterCell, $third, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            $effectColor = if ($case.Number -eq 24) { [Drawing.Color]::Blue } else { [Drawing.Color]::Cyan }
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 5)))
            for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $firstX = 12 + $case.Dx
            $firstY = 5 + $case.Dy
            if ($buffer.GetPixel($firstX * 32 + 16, $firstY * 32 + 16).ToArgb() -eq $effectColor.ToArgb()) {
                throw "Question block $($case.Number) generated blocks before being hit."
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $effects = Get-Value $designer 'objectPreviewMapEffects'
            if ($effects.Count -ne $case.Count) { throw "Question block $($case.Number) generated $($effects.Count) cells instead of $($case.Count): third=$third kind=$(Get-Value $designer 'objectPreviewKind') variant=$(Get-Value $designer 'objectPreviewVariant') ticks=$(Get-Value $designer 'objectPreviewTicks') cell=$($map.GetCell($firstY, $firstX, $third, 1))." }
            for ($i = 1; $i -le $case.Count; $i++) {
                $x = 12 + $case.Dx * $i
                $y = 5 + $case.Dy * $i
                if (!$effects.ContainsKey([Drawing.Point]::new($x, $y)) -or
                    $effects[[Drawing.Point]::new($x, $y)] -ne $(if ($case.Number -eq 24) { 10 } else { 20 }) -or
                    $buffer.GetPixel($x * 32 + 16, $y * 32 + 16).ToArgb() -ne $effectColor.ToArgb()) {
                    throw "Question block $($case.Number) failed to draw block at $x,$y."
                }
            }
            if ($map.GetCell($firstY, $firstX, $third, 1) -cne $waterCell) { throw 'Block preview changed map data.' }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Question block $($case.Number) did not restore its image." }
            $map.SetCell($firstY, $firstX, $empty, $third, 1)
            $map.SetCell(5, 12, $empty, $third, 1)
        }
        $question = if ($third) { '1024' } else { 'V' }
        if (!$third) { $register['Fire2'] = '24' }
        $map.SetCell(5, 12, $question, $third, 1)
        $map.SetCell(4, 12, $waterCell, $third, 1)
        $map.SetCell(2, 12, $block, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        $blockedPixel = $buffer.GetPixel(400, 80).ToArgb()
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 5)))
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewMapEffects').Count -ne 2 -or
            $buffer.GetPixel(400, 144).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
            $buffer.GetPixel(400, 112).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
            $buffer.GetPixel(400, 80).ToArgb() -ne $blockedPixel -or
            $map.GetCell(4, 12, $third, 1) -cne $waterCell) {
            throw "Ladder generation did not stop at an occupied map cell (third=$third, count=$((Get-Value $designer 'objectPreviewMapEffects').Count), kind=$(Get-Value $designer 'objectPreviewKind'), variant=$(Get-Value $designer 'objectPreviewVariant'), colors=$($buffer.GetPixel(400, 144)),$($buffer.GetPixel(400, 112)),$($buffer.GetPixel(400, 80)))."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Blocked ladder preview did not restore its image.' }
        foreach ($y in 2, 4, 5) { $map.SetCell($y, 12, $empty, $third, 1) }
        if (!$third) { $register['Fire2'] = '1005' }
        $question = if ($third) { '1182' } else { 'U' }
        if ($third) {
            $designer.DrawItemCodeRef[$question] = $modernChips.VarietyChip | Where-Object { $_.code -eq $question } | Select-Object -First 1
        } else { $register['Fire1'] = '182' }
        $map.SetCell(5, 12, $question, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 5)))
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($buffer.GetPixel(12 * 32 + 16, 4 * 32 + 16).ToArgb() -ne [Drawing.Color]::Purple.ToArgb()) {
            throw "Continue question block did not draw the continue item (third=$third)."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Continue question block did not restore its image.' }
        $map.SetCell(5, 12, $empty, $third, 1)
        $question = if ($third) { '1022' } else { 'U' }
        if (!$third) { $register['Fire1'] = '22' }
        $map.SetCell(5, 12, $question, $third, 1)
        $map.SetCell(5, 15, $downSpike, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 5)))
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewMapEffects').Count -ne 2 -or
            $buffer.GetPixel(496, 176).ToArgb() -ne [Drawing.Color]::Green.ToArgb() -or
            $buffer.GetPixel(528, 176).A -ne 0) { throw 'Block generation did not stop at an occupied map cell.' }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Blocked generation did not restore its image.' }
        $map.SetCell(5, 15, $empty, $third, 1)
        $enemy = New-MapChip 'B' 'enemy' ([Drawing.Point]::new(96, 128)) ([Drawing.Size]::Empty)
        $enemyCell = if ($third) { '5100' } else { 'B' }
        if ($third) { $enemy.code = $enemyCell; $designer.DrawItemCodeRef[$enemyCell] = $enemy }
        else { $designer.DrawItemRef[$enemyCell] = $enemy }
        $map.SetCell(5, 13, $enemyCell, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 5)))
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($buffer.GetPixel(13 * 32 + 8, 176).ToArgb() -ne [Drawing.Color]::Green.ToArgb() -or
            $buffer.GetPixel(13 * 32 + 24, 176).ToArgb() -ne [Drawing.Color]::Cyan.ToArgb() -or
            $map.GetCell(5, 13, $third, 1) -cne $enemyCell) {
            throw 'Generated block did not preserve the enemy drawn over it.'
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Overlapping enemy preview did not restore its image.' }
        $map.SetCell(5, 13, $empty, $third, 1)
        foreach ($number in 39, 40, 41, 42) {
            $question = if ($third) { [string](1000 + $number) } else { 'U' }
            if ($third) {
                $designer.DrawItemCodeRef[$question] = $modernChips.VarietyChip | Where-Object { $_.code -eq $question } | Select-Object -First 1
            } else { $register['Fire1'] = [string]$number }
            $map.SetCell(5, 12, $question, $third, 1)
            $map.SetCell(4, 12, $block, $third, 1)
            $map.SetCell(5, 2, $(if ($number -eq 42) { $block } else { $spike }), $third, 1)
            $map.SetCell(5, 22, $(if ($number -eq 42) { $block } else { $alias }), $third, 1)
            $map.SetCell(5, 23, $(if ($number -eq 42) { $block } else { $spike }), $third, 1)
            $map.SetCell(4, 11, $downSpike, $third, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 5)))
            for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $expected = switch ($number) { 39 { [Drawing.Color]::Magenta } 40 { [Drawing.Color]::Yellow } 41 { [Drawing.Color]::Cyan } 42 { [Drawing.Color]::Yellow } }
            $checkX = if ($number -eq 39) { 12 } else { 2 }
            $checkY = if ($number -eq 39) { 4 } else { 5 }
            if ($buffer.GetPixel($checkX * 32 + 16, $checkY * 32 + 16).ToArgb() -ne $expected.ToArgb() -or
                $buffer.GetPixel(368, 144).ToArgb() -ne [Drawing.Color]::Green.ToArgb()) {
                throw "Question block $number failed its replacement or changed downward spikes."
            }
            if ($number -ne 39 -and (
                $buffer.GetPixel(720, 176).ToArgb() -ne $expected.ToArgb() -or
                $buffer.GetPixel(752, 176).ToArgb() -eq $expected.ToArgb())) {
                throw "Question block $number did not respect the 10-tile conversion boundary or map-code alias."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before -or $map.GetCell(4, 12, $third, 1) -cne $block) {
                throw "Question block $number did not restore its map and image."
            }
            foreach ($pos in @(@(12,4), @(2,5), @(22,5), @(23,5), @(11,4), @(12,5))) {
                $map.SetCell($pos[1], $pos[0], $empty, $third, 1)
            }
        }
        $cannonConfigurations = $projectConfig.Configurations
        Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
        foreach ($case in @(
            @{ Number = 91; Dx = 1; Dy = 0 },
            @{ Number = 92; Dx = -1; Dy = 0 },
            @{ Number = 93; Dx = 0; Dy = -1 },
            @{ Number = 94; Dx = 0; Dy = 1 }
        )) {
            $question = if ($third) { [string](1000 + $case.Number) } else { 'U' }
            if ($third) {
                $designer.DrawItemCodeRef[$question] = $modernChips.VarietyChip | Where-Object { $_.code -eq $question } | Select-Object -First 1
            } else { $register['Fire1'] = [string]$case.Number }
            $targetX = 12 + $case.Dx * 2
            $targetY = 4 + $case.Dy * 2
            $neighborX = $targetX + $case.Dy
            $neighborY = $targetY + $case.Dx
            $other = if ($third) { '98' } else { 'b' }
            $map.SetCell(4, 12, $question, $third, 1)
            $map.SetCell($targetY, $targetX, $block, $third, 1)
            $map.SetCell($neighborY, $neighborX, $block, $third, 1)
            $map.SetCell(($targetY - $case.Dx), ($targetX - $case.Dy), $other, $third, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 4)))
            for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'QuestionBlock' -or
                (Get-ImageDigest $buffer) -eq $before) {
                throw "Destruction cannon $($case.Number) did not launch in third=$third (kind=$(Get-Value $designer 'objectPreviewKind'), variant=$(Get-Value $designer 'objectPreviewVariant'), ticks=$(Get-Value $designer 'objectPreviewTicks'), unchanged=$((Get-ImageDigest $buffer) -eq $before))."
            }
            for ($i = 0; $i -lt 20; $i++) {
                try { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                catch { throw "Cannon $($case.Number), third=$third, tick=$i : $($_.Exception.InnerException)" }
            }
            $effects = Get-Value $designer 'objectPreviewMapEffects'
            if ($effects.Count -ne 2 -or
                !$effects.ContainsKey([Drawing.Point]::new($targetX, $targetY)) -or
                !$effects.ContainsKey([Drawing.Point]::new($neighborX, $neighborY)) -or
                $buffer.GetPixel($targetX * 32 + 16, $targetY * 32 + 16).A -ne 0 -or
                $map.GetCell($targetY, $targetX, $third, 1) -cne $block -or
                $map.GetCell(($targetY - $case.Dx), ($targetX - $case.Dy), $third, 1) -cne $other) {
                throw "Destruction cannon $($case.Number) did not erase exactly the adjacent block 1 tiles in third=$third."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Destruction cannon $($case.Number) did not restore its image." }
            $map.SetCell(4, 12, $empty, $third, 1)
            $map.SetCell($targetY, $targetX, $empty, $third, 1)
            $map.SetCell($neighborY, $neighborX, $empty, $third, 1)
            $map.SetCell(($targetY - $case.Dx), ($targetX - $case.Dy), $empty, $third, 1)
        }
        $question = if ($third) { '1091' } else { 'U' }
        if (!$third) { $register['Fire1'] = '91' }
        $map.SetCell(4, 12, $question, $third, 1)
        $map.SetCell(4, 14, $(if ($third) { '98' } else { 'b' }), $third, 1)
        $map.SetCell(4, 15, $block, $third, 1)
        $map.SetCell(4, 16, $block, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 4)))
        for ($i = 0; $i -lt 24; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $effects = Get-Value $designer 'objectPreviewMapEffects'
        if ($effects.Count -ne 1 -or !$effects.ContainsKey([Drawing.Point]::new(15, 4)) -or
            $effects.ContainsKey([Drawing.Point]::new(16, 4))) {
            throw "Destruction cannon did not stop at another solid block in third=$third."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Blocked cannon did not restore its image.' }
        foreach ($x in 12, 14, 15, 16) { $map.SetCell(4, $x, $empty, $third, 1) }
        $question = if ($third) { '1093' } else { 'U' }
        if (!$third) { $register['Fire1'] = '93' }
        $map.SetCell(0, 12, $question, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 0)))
        for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewSwitchState') -ne 11 -or
            (Get-Value $designer 'objectPreviewMapEffects').Count -ne 0) {
            throw "Destruction cannon did not stop at the map edge in third=$third."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Edge cannon did not restore its image.' }
        $map.SetCell(0, 12, $empty, $third, 1)
        Set-Value $projectConfig 'Configurations' $cannonConfigurations
        for ($y = 0; $y -lt 8; $y++) {
            for ($x = 2; $x -le 23; $x++) { $map.SetCell($y, $x, $savedCells["$x,$y"], $third, 1) }
        }
        $g = [Drawing.Graphics]::FromImage($bitmap)
        $g.DrawImageUnscaled($savedArt, 0, 0)
        $g.Dispose()
        $savedArt.Dispose()
    }
    $savedBlock1Chip = $designer.DrawItemRef['a']
    Test-QuestionMapEffects $stage $false
    $designer.DrawItemRef['a'] = $savedBlock1Chip
    $register['coin1'] = '1'
    $register['coin3'] = '1'
    if ($hadFire2) { $register['Fire2'] = $savedFire2 } else { $register.Remove('Fire2') | Out-Null }
    $register.Remove('tokugi') | Out-Null
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedPatterns, 0, 0)
    $graphics.Dispose()
    $savedPatterns.Dispose()
    foreach ($number in 47..50 + 63..66) {
        $register['Fire1'] = [string]$number
        $stage.SetCell(3, 10, 'U', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'FireWall') { throw "Fire wall $number did not start." }
        for ($i = 0; $i -lt 15; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $fast = $number -ge 63
        if ((Get-Value $designer 'objectPreviewX') -ne $(if ($fast) { 24 } else { 16 })) {
            throw "Fire wall $number has the wrong extension speed."
        }
        for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $direction = if ($fast) { $number - 63 } else { $number - 47 }
        $innerX = if ($direction -eq 3) { 328 } else { 344 }
        $innerY = if ($direction -eq 1) { 104 } else { 120 }
        if ($buffer.GetPixel($innerX, $innerY).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb()) {
            throw "Fire wall $number did not draw its flashing inner color in the correct direction."
        }
        while ((Get-Value $designer 'objectPreviewVelocity') -eq 32) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        }
        if ((Get-Value $designer 'objectPreviewX') -ne 192) { throw "Fire wall $number did not extend to 192 pixels." }
        for ($i = 0; $i -lt 27; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne $(if ($fast) { 172 } else { 176 })) {
            throw "Fire wall $number did not retract at the correct speed."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $stage.GetCell(3, 10, $false, 1) -cne 'U') {
            throw "Fire wall $number did not restore its static image and map."
        }
        $stage.SetCell(3, 10, '.', $false, 1)
    }
    foreach ($case in @(
        @{ Number = 47; X = 10; Y = 1 },
        @{ Number = 48; X = 10; Y = 5 },
        @{ Number = 49; X = 8; Y = 3 },
        @{ Number = 50; X = 12; Y = 3 },
        @{ Number = 63; X = 10; Y = 1 },
        @{ Number = 64; X = 10; Y = 5 },
        @{ Number = 65; X = 8; Y = 3 },
        @{ Number = 66; X = 12; Y = 3 }
    )) {
        $register['Fire1'] = [string]$case.Number
        $stage.SetCell(3, 10, 'U', $false, 1)
        $stage.SetCell($case.Y, $case.X, 'd', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        for ($i = 0; $i -lt 25; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne 64 -or (Get-Value $designer 'objectPreviewVelocity') -lt 100) {
            throw "Fire wall $($case.Number) did not stop at the wall."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Fire wall $($case.Number) did not restore the wall." }
        $stage.SetCell($case.Y, $case.X, '.', $false, 1)
        $stage.SetCell(3, 10, '.', $false, 1)
    }
    foreach ($case in @(
        @{ Number = 51; X = 10; Y = 2; Field = 'objectPreviewY' },
        @{ Number = 52; X = 9; Y = 3; Field = 'objectPreviewX' }
    )) {
        $register['Fire1'] = [string]$case.Number
        $stage.SetCell(3, 10, 'U', $false, 1)
        $stage.SetCell($case.Y, $case.X, 'd', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ((Get-Value $designer 'objectPreviewVelocity') -ne 8) { throw "Moving fire wall $($case.Number) did not reverse at the wall." }
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer $case.Field) -ne 32) { throw "Moving fire wall $($case.Number) did not move after reversing." }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Moving fire wall $($case.Number) was not restored." }
        $stage.SetCell($case.Y, $case.X, '.', $false, 1)
        $stage.SetCell(3, 10, '.', $false, 1)
    }
    $register['Fire1'] = '50'
    $register['tokugi'] = '14'
    foreach ($case in @(@{ Setting = '43'; Expected = 64 }, @{ Setting = '2'; Expected = 192 })) {
        $register['coin1'] = $case.Setting
        $stage.SetCell(3, 10, 'U', $false, 1)
        $stage.SetCell(3, 12, 'k', $false, 1)
        $designer.UpdateForegroundBuffer()
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        for ($i = 0; $i -lt 26; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne $case.Expected) {
            throw "Fire wall did not honor coin1=$($case.Setting) collision in shooting mode."
        }
        [void]$stop.Invoke($designer, @())
        $stage.SetCell(3, 10, '.', $false, 1)
        $stage.SetCell(3, 12, '.', $false, 1)
    }
    $register['coin1'] = '1'
    $register.Remove('tokugi') | Out-Null
    foreach ($case in @(
        @{ Package = 'CanvasMasao_v28.js'; Chip = $legacyU; Cell = 'U'; Variant = 35 },
        @{ Package = 'CanvasMasao_v28.js'; Chip = $legacyV; Cell = 'V'; Variant = 36 },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 35; Setting = '1' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 18; Setting = '18' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 19; Setting = '19' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 20; Setting = '20' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 32; Setting = '32' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 33; Setting = '33' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 219; Setting = '219' },
        @{ Package = 'CanvasMasao.js'; Chip = $modernU; Cell = 'U'; Variant = 227; Setting = '227' }
    )) {
        Set-Value $definitions 'Package' $case.Package
        $designer.DrawItemRef[$case.Cell] = $case.Chip
        $stage.SetCell(3, 4, $case.Cell, $false, 1)
        if ($case.Setting) { (Get-Value $state 'ChipRegister')['Fire1'] = $case.Setting }
        if ($case.Variant -ge 219) { $designer.SetSwitchPreview($true) }
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'FireBar' -or
            (Get-Value $designer 'objectPreviewFireBarVariant') -ne $case.Variant) {
            throw "Incorrect fire bar preview for $($case.Package), variant $($case.Variant)."
        }
        $playing = Get-ImageDigest $buffer
        if ($playing -eq $before) { throw "Fire bar $($case.Variant) did not draw its active position." }
        if ($case.Variant -in 35, 36) {
            if ($buffer.GetPixel(244, 112).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
                throw "Fire bar $($case.Variant) did not use the configured outer color."
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $innerY = if ($case.Variant -eq 35) { 96 } else { 128 }
            if ($buffer.GetPixel(244, $innerY).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb()) {
                throw "Fire bar $($case.Variant) did not use the configured flashing inner color."
            }
        }
        for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-ImageDigest $buffer) -eq $playing) { throw "Fire bar $($case.Variant) did not animate." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) {
            throw "Fire bar $($case.Variant) left artifacts or did not restore its static drawing."
        }
        if ($case.Variant -ge 219) { $designer.SetSwitchPreview($false) }
        if ($stage.GetCell(3, 4, $false, 1) -ne $case.Cell) { throw 'Fire bar preview changed the stage.' }
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $designer.DrawItemRef['U'] = $modernU
    foreach ($number in 127..130 + @(133, 134)) {
        $register['Fire1'] = [string]$number
        $stage.SetCell(3, 4, 'U', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 3)))
        $initial = Get-ImageDigest $buffer
        if ($number -ne 133 -and $initial -eq $before) { throw "Athletic $number did not draw its active position." }
        if ($number -le 130) {
            if ($buffer.GetPixel(128, 104).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
                $buffer.GetPixel(248, 104).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
                throw "Artificial sun $number did not draw its center and rotating bar."
            }
            $expectedVelocity = if ($number -in 127, 129) { -2 } else { 2 }
            if ((Get-Value $designer 'objectPreviewVelocity') -ne $expectedVelocity) {
                throw "Artificial sun $number has the wrong direction."
            }
            for ($i = 0; $i -lt 10; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewAngle') -ne (($expectedVelocity * 10 + 360) % 360)) {
                throw "Artificial sun $number has the wrong rotation speed."
            }
        } else {
            $startY = if ($number -eq 133) { 0 } else { -160 }
            $endY = if ($number -eq 133) { -160 } else { 0 }
            if ((Get-Value $designer 'objectPreviewY') -ne $startY) { throw "Semicircle $number started at the wrong height." }
            for ($i = 0; $i -lt 40; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewY') -ne $endY -or
                (Get-Value $designer 'objectPreviewVelocity') -ne $(if ($number -eq 133) { 4 } else { -4 })) {
                throw "Semicircle $number did not reverse at its endpoint."
            }
        }
        if ((Get-ImageDigest $buffer) -eq $initial) { throw "Athletic $number did not animate." }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $stage.GetCell(3, 4, $false, 1) -cne 'U') {
            throw "Athletic $number did not restore its static image and map."
        }
    }
    $stage.SetCell(3, 4, '.', $false, 1)
    foreach ($number in 131, 132, 142, 143, 144, 145) {
        $register['Fire1'] = [string]$number
        $stage.SetCell(0, 4, 'U', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 0)))
        $initial = Get-ImageDigest $buffer
        $speed = switch ($number) { 131 { -2 } 132 { 2 } 142 { -2 } 143 { 2 } 144 { -4 } 145 { 4 } }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'FireRing' -or
            (Get-Value $designer 'objectPreviewVelocity') -ne $speed -or
            $buffer.GetPixel(416, 114).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
            throw "Fire ring $number has the wrong direction or drawing."
        }
        for ($i = 0; $i -lt 10; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewAngle') -ne (($speed * 10 + 360) % 360) -or
            (Get-ImageDigest $buffer) -eq $initial) {
            throw "Fire ring $number did not rotate at the expected speed."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $stage.GetCell(0, 4, $false, 1) -cne 'U') {
            throw "Fire ring $number did not restore its static image and map."
        }
        $stage.SetCell(0, 4, '.', $false, 1)
    }
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 0, 384, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Cyan, 32, 384, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 0, 576, 96, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Orange, 96, 576, 96, 64)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 256, 576, 64, 64)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 224, 448, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Lime, 256, 448, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 64, 96, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 128, 96, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 64, 672, 128, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 256, 64, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 192, 416, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Brown, 192, 64, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 288, 416, 32, 32)
    $graphics.Dispose()
    $cache = Get-Value $designer 'chipBitmapCache'
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    foreach ($case in @(
        @{ Number = 56; Kind = 'Volcano'; Y = -16; Velocity = -30; NextY = -32; NextVelocity = -28 },
        @{ Number = 57; Kind = 'InverseVolcano'; Y = 8; Velocity = 28; NextY = 34; NextVelocity = 26 }
    )) {
        Set-Value $definitions 'Package' 'CanvasMasao.js'
        $designer.DrawItemRef['U'] = $modernU
        $stage.SetCell(3, 4, 'U', $false, 1)
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) { throw "$($case.Kind) did not start." }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $rocks = @(Get-Value $designer 'objectPreviewRocks')
        if ($rocks.Count -ne 1 -or $rocks[0].Item1.Y -ne $case.Y -or $rocks[0].Item2.Y -ne $case.Velocity) {
            throw "$($case.Kind) did not spawn a rock with the expected initial velocity."
        }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $rocks = @(Get-Value $designer 'objectPreviewRocks')
        if ($rocks[0].Item1.Y -ne $case.NextY -or $rocks[0].Item2.Y -ne $case.NextVelocity -or
            (Get-ImageDigest $buffer) -eq $before) { throw "$($case.Kind) rock did not move or render." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    $parameters = $projectConfig.Configurations
    $scrollIndex = -1
    for ($i = 0; $i -lt $parameters.Length; $i++) {
        if ($parameters[$i].Name -eq 'scroll_mode') { $scrollIndex = $i; break }
    }
    if ($scrollIndex -lt 0) { throw 'Scroll mode parameter not found.' }
    $savedScroll = $parameters[$scrollIndex]
    $scrollParameter = $savedScroll
    $scrollParameter.Value = '2'
    $parameters[$scrollIndex] = $scrollParameter
    (Get-Value $state 'ChipRegister')['Fire1'] = '57'
    $designer.UpdateForegroundBuffer()
    Start-Hover 144 112
    if ((Get-Value $designer 'objectPreviewSwitchState') -ne 19) { throw 'Scrolling inverse volcano did not use the correct start counter.' }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if (@(Get-Value $designer 'objectPreviewRocks').Count -ne 1) { throw 'Scrolling inverse volcano did not erupt.' }
    [void]$hoverStop.Invoke($designer, @())
    $parameters[$scrollIndex] = $savedScroll
    foreach ($case in @(
        @{ Number = 2; Kind = 'FallingPlatform'; Ticks = 5; Position = 1 },
        @{ Number = 3; Kind = 'FallingPlatform'; Ticks = 32; Position = 1 },
        @{ Number = 6; Kind = 'RideableKaiole'; Ticks = 8 },
        @{ Number = 7; Kind = 'Springboard'; Ticks = 3 },
        @{ Number = 76; Kind = 'Springboard'; Ticks = 3 },
        @{ Number = 77; Kind = 'Springboard'; Ticks = 3 },
        @{ Number = 78; Kind = 'Springboard'; Ticks = 3 },
        @{ Number = 96; Kind = 'RotatingDossunsun'; Ticks = 15; Angle = 315 },
        @{ Number = 97; Kind = 'RotatingDossunsun'; Ticks = 15; Angle = 45 },
        @{ Number = 98; Kind = 'RotatingDossunsun'; Ticks = 15; Angle = 330 },
        @{ Number = 99; Kind = 'RotatingDossunsun'; Ticks = 15; Angle = 30 },
        @{ Number = 8; Kind = 'Dossunsun'; Ticks = 15; Position = -48 },
        @{ Number = 9; Kind = 'Dossunsun'; Ticks = 15; X = -48 },
        @{ Number = 10; Kind = 'Dossunsun'; Ticks = 15; X = 48 },
        @{ Number = 11; Kind = 'Dossunsun'; Ticks = 4; X = -12; Position = 4 },
        @{ Number = 12; Kind = 'Dossunsun'; Ticks = 15; Position = 88 },
        @{ Number = 13; Kind = 'Dossunsun'; Ticks = 15; Position = -56 },
        @{ Number = 14; Kind = 'Dossunsun'; Ticks = 15; Position = 56 },
        @{ Number = 15; Kind = 'Dossunsun'; Ticks = 15; Position = -48 },
        @{ Number = 16; Kind = 'Dossunsun'; Ticks = 15; X = -48 },
        @{ Number = 17; Kind = 'Dossunsun'; Ticks = 15; Position = 48 },
        @{ Number = 53; Kind = 'Dossunsun'; Ticks = 4; Position = -16 },
        @{ Number = 54; Kind = 'Dossunsun'; Ticks = 4; X = -16 },
        @{ Number = 55; Kind = 'Dossunsun'; Ticks = 4; X = 16 },
        @{ Number = 25; Kind = 'Seesaw'; Ticks = 8 },
        @{ Number = 26; Kind = 'Seesaw'; Ticks = 8 },
        @{ Number = 27; Kind = 'Seesaw'; Ticks = 8 },
        @{ Number = 28; Kind = 'Swing'; Ticks = 8 },
        @{ Number = 29; Kind = 'Swing'; Ticks = 8 },
        @{ Number = 30; Kind = 'SwingBar'; Ticks = 8 },
        @{ Number = 31; Kind = 'SwingBar'; Ticks = 8 },
        @{ Number = 58; Kind = 'SwingingT'; Ticks = 8 },
        @{ Number = 59; Kind = 'SwingingT'; Ticks = 8 },
        @{ Number = 60; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 61; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 151; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 152; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 153; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 154; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 167; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 168; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 169; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 170; Kind = 'Rope'; Ticks = 8 },
        @{ Number = 138; Kind = 'FallingCircle'; Ticks = 8; Position = 16 },
        @{ Number = 139; Kind = 'FallingCircle'; Ticks = 8; Position = 24 },
        @{ Number = 84; Kind = 'Seaweed'; Ticks = 40; Position = 300 },
        @{ Number = 85; Kind = 'Seaweed'; Ticks = 40; Position = 300 },
        @{ Number = 86; Kind = 'Seaweed'; Ticks = 40; Position = 300 },
        @{ Number = 67; Kind = 'Door'; Ticks = 13 },
        @{ Number = 247; Kind = 'KeyDoor'; Ticks = 8 },
        @{ Number = 248; Kind = 'KeyDoor'; Ticks = 8 },
        @{ Number = 251; Kind = 'KeyDoor'; Ticks = 8 },
        @{ Number = 252; Kind = 'KeyDoor'; Ticks = 8 },
        @{ Number = 253; Kind = 'BreakingBlock'; Ticks = 12 }
    )) {
        Set-Value $definitions 'Package' 'CanvasMasao.js'
        $designer.DrawItemRef['U'] = $modernU
        $stage.SetCell(3, 4, 'U', $false, 1)
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) {
            throw "Wrong preview for athletic $($case.Number)."
        }
        $initial = Get-ImageDigest $buffer
        for ($i = 0; $i -lt $case.Ticks; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($case.ContainsKey('Position') -and (Get-Value $designer 'objectPreviewY') -ne $case.Position) {
            throw "Wrong position for athletic $($case.Number)."
        }
        if ($case.ContainsKey('X') -and (Get-Value $designer 'objectPreviewX') -ne $case.X) {
            throw "Wrong horizontal position for athletic $($case.Number)."
        }
        if ($case.ContainsKey('Angle') -and
            ((Get-Value $designer 'objectPreviewAngle') -ne $case.Angle -or (Get-ImageDigest $buffer) -eq $initial)) {
            throw "Athletic $($case.Number) did not rotate correctly."
        }
        if ((Get-ImageDigest $buffer) -eq $before) { throw "Athletic $($case.Number) did not animate." }
        if ($case.Kind -in 'Seesaw', 'Swing', 'SwingBar', 'SwingingT', 'Rope', 'FallingCircle', 'RideableKaiole' -and (Get-ImageDigest $buffer) -eq $initial) {
            throw "Athletic $($case.Number) did not change between preview frames."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Athletic $($case.Number) did not restore its original image." }
    }
    function Assert-RideableSurface([string]$kind, [int]$angle, [int]$centerX, [int]$centerY, [int]$variant = 0) {
        $truncate = $designer.GetType().GetMethod('PreviewTruncatesOffsets', $flags).Invoke($designer, @())
        function Offset([int]$degrees, [int]$length, [bool]$vertical) {
            $radians = $degrees * [Math]::PI / 180
            $value = $(if ($vertical) { [Math]::Sin($radians) } else { [Math]::Cos($radians) }) * $length
            return $(if ($truncate) { [Math]::Truncate($value) } else { [Math]::Floor($value) })
        }
        if ($kind -eq 'Seesaw') {
            $x1 = $centerX + (Offset ($angle + 180) 160 $false) + (Offset ($angle + 270) 12 $false)
            $y1 = $centerY + (Offset ($angle + 180) 160 $true) + (Offset ($angle + 270) 12 $true)
            $x2 = $centerX + (Offset $angle 160 $false) + (Offset ($angle - 90) 12 $false)
            $y2 = $centerY + (Offset $angle 160 $true) + (Offset ($angle - 90) 12 $true)
        } elseif ($kind -eq 'SwingBar') {
            $side = if ($variant -eq 30) { 90 } else { -90 }
            $x1 = $centerX + (Offset $angle 192 $false) + (Offset ($angle + $side) 12 $false)
            $y1 = $centerY + (Offset $angle 192 $true) + (Offset ($angle + $side) 12 $true)
            $x2 = $centerX + (Offset $angle 60 $false) + (Offset ($angle + $side) 12 $false)
            $y2 = $centerY + (Offset $angle 60 $true) + (Offset ($angle + $side) 12 $true)
        } elseif ($kind -in 'SwingingT', 'SwitchT') {
            $spread = if ($kind -eq 'SwitchT') { 17 } else { 20 }
            $radius = if ($kind -eq 'SwitchT') { 224 } else { 192 }
            $x1 = $centerX + (Offset ($angle + $spread) $radius $false) + (Offset $angle 12 $false)
            $y1 = $centerY + (Offset ($angle + $spread) $radius $true) + (Offset $angle 12 $true)
            $x2 = $centerX + (Offset ($angle - $spread) $radius $false) + (Offset $angle 12 $false)
            $y2 = $centerY + (Offset ($angle - $spread) $radius $true) + (Offset $angle 12 $true)
        } else {
            $x1 = $centerX + (Offset ($angle + 20) 192 $false)
            $y1 = $centerY + (Offset ($angle + 20) 192 $true)
            $x2 = $centerX + (Offset ($angle - 20) 192 $false)
            $y2 = $centerY + (Offset ($angle - 20) 192 $true)
        }
        foreach ($fraction in 0.25, 0.5, 0.75) {
            $x = [int][Math]::Round($x1 + ($x2 - $x1) * $fraction)
            $y = [int][Math]::Round($y1 + ($y2 - $y1) * $fraction)
            $white = $false
            foreach ($dx in -1..1) {
                foreach ($dy in -1..1) {
                    if ($x + $dx -lt 0 -or $x + $dx -ge $buffer.Width -or
                        $y + $dy -lt 0 -or $y + $dy -ge $buffer.Height) { continue }
                    $pixel = $buffer.GetPixel($x + $dx, $y + $dy)
                    if ($pixel.A -ge 240 -and $pixel.R -ge 235 -and $pixel.G -ge 235 -and $pixel.B -ge 235) {
                        $white = $true
                    }
                }
            }
            if (!$white) { throw "$kind rideable surface is missing at ($x,$y), angle $angle." }
        }
    }
    foreach ($case in @(
        @{ Number = 25; Kind = 'Seesaw'; Row = 4 },
        @{ Number = 26; Kind = 'Seesaw'; Row = 4 },
        @{ Number = 27; Kind = 'Seesaw'; Row = 4 },
        @{ Number = 28; Kind = 'Swing'; Row = 0 },
        @{ Number = 29; Kind = 'Swing'; Row = 0 },
        @{ Number = 30; Kind = 'SwingBar'; Row = 4 },
        @{ Number = 31; Kind = 'SwingBar'; Row = 4 },
        @{ Number = 58; Kind = 'SwingingT'; Row = 6 },
        @{ Number = 59; Kind = 'SwingingT'; Row = 6 },
        @{ Number = 237; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 238; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 239; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 240; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 241; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 242; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 243; Kind = 'SwitchT'; Row = 7 },
        @{ Number = 244; Kind = 'SwitchT'; Row = 7 }
    )) {
        $savedCell = $stage.GetCell($case.Row, 8, $false, 1)
        $stage.SetCell($case.Row, 8, 'U', $false, 1)
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 272 ($case.Row * 32 + 16)
        foreach ($step in 0, 8) {
            for ($i = 0; $i -lt $step; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $centerY = $case.Row * 32 + $(if ($case.Kind -eq 'Seesaw') { 0 } elseif ($case.Kind -eq 'SwingingT') { 48 } else { 16 })
            Assert-RideableSurface $case.Kind (Get-Value $designer 'objectPreviewAngle') 272 $centerY $case.Number
            if ($case.Number -eq 29) {
                Assert-RideableSurface $case.Kind (Get-Value $designer 'objectPreviewSecondX') 656 $centerY
            }
            if ($case.Number -eq 59) {
                Assert-RideableSurface $case.Kind (Get-Value $designer 'objectPreviewSecondX') 688 $centerY
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Athletic $($case.Number) did not restore after showing its rideable surface." }
        $stage.SetCell($case.Row, 8, $savedCell, $false, 1)
    }
    $designer.DrawItemRef['a'] = New-MapChip 'a' 'ground' ([Drawing.Point]::new(256, 576)) ([Drawing.Size]::Empty)
    foreach ($case in @(
        @{ Package = 'CanvasMasao.js'; Cell = 'U'; Chip = $modernU; Parameter = 'Fire1'; Number = '2'; Delay = 4 },
        @{ Package = 'CanvasMasao.js'; Cell = 'U'; Chip = $modernU; Parameter = 'Fire1'; Number = '3'; Delay = 31 },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'K'; Chip = ($sampleChips.Mapchip | Where-Object { $_.character -ceq 'K' } | Select-Object -First 1); Parameter = 'VMovFloor'; Number = '2'; Delay = 4 },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'K'; Chip = ($sampleChips.Mapchip | Where-Object { $_.character -ceq 'K' } | Select-Object -First 1); Parameter = 'VMovFloor'; Number = '3'; Delay = 31 }
    )) {
        Set-Value $definitions 'Package' $case.Package
        $designer.DrawItemRef[$case.Cell] = $case.Chip
        $stage.SetCell(3, 4, $case.Cell, $false, 1)
        $stage.SetCell(3, 5, 'a', $false, 1)
        $stage.SetCell(3, 6, 'a', $false, 1)
        (Get-Value $state 'ChipRegister')[$case.Parameter] = $case.Number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -lt $case.Delay; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewY') -ne 0) { throw 'Falling floor moved before the delay.' }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ((Get-Value $designer 'objectPreviewY') -ne -14 -or (Get-Value $designer 'objectPreviewSwitchState') -ne 1) {
            throw "$($case.Package) falling floor did not snap onto the adjacent blocks."
        }
        if ($buffer.GetPixel(144, 84).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
            $buffer.GetPixel(176, 100).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
            throw "$($case.Package) raised falling floor was not drawn fully above the blocks."
        }
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewY') -ne -14) { throw 'Falling floor did not remain on the blocks.' }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Falling floor or blocks were not restored after hover.' }
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $stage.SetCell(3, 4, 'U', $false, 1)
    $stage.SetCell(3, 5, '.', $false, 1)
    $stage.SetCell(3, 6, '.', $false, 1)
    $savedFloorCells = @{}
    foreach ($x in 4..6) { $savedFloorCells[$x] = $stage.GetCell(4, $x, $false, 1) }
    foreach ($case in @(
        @{ Package = 'CanvasMasao.js'; Cell = 'U'; Chip = $modernU; Parameter = 'Fire1'; Number = '2'; Delay = 4 },
        @{ Package = 'CanvasMasao.js'; Cell = 'U'; Chip = $modernU; Parameter = 'Fire1'; Number = '3'; Delay = 31 },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'K'; Chip = ($sampleChips.Mapchip | Where-Object { $_.character -ceq 'K' } | Select-Object -First 1); Parameter = 'VMovFloor'; Number = '2'; Delay = 4 },
        @{ Package = 'CanvasMasao_v28.js'; Cell = 'K'; Chip = ($sampleChips.Mapchip | Where-Object { $_.character -ceq 'K' } | Select-Object -First 1); Parameter = 'VMovFloor'; Number = '3'; Delay = 31 }
    )) {
        Set-Value $definitions 'Package' $case.Package
        $designer.DrawItemRef[$case.Cell] = $case.Chip
        $stage.SetCell(3, 4, $case.Cell, $false, 1)
        (Get-Value $state 'ChipRegister')[$case.Parameter] = $case.Number
        foreach ($columns in @(@(4), @(5), @(6), @(4, 6), @(4, 5, 6), @())) {
            foreach ($x in 4..6) { $stage.SetCell(4, $x, $(if ($x -in $columns) { 'a' } else { '.' }), $false, 1) }
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 144 112
            for ($i = 0; $i -lt ($case.Delay + 5); $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewY') -ne 15 -or (Get-Value $designer 'objectPreviewSwitchState') -ne 0) {
                throw "$($case.Package) falling floor stopped before reaching the blocks."
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $expectedY = if (5 -in $columns) { 18 } else { 21 }
            $expectedState = if (5 -in $columns) { 1 } else { 0 }
            if ((Get-Value $designer 'objectPreviewY') -ne $expectedY -or
                (Get-Value $designer 'objectPreviewSwitchState') -ne $expectedState) {
                throw "$($case.Package) falling floor failed with block columns $($columns -join ',')."
            }
            if (5 -in $columns) {
                for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                if ((Get-Value $designer 'objectPreviewY') -ne 18) { throw 'Falling floor did not remain stopped.' }
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw 'Falling floor did not restore its original image.' }
        }
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $stage.SetCell(3, 4, 'U', $false, 1)
    foreach ($x in 4..6) { $stage.SetCell(4, $x, $savedFloorCells[$x], $false, 1) }
    $stage.SetCell(3, 6, 'a', $false, 1)
    (Get-Value $state 'ChipRegister')['Fire1'] = '2'
    $designer.UpdateForegroundBuffer()
    Start-Hover 144 112
    for ($i = 0; $i -lt 5; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne 1 -or (Get-Value $designer 'objectPreviewSwitchState') -ne 0) {
        throw 'Falling floor incorrectly collided with a block at its right edge.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(3, 6, '.', $false, 1)
    $savedCells = @{}
    foreach ($cell in @(@(0, 4), @(3, 4), @(3, 6), @(6, 5))) {
        $savedCells["$($cell[0]),$($cell[1])"] = $stage.GetCell($cell[0], $cell[1], $false, 1)
    }
    $blockerImage = $bitmap.Clone([Drawing.Rectangle]::new(288, 0, 32, 32), $bitmap.PixelFormat)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 288, 0, 32, 32)
    $graphics.Dispose()
    $cache = Get-Value $designer 'chipBitmapCache'
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $designer.DrawItemRef['#'] = New-MapChip '#' 'blocker' ([Drawing.Point]::new(288, 0)) ([Drawing.Size]::Empty)
    foreach ($case in @(
        @{ Number = 25; AnchorY = 3; BlockY = 3; BlockX = 6; Ticks = 8; PixelX = 220; PixelY = 112 },
        @{ Number = 28; AnchorY = 0; BlockY = 6; BlockX = 5; Ticks = 0; PixelX = 190; PixelY = 202 }
    )) {
        $stage.SetCell(3, 4, '.', $false, 1)
        $stage.SetCell(0, 4, '.', $false, 1)
        $stage.SetCell($case.AnchorY, 4, 'U', $false, 1)
        $stage.SetCell($case.BlockY, $case.BlockX, '#', $false, 1)
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 ($case.AnchorY * 32 + 16)
        for ($i = 0; $i -lt $case.Ticks; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($buffer.GetPixel($case.PixelX, $case.PixelY).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb()) {
            throw "Athletic $($case.Number) platform was obscured by a later map chip."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Athletic $($case.Number) did not restore the covered chip." }
        $stage.SetCell($case.BlockY, $case.BlockX, $savedCells["$($case.BlockY),$($case.BlockX)"], $false, 1)
    }
    foreach ($cell in @(@(0, 4), @(3, 4), @(3, 6), @(6, 5))) {
        $stage.SetCell($cell[0], $cell[1], $savedCells["$($cell[0]),$($cell[1])"], $false, 1)
    }
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
    $graphics.DrawImageUnscaled($blockerImage, 288, 0)
    $graphics.Dispose()
    $blockerImage.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    (Get-Value $state 'ChipRegister')['Fire1'] = '8'
    $designer.UpdateForegroundBuffer()
    Start-Hover 144 112
    (Get-Value $state 'ChipRegister')['Fire1'] = '9'
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None') {
        throw 'Changing the athletic variant did not stop the stale preview.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $designer.DrawItemRef['a'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'a' } | Select-Object -First 1
    $stage.SetCell(6, 4, 'a', $false, 1)
    (Get-Value $state 'ChipRegister')['Fire1'] = '146'
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne 4) { throw 'Falling-only Dossunsun has the wrong speed.' }
    for ($i = 12; $i -lt 50; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne 32 -or (Get-Value $designer 'objectPreviewSwitchState') -ne 1) {
        throw 'Falling-only Dossunsun did not fall at 4 pixels per tick and stop at the ground.'
    }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Falling-only Dossunsun did not restore its image.' }
    (Get-Value $state 'ChipRegister')['Fire1'] = '147'
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    for ($i = 0; $i -lt 30; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne 32) { throw 'Stationary Dossunsun did not fall onto the ground.' }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Stationary Dossunsun did not restore its image.' }
    (Get-Value $state 'ChipRegister')['Fire1'] = '150'
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    for ($i = 0; $i -lt 30 -and (Get-Value $designer 'objectPreviewVelocity') -ne -100; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    }
    if ((Get-Value $designer 'objectPreviewY') -ne 32 -or (Get-Value $designer 'objectPreviewVelocity') -ne -100) {
        throw 'Bouncing Dossunsun did not bounce on the ground.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewY') -ge 32) { throw 'Bouncing Dossunsun did not rise after landing.' }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Bouncing Dossunsun did not restore its image.' }
    $savedKeyPatterns = $bitmap.Clone([Drawing.Rectangle]::new(96, 32, 64, 32), $bitmap.PixelFormat)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Magenta, 96, 32, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Cyan, 128, 32, 32, 32)
    $graphics.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
    foreach ($slot in @(@{ Cell = 'U'; Setting = 'Fire1' }, @{ Cell = 'V'; Setting = 'Fire2' })) {
        $stage.SetCell(3, 4, $slot.Cell, $false, 1)
        foreach ($number in 249, 250) {
            (Get-Value $state 'ChipRegister')[$slot.Setting] = [string]$number
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 144 112
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ((Get-Value $designer 'objectPreviewY') -ne 0) {
                throw "Falling key $($slot.Cell)/$number moved during initialization: kind=$(Get-Value $designer 'objectPreviewKind'), y=$(Get-Value $designer 'objectPreviewY')."
            }
            for ($i = 0; $i -lt 9; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $keyColor = if ($number -eq 249) { [Drawing.Color]::Magenta } else { [Drawing.Color]::Cyan }
            if ($buffer.GetPixel(144, 148).ToArgb() -ne $keyColor.ToArgb() -or
                $buffer.GetPixel(144, 112).ToArgb() -eq $keyColor.ToArgb()) {
                throw "Falling key $number in $($slot.Cell) did not visibly move from its original position."
            }
            for ($i = 9; $i -lt 30; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewY') -ne 64) { throw "Falling key $number did not land on the ground." }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Falling key $number did not restore its image." }
        }
    }
    $stage.SetCell(3, 4, 'U', $false, 1)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
    $graphics.DrawImageUnscaled($savedKeyPatterns, 96, 32)
    $graphics.Dispose()
    $savedKeyPatterns.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $savedPoppieCell = $stage.GetCell(3, 4, $false, 1)
    $savedPoppieWall = $stage.GetCell(3, 6, $false, 1)
    $designer.DrawItemRef['I'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'I' } | Select-Object -First 1
    $designer.DrawItemRef['k'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'k' } | Select-Object -First 1
    (Get-Value $state 'ChipRegister')['PoppieA'] = '1'
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    $stage.SetCell(3, 4, 'I', $false, 1)
    $stage.SetCell(3, 6, 'k', $false, 1)
    $designer.UpdateForegroundBuffer()
    Start-Hover 144 112
    (Get-Value $designer 'objectPreviewGroupDirection')[0] = 1
    for ($i = 0; $i -lt 12 -and (Get-Value $designer 'objectPreviewGroupDirection')[0] -eq 1; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    }
    if ((Get-Value $designer 'objectPreviewGroupDirection')[0] -ne -1) {
        throw 'Poppie did not turn at a question block.'
    }
    $shots = (Get-Field $designer 'objectPreviewDirectShots').GetValue($designer)
    $blasts = (Get-Field $designer 'objectPreviewBombBlasts').GetValue($designer)
    $shots.Clear()
    $blasts.Clear()
    $shots.Add([ValueTuple[Drawing.Point, Drawing.Point, int]]::new(
        [Drawing.Point]::new(32, 0), [Drawing.Point]::new(12, 0), 5))
    [void]$designer.GetType().GetMethod('AdvancePreviewDirectShots', $flags).Invoke($designer, @())
    if ($shots.Count -ne 0 -or $blasts.Count -ne 1) {
        throw 'Plasma cannon did not explode on a question block.'
    }
    foreach ($type in 8, 9) {
        $shots.Clear()
        $shots.Add([ValueTuple[Drawing.Point, Drawing.Point, int]]::new(
            [Drawing.Point]::new(49, -20), [Drawing.Point]::new(0, -2), $type))
        [void]$designer.GetType().GetMethod('AdvancePreviewDirectShots', $flags).Invoke($designer, @())
        if ($shots.Count -ne $(if ($type -eq 8) { 1 } else { 0 })) {
            throw "Leaf cutter type $type did not use the game's terrain collision points."
        }
    }
    $savedBubbleCell = $stage.GetCell(3, 5, $false, 1)
    Set-Value $designer 'objectPreviewKind' ([Enum]::Parse($kindType, 'Kuragesso'))
    Set-Value $designer 'objectPreviewEnemyVariant' 1
    Set-Value $designer 'objectPreviewExplicitEnemy' $true
    $bubbles = (Get-Field $designer 'objectPreviewBubbles').GetValue($designer)
    $advanceAquatic = $designer.GetType().GetMethod('AdvanceAquaticEnemyPreview', $flags)
    foreach ($case in @(@{ Cell = '4'; Expected = 1 }, @{ Cell = '.'; Expected = 0 }, @{ Cell = 'k'; Expected = 0 })) {
        $stage.SetCell(3, 5, $case.Cell, $false, 1)
        $bubbles.Clear()
        $bubbles.Add([ValueTuple[Drawing.Point, Drawing.Point]]::new([Drawing.Point]::new(32, 0), [Drawing.Point]::Empty))
        Set-Value $designer 'objectPreviewShockCounter' 1
        [void]$advanceAquatic.Invoke($designer, @('1'))
        if ($bubbles.Count -ne $case.Expected) { throw "Kuragesso bubble collision was incorrect for $($case.Cell)." }
    }
    $stage.SetCell(3, 5, $savedBubbleCell, $false, 1)
    Set-Value $designer 'objectPreviewKind' ([Enum]::Parse($kindType, 'PoppieStraight'))
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(3, 4, $savedPoppieCell, $false, 1)
    $stage.SetCell(3, 6, $savedPoppieWall, $false, 1)
    $stage.SetCell(6, 4, '.', $false, 1)
    foreach ($case in @(
        @{ Number = 8; Row = 1; Column = 4; Axis = 'objectPreviewY'; Position = -32 },
        @{ Number = 9; Row = 3; Column = 0; Axis = 'objectPreviewX'; Position = -64 },
        @{ Number = 10; Row = 3; Column = 8; Axis = 'objectPreviewX'; Position = 64 },
        @{ Number = 12; Row = 6; Column = 4; Axis = 'objectPreviewY'; Position = 32 }
    )) {
        $stage.SetCell($case.Row, $case.Column, 'a', $false, 1)
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -lt 50 -and (Get-Value $designer 'objectPreviewSwitchState') -ne 2; $i++) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        }
        if ((Get-Value $designer 'objectPreviewSwitchState') -ne 2 -or
            (Get-Value $designer $case.Axis) -ne $case.Position) {
            throw "Dossunsun $($case.Number) did not stop at the wall."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Dossunsun $($case.Number) was not restored." }
        $stage.SetCell($case.Row, $case.Column, '.', $false, 1)
    }
    foreach ($case in @(
        @{ Number = 15; Axis = 'objectPreviewY' },
        @{ Number = 16; Axis = 'objectPreviewX' }
    )) {
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
        $designer.UpdateForegroundBuffer()
        Start-Hover 144 112
        for ($i = 0; $i -lt 90; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer $case.Axis) -le 0) {
            throw "Dossunsun $($case.Number) did not press in both directions."
        }
        [void]$hoverStop.Invoke($designer, @())
    }
    function Test-HorizontalDossunsunSlopes($testStage, [bool]$third, $slopeCodes) {
        $empty = if ($third) { '0' } else { '.' }
        $block = if ($third) { '97' } else { 'a' }
        $savedCells = @{}
        foreach ($row in 2..6) {
            foreach ($column in 6..14) {
                $savedCells["$row,$column"] = $testStage.GetCell($row, $column, $third, 1)
            }
        }
        foreach ($number in 54, 55) {
            foreach ($slopeCode in $slopeCodes) {
                $upRight = $slopeCode -in '<', '60', '1263', '2018'
                foreach ($ascending in $false, $true) {
                    foreach ($row in 2..6) {
                        foreach ($column in 6..14) { $testStage.SetCell($row, $column, $empty, $third, 1) }
                    }
                    $lowColumn = if ($upRight) { 9 } else { 11 }
                    $highColumn = if ($upRight) { 11 } else { 9 }
                    $testStage.SetCell(5, 10, $slopeCode, $third, 1)
                    foreach ($column in @($lowColumn, $(if ($upRight) { 8 } else { 12 }))) {
                        $testStage.SetCell(6, $column, $block, $third, 1)
                    }
                    foreach ($column in @($highColumn, $(if ($upRight) { 12 } else { 8 }))) {
                        $testStage.SetCell(5, $column, $block, $third, 1)
                    }
                    $startColumn = if ($ascending) { $lowColumn } else { $highColumn }
                    $startRow = if ($ascending) { 4 } else { 3 }
                    $direction = if ($startColumn -lt 10) { 1 } else { -1 }
                    $tile = if ($third) { [string](1000 + $number) } else { 'U' }
                    if (!$third) { (Get-Value $state 'ChipRegister')['Fire1'] = [string]$number }
                    $testStage.SetCell($startRow, $startColumn, $tile, $third, 1)
                    $designer.UpdateForegroundBuffer()
                    $before = Get-ImageDigest $buffer
                    [void]$startAt.Invoke($designer, @([Drawing.Point]::new($startColumn, $startRow)))
                    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Dossunsun') {
                        throw "Moving Dossunsun $number did not start on slope $slopeCode."
                    }
                    Set-Value $designer 'objectPreviewSecondVelocity' (3 * $direction)
                    $samples = 0
                    $visibleOnSlope = $false
                    for ($i = 0; $i -lt 17; $i++) {
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        $center = $startColumn * 32 + 15 + (Get-Value $designer 'objectPreviewX')
                        $top = $startRow * 32 + (Get-Value $designer 'objectPreviewY')
                        if ((Get-Value $designer 'objectPreviewSecondVelocity') * $direction -le 0) {
                            throw "Moving Dossunsun $number turned on slope $slopeCode (x=$center y=$top)."
                        }
                        if ($center -ge 320 -and $center -lt 352 -and $top + 63 -ge 160 -and $top + 63 -lt 192 -and
                            !($ascending -and ($center - 4 * $direction -lt 320 -or $center - 4 * $direction -ge 352))) {
                            $expected = if ($upRight) { 128 - ($center % 32) } else { 97 + ($center % 32) }
                            if ($top -ne $expected) {
                                throw "Moving Dossunsun $number is not on slope $slopeCode (x=$center y=$top expected=$expected)."
                            }
                            $samples++
                            if ($top + 56 -ge 160 -and $buffer.GetPixel($center, $top + 56).ToArgb() -eq [Drawing.Color]::Blue.ToArgb()) {
                                $visibleOnSlope = $true
                            }
                        }
                    }
                    $endTop = $startRow * 32 + (Get-Value $designer 'objectPreviewY')
                    if ($samples -lt 6 -or $endTop -ne $(if ($ascending) { 96 } else { 128 }) -or !$visibleOnSlope) {
                        throw "Moving Dossunsun $number did not traverse or render on slope $slopeCode (y=$endTop samples=$samples visible=$visibleOnSlope)."
                    }
                    $wallColumn = if ($direction -gt 0) { 14 } else { 6 }
                    $wallRow = [int]($endTop / 32)
                    $testStage.SetCell($wallRow, $wallColumn, $block, $third, 1)
                    for ($i = 0; $i -lt 20 -and (Get-Value $designer 'objectPreviewSecondVelocity') * $direction -gt 0; $i++) {
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    }
                    if ((Get-Value $designer 'objectPreviewSecondVelocity') * $direction -ge 0) {
                        throw "Moving Dossunsun $number did not reverse at the wall after slope $slopeCode."
                    }
                    $testStage.SetCell($wallRow, $wallColumn, $empty, $third, 1)
                    [void]$stop.Invoke($designer, @())
                    if ((Get-ImageDigest $buffer) -ne $before -or $testStage.GetCell($startRow, $startColumn, $third, 1) -cne $tile) {
                        throw "Moving Dossunsun $number did not restore its image and map."
                    }
                }
            }
        }
        foreach ($row in 2..6) {
            foreach ($column in 6..14) { $testStage.SetCell($row, $column, $savedCells["$row,$column"], $third, 1) }
        }
    }
    $savedDossunPatterns = $bitmap.Clone()
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 96, 576, 96, 64)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 96, 480, 32, 32)
    $graphics.Dispose()
    $designer.DrawItemRef['<'] = New-MapChip '<' 'slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['>'] = New-MapChip '>' 'slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['U'] = $modernU
    Test-HorizontalDossunsunSlopes $stage $false @('<', '>')
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedDossunPatterns, 0, 0)
    $graphics.Dispose()
    $savedDossunPatterns.Dispose()
    foreach ($case in @(
        @{ Number = 237; Off = 322; On = 218 },
        @{ Number = 238; Off = 218; On = 322 },
        @{ Number = 239; Off = 322; On = 218 },
        @{ Number = 240; Off = 218; On = 322 },
        @{ Number = 241; Off = 218; On = 270 },
        @{ Number = 242; Off = 270; On = 218 },
        @{ Number = 243; Off = 322; On = 270 },
        @{ Number = 244; Off = 270; On = 322 }
    )) {
        foreach ($switchOn in $false, $true) {
            $designer.SetSwitchPreview($switchOn)
            (Get-Value $state 'ChipRegister')['Fire1'] = [string]$case.Number
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 144 112
            $startAngle = if ($switchOn) { $case.On } else { $case.Off }
            $targetAngle = if ($switchOn) { $case.Off } else { $case.On }
            if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'SwitchT' -or
                (Get-Value $designer 'objectPreviewAngle') -ne $startAngle) {
                throw "Switch T $($case.Number) started at the wrong angle."
            }
            $initial = Get-ImageDigest $buffer
            for ($i = 0; $i -lt 5; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $speed = if ($case.Number -in 239, 240) { 2 } else { 1 }
            $expected = $startAngle + [Math]::Sign($targetAngle - $startAngle) * 5 * $speed
            if ((Get-Value $designer 'objectPreviewAngle') -ne $expected -or (Get-ImageDigest $buffer) -eq $initial) {
                throw "Switch T $($case.Number) did not move toward the opposite state."
            }
            for ($i = 0; $i -lt 105; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewAngle') -ne $targetAngle) {
                throw "Switch T $($case.Number) did not reach the opposite state."
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Switch T $($case.Number) was not restored." }
        }
    }
    $designer.SetSwitchPreview($false)
    $stage.SetCell(5, 5, 'a', $false, 1)
    foreach ($number in 2, 3) {
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -lt 55; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewY') -ne 50) { throw "Falling platform $number passed through the ground." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Falling platform $number was not restored after collision." }
    }
    $stage.SetCell(5, 5, '.', $false, 1)
    $stage.SetCell(3, 7, 'a', $false, 1)
    foreach ($number in 6) {
        (Get-Value $state 'ChipRegister')['Fire1'] = [string]$number
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -lt 20; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne 16) { throw "Rideable Kaiole $number passed through the wall." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Rideable Kaiole $number was not restored." }
    }
    (Get-Value $state 'ChipRegister')['Fire1'] = '62'
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 3)))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None' -or
        (Get-ImageDigest $buffer) -ne $before) { throw 'Directional rideable Kaiole should not start a preview.' }
    $stage.SetCell(3, 7, '.', $false, 1)
    foreach ($cell in 'I', 'J') {
        $poppie = $modernChips.Mapchip | Where-Object { $_.character -eq $cell } | Select-Object -First 1
        $designer.DrawItemRef[$cell] = $poppie
        if ($cell -eq 'I') { (Get-Value $state 'ChipRegister')['PoppieA'] = '1' }
        $stage.SetCell(3, 4, $cell, $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        $initial = Get-ImageDigest $buffer
        $expectedCount = if ($cell -eq 'J') { 3 } else { 1 }
        if ((Get-Value $designer 'objectPreviewGroupCount') -ne $expectedCount) { throw 'Incorrect Poppie count.' }
        for ($i = 0; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $positions = Get-Value $designer 'objectPreviewGroupX'
        if ($positions[0] -ne -24 -or ($cell -eq 'J' -and ($positions[1] -ne 56 -or $positions[2] -ne 116))) {
            throw "Poppie $cell did not move at its expected speed and initial offsets."
        }
        if ((Get-ImageDigest $buffer) -eq $initial) { throw "Poppie $cell did not move visually." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Poppie $cell did not restore its static image." }
    }
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::OrangeRed, 192, 384, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 208, 384, 16, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 224, 384, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Cyan, 256, 512, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 288, 512, 32, 32)
    $graphics.Dispose()
    (Get-Value $state 'ChipRegister')['PoppieA'] = '2'
    $stage.SetCell(3, 4, 'I', $false, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'PoppieFire') { throw 'Fire Poppie did not start.' }
    for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if (@((Get-Value $designer 'objectPreviewSparks'))[0] -ne [Drawing.Point]::new(-24, 0) -or
        $buffer.GetPixel(105, 97).ToArgb() -ne [Drawing.Color]::OrangeRed.ToArgb()) {
        throw 'Fire Poppie did not draw a moving spark.'
    }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Fire Poppie did not restore its static image.' }
    Start-Hover 144 112
    (Get-Value $state 'ChipRegister')['PoppieA'] = '1'
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None') {
        throw 'Fire Poppie did not stop when its attack parameter changed.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $designer.UpdateForegroundBuffer()
    (Get-Value $state 'ChipRegister')['PoppieA'] = '3'
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    for ($i = 0; $i -lt 32; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne -64) { throw 'Burst Poppie did not rise.' }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if (@((Get-Value $designer 'objectPreviewSparks'))[-1] -ne [Drawing.Point]::new(-12, -64)) {
        throw 'Burst Poppie did not fire its first spark.'
    }
    for ($i = 0; $i -lt 16; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if (@((Get-Value $designer 'objectPreviewSparks'))[-1] -ne [Drawing.Point]::new(-12, -32)) {
        throw 'Burst Poppie did not fire its second spark.'
    }
    for ($i = 0; $i -lt 15; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if (@((Get-Value $designer 'objectPreviewSparks'))[-1] -ne [Drawing.Point]::new(-12, 0)) {
        throw 'Burst Poppie did not fire its final spark.'
    }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Burst Poppie did not restore its static image.' }
    foreach ($case in @(
        @{ Value = '4'; Kind = 'PoppieBubble' },
        @{ Value = '5'; Kind = 'PoppieHurricane' }
    )) {
        (Get-Value $state 'ChipRegister')['PoppieA'] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind -or
            (Get-ImageDigest $buffer) -eq $before) { throw "$($case.Kind) did not render its attack." }
        if ($case.Value -eq '4') {
            $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
            if ($bubbles.Count -ne 3 -or $bubbles[0].Item1 -ne [Drawing.Point]::new(-9, 0) -or
                $bubbles[1].Item1 -ne [Drawing.Point]::new(-8, -5) -or
                $bubbles[2].Item1 -ne [Drawing.Point]::new(-8, 4) -or
                $buffer.GetPixel(120, 97).ToArgb() -ne [Drawing.Color]::Cyan.ToArgb()) {
                throw 'Bubble Poppie projectiles did not move in three directions.'
            }
        } else {
            $hurricanes = @(Get-Value $designer 'objectPreviewHurricanes')
            if ($hurricanes.Count -ne 1 -or $hurricanes[0].Item1 -ne 1 -or $hurricanes[0].Item2 -ne 3) {
                throw 'Hurricane Poppie did not start its expanding spiral.'
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    $designer.DrawItemRef['A'] = $player
    $previousAbility = (Get-Value $state 'ChipRegister')['tokugi']
    $previousPlayerCell = $stage.GetCell(3, 7, $false, 1)
    $stage.SetCell(3, 7, 'A', $false, 1)
    foreach ($ability in '1', '14') {
        (Get-Value $state 'ChipRegister')['tokugi'] = $ability
        foreach ($attack in '2', '4') {
            (Get-Value $state 'ChipRegister')['PoppieA'] = $attack
            $designer.UpdateForegroundBuffer()
            Start-Hover 144 112
            for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ($attack -eq '2' -and @((Get-Value $designer 'objectPreviewSparks'))[0].X -le 0) {
                throw "Fire Poppie did not shoot toward the player in mode $ability."
            }
            if ($attack -eq '2' -and ($buffer.GetPixel(161, 97).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb() -or
                $buffer.GetPixel(180, 97).ToArgb() -ne [Drawing.Color]::OrangeRed.ToArgb())) {
                throw "Fire Poppie did not flip its rightward spark in mode $ability."
            }
            if ($attack -eq '4' -and @((Get-Value $designer 'objectPreviewBubbles'))[0].Item2.X -le 0) {
                throw "Bubble Poppie did not shoot toward the player in mode $ability."
            }
            [void]$hoverStop.Invoke($designer, @())
        }
    }
    $stage.SetCell(3, 7, $previousPlayerCell, $false, 1)
    $previousPlayerCell = $stage.GetCell(3, 5, $false, 1)
    $stage.SetCell(3, 5, 'A', $false, 1)
    foreach ($attack in '2', '3') {
        (Get-Value $state 'ChipRegister')['PoppieA'] = $attack
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        $ticks = if ($attack -eq '3') { 33 } else { 5 }
        for ($i = 0; $i -lt $ticks; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if (@(Get-Value $designer 'objectPreviewSparks').Count -eq 0 -or
            @((Get-Value $designer 'objectPreviewSparks'))[0].X -le 0) {
            throw "Fire Poppie $attack did not preview its attack when the player was too close."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Fire Poppie $attack did not restore its image." }
    }
    $stage.SetCell(3, 5, $previousPlayerCell, $false, 1)
    $previousPlayerCell = $stage.GetCell(3, 23, $false, 1)
    $stage.SetCell(3, 23, 'A', $false, 1)
    foreach ($attack in '2', '4', '5') {
        (Get-Value $state 'ChipRegister')['PoppieA'] = $attack
        $designer.UpdateForegroundBuffer()
        Start-Hover 144 112
        for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $projectiles = switch ($attack) {
            '2' { @(Get-Value $designer 'objectPreviewSparks') }
            '4' { @(Get-Value $designer 'objectPreviewBubbles') }
            '5' { @(Get-Value $designer 'objectPreviewHurricanes') }
        }
        if (@($projectiles | Where-Object { $null -ne $_ }).Count -eq 0 -or
            (Get-Value $designer 'objectPreviewPlayerX') -ne 4 * 32 + 128) {
            throw "Poppie $attack did not preview its attack toward a distant player."
        }
        [void]$hoverStop.Invoke($designer, @())
    }
    $stage.SetCell(3, 23, $previousPlayerCell, $false, 1)
    $previousEdgeCell = $stage.GetCell(3, 0, $false, 1)
    (Get-Value $state 'ChipRegister')['PoppieA'] = '2'
    $stage.SetCell(3, 4, '.', $false, 1)
    $stage.SetCell(3, 0, 'I', $false, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(0, 3)))
    for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if (@(Get-Value $designer 'objectPreviewSparks').Count -eq 0 -or
        @((Get-Value $designer 'objectPreviewSparks'))[0].X -le 0) {
        throw 'Fire Poppie at the left edge did not preview its sparks on the map.'
    }
    [void]$stop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Edge fire Poppie did not restore its image.' }
    $stage.SetCell(3, 0, $previousEdgeCell, $false, 1)
    $stage.SetCell(3, 4, 'I', $false, 1)
    (Get-Value $state 'ChipRegister')['tokugi'] = $previousAbility
    $designer.DrawItemRef['T'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'T' } | Select-Object -First 1
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Purple, 256, 576, 64, 64)
    $graphics.Dispose()
    $stage.SetCell(3, 4, 'T', $false, 1)
    foreach ($case in @(
        @{ Value = '1'; Kind = 'BossKaioleWave'; FirstTick = 5 },
        @{ Value = '2'; Kind = 'BossKaioleBubble'; FirstTick = 10 },
        @{ Value = '3'; Kind = 'BossKaioleWhirlpool'; FirstTick = 5 },
        @{ Value = '4'; Kind = 'BossKaioleRapid'; FirstTick = 1 },
        @{ Value = '5'; Kind = 'BossKaioleHurricane'; FirstTick = 5 },
        @{ Value = '6'; Kind = 'BossKaioleRotate'; FirstTick = 1 },
        @{ Value = '8'; Kind = 'BossKaioleStraightWave'; FirstTick = 5 }
    )) {
        (Get-Value $state 'ChipRegister')['KaioleA'] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) {
            throw "$($case.Kind) did not start."
        }
        for ($i = 0; $i -lt $case.FirstTick; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($case.Value -in '1', '8') {
            $waves = @(Get-Value $designer 'objectPreviewWaves')
            if ($waves.Count -ne 1 -or $waves[0].Item1 -ne [Drawing.Point]::new(0, -16) -or $waves[0].Item3 -ne 4) {
                throw "$($case.Kind) did not create its first water pulse."
            }
        } elseif ($case.Value -eq '2') {
            $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
            if ($bubbles.Count -ne 8 -or $bubbles[0].Item1 -ne [Drawing.Point]::new(0, -24) -or
                $bubbles[0].Item2 -ne [Drawing.Point]::new(8, 0)) {
                throw 'Kaiole did not fire an eight-direction bubble burst.'
            }
        } elseif ($case.Value -eq '4') {
            $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
            if ($bubbles.Count -ne 2 -or $bubbles[0].Item1 -ne [Drawing.Point]::new(0, -16)) {
                throw 'Kaiole did not fire its first rapid-fire pair.'
            }
        } elseif ($case.Value -eq '6') {
            $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
            if ($bubbles.Count -ne 1 -or $bubbles[0].Item1 -ne [Drawing.Point]::new(-36, -16)) {
                throw 'Kaiole did not fire the first rotating shot.'
            }
        } else {
            $hurricanes = @(Get-Value $designer 'objectPreviewHurricanes')
            $offset = if ($case.Value -eq '3') { 0 } else { 10 }
            if ($hurricanes.Count -ne 1 -or $hurricanes[0].Item3 -ne $offset) {
                throw "Kaiole did not fire its first $($case.Kind) burst."
            }
        }
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($case.Value -in '1', '8') {
            for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $waves = @(Get-Value $designer 'objectPreviewWaves')
            $radius = if ($case.Value -eq '1') { 48 } else { 64 }
            if ($waves[0].Item3 -ne $radius -or $waves[0].Item1.X -ge 0 -or $waves[0].Item2.X -ge 0) {
                throw "$($case.Kind) did not grow and move toward the left."
            }
        }
        if ($case.Value -eq '6' -and (Get-Value $designer 'objectPreviewAngle') -ne 40) {
            throw 'Kaiole did not rotate during its attack.'
        }
        if ((Get-ImageDigest $buffer) -eq $before) { throw "$($case.Kind) did not draw its attack." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    $designer.DrawItemRef['S'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'S' } | Select-Object -First 1
    $stage.SetCell(3, 4, 'S', $false, 1)
    foreach ($case in @(
        @{ Value = '1'; Kind = 'BossGrounderEruption'; FirstTick = 3; Count = 2 },
        @{ Value = '2'; Kind = 'BossGrounderTurtle'; FirstTick = 1; Count = 1 },
        @{ Value = '3'; Kind = 'BossGrounderHinorarashi'; FirstTick = 5; Count = 1 },
        @{ Value = '4'; Kind = 'BossGrounderMariri'; FirstTick = 1; Count = 1 },
        @{ Value = '5'; Kind = 'BossGrounderCannon'; FirstTick = 1; Count = 1 }
    )) {
        (Get-Value $state 'ChipRegister')['GrounderA'] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) {
            throw "$($case.Kind) did not start."
        }
        for ($i = 0; $i -lt $case.FirstTick; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $field = if ($case.Value -in '2', '3', '4') { 'objectPreviewThrownEnemies' } else { 'objectPreviewRocks' }
        $objects = @(Get-Value $designer $field)
        if ($objects.Count -ne $case.Count) { throw "$($case.Kind) did not fire." }
        $position = $objects[0].Item1
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $objects = @(Get-Value $designer $field)
        if ($objects[0].Item1 -eq $position) { throw "$($case.Kind) projectile did not move." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    $savedGrounderCells = @{}
    foreach ($row in 4, 6) {
        foreach ($x in 0..21) {
            $savedGrounderCells["${row},${x}"] = $stage.GetCell($row, $x, $false, 1)
            $stage.SetCell($row, $x, $(if ($row -eq 6 -or ($x -ge 8 -and $x -le 18)) { 'a' } else { '.' }), $false, 1)
        }
    }
    $savedBossCell = $stage.GetCell(3, 12, $false, 1)
    $stage.SetCell(3, 4, '.', $false, 1)
    $stage.SetCell(3, 12, 'S', $false, 1)
    (Get-Value $state 'ChipRegister')['GrounderA'] = '2'
    $savedTurtleSprite = $bitmap.Clone([Drawing.Rectangle]::new(0, 448, 32, 32), $bitmap.PixelFormat)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Fuchsia, 0, 448, 32, 32)
    $graphics.Dispose()
    $designer.UpdateForegroundBuffer()
    Start-Hover 400 112
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    Set-Value $designer 'objectPreviewSwitchState' 250
    $wasLanded = $false
    $fell = $false
    for ($i = 0; $i -lt 100; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $enemies = @(Get-Value $designer 'objectPreviewThrownEnemies')
        if ($enemies.Count -ne 1) { throw 'Grounder turtle disappeared before reaching the cliff.' }
        $enemy = $enemies[0]
        if ($enemy.Item3) { $wasLanded = $true }
        elseif ($wasLanded) { $fell = $true; break }
    }
    if (!$fell -or $enemy.Item1 -ne [Drawing.Point]::new(-160, 0)) {
        throw 'Grounder turtle did not align with the cliff before falling.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    $enemy = @(Get-Value $designer 'objectPreviewThrownEnemies')[0]
    if ($enemy.Item1 -ne [Drawing.Point]::new(-160, 5)) {
        throw 'Grounder turtle did not fall straight down at the game speed.'
    }
    if ($buffer.GetPixel(240, 116).ToArgb() -ne [Drawing.Color]::Fuchsia.ToArgb()) {
        throw 'Falling Grounder turtle was not rendered in the designer.'
    }
    for ($i = 0; $i -lt 15 -and !$enemy.Item3; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $enemy = @(Get-Value $designer 'objectPreviewThrownEnemies')[0]
    }
    if (!$enemy.Item3 -or $enemy.Item1 -ne [Drawing.Point]::new(-160, 64)) {
        throw 'Grounder turtle did not land on the lower floor.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    $enemy = @(Get-Value $designer 'objectPreviewThrownEnemies')[0]
    if ($enemy.Item1.X -ne -163) { throw 'Grounder turtle did not resume walking after falling.' }
    $thrownEnemies = (Get-Field $designer 'objectPreviewThrownEnemies').GetValue($designer)
    $thrownEnemies.Clear()
    $thrownEnemies.Add([ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
        [Drawing.Point]::new(192, 0), [Drawing.Point]::new(3, 0), $true, 0, $false))
    for ($i = 0; $i -lt 12; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $enemy = @($thrownEnemies)[0]
        if (!$enemy.Item3) { break }
    }
    if ($enemy.Item3 -or $enemy.Item1 -ne [Drawing.Point]::new(224, 0)) {
        throw 'Grounder turtle did not align with the right cliff before falling.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    $enemy = @($thrownEnemies)[0]
    if ($enemy.Item1 -ne [Drawing.Point]::new(224, 5)) {
        throw 'Grounder turtle did not fall straight down from the right cliff.'
    }
    for ($i = 0; $i -lt 15 -and !$enemy.Item3; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $enemy = @($thrownEnemies)[0]
    }
    if (!$enemy.Item3 -or $enemy.Item1 -ne [Drawing.Point]::new(224, 64)) {
        throw 'Grounder turtle did not land after falling from the right cliff.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if (@($thrownEnemies)[0].Item1.X -ne 227) { throw 'Grounder turtle did not resume walking right.' }
    [void]$hoverStop.Invoke($designer, @())
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedTurtleSprite, 0, 448)
    $graphics.Dispose()
    $savedTurtleSprite.Dispose()
    $stage.SetCell(3, 12, $savedBossCell, $false, 1)
    $stage.SetCell(3, 4, 'S', $false, 1)
    foreach ($row in 4, 6) {
        foreach ($x in 0..21) { $stage.SetCell($row, $x, $savedGrounderCells["${row},${x}"], $false, 1) }
    }
    $designer.DrawItemRef['Z'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'Z' } | Select-Object -First 1
    (Get-Value $state 'ChipRegister')['oriboss_v'] = '1'
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Orange, 256, 736, 64, 64)
    $graphics.Dispose()
    $stage.SetCell(3, 4, 'Z', $false, 1)
    for ($x = 0; $x -lt 15; $x++) { $stage.SetCell(4, $x, 'a', $false, 1) }
    foreach ($case in @(
        @{ Value = '1'; Kind = 'BossSenkuuzaGrenade'; Count = 1 },
        @{ Value = '5'; Kind = 'BossSenkuuzaMeteor'; Count = 2 }
    )) {
        (Get-Value $state 'ChipRegister')['SenkuuzaA'] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) { throw "$($case.Kind) did not start." }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $rocks = @(Get-Value $designer 'objectPreviewRocks')
        if ($rocks.Count -ne $case.Count) { throw "$($case.Kind) did not fire." }
        $position = $rocks[0].Item1
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $rocks = @(Get-Value $designer 'objectPreviewRocks')
        if ($rocks[0].Item1 -eq $position) { throw "$($case.Kind) projectile did not move." }
        if ($case.Value -eq '1') {
            for ($i = 0; $i -lt 16; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if (@(Get-Value $designer 'objectPreviewExplosions').Count -lt 1) {
                throw 'Senkuuza grenade did not explode on the floor.'
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    foreach ($case in @(
        @{ Value = '2'; Kind = 'BossSenkuuzaBarrier'; Speed = -12; Angle = 42 },
        @{ Value = '3'; Kind = 'BossSenkuuzaFastBarrier'; Speed = -18; Angle = 42 },
        @{ Value = '4'; Kind = 'BossSenkuuzaJumpBarrier'; Speed = -3; Angle = 42 },
        @{ Value = '6'; Kind = 'BossSenkuuzaRotate'; Speed = -12; Angle = -315 },
        @{ Value = '7'; Kind = 'BossSenkuuzaFastRotate'; Speed = -18; Angle = -630 },
        @{ Value = '8'; Kind = 'BossSenkuuzaJumpRotate'; Speed = -3; Angle = -315 }
    )) {
        (Get-Value $state 'ChipRegister')['SenkuuzaA'] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) { throw "$($case.Kind) did not start." }
        for ($i = 0; $i -lt 26; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne $case.Speed -or
            (Get-Value $designer 'objectPreviewAngle') -ne $case.Angle) {
            throw "$($case.Kind) did not charge and move as expected."
        }
        if ($case.Value -in '4', '8' -and (Get-Value $designer 'objectPreviewY') -ge 0) {
            throw "$($case.Kind) did not jump."
        }
        if ((Get-ImageDigest $buffer) -eq $before) { throw "$($case.Kind) did not draw." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    (Get-Value $state 'ChipRegister')['oriboss_v'] = '3'
    $bossChip = New-Object2 $chipType
    $bossChip.value = '2'
    $getPreviewKind = $designer.GetType().GetMethod('GetObjectPreviewKind', $flags)
    if ($getPreviewKind.Invoke($designer, @($designer.DrawItemRef['Z'], $bossChip)).ToString() -ne 'OriginalBoss') {
        throw 'Original boss was not selected instead of Senkuuza.'
    }
    $bossProject = $assembly.GetType('MasaoPlus.Project').GetMethod('ParseXML').Invoke($null,
        @((Resolve-Path (Join-Path $sampleDirectory 'game16.spj')).Path))
    $bossParameters = $bossProject.Config.Configurations
    for ($i = 0; $i -lt $bossParameters.Length; $i++) {
        $parameter = $bossParameters[$i]
        switch ($parameter.Name) {
            'oriboss_v' { $parameter.Value = '3' }
            'oriboss_ugoki' { $parameter.Value = '2' }
            'oriboss_waza1' { $parameter.Value = '2' }
            'oriboss_x' { $parameter.Value = '4' }
            'oriboss_y' { $parameter.Value = '3' }
        }
        $bossParameters[$i] = $parameter
    }
    $previousWhere = Get-Value $cpd 'where'
    Set-Value $cpd 'where' (Resolve-Path $sampleDirectory).Path
    Set-Value $projectConfig 'Configurations' $bossParameters
    $bossImage = [Drawing.Image]::FromFile((Resolve-Path (Join-Path $sampleDirectory 'boss2_l.gif')).Path)
    $designer.DrawOribossOrig = $bossImage
    foreach ($version in '3', '2') {
        (Get-Value $state 'ChipRegister')['oriboss_v'] = $version
        (Get-Value $state 'ChipRegister')['oriboss_x'] = '4'
        (Get-Value $state 'ChipRegister')['oriboss_y'] = '3'
        for ($i = 0; $i -lt $bossParameters.Length; $i++) {
            if ($bossParameters[$i].Name -eq 'oriboss_v') {
                $parameter = $bossParameters[$i]
                $parameter.Value = $version
                $bossParameters[$i] = $parameter
            }
        }
        $stage.SetCell(3, 4, $(if ($version -eq '3') { 'Z' } else { '.' }), $false, 1)
        if ($version -eq '3') {
            $savedOriginalSlope = $stage.GetCell(4, 4, $false, 1)
            $savedOriginalFloor = $stage.GetCell(5, 3, $false, 1)
            $designer.DrawItemRef['<'] = New-MapChip '<' 'slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
            $stage.SetCell(4, 4, '<', $false, 1)
            $stage.SetCell(5, 3, 'a', $false, 1)
        }
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'OriginalBoss') {
            throw "Original boss placement $version did not start."
        }
        for ($i = 0; $i -lt 60; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if (!(Get-Value $designer 'originalBossFrame').draw) { throw "Original boss placement $version did not draw." }
        if ((Get-ImageDigest $buffer) -eq $before) { throw "Original boss placement $version did not animate." }
        if ($version -eq '3') {
            $shotType = $assembly.GetType('MasaoPlus.OriginalBossSimulation+Shot')
            $advanceShots = $designer.GetType().GetMethod('AdvanceOriginalBossShots', $flags)
            $shots = (Get-Field $designer 'originalBossShots').GetValue($designer)
            foreach ($code in 150, 450, 650) {
                $shots.Clear()
                $source = [Activator]::CreateInstance($shotType, [object[]]@(128, 448, $code, 2, 3, 0))
                $spawned = [Array]::CreateInstance($shotType, 1)
                $spawned.SetValue($source, 0)
                [void]$advanceShots.Invoke($designer, [object[]]@(,$spawned))
                $shot = @($shots)[0]
                $expectedVelocity = if ($code -eq 450) { -22 } else { -28 }
                if ($shot.VelocityY -ne $expectedVelocity) {
                    throw "Original boss thrown enemy $code had the wrong launch velocity."
                }
                if ($code -eq 650) {
                    $shot.X = 123
                    $shot.Y = 102
                    $shot.VelocityX = 5
                    $shot.VelocityY = 10
                    $shot.Falling = $true
                    $empty = [Array]::CreateInstance($shotType, 0)
                    [void]$advanceShots.Invoke($designer, [object[]]@(,$empty))
                    if (!$shot.Landed -or $shot.Y -ne 113) {
                        throw 'Original boss thrown Mariri did not land on the slope.'
                    }
                    continue
                }
                $shot.X = 96
                $shot.Y = 128
                $shot.VelocityX = if ($code -eq 450) { 4 } else { 3 }
                $shot.VelocityY = 0
                $shot.Landed = $true
                $empty = [Array]::CreateInstance($shotType, 0)
                for ($i = 0; $i -lt 10; $i++) {
                    [void]$advanceShots.Invoke($designer, [object[]]@(,$empty))
                }
                if (!$shot.Landed -or $shot.Y -ge 120 -or $shot.X -le 120) {
                    throw "Original boss thrown enemy $code did not climb the slope."
                }
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Original boss placement $version did not restore its static image." }
        if ($version -eq '3') {
            $stage.SetCell(4, 4, $savedOriginalSlope, $false, 1)
            $stage.SetCell(5, 3, $savedOriginalFloor, $false, 1)
        }
    }
    $designer.DrawOribossOrig = $null
    $bossImage.Dispose()
    Set-Value $cpd 'where' $previousWhere
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    (Get-Value $state 'ChipRegister')['oriboss_v'] = '1'
    for ($x = 0; $x -lt 15; $x++) { $stage.SetCell(4, $x, '.', $false, 1) }
    $stage.SetCell(3, 4, '.', $false, 1)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Orange, 0, 448, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 32, 448, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 64, 480, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 96, 480, 32, 32)
    $graphics.Dispose()
    $cache = Get-Value $designer 'chipBitmapCache'
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    for ($x = 0; $x -lt 15; $x++) { $stage.SetCell(4, $x, 'a', $false, 1) }
    foreach ($cell in 'B', 'C', 'D') {
        $turtle = $modernChips.Mapchip | Where-Object { $_.character -eq $cell } | Select-Object -First 1
        $designer.DrawItemRef[$cell] = $turtle
        $stage.SetCell(3, 4, $cell, $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        $count = if ($cell -eq 'D') { 3 } else { 1 }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Turtle' -or
            (Get-Value $designer 'objectPreviewGroupCount') -ne $count) { throw "Turtle $cell did not start." }
        $initial = Get-ImageDigest $buffer
        for ($i = 0; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $positions = Get-Value $designer 'objectPreviewGroupX'
        if ($positions[0] -ne -24 -or ($cell -eq 'D' -and ($positions[1] -ne 51 -or $positions[2] -ne 126))) {
            throw "Turtle $cell did not walk at the expected speed or group offsets."
        }
        if ((Get-ImageDigest $buffer) -eq $initial) { throw "Turtle $cell did not move visually." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Turtle $cell did not restore its static image." }
    }
    $designer.DrawItemRef['G'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'G' } | Select-Object -First 1
    function Test-LadderWalking($map, [bool]$third) {
        $empty = if ($third) { '0' } else { '.' }
        $block = if ($third) { '97' } else { 'a' }
        $savedCells = @{}
        foreach ($y in 3, 4) {
            foreach ($x in 2..8) { $savedCells["$x,$y"] = $map.GetCell($y, $x, $third, 1) }
        }
        $savedFire2 = $register['Fire2']
        $hadFire2 = $register.ContainsKey('Fire2')
        $savedV = $designer.DrawItemRef['V']
        $hadLadder = $designer.DrawItemRef.ContainsKey(']')
        $savedLadder = if ($hadLadder) { $designer.DrawItemRef[']'] } else { $null }
        $register['Fire2'] = '1010'
        if ($third) {
            $ladder = New-MapChip ']' 'ladder' ([Drawing.Point]::new(0, 96)) ([Drawing.Size]::Empty)
            $ladder.code = '93'
            $designer.DrawItemCodeRef['93'] = $ladder
            $ladder.code = '2010'
            $designer.DrawItemCodeRef['2010'] = $ladder
            foreach ($cell in 'B', 'C', 'G') {
                $enemy = $modernChips.Mapchip | Where-Object { $_.character -ceq $cell } | Select-Object -First 1
                $designer.DrawItemCodeRef[[string][int][char]$cell] = $enemy
            }
        } else {
            $designer.DrawItemRef[']'] = New-MapChip ']' 'ladder' ([Drawing.Point]::new(0, 96)) ([Drawing.Size]::Empty)
            $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
        }
        $ladders = if ($third) { @('93', '2010') } else { @(']', 'V') }
        foreach ($ladderCell in $ladders) {
            foreach ($cell in 'B', 'C', 'G') {
                $enemyCell = if ($third) { [string][int][char]$cell } else { $cell }
                foreach ($direction in -1, 1) {
                    foreach ($x in 2..8) {
                        $map.SetCell(3, $x, $empty, $third, 1)
                        $map.SetCell(4, $x, $block, $third, 1)
                    }
                    $map.SetCell(3, 4, $enemyCell, $third, 1)
                    $map.SetCell(4, (4 + $direction), $ladderCell, $third, 1)
                    $designer.UpdateForegroundBuffer()
                    $before = Get-ImageDigest $buffer
                    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 3)))
                    $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                    $directions[0] = $direction
                    for ($i = 0; $i -lt 11; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                    if ((Get-Value $designer 'objectPreviewGroupX')[0] * $direction -lt 32 -or
                        (Get-Value $designer 'objectPreviewGroupY')[0] -ne 0 -or
                        $directions[0] -ne $direction -or (Get-Value $designer 'objectPreviewGroupFalling')[0]) {
                        throw "$cell did not walk onto ladder $ladderCell in direction $direction (third=$third)."
                    }
                    if ($cell -in 'B', 'G' -and $direction -eq 1 -and $ladderCell -in ']', '93') {
                        $speed = if ($cell -eq 'G') { 4 } else { 3 }
                        $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                            [Drawing.Point]::Empty, [Drawing.Point]::new($speed, 0), $true, 0, $false)
                        $advanceThrown = $designer.GetType().GetMethod('AdvancePreviewThrownEnemy', $flags)
                        for ($i = 0; $i -lt 11; $i++) {
                            $arguments = [object[]]@($enemy, $false, ($cell -eq 'G'))
                            [void]$advanceThrown.Invoke($designer, $arguments)
                            $enemy = $arguments[0]
                        }
                        if (!$enemy.Item3 -or $enemy.Item5 -or $enemy.Item1.X -lt 32) {
                            throw "Thrown $cell did not walk onto the ladder (third=$third)."
                        }
                    }
                    [void]$stop.Invoke($designer, @())
                    if ((Get-ImageDigest $buffer) -ne $before -or
                        $map.GetCell(4, (4 + $direction), $third, 1) -cne $ladderCell) {
                        throw "$cell ladder preview did not restore the map (third=$third)."
                    }
                }
            }
        }
        foreach ($y in 3, 4) {
            foreach ($x in 2..8) { $map.SetCell($y, $x, $savedCells["$x,$y"], $third, 1) }
        }
        $designer.DrawItemRef['V'] = $savedV
        if ($hadLadder) { $designer.DrawItemRef[']'] = $savedLadder }
        else { $designer.DrawItemRef.Remove(']') | Out-Null }
        if ($hadFire2) { $register['Fire2'] = $savedFire2 } else { $register.Remove('Fire2') | Out-Null }
    }
    Test-LadderWalking $stage $false
    function Test-WalkingWalls($map, [bool]$third) {
        $advanceThrown = $designer.GetType().GetMethod('AdvancePreviewThrownEnemy', $flags)
        $empty = if ($third) { '0' } else { '.' }
        $block = if ($third) { '97' } else { 'a' }
        $savedCells = @{}
        foreach ($y in 3, 4) {
            foreach ($x in 0..8) { $savedCells["$x,$y"] = $map.GetCell($y, $x, $third, 1) }
        }
        $savedCodes = @{}
        if ($third) {
            foreach ($code in '66', '67', '68', '71', '91', '107', '2020') {
                if ($designer.DrawItemCodeRef.ContainsKey($code)) { $savedCodes[$code] = $designer.DrawItemCodeRef[$code] }
            }
            foreach ($cell in 'B', 'C', 'D', 'G') {
                $designer.DrawItemCodeRef[[string][int][char]$cell] =
                    $modernChips.Mapchip | Where-Object { $_.character -ceq $cell } | Select-Object -First 1
            }
            $alias = $designer.DrawItemRef['a']
            $alias.code = '2020'
            $designer.DrawItemCodeRef['2020'] = $alias
            $platform = New-MapChip '[' 'one-way platform' ([Drawing.Point]::new(0, 96)) ([Drawing.Size]::Empty)
            $platform.code = '91'
            $designer.DrawItemCodeRef['91'] = $platform
            $designer.DrawItemCodeRef['107'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'k' } | Select-Object -First 1
        } else {
            $savedV = $designer.DrawItemRef['V']
            $savedPlatform = if ($designer.DrawItemRef.ContainsKey('[')) { $designer.DrawItemRef['['] } else { $null }
            $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
            $designer.DrawItemRef['['] = New-MapChip '[' 'one-way platform' ([Drawing.Point]::new(0, 96)) ([Drawing.Size]::Empty)
        }
        $hadFire2 = $register.ContainsKey('Fire2')
        $savedFire2 = $register['Fire2']
        $register['Fire2'] = '1020'
        $walls = if ($third) { @('97', '2020', '91', '107') } else { @('a', 'V', '[', 'k') }
        foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
            Set-Value $definitions 'Package' $package
            foreach ($cell in 'B', 'C', 'D', 'G') {
                foreach ($wall in $walls) {
                    foreach ($direction in -1, 1) {
                        foreach ($x in 0..8) {
                            $map.SetCell(3, $x, $empty, $third, 1)
                            $map.SetCell(4, $x, $block, $third, 1)
                        }
                        $enemyCell = if ($third) { [string][int][char]$cell } else { $cell }
                        $map.SetCell(3, 4, $enemyCell, $third, 1)
                        $map.SetCell(3, (4 + $direction), $wall, $third, 1)
                        $designer.UpdateForegroundBuffer()
                        $before = Get-ImageDigest $buffer
                        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 3)))
                        $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                        $positions = (Get-Field $designer 'objectPreviewGroupX').GetValue($designer)
                        for ($i = 0; $i -lt (Get-Value $designer 'objectPreviewGroupCount'); $i++) {
                            $directions[$i] = $direction
                            $positions[$i] = 0
                        }
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        for ($i = 0; $i -lt (Get-Value $designer 'objectPreviewGroupCount'); $i++) {
                            if ($directions[$i] -ne -$direction -or $positions[$i] -ne 0) {
                                $at = $designer.GetType().GetMethod('PreviewMapValueAt', $flags).Invoke($designer, @((4 + $direction) * 32 + 16, 3 * 32 + 1))
                                throw "$cell did not turn at wall $wall in direction $direction (third=$third, $package, actual=$($directions[$i]), x=$($positions[$i]), wallValue=$at)."
                            }
                        }
                        if ($cell -in 'B', 'G') {
                            $speed = if ($cell -eq 'G') { 4 } else { 3 }
                            $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                                [Drawing.Point]::Empty, [Drawing.Point]::new($direction * $speed, 0), $true, 0, $false)
                            $arguments = [object[]]@($enemy, $false, ($cell -eq 'G'))
                            [void]$advanceThrown.Invoke($designer, $arguments)
                            if ([Math]::Sign($arguments[0].Item2.X) -ne -$direction -or
                                $arguments[0].Item1.X -ne 0) {
                                throw "Thrown $cell did not turn at wall $wall (third=$third, $package)."
                            }
                            if ($cell -eq 'G') {
                                $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                                    [Drawing.Point]::new(0, -16), [Drawing.Point]::new($direction * 3, 0), $false, 0, $false)
                                $turned = $false
                                for ($step = 0; $step -lt 30; $step++) {
                                    $arguments = [object[]]@($enemy, $false, $true)
                                    if (!$advanceThrown.Invoke($designer, $arguments)) { throw 'Airborne thrown Hinorarashi disappeared.' }
                                    $enemy = $arguments[0]
                                    if ($enemy.Item3 -and [Math]::Sign($enemy.Item2.X) -eq -$direction) {
                                        $turned = $true
                                        break
                                    }
                                }
                                if (!$turned) { throw "Airborne thrown Hinorarashi did not turn after landing at $wall (third=$third, $package, direction=$direction)." }
                            }
                        }
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        if ($positions[0] * $direction -ge 0) {
                            throw "$cell did not walk away from wall $wall (third=$third, $package)."
                        }
                        [void]$stop.Invoke($designer, @())
                        if ((Get-ImageDigest $buffer) -ne $before -or
                            $map.GetCell(3, (4 + $direction), $third, 1) -cne $wall) {
                            throw "$cell wall preview did not restore its image and map."
                        }
                    }
                    foreach ($cell in 'B', 'G') {
                        foreach ($x in 0..8) {
                            $map.SetCell(3, $x, $empty, $third, 1)
                            $map.SetCell(4, $x, $block, $third, 1)
                        }
                        $map.SetCell(3, 0, $block, $third, 1)
                        $enemyCell = if ($third) { [string][int][char]$cell } else { $cell }
                        $map.SetCell(3, 1, $enemyCell, $third, 1)
                        $designer.UpdateForegroundBuffer()
                        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(1, 3)))
                        $speed = if ($cell -eq 'G') { 4 } else { 3 }
                        $thrown = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                            [Drawing.Point]::Empty, [Drawing.Point]::new(-$speed, 0), $true, 0, $false)
                        $arguments = [object[]]@($thrown, $false, ($cell -eq 'G'))
                        if (!$advanceThrown.Invoke($designer, $arguments) -or
                            $arguments[0].Item1.X -ne 0 -or $arguments[0].Item2.X -ne $speed) {
                            throw "Thrown $cell did not turn at the wall in the first map column (third=$third, $package)."
                        }
                        if ($cell -eq 'G') {
                            $mariri = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                                [Drawing.Point]::Empty, [Drawing.Point]::new(-5, -2), $false, 0, $true)
                            $arguments = [object[]]@($mariri, $true, $false)
                            if (!$advanceThrown.Invoke($designer, $arguments) -or $arguments[0].Item2.X -ne 5) {
                                throw "Thrown Mariri did not turn at the wall in the first map column (third=$third, $package)."
                            }
                        }
                        $map.SetCell(3, 0, $empty, $third, 1)
                        $arguments = [object[]]@($thrown, $false, ($cell -eq 'G'))
                        $alive = $true
                        for ($step = 0; $step -lt 12 -and $alive; $step++) {
                            $alive = $advanceThrown.Invoke($designer, $arguments)
                        }
                        if ($alive) { throw "Thrown $cell failed to leave an open left map edge (third=$third, $package)." }
                        $map.SetCell(3, 0, $block, $third, 1)
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        if ((Get-Value $designer 'objectPreviewGroupDirection')[0] -ne 1 -or
                            (Get-Value $designer 'objectPreviewGroupX')[0] -ne 0) {
                            throw "$cell did not turn at the wall in the first map column (third=$third, $package)."
                        }
                        [void]$stop.Invoke($designer, @())
                    }
                }
            }
        }
        foreach ($y in 3, 4) {
            foreach ($x in 0..8) { $map.SetCell($y, $x, $savedCells["$x,$y"], $third, 1) }
        }
        if ($third) {
            foreach ($code in '66', '67', '68', '71', '91', '2020') {
                if ($savedCodes.ContainsKey($code)) { $designer.DrawItemCodeRef[$code] = $savedCodes[$code] }
                else { [void]$designer.DrawItemCodeRef.Remove($code) }
            }
        } else {
            $designer.DrawItemRef['V'] = $savedV
            if ($null -ne $savedPlatform) { $designer.DrawItemRef['['] = $savedPlatform }
            else { [void]$designer.DrawItemRef.Remove('[') }
        }
        if ($hadFire2) { $register['Fire2'] = $savedFire2 } else { [void]$register.Remove('Fire2') }
        Set-Value $definitions 'Package' 'CanvasMasao.js'
    }
    Test-WalkingWalls $stage $false
    function Test-ChikorinThrownWall($map, [bool]$third) {
        $empty = if ($third) { '0' } else { '.' }
        $block = if ($third) { '97' } else { 'a' }
        $savedCells = @{}
        foreach ($y in 0..4) {
            foreach ($x in 0..15) {
                $savedCells["$x,$y"] = $map.GetCell($y, $x, $third, 1)
                $map.SetCell($y, $x, $(if ($y -eq 4) { $block } else { $empty }), $third, 1)
            }
        }
        $savedSprite = $bitmap.Clone([Drawing.Rectangle]::new(64, 480, 64, 32), $bitmap.PixelFormat)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        foreach ($x in 64, 96) {
            $graphics.FillRectangle([Drawing.Brushes]::Yellow, $x, 480, 16, 32)
            $graphics.FillRectangle([Drawing.Brushes]::Magenta, ($x + 16), 480, 16, 32)
        }
        $graphics.Dispose()
        $savedSetting = $register['ChikorinA']
        $register['ChikorinA'] = '2'
        if ($third) {
            $savedCode = if ($designer.DrawItemCodeRef.ContainsKey('5310')) { $designer.DrawItemCodeRef['5310'] } else { $null }
            $designer.DrawItemCodeRef['5310'] = $modernChips.VarietyChip | Where-Object { $_.code -eq '5310' } | Select-Object -First 1
        } else {
            $savedF = if ($designer.DrawItemRef.ContainsKey('F')) { $designer.DrawItemRef['F'] } else { $null }
            $designer.DrawItemRef['F'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'F' } | Select-Object -First 1
        }
        $map.SetCell(3, 12, $(if ($third) { '5310' } else { 'F' }), $third, 1)
        $map.SetCell(3, 6, $block, $third, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
        for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $thrown = (Get-Field $designer 'objectPreviewThrownEnemies').GetValue($designer)
        if ($thrown.Count -ne 1) { throw "Chikorin did not throw a Hinorarashi (third=$third)." }
        Set-Value $designer 'objectPreviewSwitchState' 500
        $turned = $false
        for ($i = 0; $i -lt 120; $i++) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ($thrown.Count -ne 1) { throw "Thrown Hinorarashi disappeared before turning (third=$third)." }
            $enemy = @($thrown)[0]
            if ($enemy.Item3 -and $enemy.Item2.X -gt 0) { $turned = $true; break }
        }
        if (!$turned) { throw "Chikorin's thrown Hinorarashi failed to turn at a wall (third=$third)." }
        $x = 12 * 32 + $enemy.Item1.X
        $y = 3 * 32 + $enemy.Item1.Y
        if ($buffer.GetPixel($x + 8, $y + 16).ToArgb() -ne [Drawing.Color]::Magenta.ToArgb() -or
            $buffer.GetPixel($x + 24, $y + 16).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb()) {
            throw "Turned Hinorarashi was not visibly flipped (third=$third, position=$x,$y)."
        }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if (@($thrown)[0].Item1.X -le $enemy.Item1.X) { throw 'Turned Hinorarashi did not walk away from the wall.' }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Chikorin throw preview did not restore the image.' }

        $savedFire2 = $register['Fire2']
        $register['Fire2'] = '1020'
        if ($third) {
            $savedWall = if ($designer.DrawItemCodeRef.ContainsKey('2020')) { $designer.DrawItemCodeRef['2020'] } else { $null }
            $wallChip = New-MapChip '' 'wall' ([Drawing.Point]::new(0, 64)) ([Drawing.Size]::Empty)
            $wallChip.code = '2020'
            $designer.DrawItemCodeRef['2020'] = $wallChip
        } else {
            $savedWall = if ($designer.DrawItemRef.ContainsKey('V')) { $designer.DrawItemRef['V'] } else { $null }
            $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
        }
        $map.SetCell(3, 6, $empty, $third, 1)
        foreach ($y in 0..3) { $map.SetCell($y, 10, $(if ($third) { '2020' } else { 'V' }), $third, 1) }
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
        for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $thrown = (Get-Field $designer 'objectPreviewThrownEnemies').GetValue($designer)
        Set-Value $designer 'objectPreviewSwitchState' 500
        $turned = $false
        for ($i = 0; $i -lt 100; $i++) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ($thrown.Count -ne 1) { throw "Thrown Hinorarashi disappeared at the configured wall (third=$third)." }
            $enemy = @($thrown)[0]
            if (12 * 32 + $enemy.Item1.X -lt 11 * 32 - 2) {
                throw "Thrown Hinorarashi passed through the configured wall in flight (third=$third)."
            }
            if ($enemy.Item3 -and $enemy.Item2.X -gt 0) { $turned = $true; break }
        }
        if (!$turned) { throw "Thrown Hinorarashi failed to turn after hitting the configured wall (third=$third)." }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Configured-wall throw preview did not restore the image.' }

        foreach ($y in 0..3) { $map.SetCell($y, 10, $empty, $third, 1) }
        foreach ($wall in @($block, $(if ($third) { '2020' } else { 'V' }))) {
            $map.SetCell(3, 0, $wall, $third, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
            for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $thrown = (Get-Field $designer 'objectPreviewThrownEnemies').GetValue($designer)
            if ($thrown.Count -ne 1) { throw "Chikorin did not throw at the left-edge wall (third=$third)." }
            Set-Value $designer 'objectPreviewSwitchState' 500
            $turned = $false
            for ($i = 0; $i -lt 160; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                if ($thrown.Count -ne 1) { throw "Thrown Hinorarashi disappeared at the left-edge wall $wall (third=$third)." }
                $enemy = @($thrown)[0]
                if (12 * 32 + $enemy.Item1.X -lt 32) {
                    throw "Thrown Hinorarashi passed through the left-edge wall $wall (third=$third)."
                }
                if ($enemy.Item3 -and $enemy.Item2.X -gt 0) { $turned = $true; break }
            }
            if (!$turned) { throw "Thrown Hinorarashi did not turn at the left-edge wall $wall (third=$third)." }
            $x = 12 * 32 + $enemy.Item1.X
            $y = 3 * 32 + $enemy.Item1.Y
            if ($buffer.GetPixel($x + 8, $y + 16).ToArgb() -ne [Drawing.Color]::Magenta.ToArgb() -or
                $buffer.GetPixel($x + 24, $y + 16).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb()) {
                throw "Thrown Hinorarashi was not visibly turned at the left-edge wall $wall (third=$third)."
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if (@($thrown)[0].Item1.X -le $enemy.Item1.X) { throw 'Thrown Hinorarashi did not walk away from the left-edge wall.' }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before -or $map.GetCell(3, 0, $third, 1) -cne $wall) {
                throw 'Left-edge wall preview did not restore its image and map.'
            }
        }
        if ($third) {
            if ($null -eq $savedWall) { [void]$designer.DrawItemCodeRef.Remove('2020') }
            else { $designer.DrawItemCodeRef['2020'] = $savedWall }
        } elseif ($null -eq $savedWall) { [void]$designer.DrawItemRef.Remove('V') }
        else { $designer.DrawItemRef['V'] = $savedWall }
        $register['Fire2'] = $savedFire2

        foreach ($y in 0..4) {
            foreach ($x in 0..15) { $map.SetCell($y, $x, $savedCells["$x,$y"], $third, 1) }
        }
        if ($third) {
            if ($null -eq $savedCode) { [void]$designer.DrawItemCodeRef.Remove('5310') }
            else { $designer.DrawItemCodeRef['5310'] = $savedCode }
        } elseif ($null -eq $savedF) { [void]$designer.DrawItemRef.Remove('F') }
        else { $designer.DrawItemRef['F'] = $savedF }
        $register['ChikorinA'] = $savedSetting
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $graphics.DrawImageUnscaled($savedSprite, 64, 480)
        $graphics.Dispose()
        $savedSprite.Dispose()
    }
    Test-ChikorinThrownWall $stage $false
    $stage.SetCell(3, 4, 'G', $false, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    for ($i = 0; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Hinorarashi' -or
        (Get-Value $designer 'objectPreviewGroupX')[0] -ne -32 -or
        (Get-ImageDigest $buffer) -eq $before) { throw 'Hinorarashi did not walk at the expected speed.' }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Hinorarashi did not restore its static image.' }
    $startAt = $designer.GetType().GetMethod('StartObjectPreviewAt', $flags)
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        foreach ($cell in 'B', 'G') {
            foreach ($edge in @(
                @{ Column = 0; Direction = -1; Expected = 1 },
                @{ Column = 39; Direction = 1; Expected = -1 }
            )) {
                $oldEnemy = $stage.GetCell(3, $edge.Column, $false, 1)
                $oldFloor = $stage.GetCell(4, $edge.Column, $false, 1)
                $neighbor = $edge.Column + $edge.Expected
                $oldNeighbor = $stage.GetCell(4, $neighbor, $false, 1)
                $stage.SetCell(3, $edge.Column, $cell, $false, 1)
                $stage.SetCell(4, $edge.Column, 'a', $false, 1)
                $stage.SetCell(4, $neighbor, 'a', $false, 1)
                $designer.UpdateForegroundBuffer()
                $before = Get-ImageDigest $buffer
                [void]$startAt.Invoke($designer, @([Drawing.Point]::new($edge.Column, 3)))
                $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                $directions[0] = $edge.Direction
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                if ($directions[0] -ne $edge.Expected -or
                    (Get-Value $designer 'objectPreviewGroupX')[0] -ne 0 -or
                    (Get-Value $designer 'objectPreviewGroupY')[0] -ne 0) {
                    throw "$cell did not turn at map column $($edge.Column) for ${package}: kind=$((Get-Value $designer 'objectPreviewKind')), direction=$($directions[0]), x=$((Get-Value $designer 'objectPreviewGroupX')[0]), y=$((Get-Value $designer 'objectPreviewGroupY')[0])."
                }
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                if ((Get-Value $designer 'objectPreviewGroupX')[0] * $edge.Expected -le 0) {
                    throw "$cell did not resume walking after turning at the map edge."
                }
                [void]$stop.Invoke($designer, @())
                if ((Get-ImageDigest $buffer) -ne $before -or
                    $stage.GetCell(3, $edge.Column, $false, 1) -cne $cell) {
                    throw "$cell was not restored after its map-edge preview."
                }
                $stage.SetCell(3, $edge.Column, $oldEnemy, $false, 1)
                $stage.SetCell(4, $edge.Column, $oldFloor, $false, 1)
                $stage.SetCell(4, $neighbor, $oldNeighbor, $false, 1)
            }
        }
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    foreach ($cell in 'B', 'G') {
        $oldEnemy = $stage.GetCell(3, 1, $false, 1)
        $oldFloor = $stage.GetCell(4, 0, $false, 1)
        $stage.SetCell(3, 1, $cell, $false, 1)
        $stage.SetCell(4, 0, 'a', $false, 1)
        $designer.UpdateForegroundBuffer()
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(1, 3)))
        for ($i = 0; $i -lt 16; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewGroupDirection')[0] -ne 1 -or
            (Get-Value $designer 'objectPreviewGroupX')[0] -le -32) {
            throw "$cell disappeared or failed to walk back after approaching the left map edge."
        }
        [void]$stop.Invoke($designer, @())
        $stage.SetCell(3, 1, $oldEnemy, $false, 1)
        $stage.SetCell(4, 0, $oldFloor, $false, 1)
    }
    $designer.DrawItemRef['<'] = New-MapChip '<' 'up slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['>'] = New-MapChip '>' 'down slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['{'] = $modernChips.Mapchip | Where-Object { $_.character -eq '{' } | Select-Object -First 1
    $savedSlopeCells = @()
    foreach ($row in 3..6) {
        foreach ($column in 1..7) {
            $savedSlopeCells += @{ Row = $row; Column = $column; Cell = $stage.GetCell($row, $column, $false, 1) }
        }
    }
    function Test-ThrownSlopeMovement {
        $advanceThrown = $designer.GetType().GetMethod('AdvancePreviewThrownEnemy', $flags)
        foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
            Set-Value $definitions 'Package' $package
            foreach ($hinorarashi in $false, $true) {
                foreach ($slope in '<', '>', 'V263', 'V264') {
                    if ($slope.StartsWith('V') -and $package -eq 'CanvasMasao_v28.js') { continue }
                    $upRight = $slope -in '<', 'V263'
                    if ($slope.StartsWith('V')) {
                        $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
                        (Get-Value $state 'ChipRegister')['Fire2'] = $slope.Substring(1)
                    }
                    foreach ($ascending in $false, $true) {
                        foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
                        $lowColumn = if ($upRight) { 3 } else { 5 }
                        $highColumn = if ($upRight) { 5 } else { 3 }
                        $stage.SetCell(4, 4, $(if ($slope.StartsWith('V')) { 'V' } else { $slope }), $false, 1)
                        foreach ($column in @($lowColumn, $(if ($upRight) { 2 } else { 6 }))) {
                            $stage.SetCell(5, $column, 'a', $false, 1)
                        }
                        foreach ($column in @($highColumn, $(if ($upRight) { 6 } else { 2 }))) {
                            $stage.SetCell(4, $column, 'a', $false, 1)
                        }
                        $startColumn = if ($ascending) { $lowColumn } else { $highColumn }
                        $startRow = if ($ascending) { 4 } else { 3 }
                        $direction = if ($startColumn -lt 4) { 1 } else { -1 }
                        $speed = if ($hinorarashi) { 4 } else { 3 }
                        $origin = Get-Value $designer 'objectPreviewPoint'
                        $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                            [Drawing.Point]::new($startColumn * 32 - $origin.X * 32, $startRow * 32 - $origin.Y * 32),
                            [Drawing.Point]::new($direction * $speed, 0), $true, 0, $false)
                        $samples = 0
                        for ($i = 0; $i -lt 21; $i++) {
                            $arguments = [object[]]@($enemy, $false, $hinorarashi)
                            if (!$advanceThrown.Invoke($designer, $arguments)) { throw 'Thrown enemy disappeared on a slope.' }
                            $enemy = $arguments[0]
                            $x = $origin.X * 32 + $enemy.Item1.X
                            $y = $origin.Y * 32 + $enemy.Item1.Y
                            if (!$enemy.Item3 -or [Math]::Sign($enemy.Item2.X) -ne $direction) {
                                throw "Thrown enemy fell or turned on $slope ($package x=$x y=$y)."
                            }
                            if ([Math]::Floor(($x + 15) / 32) -eq 4 -and [Math]::Floor(($y + 31) / 32) -eq 4) {
                                $expectedY = if ($upRight) { 128 - (($x + 15) % 32) } else { 97 + (($x + 15) % 32) }
                                if ($y -ne $expectedY) { throw "Thrown enemy is not on $slope (x=$x y=$y expected=$expectedY)." }
                                $samples++
                            }
                        }
                        if ($samples -lt 5) { throw "Thrown enemy did not traverse $slope in $package." }
                    }
                }
            }
        }
    }
    Test-ThrownSlopeMovement
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $advanceThrown = $designer.GetType().GetMethod('AdvancePreviewThrownEnemy', $flags)
    $savedThrower = $stage.GetCell(2, 8, $false, 1)
    $designer.DrawItemRef['F'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'F' } | Select-Object -First 1
    foreach ($case in @(
        @{ Cell = 'S'; Setting = 'GrounderA'; Value = '2'; Speed = 3; Kind = 'BossGrounderTurtle' },
        @{ Cell = 'S'; Setting = 'GrounderA'; Value = '3'; Speed = 4; Kind = 'BossGrounderHinorarashi' },
        @{ Cell = 'F'; Setting = 'ChikorinA'; Value = '2'; Speed = 4; Kind = 'Chikorin' }
    )) {
        foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
        $stage.SetCell(4, 4, '<', $false, 1)
        $stage.SetCell(5, 3, 'a', $false, 1)
        $stage.SetCell(4, 5, 'a', $false, 1)
        $stage.SetCell(2, 8, $case.Cell, $false, 1)
        (Get-Value $state 'ChipRegister')[$case.Setting] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 2)))
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) { throw 'Thrower preview did not start.' }
        Set-Value $designer 'objectPreviewSwitchState' 250
        $enemies = (Get-Field $designer 'objectPreviewThrownEnemies').GetValue($designer)
        $enemies.Clear()
        $enemies.Add([ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
            [Drawing.Point]::new(96 - 256, 128 - 64), [Drawing.Point]::new($case.Speed, 0), $true, 0, $false))
        for ($i = 0; $i -lt 10; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $enemy = @($enemies)[0]
        $x = 256 + $enemy.Item1.X
        $y = 64 + $enemy.Item1.Y
        if (!$enemy.Item3 -or $x -lt 120 -or $y -ge 120) {
            throw "$($case.Kind) did not move its thrown enemy up the slope."
        }
        if ($case.Kind -eq 'BossGrounderTurtle' -and
            $buffer.GetPixel($x + 16, $y + 30).ToArgb() -notin @([Drawing.Color]::Blue.ToArgb(), [Drawing.Color]::Orange.ToArgb())) {
            throw 'The thrown turtle was obscured by the slope tile.'
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its slope preview." }
    }
    $stage.SetCell(2, 8, $savedThrower, $false, 1)
    foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
    $stage.SetCell(4, 4, '<', $false, 1)
    $origin = Get-Value $designer 'objectPreviewPoint'
    foreach ($hinorarashi in $false, $true) {
        $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
            [Drawing.Point]::new(128 - $origin.X * 32, 109 - $origin.Y * 32),
            [Drawing.Point]::new(-$(if ($hinorarashi) { 4 } else { 3 }), 0), $false, 0, $true)
        $arguments = [object[]]@($enemy, $false, $hinorarashi)
        [void]$advanceThrown.Invoke($designer, $arguments)
        $enemy = $arguments[0]
        if (!$enemy.Item3 -or $enemy.Item5 -or $enemy.Item1.Y + $origin.Y * 32 -ne 113) {
            throw 'Thrown enemy did not land on the slope after falling from a cliff.'
        }
    }
    $stage.SetCell(4, 4, 'a', $false, 1)
    foreach ($hinorarashi in $false, $true) {
        foreach ($direction in -1, 1) {
            $speed = if ($hinorarashi) { 4 } else { 3 }
            $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                [Drawing.Point]::new(128 - $origin.X * 32, 96 - $origin.Y * 32),
                [Drawing.Point]::new($direction * $speed, 0), $true, 0, $false)
            for ($i = 0; $i -lt 12 -and $enemy.Item3; $i++) {
                $arguments = [object[]]@($enemy, $false, $hinorarashi)
                [void]$advanceThrown.Invoke($designer, $arguments)
                $enemy = $arguments[0]
            }
            $expectedX = if ($direction -lt 0) { 96 } else { 160 }
            if ($enemy.Item3 -or !$enemy.Item5 -or $enemy.Item1.X + $origin.X * 32 -ne $expectedX) {
                throw 'Thrown enemy did not align with the cliff before falling.'
            }
            $arguments = [object[]]@($enemy, $false, $hinorarashi)
            [void]$advanceThrown.Invoke($designer, $arguments)
            if ($arguments[0].Item1.Y + $origin.Y * 32 -ne 101) {
                throw 'Thrown enemy did not fall straight down at the game speed.'
            }
        }
    }
    $stage.SetCell(4, 4, '<', $false, 1)
    $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
        [Drawing.Point]::new(128 - $origin.X * 32, 90 - $origin.Y * 32),
        [Drawing.Point]::new(-3, 10), $false, 0, $false)
    $arguments = [object[]]@($enemy, $false, $false)
    [void]$advanceThrown.Invoke($designer, $arguments)
    if (!$arguments[0].Item3 -or $arguments[0].Item1.Y + $origin.Y * 32 -ne 96) {
        throw 'Thrown turtle did not initially land at the slope tile top as in the game.'
    }
    $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
        [Drawing.Point]::new(123 - $origin.X * 32, 102 - $origin.Y * 32),
        [Drawing.Point]::new(5, 10), $false, 0, $true)
    $arguments = [object[]]@($enemy, $true, $false)
    [void]$advanceThrown.Invoke($designer, $arguments)
    if (!$arguments[0].Item3 -or $arguments[0].Item1.Y + $origin.Y * 32 -ne 113) {
        throw 'Thrown Mariri did not land on the straight slope after jumping.'
    }
    $oldCurveCell = $stage.GetCell(2, 4, $false, 1)
    $oldCurveSetting = (Get-Value $state 'ChipRegister')['Fire1']
    $designer.DrawItemRef['U'] = $modernU
    $stage.SetCell(4, 4, '.', $false, 1)
    $stage.SetCell(2, 4, 'U', $false, 1)
    foreach ($curveNumber in 119, 120, 121, 122) {
        (Get-Value $state 'ChipRegister')['Fire1'] = "$curveNumber"
        [void]$designer.GetType().GetMethod('CollectPreviewCurvedSlopes', $flags).Invoke($designer, @())
        $expectedY = if ($curveNumber -in 119, 121) { 158 } else { 34 }
        $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
            [Drawing.Point]::new(128 - $origin.X * 32, $expectedY - 11 - $origin.Y * 32),
            [Drawing.Point]::new(5, 10), $false, 0, $true)
        $arguments = [object[]]@($enemy, $true, $false)
        [void]$advanceThrown.Invoke($designer, $arguments)
        $enemy = $arguments[0]
        if (!$enemy.Item3 -or $enemy.Item1.Y + $origin.Y * 32 -ne $expectedY) {
            throw "Thrown Mariri did not land on curved slope $curveNumber."
        }
        for ($i = 0; $i -lt 10; $i++) {
            $arguments = [object[]]@($enemy, $true, $false)
            [void]$advanceThrown.Invoke($designer, $arguments)
            $enemy = $arguments[0]
        }
        if ($enemy.Item3 -or !$enemy.Item5 -or $enemy.Item2.Y -ne -17) {
            throw "Thrown Mariri did not jump again after landing on curved slope $curveNumber."
        }
    }
    (Get-Value $state 'ChipRegister')['Fire1'] = $oldCurveSetting
    $stage.SetCell(2, 4, $oldCurveCell, $false, 1)
    function Test-RideableCurves($map, [bool]$third) {
        $empty = if ($third) { '0' } else { '.' }
        $savedCells = @()
        foreach ($row in 0..7) {
            foreach ($column in 0..19) {
                $savedCells += @{ Y = $row; X = $column; Value = $map.GetCell($row, $column, $third, 1) }
                $map.SetCell($row, $column, $empty, $third, 1)
            }
        }
        $savedFire = $register['Fire1']
        $savedMariri = $register['MaririA']
        $savedAbility = $register['tokugi']
        $savedConfigurations = (Get-Field $projectConfig 'Configurations').GetValue($projectConfig)
        Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
        $oldMainWindow = Get-Value $global 'MainWnd'
        $oldExImage = $designer.DrawExOrig
        $testWindow = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($assembly.GetType('MasaoPlus.MainWindow'))
        $testWindow.MainDesigner = $designer
        Set-Value $global 'MainWnd' $testWindow
        $designer.DrawExOrig = [Drawing.Bitmap]::new(640, 256)
        $register['tokugi'] = '1'
        $register['MaririA'] = '2'
        $designer.DrawItemRef['U'] = $modernU
        $savedEnemyRefs = @{}
        foreach ($cell in 'E', 'O', 'R') {
            if ($designer.DrawItemRef.ContainsKey($cell)) { $savedEnemyRefs[$cell] = $designer.DrawItemRef[$cell] }
            $designer.DrawItemRef[$cell] = $modernChips.Mapchip |
                Where-Object { $_.character -ceq $cell } | Select-Object -First 1
        }
        $advanceBombs = $designer.GetType().GetMethod('AdvancePreviewBombs', $flags)
        $advanceThrown = $designer.GetType().GetMethod('AdvancePreviewThrownEnemy', $flags)
        foreach ($number in @(123..126) + @(135, 136, 137, 138, 139, 171, 172)) {
            $surfaceCell = if ($third) { [string](1000 + $number) } else { 'U' }
            if ($third) {
                $designer.DrawItemCodeRef[$surfaceCell] = $modernChips.VarietyChip |
                    Where-Object { $_.code -eq $surfaceCell } | Select-Object -First 1
            } else { $register['Fire1'] = [string]$number }
            $map.SetCell(6, 8, $surfaceCell, $third, 1)
            $centerX = switch ($number) { { $_ -in 123, 171, 172 } { 272 } { $_ -in 124, 138, 139 } { 256 } default { 376 } }
            $surfaceY = switch ($number) { { $_ -in 123, 171 } { 80 } 172 { 48 } 124 { 32 } 136 { 0 } { $_ -in 138, 139 } { 96 } default { 160 } }
            foreach ($case in @(
                @{ Cell = 'B'; Code = '5100'; Kind = 'Turtle' },
                @{ Cell = 'G'; Code = '5400'; Kind = 'Hinorarashi' },
                @{ Cell = 'O'; Code = '5601'; Kind = 'Mariri' },
                @{ Cell = 'E'; Code = '5200'; Kind = 'Pikachie' }
            )) {
                $enemyCell = if ($third) { $case.Code } else { $case.Cell }
                if ($third) {
                    $designer.DrawItemCodeRef[$enemyCell] = $modernChips.VarietyChip |
                        Where-Object { $_.code -eq $enemyCell } | Select-Object -First 1
                }
                $map.SetCell(1, 8, $enemyCell, $third, 1)
                [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 1)))
                if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind -or
                    @(Get-Value $designer 'objectPreviewCurvedSlopes').Count -ne 1) {
                    throw "$($case.Kind) did not find rideable surface $number, third=$third."
                }
                if ($case.Kind -in 'Turtle', 'Hinorarashi') {
                    $xs = (Get-Field $designer 'objectPreviewGroupX').GetValue($designer)
                    $ys = (Get-Field $designer 'objectPreviewGroupY').GetValue($designer)
                    $falling = (Get-Field $designer 'objectPreviewGroupFalling').GetValue($designer)
                    $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                    $xs[0] = $centerX - 15 - 256
                    $ys[0] = $surfaceY - 5 - 32
                    $falling[0] = $true
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ($ys[0] + 32 -ne $surfaceY -or $falling[0]) {
                        throw "$($case.Kind) did not land on surface $number, third=$third."
                    }
                    $minimum = switch ($number) { { $_ -in 123, 171 } { 272 - 76 - 15 } 172 { 272 - 102 - 15 } 124 { 256 - 115 - 15 } { $_ -in 138, 139 } { 256 - 64 - 15 } default { 256 - 7 } }
                    $xs[0] = $minimum + 1 - 256
                    $directions[0] = -1
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ($xs[0] + 256 -ne $minimum -or $directions[0] -ne 1) {
                        throw "$($case.Kind) did not turn at the edge of surface $number, third=$third."
                    }
                    $maximum = switch ($number) { { $_ -in 123, 171 } { 272 + 76 - 15 } 172 { 272 + 102 - 15 } 124 { 256 + 115 - 15 } { $_ -in 138, 139 } { 256 + 64 - 15 } default { 256 + 216 } }
                    $xs[0] = $maximum - 1 - 256
                    $directions[0] = 1
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ($xs[0] + 256 -ne $maximum -or $directions[0] -ne -1) {
                        throw "$($case.Kind) did not turn at the opposite edge of surface $number, third=$third."
                    }
                } else {
                    Set-Value $designer 'objectPreviewX' ($centerX - 15 - 256)
                    Set-Value $designer 'objectPreviewY' ($surfaceY - 2 - 32)
                    Set-Value $designer 'objectPreviewAngle' 1
                    Set-Value $designer 'objectPreviewSwitchState' 1
                    Set-Value $designer 'objectPreviewShockCounter' 0
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ((Get-Value $designer 'objectPreviewY') + 32 -ne $surfaceY -or
                        (Get-Value $designer 'objectPreviewSwitchState') -ne 0) {
                        throw "$($case.Kind) did not land on surface $number, third=$third."
                    }
                }
                [void]$stop.Invoke($designer, @())
                $map.SetCell(1, 8, $empty, $third, 1)
            }
            $airms = if ($third) { '5920' } else { 'R' }
            if ($third) {
                $designer.DrawItemCodeRef[$airms] = $modernChips.VarietyChip |
                    Where-Object { $_.code -eq $airms } | Select-Object -First 1
            }
            $map.SetCell(1, 8, $airms, $third, 1)
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 1)))
            foreach ($grenade in $false, $true) {
                $bombs = (Get-Field $designer 'objectPreviewBombs').GetValue($designer)
                $blasts = (Get-Field $designer 'objectPreviewBombBlasts').GetValue($designer)
                $bombs.Clear()
                $blasts.Clear()
                $position = [Drawing.Point]::new($centerX - 15 - 256, $surfaceY + 8 - 32 - $(if ($grenade) { 4 } else { 0 }))
                $bombs.Add([ValueTuple[Drawing.Point, Drawing.Point, bool]]::new($position, [Drawing.Point]::Empty, $grenade))
                [void]$advanceBombs.Invoke($designer, @())
                if ($bombs.Count -ne 0 -or $blasts.Count -ne 1 -or
                    $blasts[0].Item1.Y + 32 -ne $surfaceY + 16 -or $blasts[0].Item3 -ne $grenade) {
                    throw "Airms projectile did not explode on surface $number, grenade=$grenade third=$third."
                }
            }
            $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                [Drawing.Point]::new($centerX - 15 - 256 - 5, $surfaceY - 11 - 32),
                [Drawing.Point]::new(5, 10), $false, 0, $true)
            $arguments = [object[]]@($enemy, $true, $false)
            [void]$advanceThrown.Invoke($designer, $arguments)
            if (!$arguments[0].Item3 -or $arguments[0].Item1.Y + 32 -ne $surfaceY) {
                throw "Thrown Mariri did not land on surface $number, third=$third."
            }
            [void]$stop.Invoke($designer, @())
            $map.SetCell(1, 8, $empty, $third, 1)
            $map.SetCell(6, 8, $empty, $third, 1)
        }
        foreach ($number in 171, 172) {
            $surfaceCell = if ($third) { [string](1000 + $number) } else { 'U' }
            if ($third) {
                $designer.DrawItemCodeRef[$surfaceCell] = $modernChips.VarietyChip |
                    Where-Object { $_.code -eq $surfaceCell } | Select-Object -First 1
            } else { $register['Fire1'] = [string]$number }
            $map.SetCell(2, 8, $surfaceCell, $third, 1)
            $map.SetCell(7, 8, $(if ($third) { '97' } else { 'a' }), $third, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 2)))
            for ($i = 0; $i -lt 100 -and (Get-Value $designer 'objectPreviewVelocity') -ne -92; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            }
            $expected = 224 - $(if ($number -eq 171) { 96 } else { 128 }) - 1 - 80
            if ((Get-Value $designer 'objectPreviewVelocity') -ne -92 -or
                (Get-Value $designer 'objectPreviewY') -ne $expected) {
                throw "Bouncing circle $number did not collide with the floor, third=$third."
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ((Get-Value $designer 'objectPreviewY') -ge $expected) {
                throw "Bouncing circle $number did not rise after landing, third=$third."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Bouncing circle $number did not restore its image." }
            $map.SetCell(2, 8, $empty, $third, 1)
            $map.SetCell(7, 8, $empty, $third, 1)
        }
        foreach ($number in 133, 134) {
            $surfaceCell = if ($third) { [string](1000 + $number) } else { 'U' }
            if ($third) {
                $designer.DrawItemCodeRef[$surfaceCell] = $modernChips.VarietyChip |
                    Where-Object { $_.code -eq $surfaceCell } | Select-Object -First 1
            } else { $register['Fire1'] = [string]$number }
            $map.SetCell(6, 8, $surfaceCell, $third, 1)
            foreach ($case in @(
                @{ Cell = 'B'; Code = '5100'; Kind = 'Turtle' },
                @{ Cell = 'G'; Code = '5400'; Kind = 'Hinorarashi' },
                @{ Cell = 'O'; Code = '5601'; Kind = 'Mariri' },
                @{ Cell = 'E'; Code = '5200'; Kind = 'Pikachie' }
            )) {
                $enemyCell = if ($third) { $case.Code } else { $case.Cell }
                $map.SetCell(1, 8, $enemyCell, $third, 1)
                $designer.UpdateForegroundBuffer()
                $before = Get-ImageDigest $buffer
                [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 1)))
                if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind -or
                    @(Get-Value $designer 'objectPreviewCurvedSlopes').Count -ne 1) {
                    throw "$($case.Kind) did not find moving semicircle $number, third=$third."
                }
                Set-Value $designer 'objectPreviewTicks' 10
                $surfaceY = if ($number -eq 133) { 116 } else { 44 }
                if ($case.Kind -in 'Turtle', 'Hinorarashi') {
                    $xs = (Get-Field $designer 'objectPreviewGroupX').GetValue($designer)
                    $ys = (Get-Field $designer 'objectPreviewGroupY').GetValue($designer)
                    $falling = (Get-Field $designer 'objectPreviewGroupFalling').GetValue($designer)
                    $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                    $xs[0] = 376 - 15 - 256
                    $ys[0] = $surfaceY - 5 - 32
                    $falling[0] = $true
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ($ys[0] + 32 -ne $surfaceY -or $falling[0]) {
                        throw "$($case.Kind) did not land on moving semicircle $number, third=$third."
                    }
                    $directions[0] = 1
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    $center = $xs[0] + 256 + 15
                    $movement = if ($number -eq 133) { -48 } else { -112 }
                    $expectedY = 192 + $movement + 144 - [int][Math]::Floor([Math]::Sqrt(20736 - [Math]::Pow(376 - $center, 2))) - 32
                    if ($ys[0] + 32 -ne $expectedY) {
                        throw "$($case.Kind) did not follow moving semicircle $number, third=$third."
                    }
                    Set-Value $designer 'objectPreviewTicks' 39
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    $turnY = $ys[0]
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if (($number -eq 133 -and $ys[0] -le $turnY) -or
                        ($number -eq 134 -and $ys[0] -ge $turnY)) {
                        throw "$($case.Kind) did not follow the reversal of semicircle $number, third=$third."
                    }
                    $directions[0] = 0
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    $movingImage = Get-ImageDigest $buffer
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ((Get-ImageDigest $buffer) -eq $movingImage) {
                        throw "Moving semicircle $number did not animate during enemy preview, third=$third."
                    }
                } else {
                    Set-Value $designer 'objectPreviewX' (376 - 15 - 256)
                    Set-Value $designer 'objectPreviewY' ($surfaceY - 2 - 32)
                    Set-Value $designer 'objectPreviewAngle' 1
                    Set-Value $designer 'objectPreviewSwitchState' 1
                    Set-Value $designer 'objectPreviewShockCounter' 0
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ((Get-Value $designer 'objectPreviewY') + 32 -ne $surfaceY -or
                        (Get-Value $designer 'objectPreviewSwitchState') -ne 0) {
                        throw "$($case.Kind) did not land on moving semicircle $number, third=$third."
                    }
                }
                [void]$stop.Invoke($designer, @())
                if ((Get-ImageDigest $buffer) -ne $before) {
                    throw "Moving semicircle $number did not restore its static image after enemy preview, third=$third."
                }
                $map.SetCell(1, 8, $empty, $third, 1)
            }
            $map.SetCell(6, 8, $empty, $third, 1)
        }
        foreach ($derived in $false, $true) {
            $block = if ($third) { if ($derived) { '2020' } else { '97' } } else { if ($derived) { 'U' } else { 'a' } }
            if ($derived) {
                if ($third) {
                    $blockData = New-MapChip '' 'block' ([Drawing.Point]::Empty) ([Drawing.Size]::Empty)
                    $blockData.code = $block
                    $designer.DrawItemCodeRef[$block] = $blockData
                } else { $register['Fire1'] = '1020' }
            }
            $map.SetCell(5, 10, $block, $third, 1)
            $map.SetCell(1, 8, $(if ($third) { '5920' } else { 'R' }), $third, 1)
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 1)))
            foreach ($grenade in $false, $true) {
                $bombs = (Get-Field $designer 'objectPreviewBombs').GetValue($designer)
                $blasts = (Get-Field $designer 'objectPreviewBombBlasts').GetValue($designer)
                $bombs.Clear()
                $blasts.Clear()
                $initialY = 160 - $(if ($grenade) { 31 + 4 } else { 15 })
                $position = [Drawing.Point]::new(320 - 15 - 256, $initialY - 32)
                $bombs.Add([ValueTuple[Drawing.Point, Drawing.Point, bool]]::new($position, [Drawing.Point]::Empty, $grenade))
                [void]$advanceBombs.Invoke($designer, @())
                if ($bombs.Count -ne 0 -or $blasts.Count -ne 1 -or $blasts[0].Item1.Y + 32 -ne 144) {
                    throw "Airms projectile did not hit block, derived=$derived grenade=$grenade third=$third."
                }
            }
            [void]$stop.Invoke($designer, @())
            $map.SetCell(1, 8, $empty, $third, 1)
            $map.SetCell(5, 10, $empty, $third, 1)
        }
        foreach ($cell in $savedCells) { $map.SetCell($cell.Y, $cell.X, $cell.Value, $third, 1) }
        foreach ($cell in 'E', 'O', 'R') {
            if ($savedEnemyRefs.ContainsKey($cell)) { $designer.DrawItemRef[$cell] = $savedEnemyRefs[$cell] }
            else { [void]$designer.DrawItemRef.Remove($cell) }
        }
        $register['Fire1'] = $savedFire
        $register['MaririA'] = $savedMariri
        if ($null -eq $savedAbility) { $register.Remove('tokugi') | Out-Null } else { $register['tokugi'] = $savedAbility }
        Set-Value $projectConfig 'Configurations' $savedConfigurations
        $designer.DrawExOrig.Dispose()
        $designer.DrawExOrig = $oldExImage
        Set-Value $global 'MainWnd' $oldMainWindow
        $designer.UpdateForegroundBuffer()
    }
    Test-RideableCurves $stage $false
    $advanceCircle = $designer.GetType().GetMethod('AdvanceBouncingCircle', $flags)
    $circleArguments = [object[]]@([Drawing.Point]::new(640, 224), 171, 0, -60)
    [void]$advanceCircle.Invoke($designer, $circleArguments)
    if ($circleArguments[2] -ne -5 -or $circleArguments[3] -ne -56) {
        throw 'Bouncing circle did not truncate its upward velocity like the game.'
    }
    $circleArguments = [object[]]@([Drawing.Point]::new(640, 224), 171, 200, 64)
    [void]$advanceCircle.Invoke($designer, $circleArguments)
    if ($circleArguments[2] -ne 176) { throw 'Bouncing circle did not stop below the stage.' }
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        foreach ($cell in 'B', 'C', 'D', 'G', '{') {
            if ($cell -eq '{' -and $package -eq 'CanvasMasao_v28.js') { continue }
            foreach ($slope in '<', '>') {
                foreach ($ascending in $false, $true) {
                    foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
                    $lowColumn = if ($slope -eq '<') { 3 } else { 5 }
                    $highColumn = if ($slope -eq '<') { 5 } else { 3 }
                    $stage.SetCell(4, 4, $slope, $false, 1)
                    foreach ($column in @($lowColumn, $(if ($slope -eq '<') { 2 } else { 6 }))) {
                        $stage.SetCell(5, $column, 'a', $false, 1)
                    }
                    foreach ($column in @($highColumn, $(if ($slope -eq '<') { 6 } else { 2 }))) {
                        $stage.SetCell(4, $column, 'a', $false, 1)
                    }
                    $startColumn = if ($ascending) { $lowColumn } else { $highColumn }
                    $startRow = if ($ascending) { 4 } else { 3 }
                    $direction = if ($startColumn -lt 4) { 1 } else { -1 }
                    $stage.SetCell($startRow, $startColumn, $cell, $false, 1)
                    $designer.UpdateForegroundBuffer()
                    $before = Get-ImageDigest $buffer
                    [void]$startAt.Invoke($designer, @([Drawing.Point]::new($startColumn, $startRow)))
                    $expectedKind = if ($cell -eq 'G') { 'Hinorarashi' } elseif ($cell -eq '{') { 'ChasingTurtle' } else { 'Turtle' }
                    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $expectedKind) {
                        throw "$cell slope preview did not start for $package."
                    }
                    $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                    $directions[0] = $direction
                    if ($cell -eq '{') {
                        $falling = (Get-Field $designer 'objectPreviewGroupFalling').GetValue($designer)
                        $falling[0] = $false
                        Set-Value $designer 'objectPreviewPlayerY' ([int]-1000)
                    }
                    $samples = 0
                    for ($i = 0; $i -lt 21; $i++) {
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        $x = $startColumn * 32 + (Get-Value $designer 'objectPreviewGroupX')[0]
                        $y = $startRow * 32 + (Get-Value $designer 'objectPreviewGroupY')[0]
                        if ($cell -eq 'B' -and $slope -eq '<' -and $ascending -and $i -eq 5) {
                            if ($buffer.GetPixel($x + 16, $y + 30).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
                                throw 'Turtle on the slope was obscured by the slope tile.'
                            }
                        }
                        if ($directions[0] -ne $direction) {
                            throw "$cell turned unexpectedly on $slope for $package (x=$x y=$y)."
                        }
                        if ([Math]::Floor(($x + 15) / 32) -eq 4 -and [Math]::Floor(($y + 31) / 32) -eq 4) {
                            $expectedY = if ($slope -eq '<') { 128 - (($x + 15) % 32) } else { 97 + (($x + 15) % 32) }
                            if ($y -ne $expectedY) {
                                throw "$cell is not on $slope for ${package}: x=$x y=$y expected=$expectedY."
                            }
                            $samples++
                        }
                    }
                    if ($samples -lt 5 -or [Math]::Abs($x - $startColumn * 32) -lt 50 -or
                        $(if ($ascending) { $y -ge $startRow * 32 - 20 } else { $y -le $startRow * 32 + 20 })) {
                        throw "$cell did not traverse $slope for $package (x=$x y=$y samples=$samples)."
                    }
                    [void]$stop.Invoke($designer, @())
                    if ((Get-ImageDigest $buffer) -ne $before) { throw "$cell did not restore its image after the slope preview." }
                }
            }
        }
    }
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        foreach ($cell in 'B', 'C', 'G') {
            foreach ($slope in '<', '>') {
                foreach ($ascending in $false, $true) {
                    foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
                    $lowColumn = if ($slope -eq '<') { 2 } else { 5 }
                    $highColumn = if ($slope -eq '<') { 5 } else { 2 }
                    if ($slope -eq '<') {
                        $stage.SetCell(5, 3, $slope, $false, 1)
                        $stage.SetCell(4, 4, $slope, $false, 1)
                        foreach ($column in 1, 2) { $stage.SetCell(6, $column, 'a', $false, 1) }
                        foreach ($column in 5, 6, 7) { $stage.SetCell(4, $column, 'a', $false, 1) }
                    } else {
                        $stage.SetCell(4, 3, $slope, $false, 1)
                        $stage.SetCell(5, 4, $slope, $false, 1)
                        foreach ($column in 5, 6, 7) { $stage.SetCell(6, $column, 'a', $false, 1) }
                        foreach ($column in 1, 2) { $stage.SetCell(4, $column, 'a', $false, 1) }
                    }
                    $startColumn = if ($ascending) { $lowColumn } else { $highColumn }
                    $startRow = if ($ascending) { 5 } else { 3 }
                    $direction = if ($startColumn -lt 4) { 1 } else { -1 }
                    $stage.SetCell($startRow, $startColumn, $cell, $false, 1)
                    $designer.UpdateForegroundBuffer()
                    [void]$startAt.Invoke($designer, @([Drawing.Point]::new($startColumn, $startRow)))
                    $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                    $directions[0] = $direction
                    for ($i = 0; $i -lt 26; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                    $x = (Get-Value $designer 'objectPreviewGroupX')[0]
                    $y = (Get-Value $designer 'objectPreviewGroupY')[0]
                    if ($directions[0] -ne $direction -or [Math]::Abs($x) -lt 70 -or
                        $(if ($ascending) { $y -ge -45 } else { $y -le 45 })) {
                        throw "$cell did not traverse consecutive $slope slopes for $package (x=$x y=$y)."
                    }
                    [void]$stop.Invoke($designer, @())
                }
            }
        }
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $oldSlopeEnemy = $stage.GetCell(2, 4, $false, 1)
    foreach ($cell in 'B', 'G') {
        foreach ($slope in '<', '>') {
            foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
            $stage.SetCell(4, 4, $slope, $false, 1)
            $stage.SetCell(2, 4, $cell, $false, 1)
            $designer.UpdateForegroundBuffer()
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 2)))
            for ($i = 0; $i -lt 10; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $expectedY = if ($slope -eq '<') { 113 } else { 112 }
            if (64 + (Get-Value $designer 'objectPreviewGroupY')[0] -ne $expectedY -or
                (Get-Value $designer 'objectPreviewGroupFalling')[0]) {
                throw "$cell did not land on $slope."
            }
            [void]$stop.Invoke($designer, @())
            foreach ($direction in -1, 1) {
                [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 2)))
                $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                $positionsY = (Get-Field $designer 'objectPreviewGroupY').GetValue($designer)
                $directions[0] = $direction
                $positionsY[0] = $expectedY - 64
                for ($i = 0; $i -lt 7; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                if ($directions[0] -ne -$direction -or (Get-Value $designer 'objectPreviewGroupFalling')[0]) {
                    throw "$cell did not turn at the unsupported end of $slope (direction=$direction)."
                }
                [void]$stop.Invoke($designer, @())
            }
        }
    }
    $oldCurveTop = $stage.GetCell(0, 4, $false, 1)
    $oldFireSetting = (Get-Value $state 'ChipRegister')['Fire1']
    $designer.DrawItemRef['U'] = $modernU
    foreach ($cell in 'B', 'G') {
        foreach ($curveNumber in 119, 120, 121, 122) {
            foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, '.', $false, 1) }
            $up = $curveNumber -in 119, 121
            $startRow = if ($up) { 3 } else { 0 }
            (Get-Value $state 'ChipRegister')['Fire1'] = "$curveNumber"
            $stage.SetCell(0, 4, '.', $false, 1)
            $stage.SetCell(2, 4, 'U', $false, 1)
            $stage.SetCell($startRow, 4, $cell, $false, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, $startRow)))
            for ($i = 0; $i -lt 40 -and (Get-Value $designer 'objectPreviewGroupCurve')[0] -lt 0; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            }
            if ((Get-Value $designer 'objectPreviewGroupCurve')[0] -lt 0) {
                throw "$cell did not land on curved slope $curveNumber."
            }
            $initialY = $startRow * 32 + (Get-Value $designer 'objectPreviewGroupY')[0]
            $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
            $directions[0] = 1
            for ($i = 0; $i -lt 30; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $x = 128 + (Get-Value $designer 'objectPreviewGroupX')[0]
            $y = $startRow * 32 + (Get-Value $designer 'objectPreviewGroupY')[0]
            $relativeX = $x + 15 - 128
            $distance = if ($relativeX -le 127) { $relativeX } else { 255 - $relativeX }
            $height = [int][Math]::Floor([Math]::Sqrt(25600 - $distance * $distance))
            $expectedY = if ($up -eq ($relativeX -le 127)) { $height } else { 192 - $height }
            if ($directions[0] -ne 1 -or $y -ne $expectedY -or
                $(if ($up) { $y -ge $initialY - 15 } else { $y -le $initialY + 15 })) {
                throw "$cell did not follow curved slope $curveNumber (x=$x y=$y expected=$expectedY)."
            }
            $positionsX = (Get-Field $designer 'objectPreviewGroupX').GetValue($designer)
            $positionsX[0] = -6
            $directions[0] = -1
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ($directions[0] -ne 1 -or $positionsX[0] -ne -7) {
                throw "$cell did not turn at the end of curved slope $curveNumber."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "$cell did not restore its image after the curved slope preview." }
        }
    }
    (Get-Value $state 'ChipRegister')['Fire1'] = $oldFireSetting
    $stage.SetCell(0, 4, $oldCurveTop, $false, 1)
    $stage.SetCell(2, 4, $oldSlopeEnemy, $false, 1)
    foreach ($saved in $savedSlopeCells) { $stage.SetCell($saved.Row, $saved.Column, $saved.Cell, $false, 1) }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $designer.DrawItemRef['{'] = $modernChips.Mapchip | Where-Object { $_.character -eq '{' } | Select-Object -First 1
    $designer.DrawItemRef['A'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'A' } | Select-Object -First 1
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    $savedPlayers = @()
    for ($y = 0; $y -lt 8; $y++) {
        for ($x = 0; $x -lt 40; $x++) {
            if ($stage.GetCell($y, $x, $false, 1) -ceq 'A') {
                $savedPlayers += @{ X = $x; Y = $y }
                $stage.SetCell($y, $x, '.', $false, 1)
            }
        }
    }
    $stage.SetCell(3, 4, '.', $false, 1)
    $stage.SetCell(3, 12, 'G', $false, 1)
    $stage.SetCell(1, 1, 'A', $false, 1)
    foreach ($mode in '1', '14', '15') {
        (Get-Value $state 'ChipRegister')['tokugi'] = $mode
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 400 112
        for ($i = 0; $i -lt 24; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if (@(Get-Value $designer 'objectPreviewShocks').Count -ne 0) { throw "Hinorarashi fired too early in mode $mode." }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $shocks = @(Get-Value $designer 'objectPreviewShocks')
        if ($mode -eq '14') {
            if ($shocks.Count -ne 1 -or $shocks[0].Item2.X -ge 0 -or $shocks[0].Item2.Y -ge 0) {
                throw 'Shooting mode Hinorarashi did not aim at the player.'
            }
            $position = $shocks[0].Item1
            $pixel = $buffer.GetPixel([int]$position.X + 2, [int]$position.Y + 2).ToArgb()
            if ($pixel -ne [Drawing.Color]::Blue.ToArgb() -and $pixel -ne [Drawing.Color]::Cyan.ToArgb()) {
                throw 'Hinorarashi shock was not drawn on the designer.'
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $shocks = @(Get-Value $designer 'objectPreviewShocks')
            if ($shocks[0].Item1.X -ge $position.X -or $shocks[0].Item1.Y -ge $position.Y) {
                throw 'Hinorarashi shock did not move toward the player.'
            }
            (Get-Value $state 'ChipRegister')['tokugi'] = '15'
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if (@(Get-Value $designer 'objectPreviewShocks').Count -ne 0) { throw 'Changing modes did not remove the shock.' }
        } elseif ($shocks.Count -ne 0) { throw "Hinorarashi fired in mode $mode." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Hinorarashi mode $mode did not restore its static image." }
    }
    foreach ($condition in 'below', 'close') {
        (Get-Value $state 'ChipRegister')['tokugi'] = '14'
        $designer.UpdateForegroundBuffer()
        Start-Hover 400 112
        for ($i = 0; $i -lt 24; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $enemyX = 12 * 32 + (Get-Value $designer 'objectPreviewGroupX')[0]
        if ($condition -eq 'below') {
            Set-Value $designer 'objectPreviewPlayerY' 128
        } else {
            Set-Value $designer 'objectPreviewPlayerX' $enemyX
            Set-Value $designer 'objectPreviewPlayerY' 96
        }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if (@(Get-Value $designer 'objectPreviewShocks').Count -ne 0) { throw "Hinorarashi fired when player was $condition." }
        [void]$hoverStop.Invoke($designer, @())
    }
    $stage.SetCell(3, 12, '.', $false, 1)
    $stage.SetCell(1, 1, '.', $false, 1)
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    foreach ($cell in 'E', 'F', '}', 'O', 'P', 'Q', 'R', 'W', 'X') {
        $designer.DrawItemRef[$cell] = $modernChips.Mapchip | Where-Object { $_.character -ceq $cell } | Select-Object -First 1
    }
    $stage.SetCell(1, 1, 'A', $false, 1)
    foreach ($case in @(
        @{ Cell = 'F'; Setting = 'ChikorinA'; Value = '1'; Ticks = 2; Field = 'objectPreviewDirectShots' },
        @{ Cell = 'F'; Setting = 'ChikorinA'; Value = '7'; Ticks = 2; Field = 'objectPreviewDirectShots' },
        @{ Cell = 'F'; Setting = 'ChikorinA'; Value = '8'; Ticks = 16; Field = 'objectPreviewBeamAge' },
        @{ Cell = 'F'; Setting = 'ChikorinA'; Value = '9'; Ticks = 16; Field = 'objectPreviewBeamAge' },
        @{ Cell = 'E'; Setting = 'PikachiA'; Value = '1'; Ticks = 2; Field = 'objectPreviewY' },
        @{ Cell = 'O'; Setting = 'MaririA'; Value = '5'; Ticks = 12; Field = 'objectPreviewX' },
        @{ Cell = 'R'; Setting = 'AirmsA'; Value = '3'; Ticks = 2; Field = 'objectPreviewBombs' },
        @{ Cell = 'R'; Setting = 'AirmsA'; Value = '4'; Ticks = 2; Field = 'objectPreviewBombs' }
    )) {
        $register[$case.Setting] = $case.Value
        $stage.SetCell(3, 12, $case.Cell, $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 400 112
        for ($i = 0; $i -lt $case.Ticks; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $result = @(Get-Value $designer $case.Field)
        if ($result.Count -eq 0 -or ($result.Count -eq 1 -and $result[0] -is [int] -and $result[0] -eq 0)) {
            throw "$($case.Setting) $($case.Value) did not act when the real player was out of range."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Setting) did not restore its static image." }
    }
    $stage.SetCell(1, 1, '.', $false, 1)
    foreach ($mode in '1', '14', '15') {
        foreach ($variant in 1..9) {
            (Get-Value $state 'ChipRegister')['tokugi'] = $mode
            (Get-Value $state 'ChipRegister')['ChikorinA'] = [string]$variant
            $stage.SetCell(3, 12, 'F', $false, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 400 112
            Set-Value $designer 'objectPreviewPlayerX' $(if ($variant -eq 9) { 16 * 32 } else { 8 * 32 })
            Set-Value $designer 'objectPreviewPlayerY' (3 * 32)
            $ticks = if ($variant -ge 8) { 16 } else { 2 }
            for ($i = 0; $i -lt $ticks; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            }
            $shots = @(Get-Value $designer 'objectPreviewDirectShots')
            $thrown = @(Get-Value $designer 'objectPreviewThrownEnemies')
            $beam = Get-Value $designer 'objectPreviewBeamAge'
            if ($shots.Count -ne $(if ($variant -in 1, 6, 7) { 1 } else { 0 }) -or
                $thrown.Count -ne $(if ($variant -in 2, 3, 4, 5) { 1 } else { 0 }) -or
                ($beam -gt 0) -ne ($variant -ge 8)) {
                throw "Chikorin variant $variant failed in mode $mode."
            }
            if ($variant -in 1, 6 -and $shots[0].Item3 -ne $(if ($variant -eq 6) { 9 } else { 8 })) {
                throw "Chikorin variant $variant has the wrong terrain behavior."
            }
            if ($variant -in 2, 3, 4, 5 -and $thrown[0].Item2.Y -ne $(if ($variant -in 2, 3) { -22 } else { -28 })) {
                throw "Chikorin variant $variant threw the wrong enemy."
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Chikorin variant $variant did not restore its static image." }
        }
    }
    $codes = @('5300', '5310', '5311', '5312', '5313', '5301', '5320', '5330', '5335')
    for ($i = 0; $i -lt $codes.Count; $i++) {
        $data = $modernChips.VarietyChip | Where-Object { $_.code -eq $codes[$i] } | Select-Object -First 1
        $method = $preview.GetMethod('GetEnemyVariant', $flags)
        if ($method.Invoke($null, @($data, $data.Chips[0])) -ne $i + 1) {
            throw "Chikorin fixed code $($codes[$i]) has the wrong attack."
        }
    }
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    $previousChaseBelow = $stage.GetCell(4, 12, $false, 1)
    $previousChaseLeft = $stage.GetCell(4, 11, $false, 1)
    $stage.SetCell(4, 12, '.', $false, 1)
    $stage.SetCell(4, 11, '.', $false, 1)
    $stage.SetCell(3, 12, '}', $false, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewPlayerX' (8 * 32)
    Set-Value $designer 'objectPreviewPlayerY' (4 * 32)
    for ($i = 0; $i -lt 16; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    }
    if ((Get-Value $designer 'objectPreviewX') -ne -32 -or (Get-Value $designer 'objectPreviewY') -ne 32) {
        throw 'Chasing Pikachie did not follow the player at the grid intersection.'
    }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Chasing Pikachie did not restore its static image.' }
    $stage.SetCell(4, 11, 'a', $false, 1)
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewPlayerX' (8 * 32)
    Set-Value $designer 'objectPreviewPlayerY' (4 * 32)
    for ($i = 0; $i -lt 16; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    }
    if ((Get-Value $designer 'objectPreviewX') -ne 0) { throw 'Chasing Pikachie walked through a wall.' }
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(4, 12, $previousChaseBelow, $false, 1)
    $stage.SetCell(4, 11, $previousChaseLeft, $false, 1)
    foreach ($mode in '1', '14', '15') {
        foreach ($variant in 1..9) {
            (Get-Value $state 'ChipRegister')['tokugi'] = $mode
            (Get-Value $state 'ChipRegister')['YachamoA'] = [string]$variant
            $stage.SetCell(3, 12, 'P', $false, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 400 112
            $targetX = Get-Value $designer 'objectPreviewPlayerX'
            if ([Math]::Abs($targetX - 12 * 32) -ne 128 -or
                (Get-Value $designer 'objectPreviewPlayerY') -ne 3 * 32 -or
                ($variant -eq 8 -and $targetX -ge 12 * 32) -or
                ($variant -eq 9 -and $targetX -le 12 * 32)) {
                throw "Yachamo variant $variant did not use a nearby virtual player."
            }
            $ticks = if ($variant -eq 7) { 18 } elseif ($variant -ge 8) { 16 } else { 2 }
            for ($i = 0; $i -lt $ticks; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            }
            $shots = @(Get-Value $designer 'objectPreviewDirectShots')
            $bombs = @(Get-Value $designer 'objectPreviewBombs')
            $beam = Get-Value $designer 'objectPreviewBeamAge'
            $expectedShots = switch ($variant) { 1 { 1 } 4 { 3 } 5 { 1 } 6 { 1 } 7 { 3 } default { 0 } }
            if ($shots.Count -ne $expectedShots -or
                $bombs.Count -ne $(if ($variant -eq 3) { 1 } else { 0 }) -or
                ($beam -gt 0) -ne ($variant -ge 8)) {
                throw "Yachamo variant $variant failed in mode ${mode}: shots=$($shots.Count), bombs=$($bombs.Count), beam=$beam."
            }
            if ($variant -ge 8 -and [Math]::Sign((Get-Value $designer 'objectPreviewBeamTip')) -ne $(if ($variant -eq 8) { -1 } else { 1 })) {
                throw "Yachamo variant $variant fired its beam in the wrong direction."
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Yachamo variant $variant did not restore its static image." }
        }
    }
    function Test-BeamWalls($map, [bool]$third) {
        $empty = if ($third) { '0' } else { '.' }
        $savedPlatformImage = $bitmap.Clone([Drawing.Rectangle]::new(0, 96, 32, 32), $bitmap.PixelFormat)
        $imageGraphics = [Drawing.Graphics]::FromImage($bitmap)
        $imageGraphics.FillRectangle([Drawing.Brushes]::Blue, 0, 96, 32, 32)
        $imageGraphics.Dispose()
        $savedCells = @{}
        foreach ($x in 7..17) { $savedCells[$x] = $map.GetCell(3, $x, $third, 1) }
        $savedRegisters = @{}
        foreach ($name in 'tokugi', 'YachamoA', 'ChikorinA', 'Fire2') {
            if ($register.ContainsKey($name)) { $savedRegisters[$name] = $register[$name] }
        }
        $register['tokugi'] = '1'
        $register['Fire2'] = '1020'
        if ($third) {
            $savedCodes = @{}
            foreach ($code in '70', '80', '91', '2020') {
                if ($designer.DrawItemCodeRef.ContainsKey($code)) { $savedCodes[$code] = $designer.DrawItemCodeRef[$code] }
            }
            foreach ($cell in 'F', 'P') {
                $designer.DrawItemCodeRef[[string][int][char]$cell] =
                    $modernChips.Mapchip | Where-Object { $_.character -ceq $cell } | Select-Object -First 1
            }
            $alias = $designer.DrawItemRef['a']
            $alias.code = '2020'
            $designer.DrawItemCodeRef['2020'] = $alias
            $platform = New-MapChip '[' 'one-way platform' ([Drawing.Point]::new(0, 96)) ([Drawing.Size]::Empty)
            $platform.code = '91'
            $designer.DrawItemCodeRef['91'] = $platform
        } else {
            $savedV = $designer.DrawItemRef['V']
            $savedPlatform = if ($designer.DrawItemRef.ContainsKey('[')) { $designer.DrawItemRef['['] } else { $null }
            $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
            $designer.DrawItemRef['['] = New-MapChip '[' 'one-way platform' ([Drawing.Point]::new(0, 96)) ([Drawing.Size]::Empty)
        }
        $walls = if ($third) { @('97', '2020') } else { @('a', 'V') }
        foreach ($cell in 'P', 'F') {
            foreach ($variant in 8, 9) {
                $direction = if ($variant -eq 8) { -1 } else { 1 }
                $setting = if ($cell -eq 'P') { 'YachamoA' } else { 'ChikorinA' }
                $register[$setting] = [string]$variant
                foreach ($wall in $walls) {
                    foreach ($x in 7..17) { $map.SetCell(3, $x, $empty, $third, 1) }
                    $enemyCell = if ($third) { [string][int][char]$cell } else { $cell }
                    $wallColumn = 12 + $direction * 4
                    $map.SetCell(3, 12, $enemyCell, $third, 1)
                    $map.SetCell(3, (12 + $direction * 2), $(if ($third) { '91' } else { '[' }), $third, 1)
                    $map.SetCell(3, $wallColumn, $wall, $third, 1)
                    $designer.UpdateForegroundBuffer()
                    $before = Get-ImageDigest $buffer
                    $edge = if ($direction -lt 0) { ($wallColumn + 1) * 32 } else { $wallColumn * 32 - 1 }
                    $beforePixel = $buffer.GetPixel($edge, 111).ToArgb()
                    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
                    for ($i = 0; $i -lt 30; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                    if ((Get-Value $designer 'objectPreviewBeamAge') -le 15 -or
                        12 * 32 + (Get-Value $designer 'objectPreviewBeamTip') -ne $edge -or
                        $buffer.GetPixel($edge, 111).ToArgb() -eq $beforePixel) {
                        throw "$cell beam did not reach wall $wall in direction $direction (third=$third)."
                    }
                    $beamPixel = $buffer.GetPixel((12 + $direction * 3) * 32 + 16, 111)
                    $expectedAlpha = if ($cell -eq 'P') { 192 } else { 255 }
                    if ($beamPixel.A -ne $expectedAlpha) {
                        throw "$cell beam has alpha $($beamPixel.A) instead of $expectedAlpha (direction=$direction, third=$third)."
                    }
                    if ($cell -eq 'P') {
                        $platformX = (12 + $direction * 2) * 32 + 16
                        $platformPixel = $buffer.GetPixel($platformX, 111)
                        $expected = [Drawing.Bitmap]::new(1, 1)
                        $expectedGraphics = [Drawing.Graphics]::FromImage($expected)
                        $expectedGraphics.Clear([Drawing.Color]::Blue)
                        $brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(192, $projectConfig.Grenade1))
                        $expectedGraphics.FillRectangle($brush, 0, 0, 1, 1)
                        $expectedPixel = $expected.GetPixel(0, 0)
                        if ($platformPixel.ToArgb() -ne $expectedPixel.ToArgb()) {
                            throw "$cell beam did not blend over platform (actual=$platformPixel, expected=$expectedPixel, direction=$direction, third=$third)."
                        }
                        $expectedGraphics.Clear([Drawing.Color]::Lime)
                        $expectedGraphics.FillRectangle($brush, 0, 0, 1, 1)
                        $expectedPixel = $expected.GetPixel(0, 0)
                        $expectedGraphics.Clear([Drawing.Color]::Lime)
                        $expectedGraphics.DrawImage($buffer, [Drawing.Rectangle]::new(0, 0, 1, 1),
                            [Drawing.Rectangle]::new((12 + $direction * 3) * 32 + 16, 111, 1, 1), [Drawing.GraphicsUnit]::Pixel)
                        $composite = $expected.GetPixel(0, 0)
                        foreach ($channel in 'R', 'G', 'B') {
                            if ([Math]::Abs([int]$composite.$channel - [int]$expectedPixel.$channel) -gt 2) {
                                throw "$cell beam did not blend over background (actual=$composite, expected=$expectedPixel, direction=$direction, third=$third)."
                            }
                        }
                        $brush.Dispose()
                        $expectedGraphics.Dispose()
                        $expected.Dispose()
                        $designer.UpdateForegroundBuffer()
                        if ($buffer.GetPixel($platformX, 111).ToArgb() -ne $platformPixel.ToArgb() -or
                            $buffer.GetPixel((12 + $direction * 3) * 32 + 16, 111).A -ne 192) {
                            throw "$cell beam changed opacity after full redraw (direction=$direction, third=$third)."
                        }
                    }
                    for ($i = 0; $i -lt 17; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
                    if ((Get-Value $designer 'objectPreviewBeamAge') -le 15 -or
                        12 * 32 + (Get-Value $designer 'objectPreviewBeamTip') -ne $edge) {
                        throw "$cell beam did not remain at wall $wall (third=$third)."
                    }
                    [void]$stop.Invoke($designer, @())
                    if ((Get-ImageDigest $buffer) -ne $before -or $map.GetCell(3, $wallColumn, $third, 1) -cne $wall) {
                        throw "$cell beam preview did not restore its image and map."
                    }
                }
            }
        }
        foreach ($x in 7..17) { $map.SetCell(3, $x, $savedCells[$x], $third, 1) }
        $imageGraphics = [Drawing.Graphics]::FromImage($bitmap)
        $imageGraphics.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
        $imageGraphics.DrawImageUnscaled($savedPlatformImage, 0, 96)
        $imageGraphics.Dispose()
        $savedPlatformImage.Dispose()
        foreach ($name in 'tokugi', 'YachamoA', 'ChikorinA', 'Fire2') {
            if ($savedRegisters.ContainsKey($name)) { $register[$name] = $savedRegisters[$name] }
            else { [void]$register.Remove($name) }
        }
        if ($third) {
            foreach ($code in '70', '80', '91', '2020') {
                if ($savedCodes.ContainsKey($code)) { $designer.DrawItemCodeRef[$code] = $savedCodes[$code] }
                else { [void]$designer.DrawItemCodeRef.Remove($code) }
            }
        } else {
            $designer.DrawItemRef['V'] = $savedV
            if ($null -ne $savedPlatform) { $designer.DrawItemRef['['] = $savedPlatform }
            else { [void]$designer.DrawItemRef.Remove('[') }
        }
    }
    Test-BeamWalls $stage $false
    $savedYachamoPlayers = @()
    for ($y = 0; $y -lt 8; $y++) {
        for ($x = 0; $x -lt 40; $x++) {
            if ($stage.GetCell($y, $x, $false, 1) -ceq 'A') {
                $savedYachamoPlayers += @{ X = $x; Y = $y }
                $stage.SetCell($y, $x, '.', $false, 1)
            }
        }
    }
    $savedYachamoCells = @{}
    foreach ($cell in @(@(1, 1), @(1, 30), @(3, 11), @(3, 1))) {
        $savedYachamoCells["$($cell[0]),$($cell[1])"] = $stage.GetCell($cell[0], $cell[1], $false, 1)
    }
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    (Get-Value $state 'ChipRegister')['YachamoA'] = '1'
    foreach ($case in @(
        @{ EnemyX = 12; PlayerX = 1; PlayerY = 1; Direction = -1 },
        @{ EnemyX = 12; PlayerX = 30; PlayerY = 1; Direction = 1 },
        @{ EnemyX = 12; PlayerX = 11; PlayerY = 3; Direction = -1 },
        @{ EnemyX = 12; PlayerX = -1; PlayerY = 0; Direction = -1 },
        @{ EnemyX = 1; PlayerX = -1; PlayerY = 0; Direction = 1 }
    )) {
        $stage.SetCell(3, 12, '.', $false, 1)
        $stage.SetCell(3, 1, '.', $false, 1)
        foreach ($cell in @(@(1, 1), @(1, 30), @(3, 11))) {
            $stage.SetCell($cell[0], $cell[1], $savedYachamoCells["$($cell[0]),$($cell[1])"], $false, 1)
        }
        if ($case.PlayerX -ge 0) { $stage.SetCell($case.PlayerY, $case.PlayerX, 'A', $false, 1) }
        $stage.SetCell(3, $case.EnemyX, 'P', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover ($case.EnemyX * 32 + 16) 112
        for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $shots = @(Get-Value $designer 'objectPreviewDirectShots')
        if ($shots.Count -ne 1 -or [Math]::Sign($shots[0].Item2.X) -ne $case.Direction) {
            throw "Yachamo did not attack the nearby virtual player for enemy $($case.EnemyX), player $($case.PlayerX)."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Yachamo did not restore its static image.' }
    }
    foreach ($cell in @(@(1, 1), @(1, 30), @(3, 11), @(3, 1))) {
        $stage.SetCell($cell[0], $cell[1], $savedYachamoCells["$($cell[0]),$($cell[1])"], $false, 1)
    }
    $stage.SetCell(3, 12, 'P', $false, 1)
    foreach ($position in $savedYachamoPlayers) { $stage.SetCell($position.Y, $position.X, 'A', $false, 1) }
    $codes = @('5700', '5701', '5702', '5703', '5704', '5710', '5711', '5720', '5725')
    for ($i = 0; $i -lt $codes.Count; $i++) {
        $data = $modernChips.VarietyChip | Where-Object { $_.code -eq $codes[$i] } | Select-Object -First 1
        $method = $preview.GetMethod('GetEnemyVariant', $flags)
        if ($method.Invoke($null, @($data, $data.Chips[0])) -ne $i + 1) {
            throw "Yachamo fixed code $($codes[$i]) has the wrong attack."
        }
    }
    function Test-JumpingEnemiesOnSlopes($map, [bool]$third) {
        $empty = if ($third) { '0' } else { '.' }
        $savedCells = @{}
        foreach ($row in 1, 4, 5) { $savedCells[$row] = $map.GetCell($row, 8, $third, 1) }
        $savedFire2 = $register['Fire2']
        $savedMariri = $register['MaririA']
        $savedPikachie = $register['PikachiA']
        $savedArt = $bitmap.Clone()
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $graphics.FillRectangle([Drawing.Brushes]::Yellow, 96, 480, 32, 32)
        $graphics.FillRectangle([Drawing.Brushes]::Blue, 128, 480, 96, 32)
        $graphics.FillRectangle([Drawing.Brushes]::Blue, 96, 448, 96, 32)
        $graphics.Dispose()
        $designer.DrawItemRef['<'] = New-MapChip '<' 'up slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
        $designer.DrawItemRef['>'] = New-MapChip '>' 'down slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
        $designer.DrawItemRef['V'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'V' } | Select-Object -First 1
        $designer.DrawItemRef['O'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'O' } | Select-Object -First 1
        $designer.DrawItemRef['E'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'E' } | Select-Object -First 1
        foreach ($code in '5600', '5601', '5602', '5200') {
            $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
        }
        foreach ($code in '60', '62', '1263', '1264', '2018', '2019') {
            $slopeChip = New-MapChip '' 'slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
            $slopeChip.code = $code
            $designer.DrawItemCodeRef[$code] = $slopeChip
        }
        $slopeCodes = if ($third) { @('60', '62', '1263', '1264', '2018', '2019') } else { @('<', '>', 'V263', 'V264') }
        foreach ($slopeCode in $slopeCodes) {
            $upRight = $slopeCode -in '<', 'V263', '60', '1263', '2018'
            if ($slopeCode.StartsWith('V')) { $register['Fire2'] = $slopeCode.Substring(1) }
            $slopeCell = if ($slopeCode.StartsWith('V')) { 'V' } else { $slopeCode }
            $map.SetCell(4, 8, $slopeCell, $third, 1)
            $map.SetCell(5, 8, $empty, $third, 1)
            foreach ($variant in 1, 2, 3, 0) {
                $mariri = $variant -ne 0
                $enemy = if ($third) { if ($mariri) { [string](5599 + $variant) } else { '5200' } } else { if ($mariri) { 'O' } else { 'E' } }
                if ($mariri) { $register['MaririA'] = [string]$variant } else { $register['PikachiA'] = '1' }
                $map.SetCell(1, 8, $enemy, $third, 1)
                $designer.UpdateForegroundBuffer()
                $before = Get-ImageDigest $buffer
                [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, 1)))
                $direction = if ($variant -eq 1) { -1 } else { 1 }
                Set-Value $designer 'objectPreviewVelocity' $direction
                Set-Value $designer 'objectPreviewX' $(if ($mariri -and $variant -ne 2) { -5 * $direction } else { 0 })
                $surfaceY = if ($upRight) { 113 } else { 112 }
                $initialY = if ($mariri) { $surfaceY - 6 } else { 91 }
                Set-Value $designer 'objectPreviewY' ($initialY - 32)
                Set-Value $designer 'objectPreviewAngle' 5
                Set-Value $designer 'objectPreviewShockCounter' 0
                Set-Value $designer 'objectPreviewSwitchState' 1
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                $expectedY = if ($mariri) { $surfaceY } else { 96 }
                if ((Get-Value $designer 'objectPreviewY') + 32 -ne $expectedY -or
                    (Get-Value $designer 'objectPreviewSwitchState') -ne 0 -or
                    ($mariri -and $variant -ne 2 -and (Get-Value $designer 'objectPreviewVelocity') -ne $direction)) {
                    throw "Jumping enemy $enemy failed to land on $slopeCode (third=$third)."
                }
                if ($mariri -and $slopeCode -in '<', '>', '60', '62' -and
                    $buffer.GetPixel(272, $expectedY + 29).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
                    throw "Jumping enemy $enemy was obscured by slope $slopeCode (third=$third)."
                }
                if ($variant -eq 2) {
                    Set-Value $designer 'objectPreviewY' 96
                    Set-Value $designer 'objectPreviewAngle' 16
                    Set-Value $designer 'objectPreviewShockCounter' 0
                    Set-Value $designer 'objectPreviewSwitchState' 1
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ((Get-Value $designer 'objectPreviewY') + 32 -ne $surfaceY -or
                        (Get-Value $designer 'objectPreviewSwitchState') -ne 0) {
                        throw "Mariri passed through slope $slopeCode (third=$third)."
                    }
                }
                if ($variant -in 0, 2 -and $slopeCode -in '<', '60') {
                    if ($variant -eq 2) {
                        Set-Value $designer 'objectPreviewY' 64
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        if ((Get-Value $designer 'objectPreviewY') + 32 -ne $surfaceY) {
                            throw "Stationary Mariri did not settle on slope $slopeCode (third=$third)."
                        }
                    }
                    Set-Value $designer 'objectPreviewPlayerX' 320
                    $jumped = $false
                    $landedAgain = $false
                    for ($i = 0; $i -lt 100; $i++) {
                        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                        $currentY = (Get-Value $designer 'objectPreviewY') + 32
                        if ($currentY -lt $expectedY) { $jumped = $true }
                        if ($jumped -and $currentY -eq $expectedY -and
                            (Get-Value $designer 'objectPreviewSwitchState') -eq 0) { $landedAgain = $true; break }
                    }
                    if (!$landedAgain) { throw "Jumping enemy $enemy did not jump and land again on $slopeCode (third=$third)." }
                }
                [void]$stop.Invoke($designer, @())
                if ((Get-ImageDigest $buffer) -ne $before) { throw "Jumping enemy did not restore slope $slopeCode (third=$third)." }
            }
        }
        foreach ($row in 1, 4, 5) { $map.SetCell($row, 8, $savedCells[$row], $third, 1) }
        $register['Fire2'] = $savedFire2
        $register['MaririA'] = $savedMariri
        $register['PikachiA'] = $savedPikachie
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $graphics.DrawImageUnscaled($savedArt, 0, 0)
        $graphics.Dispose()
        $savedArt.Dispose()
    }
    Test-JumpingEnemiesOnSlopes $stage $false
    function Test-StationaryMariri($map, [bool]$third) {
        $enemyCode = if ($third) { '5601' } else { 'O' }
        $groundCode = if ($third) { '97' } else { 'a' }
        $savedEnemy = $map.GetCell(6, 12, $third, 1)
        $savedGround = $map.GetCell(7, 12, $third, 1)
        $hadAbility = $register.ContainsKey('tokugi')
        $savedAbility = $register['tokugi']
        $hadMariri = $register.ContainsKey('MaririA')
        $savedMariri = $register['MaririA']
        $previousArt = $bitmap.Clone()
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $graphics.FillRectangle([Drawing.Brushes]::Red, 128, 480, 16, 32)
        $graphics.FillRectangle([Drawing.Brushes]::Yellow, 144, 480, 16, 32)
        $graphics.FillRectangle([Drawing.Brushes]::Blue, 160, 480, 32, 32)
        $graphics.FillRectangle([Drawing.Brushes]::Green, 192, 480, 32, 32)
        $graphics.Dispose()
        $enemy = if ($third) {
            $modernChips.VarietyChip | Where-Object { $_.code -eq '5601' } | Select-Object -First 1
        } else {
            $modernChips.Mapchip | Where-Object { $_.character -ceq 'O' } | Select-Object -First 1
        }
        if ($third) { $designer.DrawItemCodeRef[$enemyCode] = $enemy }
        else { $designer.DrawItemRef[$enemyCode] = $enemy; $register['MaririA'] = '2' }
        $oldExtend = $drawConfig.ExtendDraw
        $oldExImage = $designer.DrawExOrig
        $oldMainWindow = Get-Value $global 'MainWnd'
        $testWindow = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($assembly.GetType('MasaoPlus.MainWindow'))
        $testWindow.MainDesigner = $designer
        Set-Value $global 'MainWnd' $testWindow
        $designer.DrawExOrig = [Drawing.Bitmap]::new(640, 256)
        $drawConfig.ExtendDraw = $true
        $map.SetCell(6, 12, $enemyCode, $third, 1)
        $map.SetCell(7, 12, $groundCode, $third, 1)
        foreach ($mode in '1', '14') {
            $register['tokugi'] = $mode
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 6)))
            Set-Value $designer 'objectPreviewPlayerX' (16 * 32)
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $expectedDirection = if ($mode -eq '14') { -1 } else { 1 }
            if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Mariri' -or
                (Get-Value $designer 'objectPreviewEnemyVariant') -ne 2 -or
                (Get-Value $designer 'objectPreviewVelocity') -ne $expectedDirection) {
                throw "Stationary Mariri did not face the player correctly in mode $mode, third=$third."
            }
            for ($i = 0; $i -lt 11; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewX') -ne 0 -or
                (Get-Value $designer 'objectPreviewY') -ne -21 -or
                $buffer.GetPixel(400, 187).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
                throw "Stationary Mariri did not visibly jump in place, mode=$mode third=$third."
            }
            $landed = $false
            $jumpedAgain = $false
            for ($i = 0; $i -lt 90; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                if ((Get-Value $designer 'objectPreviewSwitchState') -eq 0 -and
                    (Get-Value $designer 'objectPreviewY') -eq 0) { $landed = $true }
                if ($landed -and (Get-Value $designer 'objectPreviewY') -lt 0) { $jumpedAgain = $true; break }
            }
            if (!$landed -or !$jumpedAgain -or (Get-Value $designer 'objectPreviewX') -ne 0) {
                throw "Stationary Mariri did not land and jump again, third=$third."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before -or
                $map.GetCell(6, 12, $third, 1) -cne $enemyCode -or $map.GetCell(7, 12, $third, 1) -cne $groundCode) {
                throw "Stationary Mariri did not restore its image and map, third=$third."
            }
        }
        $map.SetCell(6, 12, $savedEnemy, $third, 1)
        $map.SetCell(7, 12, $savedGround, $third, 1)
        $drawConfig.ExtendDraw = $oldExtend
        $designer.DrawExOrig.Dispose()
        $designer.DrawExOrig = $oldExImage
        Set-Value $global 'MainWnd' $oldMainWindow
        if ($hadAbility) { $register['tokugi'] = $savedAbility } else { $register.Remove('tokugi') | Out-Null }
        if ($hadMariri) { $register['MaririA'] = $savedMariri } else { $register.Remove('MaririA') | Out-Null }
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $graphics.DrawImageUnscaled($previousArt, 0, 0)
        $graphics.Dispose()
        $previousArt.Dispose()
    }
    Test-StationaryMariri $stage $false
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    foreach ($variant in 1..5) {
        (Get-Value $state 'ChipRegister')['MaririA'] = [string]$variant
        $stage.SetCell(3, 12, 'O', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 400 112
        Set-Value $designer 'objectPreviewPlayerX' (8 * 32)
        Set-Value $designer 'objectPreviewPlayerY' (3 * 32)
        $ticks = if ($variant -eq 2) { 12 } elseif ($variant -le 3) { 27 } else { 12 }
        for ($i = 0; $i -lt $ticks; $i++) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        }
        $x = Get-Value $designer 'objectPreviewX'
        $y = Get-Value $designer 'objectPreviewY'
        if (($variant -eq 1 -and ($x -ne -5 -or $y -ne -16)) -or
            ($variant -eq 2 -and ($x -ne 0 -or $y -ne -21)) -or
            ($variant -eq 3 -and ($x -ne 5 -or $y -ne -16)) -or
            ($variant -eq 4 -and ($x -ne -16 -or $y -ne 0)) -or
            ($variant -eq 5 -and ($x -ne -10 -or $y -ne 0))) {
            throw "Mariri variant $variant has incorrect movement: x=$x, y=$y."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Mariri variant $variant did not restore its static image." }
    }
    foreach ($mode in '1', '14', '15') {
        foreach ($variant in 1..5) {
            (Get-Value $state 'ChipRegister')['tokugi'] = $mode
            (Get-Value $state 'ChipRegister')['PikachiA'] = [string]$variant
            $stage.SetCell(3, 12, 'E', $false, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 400 112
            Set-Value $designer 'objectPreviewPlayerX' (8 * 32)
            Set-Value $designer 'objectPreviewPlayerY' (3 * 32)
            for ($i = 0; $i -lt 15; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            }
            $shocks = @(Get-Value $designer 'objectPreviewShocks')
            $shots = @(Get-Value $designer 'objectPreviewDirectShots')
            if ((Get-Value $designer 'objectPreviewY') -ne -91 -or
                $shocks.Count -ne $(if ($variant -le 2) { 1 } else { 0 }) -or
                $shots.Count -ne $(if ($variant -eq 4) { 3 } elseif ($variant -ge 3) { 1 } else { 0 })) {
                throw "Pikachie variant $variant failed to jump or attack in mode $mode."
            }
            if ($shots.Count -gt 0 -and $shots[0].Item3 -ne $variant) {
                throw "Pikachie variant $variant used the wrong attack."
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Pikachie variant $variant did not restore its static image." }
        }
    }
    $previousWater = $stage.GetCell(0, 12, $false, 1)
    $stage.SetCell(0, 12, '4', $false, 1)
    foreach ($variant in 1, 2) {
        (Get-Value $state 'ChipRegister')['PikachiA'] = [string]$variant
        $stage.SetCell(3, 12, 'E', $false, 1)
        Start-Hover 400 112
        Set-Value $designer 'objectPreviewPlayerX' (8 * 32)
        Set-Value $designer 'objectPreviewPlayerY' (3 * 32)
        for ($i = 0; $i -lt 15; $i++) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        }
        if (@(Get-Value $designer 'objectPreviewShocks').Count -ne $(if ($variant -eq 1) { 0 } else { 1 })) {
            throw "Pikachie variant $variant did not respect its underwater shock setting."
        }
        [void]$hoverStop.Invoke($designer, @())
    }
    $stage.SetCell(0, 12, $previousWater, $false, 1)
    $previousPlasmaWall = $stage.GetCell(0, 11, $false, 1)
    $stage.SetCell(0, 11, 'a', $false, 1)
    (Get-Value $state 'ChipRegister')['PikachiA'] = '5'
    $stage.SetCell(3, 12, 'E', $false, 1)
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewPlayerX' (8 * 32)
    Set-Value $designer 'objectPreviewPlayerY' (3 * 32)
    for ($i = 0; $i -lt 16; $i++) {
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    }
    if (@(Get-Value $designer 'objectPreviewBombBlasts').Count -ne 1) {
        throw 'Pikachie plasma did not explode on impact.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(0, 11, $previousPlasmaWall, $false, 1)
    foreach ($case in @(
        @{ Code = '5200'; Variant = 1 },
        @{ Code = '5201'; Variant = 3 },
        @{ Code = '5202'; Variant = 4 },
        @{ Code = '5203'; Variant = 5 }
    )) {
        $data = $modernChips.VarietyChip | Where-Object { $_.code -eq $case.Code } | Select-Object -First 1
        $method = $preview.GetMethod('GetEnemyVariant', $flags)
        if ($method.Invoke($null, @($data, $data.Chips[0])) -ne $case.Variant) {
            throw "Pikachie fixed code $($case.Code) has the wrong attack."
        }
    }
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    foreach ($variant in 1..5) {
        (Get-Value $state 'ChipRegister')['AirmsA'] = [string]$variant
        $stage.SetCell(3, 12, 'R', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 400 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Airms' -or
            (Get-Value $designer 'objectPreviewEnemyVariant') -ne $variant) {
            throw "Airms variant $variant did not start."
        }
        Set-Value $designer 'objectPreviewPlayerY' (13 * 32)
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ($variant -in 3, 4) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $bombs = @(Get-Value $designer 'objectPreviewBombs')
        if ($bombs.Count -ne 1 -or $bombs[0].Item3 -ne ($variant -eq 4)) {
            throw "Airms variant $variant did not drop the expected projectile."
        }
        if (($variant -in 1, 2, 5) -and (Get-Value $designer 'objectPreviewX') -ne -4) {
            throw "Airms variant $variant did not move left."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Airms variant $variant did not restore its static image." }
    }
    $previousFloor = $stage.GetCell(4, 12, $false, 1)
    $stage.SetCell(4, 12, 'a', $false, 1)
    foreach ($variant in 3, 4) {
        (Get-Value $state 'ChipRegister')['AirmsA'] = [string]$variant
        $stage.SetCell(3, 12, 'R', $false, 1)
        Start-Hover 400 112
        Set-Value $designer 'objectPreviewPlayerY' (13 * 32)
        $foundBlast = $false
        for ($i = 0; $i -lt 20; $i++) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $blasts = @(Get-Value $designer 'objectPreviewBombBlasts')
            if ($blasts.Count -gt 0) {
                if ($blasts[0].Item3 -ne ($variant -eq 4)) { throw "Airms variant $variant created the wrong explosion." }
                $foundBlast = $true
                break
            }
        }
        if (!$foundBlast) { throw "Airms variant $variant did not explode on the floor." }
        [void]$hoverStop.Invoke($designer, @())
    }
    $stage.SetCell(4, 12, $previousFloor, $false, 1)
    $previousWall1 = $stage.GetCell(3, 10, $false, 1)
    $previousWall2 = $stage.GetCell(3, 11, $false, 1)
    $stage.SetCell(3, 10, 'a', $false, 1)
    $stage.SetCell(3, 11, 'a', $false, 1)
    foreach ($variant in 1, 2) {
        (Get-Value $state 'ChipRegister')['AirmsA'] = [string]$variant
        $stage.SetCell(3, 12, 'R', $false, 1)
        Start-Hover 400 112
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ((Get-Value $designer 'objectPreviewVelocity') -ne $(if ($variant -eq 1) { 0 } else { 1 })) {
            throw "Airms variant $variant did not respond correctly to the wall: point=$(Get-Value $designer 'objectPreviewPoint'), x=$(Get-Value $designer 'objectPreviewX'), velocity=$(Get-Value $designer 'objectPreviewVelocity'), kind=$(Get-Value $designer 'objectPreviewKind')."
        }
        [void]$hoverStop.Invoke($designer, @())
    }
    $stage.SetCell(3, 10, $previousWall1, $false, 1)
    $stage.SetCell(3, 11, $previousWall2, $false, 1)
    $stage.SetCell(1, 1, 'A', $false, 1)
    foreach ($case in @(
        @{ Cell = 'W'; Parameter = 'TaikingA'; Kind = 'Taiking'; Mode = '1'; Shot = 'none'; Move = -3 },
        @{ Cell = 'W'; Parameter = 'TaikingA'; Kind = 'Taiking'; Mode = '14'; Shot = 'shock'; Move = -3 },
        @{ Cell = 'W'; Parameter = 'TaikingA'; Kind = 'Taiking'; Mode = '15'; Shot = 'shock'; Move = 0 },
        @{ Cell = 'X'; Parameter = 'KuragessoA'; Kind = 'Kuragesso'; Mode = '1'; Shot = 'bubble'; Move = 0 },
        @{ Cell = 'X'; Parameter = 'KuragessoA'; Kind = 'Kuragesso'; Mode = '14'; Shot = 'shock'; Move = 0 },
        @{ Cell = 'X'; Parameter = 'KuragessoA'; Kind = 'Kuragesso'; Mode = '15'; Shot = 'bubble'; Move = 0 }
    )) {
        (Get-Value $state 'ChipRegister')[$case.Parameter] = '1'
        (Get-Value $state 'ChipRegister')['tokugi'] = $case.Mode
        $stage.SetCell(3, 12, $case.Cell, $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 400 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) { throw "$($case.Kind) did not start." }
        $startX = Get-Value $designer 'objectPreviewX'
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        $shocks = @(Get-Value $designer 'objectPreviewShocks')
        $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
        if ((Get-Value $designer 'objectPreviewX') -ne $startX + $case.Move -or
            $shocks.Count -ne $(if ($case.Shot -eq 'shock') { 1 } else { 0 }) -or
            $bubbles.Count -ne $(if ($case.Shot -eq 'bubble') { 8 } else { 0 })) {
            throw "$($case.Kind) has incorrect movement or attack in mode $($case.Mode)."
        }
        if ($case.Cell -eq 'X' -and $case.Mode -eq '15' -and $bubbles[0].Item2.X -ne 12) {
            throw 'Dot-eat Kuragesso did not fire its faster radial shot.'
        }
        if ($case.Cell -eq 'X' -and $case.Mode -eq '1' -and $bubbles[0].Item2 -ne [Drawing.Point]::new(-3, -3)) {
            throw 'Normal Kuragesso did not fire its underwater bubble.'
        }
        if ($case.Cell -eq 'X' -and $case.Mode -eq '14') {
            (Get-Value $state 'ChipRegister')['tokugi'] = '15'
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if (@(Get-Value $designer 'objectPreviewShocks').Count -ne 0 -or
                @(Get-Value $designer 'objectPreviewBubbles').Count -ne 8) {
                throw 'Changing modes did not restart Kuragesso with the correct attack.'
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "$($case.Kind) did not restore its static image." }
    }
    $leftWall = $stage.GetCell(3, 8, $false, 1)
    $rightWall = $stage.GetCell(2, 13, $false, 1)
    $stage.SetCell(3, 8, 'a', $false, 1)
    $stage.SetCell(2, 13, 'a', $false, 1)
    $stage.SetCell(3, 12, 'W', $false, 1)
    (Get-Value $state 'ChipRegister')['TaikingA'] = '1'
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 400 112
    for ($i = 0; $i -lt 33; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewX') -ne -80 -or
        (Get-Value $designer 'objectPreviewVelocity') -ne 1) {
        throw 'Taiking did not turn at a wall beside its lower half.'
    }
    for ($i = 0; $i -lt 22; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewX') -ne -16 -or
        (Get-Value $designer 'objectPreviewVelocity') -ne -1) {
        throw 'Taiking did not turn at a wall beside its upper half.'
    }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Taiking did not restore after wall collisions.' }
    $stage.SetCell(3, 8, $leftWall, $false, 1)
    $stage.SetCell(2, 13, $rightWall, $false, 1)
    foreach ($cell in 'W', 'X') {
        $parameter = if ($cell -eq 'W') { 'TaikingA' } else { 'KuragessoA' }
        $stage.SetCell(3, 12, '.', $false, 1)
        foreach ($variant in 2..5) {
            (Get-Value $state 'ChipRegister')[$parameter] = [string]$variant
            (Get-Value $state 'ChipRegister')['tokugi'] = '15'
            $stage.SetCell(2, 12, $cell, $false, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 400 80
            for ($i = 0; $i -lt 6; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-Value $designer 'objectPreviewX') -eq 0 -and (Get-Value $designer 'objectPreviewY') -eq 0) {
                throw "$cell variant $variant did not move."
            }
            if (@(Get-Value $designer 'objectPreviewShocks').Count -ne 0 -or
                @(Get-Value $designer 'objectPreviewBubbles').Count -ne 0) {
                throw "$cell variant $variant incorrectly used its mode-specific default attack."
            }
            if ($variant -eq 4 -and (Get-Value $designer 'objectPreviewY') -ge 0 -or
                $variant -eq 5 -and (Get-Value $designer 'objectPreviewY') -le 0) {
                throw "$cell variant $variant rotated in the wrong direction."
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "$cell variant $variant did not restore." }
        }
        $stage.SetCell(2, 12, '.', $false, 1)
    }
    (Get-Value $state 'ChipRegister')['tokugi'] = '14'
    (Get-Value $state 'ChipRegister')['MizutaroA'] = '5'
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Orange, 0, 512, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Purple, 32, 512, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Green, 64, 512, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Cyan, 256, 384, 64, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Green, 64, 384, 96, 32)
    $graphics.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $stage.SetCell(3, 12, 'Q', $false, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 400 112
    for ($i = 0; $i -lt 14; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Mizutaro' -or
        $bubbles.Count -ne 5 -or $bubbles[0].Item2.X -ge 0) { throw 'Shooting Mizutaro did not fire its five-way attack.' }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Shooting Mizutaro did not restore its static image.' }
    foreach ($mode in '1', '15') {
        foreach ($variant in 1..5) {
            (Get-Value $state 'ChipRegister')['tokugi'] = $mode
            (Get-Value $state 'ChipRegister')['MizutaroA'] = [string]$variant
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 400 112
            Set-Value $designer 'objectPreviewPlayerX' (6 * 32)
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $field = switch ($variant) {
                1 { 'objectPreviewWaterShots' }
                2 { 'objectPreviewBubbles' }
                3 { 'objectPreviewShocks' }
                4 { 'objectPreviewBubbles' }
                5 { 'objectPreviewWaterHurricanes' }
            }
            $shots = @(Get-Value $designer $field)
            $count = if ($variant -eq 2) { 3 } else { 1 }
            if ($shots.Count -ne $count) { throw "Mizutaro variant $variant did not fire in mode $mode." }
            if ($variant -eq 1 -and $shots[0].Item2 -ne [Drawing.Point]::new(-80, -225) -or
                $variant -eq 4 -and $shots[0].Item2 -ne [Drawing.Point]::new(-10, 0) -or
                $variant -eq 3 -and $shots[0].Item2.X -ge 0) {
                throw "Mizutaro variant $variant fired in the wrong direction."
            }
            for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-ImageDigest $buffer) -eq $before) { throw "Mizutaro variant $variant did not render." }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Mizutaro variant $variant did not restore." }
        }
    }
    (Get-Value $state 'ChipRegister')['tokugi'] = '14'
    (Get-Value $state 'ChipRegister')['MizutaroA'] = '5'
    $designer.UpdateForegroundBuffer()
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewExplicitEnemy' $true
    Set-Value $designer 'objectPreviewX' 0
    Set-Value $designer 'objectPreviewSwitchState' 0
    Set-Value $designer 'objectPreviewPlayerX' (6 * 32)
    for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if (@(Get-Value $designer 'objectPreviewWaterHurricanes').Count -ne 1 -or
        @(Get-Value $designer 'objectPreviewBubbles').Count -ne 0) {
        throw "Explicit third-map Mizutaro: kind=$((Get-Value $designer 'objectPreviewKind')), variant=$((Get-Value $designer 'objectPreviewEnemyVariant')), state=$((Get-Value $designer 'objectPreviewSwitchState')), hurricane=$(@(Get-Value $designer 'objectPreviewWaterHurricanes').Count), bubbles=$(@(Get-Value $designer 'objectPreviewBubbles').Count)."
    }
    [void]$hoverStop.Invoke($designer, @())
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    (Get-Value $state 'ChipRegister')['MizutaroA'] = '1'
    $savedMizutaroFloor = @{}
    foreach ($x in 11..15) {
        $savedMizutaroFloor[$x] = $stage.GetCell(4, $x, $false, 1)
        $stage.SetCell(4, $x, 'a', $false, 1)
    }
    $savedMizutaroPlayers = @()
    for ($y = 0; $y -lt 8; $y++) {
        for ($x = 0; $x -lt 40; $x++) {
            if ($stage.GetCell($y, $x, $false, 1) -ceq 'A') {
                $savedMizutaroPlayers += @{ X = $x; Y = $y }
                $stage.SetCell($y, $x, '.', $false, 1)
            }
        }
    }
    $savedMizutaroCells = @{}
    foreach ($cell in @(@(1, 1), @(1, 30), @(3, 11))) {
        $savedMizutaroCells["$($cell[0]),$($cell[1])"] = $stage.GetCell($cell[0], $cell[1], $false, 1)
    }
    foreach ($case in @(
        @{ PlayerX = 1; PlayerY = 1; Direction = -1 },
        @{ PlayerX = 30; PlayerY = 1; Direction = 1 },
        @{ PlayerX = 11; PlayerY = 3; Direction = -1 },
        @{ PlayerX = -1; PlayerY = 0; Direction = -1 }
    )) {
        foreach ($cell in @(@(1, 1), @(1, 30), @(3, 11))) {
            $stage.SetCell($cell[0], $cell[1], $savedMizutaroCells["$($cell[0]),$($cell[1])"], $false, 1)
        }
        if ($case.PlayerX -ge 0) { $stage.SetCell($case.PlayerY, $case.PlayerX, 'A', $false, 1) }
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 400 112
        if ((Get-Value $designer 'objectPreviewPlayerX') -ne 12 * 32 + $case.Direction * 128 -or
            (Get-Value $designer 'objectPreviewPlayerY') -ne 3 * 32) {
            throw "Mizutaro did not use a nearby virtual player for player $($case.PlayerX)."
        }
        for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $shots = @(Get-Value $designer 'objectPreviewWaterShots')
        if ($shots.Count -ne 1 -or [Math]::Sign($shots[0].Item2.X) -ne $case.Direction) {
            throw "Mizutaro did not attack the nearby virtual player for player $($case.PlayerX)."
        }
        for ($i = 0; $i -lt 20; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne 3) {
            throw "Mizutaro did not walk after attacking for player $($case.PlayerX)."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Mizutaro did not restore its static image.' }
    }
    foreach ($cell in @(@(1, 1), @(1, 30), @(3, 11))) {
        $stage.SetCell($cell[0], $cell[1], $savedMizutaroCells["$($cell[0]),$($cell[1])"], $false, 1)
    }
    foreach ($position in $savedMizutaroPlayers) { $stage.SetCell($position.Y, $position.X, 'A', $false, 1) }
    $designer.UpdateForegroundBuffer()
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewPlayerX' 0
    for ($i = 0; $i -lt 30; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewX') -ne 0 -or
        (Get-Value $designer 'objectPreviewSwitchState') -ne 0 -or
        @(Get-Value $designer 'objectPreviewWaterShots').Count -ne 0 -or
        $buffer.GetPixel(400, 112).ToArgb() -ne [Drawing.Color]::Orange.ToArgb()) {
        throw 'Mizutaro moved or attacked while the player was outside its range.'
    }
    Set-Value $designer 'objectPreviewPlayerX' (6 * 32)
    for ($i = 0; $i -lt 22; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewX') -ne 3 -or
        (Get-Value $designer 'objectPreviewVelocity') -ne 1 -or
        $buffer.GetPixel(403, 112).ToArgb() -notin @([Drawing.Color]::Purple.ToArgb(), [Drawing.Color]::Green.ToArgb())) {
        throw 'Mizutaro did not walk right after attacking with floor ahead.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(4, 13, ']', $false, 1)
    $designer.UpdateForegroundBuffer()
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewPlayerX' (6 * 32)
    for ($i = 0; $i -lt 22; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewX') -ne 3) {
        throw 'Mizutaro did not recognize the one-way platform below its leading edge.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(4, 13, '.', $false, 1)
    $designer.UpdateForegroundBuffer()
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewPlayerX' (6 * 32)
    for ($i = 0; $i -lt 22; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewX') -ne 0 -or
        (Get-Value $designer 'objectPreviewSwitchState') -ne 101) {
        throw 'Mizutaro walked over an unprotected edge.'
    }
    for ($i = 0; $i -lt 27; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewSwitchState') -ne 0 -or
        (Get-Value $designer 'objectPreviewShockCounter') -ne -20) {
        throw 'Mizutaro did not wait after returning from the edge.'
    }
    [void]$hoverStop.Invoke($designer, @())
    foreach ($x in 11..15) { $stage.SetCell(4, $x, $savedMizutaroFloor[$x], $false, 1) }
    (Get-Value $state 'ChipRegister')['tokugi'] = '15'
    (Get-Value $state 'ChipRegister')['KuragessoA'] = '1'
    $stage.SetCell(3, 12, 'X', $false, 1)
    $designer.UpdateForegroundBuffer()
    Start-Hover 400 112
    Set-Value $designer 'objectPreviewExplicitEnemy' $true
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    $bubbles = @(Get-Value $designer 'objectPreviewBubbles')
    if ($bubbles.Count -ne 8 -or $bubbles[0].Item2 -ne [Drawing.Point]::new(-3, -3)) {
        throw 'Explicit third-map Kuragesso incorrectly used the dot-eat attack.'
    }
    [void]$hoverStop.Invoke($designer, @())
    $stage.SetCell(3, 12, '.', $false, 1)
    $stage.SetCell(1, 1, '.', $false, 1)
    (Get-Value $state 'ChipRegister')['tokugi'] = '1'
    $stage.SetCell(3, 4, '{', $false, 1)
    foreach ($case in @(@{ PlayerX = 1; Direction = -1 }, @{ PlayerX = 8; Direction = 1 })) {
        $stage.SetCell(3, $case.PlayerX, 'A', $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'ChasingTurtle') {
            throw 'Chasing turtle did not start.'
        }
        for ($i = 0; $i -lt 9; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewPlayerX') -ne $case.PlayerX * 32 -or
            (Get-Value $designer 'objectPreviewGroupX')[0] -ne $case.Direction * 32 -or
            (Get-Value $designer 'objectPreviewGroupDirection')[0] -ne $case.Direction) {
            throw "Chasing turtle: player=$((Get-Value $designer 'objectPreviewPlayerX')), x=$((Get-Value $designer 'objectPreviewGroupX')[0]), y=$((Get-Value $designer 'objectPreviewGroupY')[0]), direction=$((Get-Value $designer 'objectPreviewGroupDirection')[0]), ground=$($stage.GetCell(4, 4, $false, 1)); expected player=$($case.PlayerX), direction=$($case.Direction)."
        }
        if ((Get-ImageDigest $buffer) -eq $before) { throw 'Chasing turtle did not move visually.' }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Chasing turtle did not restore its static image.' }
        $stage.SetCell(3, $case.PlayerX, '.', $false, 1)
    }
    foreach ($player in $savedPlayers) { $stage.SetCell($player.Y, $player.X, 'A', $false, 1) }
    $stage.SetCell(4, 3, '.', $false, 1)
    foreach ($cell in 'B', 'C') {
        $stage.SetCell(3, 4, $cell, $false, 1)
        $designer.UpdateForegroundBuffer()
        Start-Hover 144 112
        for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($cell -eq 'B' -and (Get-Value $designer 'objectPreviewGroupDirection')[0] -ne 1) {
            throw 'The edge-turning turtle did not turn at the edge.'
        }
        if ($cell -eq 'C' -and (Get-Value $designer 'objectPreviewGroupY')[0] -le 0) {
            throw 'The falling turtle did not fall at the edge.'
        }
        [void]$hoverStop.Invoke($designer, @())
    }
    for ($x = 0; $x -lt 15; $x++) { $stage.SetCell(4, $x, '.', $false, 1) }
    $dossunsun = $sampleChips.Mapchip | Where-Object { $_.character -eq 'N' } | Select-Object -First 1
    $designer.DrawItemRef['N'] = $dossunsun
    $stage.SetCell(3, 4, 'N', $false, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    Start-Hover 144 112
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Dossunsun') { throw 'Dossunsun did not start.' }
    for ($i = 0; $i -lt 19; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne 128) { throw 'Dossunsun did not descend 128 pixels.' }
    for ($i = 0; $i -lt 43; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne 0) { throw 'Dossunsun did not return.' }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Dossunsun was not restored.' }
    $stage.SetCell(3, 4, 'U', $false, 1)
    foreach ($number in 201..204) {
        foreach ($switchOn in $false, $true) {
            (Get-Value $state 'ChipRegister')['Fire1'] = [string]$number
            $designer.SetSwitchPreview($switchOn)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 144 112
            if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'SwitchBarrier') {
                throw "Switch barrier $number did not start."
            }
            $visibleBefore = $buffer.GetPixel(144, 112).A -gt 0
            for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if (($buffer.GetPixel(144, 112).A -gt 0) -eq $visibleBefore) {
                throw "Switch barrier $number did not change from its current switch state."
            }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Switch barrier $number did not restore its original image." }
        }
    }
    $savedSwitchPixels = $bitmap.Clone([Drawing.Rectangle]::new(32, 32, 64, 32), $bitmap.PixelFormat)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 32, 32, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Lime, 64, 32, 32, 32)
    $graphics.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    foreach ($number in 211, 212, 217, 218) {
        foreach ($switchOn in $false, $true) {
            (Get-Value $state 'ChipRegister')['Fire1'] = [string]$number
            $designer.SetSwitchPreview($switchOn)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            Start-Hover 144 112
            for ($i = 0; $i -lt 12; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ((Get-ImageDigest $buffer) -eq $before) { throw "Switch $number did not toggle from $switchOn." }
            [void]$hoverStop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Switch $number did not restore its original image." }
        }
    }
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedSwitchPixels, 32, 32)
    $graphics.Dispose()
    $savedSwitchPixels.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $designer.SetSwitchPreview($false)
    $modernSample = $assembly.GetType('MasaoPlus.Project').GetMethod('ParseXML').Invoke(
        $null, @((Resolve-Path -LiteralPath (Join-Path $sampleDirectory 'game17.spj')).Path))
    Set-Value $projectConfig 'Configurations' $modernSample.Config.Configurations
    (Get-Value $state 'ChipRegister')['Fire1'] = '262'
    $designer.UpdateForegroundBuffer()
    Start-Hover 144 112
    if (!(Get-Value $designer 'messageOverlay')) { throw 'Grenade seller hover message did not start.' }
    Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 4200)
    [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'hoverPage') -ne 2) { throw 'Grenade seller message pages did not advance.' }
    [void]$hoverStop.Invoke($designer, @())
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    Set-Value $drawConfig 'ExtendDraw' $extendDraw
    $stage.SetCell(3, 4, '.', $false, 1)
    $stage.SetCell(0, 1, '+', $false, 1)
    $designer.UpdateForegroundBuffer()
    Set-Value $definitions 'MapSize' $stageSize
    Set-Value $state 'MapEditMode' $true
    $stage.SetCell(0, 1, 'D', $false, 1)
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        Start-Hover 48 16
        if (!(Get-Value $designer 'messageOverlay')) {
            throw "World shop hover preview is unavailable for $package."
        }
        Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 2200)
        [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ((Get-Value $designer 'hoverPage') -ne 1) { throw 'Shop scenes did not advance.' }
        [void]$hoverStop.Invoke($designer, @())
        foreach ($person in @(@{ Cell = 'B'; Kind = 10 }, @{ Cell = 'C'; Kind = 11 }, @{ Cell = 'E'; Kind = 12 })) {
            $stage.SetCell(0, 1, $person.Cell, $false, 1)
            Start-Hover 48 16
            if (!(Get-Value $designer 'messageOverlay') -or
                (Get-Value $designer 'hoverMessageKind') -ne $person.Kind) {
                throw "World message person $($person.Cell) hover preview is unavailable for $package."
            }
            Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 2200)
            [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ((Get-Value $designer 'hoverPage') -ne 1) {
                throw "World message person $($person.Cell) did not show the second message."
            }
            [void]$hoverStop.Invoke($designer, @())
        }
        $stage.SetCell(0, 1, 'D', $false, 1)
    }
    $originalMessageParameters = $projectConfig.Configurations
    $messageParameters = $originalMessageParameters.Clone()
    $speedIndex = -1
    for ($i = 0; $i -lt $messageParameters.Length; $i++) {
        if ($messageParameters[$i].Name -eq 'game_speed') { $speedIndex = $i; break }
    }
    if ($speedIndex -lt 0) { throw 'The sample project has no game_speed parameter.' }
    $messageSpeed = $messageParameters[$speedIndex]
    $messageSpeed.Value = '200'
    $messageParameters.SetValue($messageSpeed, $speedIndex)
    Set-Value $projectConfig 'Configurations' $messageParameters
    Start-Hover 48 16
    $messageOverlay = Get-Value $designer 'messageOverlay'
    $arrowVisibility = $messageOverlay.GetType().GetProperty('ArrowVisible', $flags)
    Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 1000)
    [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ($arrowVisibility.GetValue($messageOverlay) -or (Get-Value $designer 'hoverPreviewTimer').Interval -ne 50) {
        throw 'Message arrow did not enter the hidden phase at game_speed=200.'
    }
    Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 200)
    [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if (!$arrowVisibility.GetValue($messageOverlay)) { throw 'Message arrow did not reappear.' }
    $messageSpeed.Value = '40'
    $messageParameters.SetValue($messageSpeed, $speedIndex)
    Set-Value $projectConfig 'Configurations' $messageParameters
    Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 200)
    [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ($arrowVisibility.GetValue($messageOverlay) -or (Get-Value $designer 'hoverPreviewTimer').Interval -ne 20) {
        throw 'Message arrow did not update for game_speed=40.'
    }
    $blinkStates = [Collections.Generic.HashSet[bool]]::new()
    $blinkClock = [Diagnostics.Stopwatch]::StartNew()
    while ($blinkClock.ElapsedMilliseconds -lt 600) {
        [Windows.Forms.Application]::DoEvents()
        [void]$blinkStates.Add($arrowVisibility.GetValue($messageOverlay))
        Start-Sleep -Milliseconds 10
    }
    if (!$blinkStates.Contains($true) -or !$blinkStates.Contains($false)) {
        throw 'Message arrow did not blink while the hover timer was running.'
    }
    [void]$hoverStop.Invoke($designer, @())
    if ((Get-Value $designer 'hoverPreviewTimer').Interval -ne 100) {
        throw 'Message hover timer did not return to its idle interval.'
    }
    Set-Value $projectConfig 'Configurations' $originalMessageParameters
    $savedWorldCell = $stage.GetCell(3, 3, $false, 1)
    $designer.DrawWorldRef['D'] = $sampleChips.WorldChip | Where-Object { $_.character -ceq 'D' } | Select-Object -First 1
    $savedWorldRefs = @{}
    foreach ($cell in 'A', 'a', 'b', 'c', 'd') {
        if ($designer.DrawItemRef.ContainsKey($cell)) { $savedWorldRefs[$cell] = $designer.DrawItemRef[$cell] }
        $worldChip = $sampleChips.WorldChip | Where-Object { $_.character -ceq $cell } | Select-Object -First 1
        $designer.DrawWorldRef[$cell] = $worldChip
        $designer.DrawItemRef[$cell] = $worldChip
    }
    $savedStagePixels = $bitmap.Clone([Drawing.Rectangle]::new(96, 704, 160, 32), $bitmap.PixelFormat)
    $savedPlayerPixels = $bitmap.Clone([Drawing.Rectangle]::new(0, 320, 32, 32), $bitmap.PixelFormat)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Orange, 96, 704, 96, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Purple, 224, 704, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Lime, 0, 320, 32, 32)
    $graphics.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        foreach ($tool in 'Cursor', 'Pen') {
            $designer.CurrentTool = [Enum]::Parse($designer.GetType().GetNestedType('EditTool'), $tool)
            foreach ($cell in 'a', 'b', 'c') {
                $stage.SetCell(3, 3, $cell, $false, 1)
                $designer.UpdateForegroundBuffer()
                $before = Get-ImageDigest $buffer
                Start-Hover 112 112
                if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'WorldStageClear' -or
                    $buffer.GetPixel(112, 112).ToArgb() -ne [Drawing.Color]::Purple.ToArgb()) {
                    throw "World stage $cell did not show its cleared state in $package/$tool."
                }
                for ($i = 1; $i -le 30; $i++) {
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    $expected = if ($i -in 4, 5, 6, 10, 11, 12, 16, 17, 18, 22, 23, 24) {
                        [Drawing.Color]::Orange
                    } else { [Drawing.Color]::Purple }
                    if ($buffer.GetPixel(112, 112).ToArgb() -ne $expected.ToArgb()) {
                        throw "World stage $cell displayed the wrong clear frame at tick $i."
                    }
                }
                $away = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 5, 5, 0)
                [void]$hoverMove.Invoke($designer, @($designer, $away))
                if ((Get-ImageDigest $buffer) -ne $before -or $stage.GetCell(3, 3, $false, 1) -cne $cell) {
                    throw "World stage $cell did not restore its original state."
                }
            }
            $stage.SetCell(3, 3, 'd', $false, 1)
            $designer.UpdateForegroundBuffer()
            $move = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 112, 112, 0)
            [void]$hoverMove.Invoke($designer, @($designer, $move))
            if (Get-Value $designer 'hoverProject') { throw 'Final stage unexpectedly has a clear preview.' }
            $stage.SetCell(3, 3, 'A', $false, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            $above = $buffer.GetPixel(112, 91).ToArgb()
            Start-Hover 112 112
            if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'WorldPlayer') {
                throw "World player preview is unavailable in $package/$tool."
            }
            for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ($buffer.GetPixel(112, 91).ToArgb() -ne [Drawing.Color]::Lime.ToArgb()) {
                throw 'World player did not move up in its standing animation.'
            }
            for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ($buffer.GetPixel(112, 91).ToArgb() -ne $above) {
                throw 'World player did not move back down.'
            }
            $away = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 5, 5, 0)
            [void]$hoverMove.Invoke($designer, @($designer, $away))
            if ((Get-ImageDigest $buffer) -ne $before -or $stage.GetCell(3, 3, $false, 1) -cne 'A') {
                throw 'World player preview did not restore its original state.'
            }
        }
    }
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedStagePixels, 96, 704)
    $graphics.DrawImageUnscaled($savedPlayerPixels, 0, 320)
    $graphics.Dispose()
    $savedStagePixels.Dispose()
    $savedPlayerPixels.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    foreach ($cell in 'A', 'a', 'b', 'c', 'd') {
        if ($savedWorldRefs.ContainsKey($cell)) { $designer.DrawItemRef[$cell] = $savedWorldRefs[$cell] }
        else { [void]$designer.DrawItemRef.Remove($cell) }
    }
    $stage.SetCell(3, 3, $savedWorldCell, $false, 1)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Green, 64, 704, 32, 32)
    $graphics.Dispose()
    foreach ($cell in 'e', 'f', 'g', 'h') {
        $worldDoor = $sampleChips.WorldChip | Where-Object { $_.character -eq $cell } | Select-Object -First 1
        $designer.DrawWorldRef[$cell] = $worldDoor
        $designer.DrawItemRef[$cell] = $worldDoor
        $stage.SetCell(0, 1, $cell, $false, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 48 16
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'WorldDoor') {
            throw "World door $cell did not start."
        }
        for ($i = 0; $i -lt 27; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Green.ToArgb()) {
            throw "World door $cell did not open onto a horizontal path."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "World door $cell was not restored." }
        if ($stage.GetCell(0, 1, $false, 1) -ne $cell) { throw "World door $cell changed the map." }
    }
    Set-Value $state 'MapEditMode' $false
    $designer.CurrentTool = [Enum]::Parse($designer.GetType().GetNestedType('EditTool'), 'Cursor')
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $colors = @([Drawing.Color]::Blue, [Drawing.Color]::Cyan, [Drawing.Color]::Yellow, [Drawing.Color]::Magenta)
    for ($i = 0; $i -lt 4; $i++) {
        $brush = [Drawing.SolidBrush]::new($colors[$i])
        try { $graphics.FillRectangle($brush, 32 * $i, 288, 32, 32) }
        finally { $brush.Dispose() }
    }
    $graphics.Dispose()
    $designer.DrawItemRef['9'] = $sampleCoin
    $stage.SetCell(0, 1, '9', $false, 1)
    $coinClick = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::Right, 1, 48, 16, 0)
    foreach ($package in 'CanvasMasao.js', 'CanvasMasao_v28.js') {
        Set-Value $definitions 'Package' $package
        $designer.UpdateForegroundBuffer()
        Start-Hover 48 16
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Coin') {
            throw "Coin preview is unavailable for $package."
        }
        foreach ($expected in 1, 1, 2, 2, 3, 3, 0, 0) {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ($buffer.GetPixel(48, 16).ToArgb() -ne $colors[$expected].ToArgb()) {
                throw "Incorrect coin animation frame for $package."
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ($buffer.GetPixel(48, 16).ToArgb() -ne $colors[0].ToArgb() -or
            $stage.GetCell(0, 1, $false, 1) -ne '9') {
            throw "Stopping the coin preview changed the placement for $package."
        }
    }
    $designer.CurrentTool = [Enum]::Parse($designer.GetType().GetNestedType('EditTool'), 'Pen')
    Start-Hover 48 16
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Coin') {
        throw 'Animation hover is unavailable in pen mode.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    $leave = $designer.GetType().GetMethod('OnMouseLeave', $flags)
    [void]$leave.Invoke($designer, @([EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None' -or
        $buffer.GetPixel(48, 16).ToArgb() -ne $colors[0].ToArgb()) {
        throw 'MouseLeave did not stop the pen-mode animation.'
    }
    $designer.CurrentTool = [Enum]::Parse($designer.GetType().GetNestedType('EditTool'), 'Cursor')
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $starX = @(128, 160, 256, 288)
    for ($i = 0; $i -lt 4; $i++) {
        $brush = [Drawing.SolidBrush]::new($colors[$i])
        try { $graphics.FillRectangle($brush, $starX[$i], 288, 32, 32) }
        finally { $brush.Dispose() }
    }
    $graphics.Dispose()
    $designer.DrawItemRef['8'] = $sampleStar
    $stage.SetCell(0, 1, '8', $false, 1)
    foreach ($field in 'StageSize2', 'StageSize3', 'StageSize4') {
        Set-Value $definitions $field $stageSize
    }
    $projectConfig = Get-Value $project 'Config'
    $paramType = $assembly.GetType('MasaoPlus.ConfigParam')
    foreach ($case in @(
        @{ Package = 'CanvasMasao_v28.js'; Stage = 0; Select = '1'; Layer = 'true'; Background = 'false'; Frames = @(1, 0, 0, 0, 0, 0, 0, 1, 1) },
        @{ Package = 'CanvasMasao_v28.js'; Stage = 1; Select = '1'; Layer = 'true'; Background = 'false'; Frames = @(3, 2, 2, 2, 2, 2, 2, 3, 3) },
        @{ Package = 'CanvasMasao.js'; Stage = 1; Select = '1'; Layer = 'false'; Background = 'false'; Frames = @(2, 2, 2, 3, 3, 3, 3, 2, 2) },
        @{ Package = 'CanvasMasao.js'; Stage = 1; Select = '2'; Layer = 'false'; Background = 'false'; Frames = @(0, 0, 0, 1, 1, 1, 1, 0, 0) },
        @{ Package = 'CanvasMasao.js'; Stage = 3; Select = '2'; Layer = 'true'; Background = 'true'; Frames = @(2, 2, 2, 3, 3, 3, 3, 2, 2) }
    )) {
        Set-Value $definitions 'Package' $case.Package
        Set-Value $state 'EdittingStage' $case.Stage
        $parameters = [Array]::CreateInstance($paramType, 4)
        $pairs = @(
            @('stage_max', '2'), @('stage_select', $case.Select),
            @('layer_mode', $case.Layer), @('mcs_haikei_visible', $case.Background)
        )
        for ($i = 0; $i -lt $pairs.Count; $i++) {
            $parameter = New-Object2 $paramType
            $parameter.Name = $pairs[$i][0]
            $parameter.Value = $pairs[$i][1]
            $parameters.SetValue($parameter, $i)
        }
        Set-Value $projectConfig 'Configurations' $parameters
        $designer.UpdateForegroundBuffer()
        Start-Hover 48 16
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'FaceStar') {
            throw "Face star preview is unavailable for $($case.Package)."
        }
        foreach ($index in 0..8) {
            if ($index -gt 0) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            if ($buffer.GetPixel(48, 16).ToArgb() -ne $colors[$case.Frames[$index]].ToArgb()) {
                $actual = $buffer.GetPixel(48, 16).ToArgb()
                $expectedColor = $colors[$case.Frames[$index]].ToArgb()
                $kind = Get-Value $designer 'objectPreviewKind'
                $point = Get-Value $designer 'objectPreviewPoint'
                throw "Incorrect face star frame $index for $($case.Package), stage $($case.Stage): $actual instead of $expectedColor; kind=$kind; point=$point."
            }
        }
        [void]$hoverStop.Invoke($designer, @())
        if ($buffer.GetPixel(48, 16).ToArgb() -ne $colors[0].ToArgb() -or
            $stage.GetCell(0, 1, $false, 1) -ne '8') {
            throw "Stopping the face star preview changed its placement for $($case.Package)."
        }
    }
    Set-Value $state 'EdittingStage' 0
    Set-Value $projectConfig 'Configurations' ([Array]::CreateInstance($paramType, 0))
    $stage.SetCell(0, 1, 'Y', $false, 1)
    $designer.UpdateForegroundBuffer()
    Set-Value $definitions 'Package' 'CanvasMasao_v28.js'
    $candle = New-MapChip '7' 'candle' ([Drawing.Point]::new(192, 288)) ([Drawing.Size]::new(32, 32))
    if ($supportedKind.Invoke($designer, @($candle, $candle.Chips[0])).ToString() -ne 'Candle') {
        throw 'Version 2.81 preview eligibility is incorrect.'
    }
    $legacyVariants = $designer.GetType().GetMethod('GetObjectPreviewEnemyVariant', $flags)
    foreach ($case in @(
        @{ Char = 'B'; Index = 0; Kind = 'Turtle' },
        @{ Char = 'D'; Index = 0; Kind = 'Turtle' },
        @{ Char = 'H'; Index = 0; Kind = 'PoppieUpDown' },
        @{ Char = 'I'; Index = 0; Kind = 'PoppieStraight' },
        @{ Char = 'J'; Index = 0; Kind = 'PoppieStraight' },
        @{ Char = 'K'; Index = 0; Kind = 'VerticalPlatform' },
        @{ Char = 'L'; Index = 0; Kind = 'HorizontalPlatform' },
        @{ Char = 'M'; Index = 0; Kind = 'DoublePlatform' },
        @{ Char = 'K'; Index = 3; Kind = 'CounterclockwisePlatform' },
        @{ Char = 'K'; Index = 4; Kind = 'ClockwisePlatform' },
        @{ Char = 'K'; Index = 5; Kind = 'RideableKaiole' },
        @{ Char = 'E'; Index = 0; Kind = 'Pikachie'; Variant = 2 },
        @{ Char = 'E'; Index = 1; Kind = 'Pikachie'; Variant = 1 },
        @{ Char = 'F'; Index = 0; Kind = 'Chikorin' },
        @{ Char = 'G'; Index = 0; Kind = 'Hinorarashi' },
        @{ Char = 'O'; Index = 0; Kind = 'Mariri' },
        @{ Char = 'P'; Index = 0; Kind = 'Yachamo'; Variant = 2 },
        @{ Char = 'P'; Index = 1; Kind = 'Yachamo'; Variant = 1 },
        @{ Char = 'Q'; Index = 0; Kind = 'Mizutaro' },
        @{ Char = 'R'; Index = 0; Kind = 'Airms'; Variant = 2 },
        @{ Char = 'R'; Index = 1; Kind = 'Airms'; Variant = 1 },
        @{ Char = 'W'; Index = 0; Kind = 'Taiking' },
        @{ Char = 'X'; Index = 0; Kind = 'Kuragesso' },
        @{ Char = 'S'; Index = 0; Kind = 'BossGrounderEruption' },
        @{ Char = 'S'; Index = 3; Kind = 'BossGrounderMariri' },
        @{ Char = 'T'; Index = 0; Kind = 'BossKaioleWave' },
        @{ Char = 'T'; Index = 1; Kind = 'BossKaioleBubble' },
        @{ Char = 'Z'; Index = 0; Kind = 'BossSenkuuzaGrenade' },
        @{ Char = 'Z'; Index = 3; Kind = 'BossSenkuuzaJumpBarrier' }
    )) {
        $legacyChip = $sampleChips.Mapchip | Where-Object { $_.character -ceq $case.Char } | Select-Object -First 1
        $selected = $legacyChip.Chips[$case.Index]
        if ($supportedKind.Invoke($designer, @($legacyChip, $selected)).ToString() -ne $case.Kind) {
            throw "Version 2.81 $($case.Char) variant $($case.Index) has the wrong preview kind."
        }
        if ($case.ContainsKey('Variant') -and $legacyVariants.Invoke($designer, @($legacyChip, $selected)) -ne $case.Variant) {
            throw "Version 2.81 $($case.Char) value $($selected.value) has the wrong behavior."
        }
    }
    $legacyStage = New-Object2 ($assembly.GetType('MasaoPlus.LayerObject'))
    for ($y = 0; $y -lt 8; $y++) { $legacyStage.Add('.' * 40) }
    $legacyStage.SetCell(3, 1, 'A', $false, 1)
    for ($x = 0; $x -lt 15; $x++) { $legacyStage.SetCell(4, $x, 'a', $false, 1) }
    $savedConfigurations = $projectConfig.Configurations
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    Set-Value $cpd 'EditingMap' $legacyStage
    Set-Value $drawConfig 'ExtendDraw' $false
    $savedLegacyRefs = @{}
    foreach ($character in 'A', 'a', 'B', 'D', 'H', 'I', 'J', 'K', 'L', 'M', 'P', 'S', 'T', 'Z') {
        if ($designer.DrawItemRef.ContainsKey($character)) { $savedLegacyRefs[$character] = $designer.DrawItemRef[$character] }
        $designer.DrawItemRef[$character] = $sampleChips.Mapchip |
            Where-Object { $_.character -ceq $character } | Select-Object -First 1
    }
    foreach ($case in @(
        @{ Char = 'B'; Kind = 'Turtle'; Count = 1 },
        @{ Char = 'D'; Kind = 'Turtle'; Count = 3 },
        @{ Char = 'H'; Kind = 'PoppieUpDown' },
        @{ Char = 'I'; Kind = 'PoppieStraight'; Count = 1 },
        @{ Char = 'J'; Kind = 'PoppieStraight'; Count = 3 },
        @{ Char = 'K'; Kind = 'VerticalPlatform'; Relation = 'VMovFloor' },
        @{ Char = 'L'; Kind = 'HorizontalPlatform'; Relation = 'HMovFloor' },
        @{ Char = 'M'; Kind = 'DoublePlatform'; Relation = 'DMovFloor' }
    )) {
        $legacyStage.SetCell(3, 4, $case.Char, $false, 1)
        if ($case.ContainsKey('Relation')) { (Get-Value $state 'ChipRegister')[$case.Relation] = '1' }
        $designer.UpdateForegroundBuffer()
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind -or
            ($case.ContainsKey('Count') -and (Get-Value $designer 'objectPreviewGroupCount') -ne $case.Count)) {
            throw "Version 2.81 $($case.Char) hover preview did not start correctly."
        }
        $initial = Get-ImageDigest $buffer
        $initialY = Get-Value $designer 'objectPreviewY'
        $initialX = Get-Value $designer 'objectPreviewX'
        for ($i = 0; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($case.Char -eq 'K') {
            if ((Get-Value $designer 'objectPreviewY') -le $initialY) {
                throw 'Version 2.81 vertical platform did not move.'
            }
        } elseif ($case.Char -in 'L', 'M') {
            if ((Get-Value $designer 'objectPreviewX') -ge $initialX) {
                throw "Version 2.81 $($case.Char) platform did not move."
            }
        } elseif ((Get-ImageDigest $buffer) -eq $initial) {
            throw "Version 2.81 $($case.Char) did not animate."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ($legacyStage.GetCell(3, 4, $false, 1) -cne $case.Char) {
            throw "Version 2.81 $($case.Char) preview changed the map."
        }
    }
    $legacyStage.SetCell(3, 4, 'P', $false, 1)
    foreach ($enabled in 'false', 'true') {
        (Get-Value $state 'ChipRegister')['YachamoA'] = $enabled
        $designer.UpdateForegroundBuffer()
        Start-Hover 144 112
        for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $shots = @(Get-Value $designer 'objectPreviewDirectShots').Count
        if (($enabled -eq 'true' -and $shots -ne 1) -or ($enabled -eq 'false' -and $shots -ne 0)) {
            throw "Version 2.81 Yachamo attack setting $enabled was not reflected."
        }
        [void]$hoverStop.Invoke($designer, @())
    }
    foreach ($case in @(
        @{ Char = 'S'; Relation = 'GrounderA'; Value = '1'; Kind = 'BossGrounderEruption' },
        @{ Char = 'S'; Relation = 'GrounderA'; Value = '4'; Kind = 'BossGrounderMariri' },
        @{ Char = 'T'; Relation = 'KaioleA'; Value = '2'; Kind = 'BossKaioleBubble' },
        @{ Char = 'Z'; Relation = 'SenkuuzaA'; Value = '1'; Kind = 'BossSenkuuzaGrenade' },
        @{ Char = 'Z'; Relation = 'SenkuuzaA'; Value = '4'; Kind = 'BossSenkuuzaJumpBarrier' }
    )) {
        $legacyStage.SetCell(3, 4, $case.Char, $false, 1)
        (Get-Value $state 'ChipRegister')[$case.Relation] = $case.Value
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) {
            throw "Version 2.81 boss $($case.Char)/$($case.Value) did not start."
        }
        for ($i = 0; $i -lt 20; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) {
            throw "Version 2.81 boss $($case.Char)/$($case.Value) stopped unexpectedly."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) {
            throw "Version 2.81 boss $($case.Char)/$($case.Value) did not restore its static image."
        }
    }
    Set-Value $cpd 'EditingMap' $stage
    foreach ($character in 'A', 'a', 'B', 'D', 'H', 'I', 'J', 'K', 'L', 'M', 'P', 'S', 'T', 'Z') {
        if ($savedLegacyRefs.ContainsKey($character)) { $designer.DrawItemRef[$character] = $savedLegacyRefs[$character] }
        else { [void]$designer.DrawItemRef.Remove($character) }
    }
    $designer.ClearChipResolveCache()
    Set-Value $projectConfig 'Configurations' $savedConfigurations
    Set-Value $drawConfig 'ExtendDraw' $extendDraw
    Set-Value $definitions 'Package' 'OtherRuntime.js'
    if ($supportedKind.Invoke($designer, @($water, $water.Chips[0])).ToString() -ne 'None') {
        throw 'Preview unexpectedly enabled for an unrelated runtime.'
    }
    Set-Value $definitions 'Package' 'CanvasMasao.js'
    $designer.UpdateForegroundBuffer()
    $findPreview = $designer.GetType().GetMethod('TryGetPreviewChip', $flags)
    $hitArgs = [object[]]@([Drawing.Point]::new(2, 1), [Drawing.Point]::Empty, $blank)
    if (!$findPreview.Invoke($designer, $hitArgs) -or $hitArgs[1] -ne [Drawing.Point]::new(1, 0)) {
        throw 'Right-clicking the visible part of a wide object did not find its anchor.'
    }
    Start-Hover 80 48
    if ((Get-Value $designer 'objectPreviewPoint') -ne [Drawing.Point]::new(1, 0)) {
        throw 'Hover preview did not use the wide object anchor.'
    }
    $moveAway = [Windows.Forms.MouseEventArgs]::new([Windows.Forms.MouseButtons]::None, 0, 5, 5, 0)
    [void]$hoverMove.Invoke($designer, @($designer, $moveAway))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None' -or
        $buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
        throw 'Moving away did not stop and restore the object.'
    }
    Set-Value $designer 'MouseStartPoint' ([Drawing.Point]::new(1, 0))
    $start = $designer.GetType().GetMethod('StartObjectPreview', $flags)
    [void]$start.Invoke($designer, @())
    for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Lime.ToArgb()) {
        throw 'Animation did not update the selected water plant.'
    }
    [void]$stop.Invoke($designer, @())
    if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
        throw 'Stopping did not restore the original drawing.'
    }
    if ($stage.GetCell(0, 1, $false, 1) -ne 'Y') { throw 'Preview changed stage data.' }

    $platform = New-MapChip 'L' 'platform' ([Drawing.Point]::new(0, 608)) ([Drawing.Size]::new(96, 32))
    $platform.relation = 'HMovFloor'
    $platformData = $platform.Chips[0]
    $platformData.value = '1'
    $platform.Chips = [Array]::CreateInstance($chipType, 2)
    $platform.Chips.SetValue($platformData, 0)
    $alternateData = $platformData
    $alternateData.value = '2'
    $platform.Chips.SetValue($alternateData, 1)
    $designer.DrawItemRef['L'] = $platform
    (Get-Value $state 'ChipRegister')['HMovFloor'] = '1'
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 0, 608, 96, 32)
    $graphics.Dispose()
    $stage.SetCell(0, 1, 'L', $false, 1)
    $designer.UpdateForegroundBuffer()
    if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
        throw 'Initial platform placement is incorrect.'
    }
    [void]$start.Invoke($designer, @())
    if ($buffer.GetPixel(48, 16).A -ne 0 -or
        $buffer.GetPixel(250, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
        throw 'Playing did not move the platform to its runtime starting position.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewX') -ne 205) {
        throw 'The platform did not advance at the runtime speed.'
    }
    $export = [Drawing.Bitmap]::new(256, 256)
    $exportGraphics = [Drawing.Graphics]::FromImage($export)
    try {
        $designer.PaintStage($exportGraphics, $false)
        if ($export.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
            $export.GetPixel(250, 16).A -ne 0) {
            throw 'Export included the temporary animation instead of the placed platform.'
        }
        if ($buffer.GetPixel(250, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
            throw 'Export did not restore the active animation.'
        }
    }
    finally {
        $exportGraphics.Dispose()
        $export.Dispose()
    }
    [void]$stop.Invoke($designer, @())
    if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
        $buffer.GetPixel(250, 16).A -ne 0 -or $stage.GetCell(0, 1, $false, 1) -ne 'L') {
        throw 'Stopping did not restore platform placement without changing stage data.'
    }
    [void]$start.Invoke($designer, @())
    (Get-Value $state 'ChipRegister')['HMovFloor'] = '2'
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None') {
        throw 'Changing the platform type did not stop the stale preview.'
    }
    $double = New-MapChip 'M' 'platform' ([Drawing.Point]::new(0, 608)) ([Drawing.Size]::new(96, 32))
    $double.relation = 'DMovFloor'
    $doubleData = $double.Chips[0]
    $doubleData.value = '1'
    $double.Chips.SetValue($doubleData, 0)
    $designer.DrawItemRef['M'] = $double
    (Get-Value $state 'ChipRegister')['DMovFloor'] = '1'
    $stage.SetCell(0, 1, 'M', $false, 1)
    $designer.UpdateForegroundBuffer()
    [void]$start.Invoke($designer, @())
    if ($buffer.GetPixel(250, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
        $buffer.GetPixel(360, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
        throw 'Double platform did not draw both runtime starting positions.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewX') -ne 205 -or
        (Get-Value $designer 'objectPreviewSecondX') -ne 323) {
        throw 'Double platform pieces did not move in opposite directions.'
    }
    [void]$stop.Invoke($designer, @())
    if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb() -or
        $buffer.GetPixel(360, 16).A -ne 0) {
        throw 'Stopping did not restore double platform placement.'
    }
    $vertical = New-MapChip 'K' 'platform' ([Drawing.Point]::new(0, 608)) ([Drawing.Size]::new(96, 32))
    $vertical.relation = 'VMovFloor'
    $verticalData = $vertical.Chips[0]
    $verticalData.value = '1'
    $vertical.Chips.SetValue($verticalData, 0)
    $designer.DrawItemRef['K'] = $vertical
    (Get-Value $state 'ChipRegister')['VMovFloor'] = '1'
    $stage.SetCell(0, 1, 'K', $false, 1)
    $designer.UpdateForegroundBuffer()
    if ($case.Number -eq 207) {
        $designer.SetSwitchPreview($true)
        $hitArgs = [object[]]@([Drawing.Point]::new(6, 0), [Drawing.Point]::Empty, $blank)
        if (!$findPreview.Invoke($designer, $hitArgs) -or $hitArgs[1] -ne [Drawing.Point]::new(1, 0)) {
            throw 'Right-clicking a moved switch platform did not find its anchor.'
        }
        $designer.SetSwitchPreview($false)
    }
    [void]$start.Invoke($designer, @())
    if ((Get-Value $designer 'objectPreviewX') -ne 8 -or (Get-Value $designer 'objectPreviewY') -ne -212) {
        throw 'Vertical platform has the wrong runtime starting position.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewY') -ne -207) {
        throw 'Vertical platform did not advance at the runtime speed.'
    }
    [void]$stop.Invoke($designer, @())
    if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
        throw 'Stopping did not restore vertical platform placement.'
    }
    $rotating = New-MapChip 'L' 'platform' ([Drawing.Point]::new(0, 608)) ([Drawing.Size]::new(96, 32))
    $rotating.relation = 'HMovFloor'
    $rotatingData = $rotating.Chips[0]
    $rotatingData.value = '4'
    $rotating.Chips.SetValue($rotatingData, 0)
    $designer.DrawItemRef['L'] = $rotating
    (Get-Value $state 'ChipRegister')['HMovFloor'] = '4'
    $stage.SetCell(0, 1, 'L', $false, 1)
    $designer.UpdateForegroundBuffer()
    [void]$start.Invoke($designer, @())
    if ((Get-Value $designer 'objectPreviewX') -ne 8 -or (Get-Value $designer 'objectPreviewY') -ne 0) {
        throw 'Rotating platform has the wrong starting position.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewX') -ne 261 -or (Get-Value $designer 'objectPreviewY') -ne 4) {
        throw 'Rotating platform has the wrong first movement.'
    }
    [void]$stop.Invoke($designer, @())
    $paramType = $assembly.GetType('MasaoPlus.ConfigParam')
    $rounding = New-Object2 $paramType
    $rounding.Name = "'bc-use-rounddown'"
    $rounding.Value = 'true'
    $speed = New-Object2 $paramType
    $speed.Name = 'game_speed'
    $speed.Value = '0'
    $parameters = [Array]::CreateInstance($paramType, 2)
    $parameters.SetValue($rounding, 0)
    $parameters.SetValue($speed, 1)
    $projectConfig = Get-Value $project 'Config'
    Set-Value $projectConfig 'Configurations' $parameters
    [void]$start.Invoke($designer, @())
    if ($previewInterval.Invoke($designer, @()) -ne 10) {
        throw 'Zero game speed was not clamped to the runtime minimum.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewY') -ne 5) {
        throw 'Rotating platform did not honor bc-use-rounddown.'
    }
    foreach ($case in @(
        @{ Value = '120'; Expected = 120 },
        @{ Value = '400'; Expected = 300 },
        @{ Value = 'invalid'; Expected = 70 }
    )) {
        $speed.Value = $case.Value
        $parameters.SetValue($speed, 1)
        Set-Value $projectConfig 'Configurations' $parameters
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ($previewInterval.Invoke($designer, @()) -ne $case.Expected) {
            throw "Preview did not apply game_speed=$($case.Value)."
        }
    }
    if ((Get-Value $designer 'objectPreviewTimer').Interval -ne 10) {
        throw 'Preview timer is not checking elapsed time frequently enough.'
    }
    $beforeTicks = Get-Value $designer 'objectPreviewTicks'
    Set-Value $designer 'objectPreviewElapsedMilliseconds' 217.0
    Set-Value $designer 'objectPreviewLastTimestamp' ([Diagnostics.Stopwatch]::GetTimestamp())
    [void]$elapsedTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewTicks') -ne $beforeTicks + 3) {
        throw 'Preview did not catch up three elapsed game frames.'
    }
    $beforeTicks = Get-Value $designer 'objectPreviewTicks'
    Set-Value $designer 'objectPreviewElapsedMilliseconds' 490.0
    Set-Value $designer 'objectPreviewLastTimestamp' ([Diagnostics.Stopwatch]::GetTimestamp())
    [void]$elapsedTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewTicks') -ne $beforeTicks + 5) {
        throw 'Preview catch-up did not limit the work in one timer event.'
    }
    [void]$elapsedTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewTicks') -ne $beforeTicks + 7) {
        throw 'Preview did not retain the remaining catch-up frames.'
    }
    $beforeTicks = Get-Value $designer 'objectPreviewTicks'
    Set-Value $designer 'objectPreviewElapsedMilliseconds' 140.0
    Set-Value $designer 'objectPreviewLastTimestamp' ([Diagnostics.Stopwatch]::GetTimestamp() - [Diagnostics.Stopwatch]::Frequency)
    [void]$elapsedTick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewTicks') -ne $beforeTicks + 1) {
        throw 'Preview did not discard elapsed frames after a long pause.'
    }
    [void]$stop.Invoke($designer, @())
    [void]$start.Invoke($designer, @())
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($clock.ElapsedMilliseconds -lt 1400) {
        [Windows.Forms.Application]::DoEvents()
        [Threading.Thread]::Sleep(2)
    }
    [Windows.Forms.Application]::DoEvents()
    $actualTicks = Get-Value $designer 'objectPreviewTicks'
    $expectedTicks = [Math]::Floor($clock.Elapsed.TotalMilliseconds / 70)
    if ([Math]::Abs($actualTicks - $expectedTicks) -gt 1) {
        throw "Preview ran $actualTicks frames in $($clock.ElapsedMilliseconds) ms; expected approximately $expectedTicks."
    }
    [void]$stop.Invoke($designer, @())
    Set-Value $projectConfig 'Configurations' ([Array]::CreateInstance($paramType, 0))

    foreach ($case in @(
        @{ Number = 205; X = 0; Y = -128; Speed = 4 },
        @{ Number = 206; X = 0; Y = 128; Speed = 4 },
        @{ Number = 207; X = 128; Y = 0; Speed = 4 },
        @{ Number = 208; X = -128; Y = 0; Speed = 4 },
        @{ Number = 209; X = 0; Y = -192; Speed = 2 },
        @{ Number = 210; X = 192; Y = 0; Speed = 2 }
    )) {
        $switchFloor = New-MapChip 'K' 'platform' ([Drawing.Point]::new(0, 608)) ([Drawing.Size]::new(96, 32))
        $switchFloor.relation = 'VMovFloor'
        $switchData = $switchFloor.Chips[0]
        $switchData.value = [string]$case.Number
        $switchFloor.Chips.SetValue($switchData, 0)
        $designer.DrawItemRef['K'] = $switchFloor
        (Get-Value $state 'ChipRegister')['VMovFloor'] = [string]$case.Number
        $stage.SetCell(0, 1, 'K', $false, 1)
        $designer.UpdateForegroundBuffer()
        [void]$start.Invoke($designer, @())
        if ((Get-Value $designer 'objectPreviewX') -ne 8 -or (Get-Value $designer 'objectPreviewY') -ne 8) {
            throw "Switch platform $($case.Number) has the wrong starting position."
        }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ((Get-Value $designer 'objectPreviewX') -ne 8 -or (Get-Value $designer 'objectPreviewY') -ne 8) {
            throw "Switch platform $($case.Number) did not wait for its first movement frame."
        }
        $steps = ([Math]::Abs($case.X) + [Math]::Abs($case.Y)) / $case.Speed
        for ($i = 0; $i -lt $steps; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne (8 + $case.X) -or
            (Get-Value $designer 'objectPreviewY') -ne (8 + $case.Y)) {
            throw "Switch platform $($case.Number) failed to reach its ON position."
        }
        [void]$stop.Invoke($designer, @())
        $designer.SetSwitchPreview($true)
        [void]$start.Invoke($designer, @())
        if ((Get-Value $designer 'objectPreviewX') -ne (8 + $case.X) -or
            (Get-Value $designer 'objectPreviewY') -ne (8 + $case.Y)) {
            throw "Switch platform $($case.Number) did not start at its ON position."
        }
        [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
        for ($i = 0; $i -lt $steps; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewX') -ne 8 -or (Get-Value $designer 'objectPreviewY') -ne 8) {
            throw "Switch platform $($case.Number) failed to return."
        }
        [void]$stop.Invoke($designer, @())
        $designer.SetSwitchPreview($false)
        if ($buffer.GetPixel(48, 16).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
            throw "Stopping switch platform $($case.Number) did not restore its placed position."
        }
    }
    $poppie = New-MapChip 'H' 'poppie' ([Drawing.Point]::new(224, 448)) ([Drawing.Size]::Empty)
    $designer.DrawItemRef['H'] = $poppie
    $designer.DrawItemRef['A'] = $player
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 224, 448, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 224, 448, 8, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Purple, 256, 448, 32, 32)
    $graphics.Dispose()
    $cache = Get-Value $designer 'chipBitmapCache'
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $stage.SetCell(0, 1, '.', $false, 1)
    $stage.SetCell(3, 1, 'H', $false, 1)
    $stage.SetCell(3, 5, 'A', $false, 1)
    $designer.UpdateForegroundBuffer()
    Set-Value $designer 'MouseStartPoint' ([Drawing.Point]::new(1, 3))
    [void]$start.Invoke($designer, @())
    if ((Get-Value $designer 'objectPreviewY') -ne -12 -or
        (Get-Value $designer 'objectPreviewPlayerX') -ne 160 -or
        $buffer.GetPixel(48, 88).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb() -or
        $buffer.GetPixel(60, 88).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
        throw 'Vertical Poppie did not start at its runtime position facing the player.'
    }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewY') -ne -20 -or
        $buffer.GetPixel(48, 80).ToArgb() -ne [Drawing.Color]::Purple.ToArgb()) {
        throw 'Vertical Poppie did not move or animate at runtime speed.'
    }
    for ($i = 0; $i -lt 11; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewY') -ne -58) {
        throw 'Vertical Poppie did not decelerate at its upper turning point.'
    }
    [void]$stop.Invoke($designer, @())
    if ($buffer.GetPixel(48, 112).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb() -or
        $stage.GetCell(3, 1, $false, 1) -ne 'H') {
        throw "Stopping vertical Poppie did not restore its placed position: pixel=$($buffer.GetPixel(48, 112)), cell=$($stage.GetCell(3, 1, $false, 1))."
    }
    (Get-Value $state 'ChipRegister')['tokugi'] = '14'
    [void]$start.Invoke($designer, @())
    if ($buffer.GetPixel(35, 88).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
        throw 'Vertical Poppie did not honor the fixed-direction player ability.'
    }
    [void]$stop.Invoke($designer, @())
    (Get-Value $state 'ChipRegister').Remove('tokugi') | Out-Null

    $thirdStage = New-Object2 $assembly.GetType('MasaoPlus.LayerObject')
    $thirdStage.Configure($true, 1)
    for ($y = 0; $y -lt 8; $y++) { $thirdStage.Add((@('0') * 40 -join ',')) }
    $thirdStage.SetCell(4, 4, '97', $true, 1)
    Set-Value $cpd 'EditingMap' $thirdStage
    Set-Value $project 'Use3rdMapData' $true
    Set-Value $state 'EdittingStage' 0
    $designer.DrawItemCodeRef['0'] = $blank
    $designer.DrawItemCodeRef['97'] = $designer.DrawItemRef['a']
    $designer.DrawItemCodeRef['65'] = $player
    $savedConfigurations = (Get-Field $projectConfig 'Configurations').GetValue($projectConfig)
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    $oldMainWindow = Get-Value $global 'MainWnd'
    $oldExImage = $designer.DrawExOrig
    $testWindow = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($assembly.GetType('MasaoPlus.MainWindow'))
    $testWindow.MainDesigner = $designer
    Set-Value $global 'MainWnd' $testWindow
    $designer.DrawExOrig = [Drawing.Bitmap]::new(640, 256)
    $keyParameters = [Array]::CreateInstance($assembly.GetType('MasaoPlus.ConfigParam'), 14)
    $parameterIndex = 0
    foreach ($key in 1, 2) {
        foreach ($suffix in '_name', '', '-4', '-5', '-6', '-7', '-8') {
            $parameter = New-Object2 ($assembly.GetType('MasaoPlus.ConfigParam'))
            $parameter.Name = "serifu_key${key}_on$suffix"
            $parameter.Value = "Message $key $suffix"
            $keyParameters.SetValue($parameter, $parameterIndex++)
        }
    }
    Set-Value $projectConfig 'Configurations' $keyParameters
    foreach ($number in 254, 255) {
        $code = [string](1000 + $number)
        $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
        $thirdStage.SetCell(3, 10, $code, $true, 1)
        $designer.UpdateForegroundBuffer()
        Start-Hover 336 112
        if (!(Get-Value $designer 'messageOverlay') -or (Get-Value $designer 'hoverMessageKind') -ne ($number - 241)) {
            throw "Third-map key person $number did not show dialogue."
        }
        Set-Value $designer 'hoverActivated' ([Environment]::TickCount64 - 2200)
        [void]$hoverTick.Invoke($designer, @($null, [EventArgs]::Empty))
        if ((Get-Value $designer 'hoverPage') -ne 1) { throw "Third-map key person $number did not advance dialogue." }
        [void]$hoverStop.Invoke($designer, @())
        $thirdStage.SetCell(3, 10, '0', $true, 1)
    }
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    foreach ($number in 247, 248, 251, 252) {
        $code = [string](1000 + $number)
        $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
        $thirdStage.SetCell(3, 10, $code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        $hidden = Get-ImageDigest $buffer
        for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'KeyDoor' -or
            (Get-ImageDigest $buffer) -eq $hidden) { throw "Third-map key door $number did not blink." }
        for ($i = 2; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-ImageDigest $buffer) -ne $hidden) { throw "Third-map key door $number did not open." }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 10, $true, 1) -cne $code) {
            throw "Third-map key door $number did not restore its image and map."
        }
        $thirdStage.SetCell(3, 10, '0', $true, 1)
    }
    $savedKeyPatterns = $bitmap.Clone([Drawing.Rectangle]::new(96, 32, 64, 32), $bitmap.PixelFormat)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Magenta, 96, 32, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Cyan, 128, 32, 32, 32)
    $graphics.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $thirdStage.SetCell(6, 10, '97', $true, 1)
    $savedKeyExtendDraw = $drawConfig.ExtendDraw
    $savedKeyExImage = $designer.DrawExOrig
    $savedKeyMainWindow = Get-Value $global 'MainWnd'
    $keyWindow = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($assembly.GetType('MasaoPlus.MainWindow'))
    $keyWindow.MainDesigner = $designer
    Set-Value $global 'MainWnd' $keyWindow
    $designer.DrawExOrig = [Drawing.Bitmap]::new(1024, 1024)
    $drawConfig.ExtendDraw = $true
    foreach ($number in 249, 250) {
        $code = [string](1000 + $number)
        $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
        $thirdStage.SetCell(3, 10, $code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 336 112
        for ($i = 0; $i -lt 10; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $keyColor = if ($number -eq 249) { [Drawing.Color]::Magenta } else { [Drawing.Color]::Cyan }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'FallingKey' -or
            $buffer.GetPixel(336, 148).ToArgb() -ne $keyColor.ToArgb() -or
            $buffer.GetPixel(336, 112).ToArgb() -eq $keyColor.ToArgb()) {
            throw "Third-map falling key $number did not visibly move."
        }
        for ($i = 10; $i -lt 31; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewY') -ne 64) { throw "Third-map falling key $number did not land." }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 10, $true, 1) -cne $code) {
            throw "Third-map falling key $number did not restore its image and map."
        }
        $thirdStage.SetCell(3, 10, '0', $true, 1)
    }
    $thirdStage.SetCell(6, 10, '0', $true, 1)
    $drawConfig.ExtendDraw = $savedKeyExtendDraw
    $designer.DrawExOrig.Dispose()
    $designer.DrawExOrig = $savedKeyExImage
    Set-Value $global 'MainWnd' $savedKeyMainWindow
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.CompositingMode = [Drawing.Drawing2D.CompositingMode]::SourceCopy
    $graphics.DrawImageUnscaled($savedKeyPatterns, 96, 32)
    $graphics.Dispose()
    $savedKeyPatterns.Dispose()
    [void]$cache.GetType().GetMethod('Clear', $flags).Invoke($cache, @())
    $designer.DrawItemCodeRef['1146'] = $modernChips.VarietyChip | Where-Object { $_.code -eq '1146' } | Select-Object -First 1
    $thirdStage.SetCell(3, 10, '1146', $true, 1)
    $thirdStage.SetCell(6, 10, '97', $true, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
    for ($i = 0; $i -lt 50; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'Dossunsun' -or
        (Get-Value $designer 'objectPreviewY') -ne 32) { throw 'Third-map falling Dossunsun did not land.' }
    [void]$stop.Invoke($designer, @())
    if ((Get-ImageDigest $buffer) -ne $before) { throw 'Third-map falling Dossunsun did not restore its image.' }
    $thirdStage.SetCell(3, 10, '0', $true, 1)
    $thirdStage.SetCell(6, 10, '0', $true, 1)
    Test-JumpingEnemiesOnSlopes $thirdStage $true
    Test-StationaryMariri $thirdStage $true
    Test-RideableCurves $thirdStage $true
    foreach ($number in 127..134 + 142..145) {
        $code = [string](1000 + $number)
        $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip |
            Where-Object { $_.code -eq $code } | Select-Object -First 1
        $thirdStage.SetCell(3, 10, $code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        $expected = if ($number -le 130) { 'ArtificialSun' } elseif ($number -in 133, 134) { 'MovingSemicircle' } else { 'FireRing' }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $expected) {
            throw "Third-map athletic $number did not start."
        }
        $initial = Get-ImageDigest $buffer
        for ($i = 0; $i -lt 10; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-ImageDigest $buffer) -eq $initial) { throw "Third-map athletic $number did not animate." }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 10, $true, 1) -cne $code) {
            throw "Third-map athletic $number did not restore its image and map."
        }
        $thirdStage.SetCell(3, 10, '0', $true, 1)
    }
    $designer.DrawExOrig.Dispose()
    $designer.DrawExOrig = $oldExImage
    Set-Value $global 'MainWnd' $oldMainWindow
    Set-Value $projectConfig 'Configurations' $savedConfigurations
    foreach ($case in @(
        @{ Code = '5520'; Kind = 'PoppieFire'; Ticks = 3 },
        @{ Code = '5530'; Kind = 'PoppieFire3'; Ticks = 33 }
    )) {
        $poppie = New-MapChip '' 'fire Poppie' ([Drawing.Point]::new(224, 448)) ([Drawing.Size]::Empty)
        $poppie.code = $case.Code
        $designer.DrawItemCodeRef[$case.Code] = $poppie
        $thirdStage.SetCell(3, 4, $case.Code, $true, 1)
        $thirdStage.SetCell(3, 5, '65', $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 3)))
        for ($i = 0; $i -lt $case.Ticks; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind -or
            @(Get-Value $designer 'objectPreviewSparks').Count -eq 0) {
            throw "Third-map $($case.Kind) did not preview its sparks."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 4, $true, 1) -cne $case.Code) {
            throw "Third-map $($case.Kind) did not restore its image and map."
        }
        $thirdStage.SetCell(3, 4, '0', $true, 1)
        $thirdStage.SetCell(3, 5, '0', $true, 1)
    }
    $directionalKaiole = New-MapChip '' 'directional Kaiole' ([Drawing.Point]::new(256, 576)) ([Drawing.Size]::new(64, 64))
    $directionalKaiole.code = '1062'
    $designer.DrawItemCodeRef['1062'] = $directionalKaiole
    $thirdStage.SetCell(3, 4, '1062', $true, 1)
    $designer.UpdateForegroundBuffer()
    $before = Get-ImageDigest $buffer
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, 3)))
    if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'None' -or
        (Get-ImageDigest $buffer) -ne $before) {
        throw 'Third-map directional rideable Kaiole should not start a preview.'
    }
    $thirdStage.SetCell(3, 4, '0', $true, 1)
    $savedFloorExtendDraw = Get-Value $drawConfig 'ExtendDraw'
    Set-Value $drawConfig 'ExtendDraw' $false
    $savedSurfaceConfigurations = $projectConfig.Configurations
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    foreach ($case in @(
        @{ Code = '1025'; Kind = 'Seesaw'; Row = 4 },
        @{ Code = '1029'; Kind = 'Swing'; Row = 0 },
        @{ Code = '1030'; Kind = 'SwingBar'; Row = 4 },
        @{ Code = '1031'; Kind = 'SwingBar'; Row = 4 },
        @{ Code = '1058'; Kind = 'SwingingT'; Row = 6 },
        @{ Code = '1059'; Kind = 'SwingingT'; Row = 6 },
        @{ Code = '1237'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1238'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1239'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1240'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1241'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1242'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1243'; Kind = 'SwitchT'; Row = 7 },
        @{ Code = '1244'; Kind = 'SwitchT'; Row = 7 }
    )) {
        $chip = New-MapChip '' 'rideable surface' ([Drawing.Point]::Empty) ([Drawing.Size]::Empty)
        $chip.code = $case.Code
        $designer.DrawItemCodeRef[$case.Code] = $chip
        $thirdStage.SetCell($case.Row, 8, $case.Code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(8, $case.Row)))
        for ($i = 0; $i -lt 8; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $centerY = $case.Row * 32 + $(if ($case.Kind -eq 'Seesaw') { 0 } elseif ($case.Kind -eq 'SwingingT') { 48 } else { 16 })
        Assert-RideableSurface $case.Kind (Get-Value $designer 'objectPreviewAngle') 272 $centerY ([int]$case.Code - 1000)
        if ($case.Code -eq '1029') {
            Assert-RideableSurface $case.Kind (Get-Value $designer 'objectPreviewSecondX') 656 $centerY
        }
        if ($case.Code -eq '1059') {
            Assert-RideableSurface $case.Kind (Get-Value $designer 'objectPreviewSecondX') 688 $centerY
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw "Third-map athletic $($case.Code) did not restore its image." }
        $thirdStage.SetCell($case.Row, 8, '0', $true, 1)
    }
    Set-Value $projectConfig 'Configurations' $savedSurfaceConfigurations
    $savedSlopePatterns = $bitmap.Clone()
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 32, 448, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 96, 576, 96, 64)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 96, 480, 32, 32)
    $graphics.Dispose()
    foreach ($slopeCode in '60', '62', '1263', '1264', '2018', '2019') {
        $slopeChip = New-MapChip '' 'slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
        $slopeChip.code = $slopeCode
        $designer.DrawItemCodeRef[$slopeCode] = $slopeChip
    }
    foreach ($slopeCode in '1263', '1264', '2018', '2019') {
        $slopeChip = New-MapChip '' 'configured slope' ([Drawing.Point]::new(96, 480)) ([Drawing.Size]::Empty)
        $slopeChip.code = $slopeCode
        $designer.DrawItemCodeRef[$slopeCode] = $slopeChip
    }
    foreach ($code in '1054', '1055') {
        $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
    }
    Test-HorizontalDossunsunSlopes $thirdStage $true @('60', '62', '1263', '1264', '2018', '2019')
    foreach ($code in '5100', '5110', '68', '5400', '6200') {
        $fixedEnemy = New-MapChip '' 'fixed enemy' ([Drawing.Point]::new(0, 448)) ([Drawing.Size]::Empty)
        $fixedEnemy.code = $code
        $designer.DrawItemCodeRef[$code] = $fixedEnemy
        foreach ($slopeCode in '60', '62') {
            foreach ($ascending in $false, $true) {
                foreach ($row in 3..5) {
                    foreach ($column in 2..6) { $thirdStage.SetCell($row, $column, '0', $true, 1) }
                }
                $upRight = $slopeCode -in '60', '1263', '2018'
                $lowColumn = if ($upRight) { 3 } else { 5 }
                $highColumn = if ($upRight) { 5 } else { 3 }
                $thirdStage.SetCell(4, 4, $slopeCode, $true, 1)
                foreach ($column in @($lowColumn, $(if ($upRight) { 2 } else { 6 }))) {
                    $thirdStage.SetCell(5, $column, '97', $true, 1)
                }
                foreach ($column in @($highColumn, $(if ($upRight) { 6 } else { 2 }))) {
                    $thirdStage.SetCell(4, $column, '97', $true, 1)
                }
                $startColumn = if ($ascending) { $lowColumn } else { $highColumn }
                $startRow = if ($ascending) { 4 } else { 3 }
                $direction = if ($startColumn -lt 4) { 1 } else { -1 }
                if ($code -in '5100', '5400') {
                    $speed = if ($code -eq '5400') { 4 } else { 3 }
                    $origin = Get-Value $designer 'objectPreviewPoint'
                    $enemy = [ValueTuple[Drawing.Point, Drawing.Point, bool, int, bool]]::new(
                        [Drawing.Point]::new($startColumn * 32 - $origin.X * 32, $startRow * 32 - $origin.Y * 32),
                        [Drawing.Point]::new($direction * $speed, 0), $true, 0, $false)
                    for ($i = 0; $i -lt 21; $i++) {
                        $arguments = [object[]]@($enemy, $false, ($code -eq '5400'))
                        if (!$advanceThrown.Invoke($designer, $arguments)) { throw 'Third-map thrown enemy disappeared.' }
                        $enemy = $arguments[0]
                    }
                    $distanceY = $enemy.Item1.Y + $origin.Y * 32 - $startRow * 32
                    if (!$enemy.Item3 -or [Math]::Sign($enemy.Item2.X) -ne $direction -or
                        $(if ($ascending) { $distanceY -ge -20 } else { $distanceY -le 20 })) {
                        throw "Third-map thrown enemy $code failed on slope $slopeCode."
                    }
                }
                $thirdStage.SetCell($startRow, $startColumn, $code, $true, 1)
                $designer.UpdateForegroundBuffer()
                $before = Get-ImageDigest $buffer
                [void]$startAt.Invoke($designer, @([Drawing.Point]::new($startColumn, $startRow)))
                if ((Get-Value $designer 'objectPreviewKind').ToString() -eq 'None') {
                    throw "Third-map enemy $code slope preview did not start."
                }
                $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
                $directions[0] = $direction
                if ($code -eq '6200') {
                    $falling = (Get-Field $designer 'objectPreviewGroupFalling').GetValue($designer)
                    $falling[0] = $false
                    Set-Value $designer 'objectPreviewPlayerY' ([int]-1000)
                }
                for ($i = 0; $i -lt 21; $i++) {
                    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
                    if ($code -eq '5100' -and $slopeCode -eq '60' -and $ascending -and $i -eq 5) {
                        $spriteX = $startColumn * 32 + (Get-Value $designer 'objectPreviewGroupX')[0]
                        $spriteY = $startRow * 32 + (Get-Value $designer 'objectPreviewGroupY')[0]
                        if ($buffer.GetPixel($spriteX + 16, $spriteY + 30).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
                            throw 'Third-map turtle was obscured by the slope tile.'
                        }
                    }
                }
                $x = (Get-Value $designer 'objectPreviewGroupX')[0]
                $y = (Get-Value $designer 'objectPreviewGroupY')[0]
                if ($directions[0] -ne $direction -or [Math]::Abs($x) -lt 50 -or
                    $(if ($ascending) { $y -ge -20 } else { $y -le 20 })) {
                    throw "Third-map enemy $code did not traverse slope $slopeCode (x=$x y=$y)."
                }
                [void]$stop.Invoke($designer, @())
                if ((Get-ImageDigest $buffer) -ne $before) { throw "Third-map enemy $code was not restored after its slope preview." }
            }
        }
    }
    foreach ($row in 3..5) {
        foreach ($column in 2..6) { $thirdStage.SetCell($row, $column, '0', $true, 1) }
    }
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedSlopePatterns, 0, 0)
    $graphics.Dispose()
    $savedSlopePatterns.Dispose()
    $thirdStage.SetCell(4, 4, '0', $true, 1)
    foreach ($curveNumber in 119, 120, 121, 122) {
        $curveCode = "$(1000 + $curveNumber)"
        $curveChip = New-MapChip '' 'curved slope' ([Drawing.Point]::Empty) ([Drawing.Size]::Empty)
        $curveChip.code = $curveCode
        $designer.DrawItemCodeRef[$curveCode] = $curveChip
        foreach ($code in '5100', '5400') {
            $up = $curveNumber -in 119, 121
            $startRow = if ($up) { 3 } else { 0 }
            $thirdStage.SetCell(0, 4, '0', $true, 1)
            $thirdStage.SetCell(2, 4, $curveCode, $true, 1)
            $thirdStage.SetCell($startRow, 4, $code, $true, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new(4, $startRow)))
            for ($i = 0; $i -lt 40 -and (Get-Value $designer 'objectPreviewGroupCurve')[0] -lt 0; $i++) {
                [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            }
            if ((Get-Value $designer 'objectPreviewGroupCurve')[0] -lt 0) {
                throw "Third-map enemy $code did not land on curved slope $curveCode."
            }
            $initialY = (Get-Value $designer 'objectPreviewGroupY')[0]
            $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
            $directions[0] = 1
            for ($i = 0; $i -lt 30; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $y = (Get-Value $designer 'objectPreviewGroupY')[0]
            if ($directions[0] -ne 1 -or $(if ($up) { $y -ge $initialY - 15 } else { $y -le $initialY + 15 })) {
                throw "Third-map enemy $code did not follow curved slope $curveCode."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before) { throw "Third-map enemy $code was not restored after its curved slope preview." }
            $thirdStage.SetCell($startRow, 4, '0', $true, 1)
        }
    }
    $thirdStage.SetCell(2, 4, '0', $true, 1)
    $thirdStage.SetCell(4, 4, '97', $true, 1)
    foreach ($code in '5100', '5400') {
        $fixedEnemy = New-MapChip '' 'fixed enemy' ([Drawing.Point]::Empty) ([Drawing.Size]::new(32, 32))
        $fixedEnemy.code = $code
        $designer.DrawItemCodeRef[$code] = $fixedEnemy
        foreach ($edge in @(
            @{ Column = 0; Direction = -1; Expected = 1 },
            @{ Column = 39; Direction = 1; Expected = -1 }
        )) {
            $neighbor = $edge.Column + $edge.Expected
            $thirdStage.SetCell(3, $edge.Column, $code, $true, 1)
            $thirdStage.SetCell(4, $edge.Column, '97', $true, 1)
            $thirdStage.SetCell(4, $neighbor, '97', $true, 1)
            $designer.UpdateForegroundBuffer()
            $before = Get-ImageDigest $buffer
            [void]$startAt.Invoke($designer, @([Drawing.Point]::new($edge.Column, 3)))
            $directions = (Get-Field $designer 'objectPreviewGroupDirection').GetValue($designer)
            $directions[0] = $edge.Direction
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ($directions[0] -ne $edge.Expected -or
                (Get-Value $designer 'objectPreviewGroupX')[0] -ne 0) {
                throw "Third-map enemy $code did not turn at column $($edge.Column)."
            }
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            if ((Get-Value $designer 'objectPreviewGroupX')[0] * $edge.Expected -le 0) {
                throw "Third-map enemy $code did not resume walking after turning."
            }
            [void]$stop.Invoke($designer, @())
            if ((Get-ImageDigest $buffer) -ne $before -or
                $thirdStage.GetCell(3, $edge.Column, $true, 1) -cne $code) {
                throw "Third-map enemy $code was not restored."
            }
            $thirdStage.SetCell(3, $edge.Column, '0', $true, 1)
            $thirdStage.SetCell(4, $edge.Column, '0', $true, 1)
            $thirdStage.SetCell(4, $neighbor, '0', $true, 1)
        }
    }
    $savedPatterns = $bitmap.Clone()
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.FillRectangle([Drawing.Brushes]::Blue, 0, 128, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Red, 32, 128, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Green, 64, 128, 32, 32)
    $graphics.FillRectangle([Drawing.Brushes]::Yellow, 0, 288, 128, 32)
    $graphics.Dispose()
    $thirdCoin = New-MapChip 'k' 'question' ([Drawing.Point]::new(0, 128)) ([Drawing.Size]::Empty)
    $thirdCoin.code = '107'
    $thirdCoin.relation = 'coin1'
    $designer.DrawItemCodeRef['107'] = $thirdCoin
    $designer.DrawItemCodeRef['1087'] = $modernChips.VarietyChip | Where-Object { $_.code -eq '1087' } | Select-Object -First 1
    foreach ($case in @(
        @{ Code = '107'; Color = [Drawing.Color]::Yellow },
        @{ Code = '1087'; Color = [Drawing.Color]::Green }
    )) {
        $thirdStage.SetCell(3, 4, $case.Code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'QuestionBlock' -or
            $buffer.GetPixel(144, 112).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
            $buffer.GetPixel(144, 80).ToArgb() -ne $case.Color.ToArgb()) {
            throw "Third-map question block $($case.Code) did not display its item."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 4, $true, 1) -ne $case.Code) {
            throw "Third-map question block $($case.Code) was not restored."
        }
    }
    $thirdBlock = New-MapChip '' 'block 4' ([Drawing.Point]::new(0, 128)) ([Drawing.Size]::Empty)
    $thirdBlock.code = '100'
    $designer.DrawItemCodeRef['100'] = $thirdBlock
    $thirdBlock.code = '2023'
    $designer.DrawItemCodeRef['2023'] = $thirdBlock
    $designer.DrawItemCodeRef['1043'] = $modernChips.VarietyChip | Where-Object { $_.code -eq '1043' } | Select-Object -First 1
    $designer.DrawItemCodeRef['107'] = $modernChips.Mapchip | Where-Object { $_.character -ceq 'k' } | Select-Object -First 1
    $register['coin1'] = '43'
    foreach ($code in '1043', '107') {
        $thirdStage.SetCell(3, 12, $code, $true, 1)
        $thirdStage.SetCell(2, 11, '2023', $true, 1)
        foreach ($x in 2, 22, 23) { $thirdStage.SetCell(3, $x, '100', $true, 1) }
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
        for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'QuestionBlock' -or
            $buffer.GetPixel(80, 112).A -ne 0 -or $buffer.GetPixel(368, 80).A -ne 0 -or $buffer.GetPixel(720, 112).A -ne 0 -or
            $buffer.GetPixel(752, 112).ToArgb() -ne [Drawing.Color]::Blue.ToArgb()) {
            throw "Third-map question block $code did not erase exactly the nearby block 4 tiles."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 2, $true, 1) -cne '100') {
            throw "Third-map erase preview $code did not restore its image and map."
        }
        $thirdStage.SetCell(3, 12, '0', $true, 1)
        $thirdStage.SetCell(2, 11, '0', $true, 1)
        foreach ($x in 2, 22, 23) { $thirdStage.SetCell(3, $x, '0', $true, 1) }
    }
    $customCode = '20000'
    $customCell = $thirdStage.GetCell(3, 10, $true, 1)
    $customFloor = @{}
    foreach ($x in 7..13) {
        $customFloor[$x] = $thirdStage.GetCell(4, $x, $true, 1)
        $thirdStage.SetCell(4, $x, '97', $true, 1)
    }
    foreach ($case in @(
        @{ Base = '5100'; Kind = 'Turtle' },
        @{ Base = '5400'; Kind = 'Hinorarashi' },
        @{ Base = '5515'; Kind = 'PoppieStraight' },
        @{ Base = '5203'; Kind = 'Pikachie' },
        @{ Base = '5310'; Kind = 'Chikorin' },
        @{ Base = '5660'; Kind = 'Mariri' },
        @{ Base = '5720'; Kind = 'Yachamo' },
        @{ Base = '5800'; Kind = 'Mizutaro' },
        @{ Base = '5900'; Kind = 'Airms' },
        @{ Base = '6070'; Kind = 'Taiking' },
        @{ Base = '6150'; Kind = 'Kuragesso' },
        @{ Base = '6400'; Kind = 'ChasingPikachie' }
    )) {
        $source = if ($case.Base -eq '5515') { '5510' } else { $case.Base }
        $custom = $modernChips.VarietyChip | Where-Object { $_.code -eq $source } | Select-Object -First 1
        if ($null -eq $custom) { throw "Missing base enemy $source." }
        $custom.basecode = $case.Base
        $custom.code = $customCode
        $properties = $custom.Properties
        $properties.walk_speed = 7
        $properties.speed = 7
        $properties.jump_vy = -9
        $properties.search_range = 500
        $properties.interval = 15
        $custom.Properties = $properties
        $designer.DrawItemCodeRef[$customCode] = $custom
        $thirdStage.SetCell(3, 10, $customCode, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind -or
            !(Get-Value $designer 'objectPreviewCustom') -or
            (Get-Value $designer 'objectPreviewBaseCode') -ne $case.Base) {
            throw "Custom enemy $($case.Base) did not start as $($case.Kind)."
        }
        if ($case.Base -in '5100', '5400', '5515') {
            [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
            $position = (Get-Value $designer 'objectPreviewGroupX')[0]
            if ([Math]::Abs($position) -ne 7) { throw "Custom enemy $($case.Base) did not use its speed ($position)." }
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 10, $true, 1) -ne $customCode) {
            throw "Custom enemy $($case.Base) did not restore its map and image."
        }
    }
    $custom = $modernChips.VarietyChip | Where-Object { $_.code -eq '5100' } | Select-Object -First 1
    $custom.basecode = '5100'
    $custom.code = $customCode
    $properties = $custom.Properties
    $properties.walk_speed = 0
    $custom.Properties = $properties
    $designer.DrawItemCodeRef[$customCode] = $custom
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
    for ($i = 0; $i -lt 4; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewGroupX')[0] -ne 0) { throw 'Zero custom walking speed was ignored.' }
    [void]$stop.Invoke($designer, @())
    $savedCustomParts = (Get-Field $cpd 'CustomPartsChip').GetValue($cpd)
    $customParts = [Array]::CreateInstance($chipsType, 1)
    $customParts.SetValue($custom, 0)
    Set-Value $cpd 'CustomPartsChip' $customParts
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
    $properties.walk_speed = 6
    $custom.Properties = $properties
    $customParts.SetValue($custom, 0)
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ([Math]::Abs((Get-Value $designer 'objectPreviewGroupX')[0]) -ne 6) {
        throw 'Edited custom parameters were not applied to the active preview.'
    }
    [void]$stop.Invoke($designer, @())
    Set-Value $cpd 'CustomPartsChip' $savedCustomParts

    $custom = $modernChips.VarietyChip | Where-Object { $_.code -eq '5500' } | Select-Object -First 1
    $custom.basecode = '5500'
    $custom.code = $customCode
    $properties = $custom.Properties
    $properties.speed = 6
    $properties.accel = 2
    $custom.Properties = $properties
    $designer.DrawItemCodeRef[$customCode] = $custom
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewVelocity') -ne -6 -or (Get-Value $designer 'objectPreviewY') -ne -18) {
        throw 'Custom Poppie did not use its speed and acceleration.'
    }
    [void]$stop.Invoke($designer, @())

    $custom = $modernChips.VarietyChip | Where-Object { $_.code -eq '5203' } | Select-Object -First 1
    $custom.basecode = '5203'
    $custom.code = $customCode
    $properties = $custom.Properties
    $properties.jump_vy = -9
    $properties.search_range = 80
    $properties.interval = 12
    $custom.Properties = $properties
    $designer.DrawItemCodeRef[$customCode] = $custom
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
    Set-Value $designer 'objectPreviewPlayerX' (10 * 32 + 40)
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ((Get-Value $designer 'objectPreviewSwitchState') -ne 1 -or (Get-Value $designer 'objectPreviewAngle') -ne -9) {
        throw 'Custom Pikachie did not use its search range and jump velocity.'
    }
    [void]$stop.Invoke($designer, @())

    $custom = $modernChips.VarietyChip | Where-Object { $_.code -eq '5300' } | Select-Object -First 1
    $custom.basecode = '5300'
    $custom.code = $customCode
    $properties = $custom.Properties
    $properties.period = 6
    $timings = [Collections.Generic.List[MasaoPlus.attack_timing]]::new()
    $timing = New-Object2 ($assembly.GetType('MasaoPlus.attack_timing'))
    $timing.AttackFrame = 4
    $timings.Add($timing)
    $properties.attack_timing = $timings
    $custom.Properties = $properties
    $designer.DrawItemCodeRef[$customCode] = $custom
    [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
    Set-Value $designer 'objectPreviewSwitchState' 1
    $customShots = (Get-Field $designer 'objectPreviewDirectShots').GetValue($designer)
    for ($i = 0; $i -lt 2; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ($customShots.Count -ne 0) { throw 'Custom Chikorin attacked before its configured frame.' }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ($customShots.Count -ne 1) { throw 'Custom Chikorin did not use its configured attack frame.' }
    for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ((Get-Value $designer 'objectPreviewSwitchState') -ne 0) { throw 'Custom Chikorin did not use its configured period.' }
    $timing.AttackFrame = 5
    $timings[0] = $timing
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    Set-Value $designer 'objectPreviewSwitchState' 1
    for ($i = 0; $i -lt 3; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
    if ($customShots.Count -ne 0) { throw 'An edited Chikorin attack timing was not applied.' }
    [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty))
    if ($customShots.Count -ne 1) { throw 'Chikorin did not attack at the edited timing.' }
    [void]$stop.Invoke($designer, @())
    $thirdStage.SetCell(3, 10, $customCell, $true, 1)
    foreach ($x in 7..13) { $thirdStage.SetCell(4, $x, $customFloor[$x], $true, 1) }
    $designer.DrawItemCodeRef.Remove($customCode) | Out-Null
    Test-LadderWalking $thirdStage $true
    Test-WalkingWalls $thirdStage $true
    Test-ChikorinThrownWall $thirdStage $true
    $savedBeamConfigurations = (Get-Field $projectConfig 'Configurations').GetValue($projectConfig)
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    Test-BeamWalls $thirdStage $true
    Set-Value $projectConfig 'Configurations' $savedBeamConfigurations
    foreach ($case in @(
        @{ Code = '1096'; Angle = 315 },
        @{ Code = '1097'; Angle = 45 },
        @{ Code = '1098'; Angle = 330 },
        @{ Code = '1099'; Angle = 30 }
    )) {
        $designer.DrawItemCodeRef[$case.Code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $case.Code } | Select-Object -First 1
        $previousCell = $thirdStage.GetCell(3, 12, $true, 1)
        $thirdStage.SetCell(3, 12, $case.Code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(12, 3)))
        $initial = Get-ImageDigest $buffer
        for ($i = 0; $i -lt 15; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'RotatingDossunsun' -or
            (Get-Value $designer 'objectPreviewAngle') -ne $case.Angle -or (Get-ImageDigest $buffer) -eq $initial) {
            throw "Third-map rotating Dossunsun $($case.Code) did not rotate correctly."
        }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 12, $true, 1) -cne $case.Code) {
            throw "Third-map rotating Dossunsun $($case.Code) was not restored."
        }
        $thirdStage.SetCell(3, 12, $previousCell, $true, 1)
    }
    $savedThirdBlock1Chip = $designer.DrawItemCodeRef['97']
    Test-QuestionMapEffects $thirdStage $true
    $designer.DrawItemCodeRef['97'] = $savedThirdBlock1Chip
    $register['coin1'] = '1'
    Set-Value $projectConfig 'Configurations' $sample.Config.Configurations
    foreach ($number in 47..52 + 63..66) {
        $code = [string](1000 + $number)
        $designer.DrawItemCodeRef[$code] = $modernChips.VarietyChip | Where-Object { $_.code -eq $code } | Select-Object -First 1
        $thirdStage.SetCell(3, 10, $code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        [void]$startAt.Invoke($designer, @([Drawing.Point]::new(10, 3)))
        if ((Get-Value $designer 'objectPreviewKind').ToString() -ne 'FireWall') {
            throw "Third-map fire wall $code did not start."
        }
        for ($i = 0; $i -lt 18; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-ImageDigest $buffer) -eq $before) { throw "Third-map fire wall $code did not animate." }
        [void]$stop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before -or $thirdStage.GetCell(3, 10, $true, 1) -cne $code) {
            throw "Third-map fire wall $code was not restored."
        }
        $thirdStage.SetCell(3, 10, '0', $true, 1)
    }
    Set-Value $projectConfig 'Configurations' ([Array]::CreateInstance($paramType, 0))
    $thirdStage.SetCell(3, 4, '0', $true, 1)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($savedPatterns, 0, 0)
    $graphics.Dispose()
    $savedPatterns.Dispose()
    $thirdStage.SetCell(3, 5, '97', $true, 1)
    $thirdStage.SetCell(3, 6, '97', $true, 1)
    foreach ($case in @(
        @{ Code = '1002'; Delay = 4 },
        @{ Code = '1003'; Delay = 31 }
    )) {
        $floor = $modernChips.VarietyChip | Where-Object { $_.code -eq $case.Code } | Select-Object -First 1
        $designer.DrawItemCodeRef[$case.Code] = $floor
        $thirdStage.SetCell(3, 4, $case.Code, $true, 1)
        $designer.UpdateForegroundBuffer()
        $before = Get-ImageDigest $buffer
        Start-Hover 144 112
        for ($i = 0; $i -le $case.Delay; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ((Get-Value $designer 'objectPreviewY') -ne -14 -or
            $buffer.GetPixel(144, 84).ToArgb() -ne [Drawing.Color]::Red.ToArgb() -or
            $buffer.GetPixel(176, 100).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
            throw "Third-map falling floor $($case.Code) did not render above the adjacent blocks."
        }
        [void]$hoverStop.Invoke($designer, @())
        if ((Get-ImageDigest $buffer) -ne $before) { throw 'Third-map falling floor did not restore its static image.' }
        $thirdStage.SetCell(3, 5, '0', $true, 1)
        $thirdStage.SetCell(3, 6, '0', $true, 1)
        foreach ($column in 4, 5, 6) {
            foreach ($x in 4..6) { $thirdStage.SetCell(4, $x, $(if ($x -eq $column) { '97' } else { '0' }), $true, 1) }
            $designer.UpdateForegroundBuffer()
            Start-Hover 144 112
            for ($i = 0; $i -lt ($case.Delay + 6); $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
            $expectedY = if ($column -eq 5) { 18 } else { 21 }
            $expectedState = if ($column -eq 5) { 1 } else { 0 }
            if ((Get-Value $designer 'objectPreviewY') -ne $expectedY -or
                (Get-Value $designer 'objectPreviewSwitchState') -ne $expectedState) {
                throw "Third-map falling floor $($case.Code) had incorrect collision at column $column."
            }
            [void]$hoverStop.Invoke($designer, @())
        }
        $thirdStage.SetCell(3, 5, '97', $true, 1)
        $thirdStage.SetCell(3, 6, '97', $true, 1)
    }
    foreach ($x in 4..6) { $thirdStage.SetCell(4, $x, $(if ($x -eq 4) { '97' } else { '0' }), $true, 1) }
    Set-Value $drawConfig 'ExtendDraw' $savedFloorExtendDraw
    $thirdStage.SetCell(3, 5, '0', $true, 1)
    $thirdStage.SetCell(3, 6, '0', $true, 1)
    foreach ($case in @(
        @{ Code = '5100'; Turns = $true },
        @{ Code = '5110'; Turns = $false }
    )) {
        $fixedTurtle = New-MapChip '' 'fixed turtle' ([Drawing.Point]::Empty) ([Drawing.Size]::new(32, 32))
        $fixedTurtle.code = $case.Code
        $designer.DrawItemCodeRef[$case.Code] = $fixedTurtle
        $thirdStage.SetCell(3, 4, $case.Code, $true, 1)
        $designer.UpdateForegroundBuffer()
        Start-Hover 144 112
        if ((Get-Value $designer 'objectPreviewCell') -cne $case.Code -or
            (Get-Value $designer 'objectPreviewKind').ToString() -ne 'Turtle') {
            throw "Fixed turtle $($case.Code) did not start from the third-edition map code."
        }
        for ($i = 0; $i -lt 15; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        $directions = Get-Value $designer 'objectPreviewGroupDirection'
        $offsetsY = Get-Value $designer 'objectPreviewGroupY'
        if ($case.Turns -and ($directions[0] -ne 1 -or $offsetsY[0] -ne 0)) {
            throw 'Fixed turtle 5100 did not turn at the edge.'
        }
        if (-not $case.Turns -and $offsetsY[0] -le 0) {
            throw 'Fixed turtle 5110 did not fall from the edge.'
        }
        [void]$stop.Invoke($designer, @())
        if ($thirdStage.GetCell(3, 4, $true, 1) -cne $case.Code) {
            throw "Stopping fixed turtle $($case.Code) changed the map."
        }
    }
    $thirdStage.SetCell(3, 4, '0', $true, 1)
    for ($x = 0; $x -lt 15; $x++) { $thirdStage.SetCell(4, $x, '97', $true, 1) }
    $thirdStage.SetCell(1, 1, '65', $true, 1)
    $designer.DrawItemCodeRef['65'] = $player
    foreach ($case in @(
        @{ Code = '6200'; Kind = 'ChasingTurtle' },
        @{ Code = '5400'; Kind = 'Hinorarashi' },
        @{ Code = '5500'; Kind = 'PoppieUpDown' }
    )) {
        $fixedEnemy = New-MapChip '' 'fixed enemy' ([Drawing.Point]::Empty) ([Drawing.Size]::new(32, 32))
        $fixedEnemy.code = $case.Code
        $designer.DrawItemCodeRef[$case.Code] = $fixedEnemy
        $thirdStage.SetCell(3, 12, $case.Code, $true, 1)
        (Get-Value $state 'ChipRegister')['tokugi'] = '14'
        $designer.UpdateForegroundBuffer()
        Start-Hover 400 112
        if ((Get-Value $designer 'objectPreviewCell') -cne $case.Code -or
            (Get-Value $designer 'objectPreviewKind').ToString() -ne $case.Kind) {
            throw "Fixed enemy $($case.Code) did not start from the third-edition map code."
        }
        for ($i = 0; $i -lt 25; $i++) { [void]$tick.Invoke($designer, @($null, [EventArgs]::Empty)) }
        if ($case.Code -eq '5400' -and @(Get-Value $designer 'objectPreviewShocks').Count -ne 1) {
            throw 'Fixed Hinorarashi did not fire in shooting mode.'
        }
        if ($case.Code -eq '6200' -and (Get-Value $designer 'objectPreviewGroupX')[0] -ge 0) {
            throw 'Fixed chasing turtle did not move toward the player.'
        }
        if ($case.Code -eq '5500' -and (Get-Value $designer 'objectPreviewY') -eq 0) {
            throw 'Fixed vertical Poppie did not move.'
        }
        [void]$stop.Invoke($designer, @())
        if ($thirdStage.GetCell(3, 12, $true, 1) -cne $case.Code) {
            throw "Stopping fixed enemy $($case.Code) changed the map."
        }
    }
}
finally {
    $designer.Dispose()
    $bitmap.Dispose()
}
Write-Host 'Object animation preview tests passed.'
