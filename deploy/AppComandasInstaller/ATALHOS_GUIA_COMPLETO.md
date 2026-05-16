# ?? Guia Completo - Atalhos no Instalador MSI

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [Visão Geral](#visão-geral)
2. [Como Funcionam os Atalhos](#como-funcionam-os-atalhos)
3. [Atalho no Menu Iniciar](#atalho-no-menu-iniciar)
4. [Atalho na Área de Trabalho](#atalho-na-área-de-trabalho)
5. [Configuração de Ícone](#configuração-de-ícone)
6. [Anatomia de um Shortcut](#anatomia-de-um-shortcut)
7. [Boas Práticas](#boas-práticas)
8. [Troubleshooting](#troubleshooting)

---

## ?? Visão Geral

### Atalhos Implementados

O instalador MH ACESSO cria **2 atalhos** automaticamente:

| Atalho | Localização | Sempre Criado? | Removível? |
|--------|-------------|----------------|------------|
| **Menu Iniciar** | `Menu Iniciar\MH ACESSO\` | ? Sim | ? Não |
| **Área de Trabalho** | `Desktop\` | ? Sim | ? Sim (Feature opcional) |

### Estrutura Visual

```
Instalação
    ?
Menu Iniciar
    ??? MH ACESSO/
        ??? MH ACESSO.lnk ? [INSTALLFOLDER]\projetoTelasMordenas.exe

Área de Trabalho
    ??? MH ACESSO.lnk ? [INSTALLFOLDER]\projetoTelasMordenas.exe
```

---

## ?? Como Funcionam os Atalhos

### Fluxo de Criação

```
1. Instalador executa
        ?
2. Cria pasta INSTALLFOLDER
   (C:\Program Files\MH ACESSO\)
        ?
3. Copia projetoTelasMordenas.exe
        ?
4. Cria pasta no Menu Iniciar
   (C:\ProgramData\Microsoft\Windows\Start Menu\Programs\MH ACESSO\)
        ?
5. Cria atalho Menu Iniciar
   (aponta para [INSTALLFOLDER]\projetoTelasMordenas.exe)
        ?
6. Cria atalho Desktop
   (C:\Users\Public\Desktop\MH ACESSO.lnk)
        ?
7. Registra no Windows Registry
   (HKCU\Software\MH ACESSO\...)
```

### Por que usar Registry como KeyPath?

Atalhos **NÃO podem ser KeyPath** diretamente no WiX.

**Problema:**
```xml
<!-- ? ERRADO - Atalho não pode ser KeyPath -->
<Shortcut Id="..." KeyPath="yes" />
```

**Solução:**
```xml
<!-- ? CORRETO - Usar RegistryValue como KeyPath -->
<Shortcut Id="..." />
<RegistryValue ... KeyPath="yes" />
```

**Por quê?**
- Windows Installer precisa de um **arquivo ou chave de registro** como KeyPath
- Atalhos (.lnk) são **arquivos especiais** que não podem ser KeyPath
- Registry é a solução padrão para atalhos

---

## ?? Atalho no Menu Iniciar

### Código Completo

```xml
<!-- ==========================================================================
     ATALHO - Menu Iniciar
     
     Localização: C:\ProgramData\Microsoft\Windows\Start Menu\Programs\MH ACESSO\
     Arquivo: MH ACESSO.lnk
     ========================================================================== -->
<Fragment>
  <DirectoryRef Id="ApplicationProgramsFolder">
    <Component Id="ApplicationShortcut" 
               Guid="D3E4F5A6-B7C8-4D9E-C1F2-0A3B4C5D6E7F">
      
      <!-- Atalho no Menu Iniciar -->
      <Shortcut Id="ApplicationStartMenuShortcut"
                Name="MH ACESSO"
                Description="Sistema de Controle de Comandas"
                Target="[INSTALLFOLDER]projetoTelasMordenas.exe"
                WorkingDirectory="INSTALLFOLDER"
                Icon="AppIcon"
                IconIndex="0" />
      
      <!-- Remove a pasta ao desinstalar -->
      <RemoveFolder Id="CleanUpShortCut" 
                    On="uninstall" />
      
      <!-- Entrada no registro (KeyPath do Component) -->
      <RegistryValue Root="HKCU" 
                     Key="Software\MH ACESSO\Sistema de Comandas" 
                     Name="installed" 
                     Type="integer" 
                     Value="1" 
                     KeyPath="yes" />
    </Component>
  </DirectoryRef>
</Fragment>
```

### Anatomia do Atalho Menu Iniciar

#### 1. DirectoryRef

```xml
<DirectoryRef Id="ApplicationProgramsFolder">
```

**O que é:** Referência ao diretório definido no Product.wxs

**Definição no Product.wxs:**
```xml
<Directory Id="ProgramMenuFolder">
  <Directory Id="ApplicationProgramsFolder" Name="MH ACESSO" />
</Directory>
```

**Resultado:**
```
C:\ProgramData\Microsoft\Windows\Start Menu\Programs\MH ACESSO\
```

#### 2. Component

```xml
<Component Id="ApplicationShortcut" 
           Guid="D3E4F5A6-B7C8-4D9E-C1F2-0A3B4C5D6E7F">
```

**Propriedades:**
- `Id`: Identificador único do componente
- `Guid`: GUID fixo (NUNCA mude!)

**Por que não tem `Win64="yes"`?**
- Atalhos são **neutros** em relação a arquitetura
- Funcionam tanto em 32 quanto 64-bit

#### 3. Shortcut

```xml
<Shortcut Id="ApplicationStartMenuShortcut"
          Name="MH ACESSO"
          Description="Sistema de Controle de Comandas"
          Target="[INSTALLFOLDER]projetoTelasMordenas.exe"
          WorkingDirectory="INSTALLFOLDER"
          Icon="AppIcon"
          IconIndex="0" />
```

**Propriedades:**

| Propriedade | Valor | Descrição |
|-------------|-------|-----------|
| **Id** | `ApplicationStartMenuShortcut` | ID único |
| **Name** | `MH ACESSO` | Nome do atalho (arquivo .lnk) |
| **Description** | `Sistema de Controle de Comandas` | Tooltip ao passar mouse |
| **Target** | `[INSTALLFOLDER]projetoTelasMordenas.exe` | Executável de destino |
| **WorkingDirectory** | `INSTALLFOLDER` | Pasta de trabalho inicial |
| **Icon** | `AppIcon` | ID do ícone (definido no Product.wxs) |
| **IconIndex** | `0` | Índice do ícone (0 = primeiro) |

**Variáveis WiX:**
- `[INSTALLFOLDER]` = `C:\Program Files\MH ACESSO\`
- `[ProgramMenuFolder]` = `C:\ProgramData\Microsoft\Windows\Start Menu\Programs\`

#### 4. RemoveFolder

```xml
<RemoveFolder Id="CleanUpShortCut" 
              On="uninstall" />
```

**O que faz:**
- Remove a pasta `ApplicationProgramsFolder` ao desinstalar
- Se não incluir, pasta fica vazia no Menu Iniciar

**Quando executar:**
- `On="uninstall"` = Apenas ao desinstalar
- `On="install"` = Ao instalar (usado para limpar antes)
- `On="both"` = Instalar e desinstalar

#### 5. RegistryValue (KeyPath)

```xml
<RegistryValue Root="HKCU" 
               Key="Software\MH ACESSO\Sistema de Comandas" 
               Name="installed" 
               Type="integer" 
               Value="1" 
               KeyPath="yes" />
```

**O que faz:**
- Cria entrada no registro Windows
- Serve como **KeyPath** do Component
- Windows Installer usa para detectar se Component está instalado

**Localização no Registry:**
```
HKEY_CURRENT_USER\
  ??? Software\
      ??? MH ACESSO\
          ??? Sistema de Comandas\
              ??? installed = 1 (DWORD)
```

**Por que HKCU (usuário) e não HKLM (máquina)?**
- Atalhos são por usuário
- HKLM requer permissões de admin para escrever

---

## ??? Atalho na Área de Trabalho

### Código Completo

```xml
<!-- ==========================================================================
     ATALHO - Área de Trabalho
     
     Localização: C:\Users\Public\Desktop\
     Arquivo: MH ACESSO.lnk
     ========================================================================== -->
<Fragment>
  <DirectoryRef Id="DesktopFolder">
    <Component Id="ApplicationShortcutDesktop" 
               Guid="E4F5A6B7-C8D9-4E0F-D2A3-1B4C5D6E7F8A">
      
      <!-- Atalho na Área de Trabalho -->
      <Shortcut Id="ApplicationDesktopShortcut"
                Name="MH ACESSO"
                Description="Sistema de Controle de Comandas"
                Target="[INSTALLFOLDER]projetoTelasMordenas.exe"
                WorkingDirectory="INSTALLFOLDER"
                Icon="AppIcon"
                IconIndex="0" />
      
      <!-- Entrada no registro (KeyPath do Component) -->
      <RegistryValue Root="HKCU" 
                     Key="Software\MH ACESSO\Sistema de Comandas" 
                     Name="desktopShortcut" 
                     Type="integer" 
                     Value="1" 
                     KeyPath="yes" />
    </Component>
  </DirectoryRef>
</Fragment>
```

### Diferenças do Menu Iniciar

| Aspecto | Menu Iniciar | Desktop |
|---------|--------------|---------|
| **DirectoryRef** | `ApplicationProgramsFolder` | `DesktopFolder` |
| **Pasta criada?** | ? Sim (`MH ACESSO\`) | ? Não (Desktop direto) |
| **RemoveFolder** | ? Necessário | ? Não necessário |
| **Registry Name** | `installed` | `desktopShortcut` |
| **Localização** | `Start Menu\Programs\MH ACESSO\` | `Desktop\` |

### Por que Desktop é Opcional?

No Product.wxs, Desktop está em **Feature separado**:

```xml
<!-- Feature opcional -->
<Feature Id="DesktopShortcutFeature"
         Title="Atalho na Área de Trabalho"
         Level="1"
         Description="Cria um atalho na área de trabalho...">
  <ComponentRef Id="ApplicationShortcutDesktop" />
</Feature>
```

**Vantagens:**
- Usuário pode **desmarcar** durante instalação
- Interface do instalador mostra opção
- Boas práticas: não poluir desktop sem permissão

---

## ?? Configuração de Ícone

### Definindo o Ícone no Product.wxs

```xml
<!-- Ícone da aplicação -->
<Icon Id="AppIcon" SourceFile="SourceFiles\Icons\app-icon.ico" />
<Property Id="ARPPRODUCTICON" Value="AppIcon" />
```

**O que faz:**
- Define ícone com ID "AppIcon"
- Associa ao Painel de Controle (`ARPPRODUCTICON`)
- Todos os atalhos usam este ícone

### Estrutura do Ícone

**Arquivo:** `SourceFiles\Icons\app-icon.ico`

**Formatos recomendados:**
- 16x16 pixels
- 32x32 pixels
- 48x48 pixels
- 256x256 pixels (Windows 7+)

**Como criar:**
1. Usar ícone existente do projeto:
   ```powershell
   Copy-Item ..\projetoTelasMordenas\ui\public\icon-comanda.ico `
             .\SourceFiles\Icons\app-icon.ico
   ```

2. Ou criar novo com ferramentas:
   - GIMP (grátis)
   - IconWorkshop (pago)
   - Online: https://www.favicon-generator.org/

### Usando Ícone nos Atalhos

```xml
<Shortcut Id="..."
          Icon="AppIcon"     ? ID definido no Product.wxs
          IconIndex="0" />   ? 0 = primeiro ícone do arquivo
```

**IconIndex:**
- Arquivos .ico podem ter múltiplos ícones
- `0` = primeiro (padrão)
- `1` = segundo
- etc.

---

## ?? Anatomia de um Shortcut

### Estrutura Completa

```xml
<Shortcut Id="MyShortcut"              <!-- ID único -->
          Name="Nome do Atalho"        <!-- Nome exibido -->
          Description="Tooltip"        <!-- Texto ao passar mouse -->
          Target="[...]"               <!-- Executável destino -->
          Arguments="--arg1 --arg2"    <!-- Argumentos opcionais -->
          WorkingDirectory="..."       <!-- Pasta de trabalho -->
          Icon="AppIcon"               <!-- ID do ícone -->
          IconIndex="0"                <!-- Índice do ícone -->
          Show="normal"                <!-- normal|minimized|maximized -->
          Hotkey="0"                   <!-- Tecla de atalho (0=nenhum) -->
          Advertise="no" />            <!-- Atalho advertised? -->
```

### Propriedades Importantes

#### Target

```xml
Target="[INSTALLFOLDER]projetoTelasMordenas.exe"
```

**Variáveis disponíveis:**
- `[INSTALLFOLDER]` = Pasta de instalação
- `[ProgramFilesFolder]` = C:\Program Files (x86)\
- `[ProgramFiles64Folder]` = C:\Program Files\
- `[SystemFolder]` = C:\Windows\System32\

#### Arguments

```xml
Arguments="--debug --log=verbose"
```

**Exemplos:**
```xml
<!-- Abrir em modo debug -->
Arguments="--debug"

<!-- Abrir arquivo específico -->
Arguments="[INSTALLFOLDER]config.xml"

<!-- Múltiplos argumentos -->
Arguments="/quiet /log:[INSTALLFOLDER]install.log"
```

#### WorkingDirectory

```xml
WorkingDirectory="INSTALLFOLDER"
```

**O que faz:**
- Define pasta inicial ao executar
- Importante para arquivos de configuração relativos

**Exemplo:**
```
Se WorkingDirectory = "INSTALLFOLDER"
E aplicação abre "config.json"
Então busca em: [INSTALLFOLDER]\config.json
```

#### Show

```xml
Show="normal"  <!-- Padrão: janela normal -->
```

**Opções:**
- `normal` = Janela normal
- `minimized` = Minimizado
- `maximized` = Maximizado

#### Advertise

```xml
Advertise="no"  <!-- Padrão: yes -->
```

**O que é Advertised Shortcut?**
- `yes` = Windows Installer gerencia (repara automaticamente)
- `no` = Atalho normal

**Recomendação:** Use `no` para simplificar

---

## ? Boas Práticas

### 1. Sempre use RegistryValue como KeyPath

**? ERRADO:**
```xml
<Shortcut Id="..." KeyPath="yes" />  <!-- Não funciona! -->
```

**? CORRETO:**
```xml
<Shortcut Id="..." />
<RegistryValue ... KeyPath="yes" />
```

### 2. Use RemoveFolder para pastas criadas

**? ERRADO:**
```xml
<DirectoryRef Id="ApplicationProgramsFolder">
  <Component ...>
    <Shortcut ... />
    <!-- Falta RemoveFolder! -->
  </Component>
</DirectoryRef>
```

**? CORRETO:**
```xml
<DirectoryRef Id="ApplicationProgramsFolder">
  <Component ...>
    <Shortcut ... />
    <RemoveFolder Id="..." On="uninstall" />
  </Component>
</DirectoryRef>
```

### 3. Desktop como Feature Opcional

**? RECOMENDADO:**
```xml
<!-- Feature separado para Desktop -->
<Feature Id="DesktopShortcutFeature" Level="1">
  <ComponentRef Id="ApplicationShortcutDesktop" />
</Feature>
```

**Vantagens:**
- Usuário decide
- Não polui desktop
- Boas práticas de instaladores

### 4. Use Descrições Claras

**? RUIM:**
```xml
<Shortcut Name="App" Description="App" />
```

**? BOM:**
```xml
<Shortcut Name="MH ACESSO" 
          Description="Sistema de Controle de Comandas - Clique para abrir" />
```

### 5. GUID Único para Cada Component

```xml
<!-- Menu Iniciar -->
<Component Id="ApplicationShortcut" 
           Guid="D3E4F5A6-B7C8-4D9E-C1F2-0A3B4C5D6E7F">

<!-- Desktop -->
<Component Id="ApplicationShortcutDesktop" 
           Guid="E4F5A6B7-C8D9-4E0F-D2A3-1B4C5D6E7F8A">  <!-- GUID diferente! -->
```

---

## ?? Troubleshooting

### Problema 1: Atalho não aparece

**Causa:** Component não está incluído no Feature

**Solução:**
```xml
<Feature Id="ProductFeature" ...>
  <ComponentRef Id="ApplicationShortcut" />        <!-- Menu Iniciar -->
  <ComponentRef Id="ApplicationShortcutDesktop" /> <!-- Desktop -->
</Feature>
```

### Problema 2: Atalho aponta para lugar errado

**Causa:** Target incorreto

**Verificar:**
```xml
<!-- Correto -->
<Shortcut Target="[INSTALLFOLDER]projetoTelasMordenas.exe" />

<!-- Incorreto (caminho hardcoded) -->
<Shortcut Target="C:\Program Files\MH ACESSO\..." />  ?
```

### Problema 3: Ícone não aparece

**Causa 1:** Arquivo .ico não existe

**Solução:**
```powershell
# Verificar se existe
Test-Path SourceFiles\Icons\app-icon.ico

# Copiar do projeto
Copy-Item ..\projetoTelasMordenas\ui\public\icon-comanda.ico `
          .\SourceFiles\Icons\app-icon.ico
```

**Causa 2:** Icon Id incorreto

**Solução:**
```xml
<!-- Product.wxs -->
<Icon Id="AppIcon" SourceFile="..." />

<!-- AppComponents.wxs -->
<Shortcut Icon="AppIcon" />  <!-- Mesmo ID! -->
```

### Problema 4: Pasta não é removida ao desinstalar

**Causa:** Falta `RemoveFolder`

**Solução:**
```xml
<DirectoryRef Id="ApplicationProgramsFolder">
  <Component ...>
    <Shortcut ... />
    <RemoveFolder Id="CleanUp" On="uninstall" />  <!-- Adicionar isto -->
  </Component>
</DirectoryRef>
```

### Problema 5: Erro ICE38 Component installs to user profile

**Causa:** Atalho em pasta de usuário sem Registry KeyPath

**Solução:** Já implementado corretamente!
```xml
<RegistryValue Root="HKCU" ... KeyPath="yes" />
```

---

## ?? Checklist de Validação

### Antes de Buildar

- [ ] Icon definido no Product.wxs
- [ ] Arquivo app-icon.ico existe
- [ ] Component Menu Iniciar tem GUID único
- [ ] Component Desktop tem GUID único (diferente)
- [ ] Ambos têm RegistryValue como KeyPath
- [ ] Menu Iniciar tem RemoveFolder
- [ ] Desktop está em Feature opcional
- [ ] Target aponta para executável correto
- [ ] WorkingDirectory definido

### Depois de Instalar

- [ ] Atalho aparece no Menu Iniciar
- [ ] Atalho aparece no Desktop
- [ ] Ícone correto exibido
- [ ] Clicar no atalho abre aplicação
- [ ] WorkingDirectory correto
- [ ] Tooltip exibe descrição

### Depois de Desinstalar

- [ ] Atalho Menu Iniciar removido
- [ ] Pasta Menu Iniciar removida
- [ ] Atalho Desktop removido
- [ ] Entradas de registro removidas

---

## ?? Referências

- [WiX Shortcut Element](https://wixtoolset.org/documentation/manual/v3/xsd/wix/shortcut.html)
- [WiX RemoveFolder Element](https://wixtoolset.org/documentation/manual/v3/xsd/wix/removefolder.html)
- [Windows Installer Best Practices](https://docs.microsoft.com/windows/win32/msi/installer-best-practices)

---

## ?? Resumo

### Estrutura dos Atalhos

```
AppComponents.wxs
?
??? Menu Iniciar
?   ??? DirectoryRef: ApplicationProgramsFolder
?   ??? Component: ApplicationShortcut
?   ??? Shortcut: ApplicationStartMenuShortcut
?   ??? RemoveFolder: CleanUpShortCut
?   ??? RegistryValue: (KeyPath)
?
??? Desktop
    ??? DirectoryRef: DesktopFolder
    ??? Component: ApplicationShortcutDesktop
    ??? Shortcut: ApplicationDesktopShortcut
    ??? RegistryValue: (KeyPath)
```

### Propriedades Essenciais

| Propriedade | Menu Iniciar | Desktop |
|-------------|--------------|---------|
| **Id** | `ApplicationShortcut` | `ApplicationShortcutDesktop` |
| **Guid** | `D3E4F5A6-...` | `E4F5A6B7-...` |
| **Name** | `MH ACESSO` | `MH ACESSO` |
| **Target** | `[INSTALLFOLDER]projetoTelasMordenas.exe` | Mesmo |
| **Icon** | `AppIcon` | `AppIcon` |
| **RemoveFolder** | ? Sim | ? Não |
| **KeyPath** | RegistryValue | RegistryValue |

---

**? ATALHOS IMPLEMENTADOS E DOCUMENTADOS!**

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
