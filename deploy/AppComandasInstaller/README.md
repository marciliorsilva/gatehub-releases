# ?? MH ACESSO - Instalador MSI

Sistema de instalação profissional para MH ACESSO - Sistema de Comandas

## ? Status do Projeto

**Status:** ? Finalizado e pronto para build  
**Plataforma:** Windows x64  
**Framework:** .NET 8  
**Instalador:** WiX Toolset v3.11  

---

## ?? Build Rápido

### Método 1: Script Automatizado (Recomendado)

```powershell
# Build completo Release
.\BuildInstaller.ps1

# Build Debug
.\BuildInstaller.ps1 -Configuration Debug
```

### Método 2: MSBuild

```powershell
msbuild AppComandasInstaller.wixproj /p:Configuration=Release /p:Platform=x64
```

### Método 3: Visual Studio

```
1. Abrir AppComandasInstaller.wixproj
2. Configuration: Release | Platform: x64
3. Build ? Build Solution (Ctrl + Shift + B)
```

---

## ?? Estrutura do Projeto

```
AppComandasInstaller/
?
??? Product.wxs                    ? Configuração principal
??? AppComponents.wxs              ? Componentes (arquivos, atalhos, registro)
??? AppComandasInstaller.wixproj  ? Projeto MSBuild
?
??? BuildInstaller.ps1             ? Build automatizado
?
??? Scripts/
?   ??? CopyFilesToInstaller.ps1
?   ??? CreateVisualResources.ps1
?   ??? ValidateComponents.ps1
?   ??? TestShortcuts.ps1
?   ??? TestRegistry.ps1
?   ??? GenerateGuids.ps1
?
??? SourceFiles/                   ? Arquivos para instalação
?   ??? App/                      ? Executável + DLLs
?   ??? Icons/                    ? Ícones (app-icon.ico, banner.bmp, dialog.bmp)
?   ??? License/                  ? License.rtf
?
??? bin/x64/Release/              ? MSI final
    ??? MH ACESSO - Sistema de Comandas.msi
```

---

## ?? Funcionalidades

### Instalador

- ? Interface WixUI_InstallDir (escolha de diretório)
- ? Atalhos (Menu Iniciar + Desktop opcional)
- ? Ícone personalizado
- ? Registro do Windows (versão, caminhos, configurações)
- ? Upgrade automático (remove versões antigas)
- ? Desinstalação completa
- ? Suporte x64 nativo

### Componentes Instalados

- ? projetoTelasMordenas.exe (executável principal)
- ? Microsoft.Web.WebView2.*.dll (WebView2)
- ? appsettings.json (configuração)
- ? Frontend React (ui/dist/)
- ? Registro do Windows (22 valores)

---

## ?? Caminho do MSI

### Release (Distribuição)

```
AppComandasInstaller\bin\x64\Release\MH ACESSO - Sistema de Comandas.msi
```

### Debug (Testes)

```
AppComandasInstaller\bin\x64\Debug\MH ACESSO - Sistema de Comandas.msi
```

---

## ?? Pré-requisitos

### Para Build

1. **WiX Toolset v3.11+**
   - Download: https://wixtoolset.org/releases/
   - Instalar e reiniciar Visual Studio

2. **Visual Studio 2022**
   - Workload: .NET desktop development

3. **.NET 8 SDK**
   - Download: https://dotnet.microsoft.com/download/dotnet/8.0

### Verificar Instalação

```powershell
# Verificar WiX
where candle
where light

# Verificar .NET
dotnet --version
```

---

## ?? Documentação

| Documento | Descrição |
|-----------|-----------|
| **BUILD_GUIA_COMPLETO.md** | Guia completo de build (MSBuild, Visual Studio, troubleshooting) |
| **BUILD_RESUMO.md** | Resumo executivo do build |
| **PRODUCT_WXS_EXPLICACAO.md** | Explicação detalhada do Product.wxs |
| **GUIDS_BOAS_PRATICAS.md** | Guia de GUIDs e componentes |
| **COMPONENTS_RESUMO.md** | Resumo dos componentes configurados |
| **ATALHOS_GUIA_COMPLETO.md** | Guia de atalhos (Menu Iniciar + Desktop) |
| **UI_INSTALLDIR_GUIA_COMPLETO.md** | Guia da interface (WixUI_InstallDir) |
| **REGISTRO_WINDOWS_GUIA_COMPLETO.md** | Guia do registro do Windows |

---

## ?? Troubleshooting

### Erro: "WiX Toolset not installed"

**Solução:**
```
1. Baixar: https://wixtoolset.org/releases/
2. Instalar WiX v3.11.2
3. Reiniciar Visual Studio
4. Verificar: where candle
```

### Erro: "File not found: projetoTelasMordenas.exe"

**Solução:**
```powershell
.\BuildInstaller.ps1
# Ou manualmente:
cd ..\projetoTelasMordenas
dotnet publish -c Release -r win-x64 --self-contained true
cd ..\AppComandasInstaller
.\Scripts\CopyFilesToInstaller.ps1
```

### Erro: "License.rtf not found"

**Solução:**
```powershell
.\Scripts\CreateVisualResources.ps1
```

---

## ? Checklist de Build

- [ ] WiX Toolset instalado
- [ ] .NET 8 SDK instalado
- [ ] Aplicação buildada (`dotnet publish`)
- [ ] Arquivos copiados (`CopyFilesToInstaller.ps1`)
- [ ] Recursos criados (`CreateVisualResources.ps1`)
- [ ] License.rtf existe
- [ ] app-icon.ico existe
- [ ] Build executado (`BuildInstaller.ps1`)
- [ ] MSI gerado sem erros
- [ ] Instalação testada

---

## ?? Scripts Disponíveis

| Script | Função |
|--------|--------|
| **BuildInstaller.ps1** | Build completo automatizado |
| **CopyFilesToInstaller.ps1** | Copia arquivos da aplicação |
| **CreateVisualResources.ps1** | Cria recursos visuais (ícone, license) |
| **ValidateComponents.ps1** | Valida componentes WiX |
| **TestShortcuts.ps1** | Testa atalhos pós-instalação |
| **TestRegistry.ps1** | Testa registro pós-instalação |
| **GenerateGuids.ps1** | Gera GUIDs únicos |

---

## ?? Uso do Instalador

### Instalação

```
1. Executar: MH ACESSO - Sistema de Comandas.msi
2. Aceitar termos de licença
3. Escolher diretório de instalação (ou usar padrão)
4. Instalar
5. Finalizar
```

### Atalhos Criados

- **Menu Iniciar:** `Menu Iniciar\MH ACESSO\MH ACESSO`
- **Desktop:** `Desktop\MH ACESSO` (opcional)

### Registro Criado

```
HKLM\Software\MH ACESSO\Sistema de Comandas\
  - Version, InstallPath, InstallDate
  - ProductCode, UpgradeCode
  - ExecutablePath, FrontendPath, ConfigPath
  - Settings\ (porta, logs, etc.)

HKCU\Software\MH ACESSO\Sistema de Comandas\
  - UserPreferences\ (tema, idioma, etc.)
```

---

## ?? Upgrade/Desinstalação

### Upgrade

```
Instalar nova versão sobre a antiga:
1. Executar novo MSI
2. Instalador detecta versão antiga automaticamente
3. Remove versão antiga
4. Instala nova versão
```

### Desinstalação

```
Painel de Controle ? Programas ? Desinstalar:
1. Selecionar "MH ACESSO - Sistema de Comandas"
2. Desinstalar
3. Confirmar
```

**Ou via linha de comando:**
```powershell
msiexec /x "MH ACESSO - Sistema de Comandas.msi"
```

---

## ?? Comandos Úteis

### Build Completo One-Liner

```powershell
cd AppComandasInstaller ; .\BuildInstaller.ps1
```

### Build + Instalar

```powershell
.\BuildInstaller.ps1 ; Start-Process "bin\x64\Release\MH ACESSO - Sistema de Comandas.msi"
```

### Rebuild (Limpar + Build)

```powershell
msbuild AppComandasInstaller.wixproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

---

## ?? Suporte

**Documentação Completa:** Ver pasta `Docs/`  
**Troubleshooting:** Ver `BUILD_GUIA_COMPLETO.md`  
**GitHub:** https://github.com/marciliorsilva/mhacesso-comandas-ui  

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0  
**Status:** ? Finalizado
