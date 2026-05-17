# CLAUDE.md — MH Controladoras

Contexto completo do projeto para uso em novas conversas. Versao atual: **1.0.2**.

Fork standalone do MH Acesso focado exclusivamente no modulo de controladoras SEC (catracas).
Sem autenticacao, sem comandas, sem realtime — apenas controle de acesso via protocolo SEC.

---

## Descricao do produto

Aplicacao desktop Windows para gerenciamento de controladoras de acesso (catracas SEC) em estabelecimentos.
Frontend React hospedado em WebView2, backend .NET 8, banco SQL Server LocalDB local.

Funcionalidades principais:
- Cadastro e gerenciamento de controladoras SEC (CRUD) com validacao de IP unico
- Formulario de cadastro/edicao em modal centralizado
- Configuracao da pasta XML via modal de configuracoes (icone ⚙ na sidebar)
- Controle de reles (acionamento manual e automatico)
- Monitoramento multi-sessao paralela via protocolo SEC (55 AA) sobre UDP e TCP
- Integracao XML: monitora pasta configuravel, processa comandas LIBERADA/BLOQUEADA em tempo real
- Log de eventos XML em `xml_eventos_log`
- Atualizacoes online via Velopack (GitHub Releases)
- Sem login/autenticacao — app abre diretamente na tela de controladoras

---

## Stack

### Backend
- .NET 8 para Windows (WinForms host)
- WebView2 para renderizar o frontend
- SQL Server LocalDB (banco local apenas — sem modo rede)
- IPC nativo C# via `window.chrome.webview.postMessage`
- Serilog erros (`%LocalAppData%\MHControladoras\logs\error-YYYYMMDD.txt`) + operacionais (`operational-YYYYMMDD.txt`) — retencao 2 dias
- AppData path: `%LocalAppData%\MHControladoras\`

### Frontend
- React 18 + TypeScript + Vite + Tailwind CSS + Lucide React
- Paleta: sidebar dark navy `#0f1b2d` / fundo principal `#f6f8fb` / cards `#ffffff` / amarelo `#f6c400`
- HashRouter — rota inicial: `/controladoras`
- Sem auth, sem MainLayout com sidebar de usuario — apenas ControladorasApp
- Layout: sidebar escura fixa (248px) + area principal flex-1
- Componentes principais: `LabConsolePage`, `ControladoraList`, `ControladoraDetails`,
  `NovaControladoraModal`, `XmlConfigModal`, `LabConsoleTab`, `EventosTab`, `XmlServidorTab`

### Instaladores
- WiX Toolset v3 — MSI em `deploy/AppComandasInstaller/`
- Burn Bootstrapper — EXE em `deploy/AppComandasBootstrapper/`
- Artefato final: `MH-Controladoras-1.0.0.exe`
- Velopack integrado para atualizacao online
- PackId: `MHControladoras`
- Repositorio publico de artefatos: `https://github.com/marciliorsilva/mh-controladoras-releases`
- Token env var: `MH_CONTROLADORAS_RELEASES_TOKEN`
- Script Velopack: `scripts/build-velopack.ps1`
- Script publicacao: `scripts/publish-velopack-github.ps1`

---

## Estrutura principal

```
mh-controladoras/
├── src/
│   ├── DesktopHost/         # WinForms host, WebView2, IPC bridge
│   └── Core/
│       ├── IPC/
│       │   ├── IPCManager.cs          # registro de handlers
│       │   ├── IPCActions.cs          # 30 constantes de action names
│       │   └── Handlers/              # handlers IPC
│       │       ├── AccessControl/     # 24 handlers prefixo "ac-"
│       │       │   └── Lab/
│       │       ├── Database/
│       │       ├── Licensing/
│       │       ├── Startup/
│       │       ├── Settings/
│       │       ├── Logs/
│       │       └── Updates/
│       ├── Models/
│       └── Services/
│           ├── DatabaseProvisionService.cs   # provisionamento LocalDB, migrações startup
│           ├── DatabaseService.cs            # conexao LocalDB
│           ├── LoggerService.cs              # Serilog wrapper estatico
│           ├── AppUpdateService.cs           # Velopack updates
│           └── AccessControl/
│               └── Lab/
│                   ├── XmlMonitorService.cs      # monitora pasta XML em tempo real
│                   ├── XmlComandaStatusService.cs # processa evento XML → xml_eventos_log
│                   ├── XmlEventParser.cs          # parse do XML Delphi (BOM, encodings)
│                   └── TurnstileSessionManager.cs # sessoes multi-controladora
├── ui/
│   └── src/
│       └── features/
│           └── lab/           # modulo AccessControl (controladoras SEC)
├── deploy/
│   ├── AppComandasInstaller/    # MSI (WiX)
│   └── AppComandasBootstrapper/ # EXE (Burn)
├── tests/
│   └── MHAcesso.Unit.Tests/     # 100 testes xUnit
├── scripts/
│   ├── build-velopack.ps1
│   └── publish-velopack-github.ps1
├── CHANGELOG.md
└── MHControladoras.csproj
```

---

## Padrao IPC

Todo IPC segue o mesmo padrao:

1. Frontend chama `window.ipc.send(actionName, payload)`
2. `IPCManager` roteia para o handler registrado (`IIPCHandler`)
3. Handler retorna `IPCResponse { success, data, error }`

Handlers AccessControl usam prefixo `"ac-"` definido inline (nao em IPCActions).

**Contagem atual:** ~30 handlers gerais + 24 handlers AccessControl (prefixo "ac-").

**Sem autenticacao:** `IpcSessionManager.EnforceIpcAuthorization = false` (default) e todas as actions sao publicas — nenhuma verificacao de sessao/role e aplicada.

---

## Banco de dados — tabelas

```sql
Config              -- configuracoes chave/valor (CAMINHO_PASTA_XML, etc.)
AppSettings         -- settings da aplicacao (tema, preferencias)
controladora_acesso -- controladoras SEC cadastradas (soft-delete com ativo=0)
xml_eventos_log     -- historico de eventos XML processados
```

### xml_eventos_log — colunas

```sql
id                INT IDENTITY PRIMARY KEY,
numero_comanda    NVARCHAR(20) NOT NULL,
status_recebido   NVARCHAR(20) NOT NULL,   -- LIBERADA | BLOQUEADA | LIDA
controladora_id   NVARCHAR(50) NULL,
relay_acionado    BIT NOT NULL DEFAULT 0,
raw_xml           NVARCHAR(MAX) NULL,
processado_em     DATETIME2 NOT NULL DEFAULT GETUTCDATE()
```

Sem tabelas de: `comanda`, `comanda_uso`, `comanda_evento`, `cartao_fisico`, `Users`.

---

## Migracoes de startup

`RunStartupMigrationsAsync` em `DatabaseProvisionService.cs`:

1. `MigrarControladoraAcessoAsync` — tabela `controladora_acesso`
2. `MigrarXmlEventosLogAsync` — tabela `xml_eventos_log`
3. `EnsureDefaultSettingsAsync` — chaves padrao em `AppSettings`

---

## Modulo AccessControl (Controladoras SEC)

- Protocolo: 55 AA sobre UDP e TCP (protocolo SEC)
- `TurnstileSessionManager` — multi-sessao paralela (uma por controladora)
- `TurnstileServerSession` — sessao isolada com trace proprio
- Tabela: `controladora_acesso` (soft-delete com `ativo=0`)
- **IP unico por controladora** — `ControladoraAcessoService.CreateAsync` e `UpdateAsync` verificam via `IsIpInUseAsync` se o IP ja esta em uso por outra controladora ativa antes de persistir. No update, o proprio ID e excluido da busca para nao gerar falso positivo. Erro retornado: `"O IP X.X.X.X ja esta associado a outra controladora."` — formulario permanece aberto para correcao.
- **Integracao XML**: `XmlMonitorService` monitora pasta configurada em `CAMINHO_PASTA_XML` (AppSettings), `XmlEventParser` parseia XML Delphi (BOM FF FE, UTF-16/UTF-8), `XmlComandaStatusService` insere em `xml_eventos_log`
- **Configuracao da pasta XML**: usuario define `CAMINHO_PASTA_XML` pelo modal `XmlConfigModal` (icone ⚙ na sidebar). Backend valida permissao de escrita antes de salvar. IPC: `get-app-setting` / `update-app-setting` / `select-folder`.
- `UpdateXmlComandaStatusHandler` (action: `ac-xml-update-status`): insere evento manual em `xml_eventos_log`
- `ProcessComandaReadHandler` (action: `ac-comanda-auto-register`): insere `status_recebido="LIDA"` em `xml_eventos_log`

---

## Instaladores

### MSI UpgradeCode
`c9401564-6081-4c2e-95b7-3559656e7d4d`

### Bundle UpgradeCode
`901A8DA4-5D90-4A88-9CA9-75DDC16E0AFD`

### Como buildar

#### 1. Publicar aplicacao
```powershell
dotnet publish MHControladoras.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
```

#### 2. Gerar MSI
```powershell
powershell -ExecutionPolicy Bypass -File .\deploy\AppComandasInstaller\BuildInstaller.ps1 -Configuration Release -SkipAppBuild
```

#### 3. Gerar EXE bootstrapper
```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" `
  deploy\AppComandasBootstrapper\AppComandasBootstrapper.wixproj `
  /p:Configuration=Release /p:Platform=x86
```

Artefato: `deploy/AppComandasBootstrapper/bin/Release/MH-Controladoras-1.0.0.exe`

### Velopack

```powershell
# Empacotar
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 1.0.0

# Publicar no GitHub Releases
$env:MH_CONTROLADORAS_RELEASES_TOKEN = "<token-com-contents-write>"
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 1.0.0
```

---

## Versionamento — onde atualizar

| Arquivo | Campo |
|---|---|
| `MHControladoras.csproj` | `<Version>`, `<AssemblyVersion>`, `<FileVersion>`, `<InformationalVersion>` |
| `deploy/AppComandasInstaller/Product.wxs` | `Version="X.X.X.0"` |
| `deploy/AppComandasInstaller/AppComandasInstaller.wixproj` | `<OutputName>` |
| `deploy/AppComandasBootstrapper/Bundle.wxs` | `Version="X.X.X.0"` e `SourceFile` do MSI |
| `deploy/AppComandasBootstrapper/AppComandasBootstrapper.wixproj` | `<OutputName>` |
| `deploy/AppComandasInstaller/BuildInstaller.ps1` | `$msiPath` |
| `CHANGELOG.md` | nova secao |
| `README.md` | versao no topo |
| `CLAUDE.md` | campo `Versao atual` no topo |
| `AGENTS.md` | secao "Ultimo trabalho" |

---

## Testes unitarios

100 testes xUnit em `tests/MHAcesso.Unit.Tests/`.
Namespace: `MHControladoras.Unit.Tests`.
Executar: `dotnet test tests/MHAcesso.Unit.Tests/MHAcesso.Unit.Tests.csproj`

Cobertura:
- `XmlParser/` — XmlEventParser (encoding BOM, falhas, IOException)
- `XmlMonitor/` — XmlMonitorService via reflexao (ScanFolderAsync)
- `AccessControl/` — TurnstileSessionManager
- `Logging/` — LoggerService (idempotencia, shutdown, fallback)
- `Updates/` — AppUpdateOptions, AppUpdateNoticeState, AppUpdateService
- `IPC/` — consistencia entre IPCActions e handlers
- `Services/` — BaseService.IsNetworkSqlException

---

## Geração de XML

`XmlGeneratorService.SaveComandaXmlAsync` grava XML diretamente no nome final (sem .tmp) apos delay configuravel (padrao 1500ms).

Formato: `COMANDA 031 BLOQUEADO.xml` / `COMANDA 031 LIBERADO.xml`

`XmlMonitorService` tem retry para `IOException` (3 tentativas, 500ms) cobrindo janela de escrita.

---

## Pontos de atencao

### LocalDB apenas
Sem modo rede. `DatabaseConfigService.GetDatabaseMode()` retorna sempre `LOCAL`.
Sem tabelas de comanda — toda integracao XML persiste em `xml_eventos_log`.

### Bootstrapper
Nao usar `BuildBootstrapper.ps1` — tem emoji que quebra PowerShell 5.1.
Sempre usar MSBuild direto.

### Sem auth
`IpcSessionManager` presente mas com `EnforceIpcAuthorization = false`.
`_publicActions` e `_adminOnlyActions` nao sao usados — todas as actions sao permitidas.

---

## Autor

Marcilio R Silva — fork standalone focado em controladoras SEC.
