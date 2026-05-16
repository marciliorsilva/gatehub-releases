# Testes Pendentes — Motivo e Caminho para Implementar

Testes documentados aqui foram analisados e deliberadamente não implementados nesta fase.
Cada um inclui o motivo e o que precisa mudar no código de produção para desbloqueá-los.

---

## 1 — LoggerService: fallback em falha de disco

**Cenário:** `LoggerService.Initialize()` falha (disco cheio / sem permissão) → Console fallback ativo, `_isInitialized = true`, nenhum loop de retry.

**Por que pulado:** `LoggerService` é uma classe estática com inicialização via lock interno. Não há ponto de injeção para `IFileSystem` ou similar. Testar requer simular `UnauthorizedAccessException` no `Directory.CreateDirectory`.

**O que desbloqueia:** Extrair `IFileSystem` (ou `ILogPathProvider`) e injetá-lo no `LoggerService.Initialize()`. Alternativa mais simples: tornar o caminho de log configurável via método estático `LoggerService.Configure(string basePath)` chamável antes da inicialização.

**Arquivo:** `src/Core/Services/LoggerService.cs`

---

## 2 — GetSystemLogsHandler: parsing e paginação

**Cenários:** 50.000 linhas → apenas 10.000 lidas via TakeLast; filtro por nível; stack trace multiline; arquivo bloqueado ignorado.

**Por que pulado:** Handler lê de caminhos hardcoded:
```csharp
string serilogDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "MHAcesso", "logs");
```
Não há injeção de caminho. Para testar `ParseSerilogFile` precisaria de `InternalsVisibleTo` ou tornar os métodos `internal`.

**O que desbloqueia:**
- Opção A (mínima): `[assembly: InternalsVisibleTo("MHAcesso.Unit.Tests")]` + tornar os 3 métodos Parse `internal static`.
- Opção B: extrair `ILogDirectoryProvider` injetável no handler.

**Arquivo:** `src/Core/IPC/Handlers/Admin/GetSystemLogsHandler.cs`

---

## 3 — TurnstileSessionManager: sessão que trava não bloqueia StopAllAsync

**Cenário:** 3 sessões — 1 trava em `StopAsync`, outras 2 encerram normalmente. `StopAllAsync` completa; sessão travada logada como erro.

**Por que pulado:** `_sessions` armazena `TurnstileServerSession` (classe concreta). Não existe `ITurnstileSession`. Para simular sessão que nunca retorna de `StopAsync`, precisaria de um `TurnstileServerSession` subclasseado ou de uma interface.

**O que desbloqueia:** Extrair interface `ITurnstileServerSession` com método `StopAsync()`. `TurnstileSessionManager._sessions` passaria a ser `ConcurrentDictionary<string, ITurnstileServerSession>`. Mudança de baixo risco (mesma assinatura pública).

**Arquivo:** `src/Core/Services/AccessControl/Lab/TurnstileSessionManager.cs`

---

## 4 — AppUpdateService: prazo de 7 dias e update obrigatório

**Cenários:** update há < 7 dias → opcional; update há >= 7 dias → `IsMandatory = true`; primeira detecção → `UpdateDetectedAt` gravado.

**Por que pulado:** `AppUpdateService` usa `DateTimeOffset.UtcNow` direto na lógica de `IsMandatory`:
```csharp
IsMandatory = noticeState?.UpdateDeadline <= DateTimeOffset.UtcNow,
```
Não há `ISystemClock` injetável. O `NoticeState` é lido/gravado em arquivo com caminho hardcoded.

**O que desbloqueia:** Injetar `Func<DateTimeOffset> getNow` ou `ISystemClock` no construtor de `AppUpdateService`. Alternativa: extrair `CalculateDeadlineInfo(AppUpdateNoticeState?, DateTimeOffset now)` como método estático testável (zero mudança de comportamento).

**Arquivo:** `src/Core/Services/AppUpdateService.cs`

---

## 5 — RealtimeCoordinator: failover e reconexão com mock de IRealtimeClient

**Cenários:** reconexão bem-sucedida na 1ª tentativa; 3 tentativas falham → `_role = Discovering`; `_stopping = true` aborta loop.

**Por que pulado:** `RealtimeCoordinator` cria `RealtimeClient` internamente (campo privado). Não existe `IRealtimeClient`. Para testar o failover sem depender de rede real, seria necessário injetar um client mockado.

**O que desbloqueia:** Extrair interface `IRealtimeClient` com `ConnectAsync`, `DisconnectAsync`, `SendAsync`, eventos `MessageReceived`/`Disconnected`. `RealtimeCoordinator` receberia `IRealtimeClient` por injeção (ou via factory). Mudança de médio risco.

**Arquivo:** `src/Core/Services/Realtime/RealtimeCoordinator.cs`

---

## 6 — XmlComandaStatusService: transação SQL completa (Fase 2)

**Cenários:** 3 UPDATEs comitados; falha no segundo → rollback completo; `rows == 0` → rollback + retorno false; cache `_cachedHasDisponivel` chamado uma vez.

**Por que pulado:** `BaseService.CreateConnectionAsync()` usa `DatabaseConnectionManager.GetConnectionString()` — singleton sem ponto de injeção. Necessita LocalDB configurado no ambiente de teste.

**O que desbloqueia:**
- Verificar se `DatabaseConnectionManager` expõe método `Configure(string connectionString)` para uso em testes.
- Se sim: criar `DatabaseFixture` que chama `DatabaseConnectionManager.Configure("Server=(localdb)\\MSSQLLocalDB;Database=MHAcessoTest;...")` em `InitializeAsync`.
- Criar projeto separado `tests/MHAcesso.Integration.Tests/` para isolar testes que dependem de banco.

**Arquivo:** `src/Core/Services/AccessControl/Lab/XmlComandaStatusService.cs`, `src/Core/Services/Base/BaseService.cs`

---

## 7 — ComandaCoreService / ComandaUsoService (Fase 2)

**Motivo:** Mesmo bloqueio da seção 6 — `BaseService.CreateConnectionAsync()`.

**O que desbloqueia:** Mesma solução da seção 6 + `DatabaseFixture` com tabelas `comanda`, `comanda_uso`, `cartao_fisico` populadas.

---

## 8 — RealtimeClient: recebimento de frames fragmentados pelo cliente

**Cenário:** servidor envia mensagem em múltiplos frames (endOfMessage=false) → `ReceiveLoopAsync` remonta corretamente via MemoryStream.

**Por que pulado:** `RealtimeServer.BroadcastAsync` e `BroadcastRawAsync` sempre enviam com `endOfMessage: true`. Não há API pública para forçar fragmentação na retransmissão. Testar requer servidor de teste customizado que envie frames fragmentados diretamente.

**O que desbloqueia:** Criar `TestWebSocketServer` mínimo (Kestrel raw ou `HttpListener`) com rota `/test-fragmented/` que aceita conexão e envia uma mensagem em fragmentos. Não exige mudança no código de produção.

**Status:** Risco real é baixo — o código de produção usa `endOfMessage: true` em todos os envios. O cenário de fragmentação é defensivo contra expansão futura de payload.
