# Testa, compila e publica a versao do <Version> do GameOverlay.csproj. Os apps instalados se atualizam por ela.
#   .\release.ps1 notas.md
param([Parameter(Mandatory)][string]$NotesFile)
$ErrorActionPreference = 'Stop'
$notes = (Resolve-Path $NotesFile).Path
Set-Location $PSScriptRoot
# a tag nasce no commit do GitHub: o que esta so aqui nao entraria na release
if (git status --porcelain) { throw 'Ha mudancas sem commit' }
if (git log '@{u}..' --oneline) { throw 'Ha commits sem push' }

.\build.ps1
$version = (Get-Item dist\GameOverlay.exe).VersionInfo.ProductVersion
# o atualizador baixa o .zip da ultima release, confere o SHA-256 que o GitHub publica e tira o GameOverlay.exe de dentro
Compress-Archive -Force -Path dist\GameOverlay.exe -DestinationPath dist\GameOverlay.zip
gh release create "v$version" dist\GameOverlay.zip --title "GameOverlay $version" --notes-file $notes
if ($LASTEXITCODE) { throw 'gh release falhou' }
