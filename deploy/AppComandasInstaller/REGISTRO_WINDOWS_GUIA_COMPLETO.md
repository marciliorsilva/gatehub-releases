# ?? Guia Completo - Registro do Windows no Instalador

## MH ACESSO - Sistema de Comandas

---

## ?? Índice

1. [Visão Geral](#visão-geral)
2. [Estrutura do Registro](#estrutura-do-registro)
3. [Configuração no WiX](#configuração-no-wix)
4. [Leitura na Aplicação C#](#leitura-na-aplicação-c)
5. [Boas Práticas](#boas-práticas)
6. [Exemplos de Uso](#exemplos-de-uso)
7. [Troubleshooting](#troubleshooting)

---

## ?? Visão Geral

### O que são Chaves de Registro?

O **Registro do Windows** é um banco de dados hierárquico que armazena configurações e informações do sistema operacional e aplicações.

### Por que usar no Instalador?

? **Armazenar informações de instalação**  
? **Permitir que a aplicação se localize**  
? **Salvar configurações persistentes**  
? **Permitir upgrades e manutenção**  
? **Integração com Windows**

---

## ??? Estrutura do Registro

### Hierarquia Implementada

```
HKEY_LOCAL_MACHINE (HKLM) - Sistema
??? Software\
    ??? MH ACESSO\
        ??? Sistema de Comandas\
            ??? Version: "1.0.0.0"
            ??? InstallPath: "C:\Program Files\MH ACESSO\"
            ??? InstallDate: "2025-01-21"
            ??? ProductName: "MH ACESSO - Sistema de Comandas"
            ??? Manufacturer: "MH ACESSO"
            ??? ProductCode: "{GUID}"
            ??? UpgradeCode: "{GUID}"
            ??? ExecutablePath: "C:\Program Files\MH ACESSO\projetoTelasMordenas.exe"
            ??? FrontendPath: "C:\Program Files\MH ACESSO\ui\dist\"
            ??? ConfigPath: "C:\Program Files\MH ACESSO\appsettings.json"
            ?
            ??? Settings\
            ?   ??? DefaultPort: 5000 (DWORD)
            ?   ??? StartupMode: 0 (DWORD)
            ?   ??? EnableLogging: 1 (DWORD)
            ?   ??? LogLevel: 0 (DWORD)
            ?   ??? LogPath: "C:\Program Files\MH ACESSO\logs\"
            ?
            ??? Uninstall\
                ??? CanUninstall: 1 (DWORD)
                ??? RemoveUserData: 0 (DWORD)
                ??? BackupBeforeUninstall: 0 (DWORD)

HKEY_CURRENT_USER (HKCU) - Usuário
??? Software\
    ??? MH ACESSO\
        ??? Sistema de Comandas\
            ??? UserPreferences\
                ??? Theme: 2 (DWORD) [0=Light, 1=Dark, 2=Auto]
                ??? Language: "pt-BR" (String)
                ??? LastWindow: "" (String)
                ??? RunAtStartup: 0 (DWORD)
```

### Diferenças HKLM vs HKCU

| Aspecto | HKLM | HKCU |
|---------|------|------|
| **Escopo** | Todos os usuários | Usuário atual |
| **Permissões** | Requer admin para escrever | Não requer admin |
| **Uso** | Configurações globais | Preferências do usuário |
| **Persistência** | Sistema todo | Por usuário |
| **Instalador** | Escreve durante instalação | Escreve ao executar app |

---

## ?? Configuração no WiX

### AppComponents.wxs Completo

```xml
<!-- ==========================================================================
     REGISTRO - Chave de Aplicação
     ========================================================================== -->
<Fragment>
  <ComponentGroup Id="AppRegistry" Directory="INSTALLFOLDER">
    
    <!-- ====================================================================
         HKLM - Chaves do Sistema
         ==================================================================== -->
    <Component Id="RegistryEntriesSystem" 
               Guid="F5A6B7C8-D9E0-4F1A-E3B4-2C5D6E7F8A9B" 
               Win64="yes">
      
      <RegistryKey Root="HKLM" 
                   Key="Software\MH ACESSO\Sistema de Comandas"
                   ForceCreateOnInstall="yes">
        
        <!-- Versão instalada -->
        <RegistryValue Type="string" 
                       Name="Version" 
                       Value="[ProductVersion]" />
        
        <!-- Pasta de instalação -->
        <RegistryValue Type="string" 
                       Name="InstallPath" 
                       Value="[INSTALLFOLDER]" 
                       KeyPath="yes" />
        
        <!-- Data de instalação -->
        <RegistryValue Type="string" 
                       Name="InstallDate" 
                       Value="[Date]" />
        
        <!-- Nome do produto -->
        <RegistryValue Type="string" 
                       Name="ProductName" 
                       Value="[ProductName]" />
        
        <!-- Fabricante -->
        <RegistryValue Type="string" 
                       Name="Manufacturer" 
                       Value="[Manufacturer]" />
        
        <!-- Código do produto -->
        <RegistryValue Type="string" 
                       Name="ProductCode" 
                       Value="[ProductCode]" />
        
        <!-- Código de upgrade -->
        <RegistryValue Type="string" 
                       Name="UpgradeCode" 
                       Value="[UpgradeCode]" />
        
        <!-- Executável principal -->
        <RegistryValue Type="string" 
                       Name="ExecutablePath" 
                       Value="[INSTALLFOLDER]projetoTelasMordenas.exe" />
        
        <!-- Caminho do frontend -->
        <RegistryValue Type="string" 
                       Name="FrontendPath" 
                       Value="[INSTALLFOLDER]ui\dist\" />
        
        <!-- Caminho de configuração -->
        <RegistryValue Type="string" 
                       Name="ConfigPath" 
                       Value="[INSTALLFOLDER]appsettings.json" />
        
      </RegistryKey>
      
    </Component>
    
    <!-- ====================================================================
         HKLM - Configurações Padrão
         ==================================================================== -->
    <Component Id="RegistryDefaultSettings" 
               Guid="B7C8D9E0-F1A2-4B3C-A4D5-4E6F7A8B9C0D" 
               Win64="yes">
      
      <RegistryKey Root="HKLM" 
                   Key="Software\MH ACESSO\Sistema de Comandas\Settings"
                   ForceCreateOnInstall="yes">
        
        <!-- Porta padrão -->
        <RegistryValue Type="integer" 
                       Name="DefaultPort" 
                       Value="5000" 
                       KeyPath="yes" />
        
        <!-- Modo de inicialização -->
        <RegistryValue Type="integer" 
                       Name="StartupMode" 
                       Value="0" />
        
        <!-- Habilitar log -->
        <RegistryValue Type="integer" 
                       Name="EnableLogging" 
                       Value="1" />
        
        <!-- Nível de log -->
        <RegistryValue Type="integer" 
                       Name="LogLevel" 
                       Value="0" />
        
        <!-- Caminho de logs -->
        <RegistryValue Type="string" 
                       Name="LogPath" 
                       Value="[INSTALLFOLDER]logs\" />
        
      </RegistryKey>
      
    </Component>
    
    <!-- ====================================================================
         HKCU - Preferências do Usuário
         ==================================================================== -->
    <Component Id="RegistryUserPreferences" 
               Guid="C8D9E0F1-A2B3-4C4D-B5E6-5F7A8B9C0D1E">
      
      <RegistryKey Root="HKCU" 
                   Key="Software\MH ACESSO\Sistema de Comandas\UserPreferences"
                   ForceCreateOnInstall="yes">
        
        <!-- Tema -->
        <RegistryValue Type="integer" 
                       Name="Theme" 
                       Value="2" 
                       KeyPath="yes" />
        
        <!-- Idioma -->
        <RegistryValue Type="string" 
                       Name="Language" 
                       Value="pt-BR" />
        
        <!-- Executar ao iniciar -->
        <RegistryValue Type="integer" 
                       Name="RunAtStartup" 
                       Value="0" />
        
      </RegistryKey>
      
    </Component>
    
  </ComponentGroup>
</Fragment>
```

### Elementos Importantes

#### 1. RegistryKey

```xml
<RegistryKey Root="HKLM" 
             Key="Software\MH ACESSO\Sistema de Comandas"
             ForceCreateOnInstall="yes">
```

**Propriedades:**
- `Root`: Raiz do registro (HKLM, HKCU, HKCR, HKU, HKPD)
- `Key`: Caminho da chave
- `ForceCreateOnInstall`: Criar mesmo se não existir

#### 2. RegistryValue

```xml
<RegistryValue Type="string" 
               Name="Version" 
               Value="[ProductVersion]" 
               KeyPath="yes" />
```

**Propriedades:**
- `Type`: Tipo do valor (string, integer, binary, expandable, multiString)
- `Name`: Nome do valor
- `Value`: Valor (pode usar variáveis WiX)
- `KeyPath`: Define como KeyPath do Component

#### 3. Variáveis WiX Disponíveis

| Variável | Descrição | Exemplo |
|----------|-----------|---------|
| `[ProductVersion]` | Versão do produto | "1.0.0.0" |
| `[ProductName]` | Nome do produto | "MH ACESSO - Sistema de Comandas" |
| `[Manufacturer]` | Fabricante | "MH ACESSO" |
| `[ProductCode]` | GUID do produto | "{GUID gerado}" |
| `[UpgradeCode]` | GUID de upgrade | "{GUID fixo}" |
| `[INSTALLFOLDER]` | Pasta de instalação | "C:\Program Files\MH ACESSO\" |
| `[Date]` | Data de instalação | "2025-01-21" |
| `[Time]` | Hora de instalação | "14:30:00" |

---

## ?? Leitura na Aplicação C#

### RegistryService.cs

A aplicação C# pode ler as chaves do registro usando a classe `RegistryService`:

```csharp
using projetoTelasMordenas.Services;

// Obter informações individuais
string? version = RegistryService.GetInstalledVersion();
string? installPath = RegistryService.GetInstallPath();
int defaultPort = RegistryService.GetDefaultPort();

// Obter todas as informações
RegistryInfo info = RegistryService.GetAllInfo();
Console.WriteLine($"Versão: {info.Version}");
Console.WriteLine($"Caminho: {info.InstallPath}");
Console.WriteLine($"Porta: {info.DefaultPort}");
```

### Métodos Disponíveis

#### Leitura de Informações do Sistema (HKLM)

```csharp
string? version = RegistryService.GetInstalledVersion();
string? installPath = RegistryService.GetInstallPath();
string? installDate = RegistryService.GetInstallDate();
string? productCode = RegistryService.GetProductCode();
string? executablePath = RegistryService.GetExecutablePath();
string? frontendPath = RegistryService.GetFrontendPath();
string? configPath = RegistryService.GetConfigPath();
```

#### Leitura de Configurações (HKLM)

```csharp
int port = RegistryService.GetDefaultPort();
int logLevel = RegistryService.GetLogLevel();
string? logPath = RegistryService.GetLogPath();
bool loggingEnabled = RegistryService.IsLoggingEnabled();
```

#### Leitura de Preferências do Usuário (HKCU)

```csharp
int theme = RegistryService.GetUserTheme();
string language = RegistryService.GetUserLanguage();
bool runAtStartup = RegistryService.GetRunAtStartup();
```

#### Escrita de Preferências do Usuário (HKCU)

```csharp
bool success = RegistryService.SetUserTheme(1); // Dark
bool success = RegistryService.SetUserLanguage("en-US");
bool success = RegistryService.SetRunAtStartup(true);
```

#### Verificação

```csharp
bool isInstalled = RegistryService.IsInstalled();
```

---

## ? Boas Práticas

### 1. HKLM vs HKCU

**Use HKLM para:**
- ? Informações de instalação
- ? Configurações globais
- ? Caminhos de arquivos
- ? Versões

**Use HKCU para:**
- ? Preferências do usuário
- ? Tema, idioma
- ? Configurações que podem variar por usuário

### 2. Tipos de Dados Corretos

```xml
<!-- String -->
<RegistryValue Type="string" Name="Path" Value="C:\..." />

<!-- Integer (DWORD 32-bit) -->
<RegistryValue Type="integer" Name="Port" Value="5000" />

<!-- Binary -->
<RegistryValue Type="binary" Name="Data" Value="01020304" />

<!-- Expandable (com variáveis de ambiente) -->
<RegistryValue Type="expandable" Name="TempPath" Value="%TEMP%\app" />

<!-- Multi-string (array de strings) -->
<RegistryValue Type="multiString" Name="Paths" Value="path1[~]path2[~]path3" />
```

### 3. KeyPath Obrigatório

```xml
<!-- ? CORRETO - Um valor como KeyPath -->
<Component Id="..." Guid="..." Win64="yes">
  <RegistryKey ...>
    <RegistryValue ... KeyPath="yes" />
    <RegistryValue ... />
  </RegistryKey>
</Component>

<!-- ? ERRADO - Sem KeyPath -->
<Component Id="..." Guid="..." Win64="yes">
  <RegistryKey ...>
    <RegistryValue ... />  <!-- Sem KeyPath! -->
  </RegistryKey>
</Component>
```

### 4. Estrutura Hierárquica

```xml
<!-- ? BOM - Organizado em subchaves -->
Software\MH ACESSO\Sistema de Comandas\
    Settings\
    Uninstall\
    UserPreferences\

<!-- ? RUIM - Tudo em uma chave -->
Software\MH ACESSO\Sistema de Comandas\
    (20 valores diferentes misturados)
```

### 5. Nomeação Clara

```xml
<!-- ? BOM -->
<RegistryValue Name="InstallPath" ... />
<RegistryValue Name="DefaultPort" ... />
<RegistryValue Name="EnableLogging" ... />

<!-- ? RUIM -->
<RegistryValue Name="path" ... />
<RegistryValue Name="p" ... />
<RegistryValue Name="log" ... />
```

### 6. Documentar Valores

```xml
<!-- Tema (0=Light, 1=Dark, 2=Auto) -->
<RegistryValue Type="integer" Name="Theme" Value="2" />

<!-- Nível de log (0=Info, 1=Warning, 2=Error, 3=Debug) -->
<RegistryValue Type="integer" Name="LogLevel" Value="0" />
```

### 7. Fallbacks na Aplicação

```csharp
public static int GetDefaultPort()
{
    try
    {
        // Tentar ler do registro
        using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(KEY))
        {
            object? value = key?.GetValue("DefaultPort");
            if (value != null && int.TryParse(value.ToString(), out int port))
            {
                return port;
            }
        }
    }
    catch
    {
        // Ignorar erros
    }

    return 5000; // Fallback se registro não existir
}
```

---

## ?? Exemplos de Uso

### Exemplo 1: Verificar se está instalado

```csharp
if (RegistryService.IsInstalled())
{
    Console.WriteLine("Aplicação instalada via MSI");
    string? version = RegistryService.GetInstalledVersion();
    Console.WriteLine($"Versão: {version}");
}
else
{
    Console.WriteLine("Executando em modo desenvolvimento");
}
```

### Exemplo 2: Obter caminho de instalação

```csharp
string? installPath = RegistryService.GetInstallPath();

if (!string.IsNullOrEmpty(installPath))
{
    string frontendPath = Path.Combine(installPath, "ui", "dist");
    Console.WriteLine($"Frontend em: {frontendPath}");
}
```

### Exemplo 3: Configurar preferências do usuário

```csharp
// Ler tema atual
int theme = RegistryService.GetUserTheme();

// Alternar tema
int newTheme = theme == 0 ? 1 : 0; // Light ? Dark

// Salvar
if (RegistryService.SetUserTheme(newTheme))
{
    Console.WriteLine("Tema atualizado!");
}
```

### Exemplo 4: Usar porta do registro

```csharp
int port = RegistryService.GetDefaultPort();

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls($"http://localhost:{port}");
```

### Exemplo 5: Obter todas as informações

```csharp
RegistryInfo info = RegistryService.GetAllInfo();

Console.WriteLine($"""
    === Informações do Sistema ===
    Versão: {info.Version}
    Instalado em: {info.InstallDate}
    Caminho: {info.InstallPath}
    Porta: {info.DefaultPort}
    Log habilitado: {info.IsLoggingEnabled}
    Tema do usuário: {info.UserTheme}
    Idioma: {info.UserLanguage}
    """);
```

---

## ?? Troubleshooting

### Problema 1: Chaves não são criadas

**Causa:** Component não está incluído no Feature

**Solução:**
```xml
<Feature Id="ProductFeature">
  <ComponentGroupRef Id="AppRegistry" />  <!-- Adicionar! -->
</Feature>
```

### Problema 2: Erro "Access Denied" ao escrever HKLM

**Causa:** Instalador não está rodando como admin

**Solução:** Garantir `InstallScope="perMachine"` no Product.wxs

### Problema 3: Valores não aparecem no regedit

**Causa:** Win64="yes" em sistema 64-bit

**Verificar:**
- HKLM\Software\WOW6432Node\ (32-bit em 64-bit)
- HKLM\Software\ (64-bit nativo)

**Solução:** Usar `Win64="yes"` no Component

### Problema 4: Aplicação não consegue ler

**Causa:** Permissões insuficientes

**Solução:** HKLM requer leitura (geralmente OK), HKCU não

### Problema 5: Chaves não são removidas ao desinstalar

**Causa:** Padrão do WiX é manter configurações do usuário

**Solução:** Adicionar RemoveFile ou usar `Permanent="no"`

---

## ?? Checklist

### No WiX (AppComponents.wxs)

- [x] Component com GUID único
- [x] RegistryKey com Root e Key corretos
- [x] RegistryValues com Type e Name
- [x] Um RegistryValue como KeyPath
- [x] ComponentGroup incluído no Feature
- [x] Win64="yes" para sistemas 64-bit

### Na Aplicação C#

- [x] RegistryService.cs criado
- [x] Métodos de leitura implementados
- [x] Fallbacks para valores padrão
- [x] Try-catch para erros
- [x] Testes de leitura funcionando

---

## ?? Referências

- [WiX RegistryKey](https://wixtoolset.org/documentation/manual/v3/xsd/wix/registrykey.html)
- [WiX RegistryValue](https://wixtoolset.org/documentation/manual/v3/xsd/wix/registryvalue.html)
- [Microsoft Registry](https://docs.microsoft.com/windows/win32/sysinfo/registry)

---

**Criado por:** Copilot  
**Data:** 2025-01-21  
**Versão:** 1.0
