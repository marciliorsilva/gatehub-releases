# ?? Detecção Automática do .NET Runtime 8.0

## App Comandas - Bootstrapper

---

## ? O que foi Implementado

### Pacote Configurado

**Arquivo:** `dotnet-runtime-8.0.22-win-x64.exe`  
**Localização:** `Packages\dotnet-runtime-8.0.22-win-x64.exe`  
**Tamanho:** ~28 MB

```xml
<ExePackage 
  Id="DotNetRuntime8"
  DisplayName=".NET Runtime 8.0 x64"
  Description="Microsoft .NET Runtime 8.0 - Necessario para executar a aplicacao"
  SourceFile="Packages\dotnet-runtime-8.0.22-win-x64.exe"
  InstallCommand="/install /quiet /norestart"
  Compressed="yes"
  Vital="yes"
  DetectCondition="DotNet8RuntimeInstalled"
  InstallCondition="NOT DotNet8RuntimeInstalled">
```

---

## ?? Como Funciona a Detecção

### Fluxo de Detecção

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca no registro
   HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
   ?
3. Lê valor "Version" ? "8.0.22" (exemplo)
   ?
4. Armazena em variável DotNet8RuntimeVersion
   ?
5. ProductSearch valida: Version >= 8.0?
   ?? SIM ? DotNet8RuntimeInstalled = true
   ?? NÃO ? DotNet8RuntimeInstalled = false
   ?
6. ExePackage usa InstallCondition
   ?? NOT DotNet8RuntimeInstalled = true ? INSTALAR
   ?? NOT DotNet8RuntimeInstalled = false ? PULAR
```

---

## ?? Etapas da Detecção

### Etapa 1: RegistrySearch (Buscar Versão)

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

**O que faz:**
1. Abre chave do registro: `HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost`
2. Lê valor "Version"
3. Armazena resultado na variável `DotNet8RuntimeVersion`

**Exemplo de resultado:**
```
DotNet8RuntimeVersion = "8.0.22"
```

**Localização no Registro:**
```
Caminho: HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
Valores:
  - Version: "8.0.22"
  - Path: "C:\Program Files\dotnet\"
  - InstallLocation: "C:\Program Files\dotnet\shared\Microsoft.NETCore.App\8.0.22\"
```

### Etapa 2: RegistrySearch (Verificar Existência)

```xml
<util:RegistrySearch
  Id="SearchDotNet8RuntimePath"
  Root="HKLM"
  Key="SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost"
  Value="Path"
  Variable="DotNet8RuntimePath"
  Win64="yes"
  Result="exists" />
```

**O que faz:**
1. Verifica se o valor "Path" existe
2. Retorna true/false
3. Armazena em `DotNet8RuntimePath`

**Exemplo de resultado:**
```
DotNet8RuntimePath = true
```

### Etapa 3: ProductSearch (Validar Versão)

```xml
<util:ProductSearch
  Id="SearchDotNet8Product"
  Variable="DotNet8RuntimeInstalled"
  Condition="DotNet8RuntimeVersion &gt;= v8.0"
  Result="state" />
```

**O que faz:**
1. Avalia condição: `DotNet8RuntimeVersion >= v8.0`
2. Se TRUE ? `DotNet8RuntimeInstalled = true`
3. Se FALSE ? `DotNet8RuntimeInstalled = false`

**Exemplo de resultado:**
```
SE DotNet8RuntimeVersion = "8.0.22" ENTÃO
  8.0.22 >= 8.0? ? SIM
  DotNet8RuntimeInstalled = true
FIM SE
```

**Nota:** `&gt;` = `>` (entidade XML para "maior que")

---

## ?? Condições Usadas

### DetectCondition

```xml
<ExePackage DetectCondition="DotNet8RuntimeInstalled" ... />
```

**O que faz:**
- Define a variável que indica se o componente está instalado
- Usada pelo WiX para determinar estado atual
- Se true ? Mostra como "Instalado" na UI

### InstallCondition

```xml
<ExePackage InstallCondition="NOT DotNet8RuntimeInstalled" ... />
```

**O que faz:**
- Define quando o pacote deve ser instalado
- `NOT DotNet8RuntimeInstalled` = Instalar apenas se NÃO estiver instalado
- Se false ? Pula instalação

### Lógica Completa

```
SE DotNet8RuntimeInstalled = true ENTÃO
  DetectCondition = true ? Já instalado
  NOT DotNet8RuntimeInstalled = false ? NÃO instalar
  Resultado: PULAR instalação
SENÃO
  DetectCondition = false ? Não instalado
  NOT DotNet8RuntimeInstalled = true ? Instalar
  Resultado: INSTALAR .NET Runtime
FIM SE
```

---

## ?? Localização no Registro do Windows

### Onde o .NET 8 Registra Informações

**Chave Principal:**
```
HKEY_LOCAL_MACHINE\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
```

**Valores:**

| Nome | Tipo | Exemplo | Descrição |
|------|------|---------|-----------|
| **Version** | String | "8.0.22" | Versão instalada |
| **Path** | String | "C:\Program Files\dotnet\" | Caminho de instalação |
| **InstallLocation** | String | "C:\Program Files\dotnet\shared\..." | Local dos assemblies |

**Verificar manualmente:**
1. Abrir `regedit`
2. Navegar até: `HKEY_LOCAL_MACHINE\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost`
3. Verificar valor "Version"

**PowerShell:**
```powershell
# Ler versão do .NET 8
Get-ItemProperty -Path "HKLM:\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost" -Name "Version"

# Resultado:
# Version : 8.0.22
```

---

## ?? Fluxo de Instalação

### Cenário 1: .NET 8 NÃO Instalado

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca chave
   HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
   ?
3. Chave NÃO existe
   DotNet8RuntimeVersion = null
   ?
4. ProductSearch avalia
   null >= v8.0? ? FALSE
   DotNet8RuntimeInstalled = false
   ?
5. ExePackage avalia InstallCondition
   NOT false = true ? INSTALAR
   ?
6. Executa comando
   dotnet-runtime-8.0.22-win-x64.exe /install /quiet /norestart
   ?
7. Aguarda conclusão (~30 segundos)
   ?
8. Exit code 0 ? Sucesso
   ?
9. Próximo pacote (WebView2)
```

### Cenário 2: .NET 8 JÁ Instalado

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca chave
   HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
   ?
3. Chave EXISTE
   DotNet8RuntimeVersion = "8.0.22"
   ?
4. ProductSearch avalia
   "8.0.22" >= v8.0? ? TRUE
   DotNet8RuntimeInstalled = true
   ?
5. ExePackage avalia InstallCondition
   NOT true = false ? NÃO INSTALAR
   ?
6. PULA instalação (0 segundos)
   ?
7. Próximo pacote (WebView2)
```

### Cenário 3: .NET 7 Instalado (Versão Antiga)

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca chave
   HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
   ?
3. Chave EXISTE
   DotNet8RuntimeVersion = "7.0.15"
   ?
4. ProductSearch avalia
   "7.0.15" >= v8.0? ? FALSE
   DotNet8RuntimeInstalled = false
   ?
5. ExePackage avalia InstallCondition
   NOT false = true ? INSTALAR
   ?
6. Executa instalação do .NET 8
   (Instalação lado a lado com .NET 7)
```

---

## ?? Comandos de Instalação

### Comando Usado

```
/install /quiet /norestart
```

**Flags:**

| Flag | O que faz |
|------|-----------|
| **/install** | Modo de instalação (instalar novo) |
| **/quiet** | Instalação silenciosa (sem UI) |
| **/norestart** | Não reiniciar automaticamente |

### Outros Comandos Disponíveis

```xml
<!-- Reparo -->
RepairCommand="/repair /quiet /norestart"

<!-- Desinstalação -->
UninstallCommand="/uninstall /quiet /norestart"
```

---

## ?? Exit Codes

### Códigos Configurados

```xml
<ExitCode Value="0" Behavior="success" />
<ExitCode Value="1641" Behavior="forceReboot" />
<ExitCode Value="3010" Behavior="scheduleReboot" />
<ExitCode Behavior="error" />
```

**Tabela de Exit Codes:**

| Código | Behavior | O que significa |
|--------|----------|-----------------|
| **0** | success | Instalação bem-sucedida |
| **1641** | forceReboot | Sucesso, mas requer reinicialização forçada |
| **3010** | scheduleReboot | Sucesso, mas requer reinicialização agendada |
| **Outros** | error | Erro na instalação |

---

## ? Benefícios da Detecção

### Por que Detectar?

**Sem detecção:**
```
Usuário já tem .NET 8 instalado
  ?
Bootstrapper tenta instalar novamente
  ?
Instalação desnecessária (~30 segundos)
  ?
Possível erro de "já instalado"
```

**Com detecção:**
```
Usuário já tem .NET 8 instalado
  ?
Bootstrapper detecta via registro
  ?
Pula instalação (0 segundos)
  ?
Instalação mais rápida
```

### Vantagens

| Aspecto | Sem Detecção | Com Detecção |
|---------|--------------|--------------|
| **Tempo** | +30s sempre | 0s se instalado |
| **Erros** | Pode dar erro | Evita conflitos |
| **UX** | Pior | Melhor |
| **Inteligente** | ? | ? |

---

## ?? Como Testar

### Teste 1: Sistema sem .NET 8

```powershell
# 1. Verificar que não tem .NET 8
dotnet --list-runtimes

# Resultado não deve conter:
# Microsoft.NETCore.App 8.0.22

# 2. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 3. Observar que .NET 8 é instalado
# Progresso: "Instalando .NET Runtime 8.0 x64..."

# 4. Verificar novamente
dotnet --list-runtimes

# Resultado deve conter:
# Microsoft.NETCore.App 8.0.22 [C:\Program Files\dotnet\shared\Microsoft.NETCore.App]
```

### Teste 2: Sistema com .NET 8

```powershell
# 1. Verificar que tem .NET 8
dotnet --list-runtimes

# Resultado deve conter:
# Microsoft.NETCore.App 8.0.22

# 2. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 3. Observar que .NET 8 é PULADO
# Progresso: Pula direto para próximo pacote (WebView2)

# 4. Instalação mais rápida (~30s economizados)
```

### Teste 3: Verificar Registro Manualmente

```powershell
# PowerShell
Get-ItemProperty -Path "HKLM:\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost" -Name "Version"

# Resultado esperado:
# Version : 8.0.22
```

**Ou usar regedit:**
1. Win + R ? `regedit`
2. Navegar: `HKEY_LOCAL_MACHINE\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost`
3. Verificar valor "Version"

---

## ?? Resumo

### Configuração Implementada

| Item | Configurado |
|------|-------------|
| **Arquivo** | `dotnet-runtime-8.0.22-win-x64.exe` |
| **Localização** | `Packages\dotnet-runtime-8.0.22-win-x64.exe` |
| **Compressed** | ? yes (incluído no EXE) |
| **Vital** | ? yes (obrigatório) |
| **InstallCommand** | `/install /quiet /norestart` |
| **DetectCondition** | `DotNet8RuntimeInstalled` |
| **InstallCondition** | `NOT DotNet8RuntimeInstalled` |

### Detecção Implementada

| Etapa | O que faz |
|-------|-----------|
| **1. RegistrySearch** | Busca versão no registro |
| **2. RegistrySearch** | Verifica existência |
| **3. ProductSearch** | Valida versão >= 8.0 |
| **4. DetectCondition** | Define estado atual |
| **5. InstallCondition** | Decide se instala |

### Localização no Registro

```
HKLM\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
  - Version: "8.0.22"
  - Path: "C:\Program Files\dotnet\"
```

### Condição Usada

```xml
DetectCondition="DotNet8RuntimeInstalled"
InstallCondition="NOT DotNet8RuntimeInstalled"
```

**Lógica:**
- Se instalado ? Pular
- Se não instalado ? Instalar silenciosamente

---

**? DETECÇÃO DO .NET RUNTIME 8.0 COMPLETAMENTE IMPLEMENTADA!**

**Arquivo:** ? `dotnet-runtime-8.0.22-win-x64.exe`  
**Detecção:** ? Automática via registro  
**Instalação:** ? Silenciosa (`/quiet`)  
**Condição:** ? `NOT DotNet8RuntimeInstalled`  
**Benefício:** ? Pula se já instalado (~30s economizados)  

**Pronto para uso!** ???
