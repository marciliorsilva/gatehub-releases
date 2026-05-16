<#
.SYNOPSIS
Publishes Velopack artifacts to GitHub Releases without changing WiX/Burn.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 1.0.0

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 1.0.0 -Publish

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 1.0.1 -VpkVersion 1.0.1 -Publish
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$')]
    [string]$Version,

    # Versão SemVer 3-partes usada no nupkg gerado pelo build-velopack.ps1.
    # Quando omitido, é derivado automaticamente de $Version (ex.: "3.3.7.1" → "3.3.7").
    # Use explicitamente quando o build usou -VpkVersion diferente (ex.: -VpkVersion 3.3.8).
    [string]$VpkVersion = "",

    [string]$GitHubRepoUrl = "https://github.com/marciliorsilva/mh-controladoras-releases",
    [string]$OutputDir = "",
    [string]$Channel = "win",
    [string]$ReleaseName = "",
    [string]$TokenEnvName = "",
    [int]$TimeoutMinutes = 30,

    [switch]$Publish,
    [switch]$Prerelease,
    [switch]$Merge
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptDir ".."))

function Write-Section {
    param([string]$Title)

    Write-Host ""
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host $Title -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
}

function Resolve-RepoPath {
    param([string]$Path)

    if ([System.IO.Path]::IsPathRooted($Path)) {
        return [System.IO.Path]::GetFullPath($Path)
    }

    return [System.IO.Path]::GetFullPath((Join-Path $repoRoot $Path))
}

function Assert-PathInsideRepo {
    param(
        [string]$Path,
        [string]$Name
    )

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    if (-not $fullPath.StartsWith($repoRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "$Name deve ficar dentro do repositorio. Valor recebido: $fullPath"
    }
}

function Get-EnvironmentToken {
    param([string]$PreferredEnvName)

    $candidateNames = @()

    if (-not [string]::IsNullOrWhiteSpace($PreferredEnvName)) {
        $candidateNames += $PreferredEnvName
    }

    $candidateNames += @(
        "MH_CONTROLADORAS_RELEASES_TOKEN",
        "GITHUB_TOKEN",
        "GH_TOKEN"
    )

    foreach ($name in $candidateNames) {
        $value = [Environment]::GetEnvironmentVariable($name)
        if (-not [string]::IsNullOrWhiteSpace($value)) {
            return [PSCustomObject]@{
                Name = $name
                Value = $value
            }
        }
    }

    return $null
}

function Find-OutputDirectory {
    param(
        [string]$ExplicitOutputDir,
        [string]$PackageVersion
    )

    if (-not [string]::IsNullOrWhiteSpace($ExplicitOutputDir)) {
        return Resolve-RepoPath $ExplicitOutputDir
    }

    $candidates = @(
        (Join-Path $repoRoot "releases\velopack\packages"),
        (Join-Path $repoRoot "Releases")
    )

    foreach ($candidate in $candidates) {
        if (-not (Test-Path $candidate)) {
            continue
        }

        $versionPackage = Get-ChildItem -Path $candidate -File -Filter "*.nupkg" -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -like "*$PackageVersion*" } |
            Select-Object -First 1

        if ($versionPackage) {
            return [System.IO.Path]::GetFullPath($candidate)
        }
    }

    throw "Nenhuma pasta de artefatos Velopack encontrada para a versao $PackageVersion. Informe -OutputDir ou rode vpk pack antes."
}

Set-Location $repoRoot

$vpkCommand = Get-Command "vpk" -ErrorAction SilentlyContinue
if (-not $vpkCommand) {
    throw "Velopack CLI nao encontrada. Instale com: dotnet tool install -g vpk --version 0.0.1298"
}

# Resolver VpkVersion: parâmetro explícito tem prioridade; senão deriva de $Version
$numericVersion = ($Version -split '[-+]')[0]
if ($VpkVersion -eq "") {
    $versionParts = $numericVersion -split '\.'
    $VpkVersion = if ($versionParts.Count -ge 4) { "$($versionParts[0]).$($versionParts[1]).$($versionParts[2])" } else { $numericVersion }
    if ($VpkVersion -ne $numericVersion) {
        Write-Warning "VpkVersion derivado automaticamente: '$VpkVersion' (de '$Version'). Se o build usou -VpkVersion diferente, passe -VpkVersion explicitamente."
    }
}

$resolvedOutputDir = Find-OutputDirectory -ExplicitOutputDir $OutputDir -PackageVersion $VpkVersion
Assert-PathInsideRepo -Path $resolvedOutputDir -Name "OutputDir"

if (-not (Test-Path $resolvedOutputDir)) {
    throw "Pasta de artefatos nao encontrada: $resolvedOutputDir"
}

$nupkgFiles = Get-ChildItem -Path $resolvedOutputDir -File -Filter "*.nupkg" |
    Where-Object { $_.Name -like "*$VpkVersion*" }

$feedJsonPath = Join-Path $resolvedOutputDir "releases.$Channel.json"
$legacyFeedPath = Join-Path $resolvedOutputDir "RELEASES"

if (-not $nupkgFiles) {
    throw "Nenhum pacote .nupkg da versao $VpkVersion foi encontrado em: $resolvedOutputDir"
}

if (-not (Test-Path $feedJsonPath) -and -not (Test-Path $legacyFeedPath)) {
    throw "Feed Velopack nao encontrado. Esperado: $feedJsonPath ou $legacyFeedPath"
}

$token = Get-EnvironmentToken -PreferredEnvName $TokenEnvName
if (-not $token) {
    throw "Token do GitHub nao encontrado. Configure MH_CONTROLADORAS_RELEASES_TOKEN, GITHUB_TOKEN ou GH_TOKEN com permissao contents:write no repo de releases."
}

$tag = "v$Version"
if ([string]::IsNullOrWhiteSpace($ReleaseName)) {
    $ReleaseName = "MH Acesso Comandas $Version"
}

Write-Section "VELOPACK GITHUB RELEASE"
Write-Host "Repositorio:    $GitHubRepoUrl" -ForegroundColor Gray
Write-Host "Versao pacote:  $Version (assembly) / $VpkVersion (vpk)" -ForegroundColor Gray
Write-Host "Tag GitHub:     $tag" -ForegroundColor Gray
Write-Host "Release:        $ReleaseName" -ForegroundColor Gray
Write-Host "Canal:          $Channel" -ForegroundColor Gray
Write-Host "Artefatos:      $resolvedOutputDir" -ForegroundColor Gray
Write-Host "Token:          $($token.Name)" -ForegroundColor Gray
Write-Host "Modo:           $(if ($Publish) { 'publish' } else { 'draft' })" -ForegroundColor Gray

Write-Section "Artefatos encontrados"
Get-ChildItem -Path $resolvedOutputDir -File | Sort-Object Name | ForEach-Object {
    $sizeMb = [math]::Round($_.Length / 1MB, 2)
    Write-Host ("{0} ({1} MB)" -f $_.Name, $sizeMb) -ForegroundColor Gray
}

$uploadArgs = @(
    "upload",
    "github",
    "--repoUrl", $GitHubRepoUrl,
    "--outputDir", $resolvedOutputDir,
    "--channel", $Channel,
    "--token", $token.Value,
    "--tag", $tag,
    "--releaseName", $ReleaseName,
    "--timeout", "$TimeoutMinutes"
)

if ($Publish) {
    $uploadArgs += "--publish"
}

if ($Prerelease) {
    $uploadArgs += "--pre"
}

if ($Merge) {
    $uploadArgs += "--merge"
}

Write-Section "Executando vpk upload github"
Write-Host "Comando: vpk upload github --repoUrl `"$GitHubRepoUrl`" --outputDir `"$resolvedOutputDir`" --channel $Channel --tag $tag --releaseName `"$ReleaseName`" $(if ($Publish) { '--publish' } else { '[draft]' })" -ForegroundColor Gray

& vpk @uploadArgs
if ($LASTEXITCODE -ne 0) {
    throw "Falha no vpk upload github. ExitCode=$LASTEXITCODE"
}

Write-Host ""
Write-Host "Publicacao Velopack concluida com sucesso." -ForegroundColor Green
Write-Host "Tag/release: $tag" -ForegroundColor Green
Write-Host "Modo final: $(if ($Publish) { 'publicada' } else { 'draft' })" -ForegroundColor Green
