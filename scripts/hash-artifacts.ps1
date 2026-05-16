#Requires -Version 5.1
<#
.SYNOPSIS
    Calcula SHA-256 dos artefatos de release e grava em releases/checksums-<Version>.txt.

.PARAMETER Version
    Versão do release (ex: 3.5.0).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\scripts\hash-artifacts.ps1 -Version 3.5.0
#>

param(
    [Parameter(Mandatory = $true)]
    [string]$Version
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot

# Caminhos candidatos para artefatos
$searchPaths = @(
    "$repoRoot\deploy\AppComandasBootstrapper\bin\Release\MH-Acesso-Comandas-$Version.exe",
    "$repoRoot\deploy\AppComandasInstaller\bin\Release\MH-Acesso-Comandas-$Version.msi",
    "$repoRoot\releases\velopack\packages\MHAcesso-$Version-win-x64-full.nupkg",
    "$repoRoot\releases\velopack\packages\MHAcesso-$Version-win-x64-delta.nupkg",
    "$repoRoot\releases\velopack\packages\MHAcesso-win-x64-Releases.json"
)

$outDir = "$repoRoot\releases"
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

$outFile = "$outDir\checksums-$Version.txt"

$lines = @("# SHA-256 checksums — MH Acesso v$Version", "# Generated: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss UTC' -AsUTC)", "")

$found = 0
foreach ($path in $searchPaths) {
    if (Test-Path $path) {
        $hash = (Get-FileHash -Path $path -Algorithm SHA256).Hash.ToLower()
        $name = Split-Path -Leaf $path
        $lines += "$hash  $name"
        $found++
        Write-Host "OK  $name"
    } else {
        Write-Host "--- $($path | Split-Path -Leaf) (não encontrado)"
    }
}

if ($found -eq 0) {
    Write-Warning "Nenhum artefato encontrado para a versão $Version. Verifique se o build foi gerado."
    exit 1
}

$lines | Set-Content -Path $outFile -Encoding utf8
Write-Host ""
Write-Host "$found artefato(s) incluido(s) em: $outFile"
