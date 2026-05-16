using System.Text.Json;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço de auditoria para registrar ações administrativas e eventos de licenciamento.
    /// </summary>
    public class AuditService
    {
        private readonly string _logDirectory;
        private readonly object _lockObject = new object();

        public AuditService()
        {
            _logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHControladoras",
                "Logs",
                "Audit"
            );

            Directory.CreateDirectory(_logDirectory);
        }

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
        }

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
            LoggerService.Warning($"[AuditService] ADULTERAÇÃO - Divergência de máquina: serial={serial}");
        }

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
            LoggerService.Warning($"[AuditService] Janela offline expirada: serial={serial}, graceDays={graceDays}");
        }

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
            LoggerService.Warning($"[AuditService] ADULTERAÇÃO detectada: type={tamperType}, serial={serial}");
        }

        private void WriteLog(object logEntry)
        {
            try
            {
                lock (_lockObject)
                {
                    string fileName = $"audit_{DateTime.UtcNow:yyyy-MM-dd}.json";
                    string filePath = Path.Combine(_logDirectory, fileName);
                    string json = JsonSerializer.Serialize(logEntry, new JsonSerializerOptions { WriteIndented = true });
                    File.AppendAllText(filePath, json + ",\n");
                }
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AuditService] Erro ao escrever log de auditoria em arquivo");
            }
        }
    }
}
