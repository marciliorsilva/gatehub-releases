using Microsoft.Web.WebView2.Core;
using comandasXml.Models;
using System.Text.Json;

namespace comandasXml.Services
{
    /// <summary>
    /// Gerenciador de notificações em tempo real via WebView2.
    /// Envia alertas e atualizaes para o frontend de forma assncrona.
    /// </summary>
    public class NotificacaoRealtimeService : IDisposable
    {
        private CoreWebView2? _webView;
        private SynchronizationContext? _uiContext;
        private readonly ComandaMonitoramentoService _monitoramentoService;
        private bool _conectado;

        public NotificacaoRealtimeService(ComandaMonitoramentoService monitoramentoService)
        {
            _monitoramentoService = monitoramentoService;
            _conectado = false;

            // Registrar eventos do monitoramento
            _monitoramentoService.NovoAlerta += OnNovoAlerta;
            _monitoramentoService.AlertaResolvido += OnAlertaResolvido;
            _monitoramentoService.VerificacaoConcluida += OnVerificacaoConcluida;
        }

        /// <summary>
        /// Conecta ao WebView2 para enviar notificações
        /// </summary>
        public void Conectar(CoreWebView2 webView)
        {
            _webView = webView;
            _uiContext = SynchronizationContext.Current; // captura o contexto da UI thread
            _conectado = true;
            Console.WriteLine("[NotificacaoRealtimeService] Conectado ao WebView2");
            LoggerService.Info("[NotificacaoRealtimeService] Conectado ao WebView2 para notificações em tempo real");
        }

        /// <summary>
        /// Desconecta do WebView2
        /// </summary>
        public void Desconectar()
        {
            _conectado = false;
            _webView = null;
            Console.WriteLine("[NotificacaoRealtimeService] Desconectado do WebView2");
            LoggerService.Info("[NotificacaoRealtimeService] Desconectado do WebView2");
        }

        public void Dispose()
        {
            Desconectar();
            _monitoramentoService.NovoAlerta -= OnNovoAlerta;
            _monitoramentoService.AlertaResolvido -= OnAlertaResolvido;
            _monitoramentoService.VerificacaoConcluida -= OnVerificacaoConcluida;
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Handler de novo alerta
        /// </summary>
        private async void OnNovoAlerta(object? sender, AlertaComanda alerta)
        {
            await EnviarNotificacaoAsync("novo-alerta", new
            {
                alerta = new
                {
                    alerta.Id,
                    Tipo = alerta.Tipo.ToString(),
                    Severidade = alerta.Severidade.ToString(),
                    alerta.Titulo,
                    alerta.Mensagem,
                    alerta.ComandaId,
                    alerta.NumeroComanda,
                    alerta.MesaId,
                    alerta.IdentificadorMesa,
                    alerta.Valor,
                    alerta.TempoMinutos,
                    alerta.CriadoEm
                }
            });
        }

        /// <summary>
        /// Handler de alerta resolvido
        /// </summary>
        private async void OnAlertaResolvido(object? sender, AlertaComanda alerta)
        {
            await EnviarNotificacaoAsync("alerta-resolvido", new
            {
                alertaId = alerta.Id,
                resolvidoEm = alerta.ResolvidoEm
            });
        }

        /// <summary>
        /// Handler de verificação concluda
        /// </summary>
        private async void OnVerificacaoConcluida(object? sender, EstatisticasMonitoramento estatisticas)
        {
            await EnviarNotificacaoAsync("estatisticas-atualizadas", new
            {
                estatisticas.TotalAlertas,
                estatisticas.AlertasAtivos,
                estatisticas.AlertasCriticos,
                estatisticas.ComandasAbertas,
                estatisticas.MesasOcupadas,
                estatisticas.ValorTotalAberto,
                estatisticas.OcupacaoPercentual,
                estatisticas.UúltimaVerificacao
            });
        }

        /// <summary>
        /// Envia uma notificação para o frontend
        /// </summary>
        private async Task EnviarNotificacaoAsync(string tipo, object dados)
        {
            if (!_conectado || _webView == null || _uiContext == null)
            {
                LoggerService.Warning($"[NotificacaoRealtimeService] Tentativa de enviar notificacao '{tipo}' mas WebView2 nao esta conectado");
                return;
            }

            try
            {
                var notificacao = new
                {
                    tipo,
                    dados,
                    timestamp = DateTime.UtcNow
                };

                string json = JsonSerializer.Serialize(notificacao);
                string escapedJson = json
                    .Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\r")
                    .Replace("\t", "\\t");

                // Chamar funcao JavaScript global para notificacoes
                string script = $"if(window.handleMonitoramentoNotificacao) window.handleMonitoramentoNotificacao('{escapedJson}')";

                // Disparar na UI thread — CoreWebView2 so pode ser acessado a partir dela
                var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _uiContext.Post(async _ =>
                {
                    try
                    {
                        await _webView.ExecuteScriptAsync(script);
                        tcs.TrySetResult(true);
                    }
                    catch (Exception ex)
                    {
                        tcs.TrySetException(ex);
                    }
                }, null);

                await tcs.Task;

                LoggerService.Info($"[NotificacaoRealtimeService] Notificacao enviada ao frontend: {tipo}");
                Console.WriteLine($"[NotificacaoRealtimeService] Notificacao enviada: {tipo}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[NotificacaoRealtimeService] Erro ao enviar notificacao ao frontend: {tipo}");
                Console.WriteLine($"[NotificacaoRealtimeService] Erro ao enviar notificacao: {ex.Message}");
            }
        }
    }
}
