using System.Text.Json.Serialization;

namespace comandasXml.Models
{
    public class LicenseEntitlements
    {
        [JsonPropertyName("dashboardPremium")]
        public bool DashboardPremium { get; set; }

        [JsonPropertyName("multiTerminal")]
        public bool MultiTerminal { get; set; }

        [JsonPropertyName("xmlExport")]
        public bool XmlExport { get; set; }

        [JsonPropertyName("adminAdvanced")]
        public bool AdminAdvanced { get; set; }

        [JsonPropertyName("updateEligible")]
        public bool UpdateEligible { get; set; }
    }

    public class LicenseUpdatePolicy
    {
        [JsonPropertyName("allowed")]
        public bool Allowed { get; set; }

        [JsonPropertyName("currentVersion")]
        public string? CurrentVersion { get; set; }

        [JsonPropertyName("latestVersion")]
        public string? LatestVersion { get; set; }

        [JsonPropertyName("minimumSupportedVersion")]
        public string? MinimumSupportedVersion { get; set; }

        [JsonPropertyName("updateAvailable")]
        public bool UpdateAvailable { get; set; }

        [JsonPropertyName("updateRequired")]
        public bool UpdateRequired { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Dados da licença persistidos localmente em %LocalAppData%\MHControladoras\license.json
    /// </summary>
    public class LicenseData
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("serial")]
        public string Serial { get; set; } = string.Empty;

        [JsonPropertyName("machineId")]
        public string MachineId { get; set; } = string.Empty;

        [JsonPropertyName("expirationDate")]
        public DateTime ExpirationDate { get; set; }

        [JsonPropertyName("activatedAt")]
        public DateTime ActivatedAt { get; set; }

        [JsonPropertyName("lastValidationAt")]
        public DateTime LastValidationAt { get; set; }

        [JsonPropertyName("dashboardEnabled")]
        public bool DashboardEnabled { get; set; }

        [JsonPropertyName("blocked")]
        public bool Blocked { get; set; }

        [JsonPropertyName("signedLicense")]
        public string? SignedLicense { get; set; }

        [JsonPropertyName("offlineGraceDays")]
        public int OfflineGraceDays { get; set; } = 7;

        [JsonPropertyName("entitlements")]
        public LicenseEntitlements Entitlements { get; set; } = new();

        [JsonPropertyName("updatePolicy")]
        public LicenseUpdatePolicy UpdatePolicy { get; set; } = new();

        /// <summary>
        /// Verifica se a licença expirou com base na data local (sem rede).
        /// </summary>
        public bool IsExpired() => DateTime.UtcNow > ExpirationDate;
    }
}
