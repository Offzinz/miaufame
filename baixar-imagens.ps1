# Baixa as imagens dos itens do catalogo WFCD (warframe-items) para images\<slug>.jpg
# Fonte: https://github.com/WFCD/warframe-items (dados do PublicExport do jogo) via CDN warframestat.us
# Uso: powershell -ExecutionPolicy Bypass -File .\baixar-imagens.ps1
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

# 1) JSONs do WFCD (nome -> imageName)
$tmpDir = Join-Path $env:TEMP "wbf_wfcd"
New-Item -ItemType Directory -Force $tmpDir | Out-Null
$byName = @{}
foreach ($f in @("Warframes","Primary","Secondary","Melee")) {
    $file = Join-Path $tmpDir "$f.json"
    & curl.exe -s -o $file "https://raw.githubusercontent.com/WFCD/warframe-items/master/data/json/$f.json"
    if (-not (Test-Path $file)) { Write-Host "FALHA ao baixar $f.json"; continue }
    $data = Get-Content $file -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($it in $data) {
        if ($it.name -and $it.imageName) { $byName[$it.name.ToLower()] = $it.imageName }
    }
    Write-Host "$f`: $($data.Count) itens"
}
Write-Host "Mapa nome->imagem: $($byName.Count)"

# 2) itens do nosso builds.json
$db = Get-Content ".\builds.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$items = @{}
foreach ($b in $db.builds) { if (-not $items.ContainsKey($b.item)) { $items[$b.item] = $b.category } }
Write-Host "Itens unicos: $($items.Count)"

if (-not (Test-Path ".\images")) { New-Item -ItemType Directory ".\images" | Out-Null }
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
$done = 0; $tmpPng = Join-Path ".\images" ".dl_tmp.png"
foreach ($item in @($items.Keys | Sort-Object)) {
    $done++
    if ($done % 100 -eq 0) { Write-Host "... $done/$($items.Count) ($ok ok)" }
    $slug = Slug $item
    $destJpg = Join-Path ".\images" "$slug.jpg"
    if (Test-Path $destJpg) { $ok++; continue }

    $candidates = New-Object System.Collections.Generic.List[string]
    $key = $item.ToLower()
    if ($byName.ContainsKey($key)) { $candidates.Add($byName[$key]) }
    $nospace = $item -replace '\s','' -replace ' \(Weapon\)$',''
    $hyphen = $item.ToLower() -replace '[^a-z0-9]+','-'
    foreach ($g in @("$nospace.png", "$hyphen.png", "${nospace}Prime.png")) { if (-not $candidates.Contains($g)) { $candidates.Add($g) } }

    $bytes = $null
    foreach ($cand in $candidates) {
        $bytes = Try-Download "https://cdn.warframestat.us/img/$cand" $tmpPng
        if ($bytes -ne $null) { break }
    }
    if ($bytes -eq $null) { $fails.Add("$slug ($item)"); continue }
    try {
        $ms = New-Object IO.MemoryStream (,$bytes)
        $src = [System.Drawing.Image]::FromStream($ms)
        $size = 96
        $bmp = New-Object System.Drawing.Bitmap $size, $size
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $side = [Math]::Min($src.Width, $src.Height)
        $sx = [int](($src.Width - $side) / 2); $sy = [int](($src.Height - $side) / 2)
        $g.DrawImage($src, (New-Object System.Drawing.Rectangle 0,0,$size,$size), (New-Object System.Drawing.Rectangle $sx,$sy,$side,$side), [System.Drawing.GraphicsUnit]::Pixel)
        $g.Dispose()
        $bmp.Save($destJpg, $jpgCodec, $encParams)
        $bmp.Dispose(); $src.Dispose(); $ms.Dispose()
        $ok++
    } catch {
        $fails.Add("$slug ($item) ERRO $($_.Exception.Message)")
    }
    Start-Sleep -Milliseconds 30
}
Remove-Item $tmpPng -ErrorAction SilentlyContinue
[IO.File]::WriteAllLines((Join-Path (Get-Location) "imagens-faltando.txt"), $fails, (New-Object Text.UTF8Encoding $false))
Write-Host "OK: $ok de $($items.Count)  FALHAS: $($fails.Count) (ver imagens-faltando.txt)"
