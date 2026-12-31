param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$preview = $assembly.GetType('MasaoPlus.ObjectMessagePreview')
$overlayType = $assembly.GetType('MasaoPlus.ObjectMessageOverlay')
$paramType = $assembly.GetType('MasaoPlus.ConfigParam')
$chipsType = $assembly.GetType('MasaoPlus.ChipsData')
$chipType = $assembly.GetType('MasaoPlus.ChipData')
$flags = [Reflection.BindingFlags]'Static,Instance,NonPublic'
$worldKind = $preview.GetMethod('GetWorldMessageKind', $flags)
$getKind = $preview.GetMethod('GetMessageKind', $flags)
$canPreview = $preview.GetMethod('CanPreview', $flags)
if ($worldKind.Invoke($null, @('B')) -ne 10 -or $worldKind.Invoke($null, @('C')) -ne 11 -or
    $worldKind.Invoke($null, @('D')) -ne 5 -or $worldKind.Invoke($null, @('E')) -ne 12 -or
    $worldKind.Invoke($null, @('A')) -ne 0) {
    throw 'World map message detection is incorrect.'
}
foreach ($test in @(
    @('+', '43', $null, $null, 1),
    @($null, '45', $null, $null, 2),
    @('*', '42', $null, $null, 3),
    @('/', '47', $null, $null, 4),
    @('U', '85', 'Fire1', '44', 5),
    @($null, '1044', $null, $null, 5),
    @('U', '85', 'Fire1', '262', 6),
    @($null, '1262', $null, $null, 6),
    @('U', '85', 'Fire1', '45', 7),
    @($null, '1046', $null, $null, 8),
    @('U', '85', 'Fire1', '90', 9),
    @('U', '85', 'Fire1', '254', 13),
    @('U', '85', 'Fire1', '255', 14),
    @($null, '1254', $null, $null, 13),
    @($null, '1255', $null, $null, 14),
    @('B', '66', $null, '44', 0)
)) {
    $chips = [Activator]::CreateInstance($chipsType)
    $chips.character = $test[0]; $chips.code = $test[1]; $chips.relation = $test[2]
    $chip = [Activator]::CreateInstance($chipType)
    $chip.value = $test[3]
    if ($getKind.Invoke($null, @($chips, $chip)) -ne $test[4]) { throw 'Incorrect message chip kind.' }
}
function New-Parameters($pairs) {
    $result = [Array]::CreateInstance($paramType, $pairs.Count)
    for ($i = 0; $i -lt $pairs.Count; $i++) {
        $p = [Activator]::CreateInstance($paramType)
        $p.Name = $pairs[$i][0]
        $p.Value = $pairs[$i][1]
        $result.SetValue($p, $i)
    }
    return , $result
}
function New-Overlay($values, $kind, $legacy, $map) {
    return [Activator]::CreateInstance($overlayType, [Reflection.BindingFlags]'Instance,NonPublic',
        $null, [object[]]@($values, $kind, $legacy, $map), $null)
}
function Field($instance, $name) {
    return $overlayType.GetField($name, $flags).GetValue($instance)
}
$size = $overlayType.GetMethod('GetSize', $flags)
$draw = $overlayType.GetMethod('Draw', $flags)
$arrowVisible = $overlayType.GetProperty('ArrowVisible', $flags)
$isArrowVisible = $overlayType.GetMethod('IsArrowVisible', $flags)
foreach ($key in 1, 2) {
    $prefix = "serifu_key${key}_on"
    $values = New-Parameters @(
        @("${prefix}_name", "Person$key"), @($prefix, "Initial`r`n0`r`nLast"),
        @("$prefix-4", 'Question'), @("$prefix-5", 'Yes'), @("$prefix-6", 'No'),
        @("$prefix-7", 'Missing'), @("$prefix-8", "Success`r`n0`r`nDone")
    )
    $kind = 12 + $key
    if (!$canPreview.Invoke($null, @($values, $kind))) { throw "KEY$key person cannot be previewed." }
    $overlay = New-Overlay $values $kind $false $false
    if ($overlayType.GetProperty('PageCount', $flags).GetValue($overlay) -ne 4 -or
        (Field $overlay 'name') -ne "Person$key" -or
        (Field $overlay 'lines').Count -ne 2 -or (Field $overlay 'closedLines').Count -ne 2 -or
        (Field $overlay 'messages')[3] -ne 'Missing') {
        throw "KEY$key person dialogue pages are incorrect."
    }
    foreach ($page in 0..3) {
        $dimensions = $size.Invoke($overlay, @($page))
        $image = [Drawing.Bitmap]::new($dimensions.Width, $dimensions.Height)
        $graphics = [Drawing.Graphics]::FromImage($image)
        try { [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::Empty, [single]1, $page, $null)) }
        finally { $graphics.Dispose(); $image.Dispose() }
    }
}
foreach ($interval in 10, 70, 300) {
    foreach ($frame in 0..6) {
        if ($isArrowVisible.Invoke($null, @([long]($frame * $interval), $interval)) -ne ($frame -lt 4)) {
            throw "Incorrect arrow blink at interval $interval, frame $frame."
        }
    }
    if (!$isArrowVisible.Invoke($null, @([long]2000, $interval))) {
        throw "Arrow blink did not reset when the page changed at interval $interval."
    }
}
$shortValues = New-Parameters @(
    @('hitokoto1_name', 'Name'),
    @('hitokoto1', "First`r`n0hidden`r`nThird`r`nIgnored"),
    @('message_back_@', '10,20,30'),
    @('message_border_@', '70,80,90'),
    @('message_name_@', '40,50,60')
)
if (!$canPreview.Invoke($null, @($shortValues, 1)) -or $canPreview.Invoke($null, @($shortValues, 2))) {
    throw 'Message parameter validation is incorrect.'
}
foreach ($legacy in $false, $true) {
    $overlay = New-Overlay $shortValues 1 $legacy $false
    $lines = Field $overlay 'lines'
    if ($lines.Count -ne 2 -or $lines[0] -ne 'First' -or $lines[1] -ne 'Third' -or
        $size.Invoke($overlay, @(0)) -ne [Drawing.Size]::new(224, 58)) {
        throw 'Short message lines or dimensions are incorrect.'
    }
    $bitmap = [Drawing.Bitmap]::new(240, 80)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try {
        [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::new(0, 0), [single]1, 0, $null))
        $expectedBack = if ($legacy) { [Drawing.Color]::Black } else { [Drawing.Color]::FromArgb(10, 20, 30) }
        $expectedBorder = if ($legacy) { [Drawing.Color]::White } else { [Drawing.Color]::FromArgb(70, 80, 90) }
        if ($bitmap.GetPixel(0, 0).ToArgb() -ne $expectedBorder.ToArgb() -or
            $bitmap.GetPixel(3, 3).ToArgb() -ne $expectedBack.ToArgb()) {
            throw 'Message window colors are incorrect.'
        }
    } finally { $graphics.Dispose(); $bitmap.Dispose() }
}
$shopValues = New-Parameters @(
    @('shop_name', 'Shop'), @('serifu5', "Welcome`r`n0`r`nHello"), @('serifu8', 'Closed'),
    @('shop_serifu1', 'Select'), @('shop_serifu2', '?'),
    @('shop_serifu3', 'Yes'), @('shop_serifu4', 'No'),
    @('shop_serifu5', ' bought'), @('shop_serifu6', 'Not enough'),
    @('shop_item_name1', 'Potion'), @('shop_item_teika1', '200'),
    @('shop_item_name2', 'Hidden'), @('shop_item_teika2', '0')
)
foreach ($map in $false, $true) {
    $overlay = New-Overlay $shopValues 5 $false $map
    $count = $overlayType.GetProperty('PageCount', $flags).GetValue($overlay)
    if ($count -ne $(if ($map) { 6 } else { 5 })) { throw 'Incorrect shop page count.' }
    if ((Field $overlay 'items').Count -ne 1 -or (Field $overlay 'messages').Count -ne 6) {
        throw 'Shop messages or item filtering are incorrect.'
    }
    $expectedWidth = if ($map) { 216 } else { 224 }
    if ($size.Invoke($overlay, @(0)).Width -ne $expectedWidth -or
        $size.Invoke($overlay, @(1)) -ne $(if ($map) { [Drawing.Size]::new(360, 96) } else { [Drawing.Size]::new(184, 44) }) -or
        $size.Invoke($overlay, @(2)) -ne $(if ($map) { [Drawing.Size]::new(432, 184) } else { [Drawing.Size]::new(236, 76) })) {
        throw 'Shop window dimensions are incorrect.'
    }
    $bitmap = [Drawing.Bitmap]::new(450, 300)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try {
        for ($page = 0; $page -lt $count; $page++) {
            $graphics.Clear([Drawing.Color]::Magenta)
            [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::new(0, 0), [single]1, $page, $null))
            $frameX = if ($map -and $page -in 2, 3, 4) { 72 } else { 0 }
            if ($bitmap.GetPixel($frameX, 0).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                throw "Shop page $page did not render."
            }
        }
    } finally { $graphics.Dispose(); $bitmap.Dispose() }
}
$grenadeValues = New-Parameters @(
    @('serifu_grenade_shop_name', 'Seller'), @('serifu_grenade_shop', "First`r`nSecond`r`n0"),
    @('serifu_grenade_shop-4', 'Quantity'), @('serifu_grenade_shop-5', 'Insufficient'),
    @('serifu_grenade_shop-6', 'Acquired')
)
if (!$canPreview.Invoke($null, @($grenadeValues, 6))) { throw 'Grenade seller parameters were not recognized.' }
$overlay = New-Overlay $grenadeValues 6 $false $false
if ($overlayType.GetProperty('PageCount', $flags).GetValue($overlay) -ne 4 -or
    (Field $overlay 'name') -ne 'Seller' -or
    (Field $overlay 'lines').Count -ne 2 -or
    (Field $overlay 'messages')[1] -ne 'Insufficient' -or
    $size.Invoke($overlay, @(0)) -ne [Drawing.Size]::new(272, 72) -or
    $size.Invoke($overlay, @(1)) -ne [Drawing.Size]::new(144, 170)) {
    throw 'Grenade seller text or window geometry is incorrect.'
}
$bitmap = [Drawing.Bitmap]::new(280, 180)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
try {
    for ($page = 0; $page -lt 4; $page++) {
        $graphics.Clear([Drawing.Color]::Magenta)
        [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::new(0, 0), [single]1, $page, $null))
        if ($bitmap.GetPixel(0, 0).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
            throw "Grenade seller page $page did not render."
        }
    }
} finally { $graphics.Dispose(); $bitmap.Dispose() }
$giftValues = New-Parameters @(
    @('mes1_name', 'Giver 1'), @('mes2_name', 'Giver 2'),
    @('serifu1', "Before 1`r`n0"), @('serifu2', 'After 1'),
    @('serifu3', 'Before 2'), @('serifu4', 'After 2'),
    @('shop_serifu1', 'Choose'), @('shop_serifu5', ' received'),
    @('shop_item_name1', 'Grenade'), @('shop_item_name2', 'Jet'),
    @('shop_item_name3', 'Drill'), @('shop_item_name4', 'Helmet')
)
$guideValues = New-Parameters @(
    @('setumei_name', 'Guide'), @('serifu9', 'Welcome'),
    @('setumei_menu1', 'Ask'), @('setumei_menu2', 'Fire'),
    @('setumei_menu3', 'Barrier'), @('setumei_menu4', 'Jet'),
    @('serifu10', 'Fire explanation'), @('serifu11', 'Barrier explanation'),
    @('serifu12', 'Jet explanation')
)
if (!$canPreview.Invoke($null, @($guideValues, 12)) -or $canPreview.Invoke($null, @($giftValues, 12))) {
    throw 'Guide parameter validation is incorrect.'
}
$portrait = [Drawing.Bitmap]::new(320, 800)
$portraitGraphics = [Drawing.Graphics]::FromImage($portrait)
try {
    foreach ($case in @(
        @{ Kind = 10; X = 0; Color = [Drawing.Color]::Red; Name = 'Giver 1'; Lines = @('Before 1', 'After 1') },
        @{ Kind = 11; X = 64; Color = [Drawing.Color]::Blue; Name = 'Giver 2'; Lines = @('Before 2', 'After 2') },
        @{ Kind = 5; X = 128; Color = [Drawing.Color]::Lime; Name = 'Shop' }
    )) {
        $brush = [Drawing.SolidBrush]::new($case.Color)
        try { $portraitGraphics.FillRectangle($brush, $case.X, 736, 64, 64) }
        finally { $brush.Dispose() }
        $portraitGraphics.FillRectangle([Drawing.Brushes]::Yellow, $case.X + 32, 736, 32, 32)
        $portraitGraphics.FillRectangle([Drawing.Brushes]::Cyan, $case.X, 768, 32, 32)
        $portraitGraphics.FillRectangle([Drawing.Brushes]::Orange, $case.X + 32, 768, 32, 32)
    }
    foreach ($legacy in $false, $true) {
        foreach ($case in @(
            @{ Kind = 10; Color = [Drawing.Color]::Red; Name = 'Giver 1'; Lines = @('Before 1', 'After 1') },
            @{ Kind = 11; Color = [Drawing.Color]::Blue; Name = 'Giver 2'; Lines = @('Before 2', 'After 2') },
            @{ Kind = 5; Color = [Drawing.Color]::Lime; Name = 'Shop' }
        )) {
            if ($case.Kind -eq 5) { $values = $shopValues } else { $values = $giftValues }
            if (!$canPreview.Invoke($null, @($values, $case.Kind))) { throw 'World message parameters were not recognized.' }
            $overlay = New-Overlay $values $case.Kind $legacy $true
            if ((Field $overlay 'name') -ne $case.Name) { throw 'World message name is incorrect.' }
            if ($case.Kind -ne 5 -and (
                $overlayType.GetProperty('PageCount', $flags).GetValue($overlay) -ne 2 -or
                @((Field $overlay 'lines'))[0] -ne $case.Lines[0] -or
                @((Field $overlay 'closedLines'))[0] -ne $case.Lines[1])) {
                throw 'World message pages are incorrect.'
            }
            $canvas = [Drawing.Bitmap]::new(450, 300)
            $canvasGraphics = [Drawing.Graphics]::FromImage($canvas)
            try {
                $count = $overlayType.GetProperty('PageCount', $flags).GetValue($overlay)
                for ($page = 0; $page -lt $count; $page++) {
                    $canvasGraphics.Clear([Drawing.Color]::Magenta)
                    [void]$draw.Invoke($overlay, @($canvasGraphics, [Drawing.PointF]::new(0, 0), [single]1, $page, $portrait))
                    $portraitWidth = if ($case.Kind -eq 5) { 216 } else { 272 }
                    $faceX = if ($case.Kind -eq 5 -and $page -in 2, 3, 4) { 72 } else { 0 }
                    $windowX = if ($case.Kind -eq 5 -and $page -eq 1) { 176 } else { 0 }
                    $menuY = if ($legacy) { 34 } else { 24 }
                    $resultY = if ($legacy) { 198 } else { 188 }
                    $windowY = if ($case.Kind -eq 5 -and $page -eq 1) { $menuY } else { 108 }
                    $imageX = $faceX + ($portraitWidth - 64) / 2
                    if ($canvas.GetPixel($imageX + 16, 32).ToArgb() -ne $case.Color.ToArgb() -or
                        $canvas.GetPixel($imageX + 48, 32).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb() -or
                        $canvas.GetPixel($imageX + 16, 64).ToArgb() -ne [Drawing.Color]::Cyan.ToArgb() -or
                        $canvas.GetPixel($imageX + 48, 64).ToArgb() -ne [Drawing.Color]::Orange.ToArgb() -or
                        $canvas.GetPixel($faceX, 0).ToArgb() -ne [Drawing.Color]::White.ToArgb() -or
                        $canvas.GetPixel($windowX, $windowY).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                        throw "World message portrait or layout is incorrect for kind $($case.Kind), page $page."
                    }
                    if ($case.Kind -eq 5 -and $page -in 2, 3, 4 -and
                        $canvas.GetPixel(248, $menuY).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                        throw "World shop menu was not retained on page $page."
                    }
                    if ($case.Kind -eq 5 -and $page -in 3, 4 -and
                        $canvas.GetPixel(0, $resultY).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                        throw "World shop result was not shown on page $page."
                    }
                }
                $canvasGraphics.Clear([Drawing.Color]::Magenta)
                [void]$draw.Invoke($overlay, @($canvasGraphics, [Drawing.PointF]::new(8, 8), [single]0.5, 0, $portrait))
                $imageX = if ($case.Kind -eq 5) { 76 } else { 104 }
                if ($canvas.GetPixel(8 + ($imageX + 16) / 2, 24).ToArgb() -ne $case.Color.ToArgb() -or
                    $canvas.GetPixel(8, 62).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                    throw "Scaled world message layout is incorrect for kind $($case.Kind)."
                }
            } finally { $canvasGraphics.Dispose(); $canvas.Dispose() }
        }
        $portraitGraphics.FillRectangle([Drawing.Brushes]::Purple, 192, 736, 64, 64)
        $portraitGraphics.FillRectangle([Drawing.Brushes]::Yellow, 0, 640, 32, 32)
        $guide = New-Overlay $guideValues 12 $legacy $true
        $guideLines = Field $guide 'guideLines'
        $guideMenu = Field $guide 'guideMenu'
        if ($overlayType.GetProperty('PageCount', $flags).GetValue($guide) -ne 5 -or
            (Field $guide 'name') -ne 'Guide' -or
            $guideLines[0][0] -ne 'Welcome' -or $guideLines[1][0] -ne 'Fire explanation' -or
            $guideLines[2][0] -ne 'Barrier explanation' -or $guideLines[3][0] -ne 'Jet explanation' -or
            $guideMenu[0] -ne 'Ask' -or $guideMenu[3] -ne 'Jet') {
            throw 'Guide messages or menu are incorrect.'
        }
        $canvas = [Drawing.Bitmap]::new(360, 300)
        $canvasGraphics = [Drawing.Graphics]::FromImage($canvas)
        try {
            for ($page = 0; $page -lt 5; $page++) {
                $canvasGraphics.Clear([Drawing.Color]::Magenta)
                [void]$draw.Invoke($guide, @($canvasGraphics, [Drawing.PointF]::Empty, [single]1, $page, $portrait))
                if ($canvas.GetPixel(120, 32).ToArgb() -ne [Drawing.Color]::Purple.ToArgb() -or
                    $canvas.GetPixel(0, 108).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                    throw "Guide portrait or dialogue did not render on page $page."
                }
                if ($page -ge 2) {
                    $responseY = if ($legacy) { 149 } else { 139 }
                    if ($canvas.GetPixel(80, $responseY).ToArgb() -ne [Drawing.Color]::White.ToArgb() -or
                        $canvas.GetPixel(8, 152 + ($page - 2) * 14).ToArgb() -ne [Drawing.Color]::Yellow.ToArgb() -or
                        $size.Invoke($guide, @($page)).Width -ne 352) {
                        throw "Guide response or selection is incorrect on page $page."
                    }
                }
            }
        } finally { $canvasGraphics.Dispose(); $canvas.Dispose() }
    }
} finally { $portraitGraphics.Dispose(); $portrait.Dispose() }
$arrows = [Drawing.Bitmap]::new(320, 800)
$arrowGraphics = [Drawing.Graphics]::FromImage($arrows)
$arrowGraphics.FillRectangle([Drawing.Brushes]::Red, 0, 640, 32, 32)
$arrowGraphics.FillRectangle([Drawing.Brushes]::Lime, 32, 640, 32, 32)
$arrowGraphics.Dispose()
try {
    foreach ($legacy in $false, $true) {
        foreach ($case in @(
            @{ Values = $giftValues; Kind = 10; Map = $true; Page = 0; ActiveX = 131; ActiveY = 150; Color = [Drawing.Color]::Lime },
            @{ Values = $giftValues; Kind = 7; Map = $false; Page = 1; ActiveX = 8; ActiveY = 44; Color = [Drawing.Color]::Red },
            @{ Values = $guideValues; Kind = 12; Map = $true; Page = 1; ActiveX = 8; ActiveY = 152; Color = [Drawing.Color]::Red },
            @{ Values = $guideValues; Kind = 12; Map = $true; Page = 2; ActiveX = 211; ActiveY = $(if ($legacy) { 191 } else { 181 }); Color = [Drawing.Color]::Lime; InactiveX = 8; InactiveY = 152 },
            @{ Values = $shopValues; Kind = 5; Map = $true; Page = 1; ActiveX = 184; ActiveY = $(if ($legacy) { 60 } else { 50 }); Color = [Drawing.Color]::Red },
            @{ Values = $shopValues; Kind = 5; Map = $true; Page = 2; ActiveX = 8; ActiveY = 152; Color = [Drawing.Color]::Red; InactiveX = 256; InactiveY = $(if ($legacy) { 60 } else { 50 }) },
            @{ Values = $shopValues; Kind = 5; Map = $true; Page = 3; ActiveX = 113; ActiveY = $(if ($legacy) { 222 } else { 212 }); Color = [Drawing.Color]::Lime; InactiveX = 8; InactiveY = 152 }
        )) {
            $overlay = New-Overlay $case.Values $case.Kind $legacy $case.Map
            $canvas = [Drawing.Bitmap]::new(450, 300)
            $graphics = [Drawing.Graphics]::FromImage($canvas)
            try {
                foreach ($visible in $true, $false) {
                    $arrowVisible.SetValue($overlay, $visible)
                    $graphics.Clear([Drawing.Color]::Magenta)
                    [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::Empty, [single]1, $case.Page, $arrows))
                    $pixel = $canvas.GetPixel($case.ActiveX, $case.ActiveY).ToArgb()
                    if (($pixel -eq $case.Color.ToArgb()) -ne $visible) {
                        throw "Active arrow blink failed for kind $($case.Kind), page $($case.Page), legacy=$legacy."
                    }
                    if ($case.ContainsKey('InactiveX') -and
                        $canvas.GetPixel($case.InactiveX, $case.InactiveY).ToArgb() -ne [Drawing.Color]::Red.ToArgb()) {
                        throw "Inactive arrow did not remain visible for kind $($case.Kind), page $($case.Page)."
                    }
                }
            } finally { $graphics.Dispose(); $canvas.Dispose() }
        }
    }
} finally { $arrows.Dispose() }
foreach ($case in @(
    @{ Kind = 7; Name = 'Giver 1'; First = 'Before 1'; After = 'After 1'; Items = @('Helmet', 'Drill') },
    @{ Kind = 8; Name = 'Giver 2'; First = 'Before 2'; After = 'After 2'; Items = @('Grenade', 'Jet') }
)) {
    if (!$canPreview.Invoke($null, @($giftValues, $case.Kind))) { throw 'Item giver parameters were not recognized.' }
    $overlay = New-Overlay $giftValues $case.Kind $false $false
    $items = Field $overlay 'giftItems'
    if ($overlayType.GetProperty('PageCount', $flags).GetValue($overlay) -ne 5 -or
        (Field $overlay 'name') -ne $case.Name -or @((Field $overlay 'lines'))[0] -ne $case.First -or
        @((Field $overlay 'closedLines'))[0] -ne $case.After -or
        $items[0] -ne $case.Items[0] -or $items[1] -ne $case.Items[1] -or
        $size.Invoke($overlay, @(1)) -ne [Drawing.Size]::new(160, 76)) {
        throw "Item giver $($case.Kind) text or geometry is incorrect."
    }
    $bitmap = [Drawing.Bitmap]::new(280, 110)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try {
        for ($page = 0; $page -lt 5; $page++) {
            $graphics.Clear([Drawing.Color]::Magenta)
            [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::new(0, 0), [single]1, $page, $null))
            if ($bitmap.GetPixel(0, 0).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
                throw "Item giver $($case.Kind) page $page did not render."
            }
        }
    } finally { $graphics.Dispose(); $bitmap.Dispose() }
}
$selectorValues = New-Parameters @(
    @('fs_name', 'Selector'), @('serifu7', 'Choose a fireball'),
    @('fs_serifu1', 'Which one?'), @('fs_serifu2', ' equipped'),
    @('fs_item_name1', 'Bounce'), @('fs_item_name2', 'Straight'), @('fs_item_name3', 'Double')
)
if (!$canPreview.Invoke($null, @($selectorValues, 9))) { throw 'Fireball selector parameters were not recognized.' }
$overlay = New-Overlay $selectorValues 9 $false $false
if ($overlayType.GetProperty('PageCount', $flags).GetValue($overlay) -ne 5 -or
    (Field $overlay 'name') -ne 'Selector' -or
    @((Field $overlay 'giftItems'))[2] -ne 'Double' -or
    (Field $overlay 'messages')[4] -ne ' equipped' -or
    $size.Invoke($overlay, @(1)) -ne [Drawing.Size]::new(240, 90) -or
    $size.Invoke($overlay, @(4)) -ne [Drawing.Size]::new(236, 40)) {
    throw 'Fireball selector text or geometry is incorrect.'
}
$bitmap = [Drawing.Bitmap]::new(280, 110)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
try {
    for ($page = 0; $page -lt 5; $page++) {
        $graphics.Clear([Drawing.Color]::Magenta)
        [void]$draw.Invoke($overlay, @($graphics, [Drawing.PointF]::new(0, 0), [single]1, $page, $null))
        if ($bitmap.GetPixel(0, 0).ToArgb() -ne [Drawing.Color]::White.ToArgb()) {
            throw "Fireball selector page $page did not render."
        }
    }
} finally { $graphics.Dispose(); $bitmap.Dispose() }
Write-Host 'Object message overlay tests passed.'
