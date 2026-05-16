using System.Data.SqlClient;
using comandasXml.Models;
using comandasXml.Models.Enums;
using comandasXml.Services.Base;

namespace comandasXml.Services.ComandaServices
{
    /// <summary>
    /// Serviço para gerenciamento de comandas com origem Mesa.
    /// Responsável por operações específicas de mesas.
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. Uma mesa s pode estar associada a UMA comanda
    /// 2. A mesa deve estar ativa para ser usada
    /// 3. Não permite duplicação de identificadores de mesa
    /// 4. Quando a mesa  liberada, a comanda associada também  liberada
    /// </remarks>
    public class ComandaMesaService : BaseService
    {
        private readonly ComandaCoreService _comandaCoreService;

        public ComandaMesaService(ComandaCoreService comandaCoreService)
        {
            _comandaCoreService = comandaCoreService;
        }

        // ===== VALIDAÇÕES =====

        /// <summary>
        /// Valida se o número da mesa est não range permitido
        /// </summary>
        public void ValidarNumeroMesa(int numeroMesa)
        {
            if (numeroMesa < 0 || numeroMesa > 999)
            {
                throw new ArgumentException("Número da mesa deve estar entre 0 e 999");
            }
        }

        /// <summary>
        /// Verifica se o identificador da mesa já existe
        /// </summary>
        public async Task<bool> IdentificadorExisteAsync(string identificador)
        {
            string sql = "SELECT COUNT(*) FROM mesa WHERE identificador = @identificador";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@identificador", identificador));
            return count > 0;
        }

        /// <summary>
        /// Verifica se o número da mesa já existe
        /// </summary>
        public async Task<bool> NumeroMesaExisteAsync(int numeroMesa)
        {
            string sql = "SELECT COUNT(*) FROM mesa WHERE numero_mesa = @numeroMesa";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@numeroMesa", numeroMesa));
            return count > 0;
        }

        /// <summary>
        /// Verifica se a comanda já possui uma mesa associada
        /// </summary>
        public async Task<bool> ComandaPossuiMesaAsync(int comandaId)
        {
            string sql = "SELECT COUNT(*) FROM mesa WHERE comanda_id = @comandaId";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@comandaId", comandaId));
            return count > 0;
        }

        /// <summary>
        /// Valida se a comanda pode receber uma mesa
        /// </summary>
        private async Task ValidarAssociacaoAsync(int comandaId, string identificador, int numeroMesa)
        {
            // Verificar se comanda existe
            if (!await _comandaCoreService.ExisteAsync(comandaId))
            {
                throw new InvalidOperationException($"Comanda {comandaId} não existe");
            }

            // Verificar se já possui origem do tipo Mesa
            await _comandaCoreService.ValidarOrigemUnicaAsync(comandaId, TipoOrigemComanda.Mesa);

            // Validar número da mesa
            ValidarNumeroMesa(numeroMesa);

            // Verificar se identificador já existe
            if (await IdentificadorExisteAsync(identificador))
            {
                throw new InvalidOperationException($"Mesa com identificador '{identificador}' já existe");
            }

            // Verificar se número já existe
            if (await NumeroMesaExisteAsync(numeroMesa))
            {
                throw new InvalidOperationException($"Mesa #{numeroMesa} já existe");
            }
        }

        // ===== OPERAÇÕES =====

        /// <summary>
        /// Cria uma mesa e associa a uma comanda existente
        /// </summary>
        public async Task<Mesa> CriarMesaAsync(
            int comandaId,
            int numeroMesa,
            string? identificador = null,
            string? setor = null,
            int capacidade = 4,
            string? descricao = null)
        {
            LoggerService.Info($"[ComandaMesaService] Criando mesa #{numeroMesa} para comanda {comandaId}");
            // Gerar identificador se não fornecido
            identificador ??= numeroMesa.ToString();

            // Validações
            await ValidarAssociacaoAsync(comandaId, identificador, numeroMesa);

            using var connection = await CreateConnectionAsync();

            string sql = @"
                INSERT INTO mesa (identificador, numero_mesa, setor, capacidade, ativa, descricao, comanda_id, criado_em)
                VALUES (@identificador, @numeroMesa, @setor, @capacidade, 1, @descricao, @comandaId, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@identificador", identificador);
            command.Parameters.AddWithValue("@numeroMesa", numeroMesa);
            command.Parameters.AddWithValue("@setor", (object?)setor ?? DBNull.Value);
            command.Parameters.AddWithValue("@capacidade", capacidade);
            command.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
            command.Parameters.AddWithValue("@comandaId", comandaId);

            var id = (int)await command.ExecuteScalarAsync();

            // Atualizar origem na comanda
            await _comandaCoreService.AtualizarOrigemAsync(comandaId, TipoOrigemComanda.Mesa, id);

            LogSuccess($"Mesa '{identificador}' criada com ID {id} para comanda {comandaId}");

            return new Mesa
            {
                Id = id,
                Identificador = identificador,
                NumeroMesa = numeroMesa,
                Setor = setor,
                Capacidade = capacidade,
                Ativa = true,
                Descricao = descricao,
                ComandaId = comandaId,
                CriadoEm = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Cria uma comanda com mesa em uma nica operação
        /// </summary>
        public async Task<(Models.Comanda comanda, Mesa mesa)> CriarComandaComMesaAsync(
            int numeroComanda,
            int numeroMesa,
            string? identificador = null,
            string? setor = null,
            int capacidade = 4,
            string? descricao = null)
        {
            LoggerService.Info($"[ComandaMesaService] Criando comanda #{numeroComanda:D3} com mesa #{numeroMesa}");
            // Gerar identificador se não fornecido
            identificador ??= $"Mesa {numeroMesa}";

            // Validar números
            _comandaCoreService.ValidarNumero(numeroComanda);
            ValidarNumeroMesa(numeroMesa);

            // Verificar se comanda já existe
            if (await _comandaCoreService.NumeroExisteAsync(numeroComanda))
            {
                throw new InvalidOperationException($"Comanda #{numeroComanda:D3} já existe");
            }

            // Verificar se identificador já existe
            if (await IdentificadorExisteAsync(identificador))
            {
                throw new InvalidOperationException($"Mesa com identificador '{identificador}' já existe");
            }

            // Verificar se número da mesa já existe
            if (await NumeroMesaExisteAsync(numeroMesa))
            {
                throw new InvalidOperationException($"Mesa #{numeroMesa} já existe");
            }

            // Criar comanda
            var comanda = await _comandaCoreService.CriarAsync(numeroComanda, TipoOrigemComanda.Mesa);

            // Criar mesa
            var mesa = await CriarMesaAsync(comanda.Id, numeroMesa, identificador, setor, capacidade, descricao);

            LogSuccess($"Comanda #{numeroComanda:D3} criada com mesa '{identificador}'");

            return (comanda, mesa);
        }

        /// <summary>
        /// Obtém uma mesa pelo ID
        /// </summary>
        public async Task<Mesa?> ObterPorIdAsync(int mesaId)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, identificador, numero_mesa, setor, capacidade, ativa, 
                    reservada, nome_reserva, data_reserva, descricao, 
                    posicao_x, posicao_y, comanda_id, criado_em, atualizado_em
                FROM mesa 
                WHERE id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", mesaId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapMesaFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Obtém uma mesa pelo identificador
        /// </summary>
        public async Task<Mesa?> ObterPorIdentificadorAsync(string identificador)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, identificador, numero_mesa, setor, capacidade, ativa, 
                    reservada, nome_reserva, data_reserva, descricao, 
                    posicao_x, posicao_y, comanda_id, criado_em, atualizado_em
                FROM mesa 
                WHERE identificador = @identificador";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@identificador", identificador);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapMesaFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Obtém uma mesa pelo número
        /// </summary>
        public async Task<Mesa?> ObterPorNumeroAsync(int numeroMesa)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, identificador, numero_mesa, setor, capacidade, ativa, 
                    reservada, nome_reserva, data_reserva, descricao, 
                    posicao_x, posicao_y, comanda_id, criado_em, atualizado_em
                FROM mesa 
                WHERE numero_mesa = @numeroMesa";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@numeroMesa", numeroMesa);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapMesaFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Lista todas as mesas
        /// </summary>
        public async Task<List<Mesa>> ListarTodasAsync()
        {
            using var connection = await CreateConnectionAsync();
            var mesas = new List<Mesa>();

            string sql = @"
                SELECT 
                    id, identificador, numero_mesa, setor, capacidade, ativa, 
                    reservada, nome_reserva, data_reserva, descricao, 
                    posicao_x, posicao_y, comanda_id, criado_em, atualizado_em
                FROM mesa 
                ORDER BY numero_mesa";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                mesas.Add(MapMesaFromReader(reader));
            }

            return mesas;
        }

        /// <summary>
        /// Lista mesas por setor
        /// </summary>
        public async Task<List<Mesa>> ListarPorSetorAsync(string setor)
        {
            using var connection = await CreateConnectionAsync();
            var mesas = new List<Mesa>();

            string sql = @"
                SELECT 
                    id, identificador, numero_mesa, setor, capacidade, ativa, 
                    reservada, nome_reserva, data_reserva, descricao, 
                    posicao_x, posicao_y, comanda_id, criado_em, atualizado_em
                FROM mesa 
                WHERE setor = @setor
                ORDER BY numero_mesa";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@setor", setor);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                mesas.Add(MapMesaFromReader(reader));
            }

            return mesas;
        }

        /// <summary>
        /// Lista mesas disponveis (ativas e liberadas)
        /// </summary>
        public async Task<List<Mesa>> ListarDisponiveisAsync()
        {
            using var connection = await CreateConnectionAsync();
            var mesas = new List<Mesa>();

            string sql = @"
                SELECT 
                    m.id, m.identificador, m.numero_mesa, m.setor, m.capacidade, m.ativa, 
                    m.reservada, m.nome_reserva, m.data_reserva, m.descricao, 
                    m.posicao_x, m.posicao_y, m.comanda_id, m.criado_em, m.atualizado_em
                FROM mesa m
                INNER JOIN comanda c ON m.comanda_id = c.id
                WHERE m.ativa = 1 
                  AND m.reservada = 0
                  AND c.status_atual = 'LIBERADA'
                ORDER BY m.numero_mesa";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                mesas.Add(MapMesaFromReader(reader));
            }

            return mesas;
        }

        /// <summary>
        /// Atualiza informações de uma mesa
        /// </summary>
        public async Task AtualizarAsync(
            int mesaId, 
            string? setor = null, 
            int? capacidade = null, 
            string? descricao = null)
        {
            string sql = @"
                UPDATE mesa 
                SET setor = COALESCE(@setor, setor),
                    capacidade = COALESCE(@capacidade, capacidade),
                    descricao = COALESCE(@descricao, descricao),
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@setor", (object?)setor ?? DBNull.Value),
                new SqlParameter("@capacidade", (object?)capacidade ?? DBNull.Value),
                new SqlParameter("@descricao", (object?)descricao ?? DBNull.Value),
                new SqlParameter("@id", mesaId));

            LogSuccess($"Mesa {mesaId} atualizada");
        }

        /// <summary>
        /// Atualiza posio da mesa não layout
        /// </summary>
        public async Task AtualizarPosicaoAsync(int mesaId, int posicaoX, int posicaoY)
        {
            string sql = @"
                UPDATE mesa 
                SET posicao_x = @posicaoX,
                    posicao_y = @posicaoY,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@posicaoX", posicaoX),
                new SqlParameter("@posicaoY", posicaoY),
                new SqlParameter("@id", mesaId));

            LogSuccess($"Posio da mesa {mesaId} atualizada para ({posicaoX}, {posicaoY})");
        }

        /// <summary>
        /// Desativa uma mesa
        /// </summary>
        public async Task DesativarAsync(int mesaId)
        {
            string sql = @"
                UPDATE mesa 
                SET ativa = 0,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@id", mesaId));

            Log($"Mesa {mesaId} desativada");
        }

        /// <summary>
        /// Ativa uma mesa
        /// </summary>
        public async Task AtivarAsync(int mesaId)
        {
            string sql = @"
                UPDATE mesa 
                SET ativa = 1,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@id", mesaId));

            LogSuccess($"Mesa {mesaId} ativada");
        }

        /// <summary>
        /// Faz uma reserva para a mesa
        /// </summary>
        public async Task ReservarAsync(int mesaId, string nomeCliente, DateTime dataReserva)
        {
            string sql = @"
                UPDATE mesa 
                SET reservada = 1,
                    nome_reserva = @nomeReserva,
                    data_reserva = @dataReserva,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@nomeReserva", nomeCliente),
                new SqlParameter("@dataReserva", dataReserva),
                new SqlParameter("@id", mesaId));

            LogSuccess($"Mesa {mesaId} reservada para '{nomeCliente}' em {dataReserva:dd/MM/yyyy HH:mm}");
        }

        /// <summary>
        /// Cancela uma reserva
        /// </summary>
        public async Task CancelarReservaAsync(int mesaId)
        {
            string sql = @"
                UPDATE mesa 
                SET reservada = 0,
                    nome_reserva = NULL,
                    data_reserva = NULL,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@id", mesaId));

            LogSuccess($"Reserva da mesa {mesaId} cancelada");
        }

        /// <summary>
        /// Bloqueia uma comanda atravs da mesa
        /// </summary>
        public async Task<int> BloquearPorMesaAsync(int numeroMesa, int usuarioId)
        {
            LoggerService.Info($"[ComandaMesaService] Bloqueando por mesa #{numeroMesa}, usuário {usuarioId}");
            var mesa = await ObterPorNumeroAsync(numeroMesa);

            if (mesa == null)
            {
                throw new InvalidOperationException($"Mesa #{numeroMesa} não encontrada");
            }

            if (!mesa.Ativa)
            {
                throw new InvalidOperationException($"Mesa #{numeroMesa} est desativada");
            }

            if (mesa.Reservada)
            {
                Log($"Mesa #{numeroMesa} est reservada para '{mesa.NomeReserva}'");
            }

            return await _comandaCoreService.BloquearAsync(mesa.ComandaId, usuarioId);
        }

        /// <summary>
        /// Libera uma comanda atravs da mesa
        /// </summary>
        public async Task LiberarPorMesaAsync(int numeroMesa, int usuarioId, decimal valorConsumo = 0)
        {
            LoggerService.Info($"[ComandaMesaService] Liberando por mesa #{numeroMesa}, usuário {usuarioId}, valor=R${valorConsumo:F2}");
            var mesa = await ObterPorNumeroAsync(numeroMesa);

            if (mesa == null)
            {
                throw new InvalidOperationException($"Mesa #{numeroMesa} não encontrada");
            }

            await _comandaCoreService.LiberarAsync(mesa.ComandaId, usuarioId, valorConsumo);

            // Cancelar reserva automaticamente ao liberar
            if (mesa.Reservada)
            {
                await CancelarReservaAsync(mesa.Id);
            }
        }

        // ===== MAPEAMENTO =====

        private Mesa MapMesaFromReader(SqlDataReader reader)
        {
            return new Mesa
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Identificador = reader.GetString(reader.GetOrdinal("identificador")),
                NumeroMesa = reader.GetInt32(reader.GetOrdinal("numero_mesa")),
                Setor = reader.IsDBNull(reader.GetOrdinal("setor")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("setor")),
                Capacidade = reader.GetInt32(reader.GetOrdinal("capacidade")),
                Ativa = reader.GetBoolean(reader.GetOrdinal("ativa")),
                Reservada = reader.GetBoolean(reader.GetOrdinal("reservada")),
                NomeReserva = reader.IsDBNull(reader.GetOrdinal("nome_reserva")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("nome_reserva")),
                DataReserva = reader.IsDBNull(reader.GetOrdinal("data_reserva")) 
                    ? null 
                    : reader.GetDateTime(reader.GetOrdinal("data_reserva")),
                Descricao = reader.IsDBNull(reader.GetOrdinal("descricao")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("descricao")),
                PosicaoX = reader.IsDBNull(reader.GetOrdinal("posicao_x")) 
                    ? null 
                    : reader.GetInt32(reader.GetOrdinal("posicao_x")),
                PosicaoY = reader.IsDBNull(reader.GetOrdinal("posicao_y")) 
                    ? null 
                    : reader.GetInt32(reader.GetOrdinal("posicao_y")),
                ComandaId = reader.GetInt32(reader.GetOrdinal("comanda_id")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                AtualizadoEm = reader.IsDBNull(reader.GetOrdinal("atualizado_em")) 
                    ? null 
                    : reader.GetDateTime(reader.GetOrdinal("atualizado_em"))
            };
        }
    }
}
