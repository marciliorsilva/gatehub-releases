# AGENTS.md — MH Controladoras

Sempre considere estes arquivos como contexto principal antes de alterar código:

- CLAUDE.md
- CHANGELOG.md

## Regras principais

- O código é a fonte da verdade.
- Não inventar protocolo de hardware.
- Não quebrar fluxos existentes.
- Priorizar mudanças pequenas, seguras e testáveis.
- Respeitar a arquitetura atual: C#/.NET 8, WebView2, React, SQL Server LocalDB e IPC.
- Tabelas válidas: `Config`, `AppSettings`, `controladora_acesso`, `xml_eventos_log` — não referenciar `Users`, `comanda`, `comanda_uso` nem outras tabelas do MH Acesso.
- Handlers AccessControl usam prefixo `"ac-"` definido inline — não em `IPCActions.cs`.
- Sem autenticação/sessão — todos os IPC calls são públicos.

## Último trabalho da claude (2026-05-16):

### Limpeza de referências MHAcesso → MHControladoras
- Todos os paths `%LocalAppData%\MHAcesso`, `%AppData%\MHAcesso` e strings `MHAcessoDB` renomeados para `MHControladoras` / `MHControladorasDB` em src/, deploy/ e tests/
- DPAPI entropy atualizada para `MHControladoras.License.v1`
- Fix de deadlock no startup: `IsSqlLocalDbInstalled()` convertido para async com `ConfigureAwait(false)`

### Validação de IP único por controladora (v1.0.1)
- `ControladoraAcessoService.IsIpInUseAsync` verifica duplicidade antes de CREATE e UPDATE
- Frontend (`LabConsolePage`): formulário permanece aberto quando o backend retorna erro de IP duplicado
- Documentado em CLAUDE.md, README.md e CHANGELOG.md

### Refatoração visual e UX do frontend (v1.0.2) — branch `ui/layout-profissional-controladoras`

#### Layout principal (`LabConsolePage`)
- Sidebar esquerda dark navy com campo de busca, botão `+ Nova Controladora` e footer com status de conexões
- Top bar duplicado removido
- Formulário de cadastro movido para `NovaControladoraModal` (overlay centralizado)
- Erros de formulário exibidos dentro do modal; modal não fecha em caso de erro
- Ícone ⚙ na sidebar abre `XmlConfigModal` para configurar `CAMINHO_PASTA_XML`

#### `ControladoraList`
- Estilos adaptados para fundo dark (hover, seleção com borda amarela, badge "Conectada" discreto)

#### `ControladoraDetails`
- Breadcrumb removido
- Botão "Verificar placa" removido do header (mantido na aba Diagnóstico)
- Botão "Excluir" movido para dropdown `⋯`
- Summary strip (IP | Leitora | Acesso | Tempo relay) oculto na aba Visão Geral
- Nova aba padrão "Visão Geral" com 4 cards: Conexão, Operação, Relés, Sessão
- Nova aba "Diagnóstico" com verificação de placa inline

#### Novos componentes
- `NovaControladoraModal` — modal de criação/edição de controladora
- `XmlConfigModal` — modal de configuração da pasta XML (lê/salva `CAMINHO_PASTA_XML` via IPC)

#### `labService`
- Adicionadas: `getAppSetting(key)`, `updateAppSetting(key, value)`, `selectFolder(currentPath?)`
- Mapeiam: `get-app-setting`, `update-app-setting`, `select-folder`