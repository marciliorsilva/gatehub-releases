using System.Data.SqlClient;
using System.Timers;
using comandasXml.Models;
using comandasXml.Services.Base;
using comandasXml.Services.Exceptions;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço de monitoramento de comandas em tempo real.
    /// Identifica situaes que requerem ateno e gera alertas.
    /// Executa em background com impacto mínimo na performance.
    /// </summary>
    public class ComandaMonitoramentoService : BaseService, IDisposable
    {
        private readonly System.Timers.Timer _timer;
        private readonly List<AlertaComanda> _alertasAtivos;
        private readonly object _lockAlertas = new();
        private ConfiguracaoMonitoramento _configuracao;
        private DateTime _uúltimaVerificacao;
        private bool _emExecucao;
        private bool? _qrCodeMonitoringDisponivel;
        private int _falhasConectividadeConsecutivas;
        private bool _emEstadoDegradado;
        private int _errosRedeNoCicloAtual;
        private const int MaxFalhasAntesDegradar = 3;

        /// <summary>
        /// Evento disparado quando um novo alerta  gerado
        /// </summary>
        public event EventHandler<AlertaComanda>? NovoAlerta;

        /// <summary>
        /// Evento disparado quando um alerta  resolvido
        /// </summary>
        public event EventHandler<AlertaComanda>? AlertaResolvido;

        /// <summary>
        /// Evento disparado ao concluir uma verificação
        /// </summary>
        public event EventHandler<EstatisticasMonitoramento>? VerificacaoConcluida;

        public ComandaMonitoramentoService()
        {
            _alertasAtivos = new List<AlertaComanda>();
            _configuracao = new ConfiguracaoMonitoramento();
            _uúltimaVerificacao = DateTime.MinValue;
            _emExecucao = false;

            // Configurar timer (no inicia automaticamente)
            _timer = new System.Timers.Timer();
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
        }

        /// <summary>
        /// Inicia o monitoramento com a configuração especificada
        /// </summary>
        public void Iniciar(ConfiguracaoMonitoramento? configuracao = null)
        {
            LoggerService.Info("[ComandaMonitoramentoService] Iniciando serviço de monitoramento");
            if (configuracao != null)
            {
                _configuracao = configuracao;
            }

            if (!_configuracao.Ativo)
            {
                LoggerService.Warning("[ComandaMonitoramentoService] Monitoramento desativado na configuração");
                LogInfo("Monitoramento desativado na configuração");
                return;
            }

            _timer.Interval = _configuracao.IntervaloVerificacaoSegundos * 1000;
            _timer.Start();

            LogSuccess($"Monitoramento iniciado (intervalo: {_configuracao.IntervaloVerificacaoSegundos}s)");

            // Executar primeira verificação imediatamente
            Task.Run(ExecutarVerificacaoAsync);
        }

        /// <summary>
        /// Para o monitoramento
        /// </summary>
        public void Parar()
        {
            LoggerService.Info("[ComandaMonitoramentoService] Parando serviço de monitoramento");
            _timer.Stop();
            LogInfo("Monitoramento parado");
        }

        /// <summary>
        /// Atualiza a configuração em tempo de execução
        /// </summary>
        public void AtualizarConfiguracao(ConfiguracaoMonitoramento configuracao)
        {
            _configuracao = configuracao;
            _timer.Interval = _configuracao.IntervaloVerificacaoSegundos * 1000;

            if (!_configuracao.Ativo && _timer.Enabled)
            {
                Parar();
            }
            else if (_configuracao.Ativo && !_timer.Enabled)
            {
                Iniciar();
            }

            LogInfo("Configuração de monitoramento atualizada");
        }

        /// <summary>
        /// Obtém todos os alertas ativos
        /// </summary>
        public List<AlertaComanda> ObterAlertasAtivos()
        {
            lock (_lockAlertas)
            {
                return _alertasAtivos
                    .Where(a => !a.Resolvido)
                    .OrderByDescending(a => a.Severidade)
                    .ThenByDescending(a => a.CriadoEm)
                    .ToList();
            }
        }

        /// <summary>
        /// Obtém estatsticas do monitoramento
        /// </summary>
        public EstatisticasMonitoramento ObterEstatisticas()
        {
            lock (_lockAlertas)
            {
                return new EstatisticasMonitoramento
                {
                    TotalAlertas = _alertasAtivos.Count,
                    AlertasAtivos = _alertasAtivos.Count(a => !a.Resolvido),
                    AlertasCriticos = _alertasAtivos.Count(a => !a.Resolvido && a.Severidade == SeveridadeAlerta.Critico),
                    UúltimaVerificacao = _uúltimaVerificacao
                };
            }
        }

        /// <summary>
        /// Marca um alerta como visualizado
        /// </summary>
        public bool MarcarComoVisualizado(string alertaId)
        {
            lock (_lockAlertas)
            {
                var alerta = _alertasAtivos.FirstOrDefault(a => a.Id == alertaId);
                if (alerta != null)
                {
                    alerta.Visualizado = true;
                    return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Marca um alerta como resolvido
        /// </summary>
        public bool MarcarComoResolvido(string alertaId)
        {
            lock (_lockAlertas)
            {
                var alerta = _alertasAtivos.FirstOrDefault(a => a.Id == alertaId);
                if (alerta != null)
                {
                    alerta.Resolvido = true;
                    alerta.ResolvidoEm = DateTime.UtcNow;
                    AlertaResolvido?.Invoke(this, alerta);
                    return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Fora uma verificação imediata
        /// </summary>
        public async Task<EstatisticasMonitoramento> ForcarVerificacaoAsync()
        {
            await ExecutarVerificacaoAsync();
            return ObterEstatisticas();
        }

        private async void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            await ExecutarVerificacaoAsync();
        }

        /// <summary>
        /// Executa a verificação de todas as condies de alerta
        /// </summary>
        private async Task ExecutarVerificacaoAsync()
        {
            // Evitar execues simultneas
            if (_emExecucao) return;

            // Banco ainda não configurado (instalação nova / antes do setup) — aguarda próximo ciclo
            try { DatabaseConnectionManager.Instance.GetConnectionString(); }
            catch (DatabaseNotConfiguredException) { return; }

            try
            {
                _emExecucao = true;
                _errosRedeNoCicloAtual = 0;
                LogInfo("Iniciando verificação de monitoramento...");

                // Executar verificações em paralelo para melhor performance
                var tarefas = new List<Task>
                {
                    VerificarComandasAbertasMuitoTempoAsync(),
                    VerificarMesasSemPedidoAsync(),
                    VerificarComandasValorAltoAsync(),
                    VerificarQrCodesExpirandoAsync(),
                    VerificarAltaOcupacaoAsync()
                };

                await Task.WhenAll(tarefas);

                // Tratar falhas de rede coletadas pelas tasks paralelas
                if (_errosRedeNoCicloAtual > 0)
                {
                    _falhasConectividadeConsecutivas++;
                    if (!_emEstadoDegradado)
                    {
                        if (_falhasConectividadeConsecutivas >= MaxFalhasAntesDegradar)
                        {
                            _emEstadoDegradado = true;
                            LogError($"SQL Server inacessível após {_falhasConectividadeConsecutivas} ciclos consecutivos com falha — erros de rede suprimidos até reconexão");
                        }
                        else
                        {
                            LogWarning($"Falha de conectividade com SQL Server (ciclo {_falhasConectividadeConsecutivas}/{MaxFalhasAntesDegradar})");
                        }
                    }
                    return; // Não calcular estatísticas nem limpar alertas quando há falha de rede
                }

                // Ciclo sem erros de rede: resetar circuit breaker
                if (_emEstadoDegradado)
                {
                    LogInfo("Conexão com SQL Server restaurada — monitoramento voltando ao normal");
                    _emEstadoDegradado = false;
                }
                _falhasConectividadeConsecutivas = 0;

                // Limpar alertas antigos resolvidos (mais de 1 hora)
                LimparAlertasAntigos();

                _uúltimaVerificacao = DateTime.UtcNow;

                // Notificar concluso
                var estatisticas = await CalcularEstatisticasAsync();
                VerificacaoConcluida?.Invoke(this, estatisticas);

                LogSuccess($"Verificação concluda - {estatisticas.AlertasAtivos} alertas ativos");
            }
            catch (Exception ex)
            {
                LogError("Erro na verificação de monitoramento", ex);
            }
            finally
            {
                _emExecucao = false;
            }
        }

        /// <summary>
        /// Verifica comandas abertas por muito tempo
        /// </summary>
        private async Task VerificarComandasAbertasMuitoTempoAsync()
        {
            try
            {
                using var connection = await CreateConnectionAsync();

                string sql = @"
                    SELECT
                        c.id,
                        c.numero,
                        cu.data_entrada,
                        cu.valor_total,
                        DATEDIFF(MINUTE, cu.data_entrada, GETDATE()) AS minutos_aberta
                    FROM comanda c
                    INNER JOIN comanda_uso cu ON c.id = cu.comanda_id AND cu.data_saida IS NULL
                    WHERE c.status_atual = 'BLOQUEADA'
                      AND c.ativo = 1
                      AND DATEDIFF(MINUTE, cu.data_entrada, GETDATE()) >= @limiteMinutos
                    ORDER BY minutos_aberta DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@limiteMinutos", _configuracao.LimiteTempoAbertaMinutos);

                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    int comandaId = reader.GetInt32(0);
                    int numero = reader.GetInt32(1);
                    int minutos = reader.GetInt32(4);
                    decimal? valor = reader.IsDBNull(3) ? null : reader.GetDecimal(3);

                    // Determinar severidade baseado não tempo
                    var severidade = minutos switch
                    {
                        >= 240 => SeveridadeAlerta.Critico,    // 4+ horas
                        >= 180 => SeveridadeAlerta.Alerta,     // 3+ horas
                        _ => SeveridadeAlerta.Atencao          // 2+ horas
                    };

                    AdicionarAlerta(new AlertaComanda
                    {
                        Tipo = TipoAlerta.ComandaAbertaMuitoTempo,
                        Severidade = severidade,
                        Titulo = $"Comanda #{numero:D3} aberta h muito tempo",
                        Mensagem = $"A comanda #{numero:D3} est aberta h {minutos / 60}h{minutos % 60:D2}min" +
                                   (valor.HasValue ? $" com R$ {valor:F2} de consumo" : ""),
                        ComandaId = comandaId,
                        NumeroComanda = numero,
                        TempoMinutos = minutos,
                        Valor = valor
                    });
                }
            }
            catch (Exception ex)
            {
                if (IsNetworkSqlException(ex)) Interlocked.Increment(ref _errosRedeNoCicloAtual);
                else LogError("Erro ao verificar comandas abertas muito tempo", ex);
            }
        }

        /// <summary>
        /// Verifica mesas ocupadas sem pedido registrado
        /// </summary>
        private async Task VerificarMesasSemPedidoAsync()
        {
            try
            {
                using var connection = await CreateConnectionAsync();

                string sql = @"
                    SELECT
                        m.id,
                        m.identificador,
                        m.numero_mesa,
                        c.id AS comanda_id,
                        c.numero AS numero_comanda,
                        cu.data_entrada,
                        DATEDIFF(MINUTE, cu.data_entrada, GETDATE()) AS minutos_ocupada
                    FROM mesa m
                    INNER JOIN comanda c ON m.comanda_id = c.id
                    INNER JOIN comanda_uso cu ON c.id = cu.comanda_id AND cu.data_saida IS NULL
                    WHERE c.status_atual = 'BLOQUEADA'
                      AND c.ativo = 1
                      AND m.ativa = 1
                      AND (cu.valor_total IS NULL OR cu.valor_total = 0)
                      AND DATEDIFF(MINUTE, cu.data_entrada, GETDATE()) >= @limiteMinutos
                    ORDER BY minutos_ocupada DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@limiteMinutos", _configuracao.LimiteMesaSemPedidoMinutos);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    int mesaId = reader.GetInt32(0);
                    string identificador = reader.GetString(1);
                    int comandaId = reader.GetInt32(3);
                    int numeroComanda = reader.GetInt32(4);
                    int minutos = reader.GetInt32(6);

                    var severidade = minutos switch
                    {
                        >= 60 => SeveridadeAlerta.Alerta,
                        >= 45 => SeveridadeAlerta.Atencao,
                        _ => SeveridadeAlerta.Info
                    };

                    AdicionarAlerta(new AlertaComanda
                    {
                        Tipo = TipoAlerta.MesaSemPedido,
                        Severidade = severidade,
                        Titulo = $"Mesa '{identificador}' sem pedido",
                        Mensagem = $"A mesa '{identificador}' est ocupada h {minutos}min sem consumo registrado",
                        ComandaId = comandaId,
                        NumeroComanda = numeroComanda,
                        MesaId = mesaId,
                        IdentificadorMesa = identificador,
                        TempoMinutos = minutos
                    });
                }
            }
            catch (Exception ex)
            {
                if (IsNetworkSqlException(ex)) Interlocked.Increment(ref _errosRedeNoCicloAtual);
                else LogError("Erro ao verificar mesas sem pedido", ex);
            }
        }

        /// <summary>
        /// Verifica comandas com valor alto abertas
        /// </summary>
        private async Task VerificarComandasValorAltoAsync()
        {
            try
            {
                using var connection = await CreateConnectionAsync();

                string sql = @"
                    SELECT
                        c.id,
                        c.numero,
                        cu.valor_total,
                        cu.data_entrada,
                        DATEDIFF(MINUTE, cu.data_entrada, GETDATE()) AS minutos_aberta
                    FROM comanda c
                    INNER JOIN comanda_uso cu ON c.id = cu.comanda_id AND cu.data_saida IS NULL
                    WHERE c.status_atual = 'BLOQUEADA'
                      AND c.ativo = 1
                      AND cu.valor_total >= @limiteValor
                    ORDER BY cu.valor_total DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@limiteValor", _configuracao.LimiteValorAlto);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    int comandaId = reader.GetInt32(0);
                    int numero = reader.GetInt32(1);
                    decimal valor = reader.GetDecimal(2);
                    int minutos = reader.GetInt32(4);

                    var severidade = valor switch
                    {
                        >= 1000 => SeveridadeAlerta.Critico,
                        >= 750 => SeveridadeAlerta.Alerta,
                        _ => SeveridadeAlerta.Atencao
                    };

                    AdicionarAlerta(new AlertaComanda
                    {
                        Tipo = TipoAlerta.ComandaValorAlto,
                        Severidade = severidade,
                        Titulo = $"Comanda #{numero:D3} com valor alto",
                        Mensagem = $"A comanda #{numero:D3} tem R$ {valor:F2} de consumo (aberta h {minutos / 60}h{minutos % 60:D2}min)",
                        ComandaId = comandaId,
                        NumeroComanda = numero,
                        Valor = valor,
                        TempoMinutos = minutos
                    });
                }
            }
            catch (Exception ex)
            {
                if (IsNetworkSqlException(ex)) Interlocked.Increment(ref _errosRedeNoCicloAtual);
                else LogError("Erro ao verificar comandas com valor alto", ex);
            }
        }

        /// <summary>
        /// Verifica QR Codes prximos de expirar
        /// </summary>
        private async Task VerificarQrCodesExpirandoAsync()
        {
            try
            {
                using var connection = await CreateConnectionAsync();

                if (!await QrCodeMonitoringDisponivelAsync(connection))
                {
                    return;
                }

                string sql = @"
                    SELECT 
                        q.id,
                        q.codigo_uúnico,
                        q.expira_em,
                        c.id AS comanda_id,
                        c.numero,
                        DATEDIFF(MINUTE, GETDATE(), q.expira_em) AS minutos_para_expirar
                    FROM qr_code q
                    INNER JOIN comanda c ON q.comanda_id = c.id
                    WHERE q.ativo = 1
                      AND c.status_atual = 'BLOQUEADA'
                      AND c.ativo = 1
                      AND q.expira_em IS NOT NULL
                      AND q.expira_em > GETDATE()
                      AND DATEDIFF(MINUTE, GETDATE(), q.expira_em) <= @limiteMinutos
                    ORDER BY q.expira_em ASC";

                sql = sql
                    .Replace("codigo_uúnico", "codigo_unico")
                    .Replace("codigo_uúnico", "codigo_unico");

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@limiteMinutos", _configuracao.AlertaQrCodeExpirandoMinutos);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    int qrCodeId = reader.GetInt32(0);
                    string codigoUúnico = reader.GetString(1);
                    DateTime expiraEm = reader.GetDateTime(2);
                    int comandaId = reader.GetInt32(3);
                    int numero = reader.GetInt32(4);
                    int minutosParaExpirar = reader.GetInt32(5);

                    var severidade = minutosParaExpirar switch
                    {
                        <= 5 => SeveridadeAlerta.Critico,
                        <= 15 => SeveridadeAlerta.Alerta,
                        _ => SeveridadeAlerta.Atencao
                    };

                    AdicionarAlerta(new AlertaComanda
                    {
                        Tipo = TipoAlerta.QrCodeExpirando,
                        Severidade = severidade,
                        Titulo = $"QR Code da comanda #{numero:D3} expirando",
                        Mensagem = $"O QR Code expira em {minutosParaExpirar} minutos ({expiraEm:HH:mm})",
                        ComandaId = comandaId,
                        NumeroComanda = numero,
                        TempoMinutos = minutosParaExpirar
                    });
                }
            }
            catch (Exception ex)
            {
                if (IsNetworkSqlException(ex)) Interlocked.Increment(ref _errosRedeNoCicloAtual);
                else LogError("Erro ao verificar QR Codes expirando", ex);
            }
        }

        /// <summary>
        /// Evita consultar QR Code em bancos que não possuem a estrutura do recurso.
        /// </summary>
        private async Task<bool> QrCodeMonitoringDisponivelAsync(SqlConnection connection)
        {
            if (_qrCodeMonitoringDisponivel.HasValue)
            {
                return _qrCodeMonitoringDisponivel.Value;
            }

            const string sql = @"
                SELECT
                    CASE
                        WHEN EXISTS (SELECT 1 FROM sys.tables WHERE name = 'qr_code')
                         AND EXISTS (
                             SELECT 1
                             FROM INFORMATION_SCHEMA.COLUMNS
                             WHERE TABLE_NAME = 'qr_code'
                               AND COLUMN_NAME = 'codigo_unico'
                         )
                        THEN 1
                        ELSE 0
                    END";

            using var command = new SqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync();
            _qrCodeMonitoringDisponivel = Convert.ToInt32(result) == 1;

            if (!_qrCodeMonitoringDisponivel.Value)
            {
                LoggerService.Info("[ComandaMonitoramentoService] Verificação de QR Code ignorada: estrutura não encontrada.");
            }

            return _qrCodeMonitoringDisponivel.Value;
        }

        /// <summary>
        /// Verifica alta ocupao do estabelecimento
        /// </summary>
        private async Task VerificarAltaOcupacaoAsync()
        {
            try
            {
                using var connection = await CreateConnectionAsync();

                string sql = @"
                    SELECT 
                        (SELECT COUNT(*) FROM comanda WHERE ativo = 1) AS total_comandas,
                        (SELECT COUNT(*) FROM comanda WHERE ativo = 1 AND status_atual = 'BLOQUEADA') AS comandas_ocupadas,
                        (SELECT COUNT(*) FROM mesa WHERE ativa = 1) AS total_mesas,
                        (SELECT COUNT(*) 
                         FROM mesa m 
                         INNER JOIN comanda c ON m.comanda_id = c.id 
                         WHERE m.ativa = 1 AND c.status_atual = 'BLOQUEADA') AS mesas_ocupadas";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    int totalComandas = reader.GetInt32(0);
                    int comandasOcupadas = reader.GetInt32(1);
                    int totalMesas = reader.GetInt32(2);
                    int mesasOcupadas = reader.GetInt32(3);

                    // Calcular percentual de ocupao
                    double ocupacaoComandas = totalComandas > 0 ? (double)comandasOcupadas / totalComandas * 100 : 0;
                    double ocupacaoMesas = totalMesas > 0 ? (double)mesasOcupadas / totalMesas * 100 : 0;
                    double ocupacaoGeral = Math.Max(ocupacaoComandas, ocupacaoMesas);

                    if (ocupacaoGeral >= _configuracao.LimiteOcupacaoPercentual)
                    {
                        var severidade = ocupacaoGeral switch
                        {
                            >= 95 => SeveridadeAlerta.Critico,
                            >= 90 => SeveridadeAlerta.Alerta,
                            _ => SeveridadeAlerta.Atencao
                        };

                        AdicionarAlerta(new AlertaComanda
                        {
                            Tipo = TipoAlerta.AltaOcupacao,
                            Severidade = severidade,
                            Titulo = $"Alta ocupao: {ocupacaoGeral:F0}%",
                            Mensagem = $"Ocupao atual: {comandasOcupadas}/{totalComandas} comandas, {mesasOcupadas}/{totalMesas} mesas",
                            TempoMinutos = (int)ocupacaoGeral
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                if (IsNetworkSqlException(ex)) Interlocked.Increment(ref _errosRedeNoCicloAtual);
                else LogError("Erro ao verificar alta ocupação", ex);
            }
        }

        /// <summary>
        /// Adiciona um alerta evitando duplicatas
        /// </summary>
        private void AdicionarAlerta(AlertaComanda alerta)
        {
            lock (_lockAlertas)
            {
                // Verificar se já existe alerta similar ativo
                var existente = _alertasAtivos.FirstOrDefault(a =>
                    !a.Resolvido &&
                    a.Tipo == alerta.Tipo &&
                    a.ComandaId == alerta.ComandaId &&
                    a.MesaId == alerta.MesaId);

                if (existente != null)
                {
                    // Atualizar alerta existente se severidade aumentou
                    if (alerta.Severidade > existente.Severidade)
                    {
                        existente.Severidade = alerta.Severidade;
                        existente.Mensagem = alerta.Mensagem;
                        existente.TempoMinutos = alerta.TempoMinutos;
                        existente.Valor = alerta.Valor;
                    }
                    return;
                }

                // Adicionar novo alerta
                _alertasAtivos.Add(alerta);
                NovoAlerta?.Invoke(this, alerta);
                
                LogInfo($"[ALERTA] {alerta.Titulo}");
            }
        }

        /// <summary>
        /// Remove alertas antigos j resolvidos
        /// </summary>
        private void LimparAlertasAntigos()
        {
            lock (_lockAlertas)
            {
                var limiteAntigo = DateTime.UtcNow.AddHours(-1);
                _alertasAtivos.RemoveAll(a => a.Resolvido && a.ResolvidoEm < limiteAntigo);
            }
        }

        /// <summary>
        /// Calcula estatsticas completas
        /// </summary>
        private async Task<EstatisticasMonitoramento> CalcularEstatisticasAsync()
        {
            var stats = ObterEstatisticas();

            try
            {
                using var connection = await CreateConnectionAsync();

                string sql = @"
                    SELECT 
                        (SELECT COUNT(*) FROM comanda WHERE ativo = 1 AND status_atual = 'BLOQUEADA') AS comandas_abertas,
                        (SELECT COUNT(*)
                         FROM mesa m
                         INNER JOIN comanda c ON m.comanda_id = c.id
                         WHERE m.ativa = 1 AND c.status_atual = 'BLOQUEADA') AS mesas_ocupadas,
                        (SELECT ISNULL(SUM(cu.valor_total), 0) FROM comanda c INNER JOIN comanda_uso cu ON c.id = cu.comanda_id AND cu.data_saida IS NULL WHERE c.ativo = 1 AND c.status_atual = 'BLOQUEADA') AS valor_total,
                        (SELECT COUNT(*) FROM comanda WHERE ativo = 1) AS total_comandas";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    stats.ComandasAbertas = reader.GetInt32(0);
                    stats.MesasOcupadas = reader.GetInt32(1);
                    stats.ValorTotalAberto = reader.GetDecimal(2);
                    int totalComandas = reader.GetInt32(3);
                    stats.OcupacaoPercentual = totalComandas > 0 ? (double)stats.ComandasAbertas / totalComandas * 100 : 0;
                }
            }
            catch (Exception ex)
            {
                if (!IsNetworkSqlException(ex))
                    LogError("Erro ao calcular estatísticas", ex);
            }

            return stats;
        }

        // Métodos de log
        private void LogInfo(string message)
        {
            LoggerService.Info($"[ComandaMonitoramentoService] {message}");
            Console.WriteLine($"[MonitoramentoService] {message}");
        }
        private void LogSuccess(string message)
        {
            LoggerService.Info($"[ComandaMonitoramentoService] {message}");
            Console.WriteLine($"[MonitoramentoService] ? {message}");
        }
        private void LogWarning(string message)
        {
            LoggerService.Warning($"[ComandaMonitoramentoService] {message}");
            Console.WriteLine($"[MonitoramentoService] WARN {message}");
        }
        private void LogError(string message, Exception? ex = null)
        {
            if (ex != null)
                LoggerService.Error(ex, $"[ComandaMonitoramentoService] {message}");
            else
                LoggerService.Error($"[ComandaMonitoramentoService] {message}");
            Console.WriteLine($"[MonitoramentoService] ? {message}" + (ex != null ? $": {ex.Message}" : ""));
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
