param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
$directory = Split-Path -Parent (Resolve-Path -LiteralPath $AssemblyPath)
[Reflection.Assembly]::LoadFrom((Join-Path $directory 'Acornima.dll')) | Out-Null
[Reflection.Assembly]::LoadFrom((Join-Path $directory 'Jint.dll')) | Out-Null
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath))
$type = $assembly.GetType('MasaoPlus.OriginalBossSimulation')
$flags = [Reflection.BindingFlags]'Instance,NonPublic'

function New-Simulation($movement, $attack, $selection = 1, $secondAttack = 1, $thirdAttack = 1) {
    $parameters = [Collections.Generic.Dictionary[string,string]]::new()
    @{
        'oriboss_v' = '3'
        'oriboss_ugoki' = "$movement"
        'oriboss_width' = '64'
        'oriboss_height' = '64'
        'oriboss_speed' = '4'
        'oriboss_waza1' = "$attack"
        'oriboss_waza1_wait' = '5'
        'oriboss_waza2' = "$secondAttack"
        'oriboss_waza2_wait' = '5'
        'oriboss_waza3' = "$thirdAttack"
        'oriboss_waza3_wait' = '5'
        'oriboss_waza_select' = "$selection"
        'filename_oriboss_left1' = 'left.png'
        'filename_oriboss_right1' = 'right.png'
        'oriboss_anime_type' = '2'
    }.GetEnumerator() | ForEach-Object { $parameters.Add($_.Key, $_.Value) }
    $arguments = [object[]]@($parameters, [Drawing.Point]::new(768, 640),
        [Drawing.Point]::new(512, 640), [Drawing.Size]::new(100, 30), [Drawing.Size]::new(512, 320))
    return [Activator]::CreateInstance($type, $flags, $null, $arguments, $null)
}

$step = $type.GetMethod('Step', $flags)
foreach ($movement in 1..27) {
    $simulation = New-Simulation $movement 1
    $draws = @()
    foreach ($tick in 1..100) {
        $frame = $step.Invoke($simulation, @())
        if ($null -ne $frame.draw) { $draws += $frame.draw }
    }
    if ($draws.Count -eq 0) { throw "Movement $movement produced no boss drawing." }
    if ($movement -in 2, 3, 4, 5 -and ($draws.x | Select-Object -Unique).Count -lt 2 -and
        ($draws.y | Select-Object -Unique).Count -lt 2) {
        throw "Movement $movement did not move."
    }
}
foreach ($attack in 2..46) {
    $simulation = New-Simulation 1 $attack
    $shots = 0
    foreach ($tick in 1..120) {
        $frame = $step.Invoke($simulation, @())
        $shots += $frame.shots.Count
        foreach ($shot in $frame.shots) {
            if ($shot.method -eq 2) {
                if ($shot.code -notin 150, 450, 650) { throw "Unsupported thrown enemy: $($shot.code)." }
            }
            elseif ($shot.code -notin 75, 77, 90, 95, 96, 100, 200, 205, 300, 305, 400, 405, 600, 605, 606, 710, 731, 800, 810, 901, 911, 970, 980) {
                throw "Unsupported boss projectile: $($shot.code)."
            }
        }
    }
    if ($shots -eq 0) { throw "Attack $attack produced no shots." }
}
$simulation = New-Simulation 1 2 3 4 6
$sequence = [Collections.Generic.List[int]]::new()
foreach ($tick in 1..100) {
    foreach ($shot in $step.Invoke($simulation, @()).shots) {
        if ($sequence.Count -lt 6) { $sequence.Add($shot.code) }
    }
}
if (($sequence -join ',') -ne '100,200,300,100,200,300') {
    throw "Three-attack selection was not respected: $($sequence -join ',')."
}

Add-Type -AssemblyName System.Windows.Forms
$allFlags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
function Get-Field($target, $name) {
    $targetType = if ($target -is [type]) { $target } else { $target.GetType() }
    return $targetType.GetField($name, $allFlags)
}
function Get-Value($target, $name) {
    return (Get-Field $target $name).GetValue($(if ($target -is [type]) { $null } else { $target }))
}
function Set-Value($target, $name, $value) {
    (Get-Field $target $name).SetValue($(if ($target -is [type]) { $null } else { $target }), $value)
}
$global = $assembly.GetType('MasaoPlus.Global')
$cpd = Get-Value $global 'cpd'
$runtime = [Activator]::CreateInstance((Get-Field $cpd 'runtime').FieldType, $true)
$definitions = Get-Value $runtime 'Definitions'
Set-Value $definitions 'Package' 'CanvasMasao.js'
Set-Value $definitions 'ChipSize' ([Drawing.Size]::new(32, 32))
$stageSize = [Activator]::CreateInstance((Get-Field $definitions 'StageSize').FieldType, $true)
Set-Value $stageSize 'x' 40
Set-Value $stageSize 'y' 16
Set-Value $stageSize 'bytesize' 1
Set-Value $definitions 'StageSize' $stageSize
Set-Value $cpd 'runtime' $runtime
$samplePath = (Resolve-Path "$PSScriptRoot\..\projects\sample\game3.spj").Path
$project = $assembly.GetType('MasaoPlus.Project').GetMethod('ParseXML').Invoke($null, @($samplePath))
Set-Value $project 'Runtime' $runtime
Set-Value $cpd 'project' $project
$stage = [Activator]::CreateInstance($assembly.GetType('MasaoPlus.LayerObject'), $true)
for ($i = 0; $i -lt 16; $i++) { $stage.Add($(if ($i -eq 8) { 'a' * 40 } else { '.' * 40 })) }
Set-Value $cpd 'EditingMap' $stage
$designerType = $assembly.GetType('MasaoPlus.GUIDesigner')
$designer = [Activator]::CreateInstance($designerType, $true)
$sheet = [Drawing.Bitmap]::new(320, 800)
$sheetGraphics = [Drawing.Graphics]::FromImage($sheet)
foreach ($entry in @(@(170, 'Red'), @(171, 'Lime'), @(172, 'Blue'), @(173, 'Magenta'),
        @(174, 'Cyan'), @(137, 'Yellow'), @(138, 'Orange'))) {
    $index = $entry[0]
    $brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromName($entry[1]))
    $sheetGraphics.FillRectangle($brush, ($index % 10) * 32, [Math]::Floor($index / 10) * 32, 32, 32)
    $brush.Dispose()
}
$sheetGraphics.FillRectangle([Drawing.Brushes]::White, 32, 544, 8, 32)
$sheetGraphics.FillRectangle([Drawing.Brushes]::White, 224, 416, 8, 32)
$sheetGraphics.Dispose()
$designer.DrawChipOrig = $sheet
$shotType = $designerType.GetNestedType('OriginalBossShot', $allFlags)
$shots = (Get-Field $designer 'originalBossShots').GetValue($designer)
$drawShots = $designerType.GetMethod('DrawOriginalBossShots', $allFlags)
$advanceShots = $designerType.GetMethod('AdvanceOriginalBossShots', $allFlags)
$emptyShots = [Array]::CreateInstance($type.GetNestedType('Shot', $allFlags), 0)
$canvas = [Drawing.Bitmap]::new(400, 400)
$graphics = [Drawing.Graphics]::FromImage($canvas)
function New-Shot($code, $age = 0) {
    $shots.Clear()
    $shot = [Activator]::CreateInstance($shotType, $true)
    $shot.Code = $code
    $shot.Age = $age
    $shot.X = 200
    $shot.Y = 160
    [void]$shots.Add($shot)
    return $shot
}
function Draw-Shot {
    $graphics.Clear([Drawing.Color]::Transparent)
    [void]$drawShots.Invoke($designer, @($graphics))
}
function Advance-Shot { [void]$advanceShots.Invoke($designer, [object[]]@(,$emptyShots)) }
function Assert-Pixel($x, $y, $expected, $message) {
    $actual = $canvas.GetPixel($x, $y)
    if ($actual.ToArgb() -ne $expected.ToArgb()) {
        throw "$message expected $expected but got $actual."
    }
}
try {
    foreach ($case in @(@(9, 606), @(24, 90), @(28, 810), @(29, 77), @(30, 75))) {
        $simulation = New-Simulation 1 $case[0]
        $spawn = $null
        foreach ($tick in 1..120) {
            $frame = $step.Invoke($simulation, @())
            if ($frame.shots.Count) { $spawn = $frame.shots; break }
        }
        $shots.Clear()
        [void]$advanceShots.Invoke($designer, [object[]]@(,$spawn))
        if ($shots.Count -ne 1 -or $shots[0].Code -ne $case[1]) {
            throw "Attack $($case[0]) did not create its expected preview projectile."
        }
    }
    $shot = New-Shot 606
    Draw-Shot
    Assert-Pixel 216 176 ([Drawing.Color]::Red) 'Bomb must use the Airms sprite'
    $shot.VelocityX = 40
    Draw-Shot
    Assert-Pixel 216 176 ([Drawing.Color]::Lime) 'Moving bomb must use its tilted sprite'
    Assert-Pixel 228 176 ([Drawing.Color]::White) 'Right-moving bomb sprite must be mirrored'
    $shot.Blast = $true
    foreach ($case in @(@(0, 'Blue'), @(3, 'Magenta'), @(6, 'Cyan'))) {
        $shot.Age = $case[0]
        Draw-Shot
        Assert-Pixel 216 176 ([Drawing.Color]::FromName($case[1])) 'Airms bomb blast frame'
    }
    $shot = New-Shot 600
    $shot.X = 200; $shot.Y = 241; $shot.VelocityX = -40
    Advance-Shot
    if (!$shot.Blast -or $shot.Y -ne 240 -or $shot.VelocityX -ne -38 -or $shot.VelocityY -ne 8) {
        throw 'Airms bomb did not decelerate, fall, and explode at the center-point ground collision.'
    }
    $shot.Age = 8
    Advance-Shot
    if ($shots.Count) { throw 'Airms bomb blast should end after nine frames.' }
    $shot = New-Shot 810
    $shot.VelocityX = 12
    Draw-Shot
    Assert-Pixel 216 176 ([Drawing.Color]::Yellow) 'Plasma must use the grenade sprite, not sparks'
    Assert-Pixel 228 176 ([Drawing.Color]::White) 'Right-moving plasma sprite must be mirrored'
    Set-Value $designer 'objectPreviewFrame' 4
    Draw-Shot
    Assert-Pixel 216 176 ([Drawing.Color]::Orange) 'Plasma animation frame'
    $shot.Y = 240
    $shot.VelocityX = -12
    Advance-Shot
    if ($shot.Blast) { throw 'Horizontal plasma must not explode merely because its bottom touches the floor.' }
    $stage.SetCell(5, 6, 'a', $false, 1)
    $shot.X = 204; $shot.Y = 160
    Advance-Shot
    if (!$shot.Blast) { throw 'Horizontal plasma must explode on a side wall.' }
    $stage.SetCell(5, 6, '.', $false, 1)
    $shot = New-Shot 90 5
    Draw-Shot
    if ($canvas.GetPixel(216, 176).A -ne 255) { throw 'Homing water wave must be opaque.' }
    $shot.Age = 10
    Advance-Shot
    if ($shot.X -ne 200 -or $shot.Y -ne 160) { throw 'Homing wave moved before reaching full size.' }
    Advance-Shot
    if ($shot.X -eq 200 -and $shot.Y -eq 160) { throw 'Homing wave did not launch after reaching full size.' }
    $shot = New-Shot 95 15
    $shot.VelocityX = -14
    Draw-Shot
    if ($canvas.GetPixel(216, 176).A -ne 176 -or $canvas.GetPixel(275, 176).A -ne 176) {
        throw 'Straight water wave must be translucent with radius 64.'
    }
    Advance-Shot
    if ($shot.X -ne 186) { throw 'Straight water wave did not launch after reaching full size.' }
    foreach ($code in 75, 77) {
        $shot = New-Shot $code 1
        Set-Value $designer 'objectPreviewFrame' 0
        Draw-Shot
        if ($canvas.GetPixel(216, 86).A -eq 0 -or $canvas.GetPixel(216, 176).A -ne 0) {
            throw "Beam $code must draw its shrinking charge ring."
        }
        $shot.Age = 14; $shot.BeamTip = 184; $shot.BeamEnd = 208
        Draw-Shot
        $pixel = $canvas.GetPixel(200, 171)
        if ($pixel.A -ne $(if ($code -eq 77) { 192 } else { 255 })) {
            throw "Beam $code has incorrect opacity: $($pixel.A)."
        }
        if ($canvas.GetPixel(200, 170).A -ne $(if ($code -eq 77) { 192 } else { 0 })) {
            throw "Beam $code has incorrect vertical dimensions."
        }
        Advance-Shot
        if ($shot.BeamTip -ne 166 -or $shot.BeamEnd -ne 208) { throw "Beam $code did not extend correctly." }
        $shot.Age = 46
        Advance-Shot
        if ($shot.BeamEnd -ne 190) { throw "Beam $code did not start retracting." }
        $stage.SetCell(5, 3, 'a', $false, 1)
        $shot.Age = 20; $shot.BeamTip = 128; $shot.BeamEnd = 208
        Advance-Shot
        if ($shot.BeamTip -ne 128) { throw "Beam $code passed through a wall." }
        $stage.SetCell(5, 3, '.', $false, 1)
    }
    $shot = New-Shot 75 14
    $shot.BeamTip = 184; $shot.BeamEnd = 208
    Set-Value $designer 'objectPreviewFrame' 0
    Draw-Shot
    $firstColor = $canvas.GetPixel(200, 175)
    Set-Value $designer 'objectPreviewFrame' 4
    Draw-Shot
    if ($firstColor.ToArgb() -eq $canvas.GetPixel(200, 175).ToArgb()) {
        throw 'Solar beam must alternate grenade colors.'
    }
} finally {
    $graphics.Dispose()
    $canvas.Dispose()
    $designer.Dispose()
    $sheet.Dispose()
}
Write-Host 'Original boss simulation tests passed.'
