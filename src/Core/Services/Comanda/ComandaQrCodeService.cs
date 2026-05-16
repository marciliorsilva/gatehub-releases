using System.Data.SqlClient;
using comandasXml.Models;
using comandasXml.Models.Enums;
using comandasXml.Services.Base;

namespace comandasXml.Services.ComandaServices
{
    /// <summary>
    /// Serviço para gerenciamento de comandas com origem QR Code.
    /// Responsável por operações específicas de QR Codes.
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. Um QR Code s pode estar associado a UMA comanda
    /// 2. O código único  gerado automaticamente
    /// 3. QR Codes podem ter validade configurvel
    /// 4. QR Codes de uso único expiram aps primeira utilizao
    /// 5. QR Codes fixos so vinculados a mesas
    /// </remarks>
    public class ComandaQrCodeService : BaseService
    {
        private readonly ComandaCoreService _comandaCoreService;
        private readonly string _baseUrl;

        public ComandaQrCodeService(ComandaCoreService comandaCoreService)
        {
            _comandaCoreService = comandaCoreService;
            _baseUrl = "https://mhacesso.com.br/qr";
        }

        // ===== VALIDAÇÕES =====

        /// <summary>
        /// Verifica se o código único já existe
        /// </summary>
        public async Task<bool> CodigoExisteAsync(string codigoUnico)
        {
            string sql = "SELECT COUNT(*) FROM qr_code WHERE codigo_unico = @codigoUnico";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@codigoUnico", codigoUnico));
            return count > 0;
        }

        /// <summary>
        /// Verifica se a comanda já possui um QR Code associado
        /// </summary>
        public async Task<bool> ComandaPossuiQrCodeAsync(int comandaId)
        {
            string sql = "SELECT COUNT(*) FROM qr_code WHERE comanda_id = @comandaId";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@comandaId", comandaId));
            return count > 0;
        }

        /// <summary>
        /// Valida se a comanda pode receber um QR Code
        /// </summary>
        private async Task ValidarAssociacaoAsync(int comandaId)
        {
            // Verificar se comanda existe
            if (!await _comandaCoreService.ExisteAsync(comandaId))
            {
                throw new InvalidOperationException($"Comanda {comandaId} não existe");
            }

            // Verificar se já possui origem do tipo QrCode
            await _comandaCoreService.ValidarOrigemUnicaAsync(comandaId, TipoOrigemComanda.QrCode);
        }

        /// <summary>
        /// Gera um código único para o QR Code
        /// </summary>
        private async Task<string> GerarCodigoUnicoAsync()
        {
            string codigo;
            int tentativas = 0;
            const int maxTentativas = 10;

            do
            {
                codigo = Guid.NewGuid().ToString("N");
                tentativas++;

                if (tentativas > maxTentativas)
                {
                    throw new InvalidOperationException("Não foi possvel gerar um código nico");
                }
            }
            while (await CodigoExisteAsync(codigo));

            return codigo;
        }

        // ===== OPERAÇÕES =====

        /// <summary>
        /// Cria um QR Code e associa a uma comanda existente
        /// </summary>
        public async Task<QrCode> CriarQrCodeAsync(
            int comandaId,
            TipoQrCode tipo = TipoQrCode.Avulso,
            int? mesaId = null,
            DateTime? expiraEm = null,
            bool usoUnico = false,
            string? descricao = null)
        {
            LoggerService.Info($"[ComandaQrCodeService] Criando QR Code para comanda {comandaId}, tipo={tipo}");
            // Validações
            await ValidarAssociacaoAsync(comandaId);

            // Gerar código nico
            string codigoUnico = await GerarCodigoUnicoAsync();
            string urlAcesso = $"{_baseUrl}/{codigoUnico}";

            using var connection = await CreateConnectionAsync();

            string sql = @"
                INSERT INTO qr_code (codigo_unico, token_sessao, tipo, mesa_id, url_acesso, 
                                     expira_em, uso_unico, descricao, ativo, comanda_id, criado_em)
                VALUES (@codigoUnico, NULL, @tipo, @mesaId, @urlAcesso, 
                        @expiraEm, @usoUnico, @descricao, 1, @comandaId, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@codigoUnico", codigoUnico);
            command.Parameters.AddWithValue("@tipo", (int)tipo);
            command.Parameters.AddWithValue("@mesaId", (object?)mesaId ?? DBNull.Value);
            command.Parameters.AddWithValue("@urlAcesso", urlAcesso);
            command.Parameters.AddWithValue("@expiraEm", (object?)expiraEm ?? DBNull.Value);
            command.Parameters.AddWithValue("@usoUnico", usoUnico);
            command.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
            command.Parameters.AddWithValue("@comandaId", comandaId);

            var id = (int)await command.ExecuteScalarAsync();

            // Atualizar origem na comanda
            await _comandaCoreService.AtualizarOrigemAsync(comandaId, TipoOrigemComanda.QrCode, id);

            LogSuccess($"QR Code criado com ID {id} para comanda {comandaId}");

            return new QrCode
            {
                Id = id,
                CodigoUnico = codigoUnico,
                Tipo = tipo,
                MesaId = mesaId,
                UrlAcesso = urlAcesso,
                ExpiraEm = expiraEm,
                UsoUnico = usoUnico,
                Descricao = descricao,
                Ativo = true,
                ComandaId = comandaId,
                CriadoEm = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Cria uma comanda com QR Code em uma nica operação
        /// </summary>
        public async Task<(Models.Comanda comanda, QrCode qrCode)> CriarComandaComQrCodeAsync(
            int numeroComanda,
            TipoQrCode tipo = TipoQrCode.Avulso,
            int? mesaId = null,
            DateTime? expiraEm = null,
            bool usoUnico = false,
            string? descricao = null)
        {
            LoggerService.Info($"[ComandaQrCodeService] Criando comanda #{numeroComanda:D3} com QR Code");
            // Validar número
            _comandaCoreService.ValidarNumero(numeroComanda);

            // Verificar se comanda já existe
            if (await _comandaCoreService.NumeroExisteAsync(numeroComanda))
            {
                throw new InvalidOperationException($"Comanda #{numeroComanda:D3} já existe");
            }

            // Criar comanda
            var comanda = await _comandaCoreService.CriarAsync(numeroComanda, TipoOrigemComanda.QrCode);

            // Criar QR Code
            var qrCode = await CriarQrCodeAsync(comanda.Id, tipo, mesaId, expiraEm, usoUnico, descricao);

            LogSuccess($"Comanda #{numeroComanda:D3} criada com QR Code");

            return (comanda, qrCode);
        }

        /// <summary>
        /// Cria mltiplos QR Codes avulsos para comandas em sequncia
        /// </summary>
        public async Task<List<(Models.Comanda comanda, QrCode qrCode)>> CriarQrCodesEmLoteAsync(
            int numeroInicial,
            int quantidade,
            DateTime? expiraEm = null,
            bool usoUnico = false)
        {
            LoggerService.Info($"[ComandaQrCodeService] Criando {quantidade} QR Codes em lote a partir do número {numeroInicial}");
            var resultados = new List<(Models.Comanda, QrCode)>();

            for (int i = 0; i < quantidade; i++)
            {
                int numero = numeroInicial + i;

                try
                {
                    var (comanda, qrCode) = await CriarComandaComQrCodeAsync(
                        numero, 
                        TipoQrCode.Avulso, 
                        null, 
                        expiraEm, 
                        usoUnico,
                        $"QR Code #{numero:D3}");

                    resultados.Add((comanda, qrCode));
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, $"[ComandaQrCodeService] Erro ao criar comanda #{numero:D3} em lote");
                    LogError($"Erro ao criar comanda #{numero:D3}", ex);
                    // Continua para prximo
                }
            }

            LogSuccess($"Criados {resultados.Count} de {quantidade} QR Codes em lote");

            return resultados;
        }

        /// <summary>
        /// Obtém um QR Code pelo ID
        /// </summary>
        public async Task<QrCode?> ObterPorIdAsync(int qrCodeId)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, codigo_unico, token_sessao, tipo, mesa_id, url_acesso,
                    criado_em, expira_em, uúltimo_escaneamento, total_escaneamentos,
                    ativo, uso_unico, descricao, comanda_id
                FROM qr_code 
                WHERE id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", qrCodeId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapQrCodeFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Obtém um QR Code pelo código nico
        /// </summary>
        public async Task<QrCode?> ObterPorCodigoAsync(string codigoUnico)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, codigo_unico, token_sessao, tipo, mesa_id, url_acesso,
                    criado_em, expira_em, uúltimo_escaneamento, total_escaneamentos,
                    ativo, uso_unico, descricao, comanda_id
                FROM qr_code 
                WHERE codigo_unico = @codigoUnico";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@codigoUnico", codigoUnico);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapQrCodeFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Lista todos os QR Codes
        /// </summary>
        public async Task<List<QrCode>> ListarTodosAsync()
        {
            using var connection = await CreateConnectionAsync();
            var qrCodes = new List<QrCode>();

            string sql = @"
                SELECT 
                    id, codigo_unico, token_sessao, tipo, mesa_id, url_acesso,
                    criado_em, expira_em, uúltimo_escaneamento, total_escaneamentos,
                    ativo, uso_unico, descricao, comanda_id
                FROM qr_code 
                ORDER BY criado_em DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                qrCodes.Add(MapQrCodeFromReader(reader));
            }

            return qrCodes;
        }

        /// <summary>
        /// Lista QR Codes ativos e vlidos
        /// </summary>
        public async Task<List<QrCode>> ListarAtivosAsync()
        {
            using var connection = await CreateConnectionAsync();
            var qrCodes = new List<QrCode>();

            string sql = @"
                SELECT 
                    q.id, q.codigo_unico, q.token_sessao, q.tipo, q.mesa_id, q.url_acesso,
                    q.criado_em, q.expira_em, q.uúltimo_escaneamento, q.total_escaneamentos,
                    q.ativo, q.uso_unico, q.descricao, q.comanda_id
                FROM qr_code q
                WHERE q.ativo = 1
                  AND (q.expira_em IS NULL OR q.expira_em > GETDATE())
                  AND (q.uso_unico = 0 OR q.total_escaneamentos = 0)
                ORDER BY q.criado_em DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                qrCodes.Add(MapQrCodeFromReader(reader));
            }

            return qrCodes;
        }

        /// <summary>
        /// Lista QR Codes por tipo
        /// </summary>
        public async Task<List<QrCode>> ListarPorTipoAsync(TipoQrCode tipo)
        {
            using var connection = await CreateConnectionAsync();
            var qrCodes = new List<QrCode>();

            string sql = @"
                SELECT 
                    id, codigo_unico, token_sessao, tipo, mesa_id, url_acesso,
                    criado_em, expira_em, uúltimo_escaneamento, total_escaneamentos,
                    ativo, uso_unico, descricao, comanda_id
                FROM qr_code 
                WHERE tipo = @tipo
                ORDER BY criado_em DESC";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@tipo", (int)tipo);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                qrCodes.Add(MapQrCodeFromReader(reader));
            }

            return qrCodes;
        }

        /// <summary>
        /// Registra um escaneamento do QR Code
        /// </summary>
        public async Task<bool> RegistrarEscaneamentoAsync(string codigoUnico)
        {
            var qrCode = await ObterPorCodigoAsync(codigoUnico);

            if (qrCode == null)
                throw new InvalidOperationException("QR Code não encontrado");

            if (!qrCode.Ativo)
                throw new InvalidOperationException("QR Code está desativado");

            if (qrCode.ExpiraEm.HasValue && DateTime.UtcNow > qrCode.ExpiraEm.Value)
                throw new InvalidOperationException("QR Code expirado");

            // UPDATE condicional atômico: a condição WHERE (uso_unico = 0 OR total_escaneamentos = 0)
            // garante que duas estações concorrentes não passem ambas — apenas uma incrementa,
            // a segunda recebe rowsAffected = 0 e sabe que o QR já foi usado.
            string sql = @"
                UPDATE qr_code WITH (UPDLOCK)
                SET uúltimo_escaneamento = GETDATE(),
                    total_escaneamentos  = total_escaneamentos + 1
                WHERE codigo_unico = @codigoUnico
                  AND ativo = 1
                  AND (expira_em IS NULL OR expira_em > GETDATE())
                  AND (uso_unico = 0 OR total_escaneamentos = 0)";

            int rows = await ExecuteNonQueryAsync(sql, new SqlParameter("@codigoUnico", codigoUnico));

            if (rows == 0)
                throw new InvalidOperationException("QR Code de uso único já foi utilizado");

            Log($"Escaneamento registrado para QR Code {qrCode.Id}");
            return true;
        }

        /// <summary>
        /// Inicia uma sessão para o QR Code (cliente escaneou)
        /// </summary>
        public async Task<string> IniciarSessaoAsync(string codigoUnico)
        {
            await RegistrarEscaneamentoAsync(codigoUnico);

            var qrCode = await ObterPorCodigoAsync(codigoUnico);
            if (qrCode == null)
            {
                throw new InvalidOperationException("QR Code não encontrado");
            }

            // Gerar token de sessão
            string tokenSessao = Guid.NewGuid().ToString("N");

            string sql = @"
                UPDATE qr_code 
                SET token_sessao = @tokenSessao
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@tokenSessao", tokenSessao),
                new SqlParameter("@id", qrCode.Id));

            LogSuccess($"Sessão iniciada para QR Code {qrCode.Id}");

            return tokenSessao;
        }

        /// <summary>
        /// Encerra a sessão do QR Code
        /// </summary>
        public async Task EncerrarSessaoAsync(int qrCodeId)
        {
            string sql = @"
                UPDATE qr_code 
                SET token_sessao = NULL
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@id", qrCodeId));

            LogSuccess($"Sessão encerrada para QR Code {qrCodeId}");
        }

        /// <summary>
        /// Desativa um QR Code
        /// </summary>
        public async Task DesativarAsync(int qrCodeId)
        {
            string sql = @"
                UPDATE qr_code 
                SET ativo = 0,
                    token_sessao = NULL
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@id", qrCodeId));

            Log($"QR Code {qrCodeId} desativado");
        }

        /// <summary>
        /// Ativa um QR Code
        /// </summary>
        public async Task AtivarAsync(int qrCodeId)
        {
            string sql = @"
                UPDATE qr_code 
                SET ativo = 1
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@id", qrCodeId));

            LogSuccess($"QR Code {qrCodeId} ativado");
        }

        /// <summary>
        /// Renova a validade de um QR Code
        /// </summary>
        public async Task RenovarValidadeAsync(int qrCodeId, DateTime novaExpiracao)
        {
            string sql = @"
                UPDATE qr_code 
                SET expira_em = @expiraEm
                WHERE id = @id";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@expiraEm", novaExpiracao),
                new SqlParameter("@id", qrCodeId));

            LogSuccess($"Validade do QR Code {qrCodeId} renovada at {novaExpiracao:dd/MM/yyyy HH:mm}");
        }

        /// <summary>
        /// Bloqueia uma comanda atravs do QR Code
        /// </summary>
        public async Task<int> BloquearPorQrCodeAsync(string codigoUnico, int usuarioId)
        {
            LoggerService.Info($"[ComandaQrCodeService] Bloqueando por QR Code, usuário {usuarioId}");
            var qrCode = await ObterPorCodigoAsync(codigoUnico);

            if (qrCode == null)
            {
                throw new InvalidOperationException("QR Code não encontrado");
            }

            if (!qrCode.Ativo)
            {
                throw new InvalidOperationException("QR Code est desativado");
            }

            // Registrar escaneamento
            await RegistrarEscaneamentoAsync(codigoUnico);

            return await _comandaCoreService.BloquearAsync(qrCode.ComandaId, usuarioId);
        }

        /// <summary>
        /// Libera uma comanda atravs do QR Code
        /// </summary>
        public async Task LiberarPorQrCodeAsync(string codigoUnico, int usuarioId, decimal valorConsumo = 0)
        {
            LoggerService.Info($"[ComandaQrCodeService] Liberando por QR Code, usuário {usuarioId}, valor=R${valorConsumo:F2}");
            var qrCode = await ObterPorCodigoAsync(codigoUnico);

            if (qrCode == null)
            {
                throw new InvalidOperationException("QR Code não encontrado");
            }

            await _comandaCoreService.LiberarAsync(qrCode.ComandaId, usuarioId, valorConsumo);

            // Encerrar sessão ao liberar
            await EncerrarSessaoAsync(qrCode.Id);
        }

        /// <summary>
        /// Valida um token de sessão
        /// </summary>
        public async Task<QrCode?> ValidarTokenSessaoAsync(string tokenSessao)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, codigo_unico, token_sessao, tipo, mesa_id, url_acesso,
                    criado_em, expira_em, uúltimo_escaneamento, total_escaneamentos,
                    ativo, uso_unico, descricao, comanda_id
                FROM qr_code 
                WHERE token_sessao = @tokenSessao
                  AND ativo = 1";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@tokenSessao", tokenSessao);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapQrCodeFromReader(reader);
            }

            return null;
        }

        // ===== MAPEAMENTO =====

        private QrCode MapQrCodeFromReader(SqlDataReader reader)
        {
            return new QrCode
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                CodigoUnico = reader.GetString(reader.GetOrdinal("codigo_unico")),
                TokenSessao = reader.IsDBNull(reader.GetOrdinal("token_sessao")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("token_sessao")),
                Tipo = (TipoQrCode)reader.GetInt32(reader.GetOrdinal("tipo")),
                MesaId = reader.IsDBNull(reader.GetOrdinal("mesa_id")) 
                    ? null 
                    : reader.GetInt32(reader.GetOrdinal("mesa_id")),
                UrlAcesso = reader.IsDBNull(reader.GetOrdinal("url_acesso")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("url_acesso")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                ExpiraEm = reader.IsDBNull(reader.GetOrdinal("expira_em")) 
                    ? null 
                    : reader.GetDateTime(reader.GetOrdinal("expira_em")),
                UltimoEscaneamento = reader.IsDBNull(reader.GetOrdinal("uúltimo_escaneamento")) 
                    ? null 
                    : reader.GetDateTime(reader.GetOrdinal("uúltimo_escaneamento")),
                TotalEscaneamentos = reader.GetInt32(reader.GetOrdinal("total_escaneamentos")),
                Ativo = reader.GetBoolean(reader.GetOrdinal("ativo")),
                UsoUnico = reader.GetBoolean(reader.GetOrdinal("uso_unico")),
                Descricao = reader.IsDBNull(reader.GetOrdinal("descricao")) 
                    ? null 
                    : reader.GetString(reader.GetOrdinal("descricao")),
                ComandaId = reader.GetInt32(reader.GetOrdinal("comanda_id"))
            };
        }
    }
}
