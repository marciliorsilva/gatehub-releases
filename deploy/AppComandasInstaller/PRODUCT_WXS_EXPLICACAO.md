# ?? Explicação Detalhada - Product.wxs

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [Visão Geral](#visão-geral)
2. [Estrutura do Arquivo](#estrutura-do-arquivo)
3. [Seções Detalhadas](#seções-detalhadas)
4. [GUIDs e Componentes](#guids-e-componentes)
5. [Propriedades Importantes](#propriedades-importantes)
6. [Próximos Passos](#próximos-passos)

---

## ?? Visão Geral

O arquivo `Product.wxs` é o **coração do instalador MSI**. Ele define:

- **O que** será instalado (arquivos, atalhos, registros)
- **Onde** será instalado (pastas, menu iniciar, desktop)
- **Como** será instalado (interface, condições, comportamento)

### Estrutura Hierárquica

```
Product.wxs
??? Product              # Informações do produto
?   ??? Package          # Configurações do MSI
?   ??? MajorUpgrade     # Comportamento de atualização
?   ??? MediaTemplate    # Empacotamento
?   ??? Properties       # Configurações variadas
?   ??? Conditions       # Requisitos de sistema
?   ??? Features         # Componentes instaláveis
?   ??? UI               # Interface do instalador
?
??? Fragments            # Blocos reutilizáveis
    ??? Directory        # Estrutura de pastas
    ??? ComponentGroups  # Grupos de arquivos
    ??? Components       # Arquivos individuais
```

---

## ?? Estrutura do Arquivo

### 1. Cabeçalho XML

```xml
<?xml version="1.0" encoding="UTF-8"?>
<Wix xmlns="http://schemas.microsoft.com/wix/2006/wi"
     xmlns:util="http://schemas.microsoft.com/wix/UtilExtension">
```

**Explicação:**
- `xmlns`: Namespace padrão do WiX
- `xmlns:util`: Extensão com utilitários extras (pesquisas de registro, etc.)

---

### 2. Elemento `<Product>`

```xml
<Product Id="*" 
         Name="MH ACESSO - Sistema de Comandas" 
         Language="1046" 
         Version="1.0.0.0" 
         Manufacturer="MH ACESSO" 
         UpgradeCode="4ec0f7a9-6822-44a1-b26e-c8c398298369">
```

#### Propriedades do Product

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **Id** | `*` | GUID gerado automaticamente a cada build (permite upgrades) |
| **Name** | `MH ACESSO - Sistema de Comandas` | Nome que aparece no instalador e Painel de Controle |
| **Language** | `1046` | Português do Brasil (1033 = Inglês) |
| **Version** | `1.0.0.0` | Versão do produto (Major.Minor.Build.Revision) |
| **Manufacturer** | `MH ACESSO` | Nome da empresa/desenvolvedor |
| **UpgradeCode** | `4ec0f7a9-...` | GUID **FIXO** - identifica o produto entre versões |

**?? IMPORTANTE:**
- `UpgradeCode` **NUNCA DEVE MUDAR** entre versões
- Ele permite ao Windows Installer identificar que é uma atualização do mesmo produto
- Se mudar, será tratado como produto diferente

---

### 3. Elemento `<Package>`

```xml
<Package InstallerVersion="500" 
         Compressed="yes" 
         InstallScope="perMachine"
         Platform="x64"
         Description="Sistema de Controle de Comandas"
         Comments="Instalador profissional para MH ACESSO - v1.0.0"
         Manufacturer="MH ACESSO"
         Keywords="Comandas, Controle, Sistema, MH ACESSO" />
```

#### Propriedades do Package

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **InstallerVersion** | `500` | Windows Installer 5.0 (Windows 7+) |
| **Compressed** | `yes` | Todos os arquivos dentro do MSI (não cria .cab separado) |
| **InstallScope** | `perMachine` | Instalação para todos os usuários (requer admin) |
| **Platform** | `x64` | Apenas sistemas 64-bit |
| **Description** | ... | Descrição nas propriedades do arquivo MSI |
| **Comments** | ... | Comentários visíveis nas propriedades |
| **Manufacturer** | ... | Fabricante do instalador |
| **Keywords** | ... | Palavras-chave para pesquisa |

**Alternativas para InstallScope:**
- `perMachine`: Instalação global (C:\Program Files) - **requer admin**
- `perUser`: Instalação por usuário (C:\Users\...\AppData) - não requer admin

---

### 4. Elemento `<MajorUpgrade>`

```xml
<MajorUpgrade 
  DowngradeErrorMessage="Uma versão mais recente do MH ACESSO já está instalada..." 
  AllowSameVersionUpgrades="yes"
  Schedule="afterInstallInitialize" />
```

#### Como Funciona o MajorUpgrade

```
Instalador detecta versão antiga
         ?
  UpgradeCode é o mesmo?
         ?
    Sim: É atualização
         ?
  Remove versão antiga
         ?
  Instala versão nova
         ?
  Preserva dados do usuário
```

#### Propriedades

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **DowngradeErrorMessage** | ... | Mensagem se tentar instalar versão mais antiga |
| **AllowSameVersionUpgrades** | `yes` | Permite reinstalar mesma versão |
| **Schedule** | `afterInstallInitialize` | Quando remover versão antiga (antes de instalar nova) |

**Alternativas para Schedule:**
- `afterInstallInitialize`: Remove antiga **antes** de instalar nova (recomendado)
- `afterInstallFinalize`: Remove antiga **depois** de instalar nova

---

### 5. Elemento `<MediaTemplate>`

```xml
<MediaTemplate EmbedCab="yes" 
               CompressionLevel="high"
               MaximumUncompressedMediaSize="2" />
```

#### Propriedades

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **EmbedCab** | `yes` | Arquivos dentro do MSI (não cria .cab externo) |
| **CompressionLevel** | `high` | Compressão máxima (gera MSI menor) |
| **MaximumUncompressedMediaSize** | `2` | Máximo 2 MB por arquivo não comprimido |

**Resultado:**
- MSI único autocontido (fácil de distribuir)
- Tamanho reduzido (boa para download)
- Instalação mais rápida

---

### 6. Ícone e Propriedades do Painel de Controle

```xml
<Icon Id="AppIcon" SourceFile="SourceFiles\Icons\app-icon.ico" />
<Property Id="ARPPRODUCTICON" Value="AppIcon" />

<Property Id="ARPHELPLINK" Value="https://github.com/..." />
<Property Id="ARPURLINFOABOUT" Value="https://github.com/..." />
<Property Id="ARPNOREPAIR" Value="yes" Secure="yes" />
<Property Id="ARPNOMODIFY" Value="yes" Secure="yes" />
```

#### Propriedades ARP (Add/Remove Programs)

| Propriedade | Descrição | Valor no Exemplo |
|-------------|-----------|------------------|
| **ARPPRODUCTICON** | Ícone no Painel de Controle | AppIcon (icon-comanda.ico) |
| **ARPHELPLINK** | Link "Ajuda" | GitHub repository |
| **ARPURLINFOABOUT** | Link "Sobre" | GitHub repository |
| **ARPNOREPAIR** | Oculta botão "Reparar" | yes |
| **ARPNOMODIFY** | Oculta botão "Modificar" | yes |
| **ARPCOMMENTS** | Comentários | Descrição do sistema |
| **ARPSIZE** | Tamanho em KB | Calculado automaticamente |

**Onde aparecem:**

```
Painel de Controle ? Programas ? Programas e Recursos
??? Nome: MH ACESSO - Sistema de Comandas
??? Editor: MH ACESSO
??? Versão: 1.0.0.0
??? Ícone: [icon-comanda.ico]
??? Botões: [Desinstalar] (sem Reparar/Modificar)
```

---

### 7. Condições de Instalação

```xml
<Condition Message="Este aplicativo requer Windows 10 ou superior (64-bit).">
  <![CDATA[Installed OR (VersionNT >= 603 AND VersionNT64)]]>
</Condition>
```

#### Como Funciona

```
Instalador inicia
    ?
Verifica condições
    ?
Windows 10+ 64-bit?
    ?
Não: Exibe mensagem de erro
    ?
Sim: Continua instalação
```

#### Propriedades do Sistema

| Propriedade | Descrição | Valores |
|-------------|-----------|---------|
| **Installed** | Produto já instalado? | true/false |
| **VersionNT** | Versão do Windows | 603 = Win10, 602 = Win8.1 |
| **VersionNT64** | Sistema 64-bit? | true/false |
| **MsiNTProductType** | Tipo de Windows | 1 = Workstation, 2/3 = Server |

**Código de Versões do Windows:**
- 600: Windows Vista / Server 2008
- 601: Windows 7 / Server 2008 R2
- 602: Windows 8 / Server 2012
- 603: Windows 8.1 / Server 2012 R2
- **1000+: Windows 10/11**

---

### 8. Features (Componentes Instaláveis)

```xml
<Feature Id="ProductFeature" 
         Title="MH ACESSO - Sistema Completo" 
         Level="1" 
         Description="..."
         Display="expand"
         ConfigurableDirectory="INSTALLFOLDER">
  
  <ComponentGroupRef Id="AppExecutable" />
  <ComponentGroupRef Id="AppDependencies" />
  <ComponentGroupRef Id="AppConfiguration" />
  <ComponentGroupRef Id="FrontendFiles" />
  
  <ComponentRef Id="ApplicationShortcut" />
  <ComponentRef Id="ApplicationShortcutDesktop" />
</Feature>
```

#### O que é um Feature?

Um **Feature** é um **conjunto de componentes** que pode ser:
- Instalado ou não
- Instalado parcialmente
- Instalado sob demanda

#### Propriedades

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **Id** | `ProductFeature` | Identificador único |
| **Title** | `MH ACESSO - Sistema Completo` | Nome exibido no instalador |
| **Level** | `1` | Nível de instalação (1 = sempre) |
| **Description** | ... | Descrição detalhada |
| **Display** | `expand` | Mostra sub-features expandido |
| **ConfigurableDirectory** | `INSTALLFOLDER` | Permite escolher pasta |

#### Níveis (Level)

| Level | Comportamento |
|-------|---------------|
| **1** | Sempre instalado (padrão) |
| **2+** | Instalado se selecionado |
| **0** | Nunca instalado (oculto) |

---

### 9. Interface do Usuário (UI)

```xml
<UIRef Id="WixUI_InstallDir" />
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />

<WixVariable Id="WixUILicenseRtf" Value="SourceFiles\License\License.rtf" />
<WixVariable Id="WixUIBannerBmp" Value="SourceFiles\Icons\banner.bmp" />
<WixVariable Id="WixUIDialogBmp" Value="SourceFiles\Icons\dialog.bmp" />
```

#### Tipos de UI do WiX

| UI | Descrição | Telas |
|----|-----------|-------|
| **WixUI_InstallDir** | Escolha de pasta + licença | 5-6 telas |
| **WixUI_Minimal** | Apenas licença | 2 telas |
| **WixUI_Mondo** | Instalação customizada completa | 7-8 telas |
| **WixUI_FeatureTree** | Escolha de features | 6-7 telas |

**WixUI_InstallDir** (Recomendado):
```
1. Bem-vindo
2. Licença (License.rtf)
3. Escolha de Pasta (INSTALLFOLDER)
4. Confirmação
5. Progresso
6. Conclusão
```

#### Customização Visual

| Arquivo | Tamanho | Descrição |
|---------|---------|-----------|
| **banner.bmp** | 493x58 px | Banner superior |
| **dialog.bmp** | 493x312 px | Imagem lateral |
| **License.rtf** | N/A | Contrato de licença |

---

### 10. Estrutura de Diretórios

```xml
<Fragment>
  <Directory Id="TARGETDIR" Name="SourceDir">
    <Directory Id="ProgramFiles64Folder">
      <Directory Id="INSTALLFOLDER" Name="MH ACESSO">
        <Directory Id="UIFolder" Name="ui">
          <Directory Id="UIDistFolder" Name="dist">
            <Directory Id="UIAssetsFolder" Name="assets" />
          </Directory>
        </Directory>
      </Directory>
    </Directory>
    <Directory Id="ProgramMenuFolder">
      <Directory Id="ApplicationProgramsFolder" Name="MH ACESSO" />
    </Directory>
    <Directory Id="DesktopFolder" Name="Desktop" />
  </Directory>
</Fragment>
```

#### Como Funciona

**Estrutura lógica:**
```
TARGETDIR (Raiz)
??? ProgramFiles64Folder (C:\Program Files\)
?   ??? INSTALLFOLDER (C:\Program Files\MH ACESSO\)
?       ??? UIFolder (C:\Program Files\MH ACESSO\ui\)
?           ??? UIDistFolder (C:\Program Files\MH ACESSO\ui\dist\)
?               ??? UIAssetsFolder (C:\Program Files\MH ACESSO\ui\dist\assets\)
?
??? ProgramMenuFolder (Menu Iniciar)
?   ??? ApplicationProgramsFolder (Menu Iniciar\MH ACESSO\)
?
??? DesktopFolder (Área de Trabalho)
```

#### IDs de Diretórios Padrão do Windows

| ID | Localização | Exemplo |
|----|-------------|---------|
| **ProgramFiles64Folder** | Program Files (64-bit) | C:\Program Files\ |
| **ProgramFilesFolder** | Program Files (32-bit) | C:\Program Files (x86)\ |
| **CommonFiles64Folder** | Common Files | C:\Program Files\Common Files\ |
| **SystemFolder** | System32 | C:\Windows\System32\ |
| **WindowsFolder** | Windows | C:\Windows\ |
| **ProgramMenuFolder** | Menu Iniciar | C:\ProgramData\Microsoft\Windows\Start Menu\Programs\ |
| **DesktopFolder** | Desktop | C:\Users\Public\Desktop\ |
| **AppDataFolder** | AppData Roaming | C:\Users\{user}\AppData\Roaming\ |
| **LocalAppDataFolder** | AppData Local | C:\Users\{user}\AppData\Local\ |

---

### 11. ComponentGroups (Grupos de Componentes)

```xml
<Fragment>
  <ComponentGroup Id="AppExecutable" Directory="INSTALLFOLDER">
    <Component Id="MainExecutable" Guid="..." Win64="yes">
      <File Id="MainExeFile" 
            Source="SourceFiles\App\projetoTelasMordenas.exe" 
            KeyPath="yes" 
            Checksum="yes"
            Vital="yes">
        <Shortcut Id="MainExeShortcut" ... />
      </File>
    </Component>
  </ComponentGroup>
</Fragment>
```

#### O que é um Component?

Um **Component** é a **menor unidade instalável**. Pode conter:
- 1 ou mais arquivos
- Chaves de registro
- Atalhos
- Permissões
- Etc.

#### Regras Importantes

**Regra de Ouro:**
> **Um Component = Um KeyPath**

**KeyPath:**
- Define o arquivo/registro principal do componente
- Usado para detectar se o componente está instalado
- Se KeyPath existir, componente está instalado

#### Propriedades do Component

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **Id** | `MainExecutable` | Identificador único |
| **Guid** | `A1B2C3D4-...` | GUID único do componente |
| **Directory** | `INSTALLFOLDER` | Onde será instalado |
| **Win64** | `yes` | Componente 64-bit |

**?? IMPORTANTE:**
- Cada Component **DEVE ter GUID único**
- GUIDs **DEVEM ser fixos** (não usar "*")
- Isso permite ao Windows Installer rastrear componentes entre versões

#### Propriedades do File

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **Id** | `MainExeFile` | Identificador único |
| **Source** | `SourceFiles\App\...` | Arquivo de origem |
| **Name** | `projetoTelasMordenas.exe` | Nome no destino (opcional) |
| **KeyPath** | `yes` | Este arquivo é o KeyPath do componente |
| **Checksum** | `yes` | Validar integridade do arquivo |
| **Vital** | `yes` | Instalação falha se arquivo falhar |

---

### 12. Atalhos (Shortcuts)

```xml
<Shortcut Id="ApplicationStartMenuShortcut"
          Name="MH ACESSO"
          Description="Sistema de Controle de Comandas"
          Target="[INSTALLFOLDER]projetoTelasMordenas.exe"
          WorkingDirectory="INSTALLFOLDER"
          Icon="AppIcon"
          IconIndex="0" />
```

#### Propriedades

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **Id** | `ApplicationStartMenuShortcut` | Identificador único |
| **Name** | `MH ACESSO` | Nome do atalho |
| **Description** | ... | Tooltip ao passar mouse |
| **Target** | `[INSTALLFOLDER]...` | Arquivo executável |
| **WorkingDirectory** | `INSTALLFOLDER` | Pasta de trabalho |
| **Icon** | `AppIcon` | Ícone do atalho |
| **IconIndex** | `0` | Índice do ícone (0 = primeiro) |

#### Tipos de Atalhos

**1. Atalho dentro de um File:**
```xml
<File Id="MainExeFile" ...>
  <Shortcut Id="..." Directory="ApplicationProgramsFolder" ... />
</File>
```
- Atalho aponta para o arquivo pai
- Target é automático

**2. Atalho em um Component separado:**
```xml
<Component Id="ApplicationShortcut" Directory="ApplicationProgramsFolder" ...>
  <Shortcut Id="..." Target="[INSTALLFOLDER]app.exe" ... />
  <RegistryValue ... KeyPath="yes" />
  <RemoveFolder ... />
</Component>
```
- Mais flexível
- **REQUER** KeyPath (geralmente RegistryValue)
- **REQUER** RemoveFolder para limpar pasta

---

## ?? GUIDs e Componentes

### O que é um GUID?

**GUID** = Globally Unique Identifier

- Identificador único de 128-bit
- Formato: `{XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX}`
- Probabilidade de colisão: ~0%

### Quando usar `*` vs GUID fixo?

| Elemento | GUID | Por quê? |
|----------|------|----------|
| **Product.Id** | `*` | Muda a cada build (permite upgrades) |
| **Product.UpgradeCode** | **FIXO** | Identifica produto entre versões |
| **Component.Guid** | **FIXO** | Rastreia componentes entre versões |
| **Feature.Id** | N/A | IDs de texto, não GUIDs |

### Gerando GUIDs

**PowerShell:**
```powershell
[guid]::NewGuid().ToString().ToUpper()
```

**Online:**
```
https://www.guidgenerator.com/
```

**Visual Studio:**
```
Tools ? Create GUID ? Registry Format
```

---

## ?? Propriedades Importantes

### Propriedades do Windows Installer

| Propriedade | Descrição | Exemplo |
|-------------|-----------|---------|
| **ProductName** | Nome do produto | MH ACESSO |
| **ProductCode** | GUID do produto | {GUID gerado} |
| **ProductVersion** | Versão | 1.0.0.0 |
| **Manufacturer** | Fabricante | MH ACESSO |
| **UpgradeCode** | GUID fixo | 4ec0f7a9-... |
| **TARGETDIR** | Raiz do sistema | C:\ |
| **INSTALLFOLDER** | Pasta de instalação | C:\Program Files\MH ACESSO |
| **ProgramFilesFolder** | Program Files | C:\Program Files (x86)\ |
| **ProgramFiles64Folder** | Program Files 64 | C:\Program Files\ |

### Propriedades Customizáveis

Você pode criar propriedades customizadas:

```xml
<Property Id="MINHA_PROPRIEDADE" Value="Meu Valor" />
```

Usar em qualquer lugar:
```xml
<Directory Id="..." Name="[MINHA_PROPRIEDADE]" />
```

---

## ?? Próximos Passos

### 1. Preparar Arquivos

```powershell
# Build da aplicação
cd projetoTelasMordenas
dotnet publish -c Release -r win-x64 --self-contained true

# Copiar para Installer
cd ..\AppComandasInstaller
.\Scripts\CopyFilesToInstaller.ps1
```

### 2. Criar Recursos Visuais

```powershell
# Copiar ícone
Copy-Item ..\projetoTelasMordenas\ui\public\icon-comanda.ico .\SourceFiles\Icons\app-icon.ico

# Criar banner.bmp (493x58 px)
# Criar dialog.bmp (493x312 px)
# Criar License.rtf
```

### 3. Atualizar GUIDs

**Substituir placeholders no Product.wxs:**
```xml
<!-- ANTES -->
<Component Id="..." Guid="A1B2C3D4-E5F6-4789-ABCD-123456789ABC">

<!-- DEPOIS (gerar novo GUID) -->
<Component Id="..." Guid="{12345678-90AB-CDEF-1234-567890ABCDEF}">
```

### 4. Build do Instalador

```powershell
msbuild AppComandasInstaller.wixproj /p:Configuration=Release
```

### 5. Testar

```powershell
# Executar MSI gerado
.\bin\Release\MH ACESSO - Sistema de Comandas.msi
```

---

## ?? Referências

- [WiX Toolset v3 Docs](https://wixtoolset.org/documentation/manual/v3/)
- [WiX Tutorial](https://www.firegiant.com/wix/tutorial/)
- [Windows Installer](https://docs.microsoft.com/windows/win32/msi/windows-installer-portal)

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
