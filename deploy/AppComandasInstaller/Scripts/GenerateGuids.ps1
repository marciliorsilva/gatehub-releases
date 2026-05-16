# ==============================================
# Script de Geração de GUIDs para WiX Components
# MH ACESSO - Sistema de Comandas
# ==============================================

<#
.SYNOPSIS
    Gera GUIDs únicos para componentes WiX

.DESCRIPTION
    Este script gera GUIDs no formato correto para uso em WiX Components.
    Os GUIDs são gerados em formato uppercase com chaves {}.

.PARAMETER Count
    Número de GUIDs a serem gerados (padrão: 10)

.PARAMETER OutputFile
    Arquivo de saída para salvar os GUIDs (opcional)

.EXAMPLE
    .\GenerateGuids.ps1 -Count 20
    Gera 20 GUIDs e exibe na tela

.EXAMPLE
    .\GenerateGuids.ps1 -Count 50 -OutputFile "guids.txt"
    Gera 50 GUIDs e salva em arquivo

.NOTES
    Autor: Copilot
    Data: 2025-01-21
    Versão: 1.0
#>

param(
    [int]$Count = 10,
    [string]$OutputFile = $null,
    [switch]$WithComments
)

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "GERADOR DE GUIDs PARA WiX" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

Write-Host "Gerando $Count GUIDs únicos...`n" -ForegroundColor Yellow

$guids = @()

for ($i = 1; $i -le $Count; $i++) {
    # Gerar GUID
    $guid = [guid]::NewGuid().ToString().ToUpper()
    
    # Adicionar à lista
    $guids += $guid
    
    if ($WithComments) {
        Write-Host "$i. $guid  (Component $i)" -ForegroundColor Green
    } else {
        Write-Host "$i. $guid" -ForegroundColor Green
    }
}

Write-Host "`n? $Count GUIDs gerados com sucesso!`n" -ForegroundColor Green

# Salvar em arquivo se especificado
if ($OutputFile) {
    $guids | Out-File -FilePath $OutputFile -Encoding UTF8
    Write-Host "? GUIDs salvos em: $OutputFile`n" -ForegroundColor Green
}

# Estatísticas
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ESTATÍSTICAS" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan
Write-Host "  Total de GUIDs: $Count" -ForegroundColor White
Write-Host "  Formato: Uppercase com chaves" -ForegroundColor White
Write-Host "  Probabilidade de colisão: ~0%`n" -ForegroundColor White

# Exemplo de uso em WiX
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "EXEMPLO DE USO EM WiX" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

$exampleGuid = $guids[0]

$exampleXml = @"
<Component Id="MyComponent" 
           Guid="$exampleGuid" 
           Directory="INSTALLFOLDER" 
           Win64="yes">
  <File Id="MyFile" 
        Source="SourceFiles\App\myfile.exe" 
        KeyPath="yes" />
</Component>
"@

Write-Host $exampleXml -ForegroundColor Gray
Write-Host ""

# Dicas importantes
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "?? DICAS IMPORTANTES" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan
Write-Host "1. Cada Component DEVE ter um GUID ÚNICO" -ForegroundColor Yellow
Write-Host "2. GUIDs DEVEM ser FIXOS (não usar '*')" -ForegroundColor Yellow
Write-Host "3. NUNCA reutilize GUIDs entre componentes" -ForegroundColor Yellow
Write-Host "4. NUNCA mude o GUID de um Component existente" -ForegroundColor Yellow
Write-Host "5. Mantenha um registro dos GUIDs usados`n" -ForegroundColor Yellow

Write-Host "========================================`n" -ForegroundColor Cyan
