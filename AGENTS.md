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

## Ultimo trabalho da claude (2026-05-16):

### Limpeza de referências MHAcesso → MHControladoras
- Todos os paths `%LocalAppData%\MHAcesso`, `%AppData%\MHAcesso` e strings `MHAcessoDB` renomeados para `MHControladoras` / `MHControladorasDB` em src/, deploy/ e tests/
- DPAPI entropy atualizada para `MHControladoras.License.v1`
- Fix de deadlock no startup: `IsSqlLocalDbInstalled()` convertido para async com `ConfigureAwait(false)`

### Validação de IP único por controladora (v1.0.1)
- `ControladoraAcessoService.IsIpInUseAsync` verifica duplicidade antes de CREATE e UPDATE
- Frontend (`LabConsolePage`): formulário permanece aberto quando o backend retorna erro de IP duplicado
- Documentado em CLAUDE.md, README.md e CHANGELOG.md