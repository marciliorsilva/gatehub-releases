# ?? App Comandas - Bootstrapper

Instalador unificado (Setup.exe) que instala automaticamente todos os componentes necessários.

---

## ?? O que é o Bootstrapper?

O **Bootstrapper** (também chamado **Burn**) é um instalador **EXE único** que:

? Instala automaticamente **.NET Runtime 8.0**  
? Instala automaticamente **WebView2 Runtime**  
? Instala opcionalmente **SQL Server LocalDB**  
? Instala a **aplicação principal** (MSI)  
? Detecta componentes já instalados (pula reinstalação)  
? Exibe progresso em tempo real  
? Faz rollback automático em caso de erro  

**Resultado:** Um único arquivo `AppComandasSetup.exe` (~100-120 MB) que instala tudo.

---

## ?? Build Rápido

### Opção 1: PowerShell Script (Recomendado)

```powershell
cd AppComandasBootstrapper
.\BuildBootstrapper.ps1
```

### Opção 2: Visual Studio

```
1. Abrir: AppComandasBootstrapper.wixproj
2. Configurar: Release | x64
3. Build: F6 ou Ctrl+Shift+B
```

### Opção 3: MSBuild

```powershell
msbuild AppComandasBootstrapper.wixproj /p:Configuration=Release /p:Platform=x64
```

**Arquivo gerado:** `bin\Release\AppComandasSetup.exe`

---

## ?? Pré-requisitos para Build

### Software

- ? Visual Studio 2022
- ? WiX Toolset v3.11 ([Download](https://github.com/wixtoolset/wix3/releases))
- ? .NET 8 SDK

### Pacotes (Pasta `Packages/`)

| Arquivo | Tamanho | Download |
|---------|---------|----------|
| `dotnet-runtime-8.0.22-win-x64.exe` | ~28 MB | [.NET 8](https://dotnet.microsoft.com/download/dotnet/8.0) |
| `MicrosoftEdgeWebview2Setup.exe` | ~1.6 MB | [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) |
| `SqlLocalDB.msi` (opcional) | ~63 MB | [SQL Server](https://www.microsoft.com/sql-server/sql-server-downloads) |

### MSI da Aplicação

**Localização:** `..\AppComandasInstaller\bin\Release\MH ACESSO - Sistema de Comandas.msi`

**Build:**
```powershell
cd ..\AppComandasInstaller
.\BuildInstaller.ps1 -Configuration Release
```

### Recursos (Pasta `Resources/`)

- ? `License.rtf` - Termos de licença (OBRIGATÓRIO)
- ?? `logo.png` - Logo 500x75px (opcional)
- ?? `app-icon.ico` - Ícone do Setup.exe (opcional)

---

## ?? Estrutura do Projeto

```
AppComandasBootstrapper/
??? Bundle.wxs                          ? Arquivo principal WiX
??? AppComandasBootstrapper.wixproj     ? Projeto MSBuild
??? BuildBootstrapper.ps1               ? Script de build
??? Resources/
?   ??? License.rtf                     ? Termos de licença
?   ??? logo.png                        ? Logo da UI
?   ??? app-icon.ico                    ? Ícone do Setup.exe
??? Packages/
?   ??? dotnet-runtime-8.0.22-win-x64.exe
?   ??? MicrosoftEdgeWebview2Setup.exe
?   ??? SqlLocalDB.msi
??? bin/
?   ??? Release/
?       ??? AppComandasSetup.exe        ? ARQUIVO FINAL ??
??? Documentação/
    ??? BUILD_GUIA_COMPLETO.md
    ??? BUILD_RESUMO.md
    ??? BOOTSTRAPPER_GUIA_COMPLETO.md
    ??? BUNDLE_WXS_EXPLICACAO.md
    ??? DETECCAO_DOTNET_8.md
    ??? DETECCAO_WEBVIEW2.md
    ??? DETECCAO_SQLLOCALDB.md
    ??? MSI_APLICACAO_ORDEM_UPGRADE.md
    ??? ORDEM_EXECUCAO_CONTROLE.md
    ??? UI_INTERFACE_VISUAL.md
```

---

## ?? Interface do Instalador

### Telas

```
1. Welcome (Boas-vindas)
   ?
2. License (Termos)
   ?
3. Options (Pasta + Componentes)
   ?
4. Progress (Barra de progresso)
   ?
5. Finish (Concluído)
```

### Componentes Opcionais

- [X] Iniciar aplicação após instalação
- [ ] Instalar SQL Server LocalDB

---

## ?? Ordem de Instalação

```
1º ? .NET Runtime 8.0 x64      (0-30s)
     ?
2º ? WebView2 Runtime          (0-10s)
     ?
3º ? SQL Server LocalDB        (0-60s, opcional)
     ?
4º ? App Comandas (MSI)        (20s)
```

**Total:** 20-120 segundos (depende do que já está instalado)

---

## ?? Detecção Inteligente

O Bootstrapper **detecta automaticamente** componentes já instalados:

| Componente | Como Detecta | Se Instalado |
|------------|--------------|--------------|
| .NET 8 | Registro: `HKLM\SOFTWARE\dotnet\...` | ? Pula (0s) |
| WebView2 | Registro: `HKLM\SOFTWARE\...\EdgeUpdate` | ? Pula (0s) |
| SQL LocalDB | Registro: `HKLM\SOFTWARE\Microsoft\...` | ? Pula (0s) |

**Benefício:** Instalação muito mais rápida em máquinas com pré-requisitos.

---

## ??? Rollback Automático

Se qualquer componente **vital** falhar:

```
1. Burn detecta falha
2. Para instalação
3. Remove componentes instalados (ordem reversa)
4. Sistema volta ao estado anterior
```

**Resultado:** Sistema limpo, sem "lixo" deixado.

---

## ?? Teste

### Instalação Normal

```powershell
.\bin\Release\AppComandasSetup.exe
```

### Instalação Silenciosa

```powershell
# Instalar
.\bin\Release\AppComandasSetup.exe /quiet /norestart

# Desinstalar
.\bin\Release\AppComandasSetup.exe /uninstall /quiet /norestart
```

### Ver Logs

```powershell
notepad "$env:TEMP\*.log"
```

---

## ?? Arquivo Final

**Nome:** `AppComandasSetup.exe`

**Localização:** `AppComandasBootstrapper\bin\Release\AppComandasSetup.exe`

**Tamanho:** ~100-120 MB

**Tipo:** Windows Installer Bundle (Burn)

**Plataforma:** x64

**Versão:** 1.0.0.0

**UpgradeCode:** `4aa1da75-f40f-4928-998c-33da2b2abdcc` (fixo)

---

## ?? Configuração

### Bundle.wxs

Arquivo principal que define:

- ? Nome e versão do instalador
- ? Ordem dos pacotes
- ? Detecção de componentes
- ? Configuração da UI
- ? Propriedades do instalador

**Localização:** `AppComandasBootstrapper\Bundle.wxs`

### Propriedades Importantes

```xml
<Bundle 
  Name="App Comandas - Setup"
  Version="1.0.0.0"
  Manufacturer="MH ACESSO"
  UpgradeCode="4aa1da75-f40f-4928-998c-33da2b2abdcc"  ? NUNCA MUDAR
  DisableModify="yes"
  DisableRemove="no" />
```

---

## ?? Documentação

| Documento | Descrição |
|-----------|-----------|
| **BUILD_GUIA_COMPLETO.md** | Guia completo de build (Visual Studio, PowerShell, MSBuild) |
| **BUILD_RESUMO.md** | Resumo rápido de build |
| **BOOTSTRAPPER_GUIA_COMPLETO.md** | Guia completo do projeto Bootstrapper |
| **BUNDLE_WXS_EXPLICACAO.md** | Explicação detalhada do Bundle.wxs |
| **DETECCAO_DOTNET_8.md** | Detecção automática do .NET 8 |
| **DETECCAO_WEBVIEW2.md** | Detecção automática do WebView2 |
| **DETECCAO_SQLLOCALDB.md** | Detecção automática do SQL LocalDB |
| **MSI_APLICACAO_ORDEM_UPGRADE.md** | Ordem de instalação e upgrade automático |
| **ORDEM_EXECUCAO_CONTROLE.md** | Como o WiX controla a ordem sequencial |
| **UI_INTERFACE_VISUAL.md** | Interface visual do instalador |

---

## ?? Troubleshooting

### Build Falha: WiX não encontrado

**Solução:** Instalar WiX Toolset v3.11
```
Download: https://github.com/wixtoolset/wix3/releases
Instalar: wix311.exe
```

### Build Falha: Pacotes não encontrados

**Solução:** Baixar pacotes e colocar em `Packages/`
- .NET 8: https://dotnet.microsoft.com/download/dotnet/8.0
- WebView2: https://developer.microsoft.com/microsoft-edge/webview2/

### Build Falha: MSI não encontrado

**Solução:** Buildar MSI primeiro
```powershell
cd ..\AppComandasInstaller
.\BuildInstaller.ps1 -Configuration Release
```

### Instalação Falha: Exit code 1603

**Solução:** Ver logs
```powershell
notepad "$env:TEMP\*.log"
```

---

## ? Checklist de Build

- [ ] WiX Toolset v3.11 instalado
- [ ] Visual Studio 2022 instalado
- [ ] .NET 8 SDK instalado
- [ ] Bundle.wxs presente
- [ ] Resources/License.rtf criado
- [ ] Packages/ com .NET e WebView2
- [ ] MSI da aplicação buildado
- [ ] Build sem erros
- [ ] AppComandasSetup.exe gerado (~100-120 MB)
- [ ] Teste de instalação OK
- [ ] Teste de desinstalação OK

---

## ?? Distribuição

### 1. Assinar Digitalmente (Recomendado)

```powershell
signtool sign /f cert.pfx /p senha /t http://timestamp.digicert.com /fd SHA256 AppComandasSetup.exe
```

### 2. Criar Hash

```powershell
Get-FileHash AppComandasSetup.exe -Algorithm SHA256
```

### 3. Distribuir

- ? Upload para servidor
- ? Compartilhar link de download
- ? Incluir hash SHA256 para verificação

---

## ?? Suporte

**Documentação Completa:** Ver arquivos `.md` na pasta do projeto

**Issues:** https://github.com/marciliorsilva/mhacesso-comandas-ui/issues

---

**? PROJETO FINALIZADO E PRONTO PARA BUILD!**

**Build:** `.\BuildBootstrapper.ps1`  
**Output:** `bin\Release\AppComandasSetup.exe`  
**Tamanho:** ~100-120 MB  
**Pronto para distribuição!** ???
