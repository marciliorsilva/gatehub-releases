# ?? Guia Completo - Build do Instalador MSI

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [Pré-requisitos](#pré-requisitos)
2. [Preparação do Build](#preparação-do-build)
3. [Build via Visual Studio](#build-via-visual-studio)
4. [Build via Linha de Comando](#build-via-linha-de-comando)
5. [Estrutura de Output](#estrutura-de-output)
6. [Troubleshooting](#troubleshooting)
7. [Checklist Final](#checklist-final)

---

## ? Pré-requisitos

### 1. WiX Toolset v3.11 (ou superior)

**Download:**
- https://wixtoolset.org/releases/

**Instalação:**
```
1. Baixar WiX v3.11.2 (ou superior)
2. Executar installer (.exe)
3. Reiniciar Visual Studio após instalação
```

**Verificar instalação:**
```powershell
# Verificar se WiX está instalado
where candle
where light

# Deve retornar:
# C:\Program Files (x86)\WiX Toolset v3.11\bin\candle.exe
# C:\Program Files (x86)\WiX Toolset v3.11\bin\light.exe
```

### 2. Visual Studio 2022

**Extensões necessárias:**
- WiX Toolset Visual Studio Extension (se disponível)

**Workloads necessárias:**
- .NET desktop development
- .NET Framework 4.7.2 targeting pack

### 3. .NET 8 SDK

```powershell
# Verificar instalação
dotnet --version
# Deve retornar: 8.0.x
```

---

## ?? Preparação do Build

### Passo 1: Criar Estrutura de Pastas

```powershell
cd AppComandasInstaller

# Criar pastas necessárias
New-Item -ItemType Directory -Path "SourceFiles\Icons" -Force
New-Item -ItemType Directory -Path "SourceFiles\License" -Force
New-Item -ItemType Directory -Path "SourceFiles\App" -Force
```

### Passo 2: Preparar Arquivos da Aplicação

```powershell
# Build da aplicação principal
cd ..\projetoTelasMordenas
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false

# Voltar para instalador
cd ..\AppComandasInstaller
```

### Passo 3: Copiar Arquivos

```powershell
# Executar script de cópia
.\Scripts\CopyFilesToInstaller.ps1
```

**Ou manualmente:**
```powershell
# Copiar executável e DLLs
Copy-Item ..\projetoTelasMordenas\bin\Release\net8.0-windows\win-x64\publish\* `
          SourceFiles\App\ -Recurse -Force

# Copiar ícone
Copy-Item ..\projetoTelasMordenas\ui\public\icon-comanda.ico `
          SourceFiles\Icons\app-icon.ico
```

### Passo 4: Criar Recursos Visuais

```powershell
# Executar script automático
.\Scripts\CreateVisualResources.ps1
```

Isso cria:
- ? Estrutura de pastas
- ? License.rtf (template)
- ? Copia app-icon.ico

**Pendente (criar manualmente):**
- banner.bmp (493x58 pixels) - opcional
- dialog.bmp (493x312 pixels) - opcional

---

## ??? Build via Visual Studio

### Método 1: Visual Studio IDE

#### Passo 1: Abrir Solução

```
File ? Open ? Project/Solution
Navegar até: AppComandasInstaller\AppComandasInstaller.wixproj
```

#### Passo 2: Configurar Build

```
1. Selecionar Configuration: Release
2. Selecionar Platform: x64
```

**Menu superior:**
```
Build ? Configuration Manager
Configuration: Release
Platform: x64
```

#### Passo 3: Build

```
Build ? Build AppComandasInstaller

Ou:

Ctrl + Shift + B
```

#### Passo 4: Verificar Output

```
Output Window (Ctrl + Alt + O)

Build started...
Compiling Product.wxs...
Compiling AppComponents.wxs...
Linking...
Creating MH ACESSO - Sistema de Comandas.msi...
Build succeeded.

MSI Location: C:\...\AppComandasInstaller\bin\x64\Release\MH ACESSO - Sistema de Comandas.msi
```

---

## ?? Build via Linha de Comando

### Método 1: MSBuild (Recomendado)

#### Build Release x64

```powershell
# Navegar para pasta do instalador
cd C:\Users\marci\source\repos\projetoTelasMordenas\AppComandasInstaller

# Build Release
msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64

# Ou verbose
msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64 /v:detailed
```

#### Build Debug x64

```powershell
msbuild AppComandasInstaller.wixproj /p:Configuration=Debug /p:Platform=x64
```

#### Rebuild (Limpar e Buildar)

```powershell
msbuild AppComandasInstaller.wixproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

#### Clean (Limpar Output)

```powershell
msbuild AppComandasInstaller.wixproj /t:Clean /p:Configuration=Release /p:Platform=x64
```

---

### Método 2: Candle + Light (Manual)

#### Etapa 1: Compilar WXS ? WIXOBJ

```powershell
# Candle compila .wxs em .wixobj
candle Product.wxs AppComponents.wxs -out obj\x64\Release\ -ext WixUIExtension -arch x64

# Resultado:
# obj\x64\Release\Product.wixobj
# obj\x64\Release\AppComponents.wixobj
```

#### Etapa 2: Linkar WIXOBJ ? MSI

```powershell
# Light linka .wixobj em .msi
light obj\x64\Release\Product.wixobj obj\x64\Release\AppComponents.wixobj `
      -out "bin\x64\Release\MH ACESSO - Sistema de Comandas.msi" `
      -ext WixUIExtension `
      -cultures:pt-BR `
      -sval

# Resultado:
# bin\x64\Release\MH ACESSO - Sistema de Comandas.msi
```

**Flags importantes:**
- `-ext WixUIExtension`: Inclui extensão de UI
- `-arch x64`: Arquitetura 64-bit
- `-cultures:pt-BR`: Cultura brasileira
- `-sval`: Suprimir validações (ICE)
- `-sw1076`: Suprimir warning 1076

---

## ?? Estrutura de Output

### Após Build Bem-Sucedido

```
AppComandasInstaller/
?
??? bin/
?   ??? x64/
?       ??? Debug/
?       ?   ??? MH ACESSO - Sistema de Comandas.msi ? DEBUG MSI
?       ?
?       ??? Release/
?           ??? MH ACESSO - Sistema de Comandas.msi ? RELEASE MSI (FINAL)
?
??? obj/
?   ??? x64/
?       ??? Debug/
?       ?   ??? Product.wixobj
?       ?   ??? AppComponents.wixobj
?       ?
?       ??? Release/
?           ??? Product.wixobj
?           ??? AppComponents.wixobj
?
??? SourceFiles/
    ??? App/ (arquivos da aplicação)
    ??? Icons/ (app-icon.ico, banner.bmp, dialog.bmp)
    ??? License/ (License.rtf)
```

### Caminho do MSI Final

**Release (recomendado para distribuição):**
```
AppComandasInstaller\bin\x64\Release\MH ACESSO - Sistema de Comandas.msi
```

**Debug (apenas para testes):**
```
AppComandasInstaller\bin\x64\Debug\MH ACESSO - Sistema de Comandas.msi
```

---

## ?? Troubleshooting

### Erro 1: "WiX Toolset not installed"

**Mensagem:**
```
The WiX Toolset v3.11 build tools must be installed to build this project.
```

**Solução:**
1. Baixar WiX v3.11.2: https://wixtoolset.org/releases/
2. Instalar
3. Reiniciar Visual Studio
4. Verificar: `where candle`

---

### Erro 2: "Could not find file SourceFiles\..."

**Mensagem:**
```
error LGHT0103: The system cannot find the file 'SourceFiles\App\projetoTelasMordenas.exe'
```

**Solução:**
```powershell
# 1. Build da aplicação
cd ..\projetoTelasMordenas
dotnet publish -c Release -r win-x64 --self-contained true

# 2. Copiar arquivos
cd ..\AppComandasInstaller
.\Scripts\CopyFilesToInstaller.ps1
```

---

### Erro 3: "The Windows Installer XML source file '...' does not exist"

**Mensagem:**
```
error CNDL0103: The Windows Installer XML source file 'AppComponents.wxs' does not exist
```

**Solução:**
Verificar que AppComponents.wxs está na pasta do projeto:
```powershell
Test-Path AppComponents.wxs
# Deve retornar: True
```

---

### Erro 4: "License.rtf not found"

**Mensagem:**
```
error LGHT0103: The system cannot find the file 'SourceFiles\License\License.rtf'
```

**Solução:**
```powershell
.\Scripts\CreateVisualResources.ps1
```

Ou criar manualmente:
```powershell
New-Item -ItemType Directory -Path "SourceFiles\License" -Force
# Criar License.rtf com WordPad
```

---

### Erro 5: "ICE" Errors/Warnings

**Mensagem:**
```
warning LGHT1076: ICE61: Component 'X' has KeyPath pointing to...
```

**Solução:**
Já configurado para suprimir ICEs comuns. Se aparecer:
```xml
<!-- No .wixproj -->
<SuppressIces>ICE61;ICE69;ICE80</SuppressIces>
```

---

### Erro 6: Platform Mismatch

**Mensagem:**
```
error MSB4126: The specified solution configuration "Release|Any CPU" is invalid
```

**Solução:**
Usar Platform correta:
```powershell
msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64
```

---

## ? Checklist Final

### Antes do Build

- [ ] WiX Toolset instalado
- [ ] Visual Studio 2022 instalado
- [ ] .NET 8 SDK instalado
- [ ] Aplicação buildada (`dotnet publish`)
- [ ] Arquivos copiados para SourceFiles/
- [ ] app-icon.ico existe
- [ ] License.rtf existe
- [ ] Product.wxs sem erros
- [ ] AppComponents.wxs sem erros

### Durante o Build

- [ ] Nenhum erro de compilação
- [ ] Warnings aceitáveis (ICE)
- [ ] MSI gerado com sucesso

### Após o Build

- [ ] MSI existe em bin\x64\Release\
- [ ] Tamanho do MSI razoável (< 200 MB)
- [ ] MSI pode ser executado
- [ ] Instalação funciona
- [ ] Aplicação inicia após instalação

---

## ?? Scripts de Build Automatizado

### Script PowerShell Completo

```powershell
# BuildInstaller.ps1
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "BUILD DO INSTALADOR MH ACESSO" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

# 1. Build da aplicação
Write-Host "1. Building aplicação..." -ForegroundColor Yellow
cd ..\projetoTelasMordenas
dotnet publish -c Release -r win-x64 --self-contained true
if ($LASTEXITCODE -ne 0) {
    Write-Host "? Erro ao buildar aplicação" -ForegroundColor Red
    exit 1
}
Write-Host "? Aplicação buildada`n" -ForegroundColor Green

# 2. Voltar para instalador
cd ..\AppComandasInstaller

# 3. Copiar arquivos
Write-Host "2. Copiando arquivos..." -ForegroundColor Yellow
.\Scripts\CopyFilesToInstaller.ps1
Write-Host "? Arquivos copiados`n" -ForegroundColor Green

# 4. Criar recursos visuais
Write-Host "3. Criando recursos visuais..." -ForegroundColor Yellow
.\Scripts\CreateVisualResources.ps1
Write-Host "? Recursos criados`n" -ForegroundColor Green

# 5. Build do MSI
Write-Host "4. Building instalador..." -ForegroundColor Yellow
msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64
if ($LASTEXITCODE -ne 0) {
    Write-Host "? Erro ao buildar instalador" -ForegroundColor Red
    exit 1
}
Write-Host "? Instalador buildado`n" -ForegroundColor Green

# 6. Exibir resultado
$msiPath = "bin\x64\Release\MH ACESSO - Sistema de Comandas.msi"
if (Test-Path $msiPath) {
    $msiSize = (Get-Item $msiPath).Length / 1MB
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "? BUILD BEM-SUCEDIDO!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "MSI: $msiPath" -ForegroundColor White
    Write-Host "Tamanho: $([math]::Round($msiSize, 2)) MB`n" -ForegroundColor White
} else {
    Write-Host "? MSI não foi gerado!" -ForegroundColor Red
    exit 1
}
```

**Salvar como:** `BuildInstaller.ps1`

**Executar:**
```powershell
.\BuildInstaller.ps1
```

---

## ?? Comandos Rápidos

### Build Completo (One-liner)

```powershell
cd C:\Users\marci\source\repos\projetoTelasMordenas\projetoTelasMordenas ; dotnet publish -c Release -r win-x64 --self-contained true ; cd ..\AppComandasInstaller ; .\Scripts\CopyFilesToInstaller.ps1 ; msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64
```

### Build Apenas MSI

```powershell
cd C:\Users\marci\source\repos\projetoTelasMordenas\AppComandasInstaller ; msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64
```

### Rebuild Completo

```powershell
cd C:\Users\marci\source\repos\projetoTelasMordenas\AppComandasInstaller ; msbuild AppComandasInstaller.wixproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
