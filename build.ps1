# Compila o MiauFrame.exe (usa o csc do .NET Framework que já vem no Windows, sem instalar nada)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$out = Join-Path $here "MiauFrame.exe"

# builds.json vai embutido no exe (recurso) E também viaja solto no zip portátil
# -> assim dá pra atualizar o meta do jogo só trocando o builds.json, sem recompilar.
# usa caminhos relativos (a pasta do projeto pode ter acento/espaço no nome)
Push-Location $here
try {
  # imagens dos itens (baixar-imagens.ps1): vão compactadas num único recurso images.zip
  $imgArgs = @()
  if (Test-Path ".\images") {
    $jpgs = Get-ChildItem ".\images\*.jpg" -ErrorAction SilentlyContinue
    if ($jpgs) {
      if (Test-Path ".\images.zip") { Remove-Item ".\images.zip" }
      Compress-Archive -Path $jpgs.FullName -DestinationPath ".\images.zip"
      $imgArgs += "/resource:images.zip,WarframeBuildForge.images.zip"
    }
  }
  # imagens de mods/arcanes (baixar-imagens-mods.ps1): recurso unico mods.zip
  if (Test-Path ".\images-mods") {
    $mjpgs = Get-ChildItem ".\images-mods\*.jpg" -ErrorAction SilentlyContinue
    if ($mjpgs) {
      if (Test-Path ".\mods.zip") { Remove-Item ".\mods.zip" }
      Compress-Archive -Path $mjpgs.FullName -DestinationPath ".\mods.zip"
      $imgArgs += "/resource:mods.zip,WarframeBuildForge.mods.zip"
    }
  }
  # base compactada (gzip) dentro do exe — menor e parse igual
  $gzIn = [IO.File]::OpenRead(".\builds.json")
  $gzOut = [IO.File]::Create(".\builds.json.gz")
  $gz = New-Object IO.Compression.GZipStream $gzOut, ([IO.Compression.CompressionMode]::Compress)
  $gzIn.CopyTo($gz)
  $gz.Dispose(); $gzOut.Dispose(); $gzIn.Dispose()
  # icone do app (gerar-icone.ps1)
  $iconArgs = @()
  if (Test-Path ".\icon.ico") {
    $iconArgs += "/win32icon:icon.ico"
    $iconArgs += "/resource:icon.ico,WarframeBuildForge.icon.ico"
  }
  if (Test-Path ".\miaufame-icon.png") {
    $iconArgs += "/resource:miaufame-icon.png,WarframeBuildForge.icon.png"
  }
  & $csc /nologo /codepage:65001 /target:winexe /platform:anycpu `
    /reference:System.Windows.Forms.dll `
    /reference:System.Drawing.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.dll `
    /reference:System.IO.Compression.dll `
    "/resource:builds.json.gz,WarframeBuildForge.builds.json.gz" `
    @imgArgs `
    @iconArgs `
    "/out:MiauFrame.exe" `
    Models.cs Theme.cs DataStore.cs MainForm.cs BuilderForm.cs Program.cs
} finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação (código $LASTEXITCODE)" }
Write-Host "OK -> $out"
