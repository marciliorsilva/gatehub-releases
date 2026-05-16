# ?? SQL Server LocalDB - Detecção e Instalação

## App Comandas - Bootstrapper

---

## ? O que foi Configurado

### Pacote Implementado

**Arquivo:** `SqlLocalDB.msi`  
**Localização:** `Packages\SqlLocalDB.msi`  
**Tamanho:** ~63 MB  
**Tipo:** MSI (Windows Installer Package)  
**Status:** Opcional (usuário decide se instala)

```xml
<MsiPackage 
  Id="SqlLocalDB"
  DisplayName="SQL Server LocalDB"
  Description="Banco de dados local (Opcional)"
  SourceFile="Packages\SqlLocalDB.msi"
  DisplayInternalUI="no"
  ForcePerMachine="yes"
  Compressed="yes"
  Vital="no"
  DetectCondition="SqlLocalDBInstalled"
  InstallCondition="InstallLocalDB AND NOT SqlLocalDBInstalled">
  
  <MsiProperty Name="IACCEPTSQLLOCALDBLICENSETERMS" Value="YES" />
  <MsiProperty Name="INSTALLLEVEL" Value="1" />
</MsiPackage>
```

---

## ?? EXE vs MSI: Por que MSI?

### Opções de Instaladores SQL LocalDB

Microsoft oferece **2 tipos** de instaladores LocalDB:

| Tipo | Nome do Arquivo | Tamanho | Formato |
|------|----------------|---------|---------|
| **MSI** ? | `SqlLocalDB.msi` | ~63 MB | Windows Installer |
| **EXE** | `SqlLocalDB2016-x64-ENU.exe` | ~45 MB | Bootstrapper |

### Por que Escolhemos o MSI?

#### **1. Integração Nativa com WiX**

**MSI (MsiPackage):**
```xml
<MsiPackage 
  Id="SqlLocalDB"
  SourceFile="Packages\SqlLocalDB.msi"
  DetectCondition="SqlLocalDBInstalled"
  ... />
```

**Benefícios:**
- ? WiX entende MSI nativamente
- ? Detecção automática via ProductCode
- ? Rollback automático se falhar
- ? Cache integrado com Windows Installer
- ? Desinstalação gerenciada automaticamente

**EXE (ExePackage):**
```xml
<ExePackage 
  Id="SqlLocalDB"
  SourceFile="Packages\SqlLocalDB2016-x64-ENU.exe"
  InstallCommand="/quiet /norestart"
  ... />
```

**Limitações:**
- ? Precisa especificar comandos manualmente
- ? Detecção via registro (mais complexa)
- ? Rollback manual
- ? Cache manual

**Conclusão:** MSI oferece **integração superior com WiX Burn**

---

#### **2. Gerenciamento pelo Windows Installer**

**MSI:**
```
Windows Installer gerencia:
- Instalação transacional ?
- Rollback automático em caso de erro ?
- Cache no Package Cache ?
- Desinstalação automática ?
- Reparação integrada ?
- Listado em "Adicionar/Remover Programas" ?
```

**EXE:**
```
Instalador gerencia:
- Instalação não-transacional ?
- Rollback manual ?
- Cache manual ?
- Desinstalação via comando /uninstall ??
- Reparação via comando /repair ??
- Pode ou não aparecer em "Adicionar/Remover" ??
```

**Conclusão:** MSI é **gerenciado nativamente pelo Windows**

---

#### **3. Detecção Automática**

**MSI:**
```xml
<!-- WiX detecta automaticamente via ProductCode do MSI -->
<MsiPackage 
  DetectCondition="SqlLocalDBInstalled"
  ... />

<!-- Detecção via registro (simples) -->
<util:RegistrySearch
  Key="SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0"
  Value="Version"
  Variable="SqlLocalDBInstalled"
  ... />
```

**EXE:**
```xml
<!-- Precisa implementar detecção manual completa -->
<ExePackage 
  DetectCondition="SqlLocalDBInstalled"
  ... />

<!-- Precisa buscar em múltiplos locais -->
<util:RegistrySearch ... />
<util:FileSearch ... />
<util:ProductSearch ... />
```

**Conclusão:** MSI tem **detecção mais simples e confiável**

---

#### **4. Propriedades MSI**

**MSI permite passar propriedades diretamente:**
```xml
<MsiPackage>
  <!-- Aceitar EULA automaticamente -->
  <MsiProperty Name="IACCEPTSQLLOCALDBLICENSETERMS" Value="YES" />
  
  <!-- Instalação completa -->
  <MsiProperty Name="INSTALLLEVEL" Value="1" />
  
  <!-- Instalar em C:\Program Files -->
  <MsiProperty Name="TARGETDIR" Value="[ProgramFiles64Folder]" />
</MsiPackage>
```

**EXE requer flags na linha de comando:**
```xml
<ExePackage 
  InstallCommand="/quiet /IACCEPTSQLLOCALDBLICENSETERMS=YES /norestart"
  ... />
```

**Problemas do EXE:**
- ? Flags podem mudar entre versões
- ? Menos flexível
- ? Mais propenso a erros

**Conclusão:** MSI oferece **configuração mais robusta**

---

#### **5. Vital="no" (Componente Opcional)**

**Por que SQL LocalDB é opcional?**

```xml
<MsiPackage 
  Vital="no"  ? Instalação continua se falhar
  InstallCondition="InstallLocalDB AND NOT SqlLocalDBInstalled"
  ... />
```

**Razões:**
1. **Alternativas existem**
   - Usuário pode usar SQL Server completo
   - Usuário pode usar MySQL
   - Usuário pode usar PostgreSQL

2. **Nem todos precisam**
   - Aplicação pode funcionar sem banco local
   - Pode usar banco remoto (SQL Server na rede)

3. **Tamanho significativo**
   - 63 MB adicionais
   - Usuários com internet lenta podem preferir pular

4. **Conflitos possíveis**
   - Usuário pode já ter SQL LocalDB instalado (versão diferente)
   - Pode haver conflitos com SQL Server Express

**Se Vital="yes":**
```
SQL LocalDB falha ao instalar
  ?
Instalação ABORTA
  ?
Aplicação NÃO é instalada
  ?
Usuário frustrado ?
```

**Com Vital="no":**
```
SQL LocalDB falha ao instalar
  ?
Instalação CONTINUA
  ?
Aplicação é instalada normalmente
  ?
Usuário pode configurar banco depois ?
```

**Conclusão:** MSI com Vital="no" oferece **flexibilidade ideal**

---

### Resumo da Escolha

| Critério | MSI | EXE | Vencedor |
|----------|-----|-----|----------|
| **Integração WiX** | Nativa | Manual | ? MSI |
| **Windows Installer** | Gerenciado | Manual | ? MSI |
| **Detecção** | Simples | Complexa | ? MSI |
| **Rollback** | Automático | Manual | ? MSI |
| **Propriedades** | Diretas | Via flags | ? MSI |
| **Desinstalação** | Automática | Via comando | ? MSI |
| **Tamanho** | 63 MB | 45 MB | ?? EXE |
| **Flexibilidade** | Vital="no" | Vital="no" | ?? Empate |

**Conclusão Final:** **MSI é a melhor escolha** para instalação de SQL LocalDB

---

## ?? Estratégia de Detecção

### Fluxo de Detecção

```
1. Bootstrapper inicia
   ?
2. RegistrySearch busca no registro
   HKLM\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0
   ?
3. Lê valor "Version"
   ?
4. Se existe ? SqlLocalDBInstalled = true
   Se não existe ? SqlLocalDBInstalled = false
   ?
5. MsiPackage avalia InstallCondition
   InstallLocalDB AND NOT SqlLocalDBInstalled
   ?? true ? INSTALAR
   ?? false ? PULAR
```

---

## ?? Detecção Detalhada

### Etapa 1: Buscar Versão no Registro

```xml
<util:RegistrySearch
  Id="SearchSqlLocalDB"
  Root="HKLM"
  Key="SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0"
  Value="Version"
  Variable="SqlLocalDBVersion"
  Win64="yes"
  Result="value" />
```

**O que faz:**
1. Abre chave: `HKLM\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0`
2. Lê valor "Version"
3. Armazena em `SqlLocalDBVersion`

**Exemplo de resultado:**
```
SqlLocalDBVersion = "13.0.4001.0"
```

**Versão 13.0:**
- 13.0 = SQL Server 2016 LocalDB
- 14.0 = SQL Server 2017 LocalDB
- 15.0 = SQL Server 2019 LocalDB
- 16.0 = SQL Server 2022 LocalDB

### Etapa 2: Verificar Existência

```xml
<util:RegistrySearch
  Id="SearchSqlLocalDBInstalled"
  Root="HKLM"
  Key="SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0"
  Variable="SqlLocalDBInstalled"
  Win64="yes"
  Result="exists" />
```

**O que faz:**
1. Verifica se a chave existe
2. Retorna true/false
3. Armazena em `SqlLocalDBInstalled`

**Exemplo de resultado:**
```
SqlLocalDBInstalled = true
```

---

## ?? Localização no Registro

### Chave do Registro

```
HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0
```

**Por que 13.0?**
- 13.0 = SQL Server 2016 LocalDB
- Versão mais estável e compatível
- Suportada por todas as versões recentes do Windows

### Valores na Chave

| Nome | Tipo | Exemplo | Descrição |
|------|------|---------|-----------|
| **Version** | String | "13.0.4001.0" | Versão completa instalada |
| **InstanceAPIPath** | String | "C:\Program Files\...\SqlLocalDBApi.dll" | Caminho da DLL da API |
| **ParentInstance** | String | "MSSQLLocalDB" | Nome da instância pai |

### Estrutura Completa do Registro

```
HKLM\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\
??? Installed Versions\
?   ??? 13.0\
?   ?   ??? Version: "13.0.4001.0"
?   ?   ??? InstanceAPIPath: "C:\Program Files\...\SqlLocalDBApi.dll"
?   ?   ??? ParentInstance: "MSSQLLocalDB"
?   ??? 14.0\ (SQL Server 2017, se instalado)
?   ??? 15.0\ (SQL Server 2019, se instalado)
?   ??? 16.0\ (SQL Server 2022, se instalado)
??? UserInstances\
    ??? MSSQLLocalDB\
        ??? Instance Name: "MSSQLLocalDB"
        ??? Data Path: "C:\Users\...\AppData\Local\..."
        ??? Version: "13.0.4001.0"
```

---

## ?? Verificação Manual

### PowerShell

```powershell
# Verificar se SQL LocalDB está instalado
$localDBKey = "HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0"

if (Test-Path $localDBKey) {
    $version = (Get-ItemProperty -Path $localDBKey -Name "Version").Version
    Write-Host "? SQL LocalDB instalado: $version" -ForegroundColor Green
} else {
    Write-Host "? SQL LocalDB NÃO instalado" -ForegroundColor Red
}
```

**Resultado esperado (se instalado):**
```
? SQL LocalDB instalado: 13.0.4001.0
```

### Verificar Instâncias

```powershell
# Listar todas as instâncias LocalDB
SqlLocalDB info

# Resultado esperado:
# MSSQLLocalDB
# ProjectsV13
```

### Criar e Iniciar Instância

```powershell
# Criar instância
SqlLocalDB create "TestInstance" 13.0

# Iniciar instância
SqlLocalDB start "TestInstance"

# Obter informações
SqlLocalDB info "TestInstance"

# Resultado:
# Name: TestInstance
# Version: 13.0.4001.0
# State: Running
# Auto Start: No
# Connection String: (localdb)\TestInstance
```

### Regedit

1. Win + R ? `regedit`
2. Navegar: `HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0`
3. Verificar valor "Version"

---

## ?? Condições Usadas

### DetectCondition

```xml
<MsiPackage DetectCondition="SqlLocalDBInstalled" ... />
```

**O que faz:**
- Define variável que indica se SQL LocalDB está instalado
- Se true ? Mostra como "Instalado" na UI

### InstallCondition

```xml
<MsiPackage InstallCondition="InstallLocalDB AND NOT SqlLocalDBInstalled" ... />
```

**O que faz:**
- Define quando instalar
- Duas condições:
  1. `InstallLocalDB = true` (usuário escolheu instalar)
  2. `NOT SqlLocalDBInstalled = true` (não está instalado)
- Ambas devem ser TRUE para instalar

### Lógica Completa

```
SE SqlLocalDBInstalled = true ENTÃO
  NOT SqlLocalDBInstalled = false
  InstallLocalDB AND false = false
  Resultado: PULAR instalação
FIM SE

SE SqlLocalDBInstalled = false E InstallLocalDB = true ENTÃO
  NOT SqlLocalDBInstalled = true
  true AND true = true
  Resultado: INSTALAR SQL LocalDB
FIM SE

SE SqlLocalDBInstalled = false E InstallLocalDB = false ENTÃO
  NOT SqlLocalDBInstalled = true
  false AND true = false
  Resultado: PULAR instalação (usuário não escolheu)
FIM SE
```

---

## ?? Propriedades MSI

### IACCEPTSQLLOCALDBLICENSETERMS

```xml
<MsiProperty Name="IACCEPTSQLLOCALDBLICENSETERMS" Value="YES" />
```

**O que faz:**
- Aceita automaticamente os termos de licença do SQL LocalDB
- **OBRIGATÓRIO** para instalação silenciosa
- Sem isso, MSI falha com erro

**Alternativas:**
- `YES` ? Aceita (recomendado)
- `NO` ? Não aceita (instalação falha)
- Omitir ? Instalação falha

### INSTALLLEVEL

```xml
<MsiProperty Name="INSTALLLEVEL" Value="1" />
```

**O que faz:**
- Define nível de instalação
- 1 = Instalação completa (todos os componentes)

**Níveis disponíveis:**
- 1 = Completo (padrão)
- 2 = Típico
- 3 = Mínimo
- 4 = Custom

---

## ?? Cenários de Instalação

### Cenário 1: SQL LocalDB NÃO Instalado + Usuário Escolheu Instalar

```
1. Bootstrapper inicia
   ?
2. Usuário marca [X] Instalar SQL LocalDB
   InstallLocalDB = 1 (true)
   ?
3. RegistrySearch busca chave
   Chave NÃO existe
   SqlLocalDBInstalled = false
   ?
4. MsiPackage avalia InstallCondition
   true AND NOT false = true AND true = true ? INSTALAR
   ?
5. Executa MSI
   msiexec /i SqlLocalDB.msi /quiet IACCEPTSQLLOCALDBLICENSETERMS=YES
   ?
6. Aguarda conclusão (~60 segundos)
   ?
7. Exit code 0 ? Sucesso
   ?
8. Próximo pacote (App Comandas)
```

**Tempo:** ~60 segundos

### Cenário 2: SQL LocalDB JÁ Instalado

```
1. Bootstrapper inicia
   ?
2. Usuário marca [X] Instalar SQL LocalDB
   InstallLocalDB = 1 (true)
   ?
3. RegistrySearch busca chave
   Chave EXISTE
   SqlLocalDBVersion = "13.0.4001.0"
   SqlLocalDBInstalled = true
   ?
4. MsiPackage avalia InstallCondition
   true AND NOT true = true AND false = false ? NÃO INSTALAR
   ?
5. PULA instalação (0 segundos)
   ?
6. Próximo pacote (App Comandas)
```

**Tempo:** 0 segundos (pulado)

### Cenário 3: Usuário NÃO Escolheu Instalar

```
1. Bootstrapper inicia
   ?
2. Usuário desmarca [ ] Instalar SQL LocalDB
   InstallLocalDB = 0 (false)
   ?
3. RegistrySearch busca chave
   (detecção executada, mas não importa)
   ?
4. MsiPackage avalia InstallCondition
   false AND NOT SqlLocalDBInstalled = false ? NÃO INSTALAR
   ?
5. PULA instalação (0 segundos)
   ?
6. Próximo pacote (App Comandas)
```

**Tempo:** 0 segundos (pulado)

---

## ? Benefícios da Estratégia

### 1. MSI Nativo

**Gerenciamento pelo Windows:**
- ? Instalação transacional
- ? Rollback automático
- ? Cache integrado
- ? Desinstalação automática

### 2. Detecção Simples

**Apenas 2 pesquisas:**
- Buscar versão
- Verificar existência

**Confiável:**
- Registro oficial da Microsoft
- Chave fixa e documentada

### 3. Componente Opcional

**Vital="no":**
- Instalação continua se falhar
- Usuário decide se instala
- Flexibilidade máxima

### 4. Tempo Otimizado

| Cenário | Tempo |
|---------|-------|
| **SQL LocalDB instalado** | 0s (pulado) |
| **Usuário não escolheu** | 0s (pulado) |
| **Instalação necessária** | ~60s |

---

## ?? Como Testar

### Teste 1: Sistema SEM SQL LocalDB + Usuário Escolhe Instalar

```powershell
# 1. Verificar que não tem SQL LocalDB
SqlLocalDB info
# Resultado: Erro "SqlLocalDB não encontrado"

# 2. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 3. Marcar [X] Instalar SQL LocalDB

# 4. Observar que SQL LocalDB é instalado
# Progresso: "Instalando SQL Server LocalDB... (60s)"

# 5. Verificar novamente
SqlLocalDB info
# Resultado: MSSQLLocalDB
```

### Teste 2: Sistema COM SQL LocalDB

```powershell
# 1. Verificar que tem SQL LocalDB
$key = "HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0"
Test-Path $key
# Resultado: True

# 2. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 3. Marcar [X] Instalar SQL LocalDB

# 4. Observar que SQL LocalDB é PULADO
# Progresso: Pula direto para App Comandas (0s)
```

### Teste 3: Usuário NÃO Escolhe Instalar

```powershell
# 1. Executar Bootstrapper
.\bin\Release\App Comandas - Setup.exe

# 2. Desmarcar [ ] Instalar SQL LocalDB

# 3. Observar que SQL LocalDB é PULADO
# Progresso: Pula direto para App Comandas (0s)
```

---

## ?? Resumo

### Configuração Implementada

| Item | Valor |
|------|-------|
| **Arquivo** | `SqlLocalDB.msi` |
| **Tipo** | MSI (Windows Installer Package) |
| **Tamanho** | ~63 MB |
| **Versão** | 13.0 (SQL Server 2016 LocalDB) |
| **Compressed** | ? yes |
| **Vital** | ? no (opcional) |
| **DetectCondition** | `SqlLocalDBInstalled` |
| **InstallCondition** | `InstallLocalDB AND NOT SqlLocalDBInstalled` |
| **Propriedades** | IACCEPTSQLLOCALDBLICENSETERMS=YES, INSTALLLEVEL=1 |

### Motivo da Escolha do MSI

| Razão | Benefício |
|-------|-----------|
| **1. Integração WiX** | Suporte nativo, detecção automática |
| **2. Windows Installer** | Gerenciamento transacional, rollback |
| **3. Propriedades** | Configuração direta via MsiProperty |
| **4. Rollback** | Automático em caso de erro |
| **5. Desinstalação** | Gerenciada automaticamente |
| **6. Flexibilidade** | Vital="no" permite instalação opcional |

### Estratégia de Detecção

**Chave do Registro:**
```
HKLM\SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions\13.0
```

**Valor:** `Version` (ex: "13.0.4001.0")

**Lógica:**
- Se chave existe ? Instalado ? Pular
- Se chave não existe E usuário escolheu ? Instalar
- Se usuário não escolheu ? Pular

**Tempo:**
- Instalado: 0s (pulado)
- Usuário não escolheu: 0s (pulado)
- Instalação necessária: ~60s

---

**? SQL LOCALDB COMPLETAMENTE CONFIGURADO!**

**Arquivo:** ? `SqlLocalDB.msi`  
**Tipo:** ? MSI (melhor integração com WiX)  
**Tamanho:** ? 63 MB  
**Status:** ? Opcional (Vital="no")  
**Detecção:** ? Automática via registro  
**Instalação:** ? Silenciosa (IACCEPTSQLLOCALDBLICENSETERMS=YES)  
**Condição:** ? `InstallLocalDB AND NOT SqlLocalDBInstalled`  
**Flexibilidade:** ? Usuário decide se instala  

**Pronto para uso!** ?????
