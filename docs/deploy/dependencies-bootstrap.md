# Bootstrap de dependencias

## Objetivo

Com o canal Velopack, o instalador deixa de ser responsavel por instalar dependencias do ambiente. O app passa a validar e preparar os componentes essenciais na primeira execucao, sem substituir WiX/Burn e sem travar a UI principal.

## Componentes verificados

| Componente | Verificacao | Instalacao |
| --- | --- | --- |
| WebView2 Evergreen Runtime | `CoreWebView2Environment.GetAvailableBrowserVersionString()` | `MicrosoftEdgeWebview2Setup.exe /silent /install` |
| SQL Server LocalDB | `sqllocaldb info` | `msiexec /i SqlLocalDB.msi /qn IACCEPTSQLLOCALDBLICENSETERMS=YES` |

## Arquitetura em 2 fases

### Fase 1: pre-check nativo minimo

1. O `Program.cs` inicializa logs, janela principal e bandeja.
2. Antes de criar `WebViewHost`, o app chama `DependencyService.IsWebView2Installed()`.
3. Se WebView2 ja estiver instalado, nenhuma janela nativa e exibida e o React carrega normalmente.
4. Se WebView2 nao estiver instalado, `DependencyBootstrapForm` aparece apenas como fallback minimo.
5. O app executa `MicrosoftEdgeWebview2Setup.exe /silent /install`, valida novamente com `CoreWebView2Environment.GetAvailableBrowserVersionString()` e entao inicia o React.
6. Em caso de falha, o usuario recebe erro claro com retry manual ou fechamento. Nao ha retry automatico em loop.

### Fase 2: preparacao visual no React

1. O frontend exibe `WelcomeScreen`.
2. `StartupGate` usa `DependencyLoadingScreen`, que reaproveita `AppLoadingScreen`.
3. O React chama IPC `ensureStartupDependencies`.
4. O backend consulta `DatabaseConfigService.GetDatabaseMode()`.
5. Se o modo for `REDE`, LocalDB nao e verificado nem instalado; o sistema apenas registra `Modo rede detectado, ignorando LocalDB`.
6. Se o modo for `LOCAL`, LocalDB e verificado; se faltar, o app tenta instalar.
7. Se o modo for `NAO_CONFIGURADO`, LocalDB pode ser preparado para permitir o setup local inicial.
8. Falhas de LocalDB sao avisos nao bloqueantes: a UI mostra `Continuar` e `Tentar novamente`.
9. Com dependencias prontas, ou com o usuario optando por continuar, o fluxo normal segue: licenca -> banco -> login/setup.

## Instaladores locais

O app procura instaladores nesta ordem:

1. `resources/installers/` ao lado do executavel publicado.
2. `installers/` ao lado do executavel publicado.
3. raiz do executavel publicado.
4. `resources/installers/` na pasta atual.
5. `deploy/AppComandasBootstrapper/Packages/` em ambiente de desenvolvimento.
6. `scripts/` em ambiente de desenvolvimento.

Arquivos esperados:

- `MicrosoftEdgeWebview2Setup.exe`
- `SqlLocalDB.msi`

O script `scripts/build-velopack.ps1` copia automaticamente esses arquivos de `deploy/AppComandasBootstrapper/Packages/` para `resources/installers/` dentro do publish Velopack quando eles existem localmente.

## Download automatico

`appsettings.json` pode configurar URLs:

```json
{
  "Dependencies": {
    "WebView2BootstrapperUrl": "https://go.microsoft.com/fwlink/p/?LinkId=2124703",
    "SqlLocalDbInstallerUrl": "",
    "LocalDbInstanceName": "MSSQLLocalDB"
  }
}
```

WebView2 usa o link oficial do Evergreen Bootstrapper. Para SQL LocalDB, preferir empacotar `SqlLocalDB.msi` em `resources/installers/` ou configurar uma URL propria controlada pelo projeto, para evitar depender de links externos instaveis.

## Impacto no Velopack

Velopack continua responsavel apenas por instalar e atualizar o app. Dependencias do sistema sao tratadas pelo bootstrap interno na execucao. Isso evita acoplar Velopack ao WiX/Burn e preserva o update manual/controlado.

## Teste em maquina limpa

1. Remover WebView2 Runtime e SQL LocalDB de uma VM de teste.
2. Publicar/instalar o app via Velopack.
3. Garantir que `resources/installers/SqlLocalDB.msi` exista no pacote ou configurar `SqlLocalDbInstallerUrl`.
4. Abrir o app.
5. Com WebView2 instalado, confirmar que nao aparece janela nativa e que o React mostra `Bem-vindo ao MH Acesso`.
6. Sem WebView2, confirmar fallback nativo com a mensagem `Instalando componente necessario para abrir o sistema...`.
7. Com banco em rede configurado, confirmar que o React nao verifica nem instala SQL LocalDB.
8. Com banco local configurado e SQL LocalDB instalado, confirmar que a instalacao e ignorada.
9. Sem SQL LocalDB em modo local/nao configurado, confirmar tentativa de instalacao.
10. Em erro de instalacao, confirmar aviso nao bloqueante com `Continuar` e `Tentar novamente`.
11. Abrir novamente e confirmar que nao ha reinstalacao dos componentes quando ja existem.
