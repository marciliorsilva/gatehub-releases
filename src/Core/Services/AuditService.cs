using System.Text.Json;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço de auditoria para registrar ações administrativas
    /// </summary>
    public class AuditService
    {
        private readonly string _logDirectory;
        private readonly object _lockObject = new object();

        public AuditService()
        {
            // Criar diretório de logs se não existir
            _logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHAcesso",
                "Logs",
                "Audit"
            );

            Directory.CreateDirectory(_logDirectory);
        }

        /// <summary>
        /// Registra criação de usuário
        /// </summary>
        public void LogUserCreation(string performedBy, string createdUsername, string createdRole, bool success, string? errorMessage = null)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "CREATE_USER",
                PerformedBy = performedBy,
                Target = createdUsername,
                TargetRole = createdRole,
                Success = success,
                ErrorMessage = errorMessage,
                IPAddress = "localhost" // Em ambiente WebView2
            };

            WriteLog(logEntry);
            LoggerService.Debug($"[AuditService] Criação de usuário registrada: {performedBy} criou '{createdUsername}' (role={createdRole}, success={success})");
            WriteConsoleLog("USER_CREATION", performedBy, createdUsername, success);
        }

        /// <summary>
        /// Registra atualização de usuário
        /// </summary>
        public void LogUserUpdate(string performedBy, string targetUsername, Dictionary<string, object> changes, bool success, string? errorMessage = null)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "UPDATE_USER",
                PerformedBy = performedBy,
                Target = targetUsername,
                Changes = changes,
                Success = success,
                ErrorMessage = errorMessage
            };

            WriteLog(logEntry);
            LoggerService.Debug($"[AuditService] Atualização de usuário registrada: {performedBy} atualizou '{targetUsername}' (success={success})");
            WriteConsoleLog("USER_UPDATE", performedBy, targetUsername, success);
        }

        /// <summary>
        /// Registra bloqueio/desbloqueio de usuário
        /// </summary>
        public void LogUserStatusChange(string performedBy, string targetUsername, bool newStatus, bool success, string? errorMessage = null)
        {
            var action = newStatus ? "ACTIVATE_USER" : "BLOCK_USER";
            
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = action,
                PerformedBy = performedBy,
                Target = targetUsername,
                NewStatus = newStatus ? "ACTIVE" : "BLOCKED",
                Success = success,
                ErrorMessage = errorMessage
            };

            WriteLog(logEntry);
            LoggerService.Debug($"[AuditService] Mudança de status registrada: {performedBy} {action} '{targetUsername}' (success={success})");
            WriteConsoleLog(action, performedBy, targetUsername, success);
        }

        // =====================================================================
        //  Auditoria de licenciamento
        // =====================================================================

        /// <summary>
        /// Registra ativação de licença (sucesso ou falha).
        /// </summary>
        public void LogLicenseActivation(string serial, bool success, string? reason = null)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_ACTIVATION",
                Serial = serial,
                Success = success,
                Reason = reason,
                Severity = success ? "INFO" : "WARNING"
            };

            WriteLog(logEntry);
            LoggerService.Debug($"[AuditService] Ativação de licença: {serial} (success={success}, reason={reason})");
        }

        /// <summary>
        /// Registra validação de licença com a API.
        /// </summary>
        public void LogLicenseValidation(string serial, string status, string? reason = null)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_VALIDATION",
                Serial = serial,
                Status = status,
                Success = status is "valid" or "valid_offline",
                Reason = reason,
                Severity = status is "valid" or "valid_offline" ? "INFO" : "WARNING"
            };

            WriteLog(logEntry);
            LoggerService.Debug($"[AuditService] Validação de licença: {serial} (status={status})");
        }

        /// <summary>
        /// Registra falha de assinatura da licença local — sinal forte de adulteração.
        /// </summary>
        public void LogSignatureFailure(string? serial, string reason)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_SIGNATURE_FAILURE",
                Serial = serial,
                Reason = reason,
                Success = false,
                Severity = "ERROR"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] ADULTERAÇÃO - Assinatura inválida: serial={serial}, reason={reason}");
            Console.WriteLine($"[SECURITY] ADULTERAÇÃO: assinatura de licença inválida (serial={serial})");
        }

        /// <summary>
        /// Registra divergência de machineId — licença de outra máquina usada localmente.
        /// </summary>
        public void LogMachineDivergence(string? serial, string expectedMachineId, string actualMachineId)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_MACHINE_DIVERGENCE",
                Serial = serial,
                ExpectedMachineId = expectedMachineId,
                ActualMachineId = actualMachineId,
                Success = false,
                Severity = "ERROR"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] ADULTERAÇÃO - Divergência de máquina: serial={serial}, expected={expectedMachineId}, actual={actualMachineId}");
            Console.WriteLine($"[SECURITY] ADULTERAÇÃO: machineId divergente (serial={serial})");
        }

        /// <summary>
        /// Registra anomalia de relógio — relógio local atrasado em relação ao lastValidatedAt assinado.
        /// </summary>
        public void LogClockAnomaly(string? serial, DateTime signedTimestamp, DateTime localNow, TimeSpan delta)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_CLOCK_ANOMALY",
                Serial = serial,
                SignedTimestamp = signedTimestamp,
                LocalNow = localNow,
                DeltaSeconds = (int)delta.TotalSeconds,
                Success = false,
                Severity = "WARNING"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] Anomalia de relógio: serial={serial}, delta={delta.TotalSeconds:F0}s");
        }

        /// <summary>
        /// Registra expiração da janela offline — licença precisa de revalidação.
        /// </summary>
        public void LogOfflineGraceExpiry(string? serial, DateTime lastValidationAt, int graceDays)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_OFFLINE_GRACE_EXPIRED",
                Serial = serial,
                LastValidationAt = lastValidationAt,
                GraceDays = graceDays,
                Success = false,
                Severity = "WARNING"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] Janela offline expirada: serial={serial}, lastValidation={lastValidationAt:O}, graceDays={graceDays}");
        }

        /// <summary>
        /// Registra evento de adulteração genérico para ser reportado à API.
        /// </summary>
        public void LogTamperEvent(string tamperType, string? serial, string detail)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LICENSE_TAMPER_EVENT",
                TamperType = tamperType,
                Serial = serial,
                Detail = detail,
                Success = false,
                Severity = "ERROR"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] ADULTERAÇÃO detectada: type={tamperType}, serial={serial}, detail={detail}");
            Console.WriteLine($"[SECURITY] ADULTERAÇÃO: {tamperType} (serial={serial})");
        }

        /// <summary>
        /// Registra tentativa de acesso não autorizado
        /// </summary>
        public void LogUnauthorizedAccess(string username, string attemptedAction, string reason)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "UNAUTHORIZED_ACCESS",
                PerformedBy = username,
                AttemptedAction = attemptedAction,
                Reason = reason,
                Success = false,
                Severity = "WARNING"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] Tentativa não autorizada: {username} tentou {attemptedAction} - Motivo: {reason}");
            Console.WriteLine($"[SECURITY] ??  Tentativa não autorizada: {username} tentou {attemptedAction} - Motivo: {reason}");
        }

        /// <summary>
        /// Registra login bem-sucedido
        /// </summary>
        public void LogSuccessfulLogin(string username, string role)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LOGIN_SUCCESS",
                Username = username,
                Role = role,
                Success = true
            };

            WriteLog(logEntry);
            LoggerService.Debug($"[AuditService] Login bem-sucedido: {username} (role={role})");
            Console.WriteLine($"[AUDIT] ? Login bem-sucedido: {username} ({role})");
        }

        /// <summary>
        /// Registra falha de login
        /// </summary>
        public void LogFailedLogin(string username, string reason)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Action = "LOGIN_FAILED",
                Username = username,
                Reason = reason,
                Success = false,
                Severity = "WARNING"
            };

            WriteLog(logEntry);
            LoggerService.Warning($"[AuditService] Falha de login: {username} - {reason}");
            Console.WriteLine($"[SECURITY] ??  Falha de login: {username} - {reason}");
        }

        /// <summary>
        /// Escreve log em arquivo
        /// </summary>
        private void WriteLog(object logEntry)
        {
            try
            {
                lock (_lockObject)
                {
                    // Arquivo diário
                    string fileName = $"audit_{DateTime.UtcNow:yyyy-MM-dd}.json";
                    string filePath = Path.Combine(_logDirectory, fileName);

                    // Serializar e adicionar ao arquivo
                    string json = JsonSerializer.Serialize(logEntry, new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });

                    File.AppendAllText(filePath, json + ",\n");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AUDIT] ? Erro ao escrever log de auditoria: {ex.Message}");
                LoggerService.Error(ex, "[AuditService] Erro ao escrever log de auditoria em arquivo");
            }
        }

        /// <summary>
        /// Escreve log formatado não console
        /// </summary>
        private void WriteConsoleLog(string action, string performedBy, string target, bool success)
        {
            string status = success ? "?" : "?";
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            
            Console.WriteLine($"[AUDIT] {status} [{timestamp}] {action}: {performedBy} ? {target}");
        }

        /// <summary>
        /// Obtém logs de auditoria de um período
        /// </summary>
        public List<string> GetAuditLogs(DateTime from, DateTime to)
        {
            var logs = new List<string>();

            try
            {
                // Listar todos os arquivos do período
                for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
                {
                    string fileName = $"audit_{date:yyyy-MM-dd}.json";
                    string filePath = Path.Combine(_logDirectory, fileName);

                    if (File.Exists(filePath))
                    {
                        logs.Add(File.ReadAllText(filePath));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AUDIT] ? Erro ao ler logs: {ex.Message}");
                LoggerService.Error(ex, "[AuditService] Erro ao ler logs de auditoria");
            }

            return logs;
        }

        /// <summary>
        /// Limpa logs antigos (mais de 90 dias)
        /// </summary>
        public void CleanOldLogs(int daysToKeep = 90)
        {
            try
            {
                var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
                var files = Directory.GetFiles(_logDirectory, "audit_*.json");

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTimeUtc < cutoffDate)
                    {
                        fileInfo.Delete();
                        Console.WriteLine($"[AUDIT] ???  Log antigo removido: {fileInfo.Name}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AUDIT] ? Erro ao limpar logs antigos: {ex.Message}");
                LoggerService.Error(ex, "[AuditService] Erro ao limpar logs antigos de auditoria");
            }
        }
    }
}

