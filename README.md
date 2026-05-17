# MH Controladoras

Versão atual: `1.0.2`

Aplicação desktop Windows para configuração, monitoramento e controle de catracas/controladoras SEC via protocolo UDP/TCP binário (55 AA) e integração com PDV externo via pasta XML.

Fork do projeto MH Acesso, com foco exclusivo no módulo de controladoras — sem terminais de comandas, sem login, sem dashboard operacional.

## Visão geral

- Cadastro e configuração de controladoras (IP, portas UDP/TCP, relay, leitora) — IP único por controladora validado no backend
- Formulário de cadastro e edição em modal centralizado
- Configuração de pasta XML via ícone de engrenagem na sidebar
- Teste de conexão e diagnóstico da placa (aba Diagnóstico)
- Envio de comandos de relay (liberar/bloquear)
- Sessões persistentes TCP com keep-alive
- Monitor de pasta XML do PDV externo
- Log de eventos de comunicação UDP/TCP em tempo real (trace)
- Leitura de status da placa (relés, LEDs, botões, firmware)
- Acionamento automático de relay ao receber XML válido

## Stack

- **Host:** .NET 8 WinForms + WebView2
- **Backend:** C# — serviços, handlers IPC
- **Frontend:** React 18 + TypeScript + Vite + Tailwind
- **Banco:** SQL Server LocalDB (apenas local)
- **IPC:** `window.chrome.webview.postMessage`
- **Licença:** Validação por `machine.id` + API remota
- **Updates:** Velopack + repositório `mh-controladoras-releases`

## Build

### Publicar aplicação
```powershell
dotnet publish MHControladoras.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
```

### Build Velopack
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build-velopack.ps1 -Version 1.0.0
```

### Publicar no GitHub Releases
```powershell
$env:MH_CONTROLADORAS_RELEASES_TOKEN = "<token-com-contents-write>"
powershell -ExecutionPolicy Bypass -File .\scripts\publish-velopack-github.ps1 -Version 1.0.0 -Publish
```

## Autor

Marcilio R Silva — desenvolvido para o ecossistema MH Acesso.
