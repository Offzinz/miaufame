# Publica a MiauFrame no GitHub:
# - compila o exe, cria o repositorio (se nao existir), faz push do codigo
# - cria a Release com MiauFrame.exe + builds.json
# - gera o manifest.json de auto-update e imprime as URLs pra colar no app (botao engrenagem)
#
# Uso:  powershell -ExecutionPolicy Bypass -File .\publicar-github.ps1
#       powershell -ExecutionPolicy Bypass -File .\publicar-github.ps1 -Private
param([string]$RepoName = "miaufame", [switch]$Private)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $MyInvocation.MyCommand.Path)

function Refresh-Path {
    $env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")
}
function Ensure-Cmd([string]$Name, [string]$WingetId) {
    if (Get-Command $Name -ErrorAction SilentlyContinue) { return }
    Write-Host "Instalando $Name via winget..."
    winget install --id $WingetId -e --accept-package-agreements --accept-source-agreements | Out-Null
    Refresh-Path
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) { throw "Nao consegui instalar $Name. Instale manualmente e rode de novo." }
}

Ensure-Cmd "git" "Git.Git"
Ensure-Cmd "gh" "GitHub.cli"

# Login (abre o navegador na primeira vez)
gh auth status 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Fazendo login no GitHub (siga o fluxo no navegador)..."
    gh auth login --web --git-protocol https
}
$owner = (gh api user --jq .login).Trim()
if (-not $owner) { throw "Nao consegui obter seu usuario do GitHub." }
Write-Host "Usuario: $owner"

# Imagens dos itens (se ainda nao houver, baixa do catalogo WFCD)
$imgCount = (Get-ChildItem ".\images\*.jpg" -ErrorAction SilentlyContinue | Measure-Object).Count
if ($imgCount -lt 100) {
    Write-Host "Baixando imagens dos itens (primeira vez)..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File ".\baixar-imagens.ps1"
}

# Compila o exe
Write-Host "Compilando o app..."
& powershell -NoProfile -ExecutionPolicy Bypass -File ".\build.ps1"
if (-not (Test-Path ".\MiauFrame.exe")) { throw "build.ps1 nao gerou o exe." }

# Versao atual do fonte
$src = Get-Content ".\DataStore.cs" -Raw
$m = [regex]::Match($src, 'CurrentVersion\s*=\s*"([^"]+)"')
$ver = $m.Groups[1].Value
if (-not $ver) { $ver = "1.0.0" }
$tag = "v$ver"
$repoFull = "$owner/$RepoName"

# Repo local
if (-not (Test-Path ".git")) { git init -b main | Out-Null }
if (-not (git config user.name)) { git config user.name $owner }
if (-not (git config user.email)) { git config user.email "$owner@users.noreply.github.com" }
git add -A
$pendente = git status --porcelain
if ($pendente) { git commit -m "MiauFrame $tag - grade de builds + auto-update" | Out-Null }
$branch = (git branch --show-current).Trim()
if (-not $branch) { $branch = "main" }

# Repo remoto
$oldPref = $ErrorActionPreference; $ErrorActionPreference = "Continue"
gh repo view $repoFull 2>$null | Out-Null
$repoExists = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = $oldPref
$visibilidade = "--public"; if ($Private) { $visibilidade = "--private" }
if (-not $repoExists) {
    Write-Host "Criando repositorio $repoFull ..."
    gh repo create $repoFull $visibilidade | Out-Null
}
$hasOrigin = $false
try { git remote get-url origin 2>$null | Out-Null; $hasOrigin = ($LASTEXITCODE -eq 0) } catch { }
if (-not $hasOrigin) { git remote add origin "https://github.com/$repoFull.git" }
git push -u origin $branch | Out-Null
Write-Host "Codigo publicado: https://github.com/$repoFull"

# Release com exe + builds.json (para update de dados sem recompilar)
$oldPref = $ErrorActionPreference; $ErrorActionPreference = "Continue"
gh release view $tag --repo $repoFull 2>$null | Out-Null
$releaseExists = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = $oldPref
# Notas da release: secao do CHANGELOG desta versao (fallback generico)
$secLines = New-Object System.Collections.Generic.List[string]
$inSec = $false
foreach ($line in (Get-Content .\CHANGELOG.md -Encoding UTF8)) {
    if ($line -match "^## v$([regex]::Escape($ver))(\s|$)") { $inSec = $true; continue }
    if ($inSec -and $line -match "^## ") { break }
    if ($inSec) { $secLines.Add($line) }
}
$notesBody = New-Object System.Collections.Generic.List[string]
$notesBody.Add("## MiauFrame $tag"); $notesBody.Add("")
if ($secLines.Count -gt 0) { foreach ($l in $secLines) { $notesBody.Add($l) } }
else { $notesBody.Add("Grade de builds para Warframe: mods, variacoes, farm e como usar. Exe portatil, sem instalacao. O builds.json desta release atualiza o meta sem trocar o exe.") }
$notesBody.Add(""); $notesBody.Add("---")
$notesBody.Add("**Download:** MiauFrame.exe (portatil, sem instalacao) + builds.json")
$notesBody.Add("**Atualizacao automatica:** dentro do app, botao Atualizar (dados do jogo / nova versao).")
$notesFile = Join-Path $env:TEMP "miaufame-notes-$ver.md"
[IO.File]::WriteAllLines($notesFile, $notesBody, (New-Object Text.UTF8Encoding $false))

if (-not $releaseExists) {
    Write-Host "Criando Release $tag ..."
    gh release create $tag ".\MiauFrame.exe" ".\builds.json" --repo $repoFull --target $branch --title "MiauFrame $tag" --notes-file $notesFile | Out-Null
} else {
    Write-Host "Release $tag ja existe; enviando os arquivos novos..."
    gh release upload $tag ".\MiauFrame.exe" ".\builds.json" --repo $repoFull --clobber | Out-Null
    gh release edit $tag --repo $repoFull --notes-file $notesFile | Out-Null
}

# Manifest de auto-update
$sha = (Get-FileHash ".\MiauFrame.exe" -Algorithm SHA256).Hash.ToLower()
$manifest = [ordered]@{
    version     = $ver
    downloadUrl = "https://github.com/$repoFull/releases/download/$tag/MiauFrame.exe"
    sha256      = $sha
    dataUrl     = "https://raw.githubusercontent.com/$repoFull/$branch/builds.json"
    notes       = "MiauFrame $tag"
}
$manifestJson = $manifest | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path (Get-Location) "manifest.json"), $manifestJson, (New-Object Text.UTF8Encoding $false))
git add manifest.json builds.json
$pendente2 = git status --porcelain
if ($pendente2) { git commit -m "chore: manifest/dados $tag" | Out-Null; git push origin $branch | Out-Null }

Write-Host ""
Write-Host "================================================================"
Write-Host "PRONTO! Repo:    https://github.com/$repoFull"
Write-Host "Release:         https://github.com/$repoFull/releases/tag/$tag"
Write-Host ""
Write-Host "Cole estas URLs no app (botao engrenagem):"
Write-Host "  App (manifest): https://raw.githubusercontent.com/$repoFull/$branch/manifest.json"
Write-Host "  Dados (builds): https://raw.githubusercontent.com/$repoFull/$branch/builds.json"
Write-Host "================================================================"
