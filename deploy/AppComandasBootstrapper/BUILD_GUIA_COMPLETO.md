# ?? Guia Completo de Build do Bootstrapper

## App Comandas - Setup.exe

---

## ?? Pré-requisitos

### 1. Software Necessário

| Software | Versão | Download | Obrigatório |
|----------|--------|----------|-------------|
| **Visual Studio 2022** | 17.x | https://visualstudio.microsoft.com/ | ? Sim |
| **WiX Toolset v3.11** | 3.11.x | https://github.com/wixtoolset/wix3/releases | ? Sim |
| **WiX Toolset VS Extension** | 3.11.x | Extensions ? Manage Extensions | ? Sim |
| **.NET 8 SDK** | 8.0.x | https://dotnet.microsoft.com/download | ? Sim |

### 2. Pacotes de Pré-requisitos

**Localização:** `AppComandasBootstrapper\Packages\`

| Arquivo | Tamanho | Download |
|---------|---------|----------|
| **dotnet-runtime-8.0.22-win-x64.exe** | ~28 MB | https://dotnet.microsoft.com/download/dotnet/8.0 |
| **MicrosoftEdgeWebview2Setup.exe** | ~1.6 MB | https://developer.microsoft.com/microsoft-edge/webview2/ |
| **SqlLocalDB.msi** (opcional) | ~63 MB | https://www.microsoft.com/sql-server/sql-server-downloads |

### 3. MSI da Aplicação

**Localização:** `..\AppComandasInstaller\bin\Release\MH ACESSO - Sistema de Comandas.msi`

**Como obter:**
```powershell
cd ..\AppComandasInstaller
.\BuildInstaller.ps1 -Configuration Release
```

### 4. Arquivos de Recursos

**Localização:** `AppComandasBootstrapper\Resources\`

| Arquivo | Tamanho | Descrição |
|---------|---------|-----------|
| **License.rtf** | ~5 KB | Termos de licença (RTF) |
| **logo.png** | ~50 KB | Logo 500x75 pixels |
| **app-icon.ico** | ~100 KB | Ícone do Setup.exe |

---

## ?? Método 1: Build pelo Visual Studio

### Passo 1: Abrir Solução

```
1. Abrir Visual Studio 2022
2. File ? Open ? Project/Solution
3. Navegar até: AppComandasBootstrapper\AppComandasBootstrapper.wixproj
4. Clicar em [Open]
```

### Passo 2: Configurar Build

```
1. Barra de ferramentas:
   ?? Configuração: Release
   ?? Plataforma: x64

2. Ou via menu:
   Build ? Configuration Manager
   ?? Active solution configuration: Release
   ?? Active solution platform: x64
```

### Passo 3: Verificar Referências

```
Solution Explorer:
?? AppComandasBootstrapper
    ?? References
    ?   ?? WixBalExtension ?
    ?   ?? WixUtilExtension ?
    ?? Bundle.wxs
    ?? Resources
        ?? License.rtf
        ?? logo.png
        ?? app-icon.ico
```

### Passo 4: Build

**Opção A: Atalho de Teclado**
```
F6 ou Ctrl+Shift+B
```

**Opção B: Menu**
```
Build ? Build Solution
```

**Opção C: Botão direito**
```
Solution Explorer ? Botão direito em projeto ? Build
```

### Passo 5: Verificar Output

**Output Window:**
```
Build started...
1>------ Build started: Project: AppComandasBootstrapper, Configuration: Release x64 ------
1>  Building Bundle.wxs
1>  Linking...
1>  AppComandasSetup.exe created successfully.
========== Build: 1 succeeded, 0 failed, 0 up-to-date, 0 skipped ==========
```

**Arquivo gerado:**
```
AppComandasBootstrapper\bin\Release\AppComandasSetup.exe
```

---

## ?? Método 2: Build via Linha de Comando

### Opção A: PowerShell Script (Recomendado)

**Localização:** `AppComandasBootstrapper\BuildBootstrapper.ps1`

#### Build Release:
```powershell
cd AppComandasBootstrapper
.\BuildBootstrapper.ps1
```

#### Build Debug:
```powershell
.\BuildBootstrapper.ps1 -Configuration Debug
```

#### Rebuild (limpar + build):
```powershell
.\BuildBootstrapper.ps1 -Rebuild
```

#### Apenas limpar:
```powershell
.\BuildBootstrapper.ps1 -Clean
```

**Output do script:**
```
????????????????????????????????????????????????????????????
 ?? VALIDAÇÕES PRÉ-BUILD
????????????????????????????????????????????????????????????

??  Verificando WiX Toolset...
? WiX Toolset encontrado
??  Verificando Bundle.wxs...
? Bundle.wxs encontrado
??  Verificando arquivos de recursos...
? Todos os arquivos de recursos encontrados
??  Verificando MSI da aplicação...
? MSI da aplicação encontrado

????????????????????????????????????????????????????????????
 ?? INICIANDO BUILD - CONFIGURAÇÃO: Release
????????????????????????????????????????????????????????????

??  Executando MSBuild...
Build succeeded.
? Build concluído com sucesso!

????????????????????????????????????????????????????????????
 ? VERIFICANDO OUTPUT
????????????????????????????????????????????????????????????

? Setup.exe gerado com sucesso!

?? ARQUIVO GERADO:
   Caminho: AppComandasBootstrapper\bin\Release\AppComandasSetup.exe
   Tamanho: 112.5 MB
   Data: 21/01/2025 14:30:00

? Configuração: Release
? Plataforma: x64
? Output: AppComandasBootstrapper\bin\Release\AppComandasSetup.exe

?? BUILD CONCLUÍDO COM SUCESSO!
```

---

### Opção B: MSBuild Direto

**Comando básico:**
```powershell
cd AppComandasBootstrapper
msbuild AppComandasBootstrapper.wixproj /p:Configuration=Release /p:Platform=x64
```

**Com mais detalhes:**
```powershell
msbuild AppComandasBootstrapper.wixproj `
  /p:Configuration=Release `
  /p:Platform=x64 `
  /t:Build `
  /v:detailed `
  /nologo
```

**Rebuild (limpar + build):**
```powershell
msbuild AppComandasBootstrapper.wixproj `
  /p:Configuration=Release `
  /p:Platform=x64 `
  /t:Rebuild
```

**Apenas limpar:**
```powershell
msbuild AppComandasBootstrapper.wixproj `
  /p:Configuration=Release `
  /p:Platform=x64 `
  /t:Clean
```

---

### Opção C: Candle + Light (Manual)

**Etapa 1: Compilar (Candle)**
```powershell
cd AppComandasBootstrapper

candle.exe Bundle.wxs `
  -out obj\Release\Bundle.wixobj `
  -ext WixBalExtension `
  -ext WixUtilExtension `
  -dConfiguration=Release `
  -arch x64
```

**Etapa 2: Linkar (Light)**
```powershell
light.exe obj\Release\Bundle.wixobj `
  -out bin\Release\AppComandasSetup.exe `
  -ext WixBalExtension `
  -ext WixUtilExtension `
  -cultures:pt-BR `
  -sice:ICE61
```

---

## ?? Estrutura de Arquivos

### Antes do Build

```
AppComandasBootstrapper/
??? Bundle.wxs                              ? Obrigatório
??? AppComandasBootstrapper.wixproj         ? Obrigatório
??? BuildBootstrapper.ps1                   ??  Opcional (recomendado)
??? Resources/
?   ??? License.rtf                         ? Obrigatório
?   ??? logo.png                            ??  Opcional
?   ??? app-icon.ico                        ??  Opcional
??? Packages/
    ??? dotnet-runtime-8.0.22-win-x64.exe   ? Obrigatório
    ??? MicrosoftEdgeWebview2Setup.exe      ? Obrigatório
    ??? SqlLocalDB.msi                      ??  Opcional
```

### Depois do Build

```
AppComandasBootstrapper/
??? ... (arquivos anteriores)
??? bin/
?   ??? Release/
?       ??? AppComandasSetup.exe            ? ARQUIVO FINAL ??
?       ??? AppComandasSetup.wixpdb         (debug info)
??? obj/
    ??? Release/
        ??? Bundle.wixobj
        ??? *.cache
        ??? *.log
```

---

## ?? Arquivo Final Gerado

### Informações

**Nome:** `AppComandasSetup.exe`

**Localização:** `AppComandasBootstrapper\bin\Release\AppComandasSetup.exe`

**Tamanho:** ~100-120 MB (depende dos pacotes incluídos)

**Tipo:** Windows Installer Bundle (Burn)

**Plataforma:** x64

**Conteúdo:**
- ? .NET Runtime 8.0 x64 (~28 MB)
- ? WebView2 Runtime (~1.6 MB)
- ? SQL LocalDB (~63 MB, se incluído)
- ? App Comandas MSI (~20 MB)
- ? UI do instalador
- ? Lógica de detecção
- ? Sistema de rollback

---

## ? Verificação do Build

### 1. Arquivo Existe?

```powershell
Test-Path "AppComandasBootstrapper\bin\Release\AppComandasSetup.exe"
# Resultado: True
```

### 2. Tamanho Correto?

```powershell
$file = Get-Item "AppComandasBootstrapper\bin\Release\AppComandasSetup.exe"
$sizeMB = [math]::Round($file.Length / 1MB, 2)
Write-Host "Tamanho: $sizeMB MB"
# Esperado: 100-120 MB
```

### 3. Versão Correta?

```powershell
$versionInfo = (Get-Item "AppComandasBootstrapper\bin\Release\AppComandasSetup.exe").VersionInfo
Write-Host "Versão: $($versionInfo.FileVersion)"
# Esperado: 1.0.0.0 (ou versão atual)
```

### 4. Assinatura Digital (se aplicável)

```powershell
$signature = Get-AuthenticodeSignature "AppComandasBootstrapper\bin\Release\AppComandasSetup.exe"
Write-Host "Status: $($signature.Status)"
# Esperado: Valid (se assinado) ou NotSigned
```

---

## ?? Teste do Instalador

### Teste Básico

```powershell
# Executar instalador
.\bin\Release\AppComandasSetup.exe

# Ou com log
.\bin\Release\AppComandasSetup.exe /log "%TEMP%\setup.log"
```

### Teste em Modo Silencioso

```powershell
# Instalação silenciosa
.\bin\Release\AppComandasSetup.exe /quiet /norestart

# Desinstalação silenciosa
.\bin\Release\AppComandasSetup.exe /uninstall /quiet /norestart
```

### Verificar Logs

```powershell
# Abrir logs
notepad "$env:TEMP\*.log"

# Ou procurar logs do Burn
Get-ChildItem "$env:TEMP" -Filter "*Burn*.log" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
```

---

## ?? Troubleshooting

### Erro: WiX Toolset não encontrado

**Problema:**
```
Error: The WiX Toolset v3.11 build tools must be installed
```

**Solução:**
1. Baixar WiX Toolset: https://github.com/wixtoolset/wix3/releases
2. Instalar `wix311.exe`
3. Reiniciar Visual Studio
4. Verificar: `C:\Program Files (x86)\WiX Toolset v3.11\bin`

---

### Erro: MSBuild não encontrado

**Problema:**
```
MSBuild não encontrado!
```

**Solução:**
```powershell
# Instalar Visual Studio Build Tools
winget install Microsoft.VisualStudio.2022.BuildTools

# Ou abrir Visual Studio Installer
# Modificar ? Selecionar ".NET desktop development"
```

---

### Erro: Bundle.wxs com erros

**Problema:**
```
Error CNDL0104: Not a valid source file; detail: The file is empty
```

**Solução:**
1. Verificar encoding do Bundle.wxs (UTF-8 sem BOM)
2. Verificar XML bem formado
3. Validar namespaces:
   ```xml
   xmlns="http://schemas.microsoft.com/wix/2006/wi"
   xmlns:bal="http://schemas.microsoft.com/wix/BalExtension"
   xmlns:util="http://schemas.microsoft.com/wix/UtilExtension"
   ```

---

### Erro: Pacotes não encontrados

**Problema:**
```
Error LGHT0103: The system cannot find the file 'Packages\dotnet-runtime-8.0.22-win-x64.exe'
```

**Solução:**
1. Baixar pacotes faltantes (ver seção Pré-requisitos)
2. Colocar em `AppComandasBootstrapper\Packages\`
3. Verificar nomes exatos dos arquivos

---

### Erro: MSI não encontrado

**Problema:**
```
Error LGHT0103: The system cannot find the file '..\AppComandasInstaller\bin\Release\...'
```

**Solução:**
```powershell
# Build do MSI primeiro
cd ..\AppComandasInstaller
.\BuildInstaller.ps1 -Configuration Release

# Verificar que MSI foi gerado
Test-Path "bin\Release\MH ACESSO - Sistema de Comandas.msi"
```

---

### Aviso: ICE61

**Problema:**
```
warning LGHT1076: ICE61: This product should remove only older versions of itself.
```

**Solução:**
- Aviso seguro, pode ignorar
- Ou suprimir: `/sice:ICE61` no comando light.exe

---

## ?? Checklist de Build

### Antes do Build

- [ ] WiX Toolset v3.11 instalado
- [ ] Visual Studio 2022 instalado
- [ ] .NET 8 SDK instalado
- [ ] Bundle.wxs presente e válido
- [ ] AppComandasBootstrapper.wixproj presente
- [ ] Resources/License.rtf criado
- [ ] Resources/logo.png criado (opcional)
- [ ] Resources/app-icon.ico criado (opcional)
- [ ] Packages/dotnet-runtime-8.0.22-win-x64.exe baixado
- [ ] Packages/MicrosoftEdgeWebview2Setup.exe baixado
- [ ] MSI da aplicação buildado (..\AppComandasInstaller\bin\Release\*.msi)

### Durante o Build

- [ ] Configuração: Release
- [ ] Plataforma: x64
- [ ] Build sem erros
- [ ] Build sem warnings críticos

### Depois do Build

- [ ] AppComandasSetup.exe gerado
- [ ] Tamanho ~100-120 MB
- [ ] Versão correta (1.0.0.0)
- [ ] Teste de instalação funciona
- [ ] Teste de desinstalação funciona
- [ ] Rollback funciona em caso de erro
- [ ] Logs gerados corretamente

---

## ?? Distribuição

### 1. Assinar Digitalmente (Recomendado)

```powershell
# Com certificado PFX
signtool sign `
  /f "certificado.pfx" `
  /p "senha" `
  /t http://timestamp.digicert.com `
  /fd SHA256 `
  "bin\Release\AppComandasSetup.exe"
```

### 2. Verificar Assinatura

```powershell
Get-AuthenticodeSignature "bin\Release\AppComandasSetup.exe"
```

### 3. Criar Hash (Opcional)

```powershell
# SHA256
Get-FileHash "bin\Release\AppComandasSetup.exe" -Algorithm SHA256 | `
  Format-List Hash
```

### 4. Compactar (Opcional)

```powershell
# ZIP
Compress-Archive `
  -Path "bin\Release\AppComandasSetup.exe" `
  -DestinationPath "AppComandasSetup-v1.0.0.zip"
```

---

## ?? Resumo

| Item | Valor |
|------|-------|
| **Projeto** | AppComandasBootstrapper.wixproj |
| **Arquivo Principal** | Bundle.wxs |
| **Output** | AppComandasSetup.exe |
| **Localização** | bin\Release\AppComandasSetup.exe |
| **Tamanho** | ~100-120 MB |
| **Plataforma** | x64 |
| **Configuração** | Release |
| **Tipo** | Windows Installer Bundle (Burn) |

### Build via Visual Studio

```
1. Abrir AppComandasBootstrapper.wixproj
2. Configurar: Release | x64
3. Build ? Build Solution (F6)
4. Output: bin\Release\AppComandasSetup.exe
```

### Build via PowerShell

```powershell
cd AppComandasBootstrapper
.\BuildBootstrapper.ps1
# Output: bin\Release\AppComandasSetup.exe
```

### Build via MSBuild

```powershell
msbuild AppComandasBootstrapper.wixproj /p:Configuration=Release /p:Platform=x64
```

---

**? PROJETO FINALIZADO E PRONTO PARA BUILD!**

**Arquivo Final:** `AppComandasSetup.exe` (~100-120 MB)  
**Localização:** `AppComandasBootstrapper\bin\Release\`  
**Build:** Visual Studio, PowerShell ou MSBuild  
**Teste:** Executar Setup.exe e verificar instalação completa  

**Pronto para distribuição!** ???
