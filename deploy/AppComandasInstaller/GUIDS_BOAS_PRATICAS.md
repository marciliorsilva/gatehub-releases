# ?? Guia Completo - GUIDs e Componentes WiX

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [O que são GUIDs](#o-que-são-guids)
2. [Como Gerar GUIDs](#como-gerar-guids)
3. [Regras de GUIDs no WiX](#regras-de-guids-no-wix)
4. [Estrutura de Componentes](#estrutura-de-componentes)
5. [Boas Práticas](#boas-práticas)
6. [Organização e Manutenção](#organização-e-manutenção)
7. [Troubleshooting](#troubleshooting)

---

## ?? O que são GUIDs

### Definição

**GUID** = **G**lobally **U**nique **ID**entifier

- Identificador único de **128 bits**
- Representado como **32 caracteres hexadecimais**
- Formato: `{XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX}`
- Probabilidade de colisão: **praticamente zero**

### Exemplos

```
8A3F2D1C-E4B7-4A96-B2C5-1D7E3F8A9B0C
B5C6D7E8-F9A0-4B1C-A3D4-2E5F6A7B8C9D
C6D7E8F9-A0B1-4C2D-B4E5-3F6A7B8C9D0E
```

### Por que são importantes?

No Windows Installer, GUIDs identificam:
- **Produtos** (Product.Id)
- **Componentes** (Component.Guid)
- **Upgrades** (Product.UpgradeCode)

Sem GUIDs corretos:
- ? Windows não consegue rastrear instalações
- ? Upgrades falham
- ? Desinstalação incompleta
- ? Arquivos ficam órfãos no sistema

---

## ?? Como Gerar GUIDs

### Método 1: PowerShell (Recomendado)

```powershell
# Gerar um GUID
[guid]::NewGuid().ToString().ToUpper()

# Gerar 10 GUIDs
1..10 | ForEach-Object { [guid]::NewGuid().ToString().ToUpper() }

# Usar nosso script
.\Scripts\GenerateGuids.ps1 -Count 20
```

**Saída:**
```
8A3F2D1C-E4B7-4A96-B2C5-1D7E3F8A9B0C
B5C6D7E8-F9A0-4B1C-A3D4-2E5F6A7B8C9D
...
```

### Método 2: Visual Studio

1. Menu **Tools** ? **Create GUID**
2. Selecionar formato: **Registry Format**
3. Copiar GUID gerado
4. Remover as chaves `{}`

### Método 3: Online

Sites confiáveis:
- https://www.guidgenerator.com/
- https://www.uuidgenerator.net/

?? **Sempre use maiúsculas no WiX**

---

## ?? Regras de GUIDs no WiX

### Regra 1: Product.Id

```xml
<Product Id="*" ...>
```

**Uso:** `*` (asterisco)  
**Por quê:** GUID gerado automaticamente a cada build  
**Resultado:** Windows detecta como nova versão

### Regra 2: Product.UpgradeCode

```xml
<Product UpgradeCode="4ec0f7a9-6822-44a1-b26e-c8c398298369" ...>
```

**Uso:** GUID **FIXO**  
**Por quê:** Identifica o produto entre versões  
**?? NUNCA MUDE:** Se mudar, será tratado como produto diferente

### Regra 3: Component.Guid

```xml
<Component Id="..." Guid="8A3F2D1C-E4B7-4A96-B2C5-1D7E3F8A9B0C" ...>
```

**Uso:** GUID **FIXO** e **ÚNICO**  
**Por quê:** Windows rastreia cada componente individualmente  
**?? NUNCA MUDE:** Se mudar, Windows perde rastreamento

---

### Tabela Resumida

| Elemento | GUID | Comportamento |
|----------|------|---------------|
| **Product.Id** | `*` | Gerar novo a cada build |
| **Product.UpgradeCode** | **FIXO** | Nunca mude |
| **Component.Guid** | **FIXO + ÚNICO** | Um por componente, nunca mude |
| **Feature.Id** | N/A | Não usa GUID |

---

## ??? Estrutura de Componentes

### O que é um Component?

**Component** = Menor unidade instalável no Windows Installer

Pode conter:
- 1 ou mais **arquivos**
- **Chaves de registro**
- **Atalhos**
- **Permissões**
- Outros recursos

### Regra de Ouro

> **1 Component = 1 KeyPath**

**KeyPath** = Arquivo ou registro principal que define se o componente está instalado

### Anatomia de um Component

```xml
<Component Id="MainExecutable"                    ? ID único (texto)
           Guid="8A3F2D1C-E4B7-4A96-B2C5-..."    ? GUID único fixo
           Directory="INSTALLFOLDER"              ? Onde instalar
           Win64="yes">                           ? 64-bit

  <File Id="MainExeFile"                          ? ID único
        Source="SourceFiles\App\app.exe"          ? Arquivo origem
        KeyPath="yes"                             ? Este é o KeyPath!
        Checksum="yes"                            ? Validar integridade
        Vital="yes" />                            ? Crítico para instalação

</Component>
```

### ComponentGroup

**ComponentGroup** = Grupo lógico de componentes relacionados

```xml
<ComponentGroup Id="AppExecutable" Directory="INSTALLFOLDER">
  <Component Id="Component1" Guid="..." Win64="yes">
    ...
  </Component>
  <Component Id="Component2" Guid="..." Win64="yes">
    ...
  </Component>
</ComponentGroup>
```

**Vantagens:**
- Organização lógica
- Reutilização
- Manutenção mais fácil

---

## ? Boas Práticas

### 1. Um Component por Arquivo Principal

**? ERRADO:**
```xml
<Component Id="AllDlls" Guid="..." Win64="yes">
  <File Id="Dll1" Source="..." KeyPath="yes" />
  <File Id="Dll2" Source="..." />
  <File Id="Dll3" Source="..." />
  <File Id="Dll4" Source="..." />
</Component>
```

**? CORRETO:**
```xml
<Component Id="Dll1Component" Guid="..." Win64="yes">
  <File Id="Dll1" Source="..." KeyPath="yes" />
</Component>

<Component Id="Dll2Component" Guid="..." Win64="yes">
  <File Id="Dll2" Source="..." KeyPath="yes" />
</Component>
```

**Por quê?**
- Rastreamento granular
- Updates seletivos
- Desinstalação precisa

---

### 2. GUID Único para Cada Component

**? ERRADO:**
```xml
<Component Id="Comp1" Guid="SAME-GUID-1234" ...>
<Component Id="Comp2" Guid="SAME-GUID-1234" ...>  ? Mesmo GUID!
```

**? CORRETO:**
```xml
<Component Id="Comp1" Guid="8A3F2D1C-E4B7-4A96-B2C5-1D7E3F8A9B0C" ...>
<Component Id="Comp2" Guid="B5C6D7E8-F9A0-4B1C-A3D4-2E5F6A7B8C9D" ...>
```

**Como garantir:**
```powershell
# Gerar 50 GUIDs de uma vez
.\Scripts\GenerateGuids.ps1 -Count 50 -OutputFile "guids.txt"
```

---

### 3. Nunca Mude GUIDs Existentes

**Cenário:**
```
Versão 1.0 instalada:
  Component "MainExe" Guid="GUID-A"

Versão 2.0 (ERRADA):
  Component "MainExe" Guid="GUID-B"  ? Mudou!
```

**Resultado:**
- Windows pensa que é componente novo
- Não remove componente antigo
- Dois executáveis instalados (lixo!)

**Correto:**
```
Versão 1.0:
  Component "MainExe" Guid="GUID-A"

Versão 2.0:
  Component "MainExe" Guid="GUID-A"  ? Mesmo GUID!
```

**Resultado:**
- Windows detecta componente existente
- Substitui arquivo antigo
- Sistema limpo

---

### 4. Organize em ComponentGroups

```xml
<!-- ? DESORGANIZADO -->
<Fragment>
  <Component Id="Exe" ... />
  <Component Id="Dll1" ... />
  <Component Id="Config" ... />
  <Component Id="Dll2" ... />
</Fragment>

<!-- ? ORGANIZADO -->
<ComponentGroup Id="AppExecutable">
  <Component Id="Exe" ... />
</ComponentGroup>

<ComponentGroup Id="AppDependencies">
  <Component Id="Dll1" ... />
  <Component Id="Dll2" ... />
</ComponentGroup>

<ComponentGroup Id="AppConfiguration">
  <Component Id="Config" ... />
</ComponentGroup>
```

---

### 5. KeyPath Sempre Definido

**? ERRADO:**
```xml
<Component Id="..." Guid="..." Win64="yes">
  <File Id="File1" Source="..." />  ? Sem KeyPath!
</Component>
```

**? CORRETO:**
```xml
<Component Id="..." Guid="..." Win64="yes">
  <File Id="File1" Source="..." KeyPath="yes" />
</Component>
```

**Ou usar Registry como KeyPath:**
```xml
<Component Id="..." Guid="..." Win64="yes">
  <Shortcut Id="..." ... />
  <RegistryValue ... KeyPath="yes" />  ? KeyPath no registro
</Component>
```

---

### 6. Documentar GUIDs Usados

Manter um registro:

**GUIDs.md:**
```markdown
# GUIDs do Projeto MH ACESSO

| Component | GUID | Descrição | Versão |
|-----------|------|-----------|--------|
| MainExecutable | 8A3F2D1C-E4B7-... | Executável principal | 1.0.0 |
| WebView2Core | B5C6D7E8-F9A0-... | DLL WebView2 Core | 1.0.0 |
| AppSettings | E8F9A0B1-C2D3-... | appsettings.json | 1.0.0 |
```

**Por quê?**
- Evita reutilização acidental
- Facilita auditoria
- Ajuda em troubleshooting

---

## ?? Organização e Manutenção

### Estrutura de Arquivos Recomendada

```
AppComandasInstaller/
??? Product.wxs              ? Configuração principal
??? AppComponents.wxs        ? Componentes da aplicação
??? FrontendComponents.wxs   ? Componentes do frontend
?
??? SourceFiles/
?   ??? App/                 ? Arquivos da aplicação
?   ??? Icons/               ? Ícones e imagens
?   ??? License/             ? Licença
?
??? Scripts/
?   ??? GenerateGuids.ps1    ? Gerar GUIDs
?   ??? CopyFilesToInstaller.ps1
?
??? Docs/
    ??? GUIDs.md             ? Registro de GUIDs
    ??? ComponentsMap.md     ? Mapa de componentes
```

### Workflow de Manutenção

#### Adicionar Novo Arquivo

1. **Gerar GUID**
   ```powershell
   [guid]::NewGuid().ToString().ToUpper()
   # Resultado: F1A2B3C4-D5E6-4F7A-B8C9-0D1E2F3A4B5C
   ```

2. **Criar Component**
   ```xml
   <Component Id="NewFileComponent" 
              Guid="F1A2B3C4-D5E6-4F7A-B8C9-0D1E2F3A4B5C" 
              Win64="yes">
     <File Id="NewFile" 
           Source="SourceFiles\App\newfile.dll" 
           KeyPath="yes" />
   </Component>
   ```

3. **Adicionar ao ComponentGroup**
   ```xml
   <ComponentGroup Id="AppDependencies">
     <!-- ...componentes existentes... -->
     <ComponentRef Id="NewFileComponent" />
   </ComponentGroup>
   ```

4. **Documentar**
   ```markdown
   | NewFileComponent | F1A2B3C4-... | newfile.dll | 1.1.0 |
   ```

#### Remover Arquivo Obsoleto

**? NÃO FAÇA:**
- Deletar o Component
- Mudar o GUID

**? FAÇA:**
```xml
<!-- Marcar como obsoleto mas manter GUID -->
<Component Id="ObsoleteComponent" 
           Guid="OLD-GUID-..." 
           Win64="yes"
           Permanent="no">
  <!-- Adicionar RemoveFile para limpar -->
  <RemoveFile Id="RemoveOldFile" 
              Name="oldfile.dll" 
              On="uninstall" />
</Component>
```

**Na próxima versão major:**
- Pode remover completamente

---

## ?? Troubleshooting

### Erro: "Duplicate GUID detected"

**Causa:** Dois componentes com mesmo GUID

**Solução:**
```powershell
# Gerar novo GUID
[guid]::NewGuid().ToString().ToUpper()

# Substituir no Component problemático
```

### Erro: "Component ... has no KeyPath"

**Causa:** Component sem KeyPath definido

**Solução:**
```xml
<!-- Adicionar KeyPath="yes" em um File -->
<File Id="..." Source="..." KeyPath="yes" />

<!-- OU usar RegistryValue como KeyPath -->
<RegistryValue ... KeyPath="yes" />
```

### Erro: "ICE30: Target file for shortcut is not present"

**Causa:** Atalho aponta para arquivo que não existe

**Solução:**
```xml
<!-- Verificar que o Target existe -->
<Shortcut Target="[INSTALLFOLDER]app.exe" ... />

<!-- E que o Component do app.exe está incluído -->
<ComponentRef Id="MainExecutable" />
```

### Warning: "ICE61: Component ... has no shared DLL reference"

**Causa:** DLL compartilhada sem SharedDllRefCount

**Solução:**
```xml
<Component ... Guid="..." SharedDllRefCount="yes">
  <File Id="SharedDll" ... />
</Component>
```

---

## ?? Checklist de Validação

### Antes de Buildar

- [ ] Cada Component tem GUID único
- [ ] GUIDs estão em UPPERCASE
- [ ] Product.UpgradeCode é FIXO (nunca mude)
- [ ] Product.Id é "*" (gerar automaticamente)
- [ ] Cada Component tem KeyPath definido
- [ ] Win64="yes" em todos os Components
- [ ] ComponentGroups organizados logicamente
- [ ] GUIDs documentados em GUIDs.md

### Depois de Buildar

- [ ] MSI compila sem erros
- [ ] MSI instala sem erros
- [ ] Todos os arquivos instalados corretamente
- [ ] Atalhos funcionam
- [ ] Desinstalação remove tudo
- [ ] Upgrade funciona (instala sobre versão antiga)

---

## ?? Resumo das Regras

| # | Regra | Importância |
|---|-------|-------------|
| 1 | Product.Id = `*` | ????? |
| 2 | Product.UpgradeCode = FIXO | ????? |
| 3 | Component.Guid = FIXO + ÚNICO | ????? |
| 4 | 1 Component por arquivo principal | ???? |
| 5 | KeyPath sempre definido | ????? |
| 6 | GUIDs em UPPERCASE | ??? |
| 7 | Organizar em ComponentGroups | ???? |
| 8 | Documentar GUIDs usados | ??? |
| 9 | Nunca reutilizar GUIDs | ????? |
| 10 | Nunca mudar GUIDs existentes | ????? |

---

## ?? Referências

- [WiX Component Guidelines](https://wixtoolset.org/documentation/manual/v3/xsd/wix/component.html)
- [Windows Installer Components](https://docs.microsoft.com/windows/win32/msi/components)
- [GUID Generator](https://www.guidgenerator.com/)

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
