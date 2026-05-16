# ? Build do Bootstrapper - PowerShell Script
# App Comandas - Setup.exe

param(
    [Parameter()]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    
    [Parameter()]
    [ValidateSet('x86', 'x64')]
    [string]$Platform = 'x86',  # ? Mudado para x86 como padrão
    
    [Parameter()]
    [switch]$Clean,
    
    [Parameter()]
    [switch]$Rebuild
)

$ErrorActionPreference = "Stop"

# ============================================================================
# CONFIGURAÇÕES
# ============================================================================

$ProjectDir = $PSScriptRoot
$ProjectFile = Join-Path $ProjectDir "AppComandasBootstrapper.wixproj"
$BundleWxs = Join-Path $ProjectDir "Bundle.wxs"
$OutputDir = Join-Path $ProjectDir "bin\$Configuration"
$ObjDir = Join-Path $ProjectDir "obj\$Configuration"

# Pastas necessárias
$ResourcesDir = Join-Path $ProjectDir "Resources"
$PackagesDir = Join-Path $ProjectDir "Packages"

# Arquivos de saída
$OutputExe = Join-Path $OutputDir "MH-Acesso-Comandas-3.3.5.exe"
$OutputPdb = Join-Path $OutputDir "MH-Acesso-Comandas-3.3.5.wixpdb"

# ============================================================================
# FUNÇÕES
# ============================================================================

function Write-Status {
    param([string]$Message)
    Write-Host ""
    Write-Host "????????????????????????????????????????????????????????????" -ForegroundColor Cyan
    Write-Host " $Message" -ForegroundColor White
    Write-Host "????????????????????????????????????????????????????????????" -ForegroundColor Cyan
    Write-Host ""
}

function Write-Success {
    param([string]$Message)
    Write-Host "? $Message" -ForegroundColor Green
}

function Write-Error-Custom {
    param([string]$Message)
    Write-Host "? $Message" -ForegroundColor Red
}

function Write-Warning-Custom {
    param([string]$Message)
    Write-Host "??  $Message" -ForegroundColor Yellow
}

function Write-Info {
    param([string]$Message)
    Write-Host "??  $Message" -ForegroundColor Cyan
}

# ============================================================================
# VALIDAÇÕES PRÉ-BUILD
# ============================================================================

Write-Status "?? VALIDAÇÕES PRÉ-BUILD"

# 1. Verificar WiX Toolset
Write-Info "Verificando WiX Toolset..."
$wixPath = "${env:ProgramFiles(x86)}\WiX Toolset v3.11\bin"
if (-not (Test-Path $wixPath)) {
    Write-Error-Custom "WiX Toolset v3.11 não encontrado!"
    Write-Host ""
    Write-Host "Download: https://github.com/wixtoolset/wix3/releases" -ForegroundColor Yellow
    exit 1
}
$env:PATH = "$wixPath;$env:PATH"
Write-Success "WiX Toolset encontrado: $wixPath"

# 2. Verificar Bundle.wxs
Write-Info "Verificando Bundle.wxs..."
if (-not (Test-Path $BundleWxs)) {
    Write-Error-Custom "Bundle.wxs não encontrado!"
    exit 1
}
Write-Success "Bundle.wxs encontrado"

# 3. Verificar Resources
Write-Info "Verificando arquivos de recursos..."
$requiredFiles = @(
    "Resources\License.rtf",
    "Resources\logo.png",
    "Resources\app-icon.ico"
)

$missingFiles = @()
foreach ($file in $requiredFiles) {
    $fullPath = Join-Path $ProjectDir $file
    if (-not (Test-Path $fullPath)) {
        $missingFiles += $file
    }
}

if ($missingFiles.Count -gt 0) {
    Write-Warning-Custom "Arquivos de recursos faltando:"
    foreach ($file in $missingFiles) {
        Write-Host "   - $file" -ForegroundColor Yellow
    }
    Write-Host ""
    Write-Info "Criando arquivos de recursos padrão..."
    
    # Criar pasta Resources se não existir
    if (-not (Test-Path $ResourcesDir)) {
        New-Item -ItemType Directory -Path $ResourcesDir | Out-Null
    }
    
    # Criar License.rtf básico
    $licenseRtf = Join-Path $ResourcesDir "License.rtf"
    if (-not (Test-Path $licenseRtf)) {
        @"
{\rtf1\ansi\deff0
{\fonttbl{\f0\fnil Arial;}}
\f0\fs20

CONTRATO DE LICENÇA DE SOFTWARE

MH ACESSO - Sistema de Comandas

Este software é fornecido "como está", sem garantias de qualquer tipo.

(C) 2025 MH ACESSO - Todos os direitos reservados.
}
"@ | Out-File -FilePath $licenseRtf -Encoding ASCII
        Write-Success "License.rtf criado"
    }
    
    Write-Warning-Custom "Outros recursos (.png, .ico) precisam ser criados manualmente"
}
else {
    Write-Success "Todos os arquivos de recursos encontrados"
}

# 4. Verificar pasta Packages
Write-Info "Verificando pasta Packages..."
if (-not (Test-Path $PackagesDir)) {
    Write-Warning-Custom "Pasta Packages não encontrada. Criando..."
    New-Item -ItemType Directory -Path $PackagesDir | Out-Null
}

$packageFiles = @(
    "Packages\dotnet-runtime-8.0.22-win-x64.exe",
    "Packages\MicrosoftEdgeWebview2Setup.exe"
)

$missingPackages = @()
foreach ($file in $packageFiles) {
    $fullPath = Join-Path $ProjectDir $file
    if (-not (Test-Path $fullPath)) {
        $missingPackages += $file
    }
}

if ($missingPackages.Count -gt 0) {
    Write-Warning-Custom "Pacotes faltando:"
    foreach ($pkg in $missingPackages) {
        Write-Host "   - $pkg" -ForegroundColor Yellow
    }
    Write-Host ""
    Write-Info "Downloads necessários:"
    Write-Host "   .NET Runtime: https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Cyan
    Write-Host "   WebView2: https://developer.microsoft.com/microsoft-edge/webview2/" -ForegroundColor Cyan
}
else {
    Write-Success "Todos os pacotes encontrados"
}

# 5. Verificar MSI da aplicação
Write-Info "Verificando MSI da aplicação..."
$msiPath = "..\AppComandasInstaller\bin\x64\Release\MH-Acesso-Comandas-3.3.5.msi"
$msiFullPath = Join-Path $ProjectDir $msiPath
if (-not (Test-Path $msiFullPath)) {
    Write-Warning-Custom "MSI da aplicação não encontrado: $msiPath"
    Write-Info "Execute primeiro o build do AppComandasInstaller"
}
else {
    Write-Success "MSI da aplicação encontrado"
}

# ============================================================================
# LIMPEZA (SE SOLICITADO)
# ============================================================================

if ($Clean -or $Rebuild) {
    Write-Status "?? LIMPANDO ARTEFATOS ANTERIORES"
    
    if (Test-Path $OutputDir) {
        Write-Info "Removendo $OutputDir..."
        Remove-Item -Path $OutputDir -Recurse -Force
        Write-Success "Pasta de saída limpa"
    }
    
    if (Test-Path $ObjDir) {
        Write-Info "Removendo $ObjDir..."
        Remove-Item -Path $ObjDir -Recurse -Force
        Write-Success "Pasta de objetos limpa"
    }
    
    if ($Clean -and -not $Rebuild) {
        Write-Success "Limpeza concluída!"
        exit 0
    }
}

# ============================================================================
# BUILD
# ============================================================================

Write-Status "?? INICIANDO BUILD - CONFIGURAÇÃO: $Configuration | PLATAFORMA: $Platform"

# Criar pastas de saída
if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir | Out-Null
}
if (-not (Test-Path $ObjDir)) {
    New-Item -ItemType Directory -Path $ObjDir | Out-Null
}

try {
    # Build usando MSBuild
    Write-Info "Executando MSBuild..."
    
    $msbuildPath = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" `
        -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe `
        | Select-Object -First 1
    
    if (-not $msbuildPath) {
        Write-Error-Custom "MSBuild não encontrado!"
        exit 1
    }
    
    Write-Info "MSBuild: $msbuildPath"
    Write-Info "Plataforma: $Platform"
    
    $buildArgs = @(
        $ProjectFile,
        "/p:Configuration=$Configuration",
        "/p:Platform=$Platform",  # ? Usa variável $Platform
        "/t:Build",
        "/v:minimal",
        "/nologo"
    )
    
    Write-Host ""
    Write-Host "Comando: MSBuild $($buildArgs -join ' ')" -ForegroundColor Gray
    Write-Host ""
    
    & $msbuildPath $buildArgs
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error-Custom "Build falhou com código de saída $LASTEXITCODE"
        
        # Se falhou com x64, sugerir x86
        if ($Platform -eq "x64") {
            Write-Host ""
            Write-Warning-Custom "Build com x64 falhou. Tente com x86:"
            Write-Host "   .\BuildBootstrapper.ps1 -Platform x86" -ForegroundColor Yellow
            Write-Host ""
        }
        
        exit $LASTEXITCODE
    }
    
    Write-Success "Build concluído com sucesso!"
    
}
catch {
    Write-Error-Custom "Erro durante o build: $_"
    exit 1
}

# ============================================================================
# VERIFICAÇÃO DO OUTPUT
# ============================================================================

Write-Status "? VERIFICANDO OUTPUT"

if (Test-Path $OutputExe) {
    $fileInfo = Get-Item $OutputExe
    Write-Success "Setup.exe gerado com sucesso!"
    Write-Host ""
    Write-Host "?? ARQUIVO GERADO:" -ForegroundColor Green
    Write-Host "   Caminho: $OutputExe" -ForegroundColor White
    Write-Host "   Tamanho: $([math]::Round($fileInfo.Length / 1MB, 2)) MB" -ForegroundColor White
    Write-Host "   Data: $($fileInfo.LastWriteTime)" -ForegroundColor White
    Write-Host ""
    
    # Verificar assinatura digital (se existir)
    Write-Info "Verificando assinatura digital..."
    $signature = Get-AuthenticodeSignature -FilePath $OutputExe
    if ($signature.Status -eq "Valid") {
        Write-Success "Arquivo assinado digitalmente ?"
    }
    else {
        Write-Warning-Custom "Arquivo NÃO assinado digitalmente"
        Write-Info "Para assinar: signtool sign /f cert.pfx /p password /t http://timestamp.digicert.com $OutputExe"
    }
}
else {
    Write-Error-Custom "Setup.exe NÃO foi gerado!"
    exit 1
}

# Verificar wixpdb (opcional)
if (Test-Path $OutputPdb) {
    Write-Success "Arquivo PDB gerado (depuração)"
}

# ============================================================================
# RESUMO FINAL
# ============================================================================

Write-Status "?? RESUMO DO BUILD"

Write-Host "? Configuração: $Configuration" -ForegroundColor Green
Write-Host "? Plataforma: $Platform" -ForegroundColor Green
Write-Host "? Output: $OutputExe" -ForegroundColor Green
Write-Host ""

if ($Platform -eq "x86") {
    Write-Info "??  Nota: Build x86 funciona perfeitamente em sistemas x64"
    Write-Info "   O Bundle detecta automaticamente a arquitetura do sistema"
    Write-Host ""
}

if ($missingPackages.Count -gt 0) {
    Write-Warning-Custom "??  ATENÇÃO: Alguns pacotes estão faltando!"
    Write-Host "   O instalador foi gerado, mas faltam componentes." -ForegroundColor Yellow
    Write-Host "   Baixe os pacotes faltantes antes de distribuir." -ForegroundColor Yellow
    Write-Host ""
}

Write-Host "?? PRÓXIMOS PASSOS:" -ForegroundColor Cyan
Write-Host "   1. Testar instalação: $OutputExe" -ForegroundColor White
Write-Host "   2. Verificar logs em: %TEMP%\*.log" -ForegroundColor White
Write-Host "   3. Assinar digitalmente (opcional)" -ForegroundColor White
Write-Host "   4. Distribuir para usuários" -ForegroundColor White
Write-Host ""

Write-Success "BUILD CONCLUIDO COM SUCESSO!"
