# ==============================================
# Script de Teste de Atalhos
# MH ACESSO - Sistema de Comandas
# ==============================================

<#
.SYNOPSIS
    Testa a criação e funcionalidade dos atalhos

.DESCRIPTION
    Verifica se os atalhos foram criados corretamente após instalação

.EXAMPLE
    .\TestShortcuts.ps1
    Testa todos os atalhos

.NOTES
    Autor: Copilot
    Data: 2025-01-21
    Versão: 1.0
#>

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "TESTE DE ATALHOS - MH ACESSO" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

$hasErrors = $false
$hasWarnings = $false

# ==========================================
# TESTE 1: Atalho Menu Iniciar
# ==========================================
Write-Host "1?? Testando atalho Menu Iniciar..." -ForegroundColor Yellow

$startMenuPath = "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\MH ACESSO\MH ACESSO.lnk"

if (Test-Path $startMenuPath) {
    Write-Host "   ? Atalho encontrado: $startMenuPath" -ForegroundColor Green
    
    # Verificar target do atalho
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($startMenuPath)
    
    Write-Host "   ?? Target: $($shortcut.TargetPath)" -ForegroundColor Gray
    Write-Host "   ?? WorkingDirectory: $($shortcut.WorkingDirectory)" -ForegroundColor Gray
    Write-Host "   ?? IconLocation: $($shortcut.IconLocation)`n" -ForegroundColor Gray
    
    # Verificar se executável existe
    if (-not (Test-Path $shortcut.TargetPath)) {
        Write-Host "   ? ERRO: Executável não encontrado!" -ForegroundColor Red
        Write-Host "      Esperado: $($shortcut.TargetPath)`n" -ForegroundColor Red
        $hasErrors = $true
    }
} else {
    Write-Host "   ? ERRO: Atalho Menu Iniciar não encontrado!" -ForegroundColor Red
    Write-Host "      Esperado em: $startMenuPath`n" -ForegroundColor Red
    $hasErrors = $true
}

# ==========================================
# TESTE 2: Atalho Desktop
# ==========================================
Write-Host "2?? Testando atalho Desktop..." -ForegroundColor Yellow

$desktopPath = "$env:Public\Desktop\MH ACESSO.lnk"

if (Test-Path $desktopPath) {
    Write-Host "   ? Atalho encontrado: $desktopPath" -ForegroundColor Green
    
    # Verificar target do atalho
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($desktopPath)
    
    Write-Host "   ?? Target: $($shortcut.TargetPath)" -ForegroundColor Gray
    Write-Host "   ?? WorkingDirectory: $($shortcut.WorkingDirectory)" -ForegroundColor Gray
    Write-Host "   ?? IconLocation: $($shortcut.IconLocation)`n" -ForegroundColor Gray
    
    # Verificar se executável existe
    if (-not (Test-Path $shortcut.TargetPath)) {
        Write-Host "   ? ERRO: Executável não encontrado!" -ForegroundColor Red
        Write-Host "      Esperado: $($shortcut.TargetPath)`n" -ForegroundColor Red
        $hasErrors = $true
    }
} else {
    Write-Host "   ?? AVISO: Atalho Desktop não encontrado" -ForegroundColor Yellow
    Write-Host "      (Pode ter sido desmarcado durante instalação)`n" -ForegroundColor Yellow
    $hasWarnings = $true
}

# ==========================================
# TESTE 3: Entradas de Registro
# ==========================================
Write-Host "3?? Testando entradas de registro..." -ForegroundColor Yellow

$regPath = "HKCU:\Software\MH ACESSO\Sistema de Comandas"

if (Test-Path $regPath) {
    Write-Host "   ? Chave de registro encontrada" -ForegroundColor Green
    
    # Verificar valores
    $installed = Get-ItemProperty -Path $regPath -Name "installed" -ErrorAction SilentlyContinue
    $desktopShortcut = Get-ItemProperty -Path $regPath -Name "desktopShortcut" -ErrorAction SilentlyContinue
    
    if ($installed) {
        Write-Host "   ? Valor 'installed' encontrado: $($installed.installed)" -ForegroundColor Green
    } else {
        Write-Host "   ? ERRO: Valor 'installed' não encontrado!" -ForegroundColor Red
        $hasErrors = $true
    }
    
    if ($desktopShortcut) {
        Write-Host "   ? Valor 'desktopShortcut' encontrado: $($desktopShortcut.desktopShortcut)`n" -ForegroundColor Green
    } else {
        Write-Host "   ?? AVISO: Valor 'desktopShortcut' não encontrado`n" -ForegroundColor Yellow
        $hasWarnings = $true
    }
} else {
    Write-Host "   ? ERRO: Chave de registro não encontrada!" -ForegroundColor Red
    Write-Host "      Esperado em: $regPath`n" -ForegroundColor Red
    $hasErrors = $true
}

# ==========================================
# TESTE 4: Ícone
# ==========================================
Write-Host "4?? Testando ícone..." -ForegroundColor Yellow

if (Test-Path $startMenuPath) {
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($startMenuPath)
    
    $iconPath = $shortcut.IconLocation -replace ",\d+$"  # Remove índice
    
    if (Test-Path $iconPath) {
        Write-Host "   ? Ícone encontrado: $iconPath`n" -ForegroundColor Green
    } else {
        Write-Host "   ?? AVISO: Ícone não encontrado: $iconPath" -ForegroundColor Yellow
        Write-Host "      (Pode estar embutido no executável)`n" -ForegroundColor Yellow
        $hasWarnings = $true
    }
}

# ==========================================
# TESTE 5: Pasta Menu Iniciar
# ==========================================
Write-Host "5?? Testando pasta Menu Iniciar..." -ForegroundColor Yellow

$menuFolder = "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\MH ACESSO"

if (Test-Path $menuFolder) {
    Write-Host "   ? Pasta encontrada: $menuFolder" -ForegroundColor Green
    
    # Listar arquivos na pasta
    $files = Get-ChildItem $menuFolder
    Write-Host "   ?? Arquivos na pasta: $($files.Count)" -ForegroundColor Gray
    foreach ($file in $files) {
        Write-Host "      - $($file.Name)" -ForegroundColor Gray
    }
    Write-Host ""
} else {
    Write-Host "   ? ERRO: Pasta Menu Iniciar não encontrada!" -ForegroundColor Red
    Write-Host "      Esperado em: $menuFolder`n" -ForegroundColor Red
    $hasErrors = $true
}

# ==========================================
# TESTE 6: Testar Execução
# ==========================================
Write-Host "6?? Testando execução do atalho..." -ForegroundColor Yellow

if (Test-Path $startMenuPath) {
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($startMenuPath)
    
    if (Test-Path $shortcut.TargetPath) {
        Write-Host "   ? Executável acessível" -ForegroundColor Green
        Write-Host "   ?? Pronto para executar`n" -ForegroundColor Gray
        
        $response = Read-Host "   Deseja executar a aplicação? (s/n)"
        if ($response -eq 's' -or $response -eq 'S') {
            Write-Host "   ? Iniciando aplicação..." -ForegroundColor Cyan
            Start-Process $shortcut.TargetPath
            Write-Host "   ? Aplicação iniciada`n" -ForegroundColor Green
        }
    } else {
        Write-Host "   ? ERRO: Executável não acessível!" -ForegroundColor Red
        $hasErrors = $true
    }
}

# ==========================================
# RESULTADO FINAL
# ==========================================
Write-Host "========================================" -ForegroundColor Cyan

if ($hasErrors) {
    Write-Host "? TESTE FALHOU - ERROS ENCONTRADOS" -ForegroundColor Red
    Write-Host "========================================`n" -ForegroundColor Cyan
    Write-Host "Recomendação: Reinstale a aplicação`n" -ForegroundColor Yellow
    exit 1
} elseif ($hasWarnings) {
    Write-Host "?? TESTE PASSOU COM AVISOS" -ForegroundColor Yellow
    Write-Host "========================================`n" -ForegroundColor Cyan
    exit 0
} else {
    Write-Host "? TODOS OS TESTES PASSARAM" -ForegroundColor Green
    Write-Host "========================================`n" -ForegroundColor Cyan
    Write-Host "? Atalhos criados corretamente" -ForegroundColor Green
    Write-Host "? Registro configurado" -ForegroundColor Green
    Write-Host "? Ícone configurado" -ForegroundColor Green
    Write-Host "? Pronto para usar`n" -ForegroundColor Green
    exit 0
}
