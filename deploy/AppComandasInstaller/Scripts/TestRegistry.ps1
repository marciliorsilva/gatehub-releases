# ==============================================
# Script de Teste de Registro do Windows
# MH ACESSO - Sistema de Comandas
# ==============================================

<#
.SYNOPSIS
    Testa as chaves do registro criadas pelo instalador

.DESCRIPTION
    Verifica se as chaves HKLM e HKCU foram criadas corretamente
    e se os valores estão presentes

.EXAMPLE
    .\TestRegistry.ps1
    Testa todas as chaves de registro

.NOTES
    Autor: Copilot
    Data: 2025-01-21
    Versão: 1.0
#>

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "TESTE DE REGISTRO - MH ACESSO" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

$hasErrors = $false
$hasWarnings = $false

# Caminhos do registro
$HKLM_BASE = "HKLM:\Software\MH ACESSO\Sistema de Comandas"
$HKLM_SETTINGS = "HKLM:\Software\MH ACESSO\Sistema de Comandas\Settings"
$HKLM_UNINSTALL = "HKLM:\Software\MH ACESSO\Sistema de Comandas\Uninstall"
$HKCU_USERPREFS = "HKCU:\Software\MH ACESSO\Sistema de Comandas\UserPreferences"

# ==========================================
# TESTE 1: HKLM - Chave Base
# ==========================================
Write-Host "1?? Testando HKLM - Chave Base..." -ForegroundColor Yellow

if (Test-Path $HKLM_BASE) {
    Write-Host "   ? Chave base encontrada: $HKLM_BASE" -ForegroundColor Green
    
    # Verificar valores
    $values = @{
        "Version" = "string"
        "InstallPath" = "string"
        "InstallDate" = "string"
        "ProductName" = "string"
        "Manufacturer" = "string"
        "ProductCode" = "string"
        "UpgradeCode" = "string"
        "ExecutablePath" = "string"
        "FrontendPath" = "string"
        "ConfigPath" = "string"
    }
    
    foreach ($valueName in $values.Keys) {
        try {
            $value = Get-ItemProperty -Path $HKLM_BASE -Name $valueName -ErrorAction Stop
            Write-Host "   ? $valueName : $($value.$valueName)" -ForegroundColor Green
        } catch {
            Write-Host "   ? ERRO: $valueName não encontrado!" -ForegroundColor Red
            $hasErrors = $true
        }
    }
} else {
    Write-Host "   ? ERRO: Chave base não encontrada!" -ForegroundColor Red
    Write-Host "      Esperado em: $HKLM_BASE`n" -ForegroundColor Red
    $hasErrors = $true
}
Write-Host ""

# ==========================================
# TESTE 2: HKLM - Settings
# ==========================================
Write-Host "2?? Testando HKLM - Settings..." -ForegroundColor Yellow

if (Test-Path $HKLM_SETTINGS) {
    Write-Host "   ? Chave Settings encontrada" -ForegroundColor Green
    
    $values = @{
        "DefaultPort" = "dword"
        "StartupMode" = "dword"
        "EnableLogging" = "dword"
        "LogLevel" = "dword"
        "LogPath" = "string"
    }
    
    foreach ($valueName in $values.Keys) {
        try {
            $value = Get-ItemProperty -Path $HKLM_SETTINGS -Name $valueName -ErrorAction Stop
            Write-Host "   ? $valueName : $($value.$valueName)" -ForegroundColor Green
        } catch {
            Write-Host "   ?? AVISO: $valueName não encontrado" -ForegroundColor Yellow
            $hasWarnings = $true
        }
    }
} else {
    Write-Host "   ?? AVISO: Chave Settings não encontrada" -ForegroundColor Yellow
    $hasWarnings = $true
}
Write-Host ""

# ==========================================
# TESTE 3: HKLM - Uninstall
# ==========================================
Write-Host "3?? Testando HKLM - Uninstall..." -ForegroundColor Yellow

if (Test-Path $HKLM_UNINSTALL) {
    Write-Host "   ? Chave Uninstall encontrada" -ForegroundColor Green
    
    $values = @{
        "CanUninstall" = "dword"
        "RemoveUserData" = "dword"
        "BackupBeforeUninstall" = "dword"
    }
    
    foreach ($valueName in $values.Keys) {
        try {
            $value = Get-ItemProperty -Path $HKLM_UNINSTALL -Name $valueName -ErrorAction Stop
            Write-Host "   ? $valueName : $($value.$valueName)" -ForegroundColor Green
        } catch {
            Write-Host "   ?? AVISO: $valueName não encontrado" -ForegroundColor Yellow
            $hasWarnings = $true
        }
    }
} else {
    Write-Host "   ?? AVISO: Chave Uninstall não encontrada" -ForegroundColor Yellow
    $hasWarnings = $true
}
Write-Host ""

# ==========================================
# TESTE 4: HKCU - UserPreferences
# ==========================================
Write-Host "4?? Testando HKCU - UserPreferences..." -ForegroundColor Yellow

if (Test-Path $HKCU_USERPREFS) {
    Write-Host "   ? Chave UserPreferences encontrada" -ForegroundColor Green
    
    $values = @{
        "Theme" = "dword"
        "Language" = "string"
        "LastWindow" = "string"
        "RunAtStartup" = "dword"
    }
    
    foreach ($valueName in $values.Keys) {
        try {
            $value = Get-ItemProperty -Path $HKCU_USERPREFS -Name $valueName -ErrorAction Stop
            Write-Host "   ? $valueName : $($value.$valueName)" -ForegroundColor Green
        } catch {
            Write-Host "   ?? AVISO: $valueName não encontrado" -ForegroundColor Yellow
            $hasWarnings = $true
        }
    }
} else {
    Write-Host "   ?? AVISO: Chave UserPreferences não encontrada" -ForegroundColor Yellow
    $hasWarnings = $true
}
Write-Host ""

# ==========================================
# TESTE 5: Validar Caminhos
# ==========================================
Write-Host "5?? Validando caminhos..." -ForegroundColor Yellow

if (Test-Path $HKLM_BASE) {
    try {
        $installPath = (Get-ItemProperty -Path $HKLM_BASE -Name "InstallPath").InstallPath
        $executablePath = (Get-ItemProperty -Path $HKLM_BASE -Name "ExecutablePath").ExecutablePath
        
        if (Test-Path $installPath) {
            Write-Host "   ? InstallPath existe: $installPath" -ForegroundColor Green
        } else {
            Write-Host "   ?? AVISO: InstallPath não existe: $installPath" -ForegroundColor Yellow
            $hasWarnings = $true
        }
        
        if (Test-Path $executablePath) {
            Write-Host "   ? ExecutablePath existe: $executablePath" -ForegroundColor Green
        } else {
            Write-Host "   ?? AVISO: ExecutablePath não existe: $executablePath" -ForegroundColor Yellow
            $hasWarnings = $true
        }
    } catch {
        Write-Host "   ?? AVISO: Erro ao validar caminhos" -ForegroundColor Yellow
        $hasWarnings = $true
    }
}
Write-Host ""

# ==========================================
# TESTE 6: Exportar Registro
# ==========================================
Write-Host "6?? Exportando registro..." -ForegroundColor Yellow

$exportPath = ".\registry-export.txt"

try {
    $output = @"
========================================
EXPORTAÇÃO DO REGISTRO - MH ACESSO
========================================

HKLM - Chave Base:
$(if (Test-Path $HKLM_BASE) { Get-ItemProperty -Path $HKLM_BASE | Format-List | Out-String } else { "Não encontrado" })

HKLM - Settings:
$(if (Test-Path $HKLM_SETTINGS) { Get-ItemProperty -Path $HKLM_SETTINGS | Format-List | Out-String } else { "Não encontrado" })

HKLM - Uninstall:
$(if (Test-Path $HKLM_UNINSTALL) { Get-ItemProperty -Path $HKLM_UNINSTALL | Format-List | Out-String } else { "Não encontrado" })

HKCU - UserPreferences:
$(if (Test-Path $HKCU_USERPREFS) { Get-ItemProperty -Path $HKCU_USERPREFS | Format-List | Out-String } else { "Não encontrado" })
"@
    
    Set-Content -Path $exportPath -Value $output
    Write-Host "   ? Registro exportado para: $exportPath" -ForegroundColor Green
} catch {
    Write-Host "   ?? AVISO: Erro ao exportar registro" -ForegroundColor Yellow
    $hasWarnings = $true
}
Write-Host ""

# ==========================================
# RESULTADO FINAL
# ==========================================
Write-Host "========================================" -ForegroundColor Cyan

if ($hasErrors) {
    Write-Host "? TESTE FALHOU - ERROS ENCONTRADOS" -ForegroundColor Red
    Write-Host "========================================`n" -ForegroundColor Cyan
    Write-Host "Recomendação: Verifique se a aplicação foi instalada corretamente`n" -ForegroundColor Yellow
    exit 1
} elseif ($hasWarnings) {
    Write-Host "?? TESTE PASSOU COM AVISOS" -ForegroundColor Yellow
    Write-Host "========================================`n" -ForegroundColor Cyan
    Write-Host "Algumas chaves opcionais não foram encontradas.`n" -ForegroundColor Yellow
    exit 0
} else {
    Write-Host "? TODOS OS TESTES PASSARAM" -ForegroundColor Green
    Write-Host "========================================`n" -ForegroundColor Cyan
    Write-Host "? Chaves de registro criadas corretamente" -ForegroundColor Green
    Write-Host "? Valores presentes" -ForegroundColor Green
    Write-Host "? Caminhos válidos" -ForegroundColor Green
    Write-Host "? Pronto para usar`n" -ForegroundColor Green
    exit 0
}
