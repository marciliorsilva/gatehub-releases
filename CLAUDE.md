

# CLAUDE.md — MH Acesso Sistema de Comandas

Contexto completo do projeto para uso em novas conversas. Versao atual: **3.5.5**.

---

## Descricao do produto

Aplicacao desktop Windows para controle de comandas em estabelecimentos (bares, restaurantes, eventos). Frontend React hospedado em WebView2, backend .NET 8, banco SQL Server / LocalDB.

O produto opera em rede local com multiplas estacoes (tipicamente 5 maquinas) + SQL Server compartilhado em rede.

---

## Stack

### Backend
- .NET 8 para Windows (WinForms host)
- WebView2 para renderizar o frontend
- SQL Server / LocalDB (banco local ou em rede)
- IPC nativo C# ↔ frontend via `window.chrome.webview.postMessage`
- Serilog erros (`%LocalAppData%\MHAcesso\logs\error-YYYYMMDD.txt`) + operacionais (`operational-YYYYMMDD.txt`) — retencao 2 dias
- LoggingService legado (`%AppData%\MHAcesso\Logs\mhacesso_YYYY-MM-DD.log`) — retencao 2 dias

### Frontend
- React 18 + TypeScript + Vite + Tailwind CSS + Lucide React
- Paleta: azul escuro `dark-800` (#1E293B) / `dark-900` (#0F172A) + amarelo `primary-500` (#FACC15)
- Rotas via HashRouter em `ui/src/App.tsx`
- Layout admin em `ui/src/shared/layout/MainLayout.tsx`
- Layout operacional em `ui/src/shared/layout/AtendimentoLayout.tsx`

### Instaladores
- WiX Toolset v3 — MSI em `deploy/AppComandasInstaller/`
- Burn Bootstrapper — EXE em `deploy/AppComandasBootstrapper/`
- Artefato final: `MH-Acesso-Comandas-<versao>.exe`
- Velopack integrado como base para atualizacao online manual, sem substituir WiX/Burn.
- Script Velopack: `scripts/build-velopack.ps1`.
- Publicacao Velopack: `scripts/publish-velopack-github.ps1`.
- Repositorio publico de artefatos: `https://github.com/marciliorsilva/mh-acesso-releases`.
- Bootstrap interno de dependencias no startup: WebView2 Evergreen e SQL LocalDB.
- UX de primeira execucao: `WelcomeScreen` seguido de `DependencyLoadingScreen`, reaproveitando `AppLoadingScreen` e o icone existente.

---

## Estrutura principal

```
projetoTelasMordenas/
├── src/
│   ├── DesktopHost/         # WinForms host, WebView2, IPC bridge
│   └── Core/
│       ├── IPC/
│       │   ├── IPCManager.cs          # registro de handlers, startup migrations
│       │   ├── IPCActions.cs          # constantes de action names
│       │   └── Handlers/              # um handler por action IPC
│       │       ├── Admin/
│       │       ├── AccessControl/
│       │       │   └── Lab/
│       │       └── Comandas/
│       ├── Models/
│       └── Services/
│           ├── DatabaseProvisionService.cs   # provisionamento LocalDB
│           ├── DatabaseService.cs            # banco em rede
│           ├── ComandaCoreService.cs         # bloquear/liberar (operacoes criticas)
│           ├── ComandaUsoService.cs          # ciclo de vida de uso de comanda
│           ├── ComandaService.cs             # CRUD comanda
│           ├── ComandaQrCodeService.cs       # QR code
│           ├── XmlGeneratorService.cs        # geracao de XML para integracao
│           └── AccessControl/
│               └── Lab/
│                   └── XmlMonitorService.cs  # monitora pasta XML em tempo real
├── ui/
│   └── src/
│       ├── features/
│       │   ├── atendimento/    # terminais de operacao
│       │   ├── dashboard/      # painel administrativo + SystemLogsContent
│       │   └── lab/            # modulo AccessControl (controladoras SEC)
│       └── shared/
│           └── layout/
│               └── MainLayout.tsx   # navegacao lateral, render por pagina
├── deploy/
│   ├── AppComandasInstaller/         # MSI (WiX)
│   ├── AppComandasBootstrapper/      # EXE (Burn)
│   ├── AppComandasBootstrapperUI/    # UI customizada do bootstrapper (WinForms)
│   └── SetupConfigurator/            # configurador inicial pos-instalacao
├── CHANGELOG.md
├── README.md
└── comandasXml.csproj
```

---

## Documentacao atual

Entrada principal: `docs/INDEX.md`.

Organizacao em camadas:

1. `docs/01-system-flows/` — comportamento macro
2. `docs/02-features/` — funcionalidades e regras de negocio
3. `docs/03-technical/` — implementacao, IPC, banco, deploy, logs, hardware
4. `docs/04-diagrams/` — Mermaid separado do texto

Regra de links: flow aponta para feature; feature aponta para technical; technical nao aponta para flow.

---

## Padrao IPC

Todo IPC segue o mesmo padrao:

1. Frontend chama `window.ipc.send(actionName, payload)` 
2. `IPCManager` roteia para o handler registrado (`IIPCHandler`)
3. Handler retorna `IPCResponse { success, data, error }`

Cada handler implementa `IIPCHandler` com propriedade `ActionName` e metodo `HandleAsync`.

**Registro:** todos os handlers sao registrados em `IPCManager.RegisterDefaultHandlers()` e `RegisterAccessControlHandlers()`.

**Actions definidas em:** `src/Core/IPC/IPCActions.cs`

**Contagem atual documentada:** 109 handlers IPC, sendo 24 do modulo AccessControl e 3 do modulo Realtime (`getRealtimeStatus`, `startRealtime`, `stopRealtime`).

**Atencao:** algumas constantes em `IPCActions.cs` nao possuem handler registrado nesta revisao (`logout`, `deleteUser`, `iniciarMonitoramento`, `pararMonitoramento`). O logout usado pela UI e local/em memoria.

---

## Perfis de usuario (roles)

| Role | Acesso |
|---|---|
| `ADMIN_MASTER` | tudo, incluindo Logs do Sistema e Controladoras |
| `ADMIN` | dashboard (se entitlement), usuarios, configuracoes, Controladoras |
| `OPERADOR_ENTRADA` | terminal de bloqueio |
| `OPERADOR_SAIDA` | terminal de liberacao |
| `OPERADOR_GERAL` | terminal geral |

---

## Banco de dados — tabelas principais

```sql
Users              -- usuarios do sistema
Config             -- configuracoes chave/valor (CAMINHO_PASTA_XML, etc.)
AppSettings        -- settings da aplicacao
comanda            -- cada comanda fisica (status_atual: LIBERADA/BLOQUEADA)
comanda_uso        -- registro de cada uso (entrada/saida)
comanda_evento     -- historico de eventos por comanda
cartao_fisico      -- cartoes de identificacao
controladora_acesso -- controladoras SEC (modulo AccessControl)
```

### comanda_uso — colunas completas (v3.3.0)

Tabelas criadas em v3.0 NAO tinham estas colunas. Migracao automatica roda no startup via `MigrarColunasComandaUsoAsync`:

```sql
id, comanda_id, data_entrada, data_saida,
valor_total       DECIMAL(10,2) NULL DEFAULT 0,      -- adicionada na migracao
tipo_origem       INT NOT NULL DEFAULT 1,             -- NOT NULL com DEFAULT (seguro)
origem_id         INT NULL,
usuario_entrada_id INT NULL,                          -- adicionado como NULL (nao NOT NULL)
usuario_saida_id  INT NULL,
status            NVARCHAR(20) NOT NULL DEFAULT 'ATIVO', -- NOT NULL com DEFAULT (seguro)
observacoes       NVARCHAR(500) NULL
```

**IMPORTANTE:** colunas `tipo_origem` e `status` sao NOT NULL mas tem DEFAULT — adicionar em tabela existente com dados e seguro no SQL Server (existing rows recebem o default).

---

## Migrações de startup

`RunStartupMigrationsAsync` em `DatabaseProvisionService.cs` roda em todo startup via `IPCManager`. Contem:

1. `AtualizarCheckConstraintRolesAsync` — garante roles atuais no constraint
2. `MigrarRolesUsuariosAsync` — adiciona roles novos a usuarios existentes
3. `MigrarPasswordResetAsync` — coluna `PasswordResetRequired` em `Users`
4. `MigrarControladoraAcessoAsync` — tabela `controladora_acesso`
5. `EnsureDefaultSettingsAsync` — chaves padrao em `AppSettings`
6. `MigrarColunasComandaUsoAsync` — **NOVO em 3.3.0** — todas as colunas faltantes de `comanda_uso`
7. `MigrarIndiceUnicoComandaUsoAsync` — **NOVO em 3.3.0** — `UX_ComandaUso_AtivoUnico ON comanda_uso(comanda_id) WHERE data_saida IS NULL`

`CreateTablesAsync` (chamado por `ProvisionDatabaseAsync`) tambem contem as mesmas migrações como fallback, mas so e executado quando o usuario acessa a tela de Setup.

---

## Geracao de XML

`XmlGeneratorService.SaveComandaXmlAsync` grava o XML **diretamente no nome final** (sem arquivo .tmp intermediario) apos delay configuravel (padrao 1500ms). A escrita e fire-and-forget via `Task.Run`.

Formato do nome: `COMANDA 031 BLOQUEADO.xml` / `COMANDA 031 LIBERADO.xml`

O `XmlMonitorService` ja tem retry para `IOException` (3 tentativas, 500ms) cobrindo a janela de escrita. Limpeza de .tmp orfaos e baseada em maquina+PID (nao em timestamp) para evitar clock skew em paths UNC.

---

## Modulo AccessControl (Controladoras SEC)

Modulo isolado — falha nele nao afeta o fluxo principal (try/catch em `RegisterAccessControlHandlers`).

- Protocolo: 55 AA sobre UDP e TCP (protocolo SEC)
- `TurnstileSessionManager` — multi-sessao paralela (uma por controladora)
- `TurnstileServerSession` — sessao isolada com trace proprio
- Tabela: `controladora_acesso` (soft-delete com `ativo=0`)
- Aba **Integracao XML**: monitora pasta XML e processa comandas em tempo real
- Acionamento automatico de rele ao validar comanda liberada
- Acesso: ADMIN e ADMIN_MASTER

---

## Logs do Sistema (v3.3.0 / atualizado v3.5.1)

- Pagina "Logs do Sistema" no menu lateral — somente ADMIN_MASTER
- Actions IPC: `getSystemLogs`, `clearSystemLogs`
- Handlers: `GetSystemLogsHandler`, `ClearSystemLogsHandler`
- Componente: `ui/src/features/dashboard/components/SystemLogsContent.tsx`
- Le Serilog erros (`error-*.txt`), operacionais (`operational-*.txt`) e LoggingService (`mhacesso_*.log`)
- Retencao: 2 dias em todos os arquivos de log
- Filtros por nivel e data, paginacao ate 500 entradas, expansao de stack trace
- Botao "Apagar logs" remove todos os arquivos de log desta maquina (com confirmacao)
- Filtro padrao "ERR" — selecionar "Todos" ou "Info" para ver eventos operacionais (Terminal, XML, etc.)

---

## Realtime Server (experimental — v3.3.7)

Feature experimental de comunicacao em tempo real entre estacoes na rede local.

- Protocolo: WebSocket sobre Kestrel (porta 5055) + UDP broadcast de descoberta (porta 5056)
- Papel automatico: primeira maquina a inicializar vira servidor; demais conectam como clientes
- `IRealtimeNotificationService` — interface unica; `NullRealtimeNotificationService` como default; `RealtimeCoordinator` como implementacao real
- `RealtimeCoordinator` — orquestra discovery → server ou client; logs em `ConcurrentQueue<RealtimeLogEntry>` (max 50); contadores `Interlocked`; status completo via `GetStatus()`
- Fluxo de eventos: cliente publica → servidor recebe (`MessageReceivedFromClient`) → servidor retransmite para outros clientes (`BroadcastRawAsync` excluindo sender)
- Niveis de log: `"sent"` (azul ↑) / `"received"` (verde ↓) / `"info"` (cinza) / `"error"` (vermelho)
- Push reativo: `PushEventCallback` no coordinator → `IPCManager._pendingPushEvents` → `window.handleRealtimePush(json)` na UI thread
- `realtimeStore.ts` — pub/sub singleton frontend; `onStatus` (popover) / `onComandaEvent` (listas)
- `RealtimeStatusTray` reativo via `realtimeStore.onStatus` — sem polling; atualiza imediatamente
- `BloqueioComandas` / `LiberacaoComandas` assinam `onComandaEvent` e atualizam item individual na lista
- Kestrel usa `ListenAnyIP(port)` — bind TCP direto, sem HTTP.SYS, sem `netsh`, sem admin
- `<FrameworkReference Include="Microsoft.AspNetCore.App" />` em `comandasXml.csproj` — Kestrel do shared framework .NET 8, zero NuGet extras
- Handlers IPC: `getRealtimeStatus`, `startRealtime`, `stopRealtime`
- UI: `RealtimeStatusTray` no rodape (sidebar: `variant="dark"`, footer operacional: `variant="light"`)
- Falha silenciosa — erro de porta ou rede nao bloqueia a aplicacao; sistema cai para polling normal
- Documentacao: `docs/03-technical/realtime-server.md`

---

## Concorrencia (correcoes aplicadas em v3.3.0)

O sistema opera com 5 maquinas + SQL Server em rede. Correcoes de concorrencia aplicadas:

- `BloquearAsync` / `LiberarAsync`: transacao Serializable + `UPDATE WITH (UPDLOCK)` atomico
- `IniciarUsoAsync`: transacao Serializable com range lock
- `FinalizarUsoAsync` e variantes: UPDATE direto com `UPDLOCK + ROWLOCK`
- `UpdateComandaAsync`: UPDATE com `WHERE status_atual = @statusAnterior` (otimista)
- `RegistrarEscaneamentoAsync`: UPDATE condicional atomico
- Backstop: `UX_ComandaUso_AtivoUnico` impede dois usos ativos para a mesma comanda

---

## Atualizacoes online com Velopack

Estado atual:

- Dependencia `Velopack` adicionada ao app desktop.
- `VelopackApp.Build().SetAutoApplyOnStartup(false).Run()` inicializa Velopack no startup sem aplicar update automatico.
- `AppUpdateService` centraliza verificacao, download e aplicacao de update.
- Configuracao de updates fica em `src/DesktopHost/appsettings.json` / `appsettings.example.json`, secao `Updates`.
- Fonte configurada: GitHub Releases em `marciliorsilva/mh-acesso-releases`.
- UI manual em `Configuracoes -> Atualizacao`, visivel para `ADMIN` e `ADMIN_MASTER`.
- IPC de updates: `checkAppUpdate`, `downloadAppUpdate`, `applyAppUpdate`.
- Antes de aplicar update, o fluxo chama shutdown seguro com `ApplicationExitReason.FutureUpdate`.
- Nao existe update automatico no startup.
- WiX/Burn continua sendo o instalador atual e nao foi substituido.

Shutdown seguro:

- `ApplicationShutdownService` coordena encerramento real.
- `IPCManager.PrepareForApplicationExitAsync()` para monitoramento, notificacoes e sessoes de controladora.
- `TurnstileSessionManager.StopAllAsync()` para sessoes ativas sem bloquear shutdown das demais se uma falhar.
- Clique no X continua minimizando para tray.
- Encerrar pelo tray executa shutdown real e fecha o processo.

Empacotamento manual:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 3.5.0
```

Publicacao manual no GitHub Releases:

```powershell
$env:MH_ACESSO_RELEASES_TOKEN = "<token-com-contents-write>"
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 3.5.0
```

Saida:

- Publish: `releases/velopack/publish/win-x64/`
- Pacotes: `releases/velopack/packages/`

Documentacao:

- Processo manual: `docs/deploy/online-updates.md`
- Proposta futura de GitHub Actions: `docs/deploy/github-actions-velopack.md`
- Bootstrap de dependencias: `docs/deploy/dependencies-bootstrap.md`

GitHub Actions ainda e apenas proposta. Nao criar workflow real enquanto `MH_ACESSO_RELEASES_TOKEN` ou equivalente nao estiver configurado.

---

## Bootstrap de dependencias

O app prepara dependencias em duas fases para evitar travamento e usar React sempre que possivel.

Fluxo:

1. `Program.cs` faz pre-check nativo apenas do WebView2.
2. WebView2 e detectado via `CoreWebView2Environment.GetAvailableBrowserVersionString()`.
3. Se WebView2 ja existir, nenhuma janela nativa e exibida.
4. Se faltar WebView2, `DependencyBootstrapForm` aparece como fallback minimo e executa `MicrosoftEdgeWebview2Setup.exe /silent /install`.
5. Depois que o `WebViewHost` existe, o React mostra `WelcomeScreen`.
6. `StartupGate` usa `DependencyLoadingScreen` como wrapper do loader existente e chama `ensureStartupDependencies` via IPC.
7. O backend consulta `DatabaseConfigService.GetDatabaseMode()` antes de qualquer verificacao de LocalDB.
8. Se o modo for `REDE`, LocalDB e ignorado. Se for `LOCAL`, LocalDB e validado/instalado quando necessario. Se for `NAO_CONFIGURADO`, LocalDB pode ser preparado para o setup local inicial.
9. Falhas de LocalDB sao nao bloqueantes: a UI permite `Continuar` ou `Tentar novamente`.

Instaladores locais podem ficar em `resources/installers/` no pacote publicado. WebView2 tem URL oficial configurada em `Dependencies.WebView2BootstrapperUrl`; LocalDB deve preferencialmente ser empacotado ou servido por URL controlada pelo projeto.

---

## Bootstrap de primeira execucao

O app agora bloqueia o login ate validar o estado inicial da aplicacao.

Fluxo no startup:

1. Verifica licenca.
2. Verifica configuracao de banco em `%LOCALAPPDATA%\MHAcesso\appsettings.json`.
3. Verifica `Database.SetupCompleted`.
4. Se houver setup concluido, verifica saude/conexao do banco.
5. Decide a proxima tela:
   - `license`: licenca ausente/invalida.
   - `setupDatabase`: banco nao configurado ou setup nao concluido.
   - `login`: licenca valida, setup concluido e banco configurado.

Implementacao:

- Backend: `getApplicationStartupStatus`.
- Handler: `src/Core/IPC/Handlers/Startup/GetApplicationStartupStatusHandler.cs`.
- Frontend: `ui/src/app/services/startupService.ts`.
- Gate inicial: `StartupGate` em `ui/src/App.tsx`.
- `RequireDatabase` nao permite mais renderizar login quando `isSetupCompleted=false`; redireciona para `/setup`.

Esse fluxo atende instalacao limpa via Velopack, porque o Setup.exe do Velopack nao configura banco/licenca. WiX/Burn continua funcionando porque usa o mesmo estado persistido em AppData/LocalAppData.

---

## Instalador — como buildar

### 1. Publicar aplicacao
```powershell
dotnet publish comandasXml.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
```

### 2. Gerar MSI
```powershell
powershell -ExecutionPolicy Bypass -File .\deploy\AppComandasInstaller\BuildInstaller.ps1 -Configuration Release -SkipAppBuild
```

### 3. Gerar EXE bootstrapper
```powershell
# NAO usar BuildBootstrapper.ps1 — tem emoji que quebra PowerShell 5.1
# Usar MSBuild diretamente:
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" `
  deploy\AppComandasBootstrapper\AppComandasBootstrapper.wixproj `
  /p:Configuration=Release /p:Platform=x86
```

Artefato: `deploy/AppComandasBootstrapper/bin/Release/MH-Acesso-Comandas-<versao>.exe`

### Modo reparo
`DisableModify="no"` no `Bundle.wxs` — botao "Alterar" no Painel de Controle reabre o instalador com opcoes Reparar/Remover.

---

## Versionamento — onde atualizar

Ao criar nova versao, atualizar em todos estes arquivos:

| Arquivo | Campo |
|---|---|
| `comandasXml.csproj` | `<Version>`, `<AssemblyVersion>`, `<FileVersion>`, `<InformationalVersion>` |
| `deploy/AppComandasInstaller/Product.wxs` | `Version="X.X.X.0"` |
| `deploy/AppComandasInstaller/AppComandasInstaller.wixproj` | `<OutputName>` |
| `deploy/AppComandasBootstrapper/Bundle.wxs` | `Version="X.X.X.0"` e `SourceFile` do MSI |
| `deploy/AppComandasBootstrapper/AppComandasBootstrapper.wixproj` | `<OutputName>` |
| `deploy/AppComandasInstaller/BuildInstaller.ps1` | `$msiPath` |
| `README.md` | versao no topo |
| `CHANGELOG.md` | nova secao |

---

## Pontos de atencao / decisoes tecnicas

### SQL Server em rede UNC
- NAO usar `File.Move` ou arquivos `.tmp` em paths UNC — causa `UnauthorizedAccessException` por lock de SO/antivirus
- Sempre gravar diretamente no nome final com `File.WriteAllTextAsync`

### Resiliencia de rede
- SQL Server timeout: 60s, zero retry, zero Polly/circuit breaker
- Perda de conexao durante operacao: excecao propagada ao frontend sem recuperacao automatica

### Bootstrapper
- `BuildBootstrapper.ps1` quebra no PowerShell 5.1 por emojis no codigo
- Sempre usar MSBuild direto (caminho acima)

### Migracao de banco legado (v3.0 → v3.3.0)
Script SQL manual para clientes que nao queiram aguardar o startup automatico:

```sql
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'valor_total')
    ALTER TABLE comanda_uso ADD valor_total DECIMAL(10,2) NULL DEFAULT 0;

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'tipo_origem')
    ALTER TABLE comanda_uso ADD tipo_origem INT NOT NULL DEFAULT 1;

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'origem_id')
    ALTER TABLE comanda_uso ADD origem_id INT NULL;

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_entrada_id')
    ALTER TABLE comanda_uso ADD usuario_entrada_id INT NULL;

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_saida_id')
    ALTER TABLE comanda_uso ADD usuario_saida_id INT NULL;

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'status')
    ALTER TABLE comanda_uso ADD status NVARCHAR(20) NOT NULL DEFAULT 'ATIVO';

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'observacoes')
    ALTER TABLE comanda_uso ADD observacoes NVARCHAR(500) NULL;
```

Pode rodar com a aplicacao em uso — `ALTER TABLE ADD COLUMN` com DEFAULT nao requer downtime.

---

## Changelog resumido por versao

| Versao | Data | Destaque |
|---|---|---|
| 3.5.5 | 2026-04-29 | Fix: licença preservada em Velopack repair — backup automático em %AppData%\MHAcesso\backup\ + OnAfterInstallFastCallback restaura license.json/license.dpapi/machine.id se ausentes |
| 3.5.4 | 2026-04-29 | Fix "Senha não encontrada" setup rede (useEffect closure bug), unificação AppData (ComandasXml→MHAcesso), hook uninstall Velopack (preserva licença+machine) |
| 3.5.3 | 2026-04-29 | Fix crítico: startup travado em máquina nova (NAO_CONFIGURADO skip LocalDB) + logs ERR de monitoramento antes do setup (guard DatabaseNotConfiguredException) |
| 3.5.2 | 2026-04-29 | Testes unitários (57 testes xUnit), fixes: FileNotFoundException→Failure, WebSocket close handshake, LoggerService fallback, GetSystemLogsHandler TakeLast, XmlComandaStatusService transação, auditoria Realtime |
| 3.5.1 | 2026-04-27 | Logs operacionais em "Logs do Sistema", retenção de logs 2 dias, aba Atualização para ADMIN, log de bloqueio/liberação/XML |
| 3.5.0 | 2026-04-27 | Fase 3: XML externo no backend, realtime modo configurável (auto/server/client), tela Diagnóstico ADMIN_MASTER, checklist e hash de release |
| 3.4.0 | 2026-04-26 | Geração XML atômica: dupla escrita eliminada, sucesso pós-XML, rollback de banco em falha definitiva, logs de erro |
| 3.3.9 | 2026-04-26 | Failover automático realtime, aviso de update em terminais/login, retry com backoff na gravação XML |
| 3.3.8 | 2026-04-26 | Versionamento revertido para 3 partes; 3.3.7.1 causava divergência no canal Velopack (4 partes não reconhecidas) |
| 3.3.7.1 | 2026-04-26 | Fix: liberação usava updateComanda (bypassa FecharComandaHandler), contador Enviados e popover não atualizavam |
| 3.3.7 | 2026-04-26 | Fix realtime: fluxo cliente→servidor corrigido, push reativo, logs sent/received, lista atualiza em tempo real |
| 3.3.6 | 2026-04-26 | Realtime Server experimental: WebSocket (Kestrel) + UDP discovery, RealtimeStatusTray, 109 handlers IPC |
| 3.3.5 | 2026-04-26 | Bootstrap contextual de dependencias: banco em rede ignora LocalDB e falhas locais nao bloqueiam uso/update |
| 3.3.4 | 2026-04-26 | Bootstrap de dependencias em duas fases, Welcome/Loading React e aviso de update com prazo de 7 dias |
| 3.3.3 | 2026-04-25 | UX da atualizacao online sem exposicao da URL de releases; versao atualizada |
| 3.3.2 | 2026-04-25 | Bump de versao, loading de startup/licenca revisado e textos de update com acentuacao corrigida |
| 3.3.1 | 2026-04-25 | Velopack base, verificacao manual de update ADMIN_MASTER, shutdown real seguro, bootstrap de primeira execucao |
| 3.3.0 | 2026-04-24 | Logs do Sistema, fix XML UNC, 5 correcoes de concorrencia, modo reparo instalador, migracao automatica comanda_uso |
| 3.2.1 | 2026-04-23 | Fix critico: comanda ficava "em uso" apos liberacao via catraca XML |
| 3.2.0 | 2026-04-19 | Verificacao de estado da placa (protocolo SEC), UX controladoras, toggles XML persistentes |
| 3.1.0 | 2026-04-19 | Controle manual de reles, acionamento automatico de rele, resumo dinamico XML |
| 3.0.0 | 2026-04-16 | Lab Mode XML Monitor, logging apenas erros, retencao 30 dias |
| 2.9.x | 2026-04-12~13 | Reset de senha, instancia unica, health check banco, entitlements, banners de licenca |
| 2.7.x | 2026-03-28~30 | Atalhos de teclado terminais, DatabaseConnectionManager centralizado, correcao encoding UTF-8 |

---

## Autor

Marcilio R Silva — desenvolvido para o ecossistema MH Acesso.
