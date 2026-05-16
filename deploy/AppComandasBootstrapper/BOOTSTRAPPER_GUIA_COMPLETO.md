# ?? Guia Completo - Bootstrapper com Instaladores Locais

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [Visão Geral](#visão-geral)
2. [Estrutura do Projeto](#estrutura-do-projeto)
3. [Instaladores Locais](#instaladores-locais)
4. [Configuração do Bundle.wxs](#configuração-do-bundlewxs)
5. [Detecção de Componentes](#detecção-de-componentes)
6. [Build do Bootstrapper](#build-do-bootstrapper)
7. [Troubleshooting](#troubleshooting)

---

## ?? Visão Geral

### O que é um Bootstrapper?

Um **Bootstrapper** (também chamado **Burn**) é um instalador **EXE** que pode:
- ? Instalar múltiplos pacotes em sequência
- ? Detectar pré-requisitos já instalados
- ? Incluir todos os instaladores no EXE final
- ? Não baixar nada da internet (modo offline)
- ? Fornecer UI unificada

### Vantagens do Bootstrapper

| Aspecto | Sem Bootstrapper | Com Bootstrapper |
|---------|------------------|------------------|
| **Instalação** | Múltiplos arquivos | Um único EXE |
| **Pré-requisitos** | Manual | Automático |
| **Detecção** | Nenhuma | Automática |
| **Experiência** | Complexa | Simplificada |
| **Distribuição** | Múltiplos downloads | Um download |

---

## ?? Estrutura do Projeto

### Estrutura Completa

```
AppComandasBootstrapper/
?
??? Bundle.wxs                              ? Configuração principal do Bootstrapper
??? AppComandasBootstrapper.wixproj        ? Projeto MSBuild
?
??? Packages/                               ? INSTALADORES LOCAIS
?   ??? dotnet-runtime-8.0.22-win-x64.exe  ? .NET Runtime 8.0
?   ??? MicrosoftEdgeWebview2Setup.exe     ? WebView2 Runtime
?   ??? SqlLocalDB.msi                      ? SQL LocalDB (opcional)
?
??? Resources/                              ? Recursos visuais
?   ??? License.rtf                        ? Licença (obrigatório)
?   ??? app-icon.ico                       ? Ícone do EXE
?   ??? logo.png                           ? Logo da UI (opcional)
?   ??? BootstrapperTheme.xml             ? Tema customizado (opcional)
?   ??? BootstrapperStrings.wxl           ? Strings traduzidas (opcional)
?
??? bin/
    ??? Release/
        ??? MH ACESSO - Sistema de Comandas - Setup.exe ? EXE FINAL
```

### Arquivos Criados

? `Bundle.wxs` - Configuração principal  
? `AppComandasBootstrapper.wixproj` - Projeto MSBuild  
? `Resources/License.rtf` - Licença  
? `Resources/app-icon.ico` - Ícone  
? `Packages/` - Pasta com instaladores copiados  

---

## ?? Instaladores Locais

### Onde Colocar os Arquivos

**Pasta:** `AppComandasBootstrapper\Packages\`

**Arquivos disponíveis:**
```
Packages/
??? dotnet-runtime-8.0.22-win-x64.exe    (28 MB)
??? MicrosoftEdgeWebview2Setup.exe       (1.6 MB)
??? SqlLocalDB.msi                        (63 MB)
```

**Total:** ~93 MB de instaladores incluídos no EXE final

### Como Foram Copiados

```powershell
# Comando executado
Copy-Item "projetoTelasMordenas\scripts\*.exe" "AppComandasBootstrapper\Packages\" -Force
Copy-Item "projetoTelasMordenas\scripts\*.msi" "AppComandasBootstrapper\Packages\" -Force
```

### Caminhos Relativos no Bundle.wxs

**? CORRETO - Caminho relativo:**
```xml
<ExePackage SourceFile="Packages\dotnet-runtime-8.0.22-win-x64.exe" ... />
```

**? ERRADO - Caminho absoluto:**
```xml
<ExePackage SourceFile="C:\Users\marci\...\dotnet-runtime-8.0.22-win-x64.exe" ... />
```

**Por quê?**
- ? Caminhos relativos funcionam em qualquer máquina
- ? Projeto pode ser movido sem quebrar
- ? Funciona no controle de versão (Git)

---

## ?? Configuração do Bundle.wxs

### Estrutura Geral

```xml
<Wix xmlns="..." xmlns:bal="..." xmlns:util="...">
  <Bundle>
    
    <!-- 1. Configurações do Bundle -->
    <BootstrapperApplicationRef Id="WixStandardBootstrapperApplication.RtfLicense" />
    
    <!-- 2. Variáveis -->
    <Variable Name="..." Value="..." />
    
    <!-- 3. Cadeia de instalação -->
    <Chain>
      <ExePackage ... />  <!-- .NET Runtime -->
      <ExePackage ... />  <!-- WebView2 -->
      <MsiPackage ... />  <!-- SQL LocalDB -->
      <MsiPackage ... />  <!-- Aplicação -->
    </Chain>
    
  </Bundle>
  
  <!-- 4. Detecção de componentes -->
  <Fragment>
    <util:RegistrySearch ... />
  </Fragment>
  
</Wix>
```

### Propriedades Importantes

#### Compressed="yes"

```xml
<ExePackage 
  SourceFile="Packages\dotnet-runtime-8.0.22-win-x64.exe"
  Compressed="yes"  ? INCLUIR NO EXE FINAL
  ... />
```

**Opções:**
- `Compressed="yes"` ? Incluído no EXE (modo offline) ?
- `Compressed="no"` ? Externo, não incluído ?

#### Vital="yes/no"

```xml
<ExePackage 
  Vital="yes"  ? Instalação falha se este pacote falhar
  ... />
```

**Quando usar:**
- `Vital="yes"` ? Pré-requisitos obrigatórios (.NET, WebView2)
- `Vital="no"` ? Componentes opcionais (SQL LocalDB)

#### Cache="yes"

```xml
<ExePackage 
  Cache="yes"  ? Mantém cópia no Package Cache
  ... />
```

**Vantagens:**
- ? Permite reparação sem mídia original
- ? Desinstalação mais rápida
- ?? Ocupa espaço em disco (~100 MB)

---

## ?? Detecção de Componentes

### Por que Detectar?

**Sem detecção:**
```
Usuário já tem .NET 8 instalado
  ?
Bootstrapper tenta instalar novamente
  ?
Desperdício de tempo (30s+)
```

**Com detecção:**
```
Usuário já tem .NET 8 instalado
  ?
Bootstrapper detecta e pula
  ?
Instalação mais rápida
```

### Detecção: .NET Runtime 8.0

```xml
<util:RegistrySearch
  Id="SearchDotNet8Runtime"
  Root="HKLM"
  Key="SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost"
  Value="Version"
  Variable="DotNet8RuntimeVersion"
  Win64="yes"
  Result="value" />

<!-- Considerar instalado se versão >= 8.0 -->
<util:ProductSearch
  Id="SearchDotNet8Product"
  Variable="DotNet8RuntimeInstalled"
  Condition="DotNet8RuntimeVersion &gt;= v8.0"
  Result="state" />
```

**Localização no registro:**
```
HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
  - Version: "8.0.22" (exemplo)
  - Path: "C:\Program Files\dotnet\"
```

### Detecção: WebView2 Runtime

```xml
<util:RegistrySearch
  Id="SearchWebView2Runtime"
  Root="HKLM"
  Key="SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
  Value="pv"
  Variable="WebView2RuntimeVersion"
  Win64="yes"
  Result="value" />

<util:RegistrySearch
  Id="SearchWebView2RuntimeInstalled"
  Root="HKLM"
  Key="SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
  Value="pv"
  Variable="WebView2RuntimeInstalled"
  Win64="yes"
  Result="exists" />
```

**Localização no registro:**
```
HKLM\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}
  - pv: "130.0.2849.80" (exemplo)
  - name: "Microsoft Edge WebView2 Runtime"
```

**GUID do WebView2:** `{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}` (fixo)

### Detecção: SQL LocalDB

```xml
<util:RegistrySearch
  Id="SearchSqlLocalDB"
  Root="HKLM"
  Key="SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0"
  Value="Version"
  Variable="SqlLocalDBVersion"
  Win64="yes"
  Result="value" />
```

**Localização no registro:**
```
HKLM\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0
  - Version: "13.0.4001.0" (exemplo)
  - InstanceAPIPath: "C:\Program Files\..."
```

---

## ??? Build do Bootstrapper

### Método 1: Linha de Comando

```powershell
cd C:\Users\marci\source\repos\projetoTelasMordenas\AppComandasBootstrapper

# Build Release
msbuild AppComandasBootstrapper.wixproj /p:Configuration=Release /p:Platform=x86

# Ou usando candle + light diretamente
& "C:\Program Files (x86)\WiX Toolset v3.11\bin\candle.exe" `
  -ext WixBalExtension `
  -ext WixUtilExtension `
  -arch x86 `
  -out obj\Release\ `
  Bundle.wxs

& "C:\Program Files (x86)\WiX Toolset v3.11\bin\light.exe" `
  -ext WixBalExtension `
  -ext WixUtilExtension `
  -out "bin\Release\MH ACESSO - Sistema de Comandas - Setup.exe" `
  -cultures:pt-BR `
  -sval `
  obj\Release\Bundle.wixobj
```

### Método 2: Visual Studio

```
1. Abrir AppComandasBootstrapper.wixproj
2. Configuration: Release | Platform: x86
3. Build ? Build AppComandasBootstrapper
```

### Caminho do EXE Final

```
AppComandasBootstrapper\bin\Release\MH ACESSO - Sistema de Comandas - Setup.exe
```

**Tamanho esperado:** ~100 MB (inclui todos os instaladores)

---

## ?? Cadeia de Instalação

### Ordem de Instalação

```
1. DETECÇÃO
   ?
   Verifica .NET 8, WebView2, SQL LocalDB
   ?
2. .NET RUNTIME 8.0 (se não instalado)
   ?
   Comando: /install /quiet /norestart
   Tempo: ~30 segundos
   ?
3. WEBVIEW2 RUNTIME (se não instalado)
   ?
   Comando: /silent /install
   Tempo: ~10 segundos
   ?
4. SQL LOCALDB (opcional, se usuário escolher)
   ?
   Propriedade: IACCEPTSQLLOCALDBLICENSETERMS=YES
   Tempo: ~60 segundos
   ?
5. APLICAÇÃO PRINCIPAL (sempre)
   ?
   MSI: MH ACESSO - Sistema de Comandas.msi
   Tempo: ~20 segundos
   ?
6. CONCLUÍDO
   ?
   Opção: Iniciar aplicação
```

### Comandos de Instalação

#### .NET Runtime 8.0

```xml
InstallCommand="/install /quiet /norestart"
RepairCommand="/repair /quiet /norestart"
UninstallCommand="/uninstall /quiet /norestart"
```

**Flags:**
- `/install` - Instalar
- `/quiet` - Sem UI
- `/norestart` - Não reiniciar automaticamente

#### WebView2 Runtime

```xml
InstallCommand="/silent /install"
RepairCommand="/silent /repair"
UninstallCommand="/silent /uninstall"
```

**Flags:**
- `/silent` - Instalação silenciosa
- `/install` - Modo de instalação

#### SQL LocalDB

```xml
<MsiProperty Name="IACCEPTSQLLOCALDBLICENSETERMS" Value="YES" />
<MsiProperty Name="INSTALLLEVEL" Value="1" />
```

**Propriedades:**
- `IACCEPTSQLLOCALDBLICENSETERMS=YES` - Aceita licença automaticamente
- `INSTALLLEVEL=1` - Instalação completa

---

## ?? UI do Bootstrapper

### WixStandardBootstrapperApplication

```xml
<BootstrapperApplicationRef Id="WixStandardBootstrapperApplication.RtfLicense">
  <bal:WixStandardBootstrapperApplication 
    LicenseFile="Resources\License.rtf"
    LogoFile="Resources\logo.png"
    ShowVersion="yes"
    SuppressOptionsUI="no" />
</BootstrapperApplicationRef>
```

**Telas da UI:**
```
1. Welcome
   ?? Logo
   ?? Nome do produto
   ?? Versão

2. License
   ?? Texto da licença (RTF)
   ?? [X] Eu aceito os termos

3. Options (se SuppressOptionsUI="no")
   ?? Pasta de instalação
   ?? [X] Componentes opcionais

4. Install
   ?? Barra de progresso
   ?? Status: "Instalando .NET Runtime..."
   ?? [Cancel]

5. Finish
   ?? Mensagem de sucesso
   ?? [X] Iniciar aplicação
```

---

## ?? Troubleshooting

### Erro: "Cannot find file Packages\..."

**Causa:** Arquivos não copiados para Packages/

**Solução:**
```powershell
Copy-Item "projetoTelasMordenas\scripts\*.exe" "AppComandasBootstrapper\Packages\" -Force
Copy-Item "projetoTelasMordenas\scripts\*.msi" "AppComandasBootstrapper\Packages\" -Force
```

---

### Erro: "WixBalExtension not found"

**Causa:** Extensão não referenciada no .wixproj

**Solução:**
Verificar que `.wixproj` contém:
```xml
<ItemGroup>
  <WixExtension Include="WixBalExtension">
    <HintPath>$(WixExtDir)\WixBalExtension.dll</HintPath>
  </WixExtension>
</ItemGroup>
```

---

### Erro: "License.rtf not found"

**Causa:** Arquivo License.rtf não existe

**Solução:**
Arquivo já foi criado em `Resources/License.rtf`

---

### EXE muito grande (> 200 MB)

**Causa:** Todos os instaladores estão incluídos

**Esperado:**
- .NET Runtime: 28 MB
- WebView2: 1.6 MB
- SQL LocalDB: 63 MB
- MSI: ~20 MB
- **Total:** ~113 MB

**Otimizações:**
1. Remover SQL LocalDB se não for necessário
2. Usar WebView2 MSI (menor)
3. Comprimir EXE final com UPX (não recomendado)

---

## ? Checklist

### Antes do Build

- [x] Pasta `Packages/` criada
- [x] Instaladores copiados para `Packages/`
- [x] `Resources/License.rtf` existe
- [x] `Resources/app-icon.ico` existe
- [x] `Bundle.wxs` configurado
- [x] `.wixproj` configurado
- [x] WixBalExtension referenciada
- [ ] MSI principal já buildado

### Após o Build

- [ ] EXE existe em `bin\Release\`
- [ ] Tamanho do EXE ~100-120 MB
- [ ] EXE executa sem erros
- [ ] Detecção de componentes funciona
- [ ] Instalação completa funciona

---

## ?? Resumo

| Item | Valor |
|------|-------|
| **Instaladores incluídos** | 4 (.NET, WebView2, SQL, MSI) |
| **Tamanho total** | ~113 MB |
| **Modo** | Offline (compressed=yes) |
| **Detecção** | Automática (registry search) |
| **UI** | WixStandardBootstrapperApplication |
| **Tempo instalação** | ~2-3 minutos |

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
