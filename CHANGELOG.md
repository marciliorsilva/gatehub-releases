# Changelog — MH Controladoras

Todas as mudanças notáveis neste projeto serão documentadas neste arquivo.

---

## [1.0.2] — 2026-05-16

### Adicionado

- **Configuração de pasta XML via interface** — ícone de engrenagem (⚙) na sidebar abre o modal `XmlConfigModal`, que permite ao usuário selecionar ou digitar o caminho da pasta onde os XMLs de comando são gerados pelo PDV externo. O caminho é lido e salvo na chave `CAMINHO_PASTA_XML` da tabela `AppSettings` via IPC (`get-app-setting` / `update-app-setting`). O botão "Selecionar" aciona o diálogo nativo de pasta via `select-folder` IPC. Validação de permissão de escrita feita pelo backend.

- **Modal de cadastro e edição de controladora** — formulário movido de painel colapsável inline para modal centralizado com overlay (`NovaControladoraModal`). Erros de validação (ex: IP já em uso) exibidos dentro do modal sem fechá-lo, evitando perda de dados preenchidos.

- **Aba Visão Geral** — nova aba padrão em `ControladoraDetails` com 4 cards informativos: Conexão (IP + portas), Operação (leitora + acesso), Relés (relay acesso, retrocesso e tempo) e Sessão (status, uptime, keep-alives, último erro). O summary strip (IP | Leitora | Acesso | Tempo relay) fica oculto nessa aba para evitar duplicidade de informação.

- **labService**: adicionadas funções `getAppSetting`, `updateAppSetting` e `selectFolder` que expõem os IPC actions `get-app-setting`, `update-app-setting` e `select-folder` ao frontend.

### Alterado

- **Layout da tela principal** — sidebar esquerda com fundo dark navy (`#0f1b2d`), campo de busca por nome/IP, botão `+ Nova Controladora` em amarelo e footer com contador de conexões ativas. Top bar duplicado removido.

- **Ações reorganizadas no header** — botão "Verificar placa" removido do header (funcionalidade mantida na aba Diagnóstico). Botão "Excluir" movido para menu dropdown `⋯`, reduzindo poluição visual. Breadcrumb `Controladoras › Nome` removido.

- **ControladoraList** — estilos atualizados para fundo dark: hover suave (`rgba(255,255,255,0.05)`), seleção com borda amarela e fundo translúcido (`rgba(246,196,0,0.12)`), badge "Conectada" com visual discreto em verde escuro.

---

## [1.0.1] — 2026-05-16

### Adicionado

- **Validação de IP único por controladora** — ao criar ou editar uma controladora, o backend verifica se o IP informado já está associado a outra controladora ativa. Se houver conflito, retorna erro com a mensagem `"O IP X.X.X.X já está associado a outra controladora."` e o formulário permanece aberto para correção. A verificação é feita via query SQL com exclusão do próprio ID no caso de edição, prevenindo falso positivo quando o usuário salva sem alterar o IP.

---

## [1.0.0] — 2026-05-16

### Inicial
- Fork do projeto MH Acesso v3.5.5
- Produto standalone focado exclusivamente no módulo de controladoras/catracas SEC
- Sem terminais de comandas, sem login, sem dashboard operacional
- Banco de dados local (SQL Server LocalDB) — sem modo rede
- Validação de licença mantida (mesmo mecanismo do MH Acesso)
- Updates online via Velopack + repositório `mh-controladoras-releases`
- Protocolo SEC 55 AA via UDP/TCP
- Integração com PDV externo via pasta XML
- Acionamento automático de relay ao receber XML válido

---

## [3.5.5] - 2026-04-29

### Corrigido

- **Licença e machine.id preservados durante Velopack repair/reinstall** — o Velopack usa `%LocalAppData%\MHAcesso\` como diretório de instalação (PackId=MHAcesso). Durante repair ou reinstalação, o instalador limpava esse diretório inteiro, apagando `license.json`, `license.dpapi` e `machine.id` e forçando reativação manual. Corrigido com mecanismo de backup/restore: a cada inicialização do app, os 3 arquivos são copiados para `%AppData%\MHAcesso\backup\` (diretório de roaming — nunca tocado pelo Velopack). O hook `OnAfterInstallFastCallback` restaura automaticamente do backup para `%LocalAppData%\MHAcesso\` quando detecta arquivos ausentes após um repair ou reinstalação, preservando a licença e o machine.id sem necessidade de reativação.

---

## [3.5.4] - 2026-04-29

### Corrigido

- **"Senha não encontrada" ao criar banco em rede** — `NetworkDatabase.tsx` usava `useEffect` com `[status]` como dependência para limpar a senha do `sessionStorage`. Quando o status mudava de `testing` para `success`, o React executava o cleanup da renderização anterior (que capturava `status='testing'`), avaliava `'testing' !== 'success'` como `true` e chamava `clearNetworkPassword()` antes de o `SetupProgress` conseguir ler a senha. Corrigido: cleanup convertido para ref-based (`statusRef`) rodando apenas no unmount do componente, garantindo que a senha só é apagada ao sair da tela, nunca em transições de status internas.

- **Hook de desinstalação Velopack** — adicionado `OnBeforeUninstallFastCallback` no startup do Velopack que limpa logs, cache WebView2, Installers, `appsettings.json`, `access-control-configs.json` e o diretório legado `ComandasXml`. `license.json`, `license.dpapi` e `machine.id` são **preservados** para permitir reativação sem redigitar a licença após reinstalação.

### Alterado

- **Unificação de diretórios AppData** — `%LocalAppData%\ComandasXml` eliminado: `WebView2Data` movido para `%LocalAppData%\MHAcesso\WebView2Data` e `access-control-configs.json` das controladoras movido para `%LocalAppData%\MHAcesso\access-control-configs.json`. O app agora usa apenas `%LocalAppData%\MHAcesso` como raiz de dados locais. O hook de desinstalação limpa o diretório `ComandasXml` legado em máquinas com versões anteriores.

- **Velopack PackId e PackTitle atualizados** — `PackId` alterado de `MH-Acesso-Comandas` para `MHAcesso` (alinha com o diretório AppData unificado); `PackTitle` alterado para `"MH Acesso - Sistema de Comandas"` (com hífen e maiúsculas corretas). Impacto: usuários com instalação Velopack anterior ao 3.5.4 serão tratados como nova instalação pelo canal de updates; instalações via WiX/Burn não são afetadas.

---

## [3.5.3] - 2026-04-29

### Corrigido

- **Tela presa em "preparando ambiente" na primeira instalação** — `DependencyService.EnsureStartupDependenciesAsync` e `CheckStartupDependencies` tratavam o modo `NAO_CONFIGURADO` igual ao modo `LOCAL`, tentando instalar o `SqlLocalDB.msi` antes de o usuário escolher o tipo de banco. Como o instalador não está disponível no pacote Velopack e não há URL de download configurada para ele, a chamada IPC bloqueava indefinidamente. O `StartupGate` aguardava a resposta e a tela nunca avançava para a validação de licença nem para o setup. Corrigido: modo `NAO_CONFIGURADO` retorna sucesso imediatamente em ambas as funções. A instalação do LocalDB é responsabilidade exclusiva da tela `LocalDatabase` no fluxo de setup, acionada somente quando o usuário escolhe "Banco Local".

- **Logs ERR em cascata no arquivo de erros durante setup inicial** — `ComandaMonitoramentoService.Iniciar()` é chamado no `IPCManager.Initialize()` (WebView pronto) sem verificar se o banco está configurado. O timer disparava imediatamente e cada ciclo gerava 6 entradas `[ERR]` por `DatabaseNotConfiguredException` (`VerificarComandasAbertasMuitoTempoAsync`, `VerificarMesasSemPedidoAsync`, `VerificarComandasValorAltoAsync`, `VerificarQrCodesExpirandoAsync`, `VerificarAltaOcupacaoAsync`, `CalcularEstatisticasAsync`). Corrigido: `ExecutarVerificacaoAsync` verifica `DatabaseConnectionManager.Instance.GetConnectionString()` no início do ciclo; se `DatabaseNotConfiguredException` for lançada, pula o ciclo silenciosamente. O timer permanece ativo — quando o setup concluir e a connection string for persistida, o próximo tick executa normalmente sem necessidade de reiniciar o serviço.

---

## [3.5.2] - 2026-04-29

### Adicionado

- **Projeto de testes unitários** — `tests/MHAcesso.Unit.Tests/` com 57 testes (xUnit 2.7 + NSubstitute 5.1). Cobertos: `XmlEventParser` (16 cenários: encoding BOM UTF-16 LE/BE/UTF-8, eventos C/L/desconhecido, ORIGEM interna, arquivo em uso, arquivo inexistente, malformado, campos ausentes), `XmlMonitorService` (12 cenários: processamento, BackendProcessor, arquivo interno, erro de parse, 6 arquivos em paralelo, deduplicação, Clear), `RealtimeClient/Server` (11 cenários: conexão, offline, reconexão sem leak, envio/recepção, close handshake, frames fragmentados), `AppUpdateOptions` (9 cenários: URL, defaults, trim), `TurnstileSessionManager` (4 cenários: StopAllAsync/StopAsync sem sessões). Cenários que exigem refatoração documentados em `tests/MHAcesso.Unit.Tests/SKIPPED.md`.

### Corrigido

- **`XmlEventParser`: arquivo inexistente retorna `Failure` em vez de exceção** — `FileNotFoundException` (subclasse de `IOException`) era relançada pela cláusula de retry, causando exceção não tratada ao tentar parsear um arquivo deletado entre o scan e o processamento. Corrigido: `FileNotFoundException` capturada antes da `IOException` genérica e convertida em `XmlParseResult.Failure`.

- **`RealtimeServer`: handshake de fechamento WebSocket completo** — ao receber frame `Close` de um cliente, o servidor quebrava o loop e chamava `ws.Dispose()` sem enviar o frame de confirmação (`CloseAsync`). Clientes recebiam `WebSocketException: The remote party closed the WebSocket connection without completing the close handshake`. Corrigido: `ws.CloseAsync(NormalClosure)` executado quando `ws.State == CloseReceived` antes do dispose.

- **`LoggerService`: fallback de console inicializa `_opLogger` e `_isInitialized`** — ao falhar a inicialização em disco, o logger operacional (`_opLogger`) não era atribuído ao fallback de console, causando `NullReferenceException` em chamadas subsequentes a `LoggerService.Operational`. Também corrigido: `_isInitialized = true` no bloco catch para evitar loop de reinicialização.

- **`GetSystemLogsHandler`: leitura de arquivos grandes com `File.ReadLines` + `TakeLast`** — três parsers usavam `File.ReadAllLines` que carrega o arquivo inteiro em memória. Substituído por `File.ReadLines(...).TakeLast(10_000)` para limitar a 10.000 linhas por arquivo sem alocar o buffer completo. Constante `MaxLinesPerFile = 10_000` centraliza o limite.

- **`XmlComandaStatusService`: operações de banco dentro de transação com `CommandTimeout`** — os UPDATEs de `AtualizarStatusPorNumeroAsync` executavam sem transação e sem timeout explícito. Agora envolvidos em `BeginTransaction(ReadCommitted)` com commit/rollback e `CommandTimeout = 30` em cada comando. DDL check (`INFORMATION_SCHEMA`) movido para fora da transação e resultado cacheado estaticamente (`_cachedHasDisponivel volatile int`).

- **`XmlGeneratorService`: logs `Info` desnecessários removidos** — dois `LoggerService.Info` em `GenerateComandaXml` logavam início e fim de cada geração de XML. Com retenção de 2 dias e múltiplos terminais, gerava ruído nos logs operacionais sem valor diagnóstico.

### Alterado

- **Auditoria técnica — melhorias de qualidade no Realtime** — `RealtimeClient`: `ConnectAsync` cancela e descarta `_cts`/`_ws` anteriores antes de criar novos (sem leak em reconexão); buffer de recepção 4 KB → 16 KB; `ReceiveLoopAsync` usa `do/while (!result.EndOfMessage)` + `MemoryStream` para remontar frames fragmentados; `DisconnectAsync` descarta `_cts` e zera `_ws`. `RealtimeServer`: buffer 4 KB → 16 KB; `HandleConnectionAsync` usa mesmo padrão `do/while` para reassembly server-side. `RealtimeCoordinator`: leitura de `_role` em `OnClientDisconnected` protegida por `lock(_statusLock)` via snapshot; `HandleClientDisconnectedAsync` captura `_serverIp`/`_serverPort` dentro do lock antes do loop de reconexão. `XmlMonitorService`: `SemaphoreSlim` convertido para `using var` para garantia de dispose. `IPCManager`: serialização JSON dupla removida — `safeJson` gerado uma única vez e reutilizado no log de debug.

---

## [3.5.1] - 2026-04-27

### Adicionado

- **Logs operacionais visíveis em "Logs do Sistema"** — a tela de Logs do ADMIN_MASTER agora exibe além dos erros (Serilog `error-*.txt`) também os eventos operacionais (Serilog `operational-*.txt`): bloqueio/liberação de comandas, geração de XML e eventos do módulo AccessControl. A coluna "Fonte" exibe a categoria do evento (Terminal, XML, Realtime, etc.). Filtro "Info (INF)" ou "Todos" para visualizar.

### Corrigido

- **Aba Atualização disponível para ADMIN** — `AtualizacaoSistema.tsx` bloqueava ADMIN com `return null` pois verificava apenas `isAdminMaster`. Corrigido com `isAdmin = ADMIN_MASTER || ADMIN`; verificar, baixar e aplicar atualização agora funcionam para ambos os perfis.

- **Logs operacionais registrados nos terminais** — `AbrirComandaCartaoHandler` e `FecharComandaHandler` agora chamam `LoggerService.Operational("Terminal", ...)` após cada operação bem-sucedida. `XmlGeneratorService` registra `LoggerService.Operational("XML", ...)` após escrita bem-sucedida em ambos os métodos (`SaveComandaXmlAsync` e `WriteXmlDirectAsync`).

### Alterado

- **Retenção de logs reduzida para 2 dias** — `error-*.txt` e `operational-*.txt` (Serilog): `retainedFileCountLimit` e `retainedFileTimeLimit` alterados de 30/14 dias para 2 dias. `mhacesso_*.log` (LoggingService legado): `CleanOldLogs` alterado de 30 para 2 dias. Reduz ocupação de disco em ambientes de produção contínua.

- **Botão "Apagar logs" limpa também os operacionais** — `ClearSystemLogsHandler` agora deleta `error-*.txt` e `operational-*.txt` explicitamente (antes usava `*.txt` genérico).

---

## [3.5.0] - 2026-04-27

### Adicionado

- **Processamento de XML externo no backend (Fase 3 item 2)** — `XmlMonitorService` agora processa eventos XML externos diretamente via `XmlComandaStatusService` sem depender de aba aberta no frontend. Callback `BackendProcessor` injetado pela cadeia `IPCManager → TurnstileSessionManager → TurnstileServerSession → XmlMonitorService`. Arquivos internos (`ORIGEM=INTERNA`) continuam ignorados.

- **Realtime com modo configurável (Fase 3 item 3)** — `RealtimeCoordinator` suporta `RealtimeStartMode`: `Auto` (comportamento anterior — discovery UDP), `Server` (inicia sempre como servidor, sem discovery), `Client` (conecta a `ServerHost` fixo, nunca promove a servidor). Configuração em `appsettings.json → Realtime.Mode` e `Realtime.ServerHost`. Retrocompatível — `Mode` ausente mantém `auto`.

- **Tela de Diagnóstico Operacional (Fase 3 item 5)** — nova página "Diagnóstico" no menu lateral (ADMIN_MASTER). Agrega banco (latência, connection string mascarada, migrações, duplicidades, índice único), XML (pasta, existência, arquivos pendentes), Realtime (papel, servidor, contadores), versão do assembly e status de licença. IPC action `getDiagnosticInfo`.

- **Checklist de release e script de hash (Fase 3 item 4 parcial)** — `docs/deploy/release-checklist.md` documenta etapas obrigatórias antes de publicar. `scripts/hash-artifacts.ps1` calcula SHA-256 dos artefatos e grava em `releases/checksums-<versão>.txt`. Permissões mínimas do token GitHub documentadas.

---

## [3.4.0] - 2026-04-26

### Corrigido

- **Dupla escrita de XML no bloqueio eliminada** — `AbrirComandaCartaoHandler` gerava o XML em background e o frontend chamava `save-comanda-xml` separadamente, resultando em dois writes concorrentes no mesmo arquivo. XML removido do handler; apenas o frontend controla a geração.

- **Mensagem de sucesso agora aguarda o XML** — `SaveComandaXmlHandler` usava fire-and-forget e retornava imediatamente antes de gravar. Agora usa `WriteXmlDirectAsync` (escrita síncrona com retry/backoff idêntico), respondendo ao IPC somente após o arquivo existir no disco. Todos os terminais (BloqueioComandas, LiberacaoComandas, TerminalOperadorGeral, DetalheComandaLiberacao) exibem mensagem de sucesso apenas após a confirmação real.

- **Rollback de banco em falha definitiva de XML** — se a escrita falhar após 4 tentativas, o handler reverte a operação no banco: bloqueio é desfeito via `LiberarPorCartaoAsync`, liberação é desfeita via `BloquearPorCartaoAsync`. O frontend exibe mensagem diferenciada: "Falha ao gerar XML — operação cancelada e revertida" (rollback OK) ou "Comanda atualizada no banco mas XML não gravado. Contate o administrador" (rollback também falhou).

- **Logging de erros no caminho crítico XML+banco** — `LoggerService.Error` registrado em falha de escrita definitiva, rollback executado e falha de rollback (estado crítico). Facilita diagnóstico do fluxo de maior impacto operacional.

---

## [3.3.9] - 2026-04-26

### Adicionado

- **Failover automático do Realtime Server** — quando o servidor cai, os clientes detectam a desconexão e executam três fases automaticamente: (1) reconexão ao mesmo servidor (3 tentativas × 3s), (2) descoberta de novo servidor via UDP broadcast, (3) promoção desta máquina a servidor se nenhum for encontrado. Novos estados `reconnecting` e `discovering` refletidos no popover do `RealtimeStatusTray` (laranja e amarelo pulsantes).

- **Aviso de atualização em terminais operacionais** — `UpdateNotice` exibido em todos os terminais (`AtendimentoLayout`). Durante o prazo de 7 dias: banner discreto com versão disponível e mensagem "Informe ao administrador". Após o prazo: modal bloqueante com opção "Fechar sistema". Botão "Atualizar agora" exibido apenas para `ADMIN_MASTER`.

- **Aviso de atualização na tela de login** — `UpdateNotice` adicionado à `LoginPage`. Modal obrigatório (overlay `fixed`) exibido quando o prazo de grace period expira mesmo sem usuário logado, impedindo uso do sistema sem atualizar.

### Corrigido

- **Erro recorrente de lock em XML no caminho UNC** — `XmlGeneratorService.SaveComandaXmlAsync` implementa retry com backoff: 4 tentativas com gaps de 300ms / 800ms / 1500ms. `IOException` transitória (arquivo em uso por PDV externo, antivírus ou `XmlMonitorService`) gera apenas log de console nas tentativas intermediárias. `LoggerService.Error` é chamado somente após esgotar todas as tentativas ou em erro não recuperável (permissão, path inválido).

---

## [3.3.8] - 2026-04-26

### Corrigido

- **Versionamento revertido para 3 partes** — a versão `3.3.7.1` foi implementada de forma indevida usando 4 partes (`X.X.X.X`). O Velopack exige SemVer de 3 partes e não reconhece versões de 4 partes como atualização de versões anteriores de 3 partes (o feed ficaria com `3.3.7 == 3.3.7` e nunca entregaria o update). O projeto volta ao padrão `X.X.X` para garantir que o canal de atualizações online funcione corretamente sem divergências entre versão do assembly e versão Velopack.

---

## [3.3.7.1] - 2026-04-26

### Corrigido

- **Contador "Enviados" e popover não refletiam liberação** — `LiberacaoComandas` e `TerminalOperadorGeral` chamavam `updateComanda` para liberar comandas, que bypassa `FecharComandaHandler` e nunca dispara `NotifyComandaStatusChanged`. Ambos os componentes agora usam `fecharComanda` (com `tipoOrigem: 'cartao'`), garantindo que bloqueio e liberação incrementam o contador e atualizam o popover em tempo real.

---

## [3.3.7] - 2026-04-26

### Corrigido

- **Fluxo cliente → servidor → clientes corrigido** — o servidor WebSocket agora lê mensagens dos clientes conectados e as retransmite para as demais estações (`BroadcastRawAsync` excluindo o sender). Antes, mensagens dos clientes eram recebidas e descartadas silenciosamente.

- **Logs exibem número da comanda** — `AbrirComandaCartaoHandler` e `FecharComandaHandler` agora passam o `numeroComanda` real (ex.: `#031`) para o coordinator. Logs exibiam `id=42` antes da correção.

- **Contador "Enviados" funciona em bloqueio e liberação** — ambas as operações incrementam o contador corretamente e exibem o número da comanda no log.

### Adicionado

- **Popover do Realtime totalmente reativo** — `RealtimeStatusTray` não usa mais polling de 30s. Subscreve ao `realtimeStore` via push event (`window.handleRealtimePush`) e atualiza estado, contadores e logs em tempo real sem clique manual. O botão "Recarregar" permanece como diagnóstico opcional.

- **Atualização da lista de comandas via realtime** — `BloqueioComandas` e `LiberacaoComandas` assinam `realtimeStore.onComandaEvent`. Quando outra estação altera uma comanda, o item é atualizado individualmente na lista sem reload completo. Fallback para reload quando o número não está disponível (mesa, qrcode por ID).

- **Diferenciação visual de logs enviados/recebidos** — novos níveis `sent` (azul `↑`) e `received` (verde `↓`) substituem o genérico `event`. Erros continuam vermelho, mensagens de sistema continuam cinza.

- **Push IPC backend → frontend** — `IPCManager` registra callback no `RealtimeCoordinator` e enfileira eventos push (`_pendingPushEvents`) processados na UI thread via `ExecuteScriptAsync("window.handleRealtimePush(...)")`.

- **`CorrelationId` e `MachineName` no payload** — cada evento agora carrega identificador único de correlação e nome da máquina de origem para rastreabilidade e depuração.

### Tecnico

- `realtimeStore.ts` — pub/sub singleton; `onStatus` / `onComandaEvent`; registra `window.handleRealtimePush` no import.
- `RealtimeLogLevel` expandido: `"info" | "sent" | "received" | "error"` (era `"info" | "event" | "error"`).
- `ComandaStatusChangedPayload` adicionado ao `types.ts` do frontend.
- `webview.d.ts` declarações adicionadas: `handleIPCResponse`, `handleRealtimePush`, `pendingRequests`.

---

## [3.3.6] - 2026-04-26

### Adicionado

- **Realtime Server experimental** — comunicacao em tempo real entre estacoes via WebSocket (Kestrel) + descoberta automatica por UDP broadcast. A primeira maquina a inicializar assume o papel de servidor; as demais conectam como clientes. Eventos de bloqueio/liberacao de comanda sao propagados instantaneamente para todas as estacoes na rede local.
- **RealtimeStatusTray** — icone de bandeja no rodapé da aplicacao com popover detalhado: estado, papel (servidor/cliente), IP local, porta, clientes conectados, contadores de eventos enviados/recebidos, logs recentes expandiveis e botoes de atualizar e copiar diagnostico.
- **Deteccao inteligente de porta em uso** — quando a porta 5055 esta ocupada, o coordinator registra erro amigavel com sugestao de diagnostico (`netstat`), sem travar a aplicacao. O sistema continua funcionando em modo offline (polling normal).
- **Kestrel em vez de HttpListener** — servidor WebSocket usa Kestrel com `ListenAnyIP`, que faz bind TCP direto sem passar pelo HTTP.SYS do Windows. Elimina o erro "Acesso negado" sem exigir `netsh http add urlacl` nem privilegios de administrador.

### Tecnico

- `<FrameworkReference Include="Microsoft.AspNetCore.App" />` adicionado ao `.csproj` para usar Kestrel do shared framework .NET 8 sem pacotes NuGet extras.
- Novos handlers IPC: `getRealtimeStatus`, `startRealtime`, `stopRealtime` (total: 109 handlers).
- `RealtimeCoordinator` implementa `IRealtimeNotificationService`; `NullRealtimeNotificationService` como default (sem realtime).
- Logs internos em `ConcurrentQueue<RealtimeLogEntry>` (max 50 entradas, ultimas 20 expostas via status).
- Contadores de eventos com `Interlocked` (thread-safe, sem lock).

---

## [3.3.5] - 2026-04-26

### Corrigido

- **Bootstrap contextual de dependencias** — a preparacao de ambiente agora consulta o modo de banco antes de validar ou instalar SQL LocalDB. Em modo `REDE`, o LocalDB e ignorado e apenas um log tecnico e registrado.

- **Falha de LocalDB nao bloqueia mais o uso** — em modo `LOCAL` ou `NAO_CONFIGURADO`, uma falha de validacao/instalacao exibe aviso amigavel com opcoes para continuar ou tentar novamente, sem impedir login, operacao ou update Velopack.

### Instalador

- Versao atualizada para `3.3.5` no app, frontend, MSI/Burn, scripts e documentacao Velopack.

---

## [3.3.4] - 2026-04-26

### Adicionado

- **Bootstrap de dependencias em duas fases** — o pre-check nativo agora valida apenas WebView2 antes do React. SQL LocalDB passou para a preparacao visual no frontend via IPC, evitando travamento no loading inicial.

- **Welcome + loading de primeira execucao** — adicionada tela de boas-vindas e loading de preparacao reaproveitando o icone, loader e paleta existentes do projeto.

- **Aviso de atualizacao com prazo de 7 dias** — quando uma nova versao Velopack e detectada, o app salva a primeira deteccao em `%LocalAppData%\MHAcesso\updates\update-notice.json`, exibe banner discreto para ADMIN_MASTER e torna a atualizacao obrigatoria apos o prazo.

### Corrigido

- **Preparacao de ambiente nao bloqueia mais o React** — a janela nativa fica restrita ao fallback minimo quando WebView2 nao existe; instalacoes ja presentes sao ignoradas.

### Instalador

- Versao atualizada para `3.3.4` no app, frontend, MSI/Burn, scripts e documentacao Velopack.

---

## [3.3.3] - 2026-04-25

### Corrigido

- **Atualização online sem exposição técnica** — a aba de atualização não exibe mais a URL do repositório de releases. A interface mantém apenas versão instalada, versão disponível, botões de ação e mensagens amigáveis ao usuário.

### Instalador

- Versão atualizada para `3.3.3` no app, frontend, MSI/Burn, scripts e documentação Velopack.

---

## [3.3.2] - 2026-04-25

### Corrigido

- **Mensagens de inicialização revisadas** — o loading inicial exibe `Iniciando aplicação...` e a validação de licença exibe `Validando licença...`, com acentuação corrigida no fluxo de startup.

- **Textos da atualização online revisados** — corrigida acentuação em mensagens de checagem, download e aplicação de atualização.

### Instalador

- Versão atualizada para `3.3.2` no app, frontend, MSI/Burn, scripts e documentação Velopack.

---

## [3.3.1] - 2026-04-25

### Adicionado

- **Base de atualizacao online com Velopack** — adicionada integracao inicial do Velopack sem substituir WiX/Burn e sem update automatico no startup. O app inicializa `VelopackApp` em modo controlado, com servico `AppUpdateService` para verificar, baixar e aplicar atualizacoes manualmente.

- **Verificacao manual de atualizacao para ADMIN_MASTER** — nova aba de atualizacao em Configuracoes, visivel apenas para ADMIN_MASTER. O fluxo consulta o backend via IPC, exibe quando nao ha atualizacao, mostra a versao disponivel quando houver update e exige confirmacao antes de baixar/aplicar.

- **Scripts Velopack** — adicionados scripts para empacotar e publicar artefatos Velopack em GitHub Releases: `scripts/build-velopack.ps1` e `scripts/publish-velopack-github.ps1`.

### Corrigido

- **Primeira execucao via Velopack abria login sem banco configurado** — adicionado bootstrap inicial `getApplicationStartupStatus` para decidir a tela correta antes do login. Agora o app valida licenca, configuracao de banco, `SetupCompleted` e saude do banco; sem licenca vai para `/license`, sem banco/setup vai para `/setup`, e so libera `/login` quando o ambiente esta pronto.

- **Login bloqueado quando setup nao foi concluido** — `RequireDatabase` nao deixa mais a tela de login renderizar se `SetupCompleted=false`, evitando que o usuario tente autenticar antes de configurar o banco.

### Infraestrutura

- **Shutdown real seguro para update futuro** — criada rotina centralizada para encerramento real, parando monitoramento, notificacoes e sessoes de controladoras antes de sair. O botao X continua minimizando para bandeja; o encerramento real pelo tray e o fluxo futuro de update usam o caminho seguro.

- **Documentacao de updates online** — documentado o processo manual Velopack + GitHub Releases, diferenca entre WiX/Burn e Velopack, rollback, checklist de release/teste e proposta de GitHub Actions.

### Instalador

- Versao atualizada para `3.3.1` no app, frontend, MSI/Burn e empacotamento Velopack.

---

## [3.3.0] - 2026-04-24

### Adicionado

- **Visualizador de Logs do Sistema (ADMIN_MASTER)** — nova pagina "Logs do Sistema" no menu lateral da area administrativa, visivel apenas para ADMIN_MASTER. Le e exibe entradas dos dois arquivos de log do backend: Serilog (`%LOCALAPPDATA%\MHAcesso\logs\error-*.txt`) e LoggingService (`%APPDATA%\MHAcesso\Logs\mhacesso_*.log`). Suporta filtro por nivel (ERR/FTL/WRN/INF/DBG), filtro por data, paginacao de ate 500 entradas e expansao de stack trace por linha. Lista os arquivos de log detectados no topo da pagina. Action IPC `getSystemLogs`.

### Corrigido

- **Geracao de XML: falha ao renomear `.tmp` em caminhos UNC** — a estrategia de escrita em arquivo temporario seguida de rename (`File.Move`) causava `FileNotFoundException` (corrida entre tarefas background com mesmo tmpPath) e `UnauthorizedAccessException` (lock de SO/antivirus no path apos `File.Delete` em share de rede). Estrategia substituida: apos o delay de 1,5 s, o XML e gravado diretamente no nome final (`COMANDA 031 BLOQUEADO.xml`) via `File.WriteAllTextAsync`, sem nenhum arquivo intermediario. O `XmlMonitorService` ja tinha retry para `IOException` de arquivo em uso, cobrindo a janela de escrita.

- **Limpeza de `.tmp` causava FileNotFoundException em ambientes multi-maquina** — o `XmlMonitorService` limpava arquivos `.tmp` com mais de 30 s baseando-se em `DateTime.UtcNow - File.GetLastWriteTimeUtc()`. Em paths UNC o timestamp vem do servidor, mas `UtcNow` e o relogio local; com clock skew o arquivo aparecia como "velho" imediatamente. Corrigido: a limpeza agora e baseada em **maquina + PID** (extraidos do nome do arquivo). So deleta `.tmp` desta propria maquina onde o processo ja encerrou. Arquivos de outras maquinas sao ignorados.

- **Corridas de concorrencia em ambiente multi-maquina (5 maquinas + SQL Server em rede)** — serie de cinco correcoes aplicadas nas operacoes criticas do banco:
  - `BloquearAsync` / `LiberarAsync` (`ComandaCoreService`): reescritos com transacao Serializable + `UPDATE comanda WITH (UPDLOCK)` atomico, eliminando o padrao SELECT-then-UPDATE;
  - `IniciarUsoAsync` (`ComandaUsoService`): SELECT-COUNT + INSERT envoltos em transacao Serializable (range lock previne phantom insert);
  - `FinalizarUsoAsync` / `FinalizarUsoSimplificadoAsync` / `UpdateValorUsoAsync`: trocados por UPDATE direto com `UPDLOCK + ROWLOCK`, sem SELECT previo;
  - `UpdateComandaAsync` (`ComandaService`): UPDATE com `WITH (UPDLOCK)` e clausula `WHERE status_atual = @statusAnterior`; `rowsAffected == 0` levanta excecao de conflito de estado;
  - `RegistrarEscaneamentoAsync` (`ComandaQrCodeService`): substitui SELECT-validate-UPDATE por UPDATE condicional atomico;
  - `DatabaseService`: adicionado `UNIQUE INDEX` parcial `UX_ComandaUso_AtivoUnico ON comanda_uso (comanda_id) WHERE data_saida IS NULL` como backstop no banco.

- **`FecharComandaHandler` com padrao check-then-act** — o handler consultava `EstaDisponivelAsync` antes de liberar (corrida entre verificacao e execucao). Substituido por try/catch capturando `InvalidOperationException` com mensagem "nao esta em uso" na chamada atomica de liberacao, retornando resposta graceful `jaLiberada: true` sem erro.

### Instalador

- **Modo reparo habilitado no Painel de Controle** — `DisableModify` alterado de `yes` para `no` no `Bundle.wxs`. O botao "Alterar" no Painel de Controle agora reabre o instalador mostrando as opcoes "Reparar / Atualizar" (reinstala arquivos sem reconfigurar banco ou licenca) e "Remover aplicacao".

---

## [3.2.1] - 2026-04-23

### Corrigido

- **Bug critico: comanda aparecia "em uso" apos liberacao via catraca externa** — quando o XML com `EVENTO="L"` era processado pelo `UpdateXmlComandaStatusHandler`, o registro em `comanda_uso` nao era finalizado (orfao com `data_saida IS NULL`). Na proxima tentativa de bloqueio, o guard `IniciarUsoAsync` rejeitava com "ja existe uso ativo". Corrigido: o handler agora executa `UPDATE comanda_uso SET data_saida=GETDATE(), status='FINALIZADO'` antes de alterar o `status_atual` da comanda.

- **Corrupcao permanente de estado em `BloquearAsync`** — o `UPDATE comanda SET status_atual='BLOQUEADA'` era commitado antes da verificacao de uso ativo em `IniciarUsoSimplificadoAsync`. Se a verificacao falhasse, a comanda ficava permanentemente BLOQUEADA sem registro de uso. Corrigido: verificacao de orfaos executada antes do UPDATE de status.

- **Campo `status` em `comanda_uso` nunca atualizado na finalizacao** — `FinalizarUsoAsync` definia apenas `data_saida`, deixando `status='ATIVO'` em registros finalizados. Corrigido: UPDATE agora inclui `status='FINALIZADO'`.

- **Geracao dupla de XML em `UpdateComandaAsync`** — o backend gerava XML internamente em `ComandaService.UpdateComandaAsync` E o frontend chamava `SaveComandaXmlHandler` apos `update-comanda`, resultando em dois arquivos XML por operacao. Removida a geracao interna do backend; o frontend continua sendo o unico ponto de geracao.

---

## [3.2.0] - 2026-04-19

### Adicionado

- **Verificacao de estado da placa via protocolo SEC** — botao "Verificar placa" no cabecalho de cada controladora (disponivel somente quando a sessao esta conectada). Ao clicar, executa dois comandos UDP oficiais do protocolo SEC: `FUNC_VERIFY (55 AA 00 00)` para status TCP e `FUNC_MONITOR (55 AA 02 00)` para estado de I/O. O resultado e exibido em uma modal organizada em cinco secoes: Comunicacao (TCP1/TCP2), Reles (estado + temporizacao + tempo restante), LEDs (0-3), Entradas (6 entradas fisicas) e Tecnico (hex bruto de envio e resposta). A consulta e sob demanda, sem polling e sem persistencia.

- **BoardStatusResult** — novo modelo C# (`Models/AccessControl/BoardStatusResult.cs`) com todos os campos retornados pelo protocolo: status TCP, reles (ativo + temporizado + tempo restante), LEDs, entradas (botoes/sensores) e hex tecnico para secao de diagnostico.

- **Handler IPC `ac-get-board-status`** — backend expoe endpoint para consulta de estado da placa. Payload: `{ controllerId: string }`. Retorna `BoardStatusResult` serializado.

### Melhorado

- **UX dos logs de comunicacao** — linguagem substituida por termos operacionais e de negocio. Nomes de protocolo exibidos como "Controle", "Leitura" e "Monitor" (sem siglas tecnicas UDP/TCP). Operacoes internas mapeadas para frases legíveis ("Sessao iniciada", "Controladora conectada", "Falha na verificacao de conexao", etc.). Filtros renomeados de "Protocolo" para "Canal".

- **Tab "Logs de Comunicacao" restrita ao perfil ADMIN_MASTER** — usuarios com outros perfis nao visualizam a aba.

- **Tamanho do icone na lista de controladoras** — `CircuitBoard` aumentado de 16 para 18px.

- **Toggles de integracao XML agora persistem corretamente** — corrigido bug onde as chaves `ENABLE_XML_FOLDER_MONITORING` e `ENABLE_TERMINAL_XML_EXPORT` nao existiam em bancos antigos, causando falha silenciosa. Adicionada migracao de startup que garante a existencia das chaves com valor padrao `true`. Verificacao de resposta IPC corrigida de `response.data` para `response.success`. Estado dos toggles atualizado de forma otimista na UI.

---

## [3.1.0] - 2026-04-19

### Adicionado

- **Controle manual de reles via UI** — painel de controle de reles na aba "Logs de Comunicacao" de cada controladora. Permite Ligar, Desligar e Pulsar o Rele 1 e o Rele 2 individualmente, com indicacao visual de qual rele e configurado como "acesso" e qual e "retroacesso". Botoes desativados quando o servidor esta desconectado. Feedback imediato (sucesso/erro) apos cada comando.

- **Acionamento automatico de rele apos leitura de comanda liberada** — ao detectar uma comanda com status LIBERADA na aba Eventos, o sistema aciona automaticamente o rele configurado na controladora (`relayAcesso` para entrada, `relayRetroAcesso` para saida) com o tempo definido em `tempoRelay`. O acionamento e fire-and-forget e nao bloqueia o fluxo principal.

- **Resumo dinamico de integracao XML** — nova secao na tela de Configuracao da Pasta XML exibe o modo atual de integracao com base no estado dos dois toggles: "Integracao bidirecional", "Recebendo comandos", "Enviando comandos" ou "Funcionamento 100% interno". Atualizado em tempo real conforme os toggles sao alterados.

- **Novo handler IPC `ac-relay-send`** — backend expoe endpoint para acionar reles via UDP (protocolo placa SEC). Payload: `{ controllerId, relay: 1|2, action: "on"|"off"|"pulse", tempoRelay? }`. Comando registrado no trace de comunicacao da sessao.

### Melhorado

- **UX da area de Controladoras** — revisao completa de nomenclatura e navegacao:
  - Menu lateral: secao "Diagnostico" removida; "Lab Mode" movido para "Sistema", renomeado para "Controladoras" e icone alterado para `CircuitBoard` (lucide-react).
  - Lista de controladoras: icone `CircuitBoard` adicionado a cada item, colorido conforme status de conexao (verde = conectado, cinza = desconectado).
  - Botoes de acao: "Iniciar Servidor" renomeado para "Conectar"; "Parar Servidor" para "Desconectar".
  - Aba "Servidor XML" renomeada para "Integracao XML".
  - Indicador de captura: "Lab Mode ativo/inativo" substituido por "Captura ativa/inativa".
  - Estado vazio do console: mensagem atualizada para linguagem de produto (sem referencias a "Lab Mode").

- **Textos da configuracao XML em linguagem de negocio** — os dois toggles de integracao tiveram titulos e descricoes reescritos para linguagem operacional, eliminando termos tecnicos como "Servidor XML", "ORIGEM=INTERNA" e "integracao interna/externa".

- **Limpeza automatica de logs ao desconectar** — ao parar o servidor de uma controladora, os buffers de trace (Logs de Comunicacao) e de eventos XML (Integracao XML) sao limpos automaticamente no backend. A aba Eventos ja limpava o estado local; agora o comportamento e consistente em todas as abas.

### Instalador

- Versao atualizada para `3.1.0` no app, frontend e csproj.

---

## [3.0.0] - 2026-04-16

### Adicionado

- **Lab Mode — Monitor de XML (Servidor XML)** — nova aba "Servidor XML" no painel de cada controladora exibe em tempo real as comandas processadas pelo sistema de caixa. O backend monitora a pasta configurada em `CAMINHO_PASTA_XML` usando estrategia hibrida: `FileSystemWatcher` para notificacao imediata + timer periodico de 30s como fallback para caminhos UNC/rede. Cada arquivo `.xml` no formato `DATAPACKET` e lido com ate 3 tentativas (500ms entre elas), parseado via `XmlEventParser`, e excluido apos processamento bem-sucedido; em caso de falha o arquivo e mantido para inspecao manual. Eventos ficam em buffer circular em memoria (max. 500 entradas). Interface exibe badge colorido por tipo de evento (liberada = verde, bloqueada = vermelho, desconhecido = amarelo), indicador pulsante de monitor ativo, caminho da pasta monitorada, timestamp do ultimo poll e controles de pausar/limpar.

### Melhorado

- **Logging de erros apenas** — `LoggerService` (Serilog) alterado de `MinimumLevel.Debug` para `MinimumLevel.Error`: somente erros e excecoes sao gravados em arquivo, eliminando a escrita continua de logs de debug/info em disco. `LoggingService` (legado) igualmente filtrado para registrar apenas entradas de nivel ERROR, descartando INFO, WARN e marcadores de operacao. Impacto pratico: zero escrita em disco durante operacao normal; arquivos de log criados apenas quando ha falha real.

- **Retencao automatica de logs — 30 dias** — `LoggerService` usa `retainedFileTimeLimit: TimeSpan.FromDays(30)` do Serilog.Sinks.File para excluir automaticamente arquivos de log mais antigos que 30 dias sem intervencao manual. `LoggingService` executa limpeza na inicializacao (`CleanOldLogs(30)`) usando `LastWriteTime` como criterio, removendo logs inativos do diretorio `%AppData%\MHAcesso\Logs`.

### Instalador

- Versao atualizada para `3.0.0` no app, frontend, MSI e bootstrapper.

---

## [2.9.9] - 2026-04-13

### Corrigido

- **Troca de senha obrigatoria sem feedback e sem auto-login** - Apos inserir a nova senha em `ForcePasswordChangePage` e clicar em "Definir nova senha", o app redirecionava silenciosamente para `/login` sem qualquer mensagem de confirmacao, exigindo que o usuario fizesse login manualmente uma segunda vez. Corrigido: apos `changePassword` bem-sucedido, exibe banner verde "Senha redefinida com sucesso!" e em seguida realiza auto-login chamando `AuthContext.login({ username, password: newPassword })`; em caso de sucesso o usuario e navegado diretamente para o terminal/dashboard correto (`redirectTo`) sem passar pela tela de login.

### Instalador

- Versao atualizada para `2.9.9` no app, frontend, MSI e bootstrapper.

---

## [2.9.8] - 2026-04-13

### Corrigido

- **Tela de troca de senha obrigatoria nao exibida na primeira tentativa de login** - Apos o reset de senha pelo admin, `authService.login()` salvava a sessao e `AuthContext` chamava `setUser()` mesmo com `passwordResetRequired = true`. Isso tornava `isAuthenticated = true`, e `RedirectIfAuth` redirecionava para o terminal em paralelo com o `navigate('/change-password')` do `LoginPage`, criando uma corrida que impedia a exibicao da tela de troca. Corrigido: sessao e estado do contexto nao sao definidos quando `passwordResetRequired = true`; apos trocar a senha, o usuario e redirecionado para `/login` para autenticar normalmente.

- **Geracao de XML ausente no terminal de entrada (Bloqueio)** - O backend (`SaveComandaXmlHandler`) suportava eventos `C` (Bloqueado) e `L` (Liberado), mas nenhum terminal frontend chamava `save-comanda-xml`. Implementada geracao de XML em todos os tres terminais: bloqueio gera `COMnnn_C_TIMESTAMP.xml` e liberacao gera `COMnnn_L_TIMESTAMP.xml`. Falha na geracao de XML e silenciosa e nao cancela a operacao principal.

- **`FLUXO_TERMINAIS.md` incorreto** - O fluxograma indicava que XML era gerado apenas na liberacao, e que nao havia XML no terminal de entrada. Atualizado para refletir a implementacao real: XML e gerado apos toda operacao (bloqueio e liberacao) nos tres terminais.

### Instalador

- Versao atualizada para `2.9.8` no app, frontend, MSI e bootstrapper.

---

## [2.9.7] - 2026-04-13

### Corrigido

- **Erro "Nome de coluna 'PasswordResetRequired' inválido" ao fazer login** - A coluna `PasswordResetRequired` existia no código (`AuthenticationService`) e na migração do `DatabaseProvisionService` (modo local), mas estava ausente no `CREATE TABLE Users` tanto do `DatabaseService` (modo rede) quanto do `DatabaseProvisionService` (modo local). Corrigido em dois níveis: (1) coluna adicionada ao `CREATE TABLE Users` em ambos os serviços para bancos novos; (2) migração idempotente `ALTER TABLE Users ADD PasswordResetRequired BIT NOT NULL DEFAULT 0` adicionada ao `DatabaseService.CreateTablesInternalAsync` para bancos existentes criados em modo rede sem a coluna.

### Instalador

- Versao atualizada para `2.9.7` no app, frontend, MSI e bootstrapper.

---

## [2.9.6] - 2026-04-13

### Corrigido

- **Redirecionamento para inicio do setup apos reconfiguracao do banco (causa raiz)** - O `StartupGate` bloqueava a arvore de componentes `<AppRoutes />` ao detectar o health check em andamento mid-session (`isSetupCompleted && isDbChecking`). Isso desmontava o `SetupPage`, que ao ser remontado iniciava do passo `start` ao inves de exibir `SetupComplete`. Corrigido com o estado `startupPassed`: apos o gate liberar pela primeira vez na inicializacao, ele nunca mais bloqueia — qualquer verificacao posterior e responsabilidade do `RequireDatabase` por rota, nao do `StartupGate`.

### Adicionado

- **Fluxograma de Login** (`docs/FLUXO_LOGIN.md`) — Diagrama detalhado cobrindo: protecoes de rota (`RequireLicense`, `RequireDatabase`, `RedirectIfAuth`), submissao do formulario, autenticacao via `LoginHandler` → `AuthenticationService`, fluxo de troca de senha obrigatoria (`/change-password`), navegacao por role e gerenciamento de sessao.

- **Fluxograma de Terminais** (`docs/FLUXO_TERMINAIS.md`) — Diagrama detalhado cobrindo: terminal de entrada (bloqueio), terminal de saida (liberacao), terminal geral, geracao de XML via `SaveComandaXmlHandler` + `XmlGeneratorService`, atalhos de teclado e tratamento de erro de banco mid-session.

### Instalador

- Versao atualizada para `2.9.6` no app, frontend, MSI e bootstrapper.

---

## [2.9.5] - 2026-04-13

### Corrigido

- **Redirecionamento incorreto apos reconfiguracao do banco** - Apos concluir o fluxo de configuracao do banco de dados pelo app, o sistema redirecionava para a tela inicial de setup ao inves de ir para o login. A causa raiz era o health check falhando com `comanda_item` ausente, exibindo a tela de banco indisponivel. Com a correcao do health check e da criacao das tabelas, o fluxo agora vai corretamente para `/login` apos o setup.

- **Health check exigia tabela comanda_item que nao esta mais em uso** - A tabela `comanda_item` havia sido removida do uso da aplicacao, porem permanecia na lista de `RequiredTables` do `DatabaseHealthService`. Isso causava falsa deteccao de banco com esquema incompleto em bancos de dados existentes e recem-criados via modo rede. Tabela removida da lista de verificacao obrigatoria.

- **Tabela comanda_item ausente no provisionamento de banco em rede** - `DatabaseService.CreateTablesInternalAsync()` (usado tanto no app quanto no instalador para bancos SQL Server em rede) nao criava a tabela `comanda_item`, divergindo do `DatabaseProvisionService` usado no modo local. Script de criacao adicionado para garantir paridade entre os dois modos de provisionamento.

- **Constraint de roles desatualizado no banco de rede** - `DatabaseService.CreateTablesInternalAsync()` criava a tabela `Users` com o constraint de roles antigo (`LIBERADOR`, `BLOQUEADOR`). Atualizado para os roles atuais da aplicacao: `ADMIN_MASTER`, `ADMIN`, `OPERADOR_SAIDA`, `OPERADOR_ENTRADA`, `OPERADOR_GERAL`, `LIBERADOR`, `BLOQUEADOR`.

### Instalador

- Versao atualizada para `2.9.5` no app, frontend, MSI e bootstrapper.

---

## [2.9.4] - 2026-04-12

### Melhorado

- **Paleta de cores do fluxo de setup corrigida para paleta oficial** - Os cabecalhos de todas as telas de configuracao de banco (`SetupStart`, `DatabaseType`, `LocalDatabase`, `NetworkDatabase`, `SetupProgress`) agora usam o gradiente oficial da aplicacao: `dark-800` (#1E293B) → `dark-900` (#0F172A), os mesmos tons usados nos paineis de admin e terminais. Elementos interativos como indicadores de progresso, seletor de tipo de banco, barra de progresso e spinner continuam usando o amarelo (`primary-500` / #FACC15) como cor de destaque, conforme a paleta oficial.

### Instalador

- Versao atualizada para `2.9.4` no app, frontend, MSI e bootstrapper.

---

## [2.9.3] - 2026-04-12

### Corrigido

- **Cor do titulo na tela de banco indisponivel** - O titulo da `DatabaseUnavailableScreen` exibia cor branca (`text-white`) sobre fundo claro, tornando o texto ilegivel. Alterado para `text-dark-900` (tom escuro padrao da aplicacao), garantindo contraste adequado em todos os estados de erro (banco nao encontrado, servidor inacessivel, credenciais invalidas, etc.).

### Melhorado

- **Paleta de cores no fluxo de configuracao do banco** - Todos os cabecalhos das telas de setup (`SetupStart`, `DatabaseType`, `LocalDatabase`, `NetworkDatabase`, `SetupProgress`) foram alterados de gradiente amarelo (`from-primary-500 to-primary-600`) para gradiente azul (`from-blue-700 to-blue-800`), tornando o fluxo visual mais profissional e reduzindo o excesso de amarelo. Elementos interativos como indicadores de progresso, icones de passo ativo, seletor de tipo de banco e barra de progresso tambem passaram a usar tons de azul. Botoes de acao primaria (CTA) mantem o amarelo da marca como acento.

### Instalador

- Versao atualizada para `2.9.3` no app, frontend, MSI e bootstrapper.

---

## [2.9.2] - 2026-04-12

### Corrigido

- **Verificacao do banco ignorada na inicializacao** - `RequireDatabase` agora bloqueia a renderizacao enquanto o `SetupContext` ainda esta carregando (`isSetupLoading = true`), evitando que o usuario acesse a tela de login antes da verificacao de saude do banco ser concluida. Anteriormente, quando o setup nao estava marcado como concluido no momento do primeiro render, a guarda passava diretamente para os filhos sem checar o banco.

### Adicionado

- **Reset de senha por administrador** - admins e admin_master podem resetar a senha de qualquer usuario pelo painel de usuarios. O sistema gera uma senha temporaria de 8 caracteres (letras + digitos embaralhados) e exibe em um modal com botao de copia. A senha temporaria e valida para um unico login e obriga o usuario a definir uma nova senha antes de acessar o sistema.
- **Troca de senha forcada no login** - quando `passwordResetRequired = true` no retorno do login, o fluxo e redirecionado para `/change-password` (ForcePasswordChangePage) antes de liberar acesso. Apos a troca bem-sucedida, o flag e limpo e o usuario e levado para sua rota normal.
- **Coluna `PasswordResetRequired`** - adicionada via migracao de startup idempotente (`MigrarPasswordResetAsync`); seguro para bancos existentes.
- **Handlers IPC** - `resetUserPassword` e `changePassword` registrados no IPCManager.
- **Documentacao** - `docs/entitlements-and-update-policy.md` explica o funcionamento de entitlements e updatePolicy com exemplos de cenarios reais e fluxo completo de ciclo de vida.

### Instalador

- Versao atualizada para `2.9.2` no app, frontend, MSI e bootstrapper.

---

## [2.9.1] - 2026-04-12

### Corrigido

- **Tela de ativacao de licenca exibida incorretamente** - `RequireLicense` agora distingue `network_error` dos estados `none`/`invalid`/`expired`. Quando a licenca ja esta ativada mas o servidor nao pode ser alcancado, exibe `LicenseNetworkErrorScreen` com botao "Tentar novamente" em vez de redirecionar para o formulario de ativacao.
- **Provisao idempotente do banco** - `DatabaseProvisionService.ProvisionDatabaseAsync` nao retorna mais erro quando o banco ja existe e a validacao de estrutura falha. O fluxo agora chama `CreateTablesAsync` (todas as instrucoes usam `IF NOT EXISTS`) e `EnsureMasterUserExistsAsync` em vez de abortar, tornando a reinstalacao segura.
- **`SeedInitialDataAsync` nao idempotente** - os `INSERT` diretos na tabela `Users` e `Config` foram envolvidos em guards `IF NOT EXISTS`, evitando falha de chave duplicada ao reinstalar sobre um banco existente.

### Adicionado

- **Instancia unica** - `Program.cs` agora usa um Mutex nomeado global (`Global\MHAcesso_Comandas_SingleInstance`) para impedir que o usuario abra duas instancias simultaneas. Se a aplicacao ja estiver aberta, a janela existente e trazida ao primeiro plano.
- **`EnsureMasterUserExistsAsync`** - novo metodo privado em `DatabaseProvisionService` que garante a existencia do usuario master e das entradas de configuracao iniciais de forma segura para re-execucao.

### Instalador

- Versao atualizada para `2.9.1` no app, frontend, MSI e bootstrapper.
- Executavel final mantido no padrao `MH-Acesso-Comandas-2.9.1`.

---

## [2.9.0] - 2026-04-12

### Adicionado

- **Verificacao de saude do banco** - nova camada de checagem em 4 etapas disparada automaticamente apos o setup: configuracao, conectividade, existencia do banco e validacao de esquema (13 tabelas obrigatorias). Falhas sao classificadas em 8 estados distintos (`Healthy`, `MissingConfiguration`, `Unavailable`, `Timeout`, `InvalidCredentials`, `DatabaseNotFound`, `SchemaInvalid`, `UnknownError`).
- **Tela de banco indisponivel** - `DatabaseUnavailableScreen` exibe mensagem contextual por estado de falha, botao "Tentar novamente", botao "Reconfigurar banco" (condicional ao tipo de erro) e secao de detalhes tecnicos colapsavel.
- **`DatabaseContext`** - novo contexto React que gerencia o ciclo de vida da verificacao de saude e expoe `{ status, isHealthy, isChecking, healthResult, checkHealth, lastCheckedAt }`.
- **`RequireDatabase` guard** - HOC que bloqueia as rotas `/login`, `/dashboard` e `/atendimento/*` ate a verificacao passar; exibe tela de carregamento ou `DatabaseUnavailableScreen` conforme o estado.
- **Entitlements por licenca** - coluna `entitlements_json JSONB` na tabela `licenses` permite substituir os valores padrao de cada entitlement (ex.: `dashboardPremium`, `adminAdvanced`) sem alterar codigo. A API `POST /licenses/entitlements` usa semantica PATCH: apenas as chaves enviadas sao alteradas.
- **`adminAdvanced` entitlement** - painel admin agora exibe ou oculta os itens "Usuarios" e "Configuracoes" com base no entitlement `adminAdvanced`; `ADMIN_MASTER` bypassa sempre; `ADMIN` precisa do entitlement habilitado via API.
- **`LicenseExpiryBanner`** - banner persistente exibido no topo do `MainLayout` e do `AtendimentoLayout` com quatro niveis de severidade (expirada, ≤7 dias, ≤30 dias, ≤60 dias) e indicacao de modo offline. `AtendimentoLayout` usa variante compacta.
- **Revalidacao periodica de licenca** - `LicenseContext` agenda uma nova verificacao automatica a cada 12 horas para manter o estado sincronizado sem reinicio da aplicacao.
- **Deteccao de adulteracao de auditoria** - `DesktopLicenseService` verifica integridade do arquivo de licenca na inicializacao e registra evento de tamper no servidor caso seja detectada adulteracao.

### Melhorado

- **Politica de atualizacao** - fluxo de `updatePolicy` surfaceado no header do `MainLayout` com mensagens diferenciadas para licenca expirada, bloqueada ou instalacao abaixo da versao minima suportada.
- **`buildEntitlements`** - quando a licenca esta bloqueada ou expirada, todos os overrides sao ignorados, prevenindo acesso indevido por manipulacao do banco.
- **Provider tree** - `DatabaseProvider` inserido entre `SetupProvider` e `ConfigProvider`, garantindo que providers dependentes de banco so inicializam apos a verificacao de saude.

### Corrigido

- **Testes de integracao** - 4 assertions de `licenseRepository.insert` atualizadas para incluir o 7o argumento `offlineGraceDays` apos adicao do campo.

### Instalador

- Versao atualizada para `2.9.0` no app, frontend, MSI e bootstrapper.
- Executavel final mantido no padrao `MH-Acesso-Comandas + versao`.

---

## [Unreleased]

### Melhorado

- **Estrutura do projeto** - repositorio principal consolidado em torno de `src/`, `ui/` e `deploy/`, refletindo a reorganizacao do host desktop, core C#, frontend e instaladores.
- **Frontend** - imports centrais padronizados com barrels leves em `app/`, `features/` e `shared`, reduzindo acoplamento de caminhos profundos.
- **Scripts locais** - scripts historicos de Git, encoding e WiX separados em arquivo local para reduzir ruido na manutencao diaria.
- **Documentacao local** - conjunto documental enxugado para uso interno, mantendo apenas referencia operacional ativa.

### Repositorio

- **Versionamento** - `docs/` e `scripts/` passaram a ser tratados como apoio local, fora do repositorio principal.
- **Ignorados** - `.claude/`, `ANALISE_*.md`, `SourceFiles/`, `xmls-comandas/` e artefatos locais alinhados no `.gitignore`.

---
## [2.8.2] - 2026-04-10

### Melhorado

- **Janela principal** - host nativo reestruturado para estabilizar o tÃƒÂ­tulo da aplicaÃƒÂ§ÃƒÂ£o em Debug e no executÃƒÂ¡vel publicado, preservando o comportamento do WebView2 e do IPC.

### Corrigido

- **TÃƒÂ­tulo da janela** - o caption voltou a exibir corretamente `MH Acesso - Sistema de Comandas` em vez de somente `M`.
- **Shell desktop** - correÃƒÂ§ÃƒÂ£o estrutural sem regressÃƒÂ£o na validaÃƒÂ§ÃƒÂ£o de licenÃƒÂ§a e sem quebrar os botÃƒÂµes minimizar, maximizar e fechar.

### Instalador

- VersÃƒÂ£o atualizada para `2.8.2` no app, frontend, MSI e bootstrapper.
- ExecutÃƒÂ¡vel final mantido no padrÃƒÂ£o `MH-Acesso-Comandas + versÃƒÂ£o`.

---

## [2.8.1] - 2026-04-10

### Melhorado

- **CartÃµes fÃ­sicos** - ajustes finais no comportamento do admin, mantendo a exclusÃ£o lÃ³gica como principal aÃ§Ã£o operacional.
- **ConfiguraÃ§Ã£o compartilhada** - leitura da pasta XML/pasta de rede alinhada ao banco central para refletir a configuraÃ§Ã£o entre estaÃ§Ãµes.
- **Janela principal** - tema visual da barra de tÃ­tulo alinhado Ã  paleta azul da aplicaÃ§Ã£o sem mexer no comportamento nativo da janela.

### Corrigido

- **Cards e listagens de cartÃµes fÃ­sicos** - remoÃ§Ã£o de elementos e aÃ§Ãµes que nÃ£o faziam mais sentido no fluxo atual.
- **Textos da autenticaÃ§Ã£o** - acentuaÃ§Ã£o revisada em login, validaÃ§Ã£o de licenÃ§a e mensagens de carregamento.
- **Instalador 2.8.0** - empacotamento do frontend revisado para evitar tela branca apÃ³s a instalaÃ§Ã£o.

### Instalador

- VersÃ£o atualizada para `2.8.1` no app, frontend, MSI e bootstrapper.
- ExecutÃ¡vel final mantido no padrÃ£o `MH-Acesso-Comandas + versÃ£o`.

---

## [2.7.9] - 2026-04-09

### Melhorado

- **Dashboard premium** - correÃ§Ã£o de acentuaÃ§Ã£o na tela de upsell e feedback mais confiÃ¡vel apÃ³s a verificaÃ§Ã£o da ativaÃ§Ã£o online.
- **Debug do frontend** - sincronizaÃ§Ã£o reforÃ§ada do `ui/dist` para o perfil `win-x64`, evitando que o Debug carregue assets antigos.
- **Modo compacto** - ajustes visuais em dashboard e terminais para melhorar uso em resoluÃ§Ãµes menores.

### Corrigido

- **Filtro compacto de data** - o atalho por Ã­cone no card `Clientes Atendidos` voltou a abrir o seletor de data corretamente.
- **Feedback pÃ³s-ativaÃ§Ã£o premium** - a confirmaÃ§Ã£o agora aparece mesmo quando o upsell some e o dashboard real entra na tela.

### Instalador

- VersÃ£o atualizada para `2.7.9` no app, frontend, MSI e bootstrapper.
- ExecutÃ¡vel final mantido no padrÃ£o `MH-Acesso-Comandas + versÃ£o`.

---

## [2.8.0] - 2026-04-09

### Melhorado

- **Terminais** - relÃ³gio do topo agora exibe segundos continuamente em todos os modos de layout.
- **Menu compacto dos terminais** - removido o atalho redundante de horÃ¡rio da barra lateral quando a tela diminui.
- **Debug do app** - sincronizaÃ§Ã£o reforÃ§ada da saÃ­da `win-x64`, evitando que o Visual Studio execute binÃ¡rios antigos e versÃµes desatualizadas.

### Instalador

- VersÃ£o atualizada para `2.8.0` no app, frontend, MSI e bootstrapper.
- ExecutÃ¡vel final mantido no padrÃ£o `MH-Acesso-Comandas + versÃ£o`.

---

## [2.7.8] - 2026-04-08

### Melhorado

- **Ativacao de licenca** - tela atualizada com fundo claro, alinhado ao visual da tela de login para uma experiencia mais consistente.
- **Login do sistema** - removida a engrenagem/opcoes visuais da tela inicial para evitar exposicao de configuracoes no instalador.
- **Seguranca do WebView** - DevTools, menu de contexto e atalhos de inspecao desabilitados no host da aplicacao para dificultar acesso indevido ao conteudo da interface.
- **Consulta administrativa de licencas** - a API agora permite listar ativacoes por serial ou por `CPF/CNPJ` no endpoint `GET /licenses/:identifier/activations`.

### Instalador

- Versao atualizada para `2.7.8` no app, frontend, MSI e bootstrapper.
- Executavel final do instalador mantido no formato `MH-Acesso-Comandas + versao`.

---

## [2.7.7] - 2026-04-08

### Adicionado

- **LicenÃ§a multiestaÃ§Ã£o** - a API de licenciamento agora suporta uma mesma licenÃ§a ativada em vÃ¡rias mÃ¡quinas, respeitando o limite contratado por `maxActivations`.
- **AdministraÃ§Ã£o de ativaÃ§Ãµes** - novos fluxos para listar mÃ¡quinas ativadas, revogar mÃ¡quina especÃ­fica e ajustar o limite de ativaÃ§Ãµes por licenÃ§a.

### Melhorado

- **ExperiÃªncia de ativaÃ§Ã£o** - a aplicaÃ§Ã£o passou a exibir mensagem amigÃ¡vel quando a licenÃ§a jÃ¡ atingiu o limite de mÃ¡quinas ativadas.
- **DocumentaÃ§Ã£o de instalaÃ§Ã£o e licenciamento** - README atualizado com o cenÃ¡rio de mÃºltiplas estaÃ§Ãµes e orientaÃ§Ã£o de uso com banco em rede.

### Instalador

- VersÃ£o atualizada para `2.7.7` no app, frontend, MSI e bootstrapper.
- Arquivo MSI renomeado para `MH-Acesso-Comandas-2.7.7.msi`.

---

## [2.7.6] - 2026-04-08

### Adicionado

- **Heatmap de Uso no Dashboard Administrativo** - nova mÃ©trica premium com eixo por dias da semana e horas do dia, tooltip por cÃ©lula, legenda de intensidade e filtro semanal.
- **Filtros no cabeÃ§alho dos cards** - filtros de "Pico de HorÃ¡rio (Top 10)", "Entradas por Dia da Semana" e "Heatmap de Uso" organizados dentro dos prÃ³prios cards.
- **AtualizaÃ§Ã£o automÃ¡tica do Dashboard** - recarregamento periÃ³dico a cada 15 minutos e botÃ£o "Atualizar" redefinindo os filtros para a data/semana atual.
- **LicenÃ§a bloqueada pela API** - a aplicaÃ§Ã£o agora reconhece o status `blocked`, limpa a licenÃ§a local e exibe mensagem amigÃ¡vel ao usuÃ¡rio.

### Melhorado

- **Tema visual azul escuro + amarelo** - menus, login, loading, botÃµes, sidebar, header e estados de foco alinhados a uma paleta mais moderna.
- **Dashboard Premium** - pÃ¡gina de upsell atualizada com as novas mÃ©tricas premium e botÃ£o para verificar ativaÃ§Ã£o online sem reiniciar a aplicaÃ§Ã£o.
- **CartÃµes fÃ­sicos e mÃ©tricas operacionais** - textos e contadores ajustados para considerar exclusÃ£o lÃ³gica e evitar confusÃ£o entre cartÃµes ativos e histÃ³rico.
- **Cards do Dashboard** - "Pico de HorÃ¡rio (Top 10)" e "Entradas por Dia da Semana" ajustados para acompanhar o tamanho dos cards ao lado.

### Corrigido

- **ExclusÃ£o de cartÃµes fÃ­sicos em bancos legados** - correÃ§Ã£o para evitar erro `Invalid column name 'ativo'`.
- **SincronizaÃ§Ã£o do frontend em Debug** - ajuste para refletir bundles recentes do React ao reabrir a aplicaÃ§Ã£o.

### Instalador

- VersÃ£o atualizada para `2.7.6` no app, frontend, MSI e bootstrapper.
- Arquivo MSI renomeado para `MH-Acesso-Comandas-2.7.6.msi`.

---

## [2.7.5] - 2026-04-08

### Adicionado

- **Modais de confirmaÃ§Ã£o nos terminais** - os botÃµes de bloquear/liberar nos cards das comandas agora usam modal visual do sistema em vez de `window.confirm`.
- **Filtros de data no Dashboard Administrativo** - adicionados filtros por semana em "Entradas por Dia da Semana" e por data em "Pico de HorÃ¡rio (Top 10)" e "Clientes Atendidos".
- **Filtro real via backend** - o dashboard envia os filtros pelo IPC e as consultas SQL aplicam os perÃ­odos selecionados.

### Corrigido

- **CartÃµes fÃ­sicos** - corrigida acentuaÃ§Ã£o UTF-8 na tela e substituÃ­dos alerts por modal de confirmaÃ§Ã£o para exclusÃµes.
- **Terminais de entrada, saÃ­da e geral** - corrigida listagem/contabilizaÃ§Ã£o quando a coluna `ativo` ainda nÃ£o existe no banco.
- **Dashboard** - card "Pico de HorÃ¡rio (Top 10)" alinhado ao tamanho visual de "Entradas por Dia da Semana".
- **Debug** - sincronizaÃ§Ã£o do `ui/dist` para a pasta de saÃ­da Debug para refletir alteraÃ§Ãµes recentes do frontend.

### Instalador

- VersÃ£o atualizada para `2.7.5` no app, frontend, MSI e bootstrapper.
- Arquivo MSI renomeado para `MH-Acesso-Comandas-2.7.5.msi`.

---

## [2.7.2] - 2026-03-30

### ðŸ› Corrigido

- **MÃ¡scara do campo serial de licenÃ§a** â€” O formato anterior gerava grupos de 4 chars sem o prefixo fixo `MH` (ex.: `XXXX-XXXX-XXXX-XXXX`). Corrigido para o padrÃ£o real da API: `MH-XXXX-XXXX-XXXX` (prefixo fixo `MH` + 3 grupos de 4 alfanumÃ©ricos). A mÃ¡scara agora aceita digitaÃ§Ã£o e colagem com ou sem o prefixo, limitando corretamente a 12 caracteres variÃ¡veis. O botÃ£o "Ativar" Ã© habilitado apenas quando o serial estÃ¡ completo (17 chars).

---

## [2.7.1] - 2026-03-29

### ðŸ› Corrigido

- **Atalhos de teclado aplicados nos arquivos corretos** â€” As implementaÃ§Ãµes de `ESC`, `F2`, `F3` agora estÃ£o em `BloqueioComandas.tsx`, `LiberacaoComandas.tsx` e `TerminalOperadorGeral.tsx` (componentes reais carregados nas rotas `/atendimento/bloqueio`, `/atendimento/liberacao` e `/atendimento/geral`)
- **RodapÃ© de atalhos visÃ­vel nos terminais de Entrada e SaÃ­da** â€” Layout reestruturado para `flex-col` com `TerminalFooterAtalhos` como filho `shrink-0` (fora do bloco `flex flex-1 overflow-hidden`)
- **RodapÃ© de atalhos sobrepondo o conteÃºdo no Terminal Geral** â€” `TerminalFooterAtalhos` estava dentro do container `flex-row`, aparecendo como coluna lateral; movido para fora como filho direto do `flex-col` externo via React Fragment
- **Contador de tempo "0min"** â€” Tempo de uso agora calculado no cliente via `calcularTempoAtual(horaBloqueio)` nos 3 terminais: `Math.floor((Date.now() - new Date(horaBloqueio).getTime()) / 60000)`
- **AtualizaÃ§Ã£o automÃ¡tica do tempo** â€” Tick de 60 segundos (`setInterval`) adicionado aos 3 terminais para re-render periÃ³dico e exibiÃ§Ã£o precisa do tempo decorrido

### ðŸ“¦ Instalador

- VersÃ£o atualizada para `2.7.1` no MSI (`Product.wxs`), Bundle bootstrapper e `.wixproj`
- Arquivo MSI renomeado para `MH-Acesso-Comandas-2.7.1.msi`

---

## [2.7.0] - 2026-03-28

### âœ¨ Adicionado

- **Atalhos de teclado nos terminais**
  - Terminal de Entrada: `ESC` limpar campo Â· `F2` alternar filtro (Todos/Bloqueados/Liberados) Â· `F3` foco no input
  - Terminal de SaÃ­da: `ESC` limpar campo Â· `F2` alternar filtro Â· `F3` foco no input
  - Terminal Geral: `Tab` alternar aba Â· `ESC` limpar Â· `F2` alternar filtro Â· `F3` foco no input Â· `ENTER` buscar
- **RodapÃ© fixo de atalhos** em todos os terminais, sempre visÃ­vel
- **Filtro de lista** nos terminais: alterna entre Todos / Bloqueados / Liberados via `F2`

### ðŸ› Corrigido

- **Contador de tempo em uso** no Terminal Geral: minutos agora calculados em tempo real a partir de `horaBloqueio`, nÃ£o mais sempre "0min"
- **TÃ­tulo da janela WebView** exibindo apenas "M": `SetWindowText` reaplicado via `PostMessage(WM_APP_REAPPLY_TITLE)` apÃ³s `ShowWindow` para garantir aplicaÃ§Ã£o apÃ³s inicializaÃ§Ã£o do DWM
- **Atalhos F2/F3 interceptados pelo WebView2**: adicionado `AreBrowserAcceleratorKeysEnabled = false` para liberar teclas funcionais para o JavaScript
- **Caracteres corrompidos em .cs**: propriedades `CodigoUnico`, `UsoUnico`, `UltimoEscaneamento` no modelo `QrCode` e handlers corrigidos (anteriormente `CodigoUÃƒÂºnico`)
- **Consultas desnecessÃ¡rias** a `mesaService`/`qrCodeService` ao abrir menu Admin "Acessos"
- **AcentuaÃ§Ã£o** em todos os alertas `FeedbackOverlay` dos terminais (CARTÃƒO, NÃšMERO, CONFIGURAÃ‡ÃƒO, etc.)
- **Loading pÃ³s-login**: "autenticaÃ§Ã£o" e "configuraÃ§Ã£o" com grafia correta

### ðŸ“¦ Instalador

- VersÃ£o atualizada para `2.7.0` no MSI e Bundle bootstrapper
- Arquivo MSI renomeado para `MH-Acesso-Comandas-2.7.0.msi`

---

## [2.6.1] - 2026-03-27

### ðŸ› Corrigido

#### CorreÃ§Ãµes CrÃ­ticas de ConexÃ£o (Terminais de Entrada, SaÃ­da e Geral)
- **Erro de banco nos terminais** â€” eliminado padrÃ£o sistÃªmico de `GetConnectionString()` local em 36 pontos que liam `appsettings.json` de `BaseDirectory` em vez de `%LOCALAPPDATA%\MHAcesso\appsettings.json`; substituÃ­dos por `DatabaseConnectionManager.Instance.GetConnectionString()`
- **`AdminCategoriasHandler`** (5 classes), **`AdminComandasHandler`** (6), **`AdminItensHandler`** (7), **`AdminMesasHandler`** (8), **`AdminQrCodesHandler`** (5) â€” implementaÃ§Ãµes locais de `GetConnectionString()` removidas
- **`AppSettingsService`** â€” removida implementaÃ§Ã£o local com fallback para LocalDB; 2 call sites corrigidos
- **`ComandaService`**, **`ComandaEventoService`**, **`ComandaUsoService`**, **`DashboardService`** â€” implementaÃ§Ãµes locais removidas; 35 call sites corrigidos no total

#### CorreÃ§Ãµes de SQL â€” `ComandaMonitoramentoService`
- **Colunas invÃ¡lidas** corrigidas em 6 mÃ©todos: `iniciado_em` â†’ `data_entrada`, `finalizado_em IS NULL` â†’ `data_saida IS NULL`, `c.ativa = 1` â†’ `c.ativo = 1`, `c.valor_consumo` â†’ `cu.valor_total`, `FROM qrcode` â†’ `FROM qr_code`
- **`CalcularEstatisticasAsync`** â€” substituÃ­do `SUM(valor_consumo)` por subquery com `JOIN comanda_uso`

#### CorreÃ§Ã£o de Thread â€” `NotificacaoRealtimeService`
- **`CoreWebView2` nÃ£o thread-safe** â€” `ExecuteScriptAsync` era chamado de thread de background; corrigido capturando `SynchronizationContext.Current` na UI thread e despachando via `_uiContext.Post(...)` com `TaskCompletionSource`

#### Encoding
- **Propriedades corrompidas no modelo `QrCode`**: `CodigoUÃƒÂºnico` â†’ `CodigoUnico`, colunas SQL `codigo_unico`/`uso_unico` corrigidas
- **Caracteres U+FFFD** em 122+ arquivos `.cs` â€” dois passes de correÃ§Ã£o com PowerShell

### âœ¨ Adicionado

- **ValidaÃ§Ã£o de pasta XML nos terminais** â€” `AbrirComandaCartaoHandler` valida `CAMINHO_PASTA_XML` antes de bloquear a comanda; retorna `errorCode: "XML_PATH_NOT_CONFIGURED"` se nÃ£o configurado
- **`TerminalEntrada`** â€” captura `XML_PATH_NOT_CONFIGURED` e exibe overlay de alerta em vez de erro genÃ©rico

---

## [2.6.0] - 2026-03-28

### ðŸ› Corrigido

- **CriaÃ§Ã£o de cartÃµes em lote** â€” corrigido erro de conexÃ£o LocalDB ao criar cartÃµes com banco em rede: instruÃ§Ã£o `return cs;` ausente nos handlers `AdminCriarCartaoHandler`, `AdminCriarCartoesLoteHandler`, `AdminAlternarCartaoHandler` e `AdminDeletarCartaoHandler` fazia cair no fallback LocalDB
- **Caracteres corrompidos em `DatabaseService.cs` e `ConfigResetService.cs`** â€” strings com acentuaÃ§Ã£o pt-BR re-salvas como UTF-8

### ðŸ“Š Melhorias

- **Logging aprimorado** â€” `LoggerService` adicionado a 21 services: `LocalDbDetectionService`, `NotificacaoRealtimeService`, `AppSettingsService`, `ComandaEventoService`, `DashboardService`, `UserManagementService`, `ConfigResetService`, `DatabaseProvisionService`, `XmlGeneratorService`, `AuditService`, `ComandaCoreService`, `ComandaFisicaService`, `ComandaMesaService`, `ComandaQrCodeService`, `AuthorizationService`, `ComandaMonitoramentoService`, `PerdaCancelamentoService` e outros

### ðŸ”¢ VersÃ£o

- **SystemVersion** atualizada para `2.6.0` na tabela `Config` e em `ConfigResetService`

---

## [2.5.0] - 2026-03-28

### ðŸŽ¨ Melhorias no Fluxo de ConfiguraÃ§Ã£o do Banco de Dados

- **Etapas de ConfiguraÃ§Ã£o** â€” removidos textos descritivos redundantes abaixo de cada tÃ³pico
- **Tela de Teste de ConexÃ£o (Rede)** â€” removido `Banco: MHAcessoDB` do console e da caixa de sucesso
- **Tela de CriaÃ§Ã£o do Banco** â€” removido `MHAcessoDB` das descriÃ§Ãµes de etapas e do console
- **Etapa 4 removida** da seÃ§Ã£o "Etapas de ConfiguraÃ§Ã£o"
- **Timeout de conexÃ£o** reduzido de 120 s para 30 s
- **Link de ajuda (`ARPHELPLINK`)** removido do instalador MSI

### ðŸ› Corrigido

- **Erro "Servidor e banco de dados sÃ£o obrigatÃ³rios"** ao finalizar criaÃ§Ã£o do banco: `SetupPage.handleProgressComplete` fazia segunda chamada redundante a `setupDatabase()` sem campos obrigatÃ³rios; chamada dupla removida

---

## [2.4.0] - 2026-03-27

### ðŸ”§ CorreÃ§Ãµes CrÃ­ticas de ConfiguraÃ§Ã£o

- **`DatabaseConnectionManager`** â€” novo singleton thread-safe (`ReaderWriterLockSlim`) que centraliza leitura e cache da connection string
- **`ConfigContext.tsx`** â€” `setupDatabase()` e `testDatabaseConnection()` agora chamam o backend real via IPC em vez de stubs com `setTimeout`
- **`DatabaseConfigService`** â€” `GetDefaultConfig()` retorna `ConnectionString` vazia, evitando tentativas de conexÃ£o antes do setup
- **`IPCManager`** â€” `RunStartupMigrationsAsync` sem fallback hardcoded para LocalDB

### âš¡ ConcorrÃªncia nos Terminais

- **`TerminalEntrada`**, **`TerminalSaida`**, **`TerminalOperadorGeral`** â€” guards `useRef<boolean>` para evitar chamadas IPC sobrepostas nos intervalos de polling de 30 s

### ðŸŽ¨ CorreÃ§Ãµes Visuais

- **Setup flow** â€” acentuaÃ§Ã£o pt-BR corrigida em `SetupStart`, `DatabaseType`, `SetupComplete`
- **Ãcone da janela** â€” carregamento correto em produÃ§Ã£o (`LoadImage` com recurso PE) e debug (fallback `LR_LOADFROMFILE`)
- **TÃ­tulo da janela** â€” truncamento para "M" corrigido; adicionado `RedrawWindow(RDW_FRAME)` + `SetWindowText` apÃ³s customizaÃ§Ã£o DWM
- TÃ­tulo atualizado para `"MH Acesso - Sistema de Controle de Comandas"`

---

## [2.3.1] - 2026

### ðŸ› Corrigido

- **Erro 'Role invÃ¡lida' ao cadastrar operadores** â€” migraÃ§Ã£o automÃ¡tica do CHECK constraint do banco ao iniciar a aplicaÃ§Ã£o
- **`NormalizeRole` no `UserManagementService`** â€” mÃ©todos `NormalizeRole` e `RemoveDiacritics` posicionados corretamente como estÃ¡ticos
- **Erros de compilaÃ§Ã£o nos handlers de comandas** â€” criaÃ§Ã£o dos serviÃ§os `ComandaCoreService`, `ComandaFisicaService`, `ComandaMesaService`, `ComandaQrCodeService`
- **Classe `Comanda` duplicada** â€” removida definiÃ§Ã£o duplicada em `ComandaService.cs`

### âœ¨ Adicionado

- **MigraÃ§Ã£o automÃ¡tica de roles** â€” `IPCManager` executa `RunStartupMigrationsAsync()` na inicializaÃ§Ã£o garantindo suporte a `OPERADOR_SAIDA`, `OPERADOR_ENTRADA`, `OPERADOR_GERAL`
- **Frontend atualizado** â€” bundle React rebuild com valores corretos de roles

---

## [2.3.0] - 2026

### âœ¨ Adicionado

- **Fluxo de Setup Aprimorado** â€” telas de configuraÃ§Ã£o inicial modernizadas
- **DetecÃ§Ã£o de Banco nÃ£o Configurado** â€” login redireciona automaticamente para setup
- **Tela de ConfiguraÃ§Ã£o NecessÃ¡ria** â€” UX melhorada quando banco nÃ£o estÃ¡ configurado
- **Nome do Banco Fixo** â€” `MHAcessoDB` definido automaticamente na configuraÃ§Ã£o em rede
- **ServiÃ§o `getDatabaseConfig()`** â€” verifica configuraÃ§Ã£o do backend

### ðŸŽ¨ Melhorias

- Textos e layouts simplificados nas telas de setup (remoÃ§Ã£o de informaÃ§Ãµes redundantes)
- Copyright atualizado para 2026 em todas as telas

---

## [2.2.0] - 2026

### âœ¨ Adicionado

- **GestÃ£o de Categorias e Itens** â€” CRUD completo para cardÃ¡pio
- **Dashboard Upsell** â€” promoÃ§Ã£o de features premium
- **Listagem de CartÃµes em Uso** â€” visualizaÃ§Ã£o em tempo real
- **ServiÃ§o de CartÃ£o FÃ­sico** â€” verificaÃ§Ã£o de status do cartÃ£o
- **Terminal Operador Geral** â€” melhorias de usabilidade
- **Componentes de Terminal** â€” refatoraÃ§Ã£o com componentes reutilizÃ¡veis
- Novos handlers IPC para Admin (categorias, itens, mesas)
- Models para `CategoriaItem` e `Item`

---

## [2.1.0] - 2026

### âœ¨ Adicionado

- **Terminal de Entrada HÃ­brido** com validaÃ§Ã£o de cartÃ£o em tempo real
- Modal de opÃ§Ãµes: Bloquear CartÃ£o ou LanÃ§ar Itens
- DetecÃ§Ã£o automÃ¡tica de cartÃ£o em uso vs disponÃ­vel
- Adicionar itens em comanda jÃ¡ bloqueada
- Feedback visual com badges de status (EM USO / DISPONÃVEL)
- ValidaÃ§Ã£o de cartÃ£o nÃ£o cadastrado
- IntegraÃ§Ã£o completa com backend via IPC

---

## [2.0.0] - 2025

### âœ¨ Adicionado

- Dashboard completo com mÃ©tricas financeiras
- GrÃ¡ficos de faturamento diÃ¡rio e evoluÃ§Ã£o mensal
- Ticket mÃ©dio (hoje, mÃªs, histÃ³rico por mÃªs)
- Total histÃ³rico faturado
- Indicadores de tendÃªncia nos grÃ¡ficos
- CÃ³digo de barras nas comandas
- Reset de configuraÃ§Ãµes
- Melhorias de performance



