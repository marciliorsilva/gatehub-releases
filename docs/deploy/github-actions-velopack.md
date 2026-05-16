# Proposta de GitHub Actions para Velopack

## Objetivo

Automatizar futuramente o build, publish `win-x64`, empacotamento Velopack e publicacao dos artefatos no repositorio publico `mh-acesso-releases`.

Este documento e uma proposta. O workflow real ainda nao deve ser criado/ativado enquanto os secrets de publicacao nao estiverem configurados.

## Premissas

- O repositorio principal de codigo pode continuar privado.
- O repositorio `marciliorsilva/mh-acesso-releases` deve receber apenas artefatos Velopack.
- WiX/Burn permanece separado e nao entra neste workflow.
- A versao sera informada manualmente via `workflow_dispatch`.
- O workflow deve permitir teste sem publicar Release.

## Workflow Sugerido

Arquivo futuro sugerido: `.github/workflows/release-velopack.yml`

```yaml
name: Build Velopack Release

on:
  workflow_dispatch:
    inputs:
      version:
        description: "Versao SemVer do pacote, exemplo: 3.3.3"
        required: true
        type: string
      publish_release:
        description: "Publicar no repositorio mh-acesso-releases"
        required: true
        type: boolean
        default: false
      prerelease:
        description: "Marcar GitHub Release como pre-release"
        required: true
        type: boolean
        default: false

permissions:
  contents: read

jobs:
  build-velopack:
    name: Build and package Velopack
    runs-on: windows-latest

    steps:
      - name: Checkout private source repository
        uses: actions/checkout@v4

      - name: Setup .NET 8
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "8.0.x"

      - name: Setup Node.js
        uses: actions/setup-node@v4
        with:
          node-version: "20"
          cache: "npm"
          cache-dependency-path: "ui/package-lock.json"

      - name: Install frontend dependencies
        shell: pwsh
        run: npm ci
        working-directory: ui

      - name: Install Velopack CLI
        shell: pwsh
        run: |
          dotnet tool install -g vpk --version 0.0.1298
          "$env:USERPROFILE\.dotnet\tools" | Out-File -FilePath $env:GITHUB_PATH -Encoding utf8 -Append

      - name: Build Velopack packages
        shell: pwsh
        run: |
          powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 `
            -Version "${{ inputs.version }}" `
            -DownloadPrevious `
            -RepositoryUrl "https://github.com/marciliorsilva/mh-acesso-releases"

      - name: Upload workflow artifact
        uses: actions/upload-artifact@v4
        with:
          name: velopack-${{ inputs.version }}
          path: releases/velopack/packages/*
          if-no-files-found: error

      - name: Publish GitHub Release
        if: ${{ inputs.publish_release }}
        shell: pwsh
        env:
          GH_TOKEN: ${{ secrets.MH_ACESSO_RELEASES_TOKEN }}
        run: |
          $version = "${{ inputs.version }}"
          $tag = "v$version"
          $releaseArgs = @(
            "release", "create", $tag,
            "releases/velopack/packages/*",
            "--repo", "marciliorsilva/mh-acesso-releases",
            "--title", "MH Acesso Comandas $version",
            "--notes-file", "CHANGELOG.md"
          )

          if ("${{ inputs.prerelease }}" -eq "true") {
            $releaseArgs += "--prerelease"
          }

          & gh @releaseArgs
```

## Secrets Necessarios

| Secret | Onde configurar | Uso |
|---|---|---|
| `MH_ACESSO_RELEASES_TOKEN` | Repositorio principal privado | Permite criar Release e subir assets no repositorio `marciliorsilva/mh-acesso-releases` |

O `GITHUB_TOKEN` padrao do workflow nao e suficiente para publicar em outro repositorio quando o workflow roda no repositorio privado. Ele e limitado ao repositorio onde o workflow esta executando.

Recomendacao: usar um fine-grained personal access token ou GitHub App token com acesso apenas ao repositorio `mh-acesso-releases`.

## Permissoes Necessarias

No workflow do repositorio principal:

```yaml
permissions:
  contents: read
```

No token `MH_ACESSO_RELEASES_TOKEN`:

- `contents: write` no repositorio `marciliorsilva/mh-acesso-releases`.

Nao conceder permissoes globais para todos os repositorios. O token deve publicar somente no repositorio de releases.

## Riscos

- Publicar uma versao errada torna o update visivel para clientes que verificarem atualizacao.
- Alterar `PackId` quebra a linha de atualizacao do Velopack.
- Rodar o workflow sem `-DownloadPrevious` pode deixar de gerar delta package.
- Usar `CHANGELOG.md` inteiro como release notes pode incluir historico excessivo; idealmente criar um arquivo de notas por versao no futuro.
- Se o token tiver permissao ampla demais, um vazamento compromete outros repositorios.
- Se o build usar secrets de cliente ou `appsettings` reais, esses arquivos podem acabar dentro do pacote. O pacote deve conter apenas configuracoes seguras para distribuicao.
- O workflow em `windows-latest` pode sofrer mudancas de ambiente; fixar versoes de .NET, Node e Velopack reduz risco.

## Como Testar com Seguranca

1. Criar o secret `MH_ACESSO_RELEASES_TOKEN`, mas deixar `publish_release` como `false`.
2. Executar o workflow manualmente com uma versao de teste, por exemplo `3.3.3-test.1`.
3. Conferir se o job gera o artifact `velopack-<versao>`.
4. Baixar o artifact do workflow e validar se contem:
   - `.nupkg` full;
   - `releases.win.json`;
   - `assets.win.json`, se gerado;
   - `Setup.exe`/portable, se gerados pelo Velopack.
5. Verificar se nenhum codigo-fonte, log, backup ou segredo foi empacotado.
6. Reexecutar com `publish_release=true` apenas em um repositorio de releases de teste, se possivel.
7. Instalar em uma maquina piloto usando o setup Velopack.
8. Validar a tela `Configuracoes -> Atualizacao` como `ADMIN_MASTER`.
9. Validar shutdown seguro antes de aplicar update.
10. Somente depois publicar no `mh-acesso-releases` oficial.

## O Que Nao Automatizar Ainda

- Build do MSI WiX.
- Build do Burn bootstrapper.
- Alteracao automatica de versao em arquivos do repositorio.
- Publicacao automatica em push/tag.
- Update automatico no startup do app.

## Referencias

- GitHub `GITHUB_TOKEN`: https://docs.github.com/actions/concepts/security/github_token
- GitHub Actions automatic token authentication: https://docs.github.com/en/actions/security-guides/automatic-token-authentication
- GitHub CLI `gh release create`: https://cli.github.com/manual/gh_release_create
- Velopack CLI Windows: https://docs.velopack.io/reference/cli/content/vpk-windows
