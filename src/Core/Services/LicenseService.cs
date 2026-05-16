using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Reflection;
using comandasXml.Models;

namespace comandasXml.Services
{
    // ============================================================
    //  DTOs - Requests e Responses da API de licenciamento
    // ============================================================

    internal class ActivateRequest
    {
        [JsonPropertyName("serial")] public string Serial { get; set; } = string.Empty;
        [JsonPropertyName("machineId")] public string MachineId { get; set; } = string.Empty;
        [JsonPropertyName("currentVersion")] public string? CurrentVersion { get; set; }
    }

    internal class ActivateResponseData
    {
        [JsonPropertyName("token")] public string Token { get; set; } = string.Empty;
        [JsonPropertyName("expirationDate")] public DateTime ExpirationDate { get; set; }
        [JsonPropertyName("dashboardEnabled")] public bool DashboardEnabled { get; set; }
        [JsonPropertyName("blocked")] public bool Blocked { get; set; }
        [JsonPropertyName("maxActivations")] public int MaxActivations { get; set; }
        [JsonPropertyName("offlineGraceDays")] public int OfflineGraceDays { get; set; } = 7;
        [JsonPropertyName("entitlements")] public LicenseEntitlements? Entitlements { get; set; }
        [JsonPropertyName("updatePolicy")] public LicenseUpdatePolicy? UpdatePolicy { get; set; }
        [JsonPropertyName("signedLicense")] public string? SignedLicense { get; set; }
    }

    internal class ValidateRequest
    {
        [JsonPropertyName("token")] public string Token { get; set; } = string.Empty;
        [JsonPropertyName("currentVersion")] public string? CurrentVersion { get; set; }
    }

    internal class ValidateResponseData
    {
        [JsonPropertyName("valid")] public bool Valid { get; set; }
        [JsonPropertyName("serial")] public string? Serial { get; set; }
        [JsonPropertyName("machineId")] public string? MachineId { get; set; }
        [JsonPropertyName("expirationDate")] public DateTime? ExpirationDate { get; set; }
        [JsonPropertyName("dashboardEnabled")] public bool DashboardEnabled { get; set; }
        [JsonPropertyName("blocked")] public bool Blocked { get; set; }
        [JsonPropertyName("maxActivations")] public int MaxActivations { get; set; }
        [JsonPropertyName("reason")] public string? Reason { get; set; }
        [JsonPropertyName("offlineGraceDays")] public int OfflineGraceDays { get; set; } = 7;
        [JsonPropertyName("entitlements")] public LicenseEntitlements? Entitlements { get; set; }
        [JsonPropertyName("updatePolicy")] public LicenseUpdatePolicy? UpdatePolicy { get; set; }
        [JsonPropertyName("signedLicense")] public string? SignedLicense { get; set; }
    }

    internal class ApiResponseWrapper<T>
    {
        [JsonPropertyName("data")] public T? Data { get; set; }
        [JsonPropertyName("error")] public JsonElement? Error { get; set; }
    }

    internal class ProtectedLicenseEnvelope
    {
        [JsonPropertyName("protected")] public bool Protected { get; set; }
        [JsonPropertyName("version")] public int Version { get; set; } = 1;
        [JsonPropertyName("data")] public string Data { get; set; } = string.Empty;
    }

    internal class SignedLicensePayload
    {
        [JsonPropertyName("serial")] public string Serial { get; set; } = string.Empty;
        [JsonPropertyName("machineId")] public string MachineId { get; set; } = string.Empty;
        [JsonPropertyName("expirationDate")] public DateTime? ExpirationDate { get; set; }
        [JsonPropertyName("dashboardEnabled")] public bool DashboardEnabled { get; set; }
        [JsonPropertyName("blocked")] public bool Blocked { get; set; }
        [JsonPropertyName("maxActivations")] public int MaxActivations { get; set; }
        [JsonPropertyName("offlineGraceDays")] public int OfflineGraceDays { get; set; } = 7;
        [JsonPropertyName("entitlements")] public LicenseEntitlements? Entitlements { get; set; }
        [JsonPropertyName("updatePolicy")] public LicenseUpdatePolicy? UpdatePolicy { get; set; }
        [JsonPropertyName("issuedAt")] public DateTime? IssuedAt { get; set; }
        [JsonPropertyName("lastValidatedAt")] public DateTime? LastValidatedAt { get; set; }
    }

    // ============================================================
    //  Resultados retornados pelos métodos públicos
    // ============================================================

    public class LicenseCheckResult
    {
        /// <summary>true quando a licença é válida e o app pode continuar.</summary>
        public bool IsLicensed { get; set; }

        /// <summary>
        /// none | valid | valid_offline | expired | invalid | blocked | network_error
        /// </summary>
        public string Status { get; set; } = "none";
        public string? Message { get; set; }
        public LicenseData? LicenseData { get; set; }
    }

    public class LicenseActivateResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public LicenseData? LicenseData { get; set; }
    }

    // ============================================================
    //  Serviço principal de licenciamento
    // ============================================================

    /// <summary>
    /// Gerencia ativação, validação e persistência da licença local.
    ///
    /// Arquivo salvo em: %LocalAppData%\MHControladoras\license.json
    /// </summary>
    public class LicenseService
    {
        // --- Configuração ---
        private const string ApiBaseUrl = "https://license-gate-api.onrender.com";
        private const string AppFolderName = "MHControladoras";
        private const string LicenseFileName = "license.json";
        private const string LicenseProtectionMarkerFileName = "license.dpapi";
        private const string LicenseSigningPublicKeyPem = """
-----BEGIN PUBLIC KEY-----
MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAjPMbG/x6Aibj4bAOHgTH
T2MKeZVntAfdReZCr/26Zy0GD6O/hn7brFm5JHNkcQHpUsyvcWAZM8axaShGZCUR
lzgveRid+DZVmkWLLwNvj4BJZkCh51bYnkJ1mud2C1bg22bxgZNXhHEp7o1xiXC2
vKmQc4Fh2XbvmwHUHXbXWc2hC4FdXBgVTMXqF5nnRtgFtQEVkjRfhHjuG7wceYTa
FA2ASbUpc8yLUxnOYFqZMFLwjrzOjS9AxbCSeh1LJMaFG9LUPHaeUbKLj6lObgcp
zU4UHiwOXpsSCrmlUQ2Vb6ipTJES4tBKyY5t6oM7Kv0sZjdQsc974Pvr58hlAs+P
UQIDAQAB
-----END PUBLIC KEY-----
""";
        private static readonly byte[] LicenseProtectionEntropy =
            Encoding.UTF8.GetBytes("MHControladoras.License.v1");
        private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(15);

        // --- Dependências ---
        private readonly MachineIdService _machineIdService;
        private readonly HttpClient _http;
        private readonly AuditService _auditService;
        private readonly JsonSerializerOptions _jsonOpts = new() { PropertyNameCaseInsensitive = true };

        public LicenseService()
        {
            _machineIdService = new MachineIdService();
            _http = new HttpClient { Timeout = ApiTimeout };
            _auditService = new AuditService();
        }

        // ============================================================
        //  API pública
        // ============================================================

        /// <summary>Retorna o machine ID da máquina atual.</summary>
        public string GetMachineId() => _machineIdService.GetMachineId();

        /// <summary>
        /// Verifica o status atual da licença:
        /// 1. Carrega licença local
        /// 2. Tenta validar remotamente
        /// 3. Se offline e não expirada -> valid_offline (grace period)
        /// </summary>
        public async Task<LicenseCheckResult> CheckLicenseAsync()
        {
            var local = LoadLocalLicense();

            if (local == null)
            {
                return new LicenseCheckResult
                {
                    Status = "none",
                    Message = "Licença não encontrada. Faça a ativação."
                };
            }

            if (!ValidateLocalLicenseState(local, out var localValidationMessage))
            {
                ClearLocalLicense();
                return new LicenseCheckResult
                {
                    Status = "invalid",
                    Message = localValidationMessage ?? "Licença local inválida. Por favor, ative novamente."
                };
            }

            try
            {
                var remote = await ValidateRemoteAsync(local.Token);

                if (remote.Valid)
                {
                    local.LastValidationAt = DateTime.UtcNow;
                    if (remote.ExpirationDate.HasValue)
                    {
                        local.ExpirationDate = remote.ExpirationDate.Value;
                    }

                    local.DashboardEnabled = remote.DashboardEnabled;
                    local.Blocked = remote.Blocked;
                    local.OfflineGraceDays = remote.OfflineGraceDays > 0 ? remote.OfflineGraceDays : local.OfflineGraceDays;
                    local.Entitlements = remote.Entitlements ?? BuildDefaultEntitlements(
                        local.Blocked,
                        local.DashboardEnabled,
                        remote.MaxActivations,
                        local.ExpirationDate);
                    local.UpdatePolicy = remote.UpdatePolicy ?? BuildDefaultUpdatePolicy(
                        local.Blocked,
                        local.ExpirationDate,
                        local.Entitlements,
                        GetCurrentAppVersion());

                    if (!string.IsNullOrWhiteSpace(remote.SignedLicense))
                    {
                        local.SignedLicense = remote.SignedLicense;
                    }

                    SaveLocalLicense(local);

                    _auditService.LogLicenseValidation(local.Serial, "valid");
                    return new LicenseCheckResult
                    {
                        IsLicensed = true,
                        Status = "valid",
                        LicenseData = local
                    };
                }

                var reason = remote.Reason ?? "unknown";
                if (reason is "token_expired" or "expired")
                {
                    _auditService.LogLicenseValidation(local.Serial, "expired", reason);
                    return new LicenseCheckResult
                    {
                        Status = "expired",
                        Message = "Sua licença expirou. Por favor, renove-a."
                    };
                }

                if (reason is "license_blocked" or "blocked")
                {
                    _auditService.LogLicenseValidation(local.Serial, "blocked", reason);
                    ClearLocalLicense();
                    return new LicenseCheckResult
                    {
                        Status = "blocked",
                        Message = "Esta licença está bloqueada. Entre em contato com o suporte."
                    };
                }

                _auditService.LogLicenseValidation(local.Serial, "invalid", reason);
                ClearLocalLicense();
                return new LicenseCheckResult
                {
                    Status = "invalid",
                    Message = "Licença inválida. Por favor, ative novamente."
                };
            }
            catch (HttpRequestException)
            {
                return OfflineResult(local);
            }
            catch (TaskCanceledException)
            {
                return OfflineResult(local);
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[LicenseService] Erro inesperado na validação: {ex.Message}");
                return OfflineResult(local);
            }
        }

        /// <summary>
        /// Ativa uma licença pelo serial.
        /// Salva o token localmente em caso de sucesso.
        /// </summary>
        public async Task<LicenseActivateResult> ActivateAsync(string serial)
        {
            if (string.IsNullOrWhiteSpace(serial))
            {
                return Fail("Serial não informado.");
            }

            var machineId = GetMachineId();
            var cleanSerial = serial.Trim().ToUpperInvariant();

            try
            {
                var body = new ActivateRequest
                {
                    Serial = cleanSerial,
                    MachineId = machineId,
                    CurrentVersion = GetCurrentAppVersion()
                };

                using var response = await _http.PostAsJsonAsync(
                    $"{ApiBaseUrl}/api/licenses/activate", body);

                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return ParseHttpError(response.StatusCode, responseBody);
                }

                var wrapper = JsonSerializer.Deserialize<ApiResponseWrapper<ActivateResponseData>>(
                    responseBody, _jsonOpts);

                if (wrapper?.Data == null)
                {
                    return Fail("Resposta inesperada do servidor de licenças.");
                }

                var licenseData = new LicenseData
                {
                    Token = wrapper.Data.Token,
                    Serial = cleanSerial,
                    MachineId = machineId,
                    ExpirationDate = wrapper.Data.ExpirationDate,
                    ActivatedAt = DateTime.UtcNow,
                    LastValidationAt = DateTime.UtcNow,
                    DashboardEnabled = wrapper.Data.DashboardEnabled,
                    Blocked = wrapper.Data.Blocked,
                    OfflineGraceDays = wrapper.Data.OfflineGraceDays > 0 ? wrapper.Data.OfflineGraceDays : 7,
                    Entitlements = wrapper.Data.Entitlements ?? BuildDefaultEntitlements(
                        wrapper.Data.Blocked,
                        wrapper.Data.DashboardEnabled,
                        wrapper.Data.MaxActivations,
                        wrapper.Data.ExpirationDate),
                    UpdatePolicy = wrapper.Data.UpdatePolicy ?? BuildDefaultUpdatePolicy(
                        wrapper.Data.Blocked,
                        wrapper.Data.ExpirationDate,
                        wrapper.Data.Entitlements ?? BuildDefaultEntitlements(
                            wrapper.Data.Blocked,
                            wrapper.Data.DashboardEnabled,
                            wrapper.Data.MaxActivations,
                            wrapper.Data.ExpirationDate),
                        GetCurrentAppVersion()),
                    SignedLicense = wrapper.Data.SignedLicense
                };

                SaveLocalLicense(licenseData);

                LoggerService.Info($"[LicenseService] Licença ativada: {cleanSerial}");
                _auditService.LogLicenseActivation(cleanSerial, true);
                return new LicenseActivateResult { Success = true, LicenseData = licenseData };
            }
            catch (HttpRequestException)
            {
                _auditService.LogLicenseActivation(cleanSerial, false, "network_error");
                return Fail("Não foi possível conectar ao servidor de licenças. Verifique sua conexão.");
            }
            catch (TaskCanceledException)
            {
                _auditService.LogLicenseActivation(cleanSerial, false, "timeout");
                return Fail("Tempo esgotado ao conectar ao servidor. Verifique sua conexão e tente novamente.");
            }
        }

        /// <summary>Carrega a licença do disco. Retorna null se ausente ou corrompida.</summary>
        public LicenseData? LoadLocalLicense()
        {
            var path = LicensePath;
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var json = File.ReadAllText(path);
                var envelope = TryReadProtectedEnvelope(json);
                if (envelope != null)
                {
                    var unprotectedJson = UnprotectLicenseJson(envelope);
                    return JsonSerializer.Deserialize<LicenseData>(unprotectedJson, _jsonOpts);
                }

                if (File.Exists(LicenseProtectionMarkerPath))
                {
                    LoggerService.Warning("[LicenseService] Licença local em texto puro encontrada após ativação da proteção DPAPI. Arquivo removido.");
                    ClearLocalLicense();
                    return null;
                }

                var legacyLicense = JsonSerializer.Deserialize<LicenseData>(json, _jsonOpts);
                if (legacyLicense != null)
                {
                    LoggerService.Info("[LicenseService] Licença local legada detectada. Migrando para armazenamento protegido por DPAPI.");
                    SaveLocalLicense(legacyLicense);
                }

                return legacyLicense;
            }
            catch
            {
                ClearLocalLicense();
                LoggerService.Warning("[LicenseService] Arquivo de licença corrompido. Removido.");
                return null;
            }
        }

        /// <summary>Salva a licença no disco (cria pasta se necessário).</summary>
        public void SaveLocalLicense(LicenseData data)
        {
            Directory.CreateDirectory(LicenseDirectory);
            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            var envelope = ProtectLicenseJson(json);
            var protectedJson = JsonSerializer.Serialize(envelope, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(LicensePath, protectedJson);
            File.WriteAllText(LicenseProtectionMarkerPath, DateTime.UtcNow.ToString("O"));
        }

        /// <summary>Remove o arquivo de licença local.</summary>
        public void ClearLocalLicense()
        {
            TryDelete(LicensePath);
            TryDelete(LicenseProtectionMarkerPath);
        }

        // ============================================================
        //  Helpers privados
        // ============================================================

        private async Task<ValidateResponseData> ValidateRemoteAsync(string token)
        {
            var body = new ValidateRequest
            {
                Token = token,
                CurrentVersion = GetCurrentAppVersion()
            };
            using var response = await _http.PostAsJsonAsync(
                $"{ApiBaseUrl}/api/licenses/validate", body);

            var responseBody = await response.Content.ReadAsStringAsync();
            var wrapper = JsonSerializer.Deserialize<ApiResponseWrapper<ValidateResponseData>>(
                responseBody, _jsonOpts);
            if (wrapper?.Data != null)
            {
                return wrapper.Data;
            }

            var apiError = ExtractApiError(wrapper?.Error);

            if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized
                or System.Net.HttpStatusCode.Forbidden
                or System.Net.HttpStatusCode.NotFound
                or System.Net.HttpStatusCode.Gone)
            {
                return new ValidateResponseData
                {
                    Valid = false,
                    Reason = apiError ?? "invalid"
                };
            }

            throw new InvalidOperationException(
                $"Resposta inválida da API de validação. Status={(int)response.StatusCode}; Error={apiError ?? "none"}");
        }

        private ProtectedLicenseEnvelope ProtectLicenseJson(string json)
        {
            var plainBytes = Encoding.UTF8.GetBytes(json);
            var protectedBytes = ProtectedData.Protect(
                plainBytes,
                LicenseProtectionEntropy,
                DataProtectionScope.CurrentUser);

            return new ProtectedLicenseEnvelope
            {
                Protected = true,
                Version = 1,
                Data = Convert.ToBase64String(protectedBytes)
            };
        }

        private static string UnprotectLicenseJson(ProtectedLicenseEnvelope envelope)
        {
            if (!envelope.Protected || envelope.Version != 1 || string.IsNullOrWhiteSpace(envelope.Data))
            {
                throw new InvalidOperationException("Envelope de licença protegido inválido.");
            }

            var protectedBytes = Convert.FromBase64String(envelope.Data);
            var plainBytes = ProtectedData.Unprotect(
                protectedBytes,
                LicenseProtectionEntropy,
                DataProtectionScope.CurrentUser);

            return Encoding.UTF8.GetString(plainBytes);
        }

        private ProtectedLicenseEnvelope? TryReadProtectedEnvelope(string json)
        {
            try
            {
                var envelope = JsonSerializer.Deserialize<ProtectedLicenseEnvelope>(json, _jsonOpts);
                return envelope?.Protected == true ? envelope : null;
            }
            catch
            {
                return null;
            }
        }

        private LicenseCheckResult OfflineResult(LicenseData local)
        {
            if (!ValidateLocalLicenseState(local, out var localValidationMessage))
            {
                return new LicenseCheckResult
                {
                    Status = "invalid",
                    Message = localValidationMessage ?? "Licença local inválida. Por favor, ative novamente."
                };
            }

            if (local.Blocked)
            {
                return new LicenseCheckResult
                {
                    Status = "blocked",
                    Message = "Esta licença está bloqueada. Entre em contato com o suporte."
                };
            }

            if (!local.IsExpired())
            {
                if (!string.IsNullOrWhiteSpace(local.SignedLicense))
                {
                    var graceDays = local.OfflineGraceDays > 0 ? local.OfflineGraceDays : 7;
                    var offlineGraceLimit = local.LastValidationAt.AddDays(graceDays);
                    if (DateTime.UtcNow > offlineGraceLimit)
                    {
                        LoggerService.Warning($"[LicenseService] Janela offline expirada. LastValidationAt={local.LastValidationAt:O}; OfflineGraceDays={local.OfflineGraceDays}");
                        _auditService.LogOfflineGraceExpiry(local.Serial, local.LastValidationAt, graceDays);
                        _ = ReportTamperAsync("offline_grace_expired", local.Serial, local.MachineId);
                        return new LicenseCheckResult
                        {
                            Status = "network_error",
                            Message = "Esta licença precisa de uma nova validação online para continuar."
                        };
                    }
                }

                LoggerService.Warning("[LicenseService] Sem rede - usando validação local (grace period).");
                _auditService.LogLicenseValidation(local.Serial, "valid_offline");
                return new LicenseCheckResult
                {
                    IsLicensed = true,
                    Status = "valid_offline",
                    Message = "Sem conexão - licença validada localmente.",
                    LicenseData = local
                };
            }

            LoggerService.Warning($"[LicenseService] Sem rede e licença local expirada. ExpirationDate={local.ExpirationDate:O}");
            _auditService.LogLicenseValidation(local.Serial, "expired", "license_expired_offline");
            return new LicenseCheckResult
            {
                Status = "network_error",
                Message = "Não foi possível validar a licença. Verifique sua conexão com a internet."
            };
        }

        private static LicenseActivateResult ParseHttpError(
            System.Net.HttpStatusCode code,
            string body)
        {
            try
            {
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var wrapper = JsonSerializer.Deserialize<ApiResponseWrapper<object>>(body, opts);
                var error = ExtractApiError(wrapper?.Error);
                if (!string.IsNullOrWhiteSpace(error))
                {
                    return Fail(FriendlyApiError(error));
                }
            }
            catch
            {
                // Ignora e cai para a mensagem por status code.
            }

            return Fail(FriendlyStatusCode(code));
        }

        private static string FriendlyApiError(string error) => error.ToLowerInvariant() switch
        {
            "serial_not_found" or "not_found" => "Serial não encontrado. Verifique o código informado.",
            "serial_already_used" or "conflict" => "Esta licença já está ativada em outra máquina.",
            "serial_invalid" or "invalid" => "Serial inválido. Verifique o código e tente novamente.",
            "license_expired" or "expired" => "Esta licença está expirada.",
            "license_blocked" or "blocked" or "license blocked" => "Esta licença está bloqueada. Entre em contato com o suporte.",
            "max_activations_reached" or "maximum activations reached" => "Esta licença já atingiu o limite de máquinas ativadas.",
            _ => error
        };

        private static string FriendlyStatusCode(System.Net.HttpStatusCode code) =>
            (int)code switch
            {
                400 => "Serial inválido ou malformado.",
                404 => "Serial não encontrado. Verifique o código informado.",
                403 => "Esta licença está bloqueada. Entre em contato com o suporte.",
                409 => "Esta licença já atingiu o limite de máquinas ativadas.",
                422 => "Serial inválido.",
                429 => "Muitas tentativas. Aguarde alguns minutos e tente novamente.",
                _ => $"Erro ao ativar licença (código {(int)code})."
            };

        private static string? ExtractApiError(JsonElement? error)
        {
            if (!error.HasValue)
            {
                return null;
            }

            var value = error.Value;
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                JsonValueKind.Object => ExtractApiErrorFromObject(value),
                _ => value.GetRawText()
            };
        }

        private static string? ExtractApiErrorFromObject(JsonElement value)
        {
            foreach (var propertyName in new[] { "message", "code", "error", "reason" })
            {
                if (value.TryGetProperty(propertyName, out var property)
                    && property.ValueKind == JsonValueKind.String)
                {
                    return property.GetString();
                }
            }

            return value.GetRawText();
        }

        private bool ValidateLocalLicenseState(LicenseData local, out string? errorMessage)
        {
            errorMessage = null;

            if (local.Blocked)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(local.SignedLicense))
            {
                return true;
            }

            if (!TryValidateSignedLicense(local.SignedLicense, out var payload))
            {
                errorMessage = "A assinatura da licença local é inválida. Ative novamente.";
                _auditService.LogSignatureFailure(local.Serial, "invalid_signature");
                _auditService.LogTamperEvent("signature_invalid", local.Serial, "Assinatura RSA da licença local rejeitada");
                _ = ReportTamperAsync("signature_invalid", local.Serial, local.MachineId);
                return false;
            }

            if (payload == null)
            {
                errorMessage = "Não foi possível validar os dados da licença local.";
                _auditService.LogSignatureFailure(local.Serial, "null_payload");
                return false;
            }

            if (!string.Equals(payload.Serial, local.Serial, StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Os dados da licença local não correspondem ao serial ativado.";
                _auditService.LogTamperEvent("signature_invalid", local.Serial, $"Serial no payload ({payload.Serial}) diverge do serial local ({local.Serial})");
                _ = ReportTamperAsync("signature_invalid", local.Serial, local.MachineId);
                return false;
            }

            var currentMachineId = GetMachineId();
            if (!string.Equals(payload.MachineId, currentMachineId, StringComparison.Ordinal))
            {
                errorMessage = "Esta licença não pertence a esta máquina.";
                _auditService.LogMachineDivergence(local.Serial, payload.MachineId, currentMachineId);
                _auditService.LogTamperEvent("machine_divergence", local.Serial,
                    $"MachineId na licença: {payload.MachineId} | MachineId atual: {currentMachineId}");
                _ = ReportTamperAsync("machine_divergence", local.Serial, currentMachineId,
                    new { expectedMachineId = payload.MachineId, actualMachineId = currentMachineId });
                return false;
            }

            // Detecção de anomalia de relógio: relógio local não pode estar antes do lastValidatedAt assinado.
            // A licença é emitida pelo servidor, então lastValidatedAt é confiável.
            // Se o relógio local estiver mais de 10 minutos antes desse timestamp, é suspeito.
            if (payload.LastValidatedAt.HasValue)
            {
                var tolerance = TimeSpan.FromMinutes(10);
                var delta = payload.LastValidatedAt.Value - DateTime.UtcNow;
                if (delta > tolerance)
                {
                    _auditService.LogClockAnomaly(local.Serial, payload.LastValidatedAt.Value, DateTime.UtcNow, delta);
                    _ = ReportTamperAsync("clock_anomaly", local.Serial, currentMachineId,
                        new { deltaSeconds = (int)delta.TotalSeconds, signedTimestamp = payload.LastValidatedAt.Value });
                }
            }

            if (payload.ExpirationDate.HasValue)
            {
                local.ExpirationDate = payload.ExpirationDate.Value;
            }

            local.DashboardEnabled = payload.DashboardEnabled;
            local.Blocked = payload.Blocked;
            local.OfflineGraceDays = payload.OfflineGraceDays > 0 ? payload.OfflineGraceDays : local.OfflineGraceDays;
            local.Entitlements = payload.Entitlements ?? BuildDefaultEntitlements(
                payload.Blocked,
                payload.DashboardEnabled,
                payload.MaxActivations,
                payload.ExpirationDate);
            local.UpdatePolicy = payload.UpdatePolicy ?? BuildDefaultUpdatePolicy(
                local.Blocked,
                local.ExpirationDate,
                local.Entitlements,
                GetCurrentAppVersion());

            return true;
        }

        private bool TryValidateSignedLicense(string compactJws, out SignedLicensePayload? payload)
        {
            payload = null;

            try
            {
                var parts = compactJws.Split('.');
                if (parts.Length != 3)
                {
                    return false;
                }

                var headerBytes = Base64UrlDecode(parts[0]);
                var payloadBytes = Base64UrlDecode(parts[1]);
                var signatureBytes = Base64UrlDecode(parts[2]);

                using var headerDoc = JsonDocument.Parse(headerBytes);
                if (!headerDoc.RootElement.TryGetProperty("alg", out var algElement)
                    || !string.Equals(algElement.GetString(), "RS256", StringComparison.Ordinal))
                {
                    return false;
                }

                var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");

                using var rsa = RSA.Create();
                rsa.ImportFromPem(LicenseSigningPublicKeyPem);

                var isValid = rsa.VerifyData(
                    signingInput,
                    signatureBytes,
                    HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1);

                if (!isValid)
                {
                    return false;
                }

                payload = JsonSerializer.Deserialize<SignedLicensePayload>(payloadBytes, _jsonOpts);
                return payload != null;
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[LicenseService] Falha ao validar licença assinada: {ex.Message}");
                return false;
            }
        }

        private static byte[] Base64UrlDecode(string input)
        {
            var normalized = input.Replace('-', '+').Replace('_', '/');
            var padding = normalized.Length % 4;
            if (padding > 0)
            {
                normalized = normalized.PadRight(normalized.Length + (4 - padding), '=');
            }

            return Convert.FromBase64String(normalized);
        }

        private static LicenseEntitlements BuildDefaultEntitlements(
            bool blocked,
            bool dashboardEnabled,
            int maxActivations,
            DateTime? expirationDate)
        {
            var isExpired = expirationDate.HasValue && expirationDate.Value < DateTime.UtcNow;
            var isActive = !blocked && !isExpired;

            return new LicenseEntitlements
            {
                DashboardPremium = dashboardEnabled,
                MultiTerminal = maxActivations > 1,
                XmlExport = isActive,
                AdminAdvanced = false,
                UpdateEligible = isActive
            };
        }

        private static LicenseUpdatePolicy BuildDefaultUpdatePolicy(
            bool blocked,
            DateTime expirationDate,
            LicenseEntitlements? entitlements,
            string currentVersion)
        {
            var isExpired = DateTime.UtcNow > expirationDate;
            var isActive = !blocked && !isExpired;

            return new LicenseUpdatePolicy
            {
                Allowed = isActive && (entitlements?.UpdateEligible ?? isActive),
                CurrentVersion = currentVersion,
                LatestVersion = null,
                MinimumSupportedVersion = null,
                UpdateAvailable = false,
                UpdateRequired = false,
                Reason = blocked ? "license_blocked" : isExpired ? "license_expired" : null
            };
        }

        private static string GetCurrentAppVersion()
        {
            var informational = Assembly
                .GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;

            if (!string.IsNullOrWhiteSpace(informational))
            {
                var plusIdx = informational.IndexOf('+');
                return plusIdx >= 0 ? informational[..plusIdx] : informational;
            }

            return Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0";
        }

        /// <summary>
        /// Envia evento de adulteração à API de forma assíncrona e silenciosa.
        /// Nunca lança exceção — o fluxo principal não deve ser afetado.
        /// </summary>
        private async Task ReportTamperAsync(
            string tamperType,
            string? serial,
            string? machineId,
            object? details = null)
        {
            if (string.IsNullOrWhiteSpace(serial) || string.IsNullOrWhiteSpace(machineId))
            {
                return;
            }

            try
            {
                var body = new
                {
                    serial,
                    machineId,
                    tamperType,
                    details
                };

                using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(10));
                await _http.PostAsJsonAsync($"{ApiBaseUrl}/api/licenses/report-tamper", body, cts.Token);
            }
            catch
            {
                // Fire-and-forget: silencioso em caso de falha de rede.
            }
        }

        private static LicenseActivateResult Fail(string message) =>
            new() { Message = message };

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignora falhas ao limpar arquivos locais.
            }
        }

        private static string LicenseDirectory =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppFolderName);

        private static string LicensePath =>
            Path.Combine(LicenseDirectory, LicenseFileName);

        private static string LicenseProtectionMarkerPath =>
            Path.Combine(LicenseDirectory, LicenseProtectionMarkerFileName);
    }
}
