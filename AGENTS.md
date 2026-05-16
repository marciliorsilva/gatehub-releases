# AGENTS.md — MH Acesso

Sempre considere estes arquivos como contexto principal antes de alterar código:

- CLAUDE.md
- ai-context.md
- docs/INDEX.md
- docs/01-system-flows/
- docs/02-features/
- docs/03-technical/
- docs/04-diagrams/

## Regras principais

- O código é a fonte da verdade.
- Não inventar protocolo de hardware.
- Não quebrar fluxos existentes.
- Priorizar mudanças pequenas, seguras e testáveis.
- Respeitar a arquitetura atual: C#/.NET 8, WebView2, React, SQL Server e IPC.
- Antes de reorganizar docs, analisar a estrutura existente.

## Ultimo trabalho da claude:
28 arquivos, estrutura limpa. Resumo do que foi feito:

Estrutura:

INDEX.md → renomeado para MHAcesso Comandas.md
docs/backlog.md (vazio) → deletado
Pasta archive/ já havia sido removida pelo usuário
MHAcesso Comandas.md (hub):

Removida seção Archive (pasta não existe mais)
Removido link [[product/backlog]]
Atualizadas descrições dos módulos AccessControl e Authorization para refletir estado atual
architecture/authorization.md:

Adicionada tabela de Navegação por Role com mapeamento real do MainLayout.tsx — inclui AcessosEstabelecimentoContent (página "Acessos" de cartões/mesas/QR que estava completamente ausente da doc)
Tabela de permissões atualizada com todas as páginas reais
architecture/ipc-reference.md:

Adicionado UpdateXmlComandaStatusHandler que estava registrado no IPCManager mas não documentado
Contagem atualizada para 106
product/roadmap.md:

Removida referência morta a backlog.md