$ErrorActionPreference = 'Stop'

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptDir

Add-Type -AssemblyName System.Drawing

function New-PowerIcoFile {
    param(
        [string]$OutputPath,
        [int]$Size = 48
    )

    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)

        $rect = New-Object System.Drawing.RectangleF(1.0, 1.0, ($Size - 2.0), ($Size - 2.0))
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
        $stroke = [Math]::Max(2.5, $rect.Width * 0.088)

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

        $msPng = New-Object System.IO.MemoryStream
        try {
            $bmp.Save($msPng, [System.Drawing.Imaging.ImageFormat]::Png)
            $pngBytes = $msPng.ToArray()
        } finally {
            $msPng.Dispose()
        }

        $fs = [System.IO.File]::Open($OutputPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
        $bw = New-Object System.IO.BinaryWriter($fs)
        try {
            # ICONDIR header (6 bytes)
            $bw.Write([UInt16]0)
            $bw.Write([UInt16]1)
            $bw.Write([UInt16]1)

            # ICONDIRENTRY (16 bytes)
            $dimByte = if ($Size -ge 256) { [byte]0 } else { [byte]$Size }
            $bw.Write($dimByte)
            $bw.Write($dimByte)
            $bw.Write([byte]0)
            $bw.Write([byte]0)
            $bw.Write([UInt16]1)
            $bw.Write([UInt16]32)
            $bw.Write([UInt32]$pngBytes.Length)
            $bw.Write([UInt32]22)

            $bw.Write($pngBytes)
        } finally {
            $bw.Dispose()
            $fs.Dispose()
        }
    } finally {
        $g.Dispose()
        $bmp.Dispose()
    }
}

$icoPath = Join-Path $scriptDir 'app.ico'
New-PowerIcoFile -OutputPath $icoPath -Size 48

$cscPath = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $cscPath)) {
    throw "C# コンパイラが見つかりません: $cscPath"
}

$outExe = Join-Path $scriptDir 'ZeLux.exe'
$srcPath = Join-Path $scriptDir 'Program.cs'

& $cscPath `
    '/nologo' `
    '/target:winexe' `
    '/optimize+' `
    '/utf8output' `
    "/win32icon:$icoPath" `
    "/out:$outExe" `
    '/reference:System.Windows.Forms.dll' `
    '/reference:System.Drawing.dll' `
    '/reference:System.Management.dll' `
    $srcPath

if ($LASTEXITCODE -ne 0) {
    throw "ビルドに失敗しました (終了コード: $LASTEXITCODE)"
}

$info = Get-Item $outExe
Write-Host ("ビルド完了: {0} ({1} bytes)" -f $info.FullName, $info.Length)
