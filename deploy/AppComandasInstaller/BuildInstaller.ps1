param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [switch]$SkipAppBuild
)

$ErrorActionPreference = "Stop"

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "BUILD DO INSTALADOR MH ACESSO" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Configuracao: $Configuration" -ForegroundColor White
Write-Host "========================================`n" -ForegroundColor Cyan

$startTime = Get-Date
$ProjectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$InstallerRoot = $PSScriptRoot
$SourceAppPath = Join-Path $InstallerRoot "SourceFiles\App"
$IconsPath = Join-Path $InstallerRoot "SourceFiles\Icons"
$LicensePath = Join-Path $InstallerRoot "SourceFiles\License"
$msBuildCandidates = @(
    "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
    "C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
)
$MsBuildPath = $msBuildCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $MsBuildPath) {
    throw "MSBuild.exe nao encontrado nos caminhos esperados."
}

if (-not $SkipAppBuild) {
    Write-Host "1. Building aplicacao .NET..." -ForegroundColor Yellow

    Push-Location $ProjectRoot
    try {
        dotnet publish .\comandasXml.csproj -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=false
        if ($LASTEXITCODE -ne 0) {
            throw "Erro ao buildar aplicacao"
        }

        dotnet publish .\deploy\SetupConfigurator\SetupConfigurator.csproj -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
        if ($LASTEXITCODE -ne 0) {
            throw "Erro ao buildar SetupConfigurator"
        }

        Write-Host "   OK: Aplicacao e SetupConfigurator buildados com sucesso`n" -ForegroundColor Green
    }
    catch {
        Write-Host "   ERRO: $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }
    finally {
        Pop-Location
    }
}
else {
    Write-Host "1. Pulando build da aplicacao (usando build existente)`n" -ForegroundColor Yellow
}

Write-Host "2. Copiando arquivos para SourceFiles..." -ForegroundColor Yellow

try {
    # Limpar SourceFiles/App completamente antes de copiar para evitar acúmulo de arquivos stale
    if (Test-Path $SourceAppPath) {
        Remove-Item -Path $SourceAppPath -Recurse -Force
        Write-Host "   OK: SourceFiles\App limpo (removidos arquivos stale)" -ForegroundColor Green
    }
    New-Item -ItemType Directory -Path $SourceAppPath -Force | Out-Null

    $publishPath = Join-Path $ProjectRoot "bin\$Configuration\net8.0-windows\win-x64\publish"
    $setupConfiguratorPublishPath = Join-Path $ProjectRoot "deploy\SetupConfigurator\bin\$Configuration\net8.0-windows\win-x64\publish"

    if (-not (Test-Path $publishPath)) {
        throw "Pasta de publish nao encontrada: $publishPath"
    }

    if (-not (Test-Path $setupConfiguratorPublishPath)) {
        throw "Pasta de publish do SetupConfigurator nao encontrada: $setupConfiguratorPublishPath"
    }

    Copy-Item (Join-Path $publishPath "*") $SourceAppPath -Recurse -Force
    Copy-Item (Join-Path $setupConfiguratorPublishPath "SetupConfigurator.exe") $SourceAppPath -Force

    Write-Host "   OK: Arquivos copiados de $publishPath" -ForegroundColor Green
    Write-Host "   OK: SetupConfigurator copiado de $setupConfiguratorPublishPath" -ForegroundColor Green
    Write-Host "   OK: Arquivos copiados com sucesso`n" -ForegroundColor Green
}
catch {
    Write-Host "   ERRO: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

Write-Host "3. Criando recursos visuais..." -ForegroundColor Yellow

try {
    $visualResourcesScript = Join-Path $InstallerRoot "Scripts\CreateVisualResources.ps1"

    if (Test-Path $visualResourcesScript) {
        Push-Location $InstallerRoot
        try {
            & $visualResourcesScript
        }
        finally {
            Pop-Location
        }
    }
    else {
        New-Item -ItemType Directory -Path $IconsPath -Force | Out-Null
        New-Item -ItemType Directory -Path $LicensePath -Force | Out-Null

        $iconSource = Join-Path $ProjectRoot "ui\public\icon-comanda.ico"
        if (Test-Path $iconSource) {
            Copy-Item $iconSource (Join-Path $IconsPath "app-icon.ico") -Force
        }

        $licenseContent = @"
{\rtf1\ansi\deff0
{\fonttbl{\f0\fnil Arial;}}
\f0\fs20

CONTRATO DE LICENCA

MH ACESSO - Sistema de Comandas

Copyright (c) 2025 MH ACESSO
}
"@
        Set-Content -Path (Join-Path $LicensePath "License.rtf") -Value $licenseContent -Encoding UTF8
    }

    Write-Host "   OK: Recursos visuais prontos`n" -ForegroundColor Green
}
catch {
    Write-Host "   AVISO: Erro ao criar recursos visuais: $($_.Exception.Message)" -ForegroundColor Yellow
    Write-Host "   Continuando build...`n" -ForegroundColor Yellow
}

Write-Host "4. Validando arquivos necessarios..." -ForegroundColor Yellow
$filesOK = $true

if (-not (Test-Path (Join-Path $InstallerRoot "Product.wxs"))) { $filesOK = $false; Write-Host "   ERRO: Product.wxs nao encontrado!" -ForegroundColor Red }
if (-not (Test-Path (Join-Path $InstallerRoot "AppComponents.wxs"))) { $filesOK = $false; Write-Host "   ERRO: AppComponents.wxs nao encontrado!" -ForegroundColor Red }
if (-not (Test-Path (Join-Path $InstallerRoot "SourceFiles\App\comandasXml.exe"))) { $filesOK = $false; Write-Host "   ERRO: comandasXml.exe nao encontrado!" -ForegroundColor Red }
if (-not (Test-Path (Join-Path $InstallerRoot "SourceFiles\App\SetupConfigurator.exe"))) { $filesOK = $false; Write-Host "   ERRO: SetupConfigurator.exe nao encontrado!" -ForegroundColor Red }
if (-not (Test-Path (Join-Path $InstallerRoot "SourceFiles\License\License.rtf"))) { Write-Host "   AVISO: License.rtf nao encontrado" -ForegroundColor Yellow }

if (-not $filesOK) {
    Write-Host "`n   ERRO: Arquivos necessarios faltando! Abortando build.`n" -ForegroundColor Red
    exit 1
}

Write-Host "   OK: Todos os arquivos necessarios estao presentes`n" -ForegroundColor Green

Write-Host "5. Building instalador MSI..." -ForegroundColor Yellow

try {
    Push-Location $InstallerRoot
    try {
        & $MsBuildPath AppComandasInstaller.wixproj /p:Configuration=$Configuration /p:Platform=x64 /v:minimal
        if ($LASTEXITCODE -ne 0) {
            throw "Erro ao buildar instalador (exit code: $LASTEXITCODE)"
        }
    }
    finally {
        Pop-Location
    }

    Write-Host "`n   OK: Instalador buildado com sucesso`n" -ForegroundColor Green
}
catch {
    Write-Host "`n   ERRO: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

$msiPath = Join-Path $InstallerRoot "bin\x64\$Configuration\MH-Acesso-Comandas-3.5.5.msi"
if (-not (Test-Path $msiPath)) {
    Write-Host "   ERRO: MSI nao foi gerado!" -ForegroundColor Red
    exit 1
}

$msiInfo = Get-Item $msiPath
$duration = (Get-Date) - $startTime

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "BUILD BEM-SUCEDIDO!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Tempo total: $([math]::Round($duration.TotalSeconds, 2)) segundos" -ForegroundColor White
Write-Host "MSI: $($msiInfo.FullName)" -ForegroundColor White
Write-Host "========================================`n" -ForegroundColor Cyan

exit 0
