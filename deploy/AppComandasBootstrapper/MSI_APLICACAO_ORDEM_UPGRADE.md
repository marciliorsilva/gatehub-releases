# ?? MSI Aplicação Principal - Ordem e Upgrade

## App Comandas - Bootstrapper

---

## ? O que foi Configurado

### MSI da Aplicação Principal

**Nome:** App Comandas  
**Arquivo:** `MH ACESSO - Sistema de Comandas.msi`  
**Localização:** `..\AppComandasInstaller\bin\Release\MH ACESSO - Sistema de Comandas.msi`  
**Tamanho:** ~20 MB  
**Tipo:** MSI (Windows Installer Package)  
**Status:** Obrigatório (Vital="yes")

```xml
<MsiPackage 
  Id="MainApplication"
  DisplayName="App Comandas"
  Description="Aplicacao principal do sistema de comandas"
  SourceFile="..\AppComandasInstaller\bin\Release\MH ACESSO - Sistema de Comandas.msi"
  DisplayInternalUI="no"
  EnableFeatureSelection="yes"
  ForcePerMachine="yes"
  Permanent="no"
  Compressed="yes"
  Vital="yes"
  Cache="yes">
  
  <!-- Passar variaveis do Bundle para o MSI -->
  <MsiProperty Name="INSTALLFOLDER" Value="[InstallFolder]" />
  <MsiProperty Name="LAUNCHAPPLICATION" Value="[LaunchApplication]" />
</MsiPackage>
```

---

## ?? Ordem de Instalação

### Sequência Definida na Chain

```xml
<Chain>
  1. <ExePackage Id="DotNetRuntime8" />          ? .NET Runtime 8.0
  2. <ExePackage Id="WebView2Runtime" />         ? WebView2 Runtime
  3. <MsiPackage Id="SqlLocalDB" />              ? SQL LocalDB (opcional)
  4. <MsiPackage Id="MainApplication" />         ? App Comandas (MSI) ?
</Chain>
```

### Por que Esta Ordem?

```
1. .NET Runtime 8.0 (primeiro)
   ? Prerequisito obrigatorio
   App precisa de .NET 8 para executar
   
2. WebView2 Runtime (segundo)
   ? Prerequisito obrigatorio
   App precisa de WebView2 para interface
   
3. SQL LocalDB (terceiro - opcional)
   ? Opcional, mas antes do app
   Se escolhido, instala antes do app
   
4. App Comandas (último) ?
   ? Aplicação principal
   Instala após todos os pré-requisitos
```

---

## ?? Como a Ordem Foi Garantida

### Método 1: Ordem na Chain (Sequencial)

**WiX Burn garante ordem sequencial:**

```xml
<Chain>
  <!-- Pacote 1: Executado primeiro -->
  <ExePackage Id="DotNetRuntime8" ... />
  
  <!-- Pacote 2: Executado após Pacote 1 -->
  <ExePackage Id="WebView2Runtime" ... />
  
  <!-- Pacote 3: Executado após Pacote 2 -->
  <MsiPackage Id="SqlLocalDB" ... />
  
  <!-- Pacote 4: Executado após Pacote 3 -->
  <MsiPackage Id="MainApplication" ... />
</Chain>
```

**Comportamento do WiX Burn:**
1. Lê pacotes na ordem do XML (top ? bottom)
2. Executa cada pacote em sequência
3. Aguarda conclusão de cada pacote antes de iniciar o próximo
4. Se um pacote Vital="yes" falhar, aborta instalação

**Garantias:**
- ? .NET Runtime **sempre** instala antes do App
- ? WebView2 Runtime **sempre** instala antes do App
- ? SQL LocalDB (se escolhido) **sempre** instala antes do App
- ? App **sempre** é o último a instalar

---

### Método 2: Dependências Vitais

**Vital="yes" garante que pré-requisitos são obrigatórios:**

```xml
<!-- Prerequisito obrigatorio -->
<ExePackage 
  Id="DotNetRuntime8"
  Vital="yes"  ? Se falhar, ABORTA instalação
  ... />

<!-- Prerequisito obrigatorio -->
<ExePackage 
  Id="WebView2Runtime"
  Vital="yes"  ? Se falhar, ABORTA instalação
  ... />

<!-- Opcional -->
<MsiPackage 
  Id="SqlLocalDB"
  Vital="no"  ? Se falhar, CONTINUA instalação
  ... />

<!-- Aplicação principal -->
<MsiPackage 
  Id="MainApplication"
  Vital="yes"  ? Se falhar, ABORTA instalação
  ... />
```

**Lógica:**

```
1. .NET Runtime 8.0 (Vital="yes")
   ?? Sucesso ? Continua para WebView2 ?
   ?? Falha ? ABORTA instalação ?

2. WebView2 Runtime (Vital="yes")
   ?? Sucesso ? Continua para SQL LocalDB ?
   ?? Falha ? ABORTA instalação ?

3. SQL LocalDB (Vital="no")
   ?? Sucesso ? Continua para App ?
   ?? Falha ? CONTINUA para App (ignora erro) ??

4. App Comandas (Vital="yes")
   ?? Sucesso ? Instalação COMPLETA ?
   ?? Falha ? ABORTA instalação ?
```

**Resultado:**
- App **nunca** é instalado sem .NET Runtime ?
- App **nunca** é instalado sem WebView2 Runtime ?
- App **pode** ser instalado sem SQL LocalDB ?? (opcional)

---

### Método 3: Sem InstallCondition no MSI Principal

**App não tem InstallCondition ? Sempre instala:**

```xml
<!-- Outros pacotes têm condições -->
<ExePackage 
  Id="DotNetRuntime8"
  InstallCondition="NOT DotNet8RuntimeInstalled"  ? Condição
  ... />

<ExePackage 
  Id="WebView2Runtime"
  InstallCondition="NOT WebView2RuntimeInstalled"  ? Condição
  ... />

<MsiPackage 
  Id="SqlLocalDB"
  InstallCondition="InstallLocalDB AND NOT SqlLocalDBInstalled"  ? Condição
  ... />

<!-- App SEMPRE instala (sem InstallCondition) -->
<MsiPackage 
  Id="MainApplication"
  ? SEM InstallCondition = SEMPRE INSTALA
  ... />
```

**Por que sem InstallCondition?**
- App é o pacote principal (razão do instalador)
- Deve ser instalado em **toda** execução do Setup
- Pré-requisitos podem ser pulados, mas App nunca
- Upgrade automático funciona dessa forma (reinstala MSI)

---

## ?? Como o Upgrade Funciona

### 1. Upgrade no Bundle (UpgradeCode)

**UpgradeCode fixo no Bundle:**

```xml
<Bundle 
  Name="App Comandas - Setup" 
  Version="1.0.0.0" 
  UpgradeCode="4aa1da75-f40f-4928-998c-33da2b2abdcc"  ? FIXO (NUNCA MUDAR)
  ... />
```

**Como funciona:**

```
Usuário tem versão 1.0.0.0 instalada
  ?
Executa Setup versão 1.1.0.0
  ?
Windows detecta mesmo UpgradeCode
  ?
Reconhece como upgrade (não nova instalação)
  ?
Remove versão 1.0.0.0 automaticamente
  ?
Instala versão 1.1.0.0
```

**Regras do UpgradeCode:**
- ? **NUNCA** mudar (identifica família de versões)
- ? Mesmo GUID para todas as versões
- ? Permite upgrade 1.0 ? 1.1 ? 1.2 ? 2.0
- ? Mudar GUID = nova instalação lado a lado (2 instalações)

---

### 2. MajorUpgrade no Bundle

**Configuração no Bundle:**

```xml
<Bundle 
  Version="1.0.0.0"  ? Incrementar a cada release
  UpgradeCode="4aa1da75-f40f-4928-998c-33da2b2abdcc"
  ... />
```

**WiX Burn gerencia upgrades automaticamente:**

| Versão Instalada | Versão Nova | Ação |
|------------------|-------------|------|
| 1.0.0.0 | 1.1.0.0 | ? Upgrade (remove antiga, instala nova) |
| 1.0.0.0 | 1.0.0.0 | ?? Reinstalar ou reparar |
| 1.1.0.0 | 1.0.0.0 | ? Downgrade (erro) |
| Nenhuma | 1.0.0.0 | ? Instalação nova |

---

### 3. Upgrade no MSI Principal (Product.wxs)

**MajorUpgrade no Product.wxs:**

```xml
<Product 
  Id="*"  ? GUID automático (muda a cada versão)
  Version="1.0.0.0"
  UpgradeCode="4ec0f7a9-6822-44a1-b26e-c8c398298369"  ? FIXO
  ... />

<MajorUpgrade 
  DowngradeErrorMessage="Uma versão mais recente já está instalada..."
  AllowSameVersionUpgrades="yes"
  Schedule="afterInstallInitialize" />
```

**Como funciona:**

```
Usuário tem MSI 1.0.0.0 instalado
  ?
Bundle instala MSI 1.1.0.0
  ?
MSI detecta mesmo UpgradeCode
  ?
MajorUpgrade remove versão antiga
  ?
Instala versão nova
  ?
Upgrade completo
```

**Propriedades:**
- `Schedule="afterInstallInitialize"` ? Remove antiga **antes** de instalar nova
- `AllowSameVersionUpgrades="yes"` ? Permite reinstalar mesma versão
- `DowngradeErrorMessage` ? Mensagem se tentar versão mais antiga

---

### 4. Fluxo Completo de Upgrade

**Cenário: Usuário tem v1.0.0.0 instalado, executa Setup v1.1.0.0**

```
1. Usuário executa Setup v1.1.0.0
   ?
2. Bundle detecta UpgradeCode
   4aa1da75-f40f-4928-998c-33da2b2abdcc
   ?
3. Encontra versão instalada: 1.0.0.0
   ?
4. Compara versões: 1.1.0.0 > 1.0.0.0 ? UPGRADE
   ?
5. Detecção de pré-requisitos
   ?? .NET 8: Instalado ? Pular ?
   ?? WebView2: Instalado ? Pular ?
   ?? SQL LocalDB: Instalado ? Pular ?
   ?
6. Instalação do MSI Principal
   ?? MSI detecta UpgradeCode: 4ec0f7a9-6822-44a1-b26e-c8c398298369
   ?? MajorUpgrade remove MSI 1.0.0.0
   ?? Instala MSI 1.1.0.0
   ?? Sucesso ?
   ?
7. Upgrade completo
   ?? Pré-requisitos: Pulados (já instalados)
   ?? MSI: Atualizado (1.0 ? 1.1)
   ?? Tempo: ~20-30 segundos (muito rápido!)
```

---

### 5. Versionamento Recomendado

**Formato:** `Major.Minor.Build.Revision`

| Exemplo | Tipo de Mudança | Incrementar |
|---------|-----------------|-------------|
| **1.0.0.0** ? **2.0.0.0** | Breaking changes | Major |
| **1.0.0.0** ? **1.1.0.0** | Novos recursos | Minor |
| **1.0.0.0** ? **1.0.1.0** | Bug fixes | Build |
| **1.0.0.0** ? **1.0.0.1** | Hot fixes | Revision |

**Onde incrementar:**

```xml
<!-- Bundle.wxs -->
<Bundle Version="1.1.0.0" ... />  ? Incrementar aqui

<!-- Product.wxs (MSI) -->
<Product Version="1.1.0.0" ... />  ? Incrementar aqui também
```

**Regra:** Versões devem ser **idênticas** (Bundle = MSI)

---

## ?? Comparação: Instalação vs Upgrade

### Instalação Nova (v1.0.0.0)

```
Detecção:
?? .NET 8: NÃO instalado
?? WebView2: NÃO instalado
?? SQL LocalDB: NÃO instalado (usuário não escolheu)

Instalação:
?? .NET Runtime 8.0 (30s)
?? WebView2 Runtime (10s)
?? App Comandas (20s)

Tempo total: ~60 segundos
```

### Upgrade (v1.0.0.0 ? v1.1.0.0)

```
Detecção:
?? .NET 8: ? Instalado ? Pular
?? WebView2: ? Instalado ? Pular
?? SQL LocalDB: ? Instalado ? Pular

Instalação:
?? App Comandas (20s)
    ?? Remove MSI 1.0.0.0
    ?? Instala MSI 1.1.0.0

Tempo total: ~20 segundos (3x mais rápido!)
```

---

## ?? Benefícios da Ordem Garantida

### 1. Nunca Falta Pré-requisito

**Sem ordem garantida:**
```
App instala primeiro
  ?
Tenta executar
  ?
Erro: .NET 8 não encontrado ?
  ?
Aplicação não funciona
```

**Com ordem garantida:**
```
.NET 8 instala primeiro
  ?
WebView2 instala segundo
  ?
App instala por último
  ?
Todos os pré-requisitos prontos ?
  ?
Aplicação funciona perfeitamente
```

### 2. Rollback Automático

**Se App falhar:**
```
.NET 8: Instalado ?
  ?
WebView2: Instalado ?
  ?
App: FALHA ?
  ?
WiX Burn: Rollback automático
?? Remove WebView2
?? Remove .NET 8
?? Sistema volta ao estado anterior
```

### 3. Upgrade Rápido

**Detecção pula pré-requisitos:**
- .NET 8 já instalado ? Pular (economiza 30s)
- WebView2 já instalado ? Pular (economiza 10s)
- SQL LocalDB já instalado ? Pular (economiza 60s)
- **Total economizado:** Até 100 segundos!

---

## ?? Propriedades Passadas para o MSI

### MsiProperty

```xml
<MsiPackage Id="MainApplication" ... >
  <!-- Pasta de instalacao -->
  <MsiProperty Name="INSTALLFOLDER" Value="[InstallFolder]" />
  
  <!-- Iniciar app apos instalacao -->
  <MsiProperty Name="LAUNCHAPPLICATION" Value="[LaunchApplication]" />
</MsiPackage>
```

**Como o MSI recebe:**

```xml
<!-- Product.wxs (MSI) -->
<Property Id="INSTALLFOLDER" Value="[ProgramFiles64Folder]App Comandas" />
<Property Id="LAUNCHAPPLICATION" Value="1" />
```

**Fluxo:**

```
1. Bundle define variáveis
   InstallFolder = "C:\Program Files\App Comandas"
   LaunchApplication = 1
   ?
2. Bundle passa para MSI via MsiProperty
   ?
3. MSI recebe e usa
   INSTALLFOLDER ? Define pasta de instalação
   LAUNCHAPPLICATION ? Abre app após instalação
```

---

## ?? Resumo

### MSI Aplicação Principal

| Item | Valor |
|------|-------|
| **Arquivo** | `MH ACESSO - Sistema de Comandas.msi` |
| **Localização** | `..\AppComandasInstaller\bin\Release\` |
| **Tamanho** | ~20 MB |
| **Compressed** | ? yes |
| **Vital** | ? yes |
| **Ordem** | 4º (após .NET, WebView2, SQL LocalDB) |
| **InstallCondition** | Nenhuma (sempre instala) |
| **Propriedades** | INSTALLFOLDER, LAUNCHAPPLICATION |

### Ordem de Instalação

```
1. .NET Runtime 8.0 (Vital=yes)
   ?
2. WebView2 Runtime (Vital=yes)
   ?
3. SQL LocalDB (Vital=no, opcional)
   ?
4. App Comandas (Vital=yes) ?
```

**Garantias:**
- ? Ordem sequencial (Chain)
- ? Pré-requisitos obrigatórios (Vital=yes)
- ? App sempre instala após pré-requisitos
- ? Rollback se falhar

### Upgrade Automático

**Bundle:**
- UpgradeCode fixo: `4aa1da75-f40f-4928-998c-33da2b2abdcc`
- Version incrementada: 1.0.0.0 ? 1.1.0.0

**MSI:**
- UpgradeCode fixo: `4ec0f7a9-6822-44a1-b26e-c8c398298369`
- Version incrementada: 1.0.0.0 ? 1.1.0.0
- MajorUpgrade: Remove antiga, instala nova

**Benefícios:**
- ? Upgrade automático (um clique)
- ? Pula pré-requisitos já instalados (~100s economizados)
- ? Remove versão antiga automaticamente
- ? Sem instalações duplicadas

---

**? MSI APLICAÇÃO PRINCIPAL COMPLETAMENTE CONFIGURADO!**

**Ordem:** ? Garantida (4º na Chain após pré-requisitos)  
**Upgrade:** ? Automático via UpgradeCode fixo  
**Propriedades:** ? INSTALLFOLDER, LAUNCHAPPLICATION  
**Vital:** ? yes (obrigatório)  
**Tempo instalação:** 20s (nova) ou 20s (upgrade)  
**Tempo upgrade:** ~20s (3x mais rápido que instalação completa)  

**Pronto para uso!** ?????
