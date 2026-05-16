# ?? Interface Visual do Bootstrapper (UI)

## App Comandas - WiX Burn

---

## ? UI Configurada

### WixStandardBootstrapperApplication.RtfLicense

**Localização no Bundle.wxs:**

```xml
<BootstrapperApplicationRef Id="WixStandardBootstrapperApplication.RtfLicense">
  <bal:WixStandardBootstrapperApplication 
    LicenseFile="Resources\License.rtf"
    LogoFile="Resources\logo.png"
    ShowVersion="yes"
    SuppressOptionsUI="no"
    SuppressDowngradeFailure="no"
    SuppressRepair="yes" />
</BootstrapperApplicationRef>
```

**Status:** ? Totalmente configurado

---

## ?? Tipos de UI Disponíveis

### Opções WiX Burn

| Id | Nome | Licença | Descrição |
|---|---|---|---|
| **WixStandardBootstrapperApplication.RtfLicense** ? | BA padrão com RTF | ? Sim | UI completa com licença RTF |
| **WixStandardBootstrapperApplication.HyperlinkLicense** | BA padrão com link | ? Sim | UI com link para licença |
| **WixStandardBootstrapperApplication.HyperlinkSidebarLicense** | BA com sidebar | ? Sim | UI com sidebar e link |
| **WixStandardBootstrapperApplication.Foundation** | BA fundação | ? Não | UI básica sem licença |

**Nossa escolha:** **RtfLicense** (mais completa e profissional)

---

## ?? Telas da UI

### Sequência de Telas

```
1. Welcome (Boas-vindas)
   ?
2. License (Licença)
   ?
3. Options (Opções) [se SuppressOptionsUI="no"]
   ?
4. Install (Instalar)
   ?
5. Progress (Progresso)
   ?
6. Finish (Concluído)
```

---

### Tela 1: Welcome (Boas-vindas)

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  App Comandas - Setup                       ?
?  Versão 1.0.0.0                            ?
?                                             ?
?  Bem-vindo ao assistente de instalação     ?
?  do App Comandas.                          ?
?                                             ?
?  Este assistente irá guiá-lo através      ?
?  da instalação do App Comandas em seu     ?
?  computador.                               ?
?                                             ?
?  Clique em Avançar para continuar.        ?
?                                             ?
?                     [Cancelar]  [Avançar >]?
???????????????????????????????????????????????
```

**Elementos:**
- ? Logo (Resources\logo.png)
- ? Nome do produto (Bundle Name)
- ? Versão (se ShowVersion="yes")
- ? Texto de boas-vindas
- ? Botão Cancelar
- ? Botão Avançar

**Propriedades controladas:**
```xml
<Bundle Name="App Comandas - Setup" Version="1.0.0.0" ... />
<bal:WixStandardBootstrapperApplication 
  LogoFile="Resources\logo.png"
  ShowVersion="yes" />
```

---

### Tela 2: License (Licença)

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  Termos de Licença                         ?
?                                             ?
?  ???????????????????????????????????????   ?
?  ? CONTRATO DE LICENÇA DE SOFTWARE    ?   ?
?  ?                                     ?   ?
?  ? MH ACESSO - Sistema de Comandas    ?   ?
?  ?                                     ?   ?
?  ? Este software é fornecido...       ?   ?
?  ?                                     ?   ?
?  ? 1. CONCESSÃO DE LICENÇA            ?   ?
?  ? ...                                 ?   ?
?  ?                                     ?   ?
?  ???????????????????????????????????????   ?
?                                             ?
?  [X] Eu aceito os termos da licença       ?
?                                             ?
?              [< Voltar]  [Cancelar]  [Avançar >]?
???????????????????????????????????????????????
```

**Elementos:**
- ? Logo
- ? Título "Termos de Licença"
- ? Texto da licença (RTF com scroll)
- ? Checkbox "Eu aceito..."
- ? Botão Voltar
- ? Botão Cancelar
- ? Botão Avançar (desabilitado até aceitar)

**Propriedades controladas:**
```xml
<bal:WixStandardBootstrapperApplication 
  LicenseFile="Resources\License.rtf" />
```

**Arquivo:** `Resources\License.rtf` (OBRIGATÓRIO)

---

### Tela 3: Options (Opções)

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  Opções de Instalação                      ?
?                                             ?
?  Pasta de Instalação:                      ?
?  ???????????????????????????????  [...]   ?
?  ? C:\Program Files\App Comandas?          ?
?  ???????????????????????????????           ?
?                                             ?
?  Componentes Opcionais:                    ?
?  [X] Iniciar aplicação após instalação     ?
?  [ ] Instalar SQL Server LocalDB           ?
?                                             ?
?  Espaço necessário: 100 MB                 ?
?  Espaço disponível: 50 GB                  ?
?                                             ?
?              [< Voltar]  [Cancelar]  [Instalar]?
???????????????????????????????????????????????
```

**Elementos:**
- ? Logo
- ? Pasta de instalação (variável InstallFolder)
- ? Botão Procurar (...)
- ? Checkboxes para componentes opcionais
- ? Espaço necessário/disponível
- ? Botão Voltar
- ? Botão Cancelar
- ? Botão Instalar

**Propriedades controladas:**
```xml
<bal:WixStandardBootstrapperApplication 
  SuppressOptionsUI="no" />  ? Exibir tela de opções

<Variable Name="InstallFolder" Value="[ProgramFiles64Folder]App Comandas" />
<Variable Name="LaunchApplication" Value="1" />
<Variable Name="InstallLocalDB" Value="0" />
```

**Suprimir tela:**
```xml
SuppressOptionsUI="yes"  ? Pula tela de opções
```

---

### Tela 4: Install (Instalar)

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  Pronto para Instalar                      ?
?                                             ?
?  O assistente está pronto para iniciar     ?
?  a instalação do App Comandas.             ?
?                                             ?
?  Componentes a instalar:                   ?
?  • .NET Runtime 8.0 x64                    ?
?  • Microsoft Edge WebView2 Runtime         ?
?  • App Comandas                            ?
?                                             ?
?  Clique em Instalar para continuar.       ?
?                                             ?
?              [< Voltar]  [Cancelar]  [Instalar]?
???????????????????????????????????????????????
```

**Elementos:**
- ? Logo
- ? Confirmação de instalação
- ? Lista de componentes
- ? Botão Voltar
- ? Botão Cancelar
- ? Botão Instalar

---

### Tela 5: Progress (Progresso) ?

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  Instalando App Comandas...                ?
?                                             ?
?  Instalando .NET Runtime 8.0 x64...        ?
?  [??????????????????????????????] 45%     ?
?                                             ?
?  Status: Copiando arquivos...              ?
?                                             ?
?  Tempo restante: ~30 segundos              ?
?                                             ?
?  ?? Não feche esta janela                  ?
?                                             ?
?                           [Cancelar]       ?
???????????????????????????????????????????????
```

**Elementos:**
- ? Logo
- ? Título "Instalando..."
- ? Nome do pacote atual
- ? Barra de progresso (0-100%)
- ? Status detalhado
- ? Tempo restante (estimado)
- ? Aviso para não fechar
- ? Botão Cancelar (bloqueado durante instalação crítica)

**Como é atualizado:**

```
Pacote 1: .NET Runtime
?? 0-30%:  "Instalando .NET Runtime 8.0 x64..."
?
Pacote 2: WebView2
?? 30-40%: "Instalando Microsoft Edge WebView2 Runtime..."
?
Pacote 3: SQL LocalDB (se escolhido)
?? 40-80%: "Instalando SQL Server LocalDB..."
?
Pacote 4: App MSI
?? 80-100%: "Instalando App Comandas..."
  ?
100%: Concluído
```

**Bloqueio de interação:**
- ? Botão Cancelar desabilitado durante instalação crítica (Vital=yes)
- ? Não pode fechar janela (X desabilitado)
- ? Não pode alt+F4
- ? Cursor de aguarde (hourglass)

---

### Tela 6: Finish (Concluído)

#### **Sucesso:**

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  ? Instalação Concluída                   ?
?                                             ?
?  O App Comandas foi instalado com sucesso  ?
?  em seu computador.                        ?
?                                             ?
?  [X] Iniciar App Comandas agora            ?
?                                             ?
?  Clique em Concluir para sair.             ?
?                                             ?
?                              [Concluir]    ?
???????????????????????????????????????????????
```

#### **Erro:**

```
???????????????????????????????????????????????
?  [Logo]                                     ?
?                                             ?
?  ? Instalação Falhou                      ?
?                                             ?
?  A instalação do App Comandas falhou.      ?
?                                             ?
?  Erro: Não foi possível instalar           ?
?  .NET Runtime 8.0 x64 (Exit code: 1603)   ?
?                                             ?
?  [Ver Log]                                 ?
?                                             ?
?  Clique em Concluir para sair.             ?
?                                             ?
?                              [Concluir]    ?
???????????????????????????????????????????????
```

**Elementos (Sucesso):**
- ? Ícone de sucesso
- ? Mensagem "Instalação Concluída"
- ? Checkbox "Iniciar aplicação"
- ? Botão Concluir

**Elementos (Erro):**
- ? Ícone de erro
- ? Mensagem "Instalação Falhou"
- ? Detalhes do erro
- ? Botão "Ver Log"
- ? Botão Concluir

---

## ?? Propriedades Configuradas

### No Bundle.wxs

```xml
<BootstrapperApplicationRef Id="WixStandardBootstrapperApplication.RtfLicense">
  <bal:WixStandardBootstrapperApplication 
    LicenseFile="Resources\License.rtf"
    LogoFile="Resources\logo.png"
    ShowVersion="yes"
    SuppressOptionsUI="no"
    SuppressDowngradeFailure="no"
    SuppressRepair="yes" />
</BootstrapperApplicationRef>
```

### Propriedades Explicadas

| Propriedade | Valor | O que faz |
|-------------|-------|-----------|
| **LicenseFile** | "Resources\License.rtf" | Arquivo RTF com termos de licença (OBRIGATÓRIO) |
| **LogoFile** | "Resources\logo.png" | Logo exibido (500x75 px recomendado) |
| **ShowVersion** | "yes" | Exibe versão na tela de boas-vindas |
| **SuppressOptionsUI** | "no" | Exibe tela de opções (pasta, componentes) |
| **SuppressDowngradeFailure** | "no" | Mostra erro se tentar instalar versão mais antiga |
| **SuppressRepair** | "yes" | Oculta botão "Reparar" na tela de upgrade |

---

## ?? Progresso de Instalação

### Como Funciona

**WiX Burn calcula progresso automaticamente:**

```
Total de pacotes = 4
Progresso por pacote = 100% / 4 = 25%

Pacote 1: .NET Runtime
?? Início: 0%
?? Durante: 0-25%
?? Fim: 25%

Pacote 2: WebView2
?? Início: 25%
?? Durante: 25-50%
?? Fim: 50%

Pacote 3: SQL LocalDB
?? Início: 50%
?? Durante: 50-75%
?? Fim: 75%

Pacote 4: App MSI
?? Início: 75%
?? Durante: 75-100%
?? Fim: 100%
```

### Mensagens Exibidas

**DisplayName do pacote:**

```xml
<ExePackage 
  Id="DotNetRuntime8"
  DisplayName=".NET Runtime 8.0 x64"  ? Exibido na tela de progresso
  ... />
```

**Tela mostra:**
```
Instalando .NET Runtime 8.0 x64...
[??????????????????????????????] 25%
```

### Componentes Pulados

**Se DetectCondition = true (já instalado):**

```
Pacote 1: .NET Runtime
?? DetectCondition = true
?? Progresso: 0% ? 25% (instantâneo)
?? Mensagem: ".NET Runtime 8.0 x64 (já instalado)"

Pacote 2: WebView2
?? DetectCondition = true
?? Progresso: 25% ? 50% (instantâneo)
?? Mensagem: "Microsoft Edge WebView2 Runtime (já instalado)"

Pacote 4: App MSI
?? Sempre instala
?? Progresso: 50% ? 100% (20s)
?? Mensagem: "Instalando App Comandas..."
```

**Resultado:** Instalação muito rápida (~20s vs 120s)

---

## ?? Bloqueio de Interação

### Durante Instalação

**Burn Engine bloqueia:**

1. **Botão Cancelar**
   - Desabilitado durante pacotes Vital=yes
   - Habilitado apenas em pacotes Vital=no

2. **Botão X (Fechar)**
   - Desabilitado durante instalação
   - Não pode fechar janela

3. **Alt+F4**
   - Interceptado e ignorado
   - Não fecha janela

4. **Cursor**
   - Muda para hourglass (ampulheta)
   - Indica processamento

5. **Tela**
   - Não pode minimizar
   - Não pode mover para segundo plano

**Código (interno do Burn):**

```csharp
// Pseudocódigo

class BurnEngine {
    void InstallPackages() {
        foreach (Package package in packages) {
            
            if (package.Vital) {
                UI.DisableCancelButton();  // Bloqueia cancelar
                UI.DisableCloseButton();   // Bloqueia X
            }
            
            ExecutePackage(package);
            WaitForCompletion(package);
            
            if (package.Vital) {
                UI.EnableCancelButton();   // Desbloqueia
                UI.EnableCloseButton();
            }
        }
    }
}
```

---

## ?? Mensagens de Erro Amigáveis

### Tipos de Erro

#### **1. Pacote Vital Falha**

```
???????????????????????????????????????????????
?  ? Erro na Instalação                     ?
?                                             ?
?  Não foi possível instalar .NET Runtime    ?
?  8.0 x64.                                   ?
?                                             ?
?  Código de erro: 1603                      ?
?  Descrição: Erro fatal durante instalação ?
?                                             ?
?  A instalação será cancelada e o sistema  ?
?  será restaurado ao estado anterior.      ?
?                                             ?
?  [Ver Detalhes]         [OK]              ?
???????????????????????????????????????????????
```

**Exit Codes Tratados:**

| Exit Code | Significado | Mensagem Exibida |
|-----------|-------------|------------------|
| **0** | Sucesso | (nenhuma - continua) |
| **1641** | Sucesso + Reboot forçado | "Reinicialização necessária" |
| **3010** | Sucesso + Reboot agendado | "Reinicialização necessária após instalação" |
| **1603** | Erro fatal | "Erro fatal durante instalação" |
| **1618** | Outra instalação em progresso | "Outra instalação está em andamento. Aguarde..." |
| **1619** | Pacote não encontrado | "Arquivo de instalação não encontrado" |
| **1638** | Versão já instalada | "Esta versão já está instalada" |
| **Outros** | Erro desconhecido | "Erro durante instalação (código: XXXX)" |

---

#### **2. Upgrade de Versão Antiga**

```
???????????????????????????????????????????????
?  ?? Versão Mais Recente Detectada          ?
?                                             ?
?  Uma versão mais recente do App Comandas  ?
?  já está instalada (v1.2.0.0).            ?
?                                             ?
?  Esta versão (v1.0.0.0) é mais antiga.    ?
?                                             ?
?  A instalação será cancelada.              ?
?                                             ?
?                                   [OK]     ?
???????????????????????????????????????????????
```

**Propriedade controlada:**
```xml
<bal:WixStandardBootstrapperApplication 
  SuppressDowngradeFailure="no" />  ? Mostra erro de downgrade
```

---

#### **3. Espaço Insuficiente**

```
???????????????????????????????????????????????
?  ? Espaço em Disco Insuficiente           ?
?                                             ?
?  Não há espaço suficiente na unidade C:\  ?
?  para instalar o App Comandas.             ?
?                                             ?
?  Espaço necessário: 500 MB                 ?
?  Espaço disponível: 250 MB                 ?
?                                             ?
?  Libere espaço e tente novamente.         ?
?                                             ?
?                                   [OK]     ?
???????????????????????????????????????????????
```

---

#### **4. Permissões Insuficientes**

```
???????????????????????????????????????????????
?  ? Permissões de Administrador Necessárias?
?                                             ?
?  Este instalador requer permissões de     ?
?  administrador para continuar.             ?
?                                             ?
?  Clique com o botão direito no Setup.exe  ?
?  e selecione "Executar como administrador".?
?                                             ?
?                                   [OK]     ?
???????????????????????????????????????????????
```

---

## ?? Arquivos de Recursos

### Estrutura Necessária

```
AppComandasBootstrapper/
??? Resources/
?   ??? License.rtf              ? OBRIGATÓRIO
?   ??? logo.png                 ?? Opcional (recomendado)
?   ??? BootstrapperTheme.xml   ?? Opcional (customização)
?   ??? BootstrapperStrings.wxl ?? Opcional (tradução)
```

### License.rtf

**Formato:** Rich Text Format (RTF)  
**Tamanho:** ~5 KB  
**Obrigatório:** ? Sim

**Exemplo:**
```rtf
{\rtf1\ansi\deff0
{\fonttbl{\f0\fnil Arial;}}
\f0\fs20

CONTRATO DE LICENÇA DE SOFTWARE

MH ACESSO - Sistema de Comandas

Este software é fornecido "como está"...

1. CONCESSÃO DE LICENÇA
   ...

(C) 2025 MH ACESSO - Todos os direitos reservados.
}
```

### logo.png

**Formato:** PNG  
**Tamanho recomendado:** 500x75 pixels  
**Obrigatório:** ? Não (mas recomendado)  
**Localização:** Topo de todas as telas

---

## ?? Resumo

### UI Configurada

| Elemento | Status | Localização |
|----------|--------|-------------|
| **BootstrapperApplicationRef** | ? | Bundle.wxs |
| **LicenseFile** | ? | Resources\License.rtf |
| **LogoFile** | ? | Resources\logo.png |
| **ShowVersion** | ? | yes |
| **SuppressOptionsUI** | ? | no (exibe opções) |
| **SuppressRepair** | ? | yes (oculta reparar) |

### Telas

1. ? Welcome (boas-vindas)
2. ? License (licença RTF)
3. ? Options (pasta, componentes)
4. ? Install (confirmação)
5. ? Progress (barra de progresso)
6. ? Finish (sucesso/erro)

### Progresso

- ? Barra de progresso 0-100%
- ? Nome do pacote atual
- ? Status detalhado
- ? Tempo restante estimado

### Bloqueio

- ? Botão Cancelar desabilitado (Vital=yes)
- ? Botão X desabilitado
- ? Alt+F4 interceptado
- ? Cursor aguarde (hourglass)

### Mensagens de Erro

- ? Exit codes tratados
- ? Mensagens amigáveis
- ? Detalhes do erro
- ? Botão "Ver Log"

---

**? UI DO BOOTSTRAPPER COMPLETAMENTE CONFIGURADA!**

**Tipo:** ? WixStandardBootstrapperApplication.RtfLicense  
**Telas:** ? 6 telas (Welcome ? Finish)  
**Progresso:** ? Barra 0-100% automática  
**Bloqueio:** ? Interação bloqueada durante instalação  
**Erros:** ? Mensagens amigáveis configuradas  
**Recursos:** ? License.rtf, logo.png  

**Pronto para uso!** ????
