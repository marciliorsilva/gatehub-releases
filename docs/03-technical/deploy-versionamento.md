# Deploy e Versionamento

## Foco

Build da aplicacao, MSI, Burn bootstrapper, SetupConfigurator e pontos de versao.

Processo manual de publicacao de updates online: [Atualizacoes Online](../deploy/online-updates.md).

## Artefatos

| Artefato | Local |
|---|---|
| App desktop | `comandasXml.csproj` |
| MSI | `deploy/AppComandasInstaller/` |
| EXE bootstrapper | `deploy/AppComandasBootstrapper/` |
| UI custom do bootstrapper | `deploy/AppComandasBootstrapperUI/` |
| Configurador inicial | `deploy/SetupConfigurator/` |

## Versao Atual

- App: `3.5.5`
- Assembly: `3.5.5.0`
- MSI output: `MH-Acesso-Comandas-3.5.5`
- Bundle output: `MH-Acesso-Comandas-3.5.5`

## Onde Atualizar Versao

| Arquivo | Campo |
|---|---|
| `comandasXml.csproj` | `Version`, `AssemblyVersion`, `FileVersion`, `InformationalVersion` |
| `deploy/AppComandasInstaller/Product.wxs` | `Product Version` |
| `deploy/AppComandasInstaller/AppComandasInstaller.wixproj` | `OutputName` |
| `deploy/AppComandasBootstrapper/Bundle.wxs` | `Bundle Version` e MSI referenciado |
| `deploy/AppComandasBootstrapper/AppComandasBootstrapper.wixproj` | `OutputName` |
| `deploy/AppComandasInstaller/BuildInstaller.ps1` | caminho/nome do MSI |
| `README.md` | versao publicada |
| `CHANGELOG.md` | nova secao |

## Comandos

```powershell
dotnet publish comandasXml.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
```

```powershell
powershell -ExecutionPolicy Bypass -File .\deploy\AppComandasInstaller\BuildInstaller.ps1 -Configuration Release -SkipAppBuild
```

Para o bootstrapper, usar MSBuild direto quando `BuildBootstrapper.ps1` falhar no PowerShell 5.1:

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" `
  deploy\AppComandasBootstrapper\AppComandasBootstrapper.wixproj `
  /p:Configuration=Release /p:Platform=x86
```

## Diretorios de AppData

| Diretorio | Uso |
|---|---|
| `%LocalAppData%\MHAcesso\` | Configuracoes, licenca, logs Serilog, WebView2Data, instaladores de dependencias |
| `%LocalAppData%\MHAcesso\current\` | Instalacao Velopack (gerenciado pelo Velopack) |
| `%AppData%\MHAcesso\backup\` | Backup de licenca (preservado por reparos Velopack) |
| `%AppData%\MHAcesso\Logs\` | Logs do LoggingService legado |
| `%LocalAppData%\ComandasXml\` | **Legado** — nao criado por novas instalacoes; removido pelo hook de desinstalacao Velopack |

O `TurnstileConfigStore` salva `access-control-configs.json` em `%LocalAppData%\MHAcesso\` (era `ComandasXml` em versoes anteriores a 3.5.4).

O `WebViewHost` usa `%LocalAppData%\MHAcesso\WebView2Data\` como diretorio de perfil do WebView2 (era `%LocalAppData%\ComandasXml\WebView2Data\` em versoes anteriores a 3.5.4).

## Regras Criticas

- `UpgradeCode` do MSI e do Bundle sao fixos.
- Versao do Bundle e do MSI devem evoluir juntas.
- Nao mudar `UpgradeCode` para release normal.
- `DisableModify="no"` no Bundle permite modo alterar/reparar/remover pelo Painel de Controle.
- WiX Toolset v3.x e extensoes `WixUIExtension`, `WixUtilExtension`, `WixBalExtension` sao dependencias do build.
- **Velopack exige SemVer 3-partes** — usar sempre `X.X.X` (ex.: `3.4.0`). Versoes de 4 partes (`X.X.X.X`) causam divergencia entre a versao registrada pelo Velopack e a versao do assembly, fazendo o canal de updates nao reconhecer novas versoes como atualizacao. `AssemblyVersion` e `FileVersion` no `.csproj` podem ter 4 partes (`3.4.0.0`), mas `Version` e `InformationalVersion` devem ter 3.
