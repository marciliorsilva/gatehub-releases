# ==============================================
# Script de Validação de Componentes WiX
# MH ACESSO - Sistema de Comandas
# ==============================================

<#
.SYNOPSIS
    Valida componentes e GUIDs em arquivos WiX

.DESCRIPTION
    Verifica:
    - Duplicação de GUIDs
    - Componentes sem KeyPath
    - GUIDs em formato inválido
    - Organização de ComponentGroups

.PARAMETER WxsFile
    Arquivo WiX para validar (padrão: AppComponents.wxs)

.EXAMPLE
    .\ValidateComponents.ps1
    Valida AppComponents.wxs

.EXAMPLE
    .\ValidateComponents.ps1 -WxsFile "Product.wxs"
    Valida Product.wxs

.NOTES
    Autor: Copilot
    Data: 2025-01-21
    Versão: 1.0
#>

param(
    [string]$WxsFile = "AppComponents.wxs",
    [switch]$Verbose
)

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "VALIDADOR DE COMPONENTES WiX" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

# Verificar se arquivo existe
if (-not (Test-Path $WxsFile)) {
    Write-Host "? Erro: Arquivo não encontrado: $WxsFile`n" -ForegroundColor Red
    exit 1
}

Write-Host "?? Validando: $WxsFile`n" -ForegroundColor White

# Ler conteúdo do arquivo
$content = Get-Content $WxsFile -Raw

# Extrair GUIDs
$guidPattern = '[0-9A-F]{8}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{12}'
$guids = [regex]::Matches($content, $guidPattern)

Write-Host "?? Análise:" -ForegroundColor Yellow
Write-Host "  GUIDs encontrados: $($guids.Count)`n" -ForegroundColor Gray

# ==========================================
# VALIDAÇÃO 1: GUIDs Duplicados
# ==========================================
Write-Host "1?? Verificando GUIDs duplicados..." -ForegroundColor Yellow

$guidList = @()
$duplicates = @()

foreach ($match in $guids) {
    $guid = $match.Value
    if ($guidList -contains $guid) {
        $duplicates += $guid
    } else {
        $guidList += $guid
    }
}

if ($duplicates.Count -gt 0) {
    Write-Host "   ? ERRO: GUIDs duplicados encontrados!" -ForegroundColor Red
    $duplicates | Select-Object -Unique | ForEach-Object {
        Write-Host "      - $_" -ForegroundColor Red
    }
    Write-Host ""
    $hasErrors = $true
} else {
    Write-Host "   ? Nenhum GUID duplicado`n" -ForegroundColor Green
}

# ==========================================
# VALIDAÇÃO 2: Formato de GUIDs
# ==========================================
Write-Host "2?? Verificando formato de GUIDs..." -ForegroundColor Yellow

$invalidFormat = @()

foreach ($match in $guids) {
    $guid = $match.Value
    # Verificar se está em uppercase
    if ($guid -cne $guid.ToUpper()) {
        $invalidFormat += $guid
    }
}

if ($invalidFormat.Count -gt 0) {
    Write-Host "   ?? AVISO: GUIDs não estão em UPPERCASE:" -ForegroundColor Yellow
    $invalidFormat | ForEach-Object {
        Write-Host "      - $_" -ForegroundColor Yellow
    }
    Write-Host "   Recomendação: Use GUIDs em UPPERCASE`n" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "   ? Todos os GUIDs estão em UPPERCASE`n" -ForegroundColor Green
}

# ==========================================
# VALIDAÇÃO 3: Componentes sem KeyPath
# ==========================================
Write-Host "3?? Verificando KeyPath em Components..." -ForegroundColor Yellow

# Extrair todos os Components
$componentPattern = '<Component[^>]+Id="([^"]+)"[^>]*>'
$components = [regex]::Matches($content, $componentPattern)

$componentsWithoutKeyPath = @()

foreach ($match in $components) {
    $componentId = $match.Groups[1].Value
    
    # Buscar o componente completo
    $componentStart = $match.Index
    $componentEnd = $content.IndexOf('</Component>', $componentStart)
    
    if ($componentEnd -gt $componentStart) {
        $componentBlock = $content.Substring($componentStart, $componentEnd - $componentStart)
        
        # Verificar se tem KeyPath="yes"
        if ($componentBlock -notmatch 'KeyPath="yes"') {
            $componentsWithoutKeyPath += $componentId
        }
    }
}

if ($componentsWithoutKeyPath.Count -gt 0) {
    Write-Host "   ?? AVISO: Components sem KeyPath definido:" -ForegroundColor Yellow
    $componentsWithoutKeyPath | ForEach-Object {
        Write-Host "      - $_" -ForegroundColor Yellow
    }
    Write-Host "   Recomendação: Todo Component deve ter um KeyPath`n" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "   ? Todos os Components têm KeyPath`n" -ForegroundColor Green
}

# ==========================================
# VALIDAÇÃO 4: Win64 Attribute
# ==========================================
Write-Host "4?? Verificando atributo Win64..." -ForegroundColor Yellow

$componentsWithoutWin64 = @()

foreach ($match in $components) {
    $componentId = $match.Groups[1].Value
    $componentTag = $match.Value
    
    if ($componentTag -notmatch 'Win64="yes"') {
        $componentsWithoutWin64 += $componentId
    }
}

if ($componentsWithoutWin64.Count -gt 0) {
    Write-Host "   ?? AVISO: Components sem Win64='yes':" -ForegroundColor Yellow
    $componentsWithoutWin64 | ForEach-Object {
        Write-Host "      - $_" -ForegroundColor Yellow
    }
    Write-Host "   Recomendação: Use Win64='yes' para plataforma x64`n" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    Write-Host "   ? Todos os Components têm Win64='yes'`n" -ForegroundColor Green
}

# ==========================================
# VALIDAÇÃO 5: ComponentGroups
# ==========================================
Write-Host "5?? Verificando ComponentGroups..." -ForegroundColor Yellow

$componentGroupPattern = '<ComponentGroup[^>]+Id="([^"]+)"[^>]*>'
$componentGroups = [regex]::Matches($content, $componentGroupPattern)

Write-Host "   ?? ComponentGroups encontrados: $($componentGroups.Count)" -ForegroundColor Gray

if ($componentGroups.Count -eq 0) {
    Write-Host "   ?? AVISO: Nenhum ComponentGroup encontrado" -ForegroundColor Yellow
    Write-Host "   Recomendação: Organize Components em ComponentGroups`n" -ForegroundColor Yellow
    $hasWarnings = $true
} else {
    foreach ($match in $componentGroups) {
        $groupId = $match.Groups[1].Value
        Write-Host "      - $groupId" -ForegroundColor Gray
    }
    Write-Host "   ? ComponentGroups organizados`n" -ForegroundColor Green
}

# ==========================================
# ESTATÍSTICAS
# ==========================================
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ESTATÍSTICAS" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

Write-Host "  Components:       $($components.Count)" -ForegroundColor White
Write-Host "  ComponentGroups:  $($componentGroups.Count)" -ForegroundColor White
Write-Host "  GUIDs únicos:     $($guidList.Count)" -ForegroundColor White
Write-Host "  GUIDs duplicados: $($duplicates.Count)" -ForegroundColor White

# ==========================================
# RESULTADO FINAL
# ==========================================
Write-Host "`n========================================" -ForegroundColor Cyan

if ($hasErrors) {
    Write-Host "? VALIDAÇÃO FALHOU - ERROS ENCONTRADOS" -ForegroundColor Red
    Write-Host "========================================`n" -ForegroundColor Cyan
    exit 1
} elseif ($hasWarnings) {
    Write-Host "?? VALIDAÇÃO PASSOU COM AVISOS" -ForegroundColor Yellow
    Write-Host "========================================`n" -ForegroundColor Cyan
    Write-Host "Recomenda-se corrigir os avisos antes de buildar.`n" -ForegroundColor Yellow
    exit 0
} else {
    Write-Host "? VALIDAÇÃO BEM-SUCEDIDA - SEM PROBLEMAS" -ForegroundColor Green
    Write-Host "========================================`n" -ForegroundColor Cyan
    exit 0
}
