# ?? Microsoft Edge WebView2 Runtime - Detecção e Instalação

## App Comandas - Bootstrapper

---

## ? O que foi Configurado

### Pacote Implementado

**Arquivo:** `MicrosoftEdgeWebview2Setup.exe`  
**Localização:** `Packages\MicrosoftEdgeWebview2Setup.exe`  
**Tamanho:** ~1.6 MB  
**Tipo:** EXE (Evergreen Standalone Installer)

```xml
<ExePackage 
  Id="WebView2Runtime"
  DisplayName="Microsoft Edge WebView2 Runtime"
  Description="WebView2 Runtime - Necessario para a interface da aplicacao"
  SourceFile="Packages\MicrosoftEdgeWebview2Setup.exe"
  InstallCommand="/silent /install"
  Compressed="yes"
  Vital="yes"
  DetectCondition="WebView2RuntimeInstalled"
  InstallCondition="NOT WebView2RuntimeInstalled">
```

---

## ?? EXE vs MSI: Por que EXE?

### Opções Disponíveis

Microsoft oferece **2 tipos** de instaladores WebView2:

| Tipo | Nome do Arquivo | Tamanho | Descrição |
|------|----------------|---------|-----------|
| **Evergreen Standalone (EXE)** | `MicrosoftEdgeWebview2Setup.exe` | ~1.6 MB | ? Usado |
| **Fixed Version (MSI)** | `MicrosoftEdgeWebView2RuntimeInstallerX64.msi` | ~150 MB | ? Não usado |

### Por que Escolhemos o EXE?

#### **1. Tamanho do Instalador**

**EXE Evergreen:**
```
Tamanho: 1.6 MB
Conteúdo: Apenas bootstrapper
Baixa: Runtime completo da internet OU instala versão local
```

**MSI Fixed Version:**
```
Tamanho: ~150 MB
Conteúdo: Runtime completo incluído
Sempre instala versão fixa (não atualiza)
```

**Impacto no Bundle:**
- Com EXE: Bundle final = ~115 MB
- Com MSI: Bundle final = ~265 MB ?

**Conclusão:** EXE economiza **~150 MB** no Bundle

---

#### **2. Atualizações Automáticas**

**EXE Evergreen:**
```
Versão: Sempre a mais recente disponível
Atualizações: Automáticas via Microsoft Edge Update
Segurança: Patches de segurança automáticos ?
```

**MSI Fixed Version:**
```
Versão: Fixa (ex: 130.0.2849.80)
Atualizações: Nenhuma (versão congelada)
Segurança: Requer novo MSI para atualizar ?
```

**Exemplo:**
```
Hoje: WebView2 130.0.2849.80 (MSI)
Amanhã: Vulnerabilidade crítica descoberta
Microsoft: Lança patch 130.0.2849.81

Com EXE Evergreen: Atualiza automaticamente ?
Com MSI Fixed: Permanece vulnerável até redistribuir novo MSI ?
```

**Conclusão:** EXE garante **segurança sempre atualizada**

---

#### **3. Compatibilidade**

**EXE Evergreen:**
```
API: Sempre compatível com APIs mais recentes
Features: Novos recursos disponíveis automaticamente
Breaking Changes: Raros (Microsoft mantém compatibilidade)
```

**MSI Fixed Version:**
```
API: Limitada à versão instalada
Features: Congeladas na versão do MSI
Breaking Changes: Possível se API mudar
```

**Conclusão:** EXE oferece **melhor compatibilidade futura**

---

#### **4. Simplicidade**

**EXE Evergreen:**
```
1 instalador ? Funciona em todas as máquinas
Não precisa escolher versão
Microsoft gerencia atualizações
```

**MSI Fixed Version:**
```
Múltiplas versões para gerenciar
Precisa redistribuir para atualizar
Cliente gerencia atualizações manualmente
```

**Conclusão:** EXE é **mais simples de manter**

---

### Resumo da Escolha

| Critério | EXE Evergreen | MSI Fixed Version | Vencedor |
|----------|---------------|-------------------|----------|
| **Tamanho** | 1.6 MB | 150 MB | ? EXE |
| **Atualizações** | Automáticas | Manuais | ? EXE |
| **Segurança** | Sempre atualizado | Versão congelada | ? EXE |
| **Compatibilidade** | Sempre compatível | Limitada | ? EXE |
| **Manutenção** | Simples | Complexa | ? EXE |
| **Offline** | ?? Baixa se necessário | ? Totalmente offline | ?? MSI |

**Conclusão Final:** **EXE Evergreen é a melhor escolha** para 99% dos casos

---

## ?? Estratégia de Detecção

### Fluxo de Detecção

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca no registro
   HKLM\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-...}
   ?
3. Lê valor "pv" (Product Version)
   ?
4. Se existe ? WebView2RuntimeInstalled = true
   Se não existe ? WebView2RuntimeInstalled = false
   ?
5. ExePackage usa InstallCondition
   ?? NOT WebView2RuntimeInstalled = true ? INSTALAR
   ?? NOT WebView2RuntimeInstalled = false ? PULAR
```

---

## ?? Detecção Detalhada

### Etapa 1: Buscar Versão no Registro

```xml
<util:RegistrySearch
  Id="SearchWebView2Runtime"
  Root="HKLM"
  Key="SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
  Value="pv"
  Variable="WebView2RuntimeVersion"
  Win64="yes"
  Result="value" />
```

**O que faz:**
1. Abre chave do registro: `HKLM\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}`
2. Lê valor "pv" (Product Version)
3. Armazena em `WebView2RuntimeVersion`

**Exemplo de resultado:**
```
WebView2RuntimeVersion = "130.0.2849.80"
```

### Etapa 2: Verificar Existência

```xml
<util:RegistrySearch
  Id="SearchWebView2RuntimeInstalled"
  Root="HKLM"
  Key="SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
  Value="pv"
  Variable="WebView2RuntimeInstalled"
  Win64="yes"
  Result="exists" />
```

**O que faz:**
1. Verifica se o valor "pv" existe
2. Retorna true/false
3. Armazena em `WebView2RuntimeInstalled`

**Exemplo de resultado:**
```
WebView2RuntimeInstalled = true
```

---

## ?? Localização no Registro

### Chave do Registro

```
HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}
```

**Por que WOW6432Node?**
- WebView2 é um componente de 32-bit (mesmo em sistemas x64)
- Windows redireciona para WOW6432Node automaticamente
- É o local correto mesmo em sistemas 64-bit ?

### Valores na Chave

| Nome | Tipo | Exemplo | Descrição |
|------|------|---------|-----------|
| **pv** | String | "130.0.2849.80" | Product Version (versão instalada) |
| **name** | String | "Microsoft Edge WebView2 Runtime" | Nome do produto |
| **UninstallString** | String | "C:\...\Installer\setup.exe --uninstall" | Comando de desinstalação |
| **version** | String | "130.0.2849.80" | Versão (igual a pv) |

### GUID do WebView2

```
{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}
```

**Importante:**
- Este GUID é **FIXO** (Microsoft)
- Nunca muda
- Mesmo GUID para Evergreen e Fixed Version
- Usado em todos os sistemas Windows

---

## ?? Verificação Manual

### PowerShell

```powershell
# Verificar se WebView2 está instalado
$webview2Key = "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"

if (Test-Path $webview2Key) {
    $version = (Get-ItemProperty -Path $webview2Key -Name "pv").pv
    Write-Host "? WebView2 Runtime instalado: $version" -ForegroundColor Green
} else {
    Write-Host "? WebView2 Runtime NÃO instalado" -ForegroundColor Red
}
```

**Resultado esperado (se instalado):**
```
? WebView2 Runtime instalado: 130.0.2849.80
```

### Regedit

1. Win + R ? `regedit`
2. Navegar: `HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}`
3. Verificar valor "pv"

### Verificar Arquivos

```powershell
# Verificar executável do WebView2
$webview2Path = "C:\Program Files (x86)\Microsoft\EdgeWebView\Application"

if (Test-Path $webview2Path) {
    $versions = Get-ChildItem $webview2Path -Directory
    Write-Host "? Versões instaladas:"
    $versions | ForEach-Object { Write-Host "   - $($_.Name)" }
} else {
    Write-Host "? WebView2 não encontrado"
}
```

**Resultado esperado:**
```
? Versões instaladas:
   - 130.0.2849.80
```

---

## ?? Condições Usadas

### DetectCondition

```xml
<ExePackage DetectCondition="WebView2RuntimeInstalled" ... />
```

**O que faz:**
- Define variável que indica se WebView2 está instalado
- Se true ? Mostra como "Instalado" na UI

### InstallCondition

```xml
<ExePackage InstallCondition="NOT WebView2RuntimeInstalled" ... />
```

**O que faz:**
- Define quando instalar
- `NOT WebView2RuntimeInstalled` = Instalar apenas se NÃO estiver instalado
- Se false ? Pula instalação

### Lógica Completa

```
SE WebView2RuntimeInstalled = true ENTÃO
  DetectCondition = true ? Já instalado
  NOT WebView2RuntimeInstalled = false ? NÃO instalar
  Resultado: PULAR instalação
SENÃO
  DetectCondition = false ? Não instalado
  NOT WebView2RuntimeInstalled = true ? Instalar
  Resultado: INSTALAR WebView2
FIM SE
```

---

## ?? Comandos de Instalação

### Comando Usado

```
/silent /install
```

**Flags:**

| Flag | O que faz |
|------|-----------|
| **/silent** | Instalação silenciosa (sem UI) |
| **/install** | Modo de instalação |

**Alternativas:**
- `/quiet` - Também funciona (alias de /silent)
- Sem flags - Instalação com UI (não recomendado)

### Outros Comandos

```xml
<!-- Reparo -->
RepairCommand="/silent /repair"

<!-- Desinstalação -->
UninstallCommand="/silent /uninstall"
```

---

## ?? Exit Codes

### Códigos Configurados

```xml
<ExitCode Value="0" Behavior="success" />
<ExitCode Value="3010" Behavior="scheduleReboot" />
<ExitCode Behavior="error" />
```

**Tabela:**

| Código | Behavior | O que significa |
|--------|----------|-----------------|
| **0** | success | Instalação bem-sucedida |
| **3010** | scheduleReboot | Sucesso, mas requer reinicialização |
| **Outros** | error | Erro na instalação |

**Nota:** WebView2 raramente requer reinicialização (código 3010 é raro)

---

## ?? Cenários de Instalação

### Cenário 1: WebView2 NÃO Instalado

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca chave
   HKLM\SOFTWARE\WOW6432Node\...\{F3017226-...}
   ?
3. Chave NÃO existe
   WebView2RuntimeInstalled = false
   ?
4. ExePackage avalia InstallCondition
   NOT false = true ? INSTALAR
   ?
5. Executa comando
   MicrosoftEdgeWebview2Setup.exe /silent /install
   ?
6. Aguarda conclusão (~10 segundos)
   ?
7. Exit code 0 ? Sucesso
   ?
8. Próximo pacote (SQL LocalDB)
```

**Tempo:** ~10 segundos

### Cenário 2: WebView2 JÁ Instalado

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca chave
   HKLM\SOFTWARE\WOW6432Node\...\{F3017226-...}
   ?
3. Chave EXISTE
   WebView2RuntimeVersion = "130.0.2849.80"
   WebView2RuntimeInstalled = true
   ?
4. ExePackage avalia InstallCondition
   NOT true = false ? NÃO INSTALAR
   ?
5. PULA instalação (0 segundos)
   ?
6. Próximo pacote (SQL LocalDB)
```

**Tempo:** 0 segundos (pulado)

### Cenário 3: WebView2 Versão Antiga

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca chave
   WebView2RuntimeVersion = "120.0.2210.91" (versão antiga)
   WebView2RuntimeInstalled = true
   ?
3. ExePackage avalia InstallCondition
   NOT true = false ? NÃO INSTALAR
   ?
4. PULA instalação
   ?
5. WebView2 Evergreen atualiza automaticamente depois ?
```

**Nota:** Mesmo versão antiga sendo detectada como instalada, o Evergreen atualiza automaticamente em background.

---

## ? Benefícios da Estratégia

### 1. Detecção Simples

**Apenas 2 pesquisas no registro:**
- Buscar versão
- Verificar existência

**Sem dependências externas:**
- Não precisa de DLLs
- Não precisa de comandos externos
- Registro é confiável

### 2. Rápida

| Cenário | Tempo |
|---------|-------|
| **WebView2 instalado** | 0s (pulado) |
| **WebView2 não instalado** | ~10s |

**Economia:** Até 10 segundos por instalação

### 3. Confiável

**Fonte oficial:**
- Microsoft registra WebView2 nesta chave
- GUID fixo e confiável
- Funciona em todas as versões do Windows

**Sem falsos positivos:**
- Se chave existe ? WebView2 está instalado ?
- Se chave não existe ? WebView2 não está instalado ?

---

## ?? Como Testar

### Teste 1: Sistema SEM WebView2

```powershell
# 1. Verificar que não tem WebView2
$webview2Key = "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
Test-Path $webview2Key
# Resultado: False

# 2. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 3. Observar que WebView2 é instalado
# Progresso: "Instalando WebView2 Runtime... (10s)"

# 4. Verificar novamente
Test-Path $webview2Key
# Resultado: True
```

### Teste 2: Sistema COM WebView2

```powershell
# 1. Verificar que tem WebView2
$webview2Key = "HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}"
Test-Path $webview2Key
# Resultado: True

# 2. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 3. Observar que WebView2 é PULADO
# Progresso: Pula direto para próximo pacote (SQL LocalDB)

# 4. Instalação mais rápida (~10s economizados)
```

---

## ?? Resumo

### Configuração Implementada

| Item | Valor |
|------|-------|
| **Arquivo** | `MicrosoftEdgeWebview2Setup.exe` |
| **Tipo** | EXE Evergreen Standalone |
| **Tamanho** | 1.6 MB |
| **Compressed** | ? yes |
| **Vital** | ? yes |
| **InstallCommand** | `/silent /install` |
| **DetectCondition** | `WebView2RuntimeInstalled` |
| **InstallCondition** | `NOT WebView2RuntimeInstalled` |

### Motivo da Escolha do EXE

| Razão | Benefício |
|-------|-----------|
| **1. Tamanho** | Economiza ~150 MB no Bundle |
| **2. Atualizações** | Automáticas via Microsoft Edge Update |
| **3. Segurança** | Patches de segurança sempre atualizados |
| **4. Compatibilidade** | Sempre compatível com APIs mais recentes |
| **5. Simplicidade** | Não precisa gerenciar versões |

### Estratégia de Detecção

**Chave do Registro:**
```
HKLM\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}
```

**Valor:** `pv` (Product Version)

**Lógica:**
- Se chave existe ? Instalado ? Pular
- Se chave não existe ? Não instalado ? Instalar

**Tempo:**
- Instalado: 0s (pulado)
- Não instalado: ~10s

---

**? WEBVIEW2 RUNTIME COMPLETAMENTE CONFIGURADO!**

**Arquivo:** ? `MicrosoftEdgeWebview2Setup.exe`  
**Tipo:** ? EXE Evergreen (melhor escolha)  
**Tamanho:** ? 1.6 MB (economiza ~150 MB)  
**Detecção:** ? Automática via registro  
**Instalação:** ? Silenciosa (`/silent`)  
**Atualizações:** ? Automáticas (Evergreen)  
**Condição:** ? `NOT WebView2RuntimeInstalled`  

**Pronto para uso!** ?????
