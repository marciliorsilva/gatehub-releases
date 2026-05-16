using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.Models;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciar comandas não banco de dados
    /// </summary>
    public class ComandaService
    {
        private readonly AppSettingsService _appSettingsService;
        private readonly XmlGeneratorService _xmlGeneratorService;
        private readonly ComandaEventoService _comandaEventoService;
        private readonly ComandaUsoService _comandaUsoService;

        public ComandaService(
            AppSettingsService appSettingsService, 
            XmlGeneratorService xmlGeneratorService,
            ComandaEventoService comandaEventoService,
            ComandaUsoService comandaUsoService)
        {
            _appSettingsService = appSettingsService;
            _xmlGeneratorService = xmlGeneratorService;
            _comandaEventoService = comandaEventoService;
            _comandaUsoService = comandaUsoService;
        }

        /// <summary>
        /// Valida e formata o número da comanda (deve estar entre 0 e 999)
        /// </summary>
        private int ValidarEFormatarNumero(int numero)
        {
            if (numero < 0 || numero > 999)
            {
                throw new Exception("Número da comanda deve estar entre 0 e 999");
            }
            return numero;
        }

        /// <summary>
        /// Verifica se o número já existe não banco
        /// </summary>
        private async Task<bool> NumeroJaExisteAsync(SqlConnection connection, int numero)
        {
            string checkSql = "SELECT COUNT(*) FROM comanda WHERE numero = @numero";
            using var checkCmd = new SqlCommand(checkSql, connection);
            checkCmd.Parameters.AddWithValue("@numero", numero);
            var count = (int)await checkCmd.ExecuteScalarAsync();
            return count > 0;
        }

        /// <summary>
        /// Lista todas as comandas com informações do úúltimo evento
        /// </summary>
        public async Task<List<Comanda>> ListComandasAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var comandas = new List<Comanda>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT 
                        c.id, 
                        c.numero, 
                        c.status_atual,
                        ce.acao AS uúltima_acao,
                        ce.data_evento AS uúltima_data_evento,
                        u.FullName AS uúltimo_usuario,
                        cu.valor_total AS valor_consumo
                    FROM comanda c
                    LEFT JOIN (
                        SELECT comanda_id, acao, data_evento, usuario_id,
                               ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY data_evento DESC) as rn
                        FROM comanda_evento
                    ) ce ON c.id = ce.comanda_id AND ce.rn = 1
                    LEFT JOIN Users u ON ce.usuario_id = u.Id
                    LEFT JOIN (
                        SELECT comanda_id, valor_total,
                               ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY id DESC) as rn
                        FROM comanda_uso
                        WHERE data_saida IS NULL  -- ✅ APENAS USO ATIVO (não finalizado)
                    ) cu ON c.id = cu.comanda_id AND cu.rn = 1
                    ORDER BY c.numero";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    comandas.Add(new Comanda
                    {
                        Id = reader.GetInt32(0),
                        Numero = reader.GetInt32(1),
                        StatusAtual = reader.GetString(2),
                        CriadoEm = DateTime.UtcNow,
                        UúltimaAcao = reader.IsDBNull(3) ? null : reader.GetString(3),
                        UúltimaDataEvento = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                        UúltimoUsuario = reader.IsDBNull(5) ? null : reader.GetString(5),
                        ValorConsumo = reader.IsDBNull(6) ? null : reader.GetDecimal(6)
                    });
                }

                LoggerService.Info($"Listadas {comandas.Count} comandas");
                Console.WriteLine($"[ComandaService] Listadas {comandas.Count} comandas");
                return comandas;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao listar comandas");
                Console.WriteLine($"[ComandaService] Erro ao listar comandas: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Cria uma nova comanda
        /// </summary>
        public async Task<Comanda> CreateComandaAsync(int numero)
        {
            try
            {
                // ? VALIDAÇÃO OBRIGATÓRIA: Verificar pasta XML antes de criar comanda
                var (isValid, validationMessage) = await _appSettingsService.ValidateXmlFolderConfigurationAsync();
                
                if (!isValid)
                {
                    throw new Exception($"Antes de cadastrar comandas, é necessário configurar a pasta de rede para os XMLs. {validationMessage}");
                }

                Console.WriteLine($"[ComandaService] ? Pasta XML validada para criação: {validationMessage}");

                // Validar e formatar número
                numero = ValidarEFormatarNumero(numero);

                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Verificar se número já existe
                if (await NumeroJaExisteAsync(connection, numero))
                {
                    string numeroFormatado = numero.ToString("D3");
                    throw new Exception($"Comanda #{numeroFormatado} já existe");
                }

                // Inserir nova comanda
                string insertSql = @"
                    INSERT INTO comanda (numero, status_atual)
                    VALUES (@numero, 'LIBERADA');
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                using var insertCmd = new SqlCommand(insertSql, connection);
                insertCmd.Parameters.AddWithValue("@numero", numero);
                var id = (int)await insertCmd.ExecuteScalarAsync();

                LoggerService.LogDatabaseOperation("INSERT", $"Comanda #{numero.ToString("D3")} criada com ID {id}");
                Console.WriteLine($"[ComandaService] Comanda #{numero.ToString("D3")} criada com ID {id}");

                // ? Salvar XML após criar comanda (evento "L" = Liberado, pois status inicial é LIBERADA)
                await SaveComandaXmlAsync(numero, "L");

                return new Comanda
                {
                    Id = id,
                    Numero = numero,
                    StatusAtual = "LIBERADA",
                    CriadoEm = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"Erro ao criar comanda #{numero}");
                Console.WriteLine($"[ComandaService] Erro ao criar comanda: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Cria um range de comandas
        /// </summary>
        public async Task<List<Comanda>> CreateComandaRangeAsync(int inicio, int fim)
        {
            try
            {
                // ? VALIDAÇÃO OBRIGATÓRIA: Verificar pasta XML antes de criar range
                var (isValid, validationMessage) = await _appSettingsService.ValidateXmlFolderConfigurationAsync();
                
                if (!isValid)
                {
                    throw new Exception($"Antes de cadastrar comandas, é necessário configurar a pasta de rede para os XMLs. {validationMessage}");
                }

                Console.WriteLine($"[ComandaService] ? Pasta XML validada para criação de range: {validationMessage}");

                // Validar números
                inicio = ValidarEFormatarNumero(inicio);
                fim = ValidarEFormatarNumero(fim);

                if (inicio >= fim)
                {
                    throw new Exception("Número inicial deve ser menor que o final");
                }

                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var comandasCriadas = new List<Comanda>();
                var comandasIgnoradas = new List<int>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                for (int numero = inicio; numero <= fim; numero++)
                {
                    try
                    {
                        // Verificar se número já existe
                        if (await NumeroJaExisteAsync(connection, numero))
                        {
                            comandasIgnoradas.Add(numero);
                            Console.WriteLine($"[ComandaService] Comanda #{numero.ToString("D3")} já existe, pulando...");
                            continue;
                        }

                        // Inserir nova comanda
                        string insertSql = @"
                            INSERT INTO comanda (numero, status_atual)
                            VALUES (@numero, 'LIBERADA');
                            SELECT CAST(SCOPE_IDENTITY() as int);";

                        using var insertCmd = new SqlCommand(insertSql, connection);
                        insertCmd.Parameters.AddWithValue("@numero", numero);
                        var id = (int)await insertCmd.ExecuteScalarAsync();

                        comandasCriadas.Add(new Comanda
                        {
                            Id = id,
                            Numero = numero,
                            StatusAtual = "LIBERADA",
                            CriadoEm = DateTime.UtcNow
                        });

                        // ? Salvar XML após criar cada comanda (evento "L" = Liberado, pois status inicial é LIBERADA)
                        await SaveComandaXmlAsync(numero, "L");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[ComandaService] Erro ao criar comanda #{numero.ToString("D3")}: {ex.Message}");
                    }
                }

                string mensagem = $"{comandasCriadas.Count} comandas criadas com sucesso";
                if (comandasIgnoradas.Count > 0)
                {
                    mensagem += $" ({comandasIgnoradas.Count} já existiam)";
                }

                LoggerService.Info($"Range de comandas criado: {mensagem} - De {inicio.ToString("D3")} a {fim.ToString("D3")}");
                Console.WriteLine($"[ComandaService] Range criado: {mensagem}");
                Console.WriteLine($"[ComandaService] De {inicio.ToString("D3")} a {fim.ToString("D3")}" );

                return comandasCriadas;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"Erro ao criar range de comandas: {inicio}-{fim}");
                Console.WriteLine($"[ComandaService] Erro ao criar range: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Atualiza uma comanda existente
        /// VALIDAÇÃO OBRIGATÓRIA: Verifica pasta XML antes de atualizar status
        /// </summary>
        /// <param name="id">ID da comanda</param>
        /// <param name="numero">Novo número (opcional)</param>
        /// <param name="statusAtual">Novo status (opcional)</param>
        /// <param name="usuarioId">ID do usuário que está fazendo a alteração (obrigatório para mudança de status)</param>
        /// <param name="valorConsumo">Valor do consumo (opcional, usado ao bloquear/liberar)</param>
        public async Task<Comanda> UpdateComandaAsync(int id, int? numero, string? statusAtual, int? usuarioId = null, decimal? valorConsumo = null)
        {
            try
            {
                // ? VALIDAÇÃO OBRIGATÓRIA: Verificar pasta XML antes de mudar status
                if (statusAtual != null && (statusAtual == "LIBERADA" || statusAtual == "BLOQUEADA"))
                {
                    var (isValid, validationMessage) = await _appSettingsService.ValidateXmlFolderConfigurationAsync();
                    
                    if (!isValid)
                    {
                        string acao = statusAtual == "LIBERADA" ? "liberar" : "bloquear";
                        throw new Exception($"Antes de {acao} comandas, é necessário configurar a pasta de rede para os XMLs. {validationMessage}");
                    }

                    Console.WriteLine($"[ComandaService] ? Pasta XML validada: {validationMessage}");
                }

                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Verificar se comanda existe
                string checkSql = "SELECT numero, status_atual FROM comanda WHERE id = @id";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@id", id);
                using var reader = await checkCmd.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    throw new Exception($"Comanda com ID {id} não encontrada");
                }

                var numeroAtual = reader.GetInt32(0);
                var statusAtualAntigo = reader.GetString(1);
                reader.Close();

                // Se número mudou, validar e verificar duplicidade
                if (numero.HasValue && numero.Value != numeroAtual)
                {
                    numero = ValidarEFormatarNumero(numero.Value);

                    if (await NumeroJaExisteAsync(connection, numero.Value))
                    {
                        string numeroFormatado = numero.Value.ToString("D3");
                        throw new Exception($"Comanda #{numeroFormatado} já existe");
                    }
                }

                // Atualizar comanda
                var updates = new List<string>();
                if (numero.HasValue) updates.Add("numero = @numero");
                if (statusAtual != null) updates.Add("status_atual = @statusAtual");
                updates.Add("atualizado_em = GETDATE()");

                if (updates.Count == 1) // só atualizado_em
                {
                    throw new Exception("Nenhum campo para atualizar");
                }

                // Quando o status muda, a condição WHERE garante que outra estação não
                // alterou o status entre o SELECT acima e este UPDATE — evita sobrescrita silenciosa
                string whereClause = statusAtual != null
                    ? "WHERE id = @id AND status_atual = @statusAnterior"
                    : "WHERE id = @id";

                string updateSql = $"UPDATE comanda WITH (UPDLOCK) SET {string.Join(", ", updates)} {whereClause}";
                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@id", id);
                if (numero.HasValue) updateCmd.Parameters.AddWithValue("@numero", numero.Value);
                if (statusAtual != null)
                {
                    updateCmd.Parameters.AddWithValue("@statusAtual", statusAtual);
                    updateCmd.Parameters.AddWithValue("@statusAnterior", statusAtualAntigo);
                }

                int rowsUpdated = await updateCmd.ExecuteNonQueryAsync();

                if (statusAtual != null && rowsUpdated == 0)
                {
                    string acao = statusAtual == "BLOQUEADA" ? "bloquear" : "liberar";
                    throw new Exception($"Não foi possível {acao} a comanda — o status foi alterado por outra estação. Atualize a tela e tente novamente.");
                }

                var numeroFinal = numero ?? numeroAtual;
                Console.WriteLine($"[ComandaService] Comanda ID {id} (#{numeroFinal.ToString("D3")}) atualizada");

                // ✅ REGISTRAR EVENTOS E GERENCIAR USO COM VALOR TOTAL
                if (statusAtual != null && usuarioId.HasValue && (statusAtual == "LIBERADA" || statusAtual == "BLOQUEADA"))
                {
                    int? usoId = null;
                    decimal valorFinal = valorConsumo ?? 0;

                    if (statusAtual == "BLOQUEADA" && statusAtualAntigo == "LIBERADA")
                    {
                        // Cliente entrando: iniciar novo uso com valor
                        var (usoSuccess, novoUsoId, usoMessage) = await _comandaUsoService.IniciarUsoAsync(id, valorFinal);
                        if (usoSuccess)
                        {
                            usoId = novoUsoId;
                            Console.WriteLine($"[ComandaService] ✓ Uso iniciado: ID {usoId}, Valor: R$ {valorFinal:F2}");
                        }
                        else
                        {
                            Console.WriteLine($"[ComandaService] ✗ Erro ao iniciar uso: {usoMessage}");
                        }

                        // Registrar evento BLOQUEADA
                        await _comandaEventoService.RegisterEventoAsync(id, usoId, "BLOQUEADA", usuarioId.Value);
                    }
                    else if (statusAtual == "LIBERADA" && statusAtualAntigo == "BLOQUEADA")
                    {
                        // Cliente saindo: finalizar uso ativo com valor e ZERAR valor da comanda
                        var usoAtivo = await _comandaUsoService.GetUsoAtivoAsync(id);
                        if (usoAtivo != null)
                        {
                            usoId = usoAtivo.Id;
                            var (finalizarSuccess, finalizarMessage) = await _comandaUsoService.FinalizarUsoAsync(id, valorFinal);
                            if (finalizarSuccess)
                            {
                                Console.WriteLine($"[ComandaService] ✓ Uso finalizado: ID {usoId}, Valor: R$ {valorFinal:F2}");
                            }
                            else
                            {
                                Console.WriteLine($"[ComandaService] ✗ Erro ao finalizar uso: {finalizarMessage}");
                            }
                        }

                        // Registrar evento LIBERADA
                        await _comandaEventoService.RegisterEventoAsync(id, usoId, "LIBERADA", usuarioId.Value);
                        
                        // ✅ ZERAR valorConsumo ao liberar (para novo bloqueio começar do zero)
                        valorFinal = 0;
                        Console.WriteLine($"[ComandaService] ✓ Valor de consumo zerado (comanda liberada para novo uso)");
                    }
                    else if (statusAtual == "BLOQUEADA" && statusAtualAntigo == "BLOQUEADA" && valorConsumo.HasValue)
                    {
                        // Edição de valor de comanda já bloqueada
                        var (updateSuccess, updateMessage) = await _comandaUsoService.UpdateValorUsoAsync(id, valorFinal);
                        if (updateSuccess)
                        {
                            Console.WriteLine($"[ComandaService] ✓ Valor de uso atualizado: Comanda {id}, Novo Valor: R$ {valorFinal:F2}");
                        }
                        else
                        {
                            Console.WriteLine($"[ComandaService] ✗ Erro ao atualizar valor: {updateMessage}");
                        }
                    }

                }

                return new Comanda
                {
                    Id = id,
                    Numero = numeroFinal,
                    StatusAtual = statusAtual ?? statusAtualAntigo,
                    CriadoEm = DateTime.UtcNow,
                    ValorConsumo = statusAtual == "LIBERADA" ? 0 : valorConsumo  // ✅ Retornar 0 se liberada
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaService] Erro ao atualizar comanda: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Deleta uma comanda
        /// </summary>
        public async Task<bool> DeleteComandaAsync(int id)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Obter número antes de deletar para log
                string getNumeroSql = "SELECT numero FROM comanda WHERE id = @id";
                using var getNumeroCmd = new SqlCommand(getNumeroSql, connection);
                getNumeroCmd.Parameters.AddWithValue("@id", id);
                var numeroObj = await getNumeroCmd.ExecuteScalarAsync();

                if (numeroObj == null)
                {
                    throw new Exception($"Comanda com ID {id} não encontrada");
                }

                int numero = Convert.ToInt32(numeroObj);

                // Deletar comanda
                string deleteSql = "DELETE FROM comanda WHERE id = @id";
                using var deleteCmd = new SqlCommand(deleteSql, connection);
                deleteCmd.Parameters.AddWithValue("@id", id);

                var rowsAffected = await deleteCmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    throw new Exception($"Comanda com ID {id} não encontrada");
                }

                Console.WriteLine($"[ComandaService] Comanda ID {id} (#{numero.ToString("D3")}) deletada");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaService] Erro ao deletar comanda: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Salva o XML da comanda na pasta configurada
        /// </summary>
        private async Task SaveComandaXmlAsync(int numeroComanda, string evento)
        {
            try
            {
                // Obter caminho da pasta XML
                var (success, pastaXml, message) = await _appSettingsService.GetXmlFolderPathAsync();

                if (!success || string.IsNullOrWhiteSpace(pastaXml))
                {
                    Console.WriteLine($"[ComandaService] ? Pasta XML não configurada. XML não será salvo.");
                    return;
                }

                // Salvar XML
                var (saveSuccess, saveMessage, filePath) = await _xmlGeneratorService.SaveComandaXmlAsync(numeroComanda, evento, pastaXml);

                if (!saveSuccess)
                {
                    Console.WriteLine($"[ComandaService] ? Erro ao salvar XML: {saveMessage}");
                }
                else
                {
                    Console.WriteLine($"[ComandaService] ? XML salvo: {filePath}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaService] ? Erro ao salvar XML: {ex.Message}");
                // Não propaga erro para não bloquear operação principal
            }
        }
    }

}

