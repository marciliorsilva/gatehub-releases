using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.IPC.Handlers.Dashboard;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para fornecer métricas do dashboard administrativo
    /// </summary>
    public class DashboardService
    {

        /// <summary>
        /// Obtém todas as métricas do dashboard
        /// Otimizado para buscar métricas básicas em paralelo
        /// </summary>
        public async Task<DashboardMetrics> GetDashboardMetricsAsync(DashboardMetricsFilter? filters = null)
        {
            LoggerService.Debug("[DashboardService] Iniciando consulta de métricas do dashboard");
            // Obter nome do mês atual
            var mesesNomes = new Dictionary<int, string>
            {
                { 1, "Janeiro" }, { 2, "Fevereiro" }, { 3, "Março" }, { 4, "Abril" },
                { 5, "Maio" }, { 6, "Junho" }, { 7, "Julho" }, { 8, "Agosto" },
                { 9, "Setembro" }, { 10, "Outubro" }, { 11, "Novembro" }, { 12, "Dezembro" }
            };
            var mesAtual = mesesNomes[DateTime.Now.Month];

            // Executar consultas de métricas básicas em paralelo para melhor performance
            filters ??= new DashboardMetricsFilter();

            var basicMetricsTask = GetBasicMetricsAsync(filters.ClientesAtendidosData);
            var financialMetricsTask = GetFinancialMetricsAsync();
            var lossMetricsTask = GetLossMetricsAsync();

            // Aguardar todas as métricas básicas simultaneamente
            await Task.WhenAll(basicMetricsTask, financialMetricsTask, lossMetricsTask);

            var basicMetrics = await basicMetricsTask;
            var financialMetrics = await financialMetricsTask;
            var lossMetrics = await lossMetricsTask;

            // Buscar dados de gráficos em paralelo
            var entradasSemanaTask = GetEntradasPorDiaSemanaAsync(filters.EntradasSemanaInicio, filters.EntradasSemanaFim);
            var clientesMesTask = GetClientesAtendidosPorMesAsync();
            var picoHorarioTask = GetPicoHorarioAsync(filters.PicoHorarioData);
            var faturamentoDiarioTask = GetFaturamentoDiarioMesAsync();
            var evolucaoMensalTask = GetEvolucaoFaturamentoMensalAsync();
            var ticketMedioPorMesTask = GetTicketMedioPorMesAsync();

            await Task.WhenAll(entradasSemanaTask, clientesMesTask, picoHorarioTask, 
                              faturamentoDiarioTask, evolucaoMensalTask, ticketMedioPorMesTask);

            var metrics = new DashboardMetrics
            {
                // Métricas Operacionais (de basicMetrics)
                TotalComandas = basicMetrics.TotalComandas,
                EntradasHoje = basicMetrics.EntradasHoje,
                ClientesAtendidosHoje = basicMetrics.ClientesAtendidosHoje,
                ComandasEmUso = basicMetrics.ComandasEmUso,
                TempoMedioPermanencia = basicMetrics.TempoMedioPermanencia,

                // Métricas Financeiras (de financialMetrics)
                FaturamentoHoje = financialMetrics.FaturamentoHoje,
                FaturamentoMes = financialMetrics.FaturamentoMes,
                TicketMedioHoje = financialMetrics.TicketMedioHoje,
                TicketMedioMes = financialMetrics.TicketMedioMes,
                TotalHistoricoFaturado = financialMetrics.TotalHistoricoFaturado,
                MesAtual = mesAtual,

                // Métricas de Perdas (de lossMetrics)
                TotalPerdasHoje = lossMetrics.TotalPerdasHoje,
                TotalPerdasMes = lossMetrics.TotalPerdasMes,
                QuantidadePerdasPendentes = lossMetrics.QuantidadePerdasPendentes,

                // Dados para gráficos (já aguardados)
                EntradasPorDiaSemana = await entradasSemanaTask,
                ClientesAtendidosPorMes = await clientesMesTask,
                PicoHorario = await picoHorarioTask,
                FaturamentoDiarioMes = await faturamentoDiarioTask,
                EvolucaoFaturamentoMensal = await evolucaoMensalTask,
                TicketMedioPorMes = await ticketMedioPorMesTask
            };

            // Calcular percentual de perdas sobre faturamento
            if (metrics.FaturamentoMes > 0)
            {
                metrics.PercentualPerdasFaturamento = (metrics.TotalPerdasMes / metrics.FaturamentoMes) * 100;
            }

            Console.WriteLine($"[DashboardService] Métricas obtidas: Total={metrics.TotalComandas}, FatHoje=R${metrics.FaturamentoHoje:F2}, FatMes=R${metrics.FaturamentoMes:F2}, MesesHistorico={metrics.EvolucaoFaturamentoMensal.Count}");
            LoggerService.Debug($"[DashboardService] Métricas do dashboard obtidas: TotalComandas={metrics.TotalComandas}, FaturamentoHoje=R${metrics.FaturamentoHoje:F2}, FaturamentoMes=R${metrics.FaturamentoMes:F2}");

            return metrics;
        }

        /// <summary>
        /// Classe auxiliar para métricas básicas
        /// </summary>
        private class BasicMetricsResult
        {
            public int TotalComandas { get; set; }
            public int EntradasHoje { get; set; }
            public int ClientesAtendidosHoje { get; set; }
            public int ComandasEmUso { get; set; }
            public int TempoMedioPermanencia { get; set; }
        }

        /// <summary>
        /// Classe auxiliar para métricas financeiras
        /// </summary>
        private class FinancialMetricsResult
        {
            public decimal FaturamentoHoje { get; set; }
            public decimal FaturamentoMes { get; set; }
            public decimal TicketMedioHoje { get; set; }
            public decimal TicketMedioMes { get; set; }
            public decimal TotalHistoricoFaturado { get; set; }
        }

        /// <summary>
        /// Classe auxiliar para métricas de perdas
        /// </summary>
        private class LossMetricsResult
        {
            public decimal TotalPerdasHoje { get; set; }
            public decimal TotalPerdasMes { get; set; }
            public int QuantidadePerdasPendentes { get; set; }
        }

        /// <summary>
        /// Busca métricas operacionais básicas em uma única consulta SQL
        /// </summary>
        private async Task<BasicMetricsResult> GetBasicMetricsAsync(DateTime? clientesAtendidosData = null)
        {
            var result = new BasicMetricsResult();

            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Consulta que busca todas as métricas básicas de uma vez
                var hasCartaoFisicoTable = await TableExistsAsync(connection, "cartao_fisico");
                var hasCartaoAtivoColumn = hasCartaoFisicoTable && await ColumnExistsAsync(connection, "cartao_fisico", "ativo");
                var hasCartaoComandaIdColumn = hasCartaoFisicoTable && await ColumnExistsAsync(connection, "cartao_fisico", "comanda_id");

                // Quando existem cartoes fisicos, as metricas operacionais devem considerar
                // apenas cartoes em operacao. Assim, cartoes excluidos logicamente nao inflam
                // o total nem distorcem a taxa de ocupacao.
                var totalComandasSql = hasCartaoFisicoTable
                    ? $"SELECT COUNT(*) FROM cartao_fisico{(hasCartaoAtivoColumn ? " WHERE ativo = 1" : string.Empty)}"
                    : "SELECT COUNT(*) FROM comanda";

                var comandasEmUsoSql = hasCartaoFisicoTable && hasCartaoComandaIdColumn
                    ? $@"
                        SELECT COUNT(DISTINCT cu.comanda_id)
                        FROM comanda_uso cu
                        INNER JOIN cartao_fisico cf ON cf.comanda_id = cu.comanda_id
                        WHERE cu.data_entrada IS NOT NULL
                          AND cu.data_saida IS NULL
                          {(hasCartaoAtivoColumn ? "AND cf.ativo = 1" : string.Empty)}"
                    : @"
                        SELECT COUNT(*)
                        FROM comanda_uso
                        WHERE data_entrada IS NOT NULL
                          AND data_saida IS NULL";

                string sql = @"
                    SELECT 
                        (" + totalComandasSql + @") AS TotalComandas,
                        (SELECT COUNT(DISTINCT comanda_id) FROM comanda_evento 
                         WHERE acao = 'BLOQUEADA' AND CAST(data_evento AS DATE) = CAST(GETDATE() AS DATE)) AS EntradasHoje,
                        (SELECT COUNT(DISTINCT comanda_id) FROM comanda_evento 
                         WHERE acao = 'LIBERADA' AND CAST(data_evento AS DATE) = @ClientesAtendidosData) AS ClientesAtendidosHoje,
                        (" + comandasEmUsoSql + @") AS ComandasEmUso,
                        (SELECT ISNULL(AVG(DATEDIFF(MINUTE, data_entrada, data_saida)), 0) FROM comanda_uso 
                         WHERE data_saida IS NOT NULL AND CAST(data_saida AS DATE) = CAST(GETDATE() AS DATE)) AS TempoMedioPermanencia";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@ClientesAtendidosData", clientesAtendidosData ?? DateTime.Today);
                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    result.TotalComandas = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                    result.EntradasHoje = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                    result.ClientesAtendidosHoje = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                    result.ComandasEmUso = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                    result.TempoMedioPermanencia = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter métricas básicas: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter métricas básicas do dashboard");
            }

            return result;
        }

        /// <summary>
        /// Busca métricas financeiras em uma única consulta SQL
        /// </summary>
        private async Task<FinancialMetricsResult> GetFinancialMetricsAsync()
        {
            var result = new FinancialMetricsResult();

            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT 
                        (SELECT ISNULL(SUM(valor_total), 0) FROM comanda_uso 
                         WHERE data_saida IS NOT NULL AND CAST(data_saida AS DATE) = CAST(GETDATE() AS DATE)) AS FaturamentoHoje,
                        (SELECT ISNULL(SUM(valor_total), 0) FROM comanda_uso 
                         WHERE data_saida IS NOT NULL AND YEAR(data_saida) = YEAR(GETDATE()) AND MONTH(data_saida) = MONTH(GETDATE())) AS FaturamentoMes,
                        (SELECT ISNULL(SUM(valor_total), 0) FROM comanda_uso WHERE data_saida IS NOT NULL) AS TotalHistoricoFaturado,
                        (SELECT COUNT(*) FROM comanda_uso 
                         WHERE data_saida IS NOT NULL AND CAST(data_saida AS DATE) = CAST(GETDATE() AS DATE)) AS ClientesHoje,
                        (SELECT COUNT(*) FROM comanda_uso 
                         WHERE data_saida IS NOT NULL AND YEAR(data_saida) = YEAR(GETDATE()) AND MONTH(data_saida) = MONTH(GETDATE())) AS ClientesMes";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    result.FaturamentoHoje = reader.IsDBNull(0) ? 0 : reader.GetDecimal(0);
                    result.FaturamentoMes = reader.IsDBNull(1) ? 0 : reader.GetDecimal(1);
                    result.TotalHistoricoFaturado = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2);

                    var clientesHoje = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                    var clientesMes = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);

                    // Calcular ticket médio
                    result.TicketMedioHoje = clientesHoje > 0 ? result.FaturamentoHoje / clientesHoje : 0;
                    result.TicketMedioMes = clientesMes > 0 ? result.FaturamentoMes / clientesMes : 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter métricas financeiras: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter métricas financeiras do dashboard");
            }

            return result;
        }

        /// <summary>
        /// Busca métricas de perdas em uma única consulta SQL
        /// </summary>
        private async Task<LossMetricsResult> GetLossMetricsAsync()
        {
            var result = new LossMetricsResult();

            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT 
                        (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                         WHERE CAST(criado_em AS DATE) = CAST(GETDATE() AS DATE) AND status IN (2, 4)) AS PerdasHoje,
                        (SELECT ISNULL(SUM(valor), 0) FROM registro_perda 
                         WHERE YEAR(criado_em) = YEAR(GETDATE()) AND MONTH(criado_em) = MONTH(GETDATE()) AND status IN (2, 4)) AS PerdasMes,
                        (SELECT COUNT(*) FROM registro_perda WHERE status = 1) AS PerdasPendentes";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    result.TotalPerdasHoje = reader.IsDBNull(0) ? 0 : reader.GetDecimal(0);
                    result.TotalPerdasMes = reader.IsDBNull(1) ? 0 : reader.GetDecimal(1);
                    result.QuantidadePerdasPendentes = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter métricas de perdas: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter métricas de perdas do dashboard");
            }

            return result;
        }

        /// <summary>
        /// 1. Total de Comandas - Quantidade total cadastrada não sistema
        /// </summary>
        private async Task<int> GetTotalComandasAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = "SELECT COUNT(*) FROM comanda";

                using var command = new SqlCommand(sql, connection);
                var total = (int)await command.ExecuteScalarAsync();

                return total;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter total de comandas: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter total de comandas");
                return 0;
            }
        }

        /// <summary>
        /// 2. Entradas Hoje - Quantidade de comandas bloqueadas não dia atual
        /// </summary>
        private async Task<int> GetEntradasHojeAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT COUNT(DISTINCT comanda_id) 
                    FROM comanda_evento
                    WHERE acao = 'BLOQUEADA'
                    AND CAST(data_evento AS DATE) = CAST(GETDATE() AS DATE)";

                using var command = new SqlCommand(sql, connection);
                var entradas = (int)await command.ExecuteScalarAsync();

                return entradas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter entradas hoje: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter entradas hoje");
                return 0;
            }
        }

        /// <summary>
        /// 3. Clientes Atendidos Hoje - Quantidade de comandas liberadas não dia atual
        /// </summary>
        private async Task<int> GetClientesAtendidosHojeAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT COUNT(DISTINCT comanda_id) 
                    FROM comanda_evento
                    WHERE acao = 'LIBERADA'
                    AND CAST(data_evento AS DATE) = CAST(GETDATE() AS DATE)";

                using var command = new SqlCommand(sql, connection);
                var atendidos = (int)await command.ExecuteScalarAsync();

                return atendidos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter clientes atendidos hoje: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter clientes atendidos hoje");
                return 0;
            }
        }

        /// <summary>
        /// 4. Comandas em Uso (Tempo Real) - Comandas com data_entrada NOT NULL e data_saida NULL
        /// </summary>
        private async Task<int> GetComandasEmUsoAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT COUNT(*) 
                    FROM comanda_uso
                    WHERE data_entrada IS NOT NULL
                    AND data_saida IS NULL";

                using var command = new SqlCommand(sql, connection);
                var emUso = (int)await command.ExecuteScalarAsync();

                return emUso;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter comandas em uso: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter comandas em uso");
                return 0;
            }
        }

        /// <summary>
        /// 5. Tempo Médio de Permanência - Média entre data_entrada e data_saida das comandas finalizadas hoje
        /// </summary>
        private async Task<int> GetTempoMedioPermanenciaAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT AVG(DATEDIFF(MINUTE, data_entrada, data_saida))
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND CAST(data_saida AS DATE) = CAST(GETDATE() AS DATE)";

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                // Se não houver dados, retorna 0
                if (result == DBNull.Value || result == null)
                {
                    return 0;
                }

                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter tempo médio de permanência: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter tempo médio de permanência");
                return 0;
            }
        }

        /// <summary>
        /// 6. Faturamento Hoje - Soma dos valores das comandas finalizadas não dia atual
        /// Query: SUM(valor_total) WHERE data_saida é hoje
        /// Lógica: Soma todos os valores de consumo das comandas que foram liberadas (saíram) hoje
        /// </summary>
        private async Task<decimal> GetFaturamentoHojeAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que soma valor_total de todas as comandas que saíram hoje (data_saida não dia atual)
                // Isso representa o faturamento do dia, pois só conta comandas finalizadas (cliente pagou e saiu)
                string sql = @"
                    SELECT ISNULL(SUM(valor_total), 0)
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND CAST(data_saida AS DATE) = CAST(GETDATE() AS DATE)";

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                // Se não houver dados, retorna 0
                if (result == DBNull.Value || result == null)
                {
                    return 0;
                }

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter faturamento hoje: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter faturamento hoje");
                return 0;
            }
        }

        /// <summary>
        /// 7. Faturamento do Mês - Soma dos valores das comandas finalizadas não mês atual
        /// Query: SUM(valor_total) WHERE MONTH(data_saida) = mês atual AND YEAR(data_saida) = ano atual
        /// Lógica: Soma todos os valores de consumo das comandas finalizadas não mês corrente
        /// </summary>
        private async Task<decimal> GetFaturamentoMesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que soma valor_total de todas as comandas finalizadas não mês atual
                // MONTH(data_saida) = MONTH(GETDATE()) -> mês atual
                // YEAR(data_saida) = YEAR(GETDATE()) -> ano atual (evita pegar dados de anos anteriores)
                string sql = @"
                    SELECT ISNULL(SUM(valor_total), 0)
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND MONTH(data_saida) = MONTH(GETDATE())
                    AND YEAR(data_saida) = YEAR(GETDATE())";

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                // Se não houver dados, retorna 0
                if (result == DBNull.Value || result == null)
                {
                    return 0;
                }

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter faturamento do mês: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter faturamento do mês");
                return 0;
            }
        }

        /// <summary>
        /// 8. Ticket Médio Hoje - Média de valor_total das comandas finalizadas não dia atual
        /// Query: AVG(valor_total) WHERE data_saida é hoje
        /// Lógica: Calcula o valor médio gasto por cliente que finalizou a comanda hoje
        /// </summary>
        private async Task<decimal> GetTicketMedioHojeAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que calcula a média de valor_total das comandas finalizadas hoje
                // AVG retorna NULL se não houver registros, por isso usamos ISNULL
                string sql = @"
                    SELECT ISNULL(AVG(valor_total), 0)
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND CAST(data_saida AS DATE) = CAST(GETDATE() AS DATE)";

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                // Se não houver dados, retorna 0
                if (result == DBNull.Value || result == null)
                {
                    return 0;
                }

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter ticket médio hoje: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter ticket médio hoje");
                return 0;
            }
        }

        /// <summary>
        /// 9. Ticket Médio do Mês - Média de valor_total das comandas finalizadas não mês atual
        /// Query: AVG(valor_total) WHERE MONTH(data_saida) = mês atual AND YEAR(data_saida) = ano atual
        /// Lógica: Calcula o valor médio gasto por cliente não mês corrente
        /// </summary>
        private async Task<decimal> GetTicketMedioMesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que calcula a média de valor_total das comandas finalizadas não mês atual
                // MONTH(data_saida) = MONTH(GETDATE()) -> mês atual
                // YEAR(data_saida) = YEAR(GETDATE()) -> ano atual (evita pegar dados de anos anteriores)
                string sql = @"
                    SELECT ISNULL(AVG(valor_total), 0)
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND MONTH(data_saida) = MONTH(GETDATE())
                    AND YEAR(data_saida) = YEAR(GETDATE())";

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                // Se não houver dados, retorna 0
                if (result == DBNull.Value || result == null)
                {
                    return 0;
                }

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter ticket médio do mês: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter ticket médio do mês");
                return 0;
            }
        }

        /// <summary>
        /// 10. Total Histórico Faturado - Soma de todos os valores das comandas finalizadas desde o início
        /// Query: SUM(valor_total) WHERE data_saida IS NOT NULL
        /// Lógica: Soma acumulada de todo o faturamento do sistema (todas as comandas já finalizadas)
        /// </summary>
        private async Task<decimal> GetTotalHistoricoFaturadoAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que soma valor_total de TODAS as comandas finalizadas (desde o início do sistema)
                // Não filtra por data, apenas por data_saida IS NOT NULL (comanda foi finalizada)
                string sql = @"
                    SELECT ISNULL(SUM(valor_total), 0)
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL";

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                // Se não houver dados, retorna 0
                if (result == DBNull.Value || result == null)
                {
                    return 0;
                }

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter total histórico faturado: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter total histórico faturado");
                return 0;
            }
        }

        // ===== MÉTRICAS DE PERDAS E CANCELAMENTOS =====

        /// <summary>
        /// Total de perdas do dia (aprovadas e processadas)
        /// </summary>
        private async Task<decimal> GetTotalPerdasHojeAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT ISNULL(SUM(valor), 0)
                    FROM registro_perda
                    WHERE CAST(criado_em AS DATE) = CAST(GETDATE() AS DATE)
                      AND status IN (2, 4)"; // Aprovado ou Processado

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                if (result == DBNull.Value || result == null)
                    return 0;

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter perdas hoje: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter perdas hoje");
                return 0;
            }
        }

        /// <summary>
        /// Total de perdas do mês (aprovadas e processadas)
        /// </summary>
        private async Task<decimal> GetTotalPerdasMesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT ISNULL(SUM(valor), 0)
                    FROM registro_perda
                    WHERE YEAR(criado_em) = YEAR(GETDATE())
                      AND MONTH(criado_em) = MONTH(GETDATE())
                      AND status IN (2, 4)"; // Aprovado ou Processado

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                if (result == DBNull.Value || result == null)
                    return 0;

                return Convert.ToDecimal(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter perdas do mês: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter perdas do mês");
                return 0;
            }
        }

        /// <summary>
        /// Quantidade de perdas pendentes de aprovação
        /// </summary>
        private async Task<int> GetQuantidadePerdasPendentesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = "SELECT COUNT(*) FROM registro_perda WHERE status = 1"; // Pendente

                using var command = new SqlCommand(sql, connection);
                var result = await command.ExecuteScalarAsync();

                if (result == DBNull.Value || result == null)
                    return 0;

                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter perdas pendentes: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter perdas pendentes");
                return 0;
            }
        }

        /// <summary>
        /// 11. Entradas por Dia da Semana (Semana Atual)
        /// </summary>
        private async Task<List<DayData>> GetEntradasPorDiaSemanaAsync(DateTime? inicioSemana = null, DateTime? fimSemana = null)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var dados = new List<DayData>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                var offsetSegunda = ((int)DateTime.Today.DayOfWeek + 6) % 7;
                var inicio = inicioSemana ?? DateTime.Today.AddDays(-offsetSegunda);
                var fimExclusivo = (fimSemana ?? inicio.AddDays(6)).Date.AddDays(1);

                string sql = @"
                    SELECT 
                        DATEPART(WEEKDAY, data_evento) as DiaSemana,
                        COUNT(DISTINCT comanda_id) as Quantidade
                    FROM comanda_evento
                    WHERE acao = 'BLOQUEADA'
                    AND data_evento >= @InicioSemana
                    AND data_evento < @FimSemana
                    GROUP BY DATEPART(WEEKDAY, data_evento)
                    ORDER BY DATEPART(WEEKDAY, data_evento)";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@InicioSemana", inicio.Date);
                command.Parameters.AddWithValue("@FimSemana", fimExclusivo);
                using var reader = await command.ExecuteReaderAsync();

                // Criar array com todos os dias da semana (inicialmente com 0)
                var diasSemana = new Dictionary<int, string>
                {
                    { 1, "Dom" }, { 2, "Seg" }, { 3, "Ter" }, 
                    { 4, "Qua" }, { 5, "Qui" }, { 6, "Sex" }, { 7, "Sáb" }
                };

                var quantidades = new Dictionary<int, int>();
                foreach (var dia in diasSemana.Keys)
                {
                    quantidades[dia] = 0;
                }

                // Preencher com dados do banco
                while (await reader.ReadAsync())
                {
                    int diaSemana = reader.GetInt32(0);
                    int quantidade = reader.GetInt32(1);
                    quantidades[diaSemana] = quantidade;
                }

                // Criar lista ordenada (Seg, Ter, Qua, Qui, Sex, Sáb, Dom)
                int[] ordem = { 2, 3, 4, 5, 6, 7, 1 }; // Segunda a Domingo
                foreach (var dia in ordem)
                {
                    dados.Add(new DayData
                    {
                        Day = diasSemana[dia],
                        Value = quantidades[dia]
                    });
                }

                return dados;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter entradas por dia da semana: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter entradas por dia da semana");
                return new List<DayData>();
            }
        }

        /// <summary>
        /// 9. Clientes Atendidos por Mês (Ano Atual)
        /// </summary>
        private async Task<List<MonthData>> GetClientesAtendidosPorMesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var dados = new List<MonthData>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT 
                        MONTH(data_evento) as Mes,
                        COUNT(DISTINCT comanda_id) as Quantidade
                    FROM comanda_evento
                    WHERE acao = 'LIBERADA'
                    AND YEAR(data_evento) = YEAR(GETDATE())
                    GROUP BY MONTH(data_evento)
                    ORDER BY MONTH(data_evento)";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                // Nomes dos meses
                var meses = new Dictionary<int, string>
                {
                    { 1, "Jan" }, { 2, "Fev" }, { 3, "Mar" }, { 4, "Abr" },
                    { 5, "Mai" }, { 6, "Jun" }, { 7, "Jul" }, { 8, "Ago" },
                    { 9, "Set" }, { 10, "Out" }, { 11, "Nov" }, { 12, "Dez" }
                };

                var quantidades = new Dictionary<int, int>();
                foreach (var mes in meses.Keys)
                {
                    quantidades[mes] = 0;
                }

                // Preencher com dados do banco
                while (await reader.ReadAsync())
                {
                    int mes = reader.GetInt32(0);
                    int quantidade = reader.GetInt32(1);
                    quantidades[mes] = quantidade;
                }

                // Criar lista com todos os meses
                for (int i = 1; i <= 12; i++)
                {
                    dados.Add(new MonthData
                    {
                        Month = meses[i],
                        Value = quantidades[i]
                    });
                }

                return dados;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter clientes atendidos por mês: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter clientes atendidos por mês");
                return new List<MonthData>();
            }
        }

        /// <summary>
        /// 10. Pico de Horário - Entradas por Hora do Dia
        /// </summary>
        private async Task<List<HourData>> GetPicoHorarioAsync(DateTime? dataFiltro = null)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var dados = new List<HourData>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = dataFiltro.HasValue ? @"
                    SELECT
                        DATEPART(HOUR, data_evento) as Hora,
                        COUNT(DISTINCT comanda_id) as Quantidade
                    FROM comanda_evento
                    WHERE acao = 'BLOQUEADA'
                    AND CAST(data_evento AS DATE) = @DataFiltro
                    GROUP BY DATEPART(HOUR, data_evento)
                    ORDER BY DATEPART(HOUR, data_evento)" : @"
                    SELECT 
                        DATEPART(HOUR, data_evento) as Hora,
                        COUNT(DISTINCT comanda_id) as Quantidade
                    FROM comanda_evento
                    WHERE acao = 'BLOQUEADA'
                    AND CAST(data_evento AS DATE) >= CAST(DATEADD(DAY, -7, GETDATE()) AS DATE)
                    GROUP BY DATEPART(HOUR, data_evento)
                    ORDER BY DATEPART(HOUR, data_evento)";

                using var command = new SqlCommand(sql, connection);
                if (dataFiltro.HasValue)
                {
                    command.Parameters.AddWithValue("@DataFiltro", dataFiltro.Value.Date);
                }
                using var reader = await command.ExecuteReaderAsync();

                var quantidades = new Dictionary<int, int>();
                for (int h = 0; h < 24; h++)
                {
                    quantidades[h] = 0;
                }

                // Preencher com dados do banco
                while (await reader.ReadAsync())
                {
                    int hora = reader.GetInt32(0);
                    int quantidade = reader.GetInt32(1);
                    quantidades[hora] = quantidade;
                }

                // Criar lista com todas as horas (apenas horas com movimento)
                for (int h = 0; h < 24; h++)
                {
                    dados.Add(new HourData
                    {
                        Hour = $"{h:D2}h",
                        Value = quantidades[h]
                    });
                }

                return dados;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter pico de horário: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter pico de horário");
                return new List<HourData>();
            }
        }

        /// <summary>
        /// 11. Faturamento Diário do Mês Atual - Faturamento agrupado por dia do mês
        /// Query: SUM(valor_total) GROUP BY DAY(data_saida) WHERE mês/ano atual
        /// Lógica: Retorna o faturamento de cada dia do mês atual para exibição em gráfico
        /// </summary>
        private async Task<List<DailyRevenueData>> GetFaturamentoDiarioMesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var dados = new List<DailyRevenueData>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que agrupa o faturamento por dia do mês atual
                // DAY(data_saida) retorna o dia do mês (1-31)
                // Filtra pelo mês e ano atual
                string sql = @"
                    SELECT 
                        DAY(data_saida) as Dia,
                        ISNULL(SUM(valor_total), 0) as Valor
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND MONTH(data_saida) = MONTH(GETDATE())
                    AND YEAR(data_saida) = YEAR(GETDATE())
                    GROUP BY DAY(data_saida)
                    ORDER BY DAY(data_saida)";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                // Obter quantidade de dias não mês atual
                int diasNoMes = DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month);
                
                // Inicializar todos os dias com 0
                var valoresPorDia = new Dictionary<int, decimal>();
                for (int d = 1; d <= diasNoMes; d++)
                {
                    valoresPorDia[d] = 0;
                }

                // Preencher com dados do banco
                while (await reader.ReadAsync())
                {
                    int dia = reader.GetInt32(0);
                    decimal valor = reader.GetDecimal(1);
                    valoresPorDia[dia] = valor;
                }

                // Criar lista com todos os dias do mês
                for (int d = 1; d <= diasNoMes; d++)
                {
                    dados.Add(new DailyRevenueData
                    {
                        Day = d.ToString("D2"),  // "01", "02", ..., "31"
                        Value = valoresPorDia[d]
                    });
                }

                return dados;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter faturamento diário do mês: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter faturamento diário do mês");
                return new List<DailyRevenueData>();
            }
        }

        /// <summary>
        /// 12. Evolução Mensal do Faturamento - Faturamento dos úúltimos 12 meses
        /// Query: SUM(valor_total) GROUP BY MONTH, YEAR dos úúltimos 12 meses
        /// Lógica: Retorna o faturamento de cada mês para mostrar tendência de crescimento/queda
        /// </summary>
        private async Task<List<MonthlyRevenueData>> GetEvolucaoFaturamentoMensalAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var dados = new List<MonthlyRevenueData>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que agrupa o faturamento por mês/ano dos úúltimos 12 meses
                // Ordena cronologicamente para mostrar evolução
                string sql = @"
                    SELECT 
                        MONTH(data_saida) as Mes,
                        YEAR(data_saida) as Ano,
                        ISNULL(SUM(valor_total), 0) as Valor
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND data_saida >= DATEADD(MONTH, -11, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
                    GROUP BY YEAR(data_saida), MONTH(data_saida)
                    ORDER BY YEAR(data_saida), MONTH(data_saida)";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                // Nomes abreviados dos meses
                var mesesNomes = new Dictionary<int, string>
                {
                    { 1, "Jan" }, { 2, "Fev" }, { 3, "Mar" }, { 4, "Abr" },
                    { 5, "Mai" }, { 6, "Jun" }, { 7, "Jul" }, { 8, "Ago" },
                    { 9, "Set" }, { 10, "Out" }, { 11, "Nov" }, { 12, "Dez" }
                };

                // Criar lista dos úúltimos 12 meses (inicializar com 0)
                var valoresPorMesAno = new Dictionary<(int, int), decimal>();
                var dataAtual = DateTime.Now;
                
                for (int i = 11; i >= 0; i--)
                {
                    var data = dataAtual.AddMonths(-i);
                    valoresPorMesAno[(data.Month, data.Year)] = 0;
                }

                // Preencher com dados do banco
                while (await reader.ReadAsync())
                {
                    int mes = reader.GetInt32(0);
                    int ano = reader.GetInt32(1);
                    decimal valor = reader.GetDecimal(2);
                    
                    if (valoresPorMesAno.ContainsKey((mes, ano)))
                    {
                        valoresPorMesAno[(mes, ano)] = valor;
                    }
                }

                // Criar lista ordenada cronologicamente
                for (int i = 11; i >= 0; i--)
                {
                    var data = dataAtual.AddMonths(-i);
                    var chave = (data.Month, data.Year);
                    var valor = valoresPorMesAno.ContainsKey(chave) ? valoresPorMesAno[chave] : 0;
                    
                    dados.Add(new MonthlyRevenueData
                    {
                        Label = $"{mesesNomes[data.Month]}/{data.Year.ToString().Substring(2)}",  // "Jan/24"
                        Value = valor,
                        Month = data.Month,
                        Year = data.Year
                    });
                }

                return dados;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter evolução mensal do faturamento: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter evolução mensal do faturamento");
                return new List<MonthlyRevenueData>();
            }
        }

        /// <summary>
        /// 13. Ticket Médio por Mês - Média de valor_total por mês (úúltimos 12 meses)
        /// Query: AVG(valor_total) GROUP BY MONTH, YEAR dos úúltimos 12 meses
        /// Lógica: Retorna a média de valor gasto por cliente em cada mês
        /// </summary>
        private async Task<List<MonthlyRevenueData>> GetTicketMedioPorMesAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var dados = new List<MonthlyRevenueData>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Query que calcula a média de valor_total por mês/ano dos úúltimos 12 meses
                // AVG calcula o ticket médio de cada mês
                string sql = @"
                    SELECT 
                        MONTH(data_saida) as Mes,
                        YEAR(data_saida) as Ano,
                        ISNULL(AVG(valor_total), 0) as Valor
                    FROM comanda_uso
                    WHERE data_saida IS NOT NULL
                    AND data_saida >= DATEADD(MONTH, -11, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
                    GROUP BY YEAR(data_saida), MONTH(data_saida)
                    ORDER BY YEAR(data_saida), MONTH(data_saida)";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                // Nomes abreviados dos meses
                var mesesNomes = new Dictionary<int, string>
                {
                    { 1, "Jan" }, { 2, "Fev" }, { 3, "Mar" }, { 4, "Abr" },
                    { 5, "Mai" }, { 6, "Jun" }, { 7, "Jul" }, { 8, "Ago" },
                    { 9, "Set" }, { 10, "Out" }, { 11, "Nov" }, { 12, "Dez" }
                };

                // Criar lista dos úúltimos 12 meses (inicializar com 0)
                var valoresPorMesAno = new Dictionary<(int, int), decimal>();
                var dataAtual = DateTime.Now;
                
                for (int i = 11; i >= 0; i--)
                {
                    var data = dataAtual.AddMonths(-i);
                    valoresPorMesAno[(data.Month, data.Year)] = 0;
                }

                // Preencher com dados do banco
                while (await reader.ReadAsync())
                {
                    int mes = reader.GetInt32(0);
                    int ano = reader.GetInt32(1);
                    decimal valor = reader.GetDecimal(2);
                    
                    if (valoresPorMesAno.ContainsKey((mes, ano)))
                    {
                        valoresPorMesAno[(mes, ano)] = valor;
                    }
                }

                // Criar lista ordenada cronologicamente
                for (int i = 11; i >= 0; i--)
                {
                    var data = dataAtual.AddMonths(-i);
                    var chave = (data.Month, data.Year);
                    var valor = valoresPorMesAno.ContainsKey(chave) ? valoresPorMesAno[chave] : 0;
                    
                    dados.Add(new MonthlyRevenueData
                    {
                        Label = $"{mesesNomes[data.Month]}/{data.Year.ToString().Substring(2)}",  // "Jan/24"
                        Value = valor,
                        Month = data.Month,
                        Year = data.Year
                    });
                }

                return dados;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter ticket médio por mês: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter ticket médio por mês");
                return new List<MonthlyRevenueData>();
            }
        }

        private static async Task<bool> TableExistsAsync(SqlConnection connection, string tableName)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM INFORMATION_SCHEMA.TABLES
                WHERE TABLE_NAME = @tableName";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@tableName", tableName);
            return (int)await command.ExecuteScalarAsync() > 0;
        }

        private static async Task<bool> ColumnExistsAsync(SqlConnection connection, string tableName, string columnName)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = @tableName
                  AND COLUMN_NAME = @columnName";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@tableName", tableName);
            command.Parameters.AddWithValue("@columnName", columnName);
            return (int)await command.ExecuteScalarAsync() > 0;
        }

        /// <summary>
        /// Heatmap de uso das comandas por dia da semana e hora.
        /// Usa comanda_uso.data_entrada/data_saida e conta simultaneidade por janela horaria.
        /// </summary>
        public async Task<List<HeatmapUsoData>> GetHeatmapUsoAsync(DateTime? dataInicio = null, DateTime? dataFim = null)
        {
            var inicioPeriodo = dataInicio?.Date ?? GetInicioSemanaAtual();
            var fimPeriodo = dataFim?.Date.AddDays(1) ?? inicioPeriodo.AddDays(7);

            if (fimPeriodo <= inicioPeriodo)
            {
                fimPeriodo = inicioPeriodo.AddDays(1);
            }

            var valores = new Dictionary<(int Dia, int Hora), int>();
            for (var dia = 0; dia < 7; dia++)
            {
                for (var hora = 0; hora < 24; hora++)
                {
                    valores[(dia, hora)] = 0;
                }
            }

            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT data_entrada, data_saida
                    FROM comanda_uso
                    WHERE data_entrada IS NOT NULL
                    AND data_entrada < @FimPeriodo
                    AND ISNULL(data_saida, GETDATE()) > @InicioPeriodo";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@InicioPeriodo", inicioPeriodo);
                command.Parameters.AddWithValue("@FimPeriodo", fimPeriodo);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var entrada = reader.GetDateTime(0);
                    var saida = reader.IsDBNull(1) ? DateTime.Now : reader.GetDateTime(1);

                    // A janela eh pequena (semana x 24h), entao a varredura por bucket
                    // fica simples e evita consultas complexas ou tabelas auxiliares.
                    for (var bucket = inicioPeriodo; bucket < fimPeriodo; bucket = bucket.AddHours(1))
                    {
                        var bucketFim = bucket.AddHours(1);
                        var sobrepoeHorario = entrada < bucketFim && saida > bucket;

                        if (!sobrepoeHorario)
                        {
                            continue;
                        }

                        var diaIndex = GetDiaSemanaIndex(bucket);
                        valores[(diaIndex, bucket.Hour)]++;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DashboardService] Erro ao obter heatmap de uso: {ex.Message}");
                LoggerService.Error(ex, "[DashboardService] Erro ao obter heatmap de uso");
            }

            return BuildHeatmapResult(valores);
        }

        private static DateTime GetInicioSemanaAtual()
        {
            var hoje = DateTime.Today;
            var diasDesdeSegunda = ((int)hoje.DayOfWeek + 6) % 7;
            return hoje.AddDays(-diasDesdeSegunda);
        }

        private static int GetDiaSemanaIndex(DateTime data)
        {
            return ((int)data.DayOfWeek + 6) % 7;
        }

        private static List<HeatmapUsoData> BuildHeatmapResult(Dictionary<(int Dia, int Hora), int> valores)
        {
            var dias = new[] { "Seg", "Ter", "Qua", "Qui", "Sex", "Sab", "Dom" };
            var resultado = new List<HeatmapUsoData>();

            for (var dia = 0; dia < dias.Length; dia++)
            {
                for (var hora = 0; hora < 24; hora++)
                {
                    resultado.Add(new HeatmapUsoData
                    {
                        DiaSemana = dias[dia],
                        Hora = hora,
                        Valor = valores.TryGetValue((dia, hora), out var valor) ? valor : 0
                    });
                }
            }

            return resultado;
        }
    }

    /// <summary>
    /// Model de métricas do dashboard
    /// </summary>
    public class DashboardMetrics
    {
        // ===== MÉTRICAS OPERACIONAIS (Uso de Comandas) =====
        public int TotalComandas { get; set; }
        public int EntradasHoje { get; set; }
        public int ClientesAtendidosHoje { get; set; }
        public int ComandasEmUso { get; set; }
        public int TempoMedioPermanencia { get; set; } // em minutos
        
        // ===== MÉTRICAS FINANCEIRAS =====
        public decimal FaturamentoHoje { get; set; }
        public decimal FaturamentoMes { get; set; }
        public decimal TicketMedioHoje { get; set; }  // Média de valor por cliente hoje
        public decimal TicketMedioMes { get; set; }   // Média de valor por cliente não mês
        public decimal TotalHistoricoFaturado { get; set; }  // Total acumulado desde o início
        public string MesAtual { get; set; } = string.Empty;  // Nome do mês atual para exibição
        
        // ===== MÉTRICAS DE PERDAS E CANCELAMENTOS =====
        public decimal TotalPerdasHoje { get; set; }
        public decimal TotalPerdasMes { get; set; }
        public decimal PercentualPerdasFaturamento { get; set; }
        public int QuantidadePerdasPendentes { get; set; }
        
        // Dados para gráficos
        public List<DayData> EntradasPorDiaSemana { get; set; } = new List<DayData>();
        public List<MonthData> ClientesAtendidosPorMes { get; set; } = new List<MonthData>();
        public List<HourData> PicoHorario { get; set; } = new List<HourData>();
        public List<DailyRevenueData> FaturamentoDiarioMes { get; set; } = new List<DailyRevenueData>();
        public List<MonthlyRevenueData> EvolucaoFaturamentoMensal { get; set; } = new List<MonthlyRevenueData>();
        public List<MonthlyRevenueData> TicketMedioPorMes { get; set; } = new List<MonthlyRevenueData>();
    }

    /// <summary>
    /// Dados por dia da semana
    /// </summary>
    public class DayData
    {
        public string Day { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    /// <summary>
    /// Dados por mês
    /// </summary>
    public class MonthData
    {
        public string Month { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    /// <summary>
    /// Dados por hora
    /// </summary>
    public class HourData
    {
        public string Hour { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    /// <summary>
    /// Dados do heatmap de uso das comandas.
    /// </summary>
    public class HeatmapUsoData
    {
        public string DiaSemana { get; set; } = string.Empty;
        public int Hora { get; set; }
        public int Valor { get; set; }
    }

    /// <summary>
    /// Dados de faturamento diario (para grafico)
    /// </summary>
    public class DailyRevenueData
    {
        public string Day { get; set; } = string.Empty;  // Ex: "01", "02", "15"
        public decimal Value { get; set; }  // Valor faturado não dia
    }

    /// <summary>
    /// Dados de faturamento mensal para evolução (úúltimos 12 meses)
    /// </summary>
    public class MonthlyRevenueData
    {
        public string Label { get; set; } = string.Empty;  // Ex: "Jan/24", "Fev/24"
        public decimal Value { get; set; }  // Valor faturado não mês
        public int Month { get; set; }  // Mês (1-12)
        public int Year { get; set; }   // Ano
    }
}

