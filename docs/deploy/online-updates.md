# Atualizacoes Online com Velopack e GitHub Releases

## Objetivo

Este documento descreve o processo manual para publicar uma nova atualizacao online do MH Acesso usando Velopack e GitHub Releases.

O repositorio principal de codigo pode continuar privado. O repositorio publico `mh-acesso-releases` deve conter apenas artefatos de release gerados pelo build, nunca codigo-fonte do projeto.

## Repositorios

| Repositorio | Uso | Visibilidade |
|---|---|---|
| Projeto principal | Codigo-fonte, docs, instalador WiX/Burn, scripts internos | Pode continuar privado |
| `https://github.com/marciliorsilva/mh-acesso-releases` | Pacotes Velopack publicados em Releases | Publico |

O repositorio `mh-acesso-releases` deve ser tratado como um CDN simples de artefatos. Nao subir `.cs`, `.tsx`, `.wxs`, scripts internos, backups de banco, logs de cliente ou arquivos de configuracao com segredo.

## Premissas

- WiX/Burn continua sendo o instalador atual.
- Velopack foi integrado como base para atualizacao online.
- Velopack sera validado em paralelo como novo canal de instalacao e atualizacao.
- O instalador Velopack nao deve ser acoplado ao WiX/Burn nesta fase.
- O app nao faz update automatico no startup.
- A verificacao, download e instalacao sao manuais, pela tela de Configuracoes, para `ADMIN` e `ADMIN_MASTER`.
- Antes de aplicar update, o app deve executar shutdown seguro de controladoras, XML monitor, sockets e IPC.

## WiX/Burn x Velopack

| Canal | Papel atual | Observacoes |
|---|---|---|
| WiX/Burn | Instalador oficial atual | Mantem fluxo conhecido de instalacao/configuracao e continua como fallback operacional |
| Velopack | Canal paralelo de instalacao/update | Gera `Setup.exe`, `.nupkg`, feeds e permite update online para clientes instalados via Velopack |

Regras:

- Nao substituir WiX/Burn enquanto o canal Velopack nao for validado em clientes piloto.
- Nao tentar embutir Velopack dentro do Burn agora.
- Cliente instalado via WiX/Burn nao deve ser forcado a update Velopack se `UpdateManager.IsInstalled == false`.
- Cliente instalado via Velopack pode usar a tela manual de atualizacao quando houver release publicada.

## Versao

Atualize a versao antes de gerar qualquer pacote.

| Arquivo | Campo |
|---|---|
| `comandasXml.csproj` | `Version`, `AssemblyVersion`, `FileVersion`, `InformationalVersion` |
| `deploy/AppComandasInstaller/Product.wxs` | `Product Version` |
| `deploy/AppComandasInstaller/AppComandasInstaller.wixproj` | `OutputName` |
| `deploy/AppComandasBootstrapper/Bundle.wxs` | `Bundle Version` e MSI referenciado |
| `deploy/AppComandasBootstrapper/AppComandasBootstrapper.wixproj` | `OutputName` |
| `README.md` | versao publicada |
| `CHANGELOG.md` | notas da versao |

Velopack usa SemVer no `packVersion`. Use `3.3.5`, nao `3.3.5.0`. O `AssemblyVersion` e `FileVersion` podem continuar com quatro partes, por exemplo `3.3.5.0`.

## Build da Aplicacao

Use o script dedicado para gerar os pacotes Velopack. Ele nao altera WiX/Burn, nao muda arquivos de versionamento no repositorio e nao faz upload para o GitHub:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 3.3.5
```

Saida padrao:

| Pasta | Uso |
|---|---|
| `releases/velopack/publish/win-x64/` | Publish Release `win-x64` usado como entrada do Velopack |
| `releases/velopack/packages/` | Artefatos Velopack prontos para GitHub Releases |

O script executa `npm run build`, publica o app com `dotnet publish` e chama `vpk pack`.

Para tentar baixar a release anterior antes do empacotamento, permitindo gerar delta package quando aplicavel:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 3.3.5 -DownloadPrevious
```

Confirme que o publish gerou `comandasXml.exe` dentro de `releases/velopack/publish/win-x64/`.

## Rodar Velopack

Instale a CLI uma vez por maquina de build:

```powershell
dotnet tool install -g vpk --version 0.0.1298
```

Antes de empacotar, baixe a ultima release publicada. Isso permite gerar delta package e manter o feed remoto consistente:

```powershell
vpk download github `
  --repoUrl "https://github.com/marciliorsilva/mh-acesso-releases" `
  --outputDir $releaseDir `
  --channel win
```

Se for a primeira release Velopack, esse comando pode nao encontrar nada. Nesse caso, siga para o `vpk pack`.

O script chama o `vpk pack` com estes parametros principais:

```powershell
$version = "3.5.5"
$publishDir = ".\releases\velopack\publish\win-x64"
$releaseDir = ".\releases\velopack\packages"

vpk pack `
  --packId "MHAcesso" `
  --packVersion $version `
  --packDir $publishDir `
  --mainExe "comandasXml.exe" `
  --packTitle "MH Acesso - Sistema de Comandas" `
  --packAuthors "MH Acesso" `
  --icon ".\deploy\AppComandasInstaller\SourceFiles\Icons\app-icon.ico" `
  --outputDir $releaseDir `
  --channel win `
  --runtime win-x64 `
  --releaseNotes ".\CHANGELOG.md"
```

Regra importante: depois da primeira release em producao, nao altere `packId`. Ele identifica o aplicativo para o mecanismo de update e define onde o Velopack instala o app (`%LocalAppData%\MHAcesso\current\`).

**Atencao:** o `packId` foi alterado de `MH-Acesso-Comandas` para `MHAcesso` na versao 3.5.4. Essa mudanca afeta o diretorio de instalacao do Velopack. Clientes que ja usavam o `packId` anterior precisarao reinstalar.

## Arquivos Gerados

Depois do `vpk pack`, a pasta `releases/velopack/packages/` deve conter arquivos semelhantes a:

| Arquivo | Obrigatorio | Uso |
|---|---:|---|
| `MHAcesso-<versao>-full.nupkg` | Sim | Pacote completo usado pelo updater |
| `MHAcesso-<versao>-delta.nupkg` | Nao | Pacote incremental, gerado se houver release anterior |
| `MHAcesso-Setup.exe` | Sim para instalacao Velopack | Instalador Velopack inicial/piloto |
| `MHAcesso-Portable.zip` | Opcional | Distribuicao portavel |
| `releases.win.json` | Sim | Feed usado pelo app para descobrir updates |
| `assets.win.json` | Recomendado | Metadados usados pela CLI de deploy |
| `RELEASES` | Recomendado | Feed legado gerado pela ferramenta |

Para o update funcionar, `releases.win.json` e os `.nupkg` referenciados por ele precisam estar publicados na Release do GitHub.

## Criar Release no GitHub

No repositorio publico `mh-acesso-releases`:

1. Abrir `Releases`.
2. Clicar em `Draft a new release`.
3. Criar uma tag no formato `v<versao>`, por exemplo `v3.3.5`.
4. Nomear a release como `MH Acesso Comandas 3.3.5`.
5. Colar um resumo do `CHANGELOG.md`.
6. Anexar os artefatos gerados.
7. Publicar a release.

## Publicar com Script

Depois que `vpk pack` gerar os artefatos, use o script de publicacao manual:

```powershell
$env:MH_ACESSO_RELEASES_TOKEN = "<token-com-contents-write>"
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 3.3.5
```

Por padrao o script cria a release como draft. Para publicar diretamente:

```powershell
$env:MH_ACESSO_RELEASES_TOKEN = "<token-com-contents-write>"
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 3.3.5 -Publish
```

O script:

- valida se `vpk` esta instalado;
- detecta automaticamente `releases/velopack/packages/` ou `Releases/`;
- valida se existe `.nupkg` da versao informada;
- valida se existe feed `releases.win.json` ou `RELEASES`;
- usa a tag `v<versao>`, por exemplo `v3.3.5`;
- usa a mesma versao do pacote para a release;
- aceita `MH_ACESSO_RELEASES_TOKEN`, `GITHUB_TOKEN` ou `GH_TOKEN`;
- chama `vpk upload github`.

Parametros uteis:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 `
  -Version 3.3.5 `
  -GitHubRepoUrl "https://github.com/marciliorsilva/mh-acesso-releases" `
  -OutputDir ".\Releases" `
  -Publish
```

Use `-Prerelease` para marcar a release como pre-release. Use `-Merge` apenas quando precisar juntar novos artefatos a uma release ja existente.

## Arquivos para Anexar

Anexe, no minimo:

- `MHAcesso-<versao>-full.nupkg`
- `releases.win.json`

Anexe tambem quando existirem:

- `MHAcesso-<versao>-delta.nupkg`
- `MHAcesso-Setup.exe`
- `MHAcesso-Portable.zip`
- `assets.win.json`
- `RELEASES`

Nao anexe:

- Codigo-fonte do repositorio principal.
- Pasta `src/`, `ui/src/`, `deploy/` ou `docs/` do projeto privado.
- Arquivos `.pdb`, logs, backups, `.env`, `appsettings` reais de cliente ou qualquer segredo.

## Alternativa com Upload da CLI

Depois de gerar os pacotes, tambem e possivel criar/publicar a Release pela CLI:

```powershell
vpk upload github `
  --repoUrl "https://github.com/marciliorsilva/mh-acesso-releases" `
  --outputDir ".\releases\velopack\packages" `
  --channel win `
  --releaseName "MH Acesso Comandas $version" `
  --tag "v$version" `
  --publish
```

Se o GitHub pedir autenticacao, use um token com permissao de escrita em `contents` apenas para o repositorio `mh-acesso-releases`.

Na pratica, prefira o script `scripts/publish-velopack-github.ps1`, porque ele valida versao, feed e token antes de chamar o upload.

## Hooks do Velopack

O app registra dois hooks no ciclo de vida do Velopack:

### OnBeforeUninstallFastCallback — limpeza na desinstalacao

Executado pelo Velopack imediatamente antes de remover o app. Chama `CleanupOnUninstall()`:

**Remove:**
- `%LocalAppData%\MHAcesso\logs\` — logs Serilog
- `%LocalAppData%\MHAcesso\WebView2Data\` — perfil WebView2
- `%LocalAppData%\MHAcesso\Installers\` — instaladores de dependencias em cache
- `%LocalAppData%\MHAcesso\appsettings.json` — configuracao de banco/setup
- `%LocalAppData%\MHAcesso\access-control-configs.json` — configuracoes de controladoras
- `%LocalAppData%\ComandasXml\` — diretorio legado (se ainda existir)
- `%AppData%\MHAcesso\Logs\` — logs do LoggingService legado

**Preserva (nao remove):**
- `%LocalAppData%\MHAcesso\license.json`
- `%LocalAppData%\MHAcesso\license.dpapi`
- `%LocalAppData%\MHAcesso\machine.id`

A licenca e preservada para que uma reinstalacao posterior nao exija nova ativacao.

### OnAfterInstallFastCallback — restauracao de licenca

Executado pelo Velopack apos instalar/reparar. Chama `RestoreLicenseBackupIfNeeded()`:

Se os arquivos de licenca estiverem ausentes em `%LocalAppData%\MHAcesso\` (cenario tipico apos reparo Velopack), restaura do backup em `%AppData%\MHAcesso\backup\`.

Requer que o app tenha rodado pelo menos uma vez antes do reparo para que o backup exista.

## Backup de Licenca (v3.5.5)

A cada startup, `BackupLicenseFiles()` copia os tres arquivos de licenca de `%LocalAppData%\MHAcesso\` para `%AppData%\MHAcesso\backup\`.

| Arquivo | Origem | Destino |
|---|---|---|
| `license.json` | `%LocalAppData%\MHAcesso\` | `%AppData%\MHAcesso\backup\` |
| `license.dpapi` | `%LocalAppData%\MHAcesso\` | `%AppData%\MHAcesso\backup\` |
| `machine.id` | `%LocalAppData%\MHAcesso\` | `%AppData%\MHAcesso\backup\` |

O diretorio `%AppData%\` nao e gerenciado pelo Velopack, portanto o backup sobrevive a reparos e reinstalacoes pelo canal Velopack.

Limitacao: se o reparo for feito antes de qualquer execucao do app (instalacao limpa + reparo imediato), o backup nao existe e a licenca precisara ser reativada manualmente.

## Configuracao Inicial de Banco no Velopack

O instalador Velopack nao deve configurar banco, licenca, controladoras ou XML.

O app instalado via Velopack deve abrir normalmente e seguir o fluxo interno ja existente:

1. O bootstrap interno prepara dependencias de ambiente.
2. `DatabaseConfigService` procura configuracao em `%LOCALAPPDATA%\MHAcesso\appsettings.json`.
3. Se o arquivo nao existir ou `Database.SetupCompleted` for `false`, o sistema considera o banco nao configurado.
4. `IPCManager.RunStartupMigrationsAsync()` ignora migrations enquanto o setup nao estiver concluido.
5. O frontend deve direcionar o usuario para o fluxo interno de setup/banco ja existente.
6. A configuracao salva pelo app fica fora da pasta de instalacao, em `%LOCALAPPDATA%\MHAcesso\`, preservada entre updates Velopack.

Dependencias como WebView2 Evergreen Runtime e SQL LocalDB sao verificadas pelo app no startup. Detalhes: [Bootstrap de dependencias](dependencies-bootstrap.md).

Regra critica: configuracao de cliente nao deve depender da pasta onde o Velopack instala/substitui arquivos da aplicacao. Tudo que for estado local do cliente deve ficar em AppData, banco ou armazenamento externo apropriado.

Licenca tambem segue o fluxo interno existente; o pacote Velopack nao deve embutir licenca de cliente.

Diretorio de instalacao do Velopack: `%LocalAppData%\MHAcesso\current\` (definido pelo `PackId = "MHAcesso"`).

Diretorio legado `%LocalAppData%\ComandasXml\` nao e mais criado por novas instalacoes. O hook de desinstalacao remove esse diretorio se ainda existir.

## Automacao Futura

Existe uma proposta de GitHub Actions para automatizar build, empacotamento e publicacao: [GitHub Actions para Velopack](github-actions-velopack.md).

Essa automacao ainda nao deve ser ativada enquanto o token/secrets do repositorio de releases nao estiverem configurados.

## Teste no App Cliente

Checklist de teste em ambiente piloto:

- Instalar uma versao anterior empacotada pelo Velopack.
- Confirmar que o app abre, licencia, conecta banco e carrega WebView2.
- Iniciar uma controladora em ambiente de teste, se disponivel.
- Confirmar que `appsettings.json` aponta para `https://github.com/marciliorsilva/mh-acesso-releases.git`.
- Entrar como `ADMIN` ou `ADMIN_MASTER`.
- Acessar `Configuracoes -> Atualizacao`.
- Clicar em `Verificar atualizacao`.
- Confirmar que a versao nova aparece.
- Clicar em `Baixar e instalar`.
- Confirmar o download.
- Confirmar o reinicio quando solicitado.
- Verificar nos logs o shutdown seguro antes da aplicacao do update.
- Apos reiniciar, conferir a versao exibida no app.
- Validar fluxo de login, banco, terminal, controladora e XML monitor.

Observacao: uma instalacao feita apenas pelo WiX/Burn atual pode aparecer como "nao instalada via Velopack". Para testar update real, use uma instalacao piloto gerada pelo `MH-Acesso-Comandas-Setup.exe` do Velopack.

## Rollback Simples

Se a release ruim ainda nao foi instalada por clientes:

1. Remover ou transformar a release ruim em draft no `mh-acesso-releases`.
2. Restaurar `releases.win.json` da versao anterior.
3. Conferir que a tela `Configuracoes -> Atualizacao` nao oferece mais a versao ruim.

Se clientes ja instalaram a versao ruim:

1. Nao tentar publicar uma versao menor como rollback comum.
2. Gerar uma nova versao maior com correcao ou com o build anterior recompilado, por exemplo `3.3.5`.
3. Publicar normalmente no `mh-acesso-releases`.
4. Orientar o cliente a verificar atualizacao e aplicar a nova versao.

## Checklist de Release

- [ ] Versao atualizada no `.csproj`.
- [ ] Versao atualizada nos arquivos WiX/Burn quando houver novo instalador tradicional.
- [ ] `CHANGELOG.md` atualizado.
- [ ] `dotnet build` sem erros.
- [ ] `scripts/build-velopack.ps1 -Version <versao>` executado.
- [ ] `-DownloadPrevious` usado quando houver release anterior e delta package for desejado.
- [ ] `dotnet publish` Release `win-x64` concluido pelo script.
- [ ] `vpk pack` concluido pelo script.
- [ ] `releases.win.json` presente.
- [ ] `.nupkg` full presente.
- [ ] `.nupkg` delta presente quando aplicavel.
- [ ] Release `v<versao>` criada no GitHub.
- [ ] Artefatos anexados sem codigo-fonte.
- [ ] Teste em maquina piloto concluido.

## Checklist de Teste

- [ ] App abre apos update.
- [ ] Versao exibida corresponde a release.
- [ ] Login ADMIN_MASTER funciona.
- [ ] Login de operadores continua funcionando.
- [ ] Banco conecta.
- [ ] WebView2 renderiza sem tela branca.
- [ ] Botao `X` continua minimizando para tray.
- [ ] `Encerrar` pelo tray fecha de verdade.
- [ ] Controladoras iniciam e param corretamente.
- [ ] XML monitor inicia e encerra corretamente.
- [ ] Logs nao mostram erro critico de update/shutdown.

## Seguranca Antes de Aplicar Update

Antes de aplicar uma atualizacao futura, o app deve executar encerramento real, nao minimizar para tray:

- parar sessoes de controladoras;
- parar `XmlMonitorService`;
- fechar sockets TCP/UDP;
- cancelar loops/background tasks;
- liberar IPC/WebView2 quando aplicavel;
- aplicar update somente depois do shutdown seguro.

Esse caminho ja esta preparado para ser chamado pelo fluxo manual de atualizacao com `ApplicationExitReason.FutureUpdate`.

## Proximos Passos do Botao Verificar Atualizacao

O botao manual existe na area `Configuracoes -> Atualizacao` para `ADMIN` e `ADMIN_MASTER`.

Proximos passos recomendados:

- testar com uma release draft/publicada no `mh-acesso-releases`;
- validar comportamento quando `UpdateManager.IsInstalled == false` em instalacao WiX/Burn;
- melhorar mensagem para instalacoes nao Velopack, se necessario;
- validar download e aplicacao em maquina piloto instalada pelo `MH-Acesso-Comandas-win-Setup.exe`;
- adicionar assinatura de codigo antes de liberar para cliente final.

## Referencias

- Velopack Packaging Overview: https://docs.velopack.io/packaging/overview
- Velopack Distributing Overview: https://docs.velopack.io/distributing/overview
- Velopack CLI Windows: https://docs.velopack.io/reference/cli/content/vpk-windows
