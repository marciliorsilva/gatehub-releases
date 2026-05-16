<#
.SYNOPSIS
Builds Velopack packages for MH Controladoras without changing the WiX/Burn flow.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 1.0.0

.EXAMPLE
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 1.0.0 -DownloadPrevious
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$')]
    [string]$Version,

    # Versão SemVer 3-partes para o vpk pack. Quando omitido, é derivado automaticamente
    # de $Version (ex.: "3.3.7.1" → "3.3.7"). Use este parâmetro para evitar colisão
    # com um pacote 3.3.7 que já exista no canal Velopack.
    [string]$VpkVersion = "",

    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$PackId = "MHControladoras",
    [string]$MainExe = "MHControladoras.exe",
    [string]$PackTitle = "MH Controladoras",
    [string]$PackAuthors = "MH Acesso",
    [string]$Channel = "win",
    [string]$OutputRoot = "releases\velopack",
    [string]$RepositoryUrl = "https://github.com/marciliorsilva/mh-controladoras-releases",
    [string]$IconPath = "deploy\ControladorasInstaller\SourceFiles\Icons\app-icon.ico",
    [string]$ReleaseNotesPath = "CHANGELOG.md",

    [switch]$SkipFrontendBuild,
    [switch]$SkipPublish,
    [switch]$DownloadPrevious
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptDir ".."))
$projectPath = Join-Path $repoRoot "MHControladoras.csproj"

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

function Invoke-External {
    param(
        [string]$Tool,
        [string[]]$Arguments,
        [string]$ErrorMessage
    )

    & $Tool @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$ErrorMessage ExitCode=$LASTEXITCODE"
    }
}

Set-Location $repoRoot

if (-not (Test-Path $projectPath)) {
    throw "Execute este script a partir de um checkout valido do projeto. Arquivo nao encontrado: $projectPath"
}

$vpkCommand = Get-Command "vpk" -ErrorAction SilentlyContinue
if (-not $vpkCommand) {
    throw "Velopack CLI nao encontrada. Instale com: dotnet tool install -g vpk --version 0.0.1298"
}

$outputRootPath = Resolve-RepoPath $OutputRoot
$publishDir = Join-Path $outputRootPath "publish\$Runtime"
$packageDir = Join-Path $outputRootPath "packages"
$mainExePath = Join-Path $publishDir $MainExe
$numericVersion = ($Version -split '[-+]')[0]
$assemblyVersion = if (($numericVersion -split '\.').Count -ge 4) { $numericVersion } else { "$numericVersion.0" }

# Derivar versão SemVer 3-partes para o vpk (que não aceita 4 partes)
if ($VpkVersion -eq "") {
    $parts = $numericVersion -split '\.'
    if ($parts.Count -ge 4) {
        $VpkVersion = "$($parts[0]).$($parts[1]).$($parts[2])"
        Write-Warning "vpk exige SemVer 3-partes. Usando '$VpkVersion' para o canal Velopack (derivado de '$Version'). Se '3.3.7' ja existe no canal, use -VpkVersion com um valor distinto (ex: 3.3.8)."
    } else {
        $VpkVersion = $numericVersion
    }
}

Assert-PathInsideRepo -Path $outputRootPath -Name "OutputRoot"
Assert-PathInsideRepo -Path $publishDir -Name "PublishDir"
Assert-PathInsideRepo -Path $packageDir -Name "PackageDir"

Write-Section "VELOPACK PACKAGE - MH CONTROLADORAS"
Write-Host "Versao:       $Version (assembly) / $VpkVersion (vpk)" -ForegroundColor Gray
Write-Host "PackId:       $PackId" -ForegroundColor Gray
Write-Host "Runtime:      $Runtime" -ForegroundColor Gray
Write-Host "Publish:      $publishDir" -ForegroundColor Gray
Write-Host "Pacotes:      $packageDir" -ForegroundColor Gray
Write-Host "WiX/Burn:     nao alterado" -ForegroundColor Gray

if (-not $SkipFrontendBuild) {
    Write-Section "1. Build frontend"
    Push-Location (Join-Path $repoRoot "ui")
    try {
        Invoke-External `
            -Tool "npm" `
            -Arguments @("run", "build") `
            -ErrorMessage "Falha no build do frontend."
    }
    finally {
        Pop-Location
    }
}
else {
    Write-Section "1. Build frontend"
    Write-Host "Ignorado por parametro -SkipFrontendBuild." -ForegroundColor Yellow
}

if (-not $SkipPublish) {
    Write-Section "2. Dotnet publish"

    if (Test-Path $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

    $publishArgs = @(
        "publish",
        $projectPath,
        "-c", $Configuration,
        "-r", $Runtime,
        "--self-contained", "true",
        "-p:PublishSingleFile=false",
        "-p:Version=$Version",
        "-p:InformationalVersion=$Version",
        "-p:AssemblyVersion=$assemblyVersion",
        "-p:FileVersion=$assemblyVersion",
        "-o", $publishDir
    )

    Invoke-External `
        -Tool "dotnet" `
        -Arguments $publishArgs `
        -ErrorMessage "Falha no dotnet publish."
}
else {
    Write-Section "2. Dotnet publish"
    Write-Host "Ignorado por parametro -SkipPublish. Usando publish existente." -ForegroundColor Yellow
}

if (-not (Test-Path $mainExePath)) {
    throw "Executavel principal nao encontrado: $mainExePath"
}

$installerSourceDir = Join-Path $repoRoot "deploy\AppComandasBootstrapper\Packages"
$installerPublishDir = Join-Path $publishDir "resources\installers"
$dependencyInstallers = @("MicrosoftEdgeWebview2Setup.exe", "SqlLocalDB.msi")

New-Item -ItemType Directory -Force -Path $installerPublishDir | Out-Null

foreach ($installer in $dependencyInstallers) {
    $source = Join-Path $installerSourceDir $installer
    if (Test-Path $source) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $installerPublishDir $installer) -Force
        Write-Host "Dependencia incluida no publish: $installer" -ForegroundColor Gray
    }
    else {
        Write-Host "Dependencia nao encontrada para empacotar: $source" -ForegroundColor Yellow
    }
}

New-Item -ItemType Directory -Force -Path $packageDir | Out-Null

if ($DownloadPrevious) {
    Write-Section "3. Baixar release anterior"

    $downloadArgs = @(
        "-y",
        "download",
        "github",
        "--repoUrl", $RepositoryUrl,
        "--outputDir", $packageDir,
        "--channel", $Channel
    )

    Invoke-External `
        -Tool "vpk" `
        -Arguments $downloadArgs `
        -ErrorMessage "Falha ao baixar release anterior do GitHub."
}
else {
    Write-Section "3. Baixar release anterior"
    Write-Host "Ignorado. Use -DownloadPrevious para habilitar delta package quando houver release publicada." -ForegroundColor Yellow
}

Write-Section "4. Vpk pack"

$packArgs = @(
    "pack",
    "-u", $PackId,
    "-v", $VpkVersion,
    "-p", $publishDir,
    "-e", $MainExe,
    "-o", $packageDir,
    "-c", $Channel,
    "-r", $Runtime,
    "--packTitle", $PackTitle,
    "--packAuthors", $PackAuthors
)

$resolvedIconPath = Resolve-RepoPath $IconPath
if (Test-Path $resolvedIconPath) {
    $packArgs += @("-i", $resolvedIconPath)
}
else {
    Write-Host "Icone nao encontrado; pacote sera gerado sem -i: $resolvedIconPath" -ForegroundColor Yellow
}

$resolvedReleaseNotesPath = Resolve-RepoPath $ReleaseNotesPath
if (Test-Path $resolvedReleaseNotesPath) {
    $packArgs += @("--releaseNotes", $resolvedReleaseNotesPath)
}
else {
    Write-Host "Release notes nao encontrado; pacote sera gerado sem --releaseNotes: $resolvedReleaseNotesPath" -ForegroundColor Yellow
}

Invoke-External `
    -Tool "vpk" `
    -Arguments $packArgs `
    -ErrorMessage "Falha no vpk pack."

Write-Section "5. Artefatos gerados"

$artifacts = Get-ChildItem -Path $packageDir -File | Sort-Object Name
if (-not $artifacts) {
    throw "Nenhum artefato foi gerado em: $packageDir"
}

$artifacts | ForEach-Object {
    $sizeMb = [math]::Round($_.Length / 1MB, 2)
    Write-Host ("{0} ({1} MB)" -f $_.FullName, $sizeMb) -ForegroundColor Gray
}

Write-Host ""
Write-Host "Arquivos para enviar ao GitHub Releases:" -ForegroundColor White
Write-Host "- *.nupkg" -ForegroundColor Gray
Write-Host "- releases.$Channel.json" -ForegroundColor Gray
Write-Host "- assets.$Channel.json, RELEASES, Setup.exe e Portable.zip quando gerados" -ForegroundColor Gray
Write-Host ""
Write-Host "Concluido. WiX/Burn nao foi alterado." -ForegroundColor Green
