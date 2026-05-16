# ?? Bundle.wxs - Explicação das Seções

## App Comandas - Bootstrapper

---

## ?? Estrutura Geral

```xml
<Wix>
  <Bundle>                          ? Definição principal do instalador EXE
    <BootstrapperApplicationRef>    ? UI do instalador
    <Variable>                      ? Variáveis compartilhadas
    <Chain>                         ? Ordem de instalação
      <ExePackage>                  ? Instalador EXE (.NET, WebView2)
      <MsiPackage>                  ? Instalador MSI (SQL, App)
    </Chain>
  </Bundle>
  
  <Fragment>                        ? Detecção de componentes
    <util:RegistrySearch>           ? Busca no registro
    <util:ProductSearch>            ? Busca produtos MSI
  </Fragment>
</Wix>
```

---

## 1?? Bundle (Configuração Principal)

### Código:
```xml
<Bundle Name="App Comandas - Setup" 
        Version="1.0.0.0" 
        Manufacturer="MH ACESSO" 
        UpgradeCode="4aa1da75-f40f-4928-998c-33da2b2abdcc"
        IconSourceFile="Resources\app-icon.ico"
        DisableModify="yes"
        DisableRemove="no">
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **Name** | "App Comandas - Setup" | Nome exibido no instalador e Painel de Controle |
| **Version** | "1.0.0.0" | Versão do Bundle (incrementar a cada release) |
| **Manufacturer** | "MH ACESSO" | Nome da empresa (aparece no Painel de Controle) |
| **UpgradeCode** | GUID fixo | Identifica família de versões (NUNCA mudar!) |
| **IconSourceFile** | "Resources\app-icon.ico" | Ícone do EXE (aparece no instalador) |
| **DisableModify** | "yes" | Remove botão "Modificar" do Painel de Controle |
| **DisableRemove** | "no" | Permite desinstalar normalmente |

**Por que UpgradeCode fixo?**
- ? Permite atualizações automáticas
- ? Windows reconhece versões como mesma família
- ? Mudar o UpgradeCode = nova instalação lado a lado

---

## 2?? BootstrapperApplicationRef (UI)

### Código:
```xml
<BootstrapperApplicationRef Id="WixStandardBootstrapperApplication.RtfLicense">
  <bal:WixStandardBootstrapperApplication 
    LicenseFile="Resources\License.rtf"
    LogoFile="Resources\logo.png"
    ShowVersion="yes"
    SuppressOptionsUI="no" />
</BootstrapperApplicationRef>
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **Id** | WixStandardBootstrapperApplication.RtfLicense | UI padrão do WiX com licença RTF |
| **LicenseFile** | "Resources\License.rtf" | Arquivo RTF com termos de licença (OBRIGATÓRIO) |
| **LogoFile** | "Resources\logo.png" | Logo 500x75 pixels (opcional) |
| **ShowVersion** | "yes" | Exibe versão na tela de boas-vindas |
| **SuppressOptionsUI** | "no" | Exibe tela de opções (pasta, componentes) |

**Telas exibidas:**
1. Welcome (boas-vindas)
2. License (aceitar termos)
3. Options (pasta de instalação, componentes)
4. Install (botão instalar)
5. Progress (barra de progresso)
6. Finish (concluído)

---

## 3?? Variable (Variáveis)

### Código:
```xml
<Variable Name="InstallFolder" Type="string" Value="[ProgramFiles64Folder]App Comandas" />
<Variable Name="LaunchApplication" Type="numeric" Value="1" />
<Variable Name="InstallLocalDB" Type="numeric" Value="0" />
```

### Explicação:

| Variável | Tipo | Valor Padrão | O que faz |
|----------|------|--------------|-----------|
| **InstallFolder** | string | "C:\Program Files\App Comandas" | Pasta de instalação da aplicação |
| **LaunchApplication** | numeric | 1 (sim) | Iniciar aplicação após instalação? |
| **InstallLocalDB** | numeric | 0 (não) | Instalar SQL LocalDB? |

**Como usar:**
```xml
<!-- Passar para MSI -->
<MsiProperty Name="INSTALLFOLDER" Value="[InstallFolder]" />

<!-- Usar em condição -->
<ExePackage InstallCondition="NOT DotNet8RuntimeInstalled" ... />
```

---

## 4?? Chain (Cadeia de Instalação)

### Ordem de Instalação:

```
1. .NET Runtime 8.0 x64           (30s)
   ?
2. WebView2 Runtime               (10s)
   ?
3. SQL LocalDB (se escolhido)     (60s)
   ?
4. App Comandas (MSI)             (20s)
```

**Total:** 1-2 minutos (depende do que já está instalado)

---

## 5?? ExePackage (.NET Runtime)

### Código:
```xml
<ExePackage 
  Id="DotNetRuntime8"
  DisplayName=".NET Runtime 8.0 x64"
  SourceFile="Packages\dotnet-runtime-8.0.22-win-x64.exe"
  InstallCommand="/install /quiet /norestart"
  Compressed="yes"
  Vital="yes"
  DetectCondition="DotNet8RuntimeInstalled"
  InstallCondition="NOT DotNet8RuntimeInstalled">
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **Id** | DotNetRuntime8 | Identificador único do pacote |
| **DisplayName** | ".NET Runtime 8.0 x64" | Nome exibido na UI |
| **SourceFile** | "Packages\..." | Caminho relativo ao instalador EXE |
| **InstallCommand** | "/install /quiet /norestart" | Comando de instalação silenciosa |
| **Compressed** | "yes" | ? Incluir no EXE (modo offline) |
| **Vital** | "yes" | Instalação falha se este pacote falhar |
| **DetectCondition** | "DotNet8RuntimeInstalled" | Variável que indica se está instalado |
| **InstallCondition** | "NOT DotNet8RuntimeInstalled" | Instala apenas se não estiver instalado |

**Flags do comando:**
- `/install` = Modo instalação
- `/quiet` = Sem UI
- `/norestart` = Não reiniciar automaticamente

**Exit Codes:**
```xml
<ExitCode Value="0" Behavior="success" />           ? Sucesso
<ExitCode Value="1641" Behavior="forceReboot" />    ? Requer reinicialização forçada
<ExitCode Value="3010" Behavior="scheduleReboot" /> ? Requer reinicialização agendada
<ExitCode Behavior="error" />                        ? Outros = erro
```

---

## 6?? ExePackage (WebView2)

### Código:
```xml
<ExePackage 
  Id="WebView2Runtime"
  DisplayName="Microsoft Edge WebView2 Runtime"
  SourceFile="Packages\MicrosoftEdgeWebview2Setup.exe"
  InstallCommand="/silent /install"
  Compressed="yes"
  Vital="yes"
  DetectCondition="WebView2RuntimeInstalled"
  InstallCondition="NOT WebView2RuntimeInstalled">
```

### Explicação:

Similar ao .NET Runtime, mas com comandos diferentes:
- `/silent /install` = Instalação silenciosa WebView2
- `/silent /repair` = Reparo silencioso
- `/silent /uninstall` = Desinstalação silenciosa

---

## 7?? MsiPackage (SQL LocalDB - Opcional)

### Código:
```xml
<MsiPackage 
  Id="SqlLocalDB"
  DisplayName="SQL Server LocalDB"
  SourceFile="Packages\SqlLocalDB.msi"
  Compressed="yes"
  Vital="no"
  InstallCondition="InstallLocalDB AND NOT SqlLocalDBInstalled">
  
  <MsiProperty Name="IACCEPTSQLLOCALDBLICENSETERMS" Value="YES" />
</MsiPackage>
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **Vital** | "no" | ? Instalação continua se falhar |
| **InstallCondition** | "InstallLocalDB AND NOT SqlLocalDBInstalled" | Instala apenas se usuário escolher E não estiver instalado |
| **IACCEPTSQLLOCALDBLICENSETERMS** | "YES" | Aceita EULA automaticamente |

**Por que Vital="no"?**
- SQL LocalDB é opcional
- Se falhar, usuário pode usar outro banco
- Instalação continua normalmente

---

## 8?? MsiPackage (App Principal)

### Código:
```xml
<MsiPackage 
  Id="MainApplication"
  DisplayName="App Comandas"
  SourceFile="..\AppComandasInstaller\bin\Release\MH ACESSO - Sistema de Comandas.msi"
  Compressed="yes"
  Vital="yes">
  
  <MsiProperty Name="INSTALLFOLDER" Value="[InstallFolder]" />
  <MsiProperty Name="LAUNCHAPPLICATION" Value="[LaunchApplication]" />
</MsiPackage>
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **SourceFile** | "../AppComandasInstaller/..." | Caminho relativo ao MSI principal |
| **Vital** | "yes" | ? Instalação falha se MSI falhar |
| **MsiProperty** | "INSTALLFOLDER" | Passa variável do Bundle para MSI |
| **MsiProperty** | "LAUNCHAPPLICATION" | Passa flag de iniciar app |

**Como o MSI recebe:**
```xml
<!-- No Product.wxs do MSI -->
<Property Id="INSTALLFOLDER" Value="[ProgramFiles64Folder]App Comandas" />
<Property Id="LAUNCHAPPLICATION" Value="1" />
```

---

## 9?? RegistrySearch (Detecção)

### Código (.NET Runtime):
```xml
<util:RegistrySearch
  Id="SearchDotNet8Runtime"
  Root="HKLM"
  Key="SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost"
  Value="Version"
  Variable="DotNet8RuntimeVersion"
  Win64="yes"
  Result="value" />
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **Id** | SearchDotNet8Runtime | Identificador único da pesquisa |
| **Root** | HKLM | Raiz do registro (HKEY_LOCAL_MACHINE) |
| **Key** | "SOFTWARE\dotnet\..." | Caminho da chave no registro |
| **Value** | "Version" | Nome do valor a buscar |
| **Variable** | "DotNet8RuntimeVersion" | Variável onde armazenar resultado |
| **Win64** | "yes" | Buscar em registro x64 |
| **Result** | "value" | Retornar valor da chave |

**Opções de Result:**
- `value` = Retorna o valor (ex: "8.0.22")
- `exists` = Retorna true/false
- `state` = Retorna estado de produto MSI

**Localização no Registro:**
```
HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
  - Version: "8.0.22"
  - Path: "C:\Program Files\dotnet\"
```

---

## ?? ProductSearch (Validação)

### Código:
```xml
<util:ProductSearch
  Id="SearchDotNet8Product"
  Variable="DotNet8RuntimeInstalled"
  Condition="DotNet8RuntimeVersion &gt;= v8.0"
  Result="state" />
```

### Explicação:

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **Variable** | "DotNet8RuntimeInstalled" | Variável final (true/false) |
| **Condition** | "DotNet8RuntimeVersion >= v8.0" | Considerar instalado se versão >= 8.0 |
| **Result** | "state" | Retornar estado (installed, absent, etc) |

**Nota:** `&gt;` = `>` (entidade XML para "maior que")

---

## ? Propriedades Obrigatórias Implementadas

| Requisito | Implementado | Localização |
|-----------|--------------|-------------|
| **Name: App Comandas** | ? | `<Bundle Name="App Comandas - Setup">` |
| **Manufacturer: Nome da Empresa** | ? | `<Bundle Manufacturer="MH ACESSO">` |
| **Version: 1.0.0.0** | ? | `<Bundle Version="1.0.0.0">` |
| **UpgradeCode fixo** | ? | `<Bundle UpgradeCode="4aa1da75-f40f-4928-998c-33da2b2abdcc">` |
| **Plataforma x64** | ? | `Win64="yes"` em todos os RegistrySearch |
| **Compressed="yes"** | ? | Todos os pacotes com `Compressed="yes"` |
| **DisableModify="yes"** | ? | `<Bundle DisableModify="yes">` |
| **DisableRemove="no"** | ? | `<Bundle DisableRemove="no">` |

---

## ?? Resumo das Seções

| Seção | O que faz | Obrigatória? |
|-------|-----------|--------------|
| **Bundle** | Configuração principal do EXE | ? Sim |
| **BootstrapperApplicationRef** | UI do instalador | ? Sim |
| **Variable** | Variáveis compartilhadas | ? Opcional |
| **Chain** | Ordem de instalação | ? Sim |
| **ExePackage** | Instalador EXE (.NET, WebView2) | ? Sim (pelo menos 1) |
| **MsiPackage** | Instalador MSI (SQL, App) | ? Sim (pelo menos 1) |
| **Fragment** | Detecção de componentes | ? Opcional (recomendado) |
| **RegistrySearch** | Busca no registro | ? Opcional (recomendado) |

---

## ?? Fluxo de Execução

```
1. Usuário executa Setup.exe
   ?
2. Bundle carrega variáveis
   ?? InstallFolder = "C:\Program Files\App Comandas"
   ?? LaunchApplication = 1
   ?? InstallLocalDB = 0
   ?
3. UI: Welcome ? License ? Options ? Install
   ?
4. Detecção (RegistrySearch)
   ?? .NET 8 instalado? ? Sim (pular)
   ?? WebView2 instalado? ? Não (instalar)
   ?? SQL LocalDB instalado? ? Não (instalar se escolhido)
   ?
5. Chain: Instalar pacotes em sequência
   ?? .NET Runtime (pulado - já instalado)
   ?? WebView2 Runtime (instalando... 10s)
   ?? SQL LocalDB (pulado - não escolhido)
   ?? App Comandas (instalando... 20s)
   ?
6. Finish
   ?? [X] Iniciar App Comandas
```

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
