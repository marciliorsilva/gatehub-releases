# ?? Guia Completo - Interface do Instalador (WixUI_InstallDir)

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [Visão Geral](#visão-geral)
2. [WixUI_InstallDir Explicado](#wixui_installdir-explicado)
3. [Configuração no Product.wxs](#configuração-no-productwxs)
4. [Propriedade WIXUI_INSTALLDIR](#propriedade-wixui_installdir)
5. [Fluxo de Telas](#fluxo-de-telas)
6. [Customização Visual](#customização-visual)
7. [Customização Avançada](#customização-avançada)
8. [Boas Práticas](#boas-práticas)

---

## ?? Visão Geral

### Interface Configurada

O instalador MH ACESSO usa **WixUI_InstallDir**, que fornece:

? **Tela de boas-vindas**  
? **Contrato de licença**  
? **Escolha de diretório de instalação** ? Principal funcionalidade  
? **Confirmação de instalação**  
? **Progresso da instalação**  
? **Conclusão**

### Configuração Atual

```xml
<!-- UI do instalador -->
<UIRef Id="WixUI_InstallDir" />
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />
```

**Status:** ? Completamente configurado

---

## ?? WixUI_InstallDir Explicado

### O que é WixUI_InstallDir?

**WixUI_InstallDir** é uma **UI pré-construída** do WiX que fornece um instalador padrão com **escolha de diretório**.

### Comparação com Outros UIs

| UI Type | Escolha Diretório | Escolha Features | Telas | Complexidade |
|---------|-------------------|------------------|-------|--------------|
| **WixUI_InstallDir** | ? Sim | ? Não | 5-6 | ?? |
| **WixUI_Minimal** | ? Não | ? Não | 2 | ? |
| **WixUI_Mondo** | ? Sim | ? Sim | 8-10 | ???? |
| **WixUI_FeatureTree** | ? Não | ? Sim | 6-7 | ??? |
| **Custom** | Você decide | Você decide | Você decide | ????? |

**Por que WixUI_InstallDir?**
- ? Simples e profissional
- ? Permite escolher pasta
- ? Não sobrecarrega o usuário
- ? Padrão da indústria

---

## ?? Configuração no Product.wxs

### Estrutura Completa

```xml
<?xml version="1.0" encoding="UTF-8"?>
<Wix xmlns="http://schemas.microsoft.com/wix/2006/wi">
  
  <Product Id="*" Name="..." ...>
    
    <!-- ============================================
         1. DEFINIR FEATURE COM ConfigurableDirectory
         ============================================ -->
    <Feature Id="ProductFeature" 
             ConfigurableDirectory="INSTALLFOLDER">
      <!-- ^ Permite usuário mudar INSTALLFOLDER -->
      <ComponentGroupRef Id="..." />
    </Feature>
    
    <!-- ============================================
         2. REFERENCIAR WixUI_InstallDir
         ============================================ -->
    <UIRef Id="WixUI_InstallDir" />
    
    <!-- ============================================
         3. DEFINIR PROPRIEDADE WIXUI_INSTALLDIR
         ============================================ -->
    <Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />
    
    <!-- ============================================
         4. CUSTOMIZAR VISUAL (Opcional)
         ============================================ -->
    <WixVariable Id="WixUILicenseRtf" Value="..." />
    <WixVariable Id="WixUIBannerBmp" Value="..." />
    <WixVariable Id="WixUIDialogBmp" Value="..." />
    
  </Product>
  
  <!-- ============================================
       5. DEFINIR ESTRUTURA DE DIRETÓRIOS
       ============================================ -->
  <Fragment>
    <Directory Id="TARGETDIR" Name="SourceDir">
      <Directory Id="ProgramFiles64Folder">
        <Directory Id="INSTALLFOLDER" Name="MH ACESSO" />
      </Directory>
    </Directory>
  </Fragment>
  
</Wix>
```

---

## ?? Propriedade WIXUI_INSTALLDIR

### O que é WIXUI_INSTALLDIR?

**WIXUI_INSTALLDIR** é uma **propriedade especial** que conecta a UI do WiX com o diretório de instalação.

### Como Funciona

```
Usuário abre instalador
        ?
Tela de escolha de diretório aparece
        ?
Campo mostra: C:\Program Files\MH ACESSO  ? Valor padrão de INSTALLFOLDER
        ?
Usuário clica "Procurar" e escolhe: D:\Apps\MH ACESSO
        ?
WIXUI_INSTALLDIR recebe: D:\Apps\MH ACESSO
        ?
Windows Installer atualiza INSTALLFOLDER = D:\Apps\MH ACESSO
        ?
Arquivos são instalados em: D:\Apps\MH ACESSO\
```

### Configuração Obrigatória

```xml
<!-- 1. Feature deve ter ConfigurableDirectory -->
<Feature ConfigurableDirectory="INSTALLFOLDER">
  <!-- ^ Nome do diretório que pode ser mudado -->
</Feature>

<!-- 2. Propriedade WIXUI_INSTALLDIR -->
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />
          <!--                            ^ Mesmo nome! -->
```

**?? IMPORTANTE:** O `Value` deve ser **exatamente igual** ao `Id` do Directory e ao `ConfigurableDirectory` do Feature!

### Exemplo Incorreto

```xml
<!-- ? ERRADO - Nomes diferentes -->
<Directory Id="INSTALLFOLDER" .../>
<Feature ConfigurableDirectory="MYINSTALLDIR" .../>  ?
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLDIR" />  ?
```

### Exemplo Correto

```xml
<!-- ? CORRETO - Todos com mesmo nome -->
<Directory Id="INSTALLFOLDER" .../>
<Feature ConfigurableDirectory="INSTALLFOLDER" .../>  ?
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />  ?
```

---

## ?? Fluxo de Telas

### Sequência do WixUI_InstallDir

```
1. WELCOME (Bem-vindo)
   ??? Título: "Welcome to the MH ACESSO Setup Wizard"
   ??? Mensagem: "This will install MH ACESSO..."
   ??? Botões: [Cancel] [Next >]
         ?
2. LICENSE (Licença)
   ??? Texto: [Conteúdo do License.rtf]
   ??? Checkbox: "I accept the terms..."
   ??? Botões: [< Back] [Cancel] [Next >]
         ?
3. INSTALLDIR (Escolha de Diretório) ? Principal!
   ??? Label: "Install MH ACESSO to:"
   ??? Campo: [C:\Program Files\MH ACESSO    ]
   ??? Botão: [Browse...]
   ??? Botões: [< Back] [Cancel] [Next >]
         ?
4. VERIFY READY (Confirmação)
   ??? Mensagem: "Ready to install"
   ??? Info: Pasta escolhida, espaço necessário
   ??? Botões: [< Back] [Cancel] [Install]
         ?
5. PROGRESS (Progresso)
   ??? Barra: [????????????????] 50%
   ??? Status: "Installing MH ACESSO..."
   ??? Botão: [Cancel]
         ?
6. FINISH (Conclusão)
   ??? Mensagem: "Completed the MH ACESSO Setup Wizard"
   ??? Checkbox: "Launch MH ACESSO" (opcional)
   ??? Botão: [Finish]
```

### Tela 3: INSTALLDIR (Detalhes)

```
??????????????????????????????????????????????????
?  MH ACESSO - Sistema de Comandas              ?
??????????????????????????????????????????????????
?                                                ?
?  Choose Install Location                       ?
?                                                ?
?  Install MH ACESSO - Sistema de Comandas to:   ?
?                                                ?
?  ????????????????????????????????????         ?
?  ? C:\Program Files\MH ACESSO       ? [Browse]?
?  ????????????????????????????????????         ?
?                                                ?
?  Space required: 150 MB                        ?
?  Space available: 500 GB                       ?
?                                                ?
?  [< Back]           [Cancel]  [Next >]         ?
??????????????????????????????????????????????????
```

**Quando usuário clica "Browse":**

```
??????????????????????????????????????????????????
?  Browse For Folder                            ?
??????????????????????????????????????????????????
?                                                ?
?  ?? Computer                                  ?
?  ??? C:\                                      ?
?  ?  ??? Program Files                        ?
?  ?  ?  ??? MH ACESSO         ? Selecionado   ?
?  ?  ??? Program Files (x86)                  ?
?  ?  ??? Users                                 ?
?  ??? D:\                                      ?
?                                                ?
?  Folder: [C:\Program Files\MH ACESSO        ] ?
?                                                ?
?  [Make New Folder]  [OK]  [Cancel]             ?
??????????????????????????????????????????????????
```

---

## ?? Customização Visual

### Arquivos Necessários

O WixUI_InstallDir usa 3 arquivos para customizar a aparência:

#### 1. License.rtf (OBRIGATÓRIO)

**Localização:** `SourceFiles\License\License.rtf`

**Formato:** Rich Text Format (.rtf)

**Tamanho:** Livre (recomendado < 50 KB)

**Conteúdo:**
```rtf
{\rtf1\ansi\deff0

{\fonttbl{\f0\fnil Arial;}}

\f0\fs20

CONTRATO DE LICENÇA DE SOFTWARE

Este software é fornecido "como está", sem garantias.

1. CONCESSÃO DE LICENÇA
   O licenciante concede ao usuário uma licença...

2. RESTRIÇÕES
   O usuário não pode modificar, descompilar...

...

© 2025 MH ACESSO - Todos os direitos reservados.
}
```

**Como criar:**
1. Abrir WordPad (Windows)
2. Escrever o texto da licença
3. Salvar como ? Rich Text Format (.rtf)

---

#### 2. banner.bmp (OPCIONAL)

**Localização:** `SourceFiles\Icons\banner.bmp`

**Tamanho:** 493x58 pixels

**Formato:** BMP (24-bit)

**Onde aparece:** Topo de todas as telas (exceto Welcome)

**Exemplo visual:**
```
???????????????????????????????????????????????????
? [Logo] MH ACESSO - Sistema de Comandas          ?  ? banner.bmp
???????????????????????????????????????????????????
?                                                 ?
?  [Conteúdo da tela]                             ?
```

**Como criar:**
1. Software: Paint, Photoshop, GIMP
2. Tamanho: 493x58 pixels
3. Fundo: Gradiente amarelo (#F5C400 ? #D97706)
4. Texto: "MH ACESSO - Sistema de Comandas"
5. Logo: Ícone da comanda (esquerda)
6. Salvar como BMP (24-bit)

---

#### 3. dialog.bmp (OPCIONAL)

**Localização:** `SourceFiles\Icons\dialog.bmp`

**Tamanho:** 493x312 pixels

**Formato:** BMP (24-bit)

**Onde aparece:** Lado esquerdo da tela Welcome

**Exemplo visual:**
```
???????????????????????????????????????????????????
?                   ?                             ?
?                   ?  Welcome to the MH ACESSO   ?
?   [Imagem]        ?  Setup Wizard               ?
?   493x312         ?                             ?
?   dialog.bmp      ?  This will install...       ?
?                   ?                             ?
?                   ?  [Next >]                   ?
???????????????????????????????????????????????????
```

**Como criar:**
1. Software: Paint, Photoshop, GIMP
2. Tamanho: 493x312 pixels
3. Fundo: Gradiente suave
4. Logo: Centralizada
5. Elementos: Ilustração de comandas
6. Salvar como BMP (24-bit)

---

### Configuração no Product.wxs

```xml
<!-- Customização visual -->
<WixVariable Id="WixUILicenseRtf" Value="SourceFiles\License\License.rtf" />
<WixVariable Id="WixUIBannerBmp" Value="SourceFiles\Icons\banner.bmp" />
<WixVariable Id="WixUIDialogBmp" Value="SourceFiles\Icons\dialog.bmp" />
```

**Se não fornecer:**
- `License.rtf` ? ? **ERRO** - Obrigatório!
- `banner.bmp` ? ?? Usa banner padrão WiX (cinza)
- `dialog.bmp` ? ?? Usa imagem padrão WiX (cinza)

---

## ?? Customização Avançada

### Mudar Textos Padrão

O WixUI_InstallDir usa textos em inglês por padrão. Para customizar:

#### Método 1: Arquivo de Localização

```xml
<!-- Referenciar arquivo de localização -->
<WixVariable Id="WixUILicenseRtf" Value="..." />
<WixVariable Id="WixUIBannerBmp" Value="..." />
<WixVariable Id="WixUIDialogBmp" Value="..." />

<!-- Adicionar localização customizada -->
<UI>
  <UIRef Id="WixUI_InstallDir" />
  
  <!-- Customizar textos -->
  <Publish Dialog="WelcomeDlg" Control="Next" Event="NewDialog" Value="LicenseAgreementDlg">1</Publish>
  
  <!-- Textos customizados -->
  <TextStyle Id="WixUI_Font_Normal" FaceName="Tahoma" Size="8" />
  <TextStyle Id="WixUI_Font_Bigger" FaceName="Tahoma" Size="12" Bold="yes" />
  <TextStyle Id="WixUI_Font_Title" FaceName="Tahoma" Size="9" Bold="yes" />
</UI>
```

#### Método 2: Localização Portuguesa

Criar arquivo `pt-BR.wxl`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<WixLocalization Culture="pt-BR" xmlns="http://schemas.microsoft.com/wix/2006/localization">
  
  <!-- Tela de boas-vindas -->
  <String Id="WelcomeDlgTitle">Bem-vindo ao Assistente de Instalação do [ProductName]</String>
  <String Id="WelcomeDlgDescription">O Assistente instalará [ProductName] no seu computador.</String>
  
  <!-- Tela de licença -->
  <String Id="LicenseAgreementDlgTitle">Contrato de Licença</String>
  <String Id="LicenseAgreementDlgLicenseAcceptedCheckBox">Eu aceito os termos do contrato de licença</String>
  
  <!-- Tela de diretório -->
  <String Id="InstallDirDlgTitle">Escolha o Local de Instalação</String>
  <String Id="InstallDirDlgDescription">Instalar [ProductName] em:</String>
  <String Id="InstallDirDlgBrowse">Procurar...</String>
  
  <!-- Botões -->
  <String Id="WixUINext">Avançar &gt;</String>
  <String Id="WixUIBack">&lt; Voltar</String>
  <String Id="WixUICancel">Cancelar</String>
  <String Id="WixUIFinish">Concluir</String>
  <String Id="WixUIInstall">Instalar</String>
  
</WixLocalization>
```

**Incluir no projeto:**
```xml
<ItemGroup>
  <EmbeddedResource Include="pt-BR.wxl" />
</ItemGroup>
```

---

### Adicionar Checkbox "Launch Application"

Para abrir a aplicação ao clicar "Finish":

```xml
<Property Id="WIXUI_EXITDIALOGOPTIONALCHECKBOXTEXT" 
          Value="Abrir MH ACESSO" />

<Property Id="WIXUI_EXITDIALOGOPTIONALCHECKBOX" Value="1" />

<Property Id="WixShellExecTarget" Value="[INSTALLFOLDER]projetoTelasMordenas.exe" />

<CustomAction Id="LaunchApplication"
              BinaryKey="WixCA"
              DllEntry="WixShellExec"
              Impersonate="yes" />

<UI>
  <UIRef Id="WixUI_InstallDir" />
  <Publish Dialog="ExitDialog"
           Control="Finish"
           Event="DoAction"
           Value="LaunchApplication">
    WIXUI_EXITDIALOGOPTIONALCHECKBOX = 1 and NOT Installed
  </Publish>
</UI>
```

---

## ? Boas Práticas

### 1. Sempre Definir WIXUI_INSTALLDIR

```xml
<!-- ? CORRETO -->
<UIRef Id="WixUI_InstallDir" />
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />

<!-- ? ERRADO - Sem Property -->
<UIRef Id="WixUI_InstallDir" />
```

### 2. ConfigurableDirectory no Feature

```xml
<!-- ? CORRETO -->
<Feature ConfigurableDirectory="INSTALLFOLDER">

<!-- ? ERRADO - Sem ConfigurableDirectory -->
<Feature>
```

### 3. Nomes Consistentes

```xml
<!-- ? CORRETO - Todos INSTALLFOLDER -->
<Directory Id="INSTALLFOLDER" .../>
<Feature ConfigurableDirectory="INSTALLFOLDER" .../>
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />

<!-- ? ERRADO - Nomes diferentes -->
<Directory Id="INSTALLFOLDER" .../>
<Feature ConfigurableDirectory="MYDIR" .../>
<Property Id="WIXUI_INSTALLDIR" Value="INSTALLDIR" />
```

### 4. Fornecer License.rtf

```xml
<!-- ? CORRETO - Arquivo existe -->
<WixVariable Id="WixUILicenseRtf" Value="SourceFiles\License\License.rtf" />

<!-- ? ERRADO - Arquivo não existe ou não especificado -->
```

### 5. Validar Arquivos Visuais

```powershell
# Verificar se existem
Test-Path SourceFiles\License\License.rtf
Test-Path SourceFiles\Icons\banner.bmp
Test-Path SourceFiles\Icons\dialog.bmp
```

---

## ?? Checklist de Configuração

### Configuração Obrigatória

- [x] `<UIRef Id="WixUI_InstallDir" />`
- [x] `<Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />`
- [x] `<Feature ConfigurableDirectory="INSTALLFOLDER">`
- [x] `<Directory Id="INSTALLFOLDER" ...>`
- [ ] `SourceFiles\License\License.rtf` existe

### Configuração Opcional

- [ ] `SourceFiles\Icons\banner.bmp` (493x58)
- [ ] `SourceFiles\Icons\dialog.bmp` (493x312)
- [ ] Localização pt-BR
- [ ] Checkbox "Launch Application"

### Validação

- [ ] Build sem erros
- [ ] Tela de licença aparece
- [ ] Tela de diretório permite escolha
- [ ] Botão "Browse" funciona
- [ ] Instalação no diretório escolhido

---

## ?? Resumo

### Estrutura Mínima

```xml
<Product ...>
  
  <!-- 1. Feature -->
  <Feature ConfigurableDirectory="INSTALLFOLDER">
    ...
  </Feature>
  
  <!-- 2. UI -->
  <UIRef Id="WixUI_InstallDir" />
  <Property Id="WIXUI_INSTALLDIR" Value="INSTALLFOLDER" />
  
  <!-- 3. Visual -->
  <WixVariable Id="WixUILicenseRtf" Value="..." />
  
</Product>

<!-- 4. Diretório -->
<Fragment>
  <Directory Id="TARGETDIR" ...>
    <Directory Id="ProgramFiles64Folder">
      <Directory Id="INSTALLFOLDER" Name="MH ACESSO" />
    </Directory>
  </Directory>
</Fragment>
```

### Fluxo

```
WIXUI_INSTALLDIR ? INSTALLFOLDER ? C:\Program Files\MH ACESSO
                                    (ou pasta escolhida pelo usuário)
```

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
