# ?? Ordem de Execução dos Pacotes no Bundle

## App Comandas - Bootstrapper (WiX Burn)

---

## ? Ordem Configurada

### Sequência na Chain

```xml
<Chain>
  1º ? .NET Runtime 8.0 x64         (Vital=yes, 30s)
       ?
  2º ? WebView2 Runtime             (Vital=yes, 10s)
       ?
  3º ? SQL Server LocalDB           (Vital=no, 60s)
       ?
  4º ? App Comandas (MSI)           (Vital=yes, 20s)
</Chain>
```

**Tempo total:**
- Mínimo: 20s (tudo já instalado)
- Máximo: 120s (instalação completa)

---

## ?? Como o WiX Burn Controla a Ordem

### Mecanismo de Controle: Chain Sequencial

**WiX Burn Engine garante execução sequencial:**

```
???????????????????????????????????????????????
?  WiX Burn Engine (Chain Processor)         ?
???????????????????????????????????????????????
?                                             ?
?  1. Lê Chain do XML (top ? bottom)         ?
?     ?? ExePackage #1 (DotNetRuntime8)      ?
?     ?? ExePackage #2 (WebView2Runtime)     ?
?     ?? MsiPackage #3 (SqlLocalDB)          ?
?     ?? MsiPackage #4 (MainApplication)     ?
?                                             ?
?  2. Processa cada pacote em FILA           ?
?     ?? Pacote atual ? Estado: Installing   ?
?     ?? Aguarda conclusão (wait)            ?
?     ?? Verifica exit code                  ?
?     ?? Se sucesso ? Próximo pacote         ?
?        Se erro ? Rollback ou Abort         ?
?                                             ?
?  3. NÃO há execução paralela               ?
?     ?? Um pacote por vez                   ?
?     ?? Bloqueio até conclusão              ?
?     ?? Ordem XML = Ordem execução          ?
?                                             ?
???????????????????????????????????????????????
```

---

## ?? Ordem Detalhada no Bundle.wxs

### Código Atual

```xml
<Chain>

  <!-- PACOTE 1: .NET RUNTIME 8.0 X64 -->
  <ExePackage 
    Id="DotNetRuntime8"
    DisplayName=".NET Runtime 8.0 x64"
    SourceFile="Packages\dotnet-runtime-8.0.22-win-x64.exe"
    Vital="yes"
    DetectCondition="DotNet8RuntimeInstalled"
    InstallCondition="NOT DotNet8RuntimeInstalled"
    ... />

  <!-- PACOTE 2: WEBVIEW2 RUNTIME -->
  <ExePackage 
    Id="WebView2Runtime"
    DisplayName="Microsoft Edge WebView2 Runtime"
    SourceFile="Packages\MicrosoftEdgeWebview2Setup.exe"
    Vital="yes"
    DetectCondition="WebView2RuntimeInstalled"
    InstallCondition="NOT WebView2RuntimeInstalled"
    ... />

  <!-- PACOTE 3: SQL SERVER LOCALDB -->
  <MsiPackage 
    Id="SqlLocalDB"
    DisplayName="SQL Server LocalDB"
    SourceFile="Packages\SqlLocalDB.msi"
    Vital="no"
    DetectCondition="SqlLocalDBInstalled"
    InstallCondition="InstallLocalDB AND NOT SqlLocalDBInstalled"
    ... />

  <!-- PACOTE 4: APLICACAO PRINCIPAL -->
  <MsiPackage 
    Id="MainApplication"
    DisplayName="App Comandas"
    SourceFile="..\AppComandasInstaller\bin\Release\MH ACESSO - Sistema de Comandas.msi"
    Vital="yes"
    ... />

</Chain>
```

---

## ?? Fluxo de Execução Passo a Passo

### Etapa 1: Inicialização

```
Usuário clica em [Install]
  ?
WiX Burn Engine inicia
  ?
Carrega Chain do XML
  ?
Cria fila de pacotes: [Pacote1, Pacote2, Pacote3, Pacote4]
  ?
Inicia processamento sequencial
```

---

### Etapa 2: Processamento do Pacote 1 (.NET Runtime)

```
???????????????????????????????????????????????
? PACOTE 1: .NET Runtime 8.0 x64             ?
???????????????????????????????????????????????
?                                             ?
? 1. DetectCondition                          ?
?    ?? DotNet8RuntimeInstalled = ?          ?
?       ?? true ? PULAR (goto Pacote 2)      ?
?       ?? false ? CONTINUAR                 ?
?                                             ?
? 2. InstallCondition                         ?
?    ?? NOT DotNet8RuntimeInstalled = true?  ?
?       ?? true ? INSTALAR                   ?
?       ?? false ? PULAR                     ?
?                                             ?
? 3. Execução (se instalar)                  ?
?    ?? Estado: Installing                   ?
?    ?? Comando: dotnet-runtime...exe /install?
?    ?? UI: Barra de progresso 0-100%        ?
?    ?? AGUARDA conclusão (blocking wait)    ?
?                                             ?
? 4. Verificação Exit Code                   ?
?    ?? 0 ? SUCCESS                          ?
?    ?   ?? Avança para Pacote 2 ?          ?
?    ?? 1641/3010 ? SUCCESS + Reboot         ?
?    ?   ?? Agenda reboot, avança ?         ?
?    ?? Outros ? ERROR                       ?
?        ?? Vital=yes ? ABORTA ?            ?
?           ?? Inicia ROLLBACK               ?
?                                             ?
???????????????????????????????????????????????
```

**Tempo:** 0s (pulado) ou 30s (instalando)

---

### Etapa 3: Processamento do Pacote 2 (WebView2)

```
???????????????????????????????????????????????
? PACOTE 2: WebView2 Runtime                 ?
???????????????????????????????????????????????
?                                             ?
? ?? SÓ INICIA SE PACOTE 1 COMPLETOU ?      ?
?                                             ?
? 1. DetectCondition                          ?
?    ?? WebView2RuntimeInstalled = ?         ?
?       ?? true ? PULAR (goto Pacote 3)      ?
?       ?? false ? CONTINUAR                 ?
?                                             ?
? 2. Execução                                 ?
?    ?? Estado: Installing                   ?
?    ?? Comando: MicrosoftEdgeWebview2...exe ?
?    ?? AGUARDA conclusão (blocking wait)    ?
?                                             ?
? 3. Verificação Exit Code                   ?
?    ?? 0 ? SUCCESS ? Avança Pacote 3 ?     ?
?    ?? Erro ? Vital=yes ? ABORTA ?         ?
?        ?? Rollback Pacote 1 também         ?
?                                             ?
???????????????????????????????????????????????
```

**Tempo:** 0s (pulado) ou 10s (instalando)

---

### Etapa 4: Processamento do Pacote 3 (SQL LocalDB)

```
???????????????????????????????????????????????
? PACOTE 3: SQL Server LocalDB               ?
???????????????????????????????????????????????
?                                             ?
? ?? SÓ INICIA SE PACOTES 1 E 2 OK ?        ?
?                                             ?
? 1. InstallCondition                         ?
?    ?? InstallLocalDB AND NOT Installed?    ?
?       ?? false ? PULAR (goto Pacote 4)     ?
?       ?? true ? CONTINUAR                  ?
?                                             ?
? 2. Execução (se instalar)                  ?
?    ?? Estado: Installing                   ?
?    ?? MSI: SqlLocalDB.msi                  ?
?    ?? AGUARDA conclusão (blocking wait)    ?
?                                             ?
? 3. Verificação Exit Code                   ?
?    ?? 0 ? SUCCESS ? Avança Pacote 4 ?     ?
?    ?? Erro ? Vital=no ? CONTINUA ??        ?
?        ?? Log erro, mas não aborta         ?
?                                             ?
???????????????????????????????????????????????
```

**Tempo:** 0s (pulado) ou 60s (instalando)

---

### Etapa 5: Processamento do Pacote 4 (App MSI)

```
???????????????????????????????????????????????
? PACOTE 4: App Comandas (MSI Principal)     ?
???????????????????????????????????????????????
?                                             ?
? ?? SÓ INICIA SE PACOTES 1, 2 OK ?         ?
?    (Pacote 3 opcional)                      ?
?                                             ?
? 1. Sem DetectCondition                      ?
?    ?? SEMPRE INSTALA                       ?
?                                             ?
? 2. Execução                                 ?
?    ?? Estado: Installing                   ?
?    ?? MSI: MH ACESSO - Sistema...msi       ?
?    ?? Propriedades: INSTALLFOLDER, etc     ?
?    ?? AGUARDA conclusão (blocking wait)    ?
?                                             ?
? 3. Verificação Exit Code                   ?
?    ?? 0 ? SUCCESS ? COMPLETO ?            ?
?    ?? Erro ? Vital=yes ? ABORTA ?         ?
?        ?? Rollback TODOS os pacotes        ?
?                                             ?
???????????????????????????????????????????????
```

**Tempo:** 20s

---

## ?? Evitando Execução Paralela

### Por que NÃO há Execução Paralela?

**WiX Burn Engine:**
```csharp
// Pseudocódigo do WiX Burn Engine

class ChainProcessor {
    Queue<Package> packages;
    
    void ProcessChain() {
        foreach (Package package in packages) {  // ? Loop sequencial
            
            // 1. Avaliar condições
            if (!EvaluateDetectCondition(package)) {
                if (!EvaluateInstallCondition(package)) {
                    continue;  // Pular pacote
                }
            }
            
            // 2. Instalar pacote
            package.State = PackageState.Installing;
            ExecutePackage(package);  // ? Bloqueante (wait)
            
            // 3. Aguardar conclusão (NÃO retorna até terminar)
            WaitForCompletion(package);  // ? Blocking wait
            
            // 4. Verificar resultado
            if (package.ExitCode != 0 && package.Vital) {
                Rollback();  // Rollback e aborta
                return;
            }
            
            // 5. Próximo pacote
        }
    }
}
```

**Características:**
- ? **Loop foreach sequencial** (um pacote por vez)
- ? **WaitForCompletion bloqueia** (não avança até terminar)
- ? **Sem threads paralelas** (single-threaded)
- ? **Ordem XML = Ordem execução** (garantida)

---

### Exemplo Visual: Timeline

```
Tempo ?  0s      10s     20s     30s     40s     50s     60s     80s     100s    120s

Pacote 1:
[========== .NET Runtime (30s) ==========]
                                          ?
Pacote 2:                                 [==== WebView2 (10s) ====]
                                                                    ?
Pacote 3:                                                           [============= SQL LocalDB (60s) =============]
                                                                                                                   ?
Pacote 4:                                                                                                           [==== App (20s) ====]

?? Pacote 2 SÓ INICIA após Pacote 1 COMPLETAR
?? Pacote 3 SÓ INICIA após Pacote 2 COMPLETAR
?? Pacote 4 SÓ INICIA após Pacote 3 COMPLETAR

? EXECUÇÃO 100% SEQUENCIAL (NUNCA PARALELA)
```

---

## ?? Garantindo Rollback em Caso de Falha

### Mecanismo de Rollback

**WiX Burn mantém log de ações:**

```
???????????????????????????????????????????????
? Burn Engine - Action Log                   ?
???????????????????????????????????????????????
?                                             ?
? [Installed] Pacote 1: .NET Runtime 8.0     ?
? [Installed] Pacote 2: WebView2 Runtime     ?
? [Installed] Pacote 3: SQL LocalDB          ?
? [ERROR]     Pacote 4: App Comandas         ?
?                                             ?
? ? Iniciando ROLLBACK...                    ?
?                                             ?
? [Uninstalling] Pacote 3: SQL LocalDB       ?
? [Uninstalling] Pacote 2: WebView2 Runtime  ?
? [Uninstalling] Pacote 1: .NET Runtime 8.0  ?
?                                             ?
? ? Rollback completo                       ?
? ? Instalação CANCELADA                    ?
?                                             ?
???????????????????????????????????????????????
```

---

### Fluxo de Rollback Detalhado

#### **Cenário: Pacote 4 (App MSI) Falha**

```
1. Instalação Normal
   ?? Pacote 1: .NET Runtime ? SUCCESS ?
   ?? Pacote 2: WebView2     ? SUCCESS ?
   ?? Pacote 3: SQL LocalDB  ? SUCCESS ?
   ?? Pacote 4: App MSI      ? ERROR ?
      ?
2. Burn Detecta Falha
   ?? ExitCode != 0
   ?? Vital = yes
   ?? Decisão: ROLLBACK
      ?
3. Rollback Reverso (LIFO - Last In First Out)
   ?? Pacote 4: App MSI      ? Nada a fazer (não instalou)
   ?? Pacote 3: SQL LocalDB  ? Desinstalar
   ?   ?? msiexec /x SqlLocalDB.msi /quiet
   ?? Pacote 2: WebView2     ? Desinstalar
   ?   ?? MicrosoftEdgeWebview2Setup.exe /silent /uninstall
   ?? Pacote 1: .NET Runtime ? Desinstalar
       ?? dotnet-runtime...exe /uninstall /quiet
      ?
4. Sistema Volta ao Estado Anterior
   ? Rollback completo
   ? Nenhum componente instalado
```

---

### Propriedades que Controlam Rollback

#### **Vital="yes/no"**

```xml
<!-- Vital=yes: Rollback se falhar -->
<ExePackage 
  Id="DotNetRuntime8"
  Vital="yes"  ? Se falhar ? ABORTA + ROLLBACK
  ... />

<!-- Vital=no: Continua se falhar -->
<MsiPackage 
  Id="SqlLocalDB"
  Vital="no"  ? Se falhar ? CONTINUA (sem rollback)
  ... />
```

**Lógica:**

| Pacote | Vital | Falha? | Ação |
|--------|-------|--------|------|
| .NET Runtime | yes | ? | ABORTA + ROLLBACK |
| WebView2 | yes | ? | ABORTA + ROLLBACK |
| SQL LocalDB | no | ?? | CONTINUA (log erro) |
| App MSI | yes | ? | ABORTA + ROLLBACK |

---

#### **Cache="yes"**

```xml
<ExePackage 
  Id="DotNetRuntime8"
  Cache="yes"  ? Mantém no Package Cache para rollback
  ... />
```

**Como funciona:**

```
1. Instalação
   ?? Copia instalador para Package Cache
   ?   C:\ProgramData\Package Cache\{GUID}\dotnet-runtime...exe
   ?? Instala pacote
   
2. Rollback (se necessário)
   ?? Usa cópia do Package Cache
   ?? Executa desinstalação
   ?? Remove do Package Cache
```

**Benefícios:**
- ? Rollback sem mídia original
- ? Reparação rápida
- ? Desinstalação confiável

---

### Exemplo Completo de Rollback

**Cenário: App MSI corrompe durante instalação**

```
Timeline:

0s ? Pacote 1: .NET Runtime instalando...
30s ? Pacote 1: .NET Runtime ? SUCCESS

30s ? Pacote 2: WebView2 instalando...
40s ? Pacote 2: WebView2 ? SUCCESS

40s ? Pacote 3: SQL LocalDB (usuário não escolheu)
     ? PULADO

40s ? Pacote 4: App MSI instalando...
50s ? Pacote 4: App MSI ? ERROR (arquivo corrompido)

50s ? Burn detecta:
      ?? ExitCode = 1603 (erro instalação MSI)
      ?? Vital = yes
      ?? Decisão: ROLLBACK

51s ? Rollback inicia (ordem reversa):
      ?? Pacote 3: SQL LocalDB ? Não instalado, pular
      ?? Pacote 2: WebView2 ? Desinstalar... ?
      ?? Pacote 1: .NET Runtime ? Desinstalar... ?

60s ? Rollback completo
      ?? Sistema limpo
      ?? Mensagem: "Instalação falhou"

Tempo total: ~60s
Resultado: Sistema no estado original ?
```

---

## ?? Comparação: Com vs Sem Ordem Controlada

### Sem Ordem Controlada (Hipotético)

```
Pacote 1: App MSI instala primeiro
  ?
Tenta executar
  ?
Erro: .NET 8 não encontrado ?
  ?
Instalação falha, mas App já está parcialmente instalado
  ?
Rollback complexo ou impossível ?
```

### Com Ordem Controlada (Atual)

```
Pacote 1: .NET Runtime instala primeiro ?
  ?
Pacote 2: WebView2 instala ?
  ?
Pacote 3: SQL LocalDB (opcional) ?
  ?
Pacote 4: App MSI instala por último ?
  ?
Todos os pré-requisitos prontos
  ?
App funciona perfeitamente ?
  ?
Se falhar, rollback automático ?
```

---

## ?? Benefícios da Ordem Controlada

### 1. Pré-requisitos Sempre Prontos

| Ordem | Benefício |
|-------|-----------|
| .NET primeiro | App nunca falta runtime |
| WebView2 segundo | UI sempre funciona |
| SQL LocalDB terceiro | Banco pronto (se escolhido) |
| App por último | Todos os pré-requisitos OK |

### 2. Rollback Garantido

**Se qualquer pacote Vital falhar:**
- ? Rollback automático
- ? Ordem reversa (LIFO)
- ? Sistema volta ao estado anterior
- ? Nenhum "lixo" deixado

### 3. Sem Deadlocks

**Execução sequencial garante:**
- ? Sem conflitos de arquivos
- ? Sem corrida de recursos
- ? Sem deadlocks
- ? Instalação determinística

### 4. Depuração Simples

**Logs sequenciais:**
```
[10:00:00] Iniciando instalação
[10:00:01] Pacote 1: .NET Runtime - Installing
[10:00:31] Pacote 1: .NET Runtime - Success
[10:00:31] Pacote 2: WebView2 - Installing
[10:00:41] Pacote 2: WebView2 - Success
[10:00:41] Pacote 3: SQL LocalDB - Skipped
[10:00:41] Pacote 4: App MSI - Installing
[10:01:01] Pacote 4: App MSI - Success
[10:01:01] Instalação completa
```

**Fácil de:**
- ? Identificar onde falhou
- ? Reproduzir problema
- ? Calcular tempos
- ? Auditar instalação

---

## ?? Resumo

### Ordem de Execução

```
1º ? .NET Runtime 8.0 (Vital=yes, 0-30s)
     ? Blocking wait
2º ? WebView2 Runtime (Vital=yes, 0-10s)
     ? Blocking wait
3º ? SQL LocalDB (Vital=no, 0-60s)
     ? Blocking wait
4º ? App Comandas (Vital=yes, 20s)
     ? Instalação completa
```

### Como WiX Controla

| Mecanismo | Como Funciona |
|-----------|---------------|
| **Chain Sequencial** | Loop foreach, um pacote por vez |
| **Blocking Wait** | Aguarda conclusão antes de próximo |
| **Single-Thread** | Sem execução paralela |
| **Ordem XML** | Top ? Bottom = Ordem execução |
| **Exit Code Check** | Valida cada pacote antes de avançar |

### Rollback

| Situação | Ação |
|----------|------|
| **Pacote Vital falha** | ABORTA + Rollback (ordem reversa) |
| **Pacote não-Vital falha** | CONTINUA (log erro) |
| **Cache=yes** | Usa Package Cache para desinstalar |
| **Ordem reversa** | LIFO (Last In First Out) |

### Garantias

- ? **Ordem 100% garantida** (sequencial)
- ? **Nunca paralela** (blocking wait)
- ? **Rollback automático** (se Vital falhar)
- ? **Pré-requisitos prontos** (antes do app)
- ? **Sistema limpo** (em caso de falha)

---

**? ORDEM DE EXECUÇÃO COMPLETAMENTE EXPLICADA!**

**Controle:** ? WiX Burn Engine (Chain Processor)  
**Tipo:** ? Sequencial (single-threaded)  
**Ordem:** ? XML top ? bottom (garantida)  
**Paralela:** ? NUNCA (blocking wait)  
**Rollback:** ? Automático (ordem reversa LIFO)  
**Benefícios:** ? Determinística, confiável, debugável  

**Pronto para uso!** ????
