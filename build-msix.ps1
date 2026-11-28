$ErrorActionPreference = 'Stop'

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptDir

# 1. Build ZeLux.exe first using existing build.ps1
$buildScript = Join-Path $scriptDir 'build.ps1'
powershell -ExecutionPolicy Bypass -File $buildScript
if ($LASTEXITCODE -ne 0) {
    throw "ZeLux.exe build failed (exit=$LASTEXITCODE)"
}

# 2. Locate Windows SDK makeappx.exe (x64)
$kitsRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
if (-not (Test-Path $kitsRoot)) {
    throw "Windows Kits 10 bin directory not found: $kitsRoot"
}

$makeAppx = Get-ChildItem -Path $kitsRoot -Filter 'makeappx.exe' -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.DirectoryName -match '\\x64$' } |
    Sort-Object FullName -Descending |
    Select-Object -First 1

if (-not $makeAppx) {
    throw "makeappx.exe (x64) not found under $kitsRoot"
}

Write-Host ("Using makeappx: {0}" -f $makeAppx.FullName)

Add-Type -AssemblyName System.Drawing

function New-ZeLuxLogoPng {
    param(
        [string]$OutputPath,
        [int]$Width,
        [int]$Height,
        [double]$CircleScale = 0.82
    )

    $dir = Split-Path -Parent $OutputPath
    if (-not [string]::IsNullOrEmpty($dir) -and -not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }

    $bmp = New-Object System.Drawing.Bitmap($Width, $Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)

        $diameter = [float]([Math]::Min($Width, $Height) * $CircleScale)
        $x = [float](($Width - $diameter) / 2.0)
        $y = [float](($Height - $diameter) / 2.0)
        $rect = New-Object System.Drawing.RectangleF($x, $y, $diameter, $diameter)

        $topColor = [System.Drawing.Color]::FromArgb(0x00, 0x89, 0x7B)
        $bottomColor = [System.Drawing.Color]::FromArgb(0x0A, 0x4D, 0xA2)
        $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $rect,
            $topColor,
            $bottomColor,
            [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
        try {
            $g.FillEllipse($brush, $rect)
        } finally {
            $brush.Dispose()
        }

        $cx = $rect.X + $rect.Width / 2.0
        $cy = $rect.Y + $rect.Height / 2.0
        $r = $rect.Width * 0.27
        $stroke = [Math]::Max(2.2, $rect.Width * 0.088)

        $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, [float]$stroke)
        try {
            $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
            $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

            $arcRect = New-Object System.Drawing.RectangleF(($cx - $r), ($cy - $r + $r * 0.06), ($r * 2.0), ($r * 2.0))
            $g.DrawArc($pen, $arcRect, [float]-60.0, [float]300.0)

            $lineTop = [float]($cy - $r * 1.08)
            $lineBottom = [float]($cy + $r * 0.05)
            $g.DrawLine($pen, [float]$cx, $lineTop, [float]$cx, $lineBottom)
        } finally {
            $pen.Dispose()
        }

        $bmp.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $g.Dispose()
        $bmp.Dispose()
    }
}

# 3. Prepare clean staging directory
$msixDir = Join-Path $scriptDir 'msix'
$stagingDir = Join-Path $msixDir 'staging'
$assetsDir = Join-Path $stagingDir 'Assets'
$storeAssetsDir = Join-Path $msixDir 'store-assets'

if (Test-Path $stagingDir) {
    Remove-Item -Path $stagingDir -Recurse -Force
}
New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null
New-Item -ItemType Directory -Path $storeAssetsDir -Force | Out-Null

Copy-Item -Path (Join-Path $scriptDir 'ZeLux.exe') -Destination (Join-Path $stagingDir 'ZeLux.exe') -Force
Copy-Item -Path (Join-Path $msixDir 'AppxManifest.xml') -Destination (Join-Path $stagingDir 'AppxManifest.xml') -Force

# 4. Generate MSIX visual assets + Store listing icon
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'StoreLogo.png') -Width 50 -Height 50 -CircleScale 0.90
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'Square44x44Logo.png') -Width 44 -Height 44 -CircleScale 0.90
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'Square44x44Logo.targetsize-48_altform-unplated.png') -Width 48 -Height 48 -CircleScale 0.90
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'Square44x44Logo.targetsize-256_altform-unplated.png') -Width 256 -Height 256 -CircleScale 0.90
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'SmallTile.png') -Width 71 -Height 71 -CircleScale 0.80
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'Square150x150Logo.png') -Width 150 -Height 150 -CircleScale 0.68
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'Wide310x150Logo.png') -Width 310 -Height 150 -CircleScale 0.68
New-ZeLuxLogoPng -OutputPath (Join-Path $assetsDir 'LargeTile.png') -Width 310 -Height 310 -CircleScale 0.62
New-ZeLuxLogoPng -OutputPath (Join-Path $storeAssetsDir 'AppIcon-300x300.png') -Width 300 -Height 300 -CircleScale 0.86

# 5. Pack unsigned MSIX for Microsoft Store submission
$outMsix = Join-Path $scriptDir 'ZeLux_2.0.0.0_x64.msix'
if (Test-Path $outMsix) {
    Remove-Item -Path $outMsix -Force
}

& $makeAppx.FullName pack /o /v /h SHA256 /d $stagingDir /p $outMsix
if ($LASTEXITCODE -ne 0) {
    throw "makeappx.exe pack failed (exit=$LASTEXITCODE)"
}

# Clean up staging directory
if (Test-Path $stagingDir) {
    Remove-Item -Path $stagingDir -Recurse -Force
}

$msixInfo = Get-Item $outMsix
Write-Host ("MSIX built: {0} ({1} bytes)" -f $msixInfo.FullName, $msixInfo.Length)
