using System.Data.SqlClient;
using comandasXml.Models;
using comandasXml.Models.Enums;
using comandasXml.Services.Base;

namespace comandasXml.Services.ComandaServices
{
    /// <summary>
    /// Serviço para gerenciamento de comandas com origem Cartão Físico.
    /// Responsável por operações específicas de cartões físicos.
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. Um cartão físico s pode estar associado a UMA comanda
    /// 2. O cartão deve estar disponível para ser associado
    /// 3. Não permite duplicação de cartões
    /// 4. O código de barras  gerado automaticamente
    /// </remarks>
    public class ComandaFisicaService : BaseService
    {
        private readonly ComandaCoreService _comandaCoreService;

        public ComandaFisicaService(ComandaCoreService comandaCoreService)
        {
            _comandaCoreService = comandaCoreService;
        }

        // ===== VALIDAÇÕES =====

        /// <summary>
        /// Valida se o número do cartão est não range permitido (0-999)
        /// </summary>
        public void ValidarNumeroCartao(int numeroCartao)
        {
            if (!CartaoFisico.ValidarNumero(numeroCartao))
            {
                throw new ArgumentException("Número do cartão deve estar entre 0 e 999");
            }
        }

        /// <summary>
        /// Verifica se o número do cartão já existe
        /// </summary>
        public async Task<bool> NumeroCartaoExisteAsync(int numeroCartao)
        {
            string sql = "SELECT COUNT(*) FROM cartao_fisico WHERE numero_cartao = @numeroCartao";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@numeroCartao", numeroCartao));
            return count > 0;
        }

        /// <summary>
        /// Verifica se a comanda já possui um cartão físico associado
        /// </summary>
        public async Task<bool> ComandaPossuiCartaoAsync(int comandaId)
        {
            string sql = "SELECT COUNT(*) FROM cartao_fisico WHERE comanda_id = @comandaId";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@comandaId", comandaId));
            return count > 0;
        }

        /// <summary>
        /// Valida se a comanda pode receber um cartão físico
        /// </summary>
        private async Task ValidarAssociacaoAsync(int comandaId, int numeroCartao)
        {
            // Verificar se comanda existe
            if (!await _comandaCoreService.ExisteAsync(comandaId))
            {
                throw new InvalidOperationException($"Comanda {comandaId} não existe");
            }

            // Verificar se já possui origem do tipo CartaoFisico
            await _comandaCoreService.ValidarOrigemUnicaAsync(comandaId, TipoOrigemComanda.CartaoFisico);

            // Validar número do carto
            ValidarNumeroCartao(numeroCartao);

            // Verificar se número já existe
            if (await NumeroCartaoExisteAsync(numeroCartao))
            {
                throw new InvalidOperationException($"Cartão #{numeroCartao:D3} já existe");
            }
        }

        // ===== OPERAÇÕES =====

        /// <summary>
        /// Cria um cartão físico e associa a uma comanda existente
        /// </summary>
        public async Task<CartaoFisico> CriarCartaoAsync(int comandaId, int numeroCartao, string? descricao = null)
        {
            LoggerService.Info($"[ComandaFisicaService] Criando cartão #{numeroCartao:D3} para comanda {comandaId}");
            // Validações
            await ValidarAssociacaoAsync(comandaId, numeroCartao);

            using var connection = await CreateConnectionAsync();

            string codigoBarras = CartaoFisico.GerarCodigoBarras(numeroCartao);

            string sql = @"
                INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, comanda_id, criado_em)
                VALUES (@numeroCartao, @codigoBarras, @descricao, 1, @comandaId, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@numeroCartao", numeroCartao);
            command.Parameters.AddWithValue("@codigoBarras", codigoBarras);
            command.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
            command.Parameters.AddWithValue("@comandaId", comandaId);

            var id = (int)await command.ExecuteScalarAsync();

            // Atualizar origem na comanda
            await _comandaCoreService.AtualizarOrigemAsync(comandaId, TipoOrigemComanda.CartaoFisico, id);

            LogSuccess($"Cartão #{numeroCartao:D3} criado com ID {id} para comanda {comandaId}");

            return new CartaoFisico
            {
                Id = id,
                NumeroCartao = numeroCartao,
                CodigoBarras = codigoBarras,
                Descricao = descricao,
                Disponivel = true,
                ComandaId = comandaId,
                CriadoEm = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Cria uma comanda com cartão físico em uma nica operação
        /// </summary>
        public async Task<(Models.Comanda comanda, CartaoFisico cartao)> CriarComandaComCartaoAsync(
            int numeroComanda,
            int numeroCartao,
            string? descricao = null)
        {
            LoggerService.Info($"[ComandaFisicaService] Criando comanda #{numeroComanda:D3} com cartão #{numeroCartao:D3}");
            // Validar números
            _comandaCoreService.ValidarNumero(numeroComanda);
            ValidarNumeroCartao(numeroCartao);

            // Verificar se comanda já existe
            if (await _comandaCoreService.NumeroExisteAsync(numeroComanda))
            {
                throw new InvalidOperationException($"Comanda #{numeroComanda:D3} já existe");
            }

            // Verificar se cartão já existe
            if (await NumeroCartaoExisteAsync(numeroCartao))
            {
                throw new InvalidOperationException($"Cartão #{numeroCartao:D3} já existe");
            }

            // Criar comanda
            var comanda = await _comandaCoreService.CriarAsync(numeroComanda, TipoOrigemComanda.CartaoFisico);

            // Criar carto
            var cartao = await CriarCartaoAsync(comanda.Id, numeroCartao, descricao);

            LogSuccess($"Comanda #{numeroComanda:D3} criada com cartão #{numeroCartao:D3}");

            return (comanda, cartao);
        }

        /// <summary>
        /// Obtém um cartão físico pelo ID
        /// </summary>
        public async Task<CartaoFisico?> ObterPorIdAsync(int cartaoId)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, numero_cartao, codigo_barras, descricao, 
                    disponivel, comanda_id, criado_em, atualizado_em, observacoes
                FROM cartao_fisico 
                WHERE id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", cartaoId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapCartaoFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Obtém um cartão físico pelo número
        /// </summary>
        public async Task<CartaoFisico?> ObterPorNumeroAsync(int numeroCartao)
        {
            LoggerService.Debug($"[ComandaFisicaService] ObterPorNumeroAsync({numeroCartao}) - Iniciando consulta...");
            Console.WriteLine($"[ComandaFisicaService] ObterPorNumeroAsync({numeroCartao}) - Iniciando consulta...");

            using var connection = await CreateConnectionAsync();
            var filtroAtivo = await BuildAtivoFilterAsync(connection);

            string sql = @"
                SELECT 
                    id, numero_cartao, codigo_barras, descricao, 
                    disponivel, comanda_id, criado_em, atualizado_em, observacoes
                FROM cartao_fisico 
                WHERE numero_cartao = @numeroCartao" + filtroAtivo;

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@numeroCartao", numeroCartao);

            Console.WriteLine($"[ComandaFisicaService] Executando SQL para cartao #{numeroCartao}...");

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var cartao = MapCartaoFromReader(reader);
                Console.WriteLine($"[ComandaFisicaService] ENCONTRADO: ID={cartao.Id}, ComandaId={cartao.ComandaId}");
                return cartao;
            }

            Console.WriteLine($"[ComandaFisicaService] NAO ENCONTRADO: cartao #{numeroCartao}");
            return null;
        }

        /// <summary>
        /// Obtém um cartão físico pelo código de barras
        /// </summary>
        public async Task<CartaoFisico?> ObterPorCodigoBarrasAsync(string codigoBarras)
        {
            using var connection = await CreateConnectionAsync();
            var filtroAtivo = await BuildAtivoFilterAsync(connection);

            string sql = @"
                SELECT 
                    id, numero_cartao, codigo_barras, descricao, 
                    disponivel, comanda_id, criado_em, atualizado_em, observacoes
                FROM cartao_fisico 
                WHERE codigo_barras = @codigoBarras" + filtroAtivo;

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@codigoBarras", codigoBarras);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapCartaoFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Lista todos os cartões físicos
        /// </summary>
        public async Task<List<CartaoFisico>> ListarTodosAsync()
        {
            using var connection = await CreateConnectionAsync();
            var cartoes = new List<CartaoFisico>();
            var filtroAtivo = await BuildAtivoFilterAsync(connection);

            string sql = @"
                SELECT 
                    id, numero_cartao, codigo_barras, descricao, 
                    disponivel, comanda_id, criado_em, atualizado_em, observacoes
                FROM cartao_fisico 
                WHERE 1 = 1" + filtroAtivo + @"
                ORDER BY numero_cartao";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                cartoes.Add(MapCartaoFromReader(reader));
            }

            return cartoes;
        }

        /// <summary>
        /// Lista cartões disponveis (no associados ou sem uso ativo)
        /// </summary>
        public async Task<List<CartaoFisico>> ListarDisponiveisAsync()
        {
            using var connection = await CreateConnectionAsync();
            var cartoes = new List<CartaoFisico>();
            var filtroAtivo = await BuildAtivoFilterAsync(connection, "cf");

            string sql = @"
                SELECT 
                    cf.id, cf.numero_cartao, cf.codigo_barras, cf.descricao, 
                    cf.disponivel, cf.comanda_id, cf.criado_em, cf.atualizado_em, cf.observacoes
                FROM cartao_fisico cf
                INNER JOIN comanda c ON cf.comanda_id = c.id
                WHERE cf.disponivel = 1 
                  AND c.status_atual = 'LIBERADA'" + filtroAtivo + @"
                ORDER BY cf.numero_cartao";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                cartoes.Add(MapCartaoFromReader(reader));
            }

            return cartoes;
        }

        /// <summary>
        /// Lista cartões em uso (bloqueados) com informações adicionais
        /// </summary>
        /// <param name="usuarioId">Se informado, filtra apenas os cartões bloqueados por este usurio</param>
        public async Task<List<CartaoEmUso>> ListarEmUsoAsync(int? usuarioId = null)
        {
            using var connection = await CreateConnectionAsync();
            var cartoes = new List<CartaoEmUso>();
            var filtroAtivo = await BuildAtivoFilterAsync(connection, "cf");

            // Query usando as tabelas corretas:
            // - comanda_uso: data_entrada, data_saida, valor_total
            // - comanda_evento: usuario_id, data_evento, acao (para pegar quem bloqueou)
            string sql = @"
                SELECT 
                    cf.id, 
                    cf.numero_cartao, 
                    cf.codigo_barras, 
                    cf.descricao,
                    cf.comanda_id,
                    c.status_atual,
                    ISNULL(cu.valor_total, 0) as valor_consumo,
                    cu.data_entrada as hora_bloqueio,
                    ce.usuario_id as bloqueado_por_id,
                    u.Username as bloqueado_por
                FROM cartao_fisico cf
                INNER JOIN comanda c ON cf.comanda_id = c.id
                LEFT JOIN comanda_uso cu ON c.id = cu.comanda_id AND cu.data_saida IS NULL
                LEFT JOIN comanda_evento ce ON cu.id = ce.uso_id AND ce.acao = 'BLOQUEADA'
                LEFT JOIN Users u ON ce.usuario_id = u.Id
                WHERE c.status_atual = 'BLOQUEADA'" + filtroAtivo;

            // Filtrar por usurio se informado
            if (usuarioId.HasValue)
            {
                sql += " AND ce.usuario_id = @usuarioId";
            }

            sql += " ORDER BY cf.numero_cartao ASC";

            using var command = new SqlCommand(sql, connection);

            if (usuarioId.HasValue)
            {
                command.Parameters.AddWithValue("@usuarioId", usuarioId.Value);
            }

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                cartoes.Add(new CartaoEmUso
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    NumeroCartao = reader.GetInt32(reader.GetOrdinal("numero_cartao")),
                    CodigoBarras = reader.GetString(reader.GetOrdinal("codigo_barras")),
                    Descricao = reader.IsDBNull(reader.GetOrdinal("descricao")) 
                        ? null 
                        : reader.GetString(reader.GetOrdinal("descricao")),
                    ComandaId = reader.GetInt32(reader.GetOrdinal("comanda_id")),
                    ValorConsumo = reader.IsDBNull(reader.GetOrdinal("valor_consumo")) 
                        ? 0 
                        : reader.GetDecimal(reader.GetOrdinal("valor_consumo")),
                    HoraBloqueio = reader.IsDBNull(reader.GetOrdinal("hora_bloqueio")) 
                        ? null 
                        : reader.GetDateTime(reader.GetOrdinal("hora_bloqueio")),
                    BloqueadoPor = reader.IsDBNull(reader.GetOrdinal("bloqueado_por")) 
                        ? null 
                        : reader.GetString(reader.GetOrdinal("bloqueado_por")),
                    Status = "BLOQUEADA"
                });
            }

            return cartoes;
        }

        /// <summary>
        /// Lista todas as comandas (bloqueadas e liberadas) ordenadas por número
        /// </summary>
        public async Task<List<CartaoEmUso>> ListarTodasAsync()
        {
            using var connection = await CreateConnectionAsync();
            var cartoes = new List<CartaoEmUso>();
            var filtroAtivo = await BuildAtivoFilterAsync(connection, "cf");

            string sql = @"
                SELECT 
                    cf.id, 
                    cf.numero_cartao, 
                    cf.codigo_barras, 
                    cf.descricao,
                    cf.comanda_id,
                    c.status_atual,
                    ISNULL(cu.valor_total, 0) as valor_consumo,
                    cu.data_entrada as hora_bloqueio,
                    ce.usuario_id as bloqueado_por_id,
                    u.Username as bloqueado_por
                FROM cartao_fisico cf
                INNER JOIN comanda c ON cf.comanda_id = c.id
                LEFT JOIN comanda_uso cu ON c.id = cu.comanda_id AND cu.data_saida IS NULL
                LEFT JOIN comanda_evento ce ON cu.id = ce.uso_id AND ce.acao = 'BLOQUEADA'
                LEFT JOIN Users u ON ce.usuario_id = u.Id
                WHERE 1 = 1" + filtroAtivo + @"
                ORDER BY cf.numero_cartao ASC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var status = reader.GetString(reader.GetOrdinal("status_atual"));
                cartoes.Add(new CartaoEmUso
                {
                    Id = reader.GetInt32(reader.GetOrdinal("id")),
                    NumeroCartao = reader.GetInt32(reader.GetOrdinal("numero_cartao")),
                    CodigoBarras = reader.GetString(reader.GetOrdinal("codigo_barras")),
                    Descricao = reader.IsDBNull(reader.GetOrdinal("descricao")) 
                        ? null 
                        : reader.GetString(reader.GetOrdinal("descricao")),
                    ComandaId = reader.GetInt32(reader.GetOrdinal("comanda_id")),
                    ValorConsumo = reader.IsDBNull(reader.GetOrdinal("valor_consumo")) 
                        ? 0 
                        : reader.GetDecimal(reader.GetOrdinal("valor_consumo")),
                    HoraBloqueio = status == "BLOQUEADA" && !reader.IsDBNull(reader.GetOrdinal("hora_bloqueio")) 
                        ? reader.GetDateTime(reader.GetOrdinal("hora_bloqueio"))
                        : null,
                    BloqueadoPor = status == "BLOQUEADA" && !reader.IsDBNull(reader.GetOrdinal("bloqueado_por")) 
                        ? reader.GetString(reader.GetOrdinal("bloqueado_por"))
                        : null,
                    Status = status
                });
            }

            return cartoes;
        }

        /// <summary>
        /// Atualiza informações de um cartão físico
        /// </summary>
        public async Task AtualizarAsync(int cartaoId, string? descricao = null, string? observacoes = null)
        {
            string sql = @"
                UPDATE cartao_fisico 
                SET descricao = COALESCE(@descricao, descricao),
                    observacoes = COALESCE(@observacoes, observacoes),
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@descricao", (object?)descricao ?? DBNull.Value),
                new SqlParameter("@observacoes", (object?)observacoes ?? DBNull.Value),
                new SqlParameter("@id", cartaoId));

            LogSuccess($"Cartão {cartaoId} atualizado");
        }

        /// <summary>
        /// Marca um cartão como indisponível
        /// </summary>
        public async Task MarcarIndisponivelAsync(int cartaoId, string motivo)
        {
            string observacao = $"[{DateTime.Now:dd/MM/yyyy}] {motivo}";

            string sql = @"
                UPDATE cartao_fisico 
                SET disponivel = 0,
                    observacoes = @observacoes,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@observacoes", observacao),
                new SqlParameter("@id", cartaoId));

            Log($"Cartão {cartaoId} marcado como indisponível: {motivo}");
        }

        /// <summary>
        /// Restaura a disponibilidade de um carto
        /// </summary>
        public async Task RestaurarDisponibilidadeAsync(int cartaoId)
        {
            string observacao = $"[{DateTime.Now:dd/MM/yyyy}] Cartão restaurado";

            string sql = @"
                UPDATE cartao_fisico 
                SET disponivel = 1,
                    observacoes = @observacoes,
                    atualizado_em = GETDATE()
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@observacoes", observacao),
                new SqlParameter("@id", cartaoId));

            LogSuccess($"Cartão {cartaoId} restaurado");
        }

        /// <summary>
        /// Bloqueia uma comanda atravs do cartão físico
        /// </summary>
        public async Task<int> BloquearPorCartaoAsync(int numeroCartao, int usuarioId)
        {
            LoggerService.Info($"[ComandaFisicaService] Bloqueando por cartão #{numeroCartao:D3}, usuário {usuarioId}");
            var cartao = await ObterPorNumeroAsync(numeroCartao);

            if (cartao == null)
            {
                throw new InvalidOperationException($"Cartão #{numeroCartao:D3} não encontrado");
            }

            if (!cartao.Disponivel)
            {
                throw new InvalidOperationException($"Cartão #{numeroCartao:D3} est indisponível");
            }

            return await _comandaCoreService.BloquearAsync(cartao.ComandaId, usuarioId);
        }

        /// <summary>
        /// Libera uma comanda atravs do cartão físico
        /// </summary>
        public async Task LiberarPorCartaoAsync(int numeroCartao, int usuarioId, decimal valorConsumo = 0)
        {
            LoggerService.Info($"[ComandaFisicaService] Liberando por cartão #{numeroCartao:D3}, usuário {usuarioId}, valor=R${valorConsumo:F2}");
            var cartao = await ObterPorNumeroAsync(numeroCartao);

            if (cartao == null)
            {
                throw new InvalidOperationException($"Cartão #{numeroCartao:D3} não encontrado");
            }

            await _comandaCoreService.LiberarAsync(cartao.ComandaId, usuarioId, valorConsumo);
        }

        // ===== MAPEAMENTO =====

        private CartaoFisico MapCartaoFromReader(SqlDataReader reader)
        {
            return new CartaoFisico
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                NumeroCartao = reader.GetInt32(reader.GetOrdinal("numero_cartao")),
                CodigoBarras = reader.GetString(reader.GetOrdinal("codigo_barras")),
                Descricao = reader.IsDBNull(reader.GetOrdinal("descricao")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("descricao")),
                Disponivel = reader.GetBoolean(reader.GetOrdinal("disponivel")),
                ComandaId = reader.GetInt32(reader.GetOrdinal("comanda_id")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                AtualizadoEm = reader.IsDBNull(reader.GetOrdinal("atualizado_em")) 
                    ? null 
                    : reader.GetDateTime(reader.GetOrdinal("atualizado_em")),
                Observacoes = reader.IsDBNull(reader.GetOrdinal("observacoes")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("observacoes"))
            };
        }

        private static async Task<string> BuildAtivoFilterAsync(SqlConnection connection, string? alias = null)
        {
            string checkSql = @"
                SELECT COUNT(*)
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";

            using var command = new SqlCommand(checkSql, connection);
            var hasAtivoColumn = (int)await command.ExecuteScalarAsync() > 0;

            if (!hasAtivoColumn)
                return string.Empty;

            var prefix = string.IsNullOrWhiteSpace(alias) ? string.Empty : $"{alias}.";
            return $" AND {prefix}ativo = 1";
        }
    }
}
