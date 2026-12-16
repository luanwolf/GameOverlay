# Testa e gera o exe unico em dist\GameOverlay.exe (usa o .NET 8 Desktop Runtime do PC).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
dotnet run --project Tests -c Release
if ($LASTEXITCODE) { throw 'Autoteste falhou' }
dotnet publish GameOverlay -c Release -o dist --nologo -v q
if ($LASTEXITCODE) { throw 'Falha ao compilar' }
Get-Item dist\GameOverlay.exe | Select-Object FullName, Length
