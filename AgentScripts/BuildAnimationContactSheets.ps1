Add-Type -AssemblyName System.Drawing

$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$auditRoot = Join-Path $root 'Assets\Verification\AnimationQualityAudit\Current'
$outputRoot = Join-Path $auditRoot 'ContactSheets'
[IO.Directory]::CreateDirectory($outputRoot) | Out-Null

$groups = @(
    @{ Category = 'Soldiers'; Folder = 'SoldiersUnity'; Names = @('Idle','Walk','Run','DocumentIdle','DocumentInspect','LookAround') },
    @{ Category = 'SoldierScene'; Folder = 'SoldiersInScene'; Names = @('MillerDocument') },
    @{ Category = 'ProjectNull'; Folder = 'ProjectNull'; Names = @('Idle','Walk','Run','Attack','VentCrawl','Roar','Stagger') }
)

foreach ($group in $groups) {
    $categoryOutput = Join-Path $outputRoot $group.Category
    [IO.Directory]::CreateDirectory($categoryOutput) | Out-Null
    foreach ($name in $group.Names) {
        $paths = @('front','side','rear') | ForEach-Object {
            Join-Path $auditRoot (Join-Path $group.Folder (Join-Path $name ("{0}_{1}.png" -f $name, $_)))
        }
        if (($paths | Where-Object { -not [IO.File]::Exists($_) }).Count -gt 0) { continue }
        $images = $paths | ForEach-Object { [Drawing.Image]::FromFile($_) }
        try {
            $cellWidth = 600
            $cellHeight = 600
            $headerHeight = 72
            $sheet = New-Object Drawing.Bitmap ($cellWidth * 3), ($cellHeight + $headerHeight)
            try {
                $graphics = [Drawing.Graphics]::FromImage($sheet)
                try {
                    $graphics.Clear([Drawing.Color]::FromArgb(12, 15, 20))
                    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                    $font = New-Object Drawing.Font 'Segoe UI', 22, ([Drawing.FontStyle]::Bold)
                    $brush = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(235, 240, 248))
                    try {
                        for ($i = 0; $i -lt 3; $i++) {
                            $graphics.DrawImage($images[$i], $i * $cellWidth, $headerHeight, $cellWidth, $cellHeight)
                            $label = @('FRONT','SIDE','REAR')[$i]
                            $graphics.DrawString(("{0} — {1}" -f $name, $label), $font, $brush, ($i * $cellWidth + 18), 19)
                        }
                    } finally {
                        $brush.Dispose()
                        $font.Dispose()
                    }
                } finally { $graphics.Dispose() }
                $sheet.Save((Join-Path $categoryOutput ("{0}_contact.png" -f $name)), [Drawing.Imaging.ImageFormat]::Png)
            } finally { $sheet.Dispose() }
        } finally {
            $images | ForEach-Object { $_.Dispose() }
        }
    }
}

Write-Output $outputRoot
