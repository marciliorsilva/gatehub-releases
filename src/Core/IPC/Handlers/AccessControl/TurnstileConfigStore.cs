using System.Text.Json;
using System.Text.Json.Serialization;
using comandasXml.Models.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Repositório de configurações de controladoras.
    /// Persiste em arquivo JSON local para esta versão inicial.
    ///
    /// Caminho padrão: %LOCALAPPDATA%\MHControladoras\access-control-configs.json
    ///
    /// FUTURA INTEGRAÇÃO: migrar para banco de dados SQL Server quando
    /// houver integração com o sistema principal de comandas.
    /// </summary>
    public class TurnstileConfigStore
    {
        private static readonly string DefaultFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MHControladoras",
            "access-control-configs.json");

        private readonly string _filePath;
        private readonly SemaphoreSlim _lock = new(1, 1);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never
        };

        public TurnstileConfigStore(string? filePath = null)
        {
            _filePath = filePath ?? DefaultFilePath;
        }

        /// <summary>
        /// Retorna todas as configurações salvas.
        /// </summary>
        public async Task<List<TurnstileConfig>> GetAllAsync()
        {
            await _lock.WaitAsync();
            try
            {
                return await LoadAsync();
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Retorna uma configuração pelo ID.
        /// </summary>
        public async Task<TurnstileConfig?> GetByIdAsync(int id)
        {
            var all = await GetAllAsync();
            return all.FirstOrDefault(c => c.Id == id);
        }

        /// <summary>
        /// Salva ou atualiza uma configuração.
        /// Se Id == 0, gera um novo ID e insere.
        /// Se Id > 0, atualiza o registro existente.
        /// </summary>
        public async Task<TurnstileConfig> SaveAsync(TurnstileConfig config)
        {
            await _lock.WaitAsync();
            try
            {
                var all = await LoadAsync();

                if (config.Id == 0)
                {
                    // Novo registro
                    config.Id = all.Count > 0 ? all.Max(c => c.Id) + 1 : 1;
                    config.CreatedAt = DateTime.UtcNow;
                    all.Add(config);
                }
                else
                {
                    // Atualização
                    var index = all.FindIndex(c => c.Id == config.Id);
                    if (index < 0)
                        throw new InvalidOperationException($"Configuração ID {config.Id} não encontrada para atualizar.");

                    config.UpdatedAt = DateTime.UtcNow;
                    all[index] = config;
                }

                await PersistAsync(all);
                return config;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Remove uma configuração pelo ID.
        /// </summary>
        public async Task DeleteAsync(int id)
        {
            await _lock.WaitAsync();
            try
            {
                var all = await LoadAsync();
                var removed = all.RemoveAll(c => c.Id == id);
                if (removed == 0)
                    throw new InvalidOperationException($"Configuração ID {id} não encontrada.");

                await PersistAsync(all);
            }
            finally
            {
                _lock.Release();
            }
        }

        // -----------------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------------

        private async Task<List<TurnstileConfig>> LoadAsync()
        {
            if (!File.Exists(_filePath))
                return new List<TurnstileConfig>();

            try
            {
                var json = await File.ReadAllTextAsync(_filePath);
                return JsonSerializer.Deserialize<List<TurnstileConfig>>(json, JsonOptions) ?? new();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileConfigStore] Erro ao carregar configs: {ex.Message}");
                return new List<TurnstileConfig>();
            }
        }

        private async Task PersistAsync(List<TurnstileConfig> configs)
        {
            var dir = Path.GetDirectoryName(_filePath)!;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(configs, JsonOptions);

            // FIX C7: escrita atômica via arquivo temporário + rename.
            // Sem isso, uma queda do processo durante WriteAllTextAsync deixaria o
            // arquivo principal parcialmente escrito (JSON corrompido = perda de todas as configs).
            // File.Move com overwrite=true é atômico no Windows em disco local.
            var tempPath = _filePath + ".tmp";
            await File.WriteAllTextAsync(tempPath, json);
            File.Move(tempPath, _filePath, overwrite: true);
        }
    }
}
