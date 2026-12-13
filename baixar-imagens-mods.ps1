# Baixa as imagens dos mods do catalogo WFCD para images-mods\<slug>.jpg (96px)
# Uso: powershell -ExecutionPolicy Bypass -File .\baixar-imagens-mods.ps1
$ErrorActionPreference = "Continue"
Set-Location (Split-Path -Path $MyInvocation.MyCommand.Path -Parent)
Add-Type -AssemblyName System.Drawing

function Slug([string]$s) {
    $n = $s.Normalize([Text.NormalizationForm]::FormD)
    $sb = New-Object Text.StringBuilder
    foreach ($c in $n.ToCharArray()) {
        if ([Globalization.CharUnicodeInfo]::GetUnicodeCategory($c) -eq [Globalization.UnicodeCategory]::NonSpacingMark) { continue }
        if ($c -match '[a-z0-9]') { [void]$sb.Append($c) }
        elseif ($c -match '[A-Z]') { [void]$sb.Append($c.ToString().ToLower()) }
    }
    return $sb.ToString()
}

$tmpDir = Join-Path $env:TEMP "wbf_wfcd"
New-Item -ItemType Directory -Force $tmpDir | Out-Null
$modsFile = Join-Path $tmpDir "Mods.json"
& curl.exe -s -o $modsFile "https://raw.githubusercontent.com/WFCD/warframe-items/master/data/json/Mods.json"
$byName = @{}
if (Test-Path $modsFile) {
    foreach ($it in (Get-Content $modsFile -Raw -Encoding UTF8 | ConvertFrom-Json)) {
        if ($it.name -and $it.imageName) { $byName[$it.name.ToLower()] = $it.imageName }
    }
}
Write-Host "Mapa de mods WFCD: $($byName.Count)"

# arcanes entram no mesmo pacote de imagens (mesma chave por nome)
$arcFile = Join-Path $tmpDir "Arcanes.json"
& curl.exe -s -o $arcFile "https://raw.githubusercontent.com/WFCD/warframe-items/master/data/json/Arcanes.json"
if (Test-Path $arcFile) {
    foreach ($it in (Get-Content $arcFile -Raw -Encoding UTF8 | ConvertFrom-Json)) {
        if ($it.name -and $it.imageName) { $byName[$it.name.ToLower()] = $it.imageName }
    }
    Write-Host "Mapa com arcanes: $($byName.Count)"
}

$db = Get-Content ".\builds.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$modNames = @($db.mods | ForEach-Object { $_.name } | Select-Object -Unique) + @($db.arcanes | ForEach-Object { $_.name } | Select-Object -Unique)
Write-Host "Mods no nosso catalogo: $($modNames.Count)"

if (-not (Test-Path ".\images-mods")) { New-Item -ItemType Directory ".\images-mods" | Out-Null }
$jpgCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq "image/jpeg" }
$encParams = New-Object System.Drawing.Imaging.EncoderParameters 1
$encParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]72)

function Try-Download([string]$url, [string]$tmpPng) {
    $code = (& curl.exe -s -L -o $tmpPng -w "%{http_code}" -A "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0 Safari/537.36" $url)
    if ($code.Trim() -ne "200" -or -not (Test-Path $tmpPng)) { return $null }
    $bytes = [IO.File]::ReadAllBytes($tmpPng)
    if ($bytes.Length -lt 300) { return $null }
    $isPng = ($bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50)
    $isJpg = ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xD8)
    if ($isPng -or $isJpg) { return $bytes }
    return $null
}

$ok = 0; $fails = New-Object System.Collections.Generic.List[string]
$tmpPng = Join-Path ".\images-mods" ".dl_tmp.png"
foreach ($modName in $modNames) {
    $slug = Slug $modName
    $destJpg = Join-Path ".\images-mods" "$slug.jpg"
    if (Test-Path $destJpg) { $ok++; continue }
    $candidates = New-Object System.Collections.Generic.List[string]
    $key = $modName.ToLower()
    if ($byName.ContainsKey($key)) { $candidates.Add($byName[$key]) }
    $nospace = $modName -replace '\s',''
    $hyphen = $modName.ToLower() -replace '[^a-z0-9]+','-'
    foreach ($g in @("$nospace.png", "$hyphen.png")) { if (-not $candidates.Contains($g)) { $candidates.Add($g) } }
    $bytes = $null
    foreach ($cand in $candidates) {
        $bytes = Try-Download "https://cdn.warframestat.us/img/$cand" $tmpPng
        if ($bytes -ne $null) { break }
    }
    if ($bytes -eq $null) { $fails.Add("$slug ($modName)"); continue }
    try {
        $ms = New-Object IO.MemoryStream (,$bytes)
        $src = [System.Drawing.Image]::FromStream($ms)
        $size = 96
        $bmp = New-Object System.Drawing.Bitmap $size, $size
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $side = [Math]::Min($src.Width, $src.Height)
        $sx = [int](($src.Width - $src.Height) / 2); if ($sx -lt 0) { $sx = [int](($src.Width - $side) / 2) }
        $sy = [int](($src.Height - $side) / 2)
        $g.DrawImage($src, (New-Object System.Drawing.Rectangle 0,0,$size,$size), (New-Object System.Drawing.Rectangle $sx,$sy,$side,$side), [System.Drawing.GraphicsUnit]::Pixel)
        $g.Dispose()
        $bmp.Save($destJpg, $jpgCodec, $encParams)
        $bmp.Dispose(); $src.Dispose(); $ms.Dispose()
        $ok++
    } catch {
        $fails.Add("$slug ($modName) ERRO $($_.Exception.Message)")
    }
    Start-Sleep -Milliseconds 30
}
Remove-Item $tmpPng -ErrorAction SilentlyContinue
[IO.File]::WriteAllLines((Join-Path (Get-Location) "imagens-mods-faltando.txt"), $fails, (New-Object Text.UTF8Encoding $false))
Write-Host "OK: $ok de $($modNames.Count) FALHAS: $($fails.Count)"
