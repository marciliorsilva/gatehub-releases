using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace comandasXml.Services
{
    /// <summary>
    /// Gera um identificador estável e único para a máquina atual.
    /// Combina MachineName + MAC address primário e aplica SHA-256.
    ///
    /// O ID é persistido em %LocalAppData%\MHControladoras\machine.id para garantir
    /// estabilidade entre execuções mesmo se license.json for excluído.
    /// </summary>
    public class MachineIdService
    {
        private const string AppFolderName = "MHControladoras";
        private const string MachineIdFileName = "machine.id";

        private static string? _cachedId;
        private static readonly object _lock = new();

        /// <summary>
        /// Retorna o ID da máquina (hash SHA-256 truncado em 32 chars hex).
        /// Lê do arquivo persistido se disponível; caso contrário, computa e persiste.
        /// </summary>
        public string GetMachineId()
        {
            if (_cachedId != null)
                return _cachedId;

            lock (_lock)
            {
                _cachedId ??= LoadOrComputeMachineId();
            }

            return _cachedId;
        }

        // ---- Private ----

        private static string LoadOrComputeMachineId()
        {
            var path = MachineIdFilePath;

            // Tentar ler ID já persistido
            if (File.Exists(path))
            {
                try
                {
                    var stored = File.ReadAllText(path).Trim();
                    if (IsValidMachineId(stored))
                        return stored;
                }
                catch
                {
                    // Arquivo corrompido — recomputa abaixo
                }
            }

            // Computar e persistir para futuras execuções
            var id = ComputeMachineId();

            try
            {
                Directory.CreateDirectory(MachineIdDirectory);
                File.WriteAllText(path, id);
            }
            catch
            {
                // Falha silenciosa — ID ainda válido em memória para esta sessão
            }

            return id;
        }

        /// <summary>
        /// Valida que a string é um machineId no formato esperado: 32 hex chars minúsculos.
        /// </summary>
        private static bool IsValidMachineId(string id) =>
            id.Length == 32 && id.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));

        private static string ComputeMachineId()
        {
            var parts = new List<string>
            {
                Environment.MachineName.ToUpperInvariant(),
                GetPrimaryMacAddress()
            };

            var raw = string.Join("|", parts.Where(p => !string.IsNullOrWhiteSpace(p)));

            var bytes = Encoding.UTF8.GetBytes(raw);
            var hash  = SHA256.HashData(bytes);

            // Retorna primeiros 32 chars (128 bits) em hex minúsculo
            return Convert.ToHexString(hash).ToLowerInvariant()[..32];
        }

        private static string GetPrimaryMacAddress()
        {
            try
            {
                // Não filtra por OperationalStatus.Up para evitar instabilidade quando
                // interfaces virtuais (VPN, VMware, WSL) mudam de estado entre execuções.
                // Ordena pelo endereço MAC em string para garantir ordenação determinística
                // mesmo quando há múltiplos adaptadores do mesmo NetworkInterfaceType.
                return NetworkInterface
                    .GetAllNetworkInterfaces()
                    .Where(n =>
                        n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    .Select(n => n.GetPhysicalAddress().ToString())
                    .Where(m => !string.IsNullOrWhiteSpace(m) && m != "000000000000")
                    .OrderBy(m => m)
                    .FirstOrDefault()
                    ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string MachineIdDirectory =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppFolderName);

        private static string MachineIdFilePath =>
            Path.Combine(MachineIdDirectory, MachineIdFileName);
    }
}
