# Realtime Server — Comunicação LAN entre Máquinas

**Status:** Experimental (v3.3.6+) — failover automático desde v3.3.9
**Portas:** WebSocket `5055`, UDP discovery `5056`
**Dependência:** `Microsoft.AspNetCore.App` (shared framework .NET 8) — Kestrel sem HTTP.SYS, sem `netsh`, sem admin

---

## Visão Geral

O Realtime Server é uma camada experimental de comunicação em tempo real entre as estações da rede local. O objetivo é propagar eventos de mudança de status de comanda (bloqueio/liberação) para todas as máquinas conectadas sem precisar esperar o ciclo de polling do frontend.

> [!warning] Regra de isolamento
> Esta feature **nunca** interfere no fluxo principal. Se falhar, o sistema continua funcionando normalmente via polling. Nenhuma operação crítica depende do realtime.

> [!tip] Por que não SignalR?
> SignalR exigiria um pacote NuGet externo com pipeline completo. O servidor usa Kestrel via `<FrameworkReference Include="Microsoft.AspNetCore.App" />` — zero NuGet extras, `ListenAnyIP(5055)` sem HTTP.SYS, sem `netsh`, sem admin. O host WinForms convive com o Kestrel sem conflito.

---

## Modo de Inicializacao (v3.5.0)

`RealtimeCoordinator` suporta tres modos configurados em `appsettings.json → Realtime`:

```json
{
  "Realtime": {
    "Enabled": true,
    "Mode": "auto",
    "ServerHost": "",
    "SharedSecret": ""
  }
}
```

| Mode | Comportamento |
|---|---|
| `auto` (padrao) | Discovery UDP: primeira maquina a subir vira servidor; demais conectam como clientes |
| `server` | Inicia sempre como servidor (Kestrel) sem discovery; ignora broadcasts de discover |
| `client` | Conecta a `ServerHost` fixo; nunca promove a servidor (sem failover de promocao) |

`RealtimeStartMode` enum em `RealtimeCoordinator.cs`. Lido por `IPCManager.ReadRealtimeConfig()`.

`RealtimeStatusInfo` inclui campo `mode` (`"auto"`, `"server"` ou `"client"`).

---

## Arquitetura dos Componentes

```
┌─────────────────────────────────────────────────────────────────┐
│  IPCManager (startup)                                           │
│                                                                 │
│  new RealtimeCoordinator(enabled, startMode, serverHost)       │
│       └── StartAsync()  ──────────────────────────────────┐    │
└───────────────────────────────────────────────────────────┼────┘
                                                            │
            ┌───────────────────────────────────────────────▼──────┐
            │              RealtimeCoordinator                     │
            │   implements IRealtimeNotificationService            │
            │                                                       │
            │   ┌─────────────────┐    ┌─────────────────────┐    │
            │   │ RealtimeServer  │    │   RealtimeClient    │    │
            │   │  Kestrel WS     │    │  ClientWebSocket    │    │
            │   │  port 5055      │    │  → server:5055      │    │
            │   └────────┬────────┘    └──────────┬──────────┘    │
            │            │                        │               │
            │   ┌────────▼────────────────────────▼──────────┐   │
            │   │         RealtimeDiscoveryService           │   │
            │   │    UDP broadcast/listen  port 5056         │   │
            │   └────────────────────────────────────────────┘   │
            └───────────────────────────────────────────────────────┘
```

---

## Fluxo de Inicialização (Discovery — modo auto)

```mermaid
flowchart TD
    A([IPCManager constructor]) --> B[new RealtimeCoordinator\nenabled, startMode, serverHost]
    B --> C[StartAsync]
    C --> D{enabled?}
    D -- não --> E([idle — NullRealtimeNotificationService])
    D -- sim --> MODE{startMode?}

    MODE -- server --> SRV[RealtimeServer.StartAsync\nKestrel port 5055]
    SRV --> SRVL[RealtimeDiscoveryService.StartResponder]
    SRVL --> M([Role = SERVER])

    MODE -- client --> CLI[RealtimeClient.ConnectAsync\nws://ServerHost:5055/realtime/]
    CLI --> CLIOK{conectou?}
    CLIOK -- sim --> J([Role = CLIENT])
    CLIOK -- não --> ERR([Role = ERROR\nnunca promove a servidor])

    MODE -- auto --> F[UDP broadcast\nMH_ACESSO_REALTIME_DISCOVER\nport 5056]
    F --> G{resposta em 2s?}

    G -- sim\nMH_ACESSO_REALTIME_HERE:ip:port --> H[RealtimeClient.ConnectAsync\nws://ip:5055/realtime/]
    H --> I{conectou?}
    I -- sim --> J
    I -- não --> K

    G -- não --> K[RealtimeServer.StartAsync\nKestrel port 5055]
    K --> L[RealtimeDiscoveryService.StartResponder\nUDP listen port 5056]
    L --> M
```

> [!tip] Decisão de papel (modo auto)
> A **primeira máquina a subir** se torna servidor. As demais encontram ela via UDP e se conectam como clientes. Se o servidor cair, os clientes executam failover automático em 3 fases: reconexão ao mesmo servidor (3 tentativas × 3s) → descoberta UDP → promoção a servidor se nenhum for encontrado (v3.3.9).
>
> No modo `client`, o failover **nunca promove** esta máquina a servidor — ela entra em `Error` se não conseguir conectar.

---

## Fluxo de Propagação de Evento

```mermaid
sequenceDiagram
    participant UI as Frontend (React)
    participant H as AbrirComandaCartaoHandler
    participant DB as SQL Server
    participant C as RealtimeCoordinator
    participant WS as WebSocket Server/Client
    participant OUT as Outras Estações

    UI->>H: IPC abrirComandaCartao {numeroCartao, usuarioId}
    H->>DB: BloquearPorCartaoAsync(numeroCartao, usuarioId)
    DB-->>H: usoId
    H->>C: NotifyComandaStatusChanged(comandaId, numeroCartao, "BLOQUEADA", "cartao")
    Note over H,C: fire-and-forget — não bloqueia resposta IPC
    C->>C: FirePushEvent("realtimeStatusChanged") → IPCManager → ExecuteScriptAsync
    C-->>UI: window.handleRealtimePush(json) → realtimeStore.setStatus()
    H-->>UI: IPCResponse { success, usoId, cartao }
    Note over UI,H: Frontend chama save-comanda-xml separadamente (fluxo atômico — v3.4.0)

    C->>WS: BroadcastAsync / SendAsync
    WS-->>OUT: {"type":"ComandaStatusChanged","payload":{...}}
    Note over OUT: Outras estações recebem o evento\npelo WebSocket → realtimeStore.onComandaEvent\natualiza item individual na lista
```

> [!warning] Fire-and-forget
> A chamada `NotifyComandaStatusChanged` **nunca** bloqueia nem lança exceção para o caller. Falhas internas são silenciadas. O `IPCResponse` é retornado ao frontend **antes** de qualquer envio WebSocket.

---

## Fluxo de Liberação de Comanda

```mermaid
flowchart LR
    A[FecharComandaHandler] --> B{tipo origem}
    B -- cartao --> C[LiberarPorCartaoAsync]
    B -- mesa --> D[LiberarPorMesaAsync]
    B -- qrcode --> E[LiberarPorQrCodeAsync]
    B -- id --> F[LiberarAsync]

    C & D & E & F --> G{sucesso?}
    G -- não\njaLiberada --> H([return jaLiberada=true])
    G -- sim --> I[NotifyComandaStatusChanged\ncomandaId, 0, LIBERADA, tipoOrigem]
    I --> J([return success])
```

> [!note] Liberação usa `fecharComanda`
> `LiberacaoComandas` e `TerminalOperadorGeral` devem chamar `fecharComanda` (não `updateComanda`) para que `FecharComandaHandler` dispare `NotifyComandaStatusChanged`. Chamar `updateComanda` bypassa o handler e nenhuma notificação realtime é emitida.

---

## Protocolo de Mensagens WebSocket

Todas as mensagens são JSON codificado UTF-8, enviadas como frame `Text`.

### Estrutura base

```json
{
  "type": "ComandaStatusChanged",
  "payload": { ... },
  "timestamp": "2026-04-26T14:35:00Z",
  "senderId": "MAQUINA-01"
}
```

### Payload: ComandaStatusChanged

| Campo | Tipo | Descrição |
|---|---|---|
| `comandaId` | `int` | ID interno da comanda no banco |
| `numeroComanda` | `int` | Número físico da comanda (ex.: `31` para `#031`); `0` quando não disponível (mesa por ID, qrcode) |
| `newStatus` | `string` | `"BLOQUEADA"` ou `"LIBERADA"` |
| `origin` | `string` | `"cartao"`, `"mesa"`, `"qrcode"` ou `"id"` |
| `correlationId` | `string` | Identificador único do evento (8 chars hex) para rastreabilidade |
| `machineName` | `string` | `Environment.MachineName` da estação emissora |

---

## Protocolo de Discovery UDP

```
Porta: 5056 (UDP broadcast)

DISCOVER  → broadcast
  payload: "MH_ACESSO_REALTIME_DISCOVER"

RESPOSTA  ← unicast (do servidor para o descobridor)
  payload: "MH_ACESSO_REALTIME_HERE:{ip}:{port}"
  exemplo: "MH_ACESSO_REALTIME_HERE:192.168.1.10:5055"
```

```mermaid
sequenceDiagram
    participant A as Máquina A (nova)
    participant B as Máquina B (servidor)

    A->>B: UDP broadcast :5056\nMH_ACESSO_REALTIME_DISCOVER
    B-->>A: UDP unicast\nMH_ACESSO_REALTIME_HERE:192.168.1.10:5055
    A->>B: WebSocket UPGRADE\nws://192.168.1.10:5055/realtime/
    B-->>A: 101 Switching Protocols
    Note over A,B: Conexão estabelecida\nA recebe eventos de B via WS
```

---

## IPC Actions

| Action | Handler | Descrição |
|---|---|---|
| `getRealtimeStatus` | `GetRealtimeStatusHandler` | Retorna `RealtimeStatusInfo` |
| `startRealtime` | `StartRealtimeHandler` | Inicia coordinator manualmente |
| `stopRealtime` | `StopRealtimeHandler` | Para coordinator manualmente |

### RealtimeStatusInfo (resposta)

```typescript
{
  enabled: boolean;
  mode: "auto" | "server" | "client";   // modo configurado (v3.5.0)
  role: "server" | "client" | "connecting" | "reconnecting" | "discovering" | "error" | "disabled";
  localIp: string | null;
  port: number;
  serverAddress: string | null;     // "192.168.1.10:5055"
  connectedClients: number;         // só preenchido quando role=server
  connectedAt: string | null;       // ISO 8601
  error: string | null;
  suggestion: string | null;
  sentEventsCount: number;
  receivedEventsCount: number;
  lastEventAt: string | null;
  recentLogs: RealtimeLogEntry[];   // últimos 20 logs
}
```

---

## Tray de Status (Frontend)

Componente `RealtimeStatusTray` exibido em dois locais:

- `MainLayout.tsx` — rodapé do sidebar (`variant="dark"`)
- `AtendimentoLayout.tsx` — footer operacional (`variant="light"`)

Ícone com dot colorido no canto inferior-direito:

```
role=server        → dot verde
role=client        → dot azul
role=connecting    → dot amarelo pulsando
role=reconnecting  → dot laranja pulsando   (v3.3.9)
role=discovering   → dot amarelo pulsando   (v3.3.9)
role=error         → dot vermelho
role=disabled      → componente oculto
```

**Sem polling** — `RealtimeStatusTray` assina `realtimeStore.onStatus` e atualiza estado, contadores e logs em tempo real via push (`window.handleRealtimePush`). O botão "Recarregar" executa um fetch manual pontual como diagnóstico.

### Logs no Popover

| Nível | Cor | Prefixo | Quando |
|---|---|---|---|
| `sent` | azul | `↑ ` | evento enviado para a rede |
| `received` | verde | `↓ ` | evento recebido de outra estação |
| `info` | cinza | — | ciclo de vida (connect, start, stop) |
| `error` | vermelho | `✕ ` | falha de rede ou socket |

---

## Diagrama de Estados do Coordinator

```mermaid
stateDiagram-v2
    [*] --> Disabled : new RealtimeCoordinator(enabled=false)
    [*] --> Connecting : StartAsync()

    Connecting --> Client : servidor encontrado via UDP\nWebSocket conectou
    Connecting --> Server : nenhum servidor encontrado\nKestrel iniciado
    Connecting --> Error : exceção não tratada

    Server --> Disabled : StopAsync()
    Client --> Disabled : StopAsync()
    Reconnecting --> Disabled : StopAsync()
    Error --> Disabled : StopAsync()

    Server --> Server : cliente WS conecta/desconecta\n(ClientCount atualizado)\nFirePushEvent realtimeStatusChanged
    Client --> Reconnecting : conexão WS perdida inesperadamente\n(v3.3.9 — failover automático)

    Reconnecting --> Client : reconectou ao mesmo servidor\n(tentativa 1–3 × 3s)
    Reconnecting --> Discovering : 3 tentativas esgotadas\nprocura novo servidor via UDP
    Discovering --> Client : novo servidor encontrado
    Discovering --> Server : nenhum servidor encontrado\nesta máquina promovida a servidor
```

---

## Estrutura de Arquivos

```
src/Core/
├── Models/Realtime/
│   ├── RealtimeMessage.cs              ← frame de mensagem (+ CorrelationId, MachineName)
│   └── RealtimeStatusInfo.cs           ← DTO de status para IPC
└── Services/Realtime/
    ├── IRealtimeNotificationService.cs ← interface (1 método)
    ├── NullRealtimeNotificationService.cs ← no-op default
    ├── RealtimeServer.cs               ← Kestrel WS server; MessageReceivedFromClient event
    ├── RealtimeClient.cs               ← ClientWebSocket
    ├── RealtimeDiscoveryService.cs     ← UDP broadcast/responder
    └── RealtimeCoordinator.cs          ← orchestrador; PushEventCallback; sent/received counters

src/Core/IPC/Handlers/Realtime/
    ├── GetRealtimeStatusHandler.cs
    ├── StartRealtimeHandler.cs
    └── StopRealtimeHandler.cs

ui/src/features/realtime/
    ├── types.ts                        ← RealtimeStatusInfo, RealtimeRole, RealtimeLogLevel, ComandaStatusChangedPayload
    ├── realtimeService.ts              ← chamadas IPC
    ├── realtimeStore.ts                ← pub/sub singleton; window.handleRealtimePush
    ├── RealtimeStatusTray.tsx          ← tray com popover reativo (sem polling)
    └── index.ts
```

---

## Regras de Negócio

| # | Regra |
|---|---|
| RN01 | O realtime **nunca** bloqueia o retorno do `IPCResponse`. A notificação é fire-and-forget. |
| RN02 | Falha no realtime **nunca** propaga exceção para o handler de comanda. |
| RN03 | Polling do frontend coexiste com o realtime. O realtime é uma camada adicional, não substitui o polling. |
| RN04 | Quando outra estação altera uma comanda, `realtimeStore.onComandaEvent` atualiza o item individualmente na lista sem reload completo. Fallback para reload quando `numeroComanda = 0`. |
| RN05 | A primeira máquina a subir vira servidor. As demais viram clientes. |
| RN06 | Se o servidor cair, o cliente entra em `reconnecting` e tenta reconexão em 3 fases: (1) 3 tentativas ao mesmo servidor (intervalo 3s cada); (2) `discovering` — busca novo servidor via UDP por 3s; (3) promoção a servidor se nenhum for encontrado. |
| RN07 | `RealtimeEnabled = false` desabilita toda a feature. O coordinator não inicia e os handlers retornam `role=disabled`. |
| RN12 | No modo `client`, se `ServerHost` estiver vazio ou a conexão falhar, o coordinator entra em `Error` sem tentar virar servidor. |
| RN13 | No modo `server`, o discovery UDP nunca é iniciado como broadcast — apenas como responder passivo (escuta discovers de outros). |
| RN08 | O tray no frontend é visível apenas quando `enabled=true` e `role != disabled`. |
| RN09 | Apenas bloqueio (`abrirComandaCartao`) e liberação (`fecharComanda`) disparam eventos. Outras operações não notificam. |
| RN10 | `numeroComanda` é preenchido quando disponível no handler (cartao/mesa). Vale `0` para fluxos sem número físico imediato. |
| RN11 | Liberação deve usar `fecharComanda` (não `updateComanda`) para garantir que `FecharComandaHandler` dispara `NotifyComandaStatusChanged`. |

---

## Failover Automático (v3.3.9)

Quando a conexão WebSocket cai de forma inesperada, `RealtimeClient` dispara o evento `Disconnected`. O `RealtimeCoordinator` detecta e executa três fases sem intervenção humana:

```
Fase 1 — Reconnect (3 tentativas × 3s)
  └── tenta ConnectAsync ao mesmo serverIp:serverPort
  └── sucesso → volta para Client
  └── esgotou → Fase 2

Fase 2 — Discover (1 tentativa UDP, timeout 3s)
  └── broadcast MH_ACESSO_REALTIME_DISCOVER na rede
  └── servidor responde → ConnectAsync → volta para Client
  └── sem resposta → Fase 3

Fase 3 — Promote
  └── nenhum servidor na rede
  └── esta máquina inicia RealtimeServer (Kestrel)
  └── role = SERVER
```

Durante as fases 1 e 2, o tray exibe `reconnecting` (laranja) e `discovering` (amarelo) respectivamente.

---

## Pontos de Extensão

| Extensão futura | Como implementar |
|---|---|
| Backoff exponencial no failover | Aumentar progressivamente o intervalo nas 3 tentativas da Fase 1 |
| Mais tipos de evento | Adicionar novos `Type` em `RealtimeMessage` e novos métodos na interface |
| `RealtimeEnabled` via AppSettings | Ler `AppSettingsService.GetSettingAsync("RealtimeEnabled")` no construtor do coordinator |
| Reconhecimento de mensagem própria | Filtrar `senderId == Environment.MachineName` para ignorar eco |

---

## Como Remover a Feature

A feature foi desenhada para ser removível sem impacto no fluxo principal:

1. Remover `_realtimeCoordinator` do `IPCManager` (campo, inicialização, registro de handlers, shutdown)
2. Reverter assinaturas de `AbrirComandaCartaoHandler` e `FecharComandaHandler` para os construtores originais (sem `IRealtimeNotificationService`)
3. Excluir pastas `src/Core/Models/Realtime/`, `src/Core/Services/Realtime/`, `src/Core/IPC/Handlers/Realtime/`
4. Excluir pasta `ui/src/features/realtime/`
5. Remover imports de `RealtimeStatusBadge` em `MainLayout.tsx` e `AtendimentoLayout.tsx`
6. Remover as 3 constantes de `IPCActions.cs`

O build compila sem erros após esses passos — nenhum outro módulo depende do realtime.
