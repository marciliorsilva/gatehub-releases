# Release Checklist — MH Acesso

Executar este checklist para cada release antes de publicar no canal Velopack ou criar o instalador final.

## 1. Preparação

- [ ] Branch `main` está atualizada e limpa (`git status` sem alterações não commitadas)
- [ ] `CHANGELOG.md` contém a nova versão com data e lista de mudanças
- [ ] Versão atualizada em todos os arquivos listados em `CLAUDE.md > Versionamento`

## 2. Build e testes

- [ ] `dotnet build` passa sem erros ou warnings em Release
- [ ] `npm run build` (UI) passa sem erros de TypeScript
- [ ] Teste manual: login, bloqueio, liberação, XML gerado corretamente
- [ ] Teste em segundo terminal na mesma rede (realtime funcional se habilitado)

## 3. Geração de artefatos

- [ ] Publicar aplicação:
  ```powershell
  dotnet publish comandasXml.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
  ```
- [ ] Gerar MSI:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\deploy\AppComandasInstaller\BuildInstaller.ps1 -Configuration Release -SkipAppBuild
  ```
- [ ] Gerar EXE bootstrapper via MSBuild (não usar BuildBootstrapper.ps1 — tem emoji que quebra PS 5.1):
  ```powershell
  & "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" deploy\AppComandasBootstrapper\AppComandasBootstrapper.wixproj /p:Configuration=Release /p:Platform=x86
  ```
- [ ] Empacotar Velopack:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version <X.Y.Z>
  ```

## 4. Verificação de integridade

- [ ] Calcular SHA-256 dos artefatos finais:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\scripts\hash-artifacts.ps1 -Version <X.Y.Z>
  ```
- [ ] Arquivo `releases/checksums-<X.Y.Z>.txt` gerado e revisado
- [ ] Nenhum artefato com tamanho zero ou suspeito

## 5. Validação funcional

- [ ] Instalar o EXE gerado em VM limpa (sem app anterior)
- [ ] Testar update de N-1 → N na mesma VM
- [ ] Confirmar que `%LOCALAPPDATA%\MHAcesso\appsettings.json` e banco são preservados após update
- [ ] Confirmar que `%LOCALAPPDATA%\MHAcesso\license.json` é preservado após update (não removido pelo hook)
- [ ] Testar modo de reparo: Painel de Controle → Alterar → Reparar
- [ ] Confirmar que após reparo a licença é restaurada automaticamente do backup em `%AppData%\MHAcesso\backup\` (requer app ter rodado ao menos uma vez antes do reparo)

## 6. Publicação

- [ ] Token do GitHub com permissão `contents:write` configurado:
  ```powershell
  $env:MH_ACESSO_RELEASES_TOKEN = "<token>"
  ```
- [ ] Publicar no GitHub Releases:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version <X.Y.Z>
  ```
- [ ] Confirmar que a release draft foi criada com os artefatos corretos
- [ ] Publicar a release (remover "draft") após validação

## 7. Pós-release

- [ ] Criar tag git: `git tag v<X.Y.Z> && git push origin v<X.Y.Z>`
- [ ] Testar download e aplicação do update a partir de uma instalação N-1
- [ ] Arquivar arquivo de checksums no repositório ou diretório `releases/`

## Rollback

Se o update falhar em produção:

1. Identificar a versão anterior estável (ex: `N-1`).
2. Reinstalar o EXE bootstrapper da versão anterior — AppData e banco são preservados.
3. Se o banco tiver migrações aditivas da versão com problema, verificar se a versão anterior ainda funciona. Migrações são aditivas nas primeiras 2 versões estáveis — nunca removem colunas.
4. Documentar o incidente no CHANGELOG com data e causa.

## Permissões mínimas para o token GitHub

O token `MH_ACESSO_RELEASES_TOKEN` deve ter apenas:

- `Contents: Read and write` no repositório `marciliorsilva/mh-acesso-releases`

Não conceder acesso a outros repositórios ou permissões adicionais.
