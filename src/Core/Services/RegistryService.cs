using Microsoft.Win32;
using System;
using System.IO;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para ler informações do Registro do Windows
    /// criadas durante a instalação do MH ACESSO
    /// </summary>
    public class RegistryService
    {
        // Constantes para as chaves do registro
        private const string REGISTRY_KEY_BASE = @"Software\MH ACESSO\Sistema de Comandas";
        private const string REGISTRY_KEY_SETTINGS = @"Software\MH ACESSO\Sistema de Comandas\Settings";
        private const string REGISTRY_KEY_UNINSTALL = @"Software\MH ACESSO\Sistema de Comandas\Uninstall";
        private const string REGISTRY_KEY_USER_PREFS = @"Software\MH ACESSO\Sistema de Comandas\UserPreferences";

        /// <summary>
        /// Obtém a versão instalada da aplicação
        /// </summary>
        public static string? GetInstalledVersion()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo versão instalada do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("Version") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler versão: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler versão instalada do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém o caminho de instalação da aplicação
        /// </summary>
        public static string? GetInstallPath()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo caminho de instalação do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("InstallPath") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler caminho de instalação: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler caminho de instalação do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém a data de instalação
        /// </summary>
        public static string? GetInstallDate()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo data de instalação do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("InstallDate") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler data de instalação: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler data de instalação do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém o ProductCode (GUID) da instalação atual
        /// </summary>
        public static string? GetProductCode()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo ProductCode do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("ProductCode") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler ProductCode: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler ProductCode do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém o caminho completo do executável
        /// </summary>
        public static string? GetExecutablePath()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo caminho do executável do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("ExecutablePath") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler caminho do executável: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler caminho do executável do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém o caminho do frontend (React)
        /// </summary>
        public static string? GetFrontendPath()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo caminho do frontend do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("FrontendPath") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler caminho do frontend: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler caminho do frontend do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém o caminho do arquivo de configuração
        /// </summary>
        public static string? GetConfigPath()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo caminho de configuração do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key?.GetValue("ConfigPath") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler caminho de configuração: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler caminho de configuração do registro");
                return null;
            }
        }

        /// <summary>
        /// Obtém a porta padrão da aplicação
        /// </summary>
        public static int GetDefaultPort()
        {
            try
            {
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_SETTINGS))
                {
                    object? value = key?.GetValue("DefaultPort");
                    if (value != null && int.TryParse(value.ToString(), out int port))
                    {
                        return port;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler porta padrão: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler porta padrão do registro");
            }

            return 5000; // Fallback
        }

        /// <summary>
        /// Obtém o nível de log configurado
        /// </summary>
        public static int GetLogLevel()
        {
            try
            {
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_SETTINGS))
                {
                    object? value = key?.GetValue("LogLevel");
                    if (value != null && int.TryParse(value.ToString(), out int level))
                    {
                        return level;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler nível de log: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler nível de log do registro");
            }

            return 0; // Fallback (Info)
        }

        /// <summary>
        /// Obtém o caminho de logs
        /// </summary>
        public static string? GetLogPath()
        {
            try
            {
                LoggerService.Debug("[RegistryService] Lendo caminho de logs do registro");
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_SETTINGS))
                {
                    return key?.GetValue("LogPath") as string;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler caminho de logs: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler caminho de logs do registro");
                return null;
            }
        }

        /// <summary>
        /// Verifica se o log está habilitado
        /// </summary>
        public static bool IsLoggingEnabled()
        {
            try
            {
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_SETTINGS))
                {
                    object? value = key?.GetValue("EnableLogging");
                    if (value != null && int.TryParse(value.ToString(), out int enabled))
                    {
                        return enabled == 1;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao verificar log habilitado: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao verificar habilitação de log do registro");
            }

            return true; // Fallback (habilitado)
        }

        /// <summary>
        /// Obtém o tema preferido do usuário (HKCU)
        /// </summary>
        public static int GetUserTheme()
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY_USER_PREFS))
                {
                    object? value = key?.GetValue("Theme");
                    if (value != null && int.TryParse(value.ToString(), out int theme))
                    {
                        return theme;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler tema do usuário: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler tema do usuário do registro");
            }

            return 2; // Fallback (Auto)
        }

        /// <summary>
        /// Obtém o idioma preferido do usuário (HKCU)
        /// </summary>
        public static string GetUserLanguage()
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY_USER_PREFS))
                {
                    return key?.GetValue("Language") as string ?? "pt-BR";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao ler idioma do usuário: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao ler idioma do usuário do registro");
                return "pt-BR"; // Fallback
            }
        }

        /// <summary>
        /// Define o tema do usuário (HKCU)
        /// </summary>
        public static bool SetUserTheme(int theme)
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY_USER_PREFS, writable: true))
                {
                    if (key != null)
                    {
                        key.SetValue("Theme", theme, RegistryValueKind.DWord);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao definir tema do usuário: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao definir tema do usuário não registro");
            }

            return false;
        }

        /// <summary>
        /// Define o idioma do usuário (HKCU)
        /// </summary>
        public static bool SetUserLanguage(string language)
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY_USER_PREFS, writable: true))
                {
                    if (key != null)
                    {
                        key.SetValue("Language", language, RegistryValueKind.String);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao definir idioma do usuário: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao definir idioma do usuário não registro");
            }

            return false;
        }

        /// <summary>
        /// Verifica se a aplicação deve executar ao iniciar o Windows (HKCU)
        /// </summary>
        public static bool GetRunAtStartup()
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY_USER_PREFS))
                {
                    object? value = key?.GetValue("RunAtStartup");
                    if (value != null && int.TryParse(value.ToString(), out int enabled))
                    {
                        return enabled == 1;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao verificar RunAtStartup: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao verificar RunAtStartup do registro");
            }

            return false; // Fallback (desabilitado)
        }

        /// <summary>
        /// Define se a aplicação deve executar ao iniciar o Windows (HKCU)
        /// </summary>
        public static bool SetRunAtStartup(bool enabled)
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY_USER_PREFS, writable: true))
                {
                    if (key != null)
                    {
                        key.SetValue("RunAtStartup", enabled ? 1 : 0, RegistryValueKind.DWord);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistryService] Erro ao definir RunAtStartup: {ex.Message}");
                LoggerService.Error(ex, "[RegistryService] Erro ao definir RunAtStartup não registro");
            }

            return false;
        }

        /// <summary>
        /// Obtém todas as informações do registro em um objeto
        /// </summary>
        public static RegistryInfo GetAllInfo()
        {
            return new RegistryInfo
            {
                Version = GetInstalledVersion(),
                InstallPath = GetInstallPath(),
                InstallDate = GetInstallDate(),
                ProductCode = GetProductCode(),
                ExecutablePath = GetExecutablePath(),
                FrontendPath = GetFrontendPath(),
                ConfigPath = GetConfigPath(),
                DefaultPort = GetDefaultPort(),
                LogLevel = GetLogLevel(),
                LogPath = GetLogPath(),
                IsLoggingEnabled = IsLoggingEnabled(),
                UserTheme = GetUserTheme(),
                UserLanguage = GetUserLanguage(),
                RunAtStartup = GetRunAtStartup()
            };
        }

        /// <summary>
        /// Verifica se a aplicação está instalada (chave do registro existe)
        /// </summary>
        public static bool IsInstalled()
        {
            try
            {
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(REGISTRY_KEY_BASE))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Classe para armazenar informações do registro
    /// </summary>
    public class RegistryInfo
    {
        public string? Version { get; set; }
        public string? InstallPath { get; set; }
        public string? InstallDate { get; set; }
        public string? ProductCode { get; set; }
        public string? ExecutablePath { get; set; }
        public string? FrontendPath { get; set; }
        public string? ConfigPath { get; set; }
        public int DefaultPort { get; set; }
        public int LogLevel { get; set; }
        public string? LogPath { get; set; }
        public bool IsLoggingEnabled { get; set; }
        public int UserTheme { get; set; }
        public string? UserLanguage { get; set; }
        public bool RunAtStartup { get; set; }
    }
}

