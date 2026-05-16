using System.Data.SqlClient;
using comandasXml.Models;
using comandasXml.Models.Enums;
using comandasXml.Services.Base;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciamento de perdas e cancelamentos.
    /// Todo cancelamento exige motivo e  auditado.
    /// </summary>
    public class PerdaCancelamentoService : BaseService
    {
        private static readonly Dictionary<TipoPerda, string> NomesTipoPerda = new()
        {
            { TipoPerda.CancelamentoComanda, "Cancelamento de Comanda" },
            { TipoPerda.CancelamentoItem, "Cancelamento de Item" },
            { TipoPerda.ProdutoEstragado, "Produto Estragado" },
            { TipoPerda.ProdutoQuebrado, "Produto Quebrado" },
            { TipoPerda.DevolucaoCliente, "Devoluo do Cliente" },
            { TipoPerda.ErroOperacional, "Erro Operacional" },
            { TipoPerda.Desconto, "Desconto Concedido" },
            { TipoPerda.Cortesia, "Cortesia" },
            { TipoPerda.Outros, "Outros" }
        };

        /// <summary>
        /// Registra uma nova perda/cancelamento
        /// </summary>
        public async Task<RegistroPerda> RegistrarPerdaAsync(CriarPerdaDto dto)
        {
            LoggerService.Info($"[PerdaCancelamentoService] Registrando perda: tipo={dto.Tipo}, valor=R${dto.Valor:F2}, usuário={dto.UsuarioId}");
            // Validações
            if (string.IsNullOrWhiteSpace(dto.Motivo))
            {
                throw new ArgumentException("Motivo  obrigatrio para registrar perda/cancelamento");
            }

            if (dto.Valor < 0)
            {
                throw new ArgumentException("Valor não pode ser negativo");
            }

            if (dto.UsuarioId <= 0)
            {
                throw new ArgumentException("ID do usurio  obrigatrio");
            }

            using var connection = await CreateConnectionAsync();

            // Obter nome do usurio
            string? nomeUsuario = await ObterNomeUsuarioAsync(connection, dto.UsuarioId);

            // Obter número da comanda se informada
            int? numeroComanda = null;
            if (dto.ComandaId.HasValue)
            {
                numeroComanda = await ObterNumeroComandaAsync(connection, dto.ComandaId.Value);
            }

            // Determinar turno baseado na hora atual
            string turno = DeterminarTurno(DateTime.Now);

            string sql = @"
                INSERT INTO registro_perda (
                    tipo, status, motivo, descricao, valor, quantidade,
                    comanda_id, numero_comanda, produto_id, nome_produto, codigo_produto,
                    usuario_registro_id, nome_usuario_registro, turno, referencia_externa,
                    criado_em
                ) OUTPUT INSERTED.id VALUES (
                    @tipo, @status, @motivo, @descricao, @valor, @quantidade,
                    @comandaId, @numeroComanda, @produtoId, @nomeProduto, @codigoProduto,
                    @usuarioId, @nomeUsuario, @turno, @referenciaExterna,
                    GETDATE()
                )";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@tipo", (int)dto.Tipo);
            command.Parameters.AddWithValue("@status", (int)StatusPerda.Pendente);
            command.Parameters.AddWithValue("@motivo", dto.Motivo);
            command.Parameters.AddWithValue("@descricao", (object?)dto.Descricao ?? DBNull.Value);
            command.Parameters.AddWithValue("@valor", dto.Valor);
            command.Parameters.AddWithValue("@quantidade", dto.Quantidade);
            command.Parameters.AddWithValue("@comandaId", (object?)dto.ComandaId ?? DBNull.Value);
            command.Parameters.AddWithValue("@numeroComanda", (object?)numeroComanda ?? DBNull.Value);
            command.Parameters.AddWithValue("@produtoId", (object?)dto.ProdutoId ?? DBNull.Value);
            command.Parameters.AddWithValue("@nomeProduto", (object?)dto.NomeProduto ?? DBNull.Value);
            command.Parameters.AddWithValue("@codigoProduto", (object?)dto.CodigoProduto ?? DBNull.Value);
            command.Parameters.AddWithValue("@usuarioId", dto.UsuarioId);
            command.Parameters.AddWithValue("@nomeUsuario", (object?)nomeUsuario ?? DBNull.Value);
            command.Parameters.AddWithValue("@turno", turno);
            command.Parameters.AddWithValue("@referenciaExterna", (object?)dto.ReferenciaExterna ?? DBNull.Value);

            int id = (int)await command.ExecuteScalarAsync();

            LogSuccess($"Perda registrada ID {id}: {NomesTipoPerda[dto.Tipo]} - R$ {dto.Valor:F2}");

            return await ObterPorIdAsync(id) ?? throw new Exception("Erro ao recuperar registro criado");
        }

        /// <summary>
        /// Obtém um registro de perda por ID
        /// </summary>
        public async Task<RegistroPerda?> ObterPorIdAsync(int id)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    id, tipo, status, motivo, descricao, valor, quantidade,
                    comanda_id, numero_comanda, produto_id, nome_produto, codigo_produto,
                    usuario_registro_id, nome_usuario_registro, criado_em,
                    usuario_aprovacao_id, nome_usuario_aprovacao, processado_em, justificativa_aprovacao,
                    turno, referencia_externa
                FROM registro_perda
                WHERE id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapearRegistro(reader);
            }

            return null;
        }

        /// <summary>
        /// Aprova um registro de perda
        /// </summary>
        public async Task<RegistroPerda> AprovarAsync(int id, int usuarioAprovacaoId, string? justificativa = null)
        {
            LoggerService.Info($"[PerdaCancelamentoService] Aprovando perda ID={id}, aprovador={usuarioAprovacaoId}");
            var registro = await ObterPorIdAsync(id);
            if (registro == null)
            {
                throw new InvalidOperationException("Registro não encontrado");
            }

            if (registro.Status != StatusPerda.Pendente)
            {
                throw new InvalidOperationException($"Registro j foi {registro.Status}");
            }

            using var connection = await CreateConnectionAsync();

            string? nomeUsuario = await ObterNomeUsuarioAsync(connection, usuarioAprovacaoId);

            string sql = @"
                UPDATE registro_perda
                SET status = @status,
                    usuario_aprovacao_id = @usuarioId,
                    nome_usuario_aprovacao = @nomeUsuario,
                    processado_em = GETDATE(),
                    justificativa_aprovacao = @justificativa
                WHERE id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@status", (int)StatusPerda.Aprovado);
            command.Parameters.AddWithValue("@usuarioId", usuarioAprovacaoId);
            command.Parameters.AddWithValue("@nomeUsuario", (object?)nomeUsuario ?? DBNull.Value);
            command.Parameters.AddWithValue("@justificativa", (object?)justificativa ?? DBNull.Value);

            await command.ExecuteNonQueryAsync();

            LogSuccess($"Perda {id} aprovada por usurio {usuarioAprovacaoId}");

            return await ObterPorIdAsync(id) ?? throw new Exception("Erro ao recuperar registro");
        }

        /// <summary>
        /// Rejeita um registro de perda
        /// </summary>
        public async Task<RegistroPerda> RejeitarAsync(int id, int usuarioAprovacaoId, string justificativa)
        {
            LoggerService.Info($"[PerdaCancelamentoService] Rejeitando perda ID={id}, aprovador={usuarioAprovacaoId}");
            if (string.IsNullOrWhiteSpace(justificativa))
            {
                throw new ArgumentException("Justificativa  obrigatria para rejeitar");
            }

            var registro = await ObterPorIdAsync(id);
            if (registro == null)
            {
                throw new InvalidOperationException("Registro não encontrado");
            }

            if (registro.Status != StatusPerda.Pendente)
            {
                throw new InvalidOperationException($"Registro j foi {registro.Status}");
            }

            using var connection = await CreateConnectionAsync();

            string? nomeUsuario = await ObterNomeUsuarioAsync(connection, usuarioAprovacaoId);

            string sql = @"
                UPDATE registro_perda
                SET status = @status,
                    usuario_aprovacao_id = @usuarioId,
                    nome_usuario_aprovacao = @nomeUsuario,
                    processado_em = GETDATE(),
                    justificativa_aprovacao = @justificativa
                WHERE id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@status", (int)StatusPerda.Rejeitado);
            command.Parameters.AddWithValue("@usuarioId", usuarioAprovacaoId);
            command.Parameters.AddWithValue("@nomeUsuario", (object?)nomeUsuario ?? DBNull.Value);
            command.Parameters.AddWithValue("@justificativa", justificativa);

            await command.ExecuteNonQueryAsync();

            LogSuccess($"Perda {id} rejeitada por usurio {usuarioAprovacaoId}");

            return await ObterPorIdAsync(id) ?? throw new Exception("Erro ao recuperar registro");
        }

        /// <summary>
        /// Lista registros de perda com filtros
        /// </summary>
        public async Task<ResultadoPerdas> ListarAsync(FiltroPerdas filtro)
        {
            using var connection = await CreateConnectionAsync();

            // Construir WHERE dinmico
            var conditions = new List<string>();
            var parameters = new List<SqlParameter>();

            if (filtro.DataInicio.HasValue)
            {
                conditions.Add("CAST(criado_em AS DATE) >= @dataInicio");
                parameters.Add(new SqlParameter("@dataInicio", filtro.DataInicio.Value.Date));
            }

            if (filtro.DataFim.HasValue)
            {
                conditions.Add("CAST(criado_em AS DATE) <= @dataFim");
                parameters.Add(new SqlParameter("@dataFim", filtro.DataFim.Value.Date));
            }

            if (filtro.Tipo.HasValue)
            {
                conditions.Add("tipo = @tipo");
                parameters.Add(new SqlParameter("@tipo", (int)filtro.Tipo.Value));
            }

            if (filtro.Status.HasValue)
            {
                conditions.Add("status = @status");
                parameters.Add(new SqlParameter("@status", (int)filtro.Status.Value));
            }

            if (filtro.UsuarioId.HasValue)
            {
                conditions.Add("usuario_registro_id = @usuarioId");
                parameters.Add(new SqlParameter("@usuarioId", filtro.UsuarioId.Value));
            }

            if (filtro.ProdutoId.HasValue)
            {
                conditions.Add("produto_id = @produtoId");
                parameters.Add(new SqlParameter("@produtoId", filtro.ProdutoId.Value));
            }

            if (filtro.ComandaId.HasValue)
            {
                conditions.Add("comanda_id = @comandaId");
                parameters.Add(new SqlParameter("@comandaId", filtro.ComandaId.Value));
            }

            if (filtro.ValorMinimo.HasValue)
            {
                conditions.Add("valor >= @valorMinimo");
                parameters.Add(new SqlParameter("@valorMinimo", filtro.ValorMinimo.Value));
            }

            if (filtro.ValorMaximo.HasValue)
            {
                conditions.Add("valor <= @valorMaximo");
                parameters.Add(new SqlParameter("@valorMaximo", filtro.ValorMaximo.Value));
            }

            if (!string.IsNullOrWhiteSpace(filtro.Turno))
            {
                conditions.Add("turno = @turno");
                parameters.Add(new SqlParameter("@turno", filtro.Turno));
            }

            string whereClause = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

            // Contar total
            string countSql = $"SELECT COUNT(*), ISNULL(SUM(valor), 0) FROM registro_perda {whereClause}";
            using var countCommand = new SqlCommand(countSql, connection);
            countCommand.Parameters.AddRange(parameters.ToArray());

            int totalRegistros = 0;
            decimal valorTotal = 0;

            using (var countReader = await countCommand.ExecuteReaderAsync())
            {
                if (await countReader.ReadAsync())
                {
                    totalRegistros = countReader.GetInt32(0);
                    valorTotal = countReader.GetDecimal(1);
                }
            }

            // Buscar registros paginados
            int offset = (filtro.Pagina - 1) * filtro.ItensPorPagina;

            string sql = $@"
                SELECT 
                    id, tipo, status, motivo, descricao, valor, quantidade,
                    comanda_id, numero_comanda, produto_id, nome_produto, codigo_produto,
                    usuario_registro_id, nome_usuario_registro, criado_em,
                    usuario_aprovacao_id, nome_usuario_aprovacao, processado_em, justificativa_aprovacao,
                    turno, referencia_externa
                FROM registro_perda
                {whereClause}
                ORDER BY criado_em DESC
                OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY";

            var newParams = new List<SqlParameter>(parameters.Select(p => new SqlParameter(p.ParameterName, p.Value)));
            newParams.Add(new SqlParameter("@offset", offset));
            newParams.Add(new SqlParameter("@limit", filtro.ItensPorPagina));

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(newParams.ToArray());

            var registros = new List<RegistroPerda>();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                registros.Add(MapearRegistro(reader));
            }

            return new ResultadoPerdas
            {
                Registros = registros,
                TotalRegistros = totalRegistros,
                TotalPaginas = (int)Math.Ceiling(totalRegistros / (double)filtro.ItensPorPagina),
                PaginaAtual = filtro.Pagina,
                ValorTotalFiltrado = valorTotal
            };
        }

        /// <summary>
        /// Obtém mtricas completas de perdas
        /// </summary>
        public async Task<MetricasPerdas> ObterMetricasAsync()
        {
            using var connection = await CreateConnectionAsync();

            var metricas = new MetricasPerdas();

            // Totais gerais
            await CalcularTotaisGeraisAsync(connection, metricas);

            // Perdas por tipo
            metricas.PerdasPorTipo = await ObterPerdasPorTipoAsync(connection);

            // Perdas por operador
            metricas.PerdasPorOperador = await ObterPerdasPorOperadorAsync(connection);

            // Top produtos com perda
            metricas.TopProdutosPerda = await ObterTopProdutosPerdaAsync(connection);

            // Perdas por dia (últimos 30 dias)
            metricas.PerdasPorDia = await ObterPerdasPorDiaAsync(connection);

            // Perdas por turno
            metricas.PerdasPorTurno = await ObterPerdasPorTurnoAsync(connection);

            // Pendentes de aprovao
            metricas.PendenteAprovacao = await ContarPendentesAsync(connection);

            return metricas;
        }

        #region Métodos Privados - Mtricas

        private async Task CalcularTotaisGeraisAsync(SqlConnection connection, MetricasPerdas metricas)
        {
            string sql = @"
                SELECT
                    -- Hoje
                    (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                     WHERE CAST(criado_em AS DATE) = CAST(GETDATE() AS DATE) AND status IN (2,4)) AS perda_hoje,
                    (SELECT COUNT(*) FROM registro_perda 
                     WHERE CAST(criado_em AS DATE) = CAST(GETDATE() AS DATE) AND status IN (2,4)) AS qtd_hoje,
                    -- Semana
                    (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                     WHERE criado_em >= DATEADD(DAY, -7, GETDATE()) AND status IN (2,4)) AS perda_semana,
                    -- Ms atual
                    (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                     WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE()) AND status IN (2,4)) AS perda_mes,
                    (SELECT COUNT(*) FROM registro_perda 
                     WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE()) AND status IN (2,4)) AS qtd_mes,
                    -- Ms anterior (para variao)
                    (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                     WHERE YEAR(criado_em) = YEAR(DATEADD(MONTH, -1, GETDATE())) 
                       AND MONTH(criado_em) = MONTH(DATEADD(MONTH, -1, GETDATE())) AND status IN (2,4)) AS perda_mes_anterior,
                    -- Ano
                    (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                     WHERE YEAR(criado_em) = YEAR(GETDATE()) AND status IN (2,4)) AS perda_ano,
                    -- Faturamento do ms (para percentual)
                    (SELECT ISNULL(SUM(valor_consumo), 0) FROM comanda_uso 
                     WHERE YEAR(finalizado_em) = YEAR(GETDATE()) AND MONTH(finalizado_em) = MONTH(GETDATE())) AS faturamento_mes";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                metricas.TotalPerdasHoje = reader.GetDecimal(0);
                metricas.QuantidadePerdasHoje = reader.GetInt32(1);
                metricas.TotalPerdasSemana = reader.GetDecimal(2);
                metricas.TotalPerdasMes = reader.GetDecimal(3);
                metricas.QuantidadePerdasMes = reader.GetInt32(4);
                decimal perdaMesAnterior = reader.GetDecimal(5);
                metricas.TotalPerdasAno = reader.GetDecimal(6);
                decimal faturamentoMes = reader.GetDecimal(7);

                // Calcular variao
                if (perdaMesAnterior > 0)
                {
                    metricas.VariacaoMesAnterior = ((metricas.TotalPerdasMes - perdaMesAnterior) / perdaMesAnterior) * 100;
                }

                // Calcular percentual sobre faturamento
                if (faturamentoMes > 0)
                {
                    metricas.PercentualPerdasFaturamento = (metricas.TotalPerdasMes / faturamentoMes) * 100;
                }

                // Ticket mdio de perda
                if (metricas.QuantidadePerdasMes > 0)
                {
                    metricas.TicketMedioPerda = metricas.TotalPerdasMes / metricas.QuantidadePerdasMes;
                }
            }
        }

        private async Task<List<PerdaPorTipo>> ObterPerdasPorTipoAsync(SqlConnection connection)
        {
            var resultado = new List<PerdaPorTipo>();
            decimal valorTotal = 0;

            string sql = @"
                SELECT tipo, COUNT(*) AS quantidade, SUM(valor) AS valor_total
                FROM registro_perda
                WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE())
                  AND status IN (2, 4)
                GROUP BY tipo
                ORDER BY valor_total DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var tipo = (TipoPerda)reader.GetInt32(0);
                var item = new PerdaPorTipo
                {
                    Tipo = tipo,
                    NomeTipo = NomesTipoPerda.GetValueOrDefault(tipo, "Outros"),
                    Quantidade = reader.GetInt32(1),
                    ValorTotal = reader.GetDecimal(2)
                };
                resultado.Add(item);
                valorTotal += item.ValorTotal;
            }

            // Calcular percentuais
            foreach (var item in resultado)
            {
                if (valorTotal > 0)
                {
                    item.Percentual = (item.ValorTotal / valorTotal) * 100;
                }
            }

            return resultado;
        }

        private async Task<List<PerdaPorOperador>> ObterPerdasPorOperadorAsync(SqlConnection connection)
        {
            var resultado = new List<PerdaPorOperador>();
            decimal valorTotal = 0;

            string sql = @"
                SELECT usuario_registro_id, nome_usuario_registro, COUNT(*) AS quantidade, SUM(valor) AS valor_total
                FROM registro_perda
                WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE())
                  AND status IN (2, 4)
                GROUP BY usuario_registro_id, nome_usuario_registro
                ORDER BY valor_total DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var item = new PerdaPorOperador
                {
                    UsuarioId = reader.GetInt32(0),
                    NomeUsuario = reader.IsDBNull(1) ? "Desconhecido" : reader.GetString(1),
                    Quantidade = reader.GetInt32(2),
                    ValorTotal = reader.GetDecimal(3)
                };
                resultado.Add(item);
                valorTotal += item.ValorTotal;
            }

            // Calcular percentuais
            foreach (var item in resultado)
            {
                if (valorTotal > 0)
                {
                    item.Percentual = (item.ValorTotal / valorTotal) * 100;
                }
            }

            return resultado;
        }

        private async Task<List<PerdaPorProduto>> ObterTopProdutosPerdaAsync(SqlConnection connection)
        {
            var resultado = new List<PerdaPorProduto>();

            string sql = @"
                SELECT TOP 10 
                    produto_id, nome_produto, codigo_produto, 
                    SUM(quantidade) AS quantidade, SUM(valor) AS valor_total, COUNT(*) AS ocorrencias
                FROM registro_perda
                WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE())
                  AND status IN (2, 4)
                  AND (produto_id IS NOT NULL OR nome_produto IS NOT NULL)
                GROUP BY produto_id, nome_produto, codigo_produto
                ORDER BY valor_total DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                resultado.Add(new PerdaPorProduto
                {
                    ProdutoId = reader.IsDBNull(0) ? null : reader.GetInt32(0),
                    NomeProduto = reader.IsDBNull(1) ? "No identificado" : reader.GetString(1),
                    CodigoProduto = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Quantidade = reader.GetInt32(3),
                    ValorTotal = reader.GetDecimal(4),
                    Ocorrencias = reader.GetInt32(5)
                });
            }

            return resultado;
        }

        private async Task<List<PerdaPorDia>> ObterPerdasPorDiaAsync(SqlConnection connection)
        {
            var resultado = new List<PerdaPorDia>();
            var diasSemana = new[] { "Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sb" };

            string sql = @"
                SELECT CAST(criado_em AS DATE) AS data, COUNT(*) AS quantidade, SUM(valor) AS valor_total
                FROM registro_perda
                WHERE criado_em >= DATEADD(DAY, -30, GETDATE())
                  AND status IN (2, 4)
                GROUP BY CAST(criado_em AS DATE)
                ORDER BY data";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var data = reader.GetDateTime(0);
                resultado.Add(new PerdaPorDia
                {
                    Data = data,
                    DiaSemana = diasSemana[(int)data.DayOfWeek],
                    Quantidade = reader.GetInt32(1),
                    ValorTotal = reader.GetDecimal(2)
                });
            }

            return resultado;
        }

        private async Task<List<PerdaPorTurno>> ObterPerdasPorTurnoAsync(SqlConnection connection)
        {
            var resultado = new List<PerdaPorTurno>();
            decimal valorTotal = 0;

            string sql = @"
                SELECT turno, COUNT(*) AS quantidade, SUM(valor) AS valor_total
                FROM registro_perda
                WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE())
                  AND status IN (2, 4)
                  AND turno IS NOT NULL
                GROUP BY turno
                ORDER BY valor_total DESC";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var item = new PerdaPorTurno
                {
                    Turno = reader.GetString(0),
                    Quantidade = reader.GetInt32(1),
                    ValorTotal = reader.GetDecimal(2)
                };
                resultado.Add(item);
                valorTotal += item.ValorTotal;
            }

            // Calcular percentuais
            foreach (var item in resultado)
            {
                if (valorTotal > 0)
                {
                    item.Percentual = (item.ValorTotal / valorTotal) * 100;
                }
            }

            return resultado;
        }

        private async Task<int> ContarPendentesAsync(SqlConnection connection)
        {
            string sql = "SELECT COUNT(*) FROM registro_perda WHERE status = 1";
            using var command = new SqlCommand(sql, connection);
            return (int)await command.ExecuteScalarAsync();
        }

        #endregion

        #region Métodos Auxiliares

        private RegistroPerda MapearRegistro(SqlDataReader reader)
        {
            return new RegistroPerda
            {
                Id = reader.GetInt32(0),
                Tipo = (TipoPerda)reader.GetInt32(1),
                Status = (StatusPerda)reader.GetInt32(2),
                Motivo = reader.GetString(3),
                Descricao = reader.IsDBNull(4) ? null : reader.GetString(4),
                Valor = reader.GetDecimal(5),
                Quantidade = reader.GetInt32(6),
                ComandaId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                NumeroComanda = reader.IsDBNull(8) ? null : reader.GetInt32(8),
                ProdutoId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                NomeProduto = reader.IsDBNull(10) ? null : reader.GetString(10),
                CodigoProduto = reader.IsDBNull(11) ? null : reader.GetString(11),
                UsuarioRegistroId = reader.GetInt32(12),
                NomeUsuarioRegistro = reader.IsDBNull(13) ? null : reader.GetString(13),
                CriadoEm = reader.GetDateTime(14),
                UsuarioAprovacaoId = reader.IsDBNull(15) ? null : reader.GetInt32(15),
                NomeUsuarioAprovacao = reader.IsDBNull(16) ? null : reader.GetString(16),
                ProcessadoEm = reader.IsDBNull(17) ? null : reader.GetDateTime(17),
                JustificativaAprovacao = reader.IsDBNull(18) ? null : reader.GetString(18),
                Turno = reader.IsDBNull(19) ? null : reader.GetString(19),
                ReferenciaExterna = reader.IsDBNull(20) ? null : reader.GetString(20)
            };
        }

        private async Task<string?> ObterNomeUsuarioAsync(SqlConnection connection, int usuarioId)
        {
            string sql = "SELECT nome FROM usuarios WHERE id = @id";
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", usuarioId);
            var result = await command.ExecuteScalarAsync();
            return result as string;
        }

        private async Task<int?> ObterNumeroComandaAsync(SqlConnection connection, int comandaId)
        {
            string sql = "SELECT numero FROM comanda WHERE id = @id";
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", comandaId);
            var result = await command.ExecuteScalarAsync();
            return result as int?;
        }

        private string DeterminarTurno(DateTime hora)
        {
            int h = hora.Hour;
            return h switch
            {
                >= 6 and < 12 => "Manh",
                >= 12 and < 18 => "Tarde",
                >= 18 and < 24 => "Noite",
                _ => "Madrugada"
            };
        }

        private void LogSuccess(string message)
        {
            LoggerService.Info($"[PerdaCancelamentoService] {message}");
            Console.WriteLine($"[PerdaCancelamentoService] ? {message}");
        }
        private void LogError(string message, Exception? ex = null)
        {
            if (ex != null)
                LoggerService.Error(ex, $"[PerdaCancelamentoService] {message}");
            else
                LoggerService.Error($"[PerdaCancelamentoService] {message}");
            Console.WriteLine($"[PerdaCancelamentoService] ? {message}" + (ex != null ? $": {ex.Message}" : ""));
        }

        #endregion
    }
}
