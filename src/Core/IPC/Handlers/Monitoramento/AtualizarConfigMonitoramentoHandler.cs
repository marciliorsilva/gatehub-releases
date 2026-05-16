using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Models;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Monitoramento
{
    /// <summary>
    /// Handler para atualizar configuração do monitoramento
    /// </summary>
    public class AtualizarConfigMonitoramentoHandler : IIPCHandler
    {
        private readonly ComandaMonitoramentoService _monitoramentoService;

        public string ActionName => IPCActions.ATUALIZAR_CONFIG_MONITORAMENTO;

        public AtualizarConfigMonitoramentoHandler(ComandaMonitoramentoService monitoramentoService)
        {
            _monitoramentoService = monitoramentoService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                var config = new ConfiguracaoMonitoramento();

                if (dataElement.TryGetProperty("intervaloSegundos", out var intervalo))
                {
                    config.IntervaloVerificacaoSegundos = intervalo.GetInt32();
                }

                if (dataElement.TryGetProperty("limiteTempoAbertaMinutos", out var tempoAberta))
                {
                    config.LimiteTempoAbertaMinutos = tempoAberta.GetInt32();
                }

                if (dataElement.TryGetProperty("limiteMesaSemPedidoMinutos", out var mesaSemPedido))
                {
                    config.LimiteMesaSemPedidoMinutos = mesaSemPedido.GetInt32();
                }

                if (dataElement.TryGetProperty("limiteValorAlto", out var valorAlto))
                {
                    config.LimiteValorAlto = valorAlto.GetDecimal();
                }

                if (dataElement.TryGetProperty("limiteOcupacaoPercentual", out var ocupacao))
                {
                    config.LimiteOcupacaoPercentual = ocupacao.GetInt32();
                }

                if (dataElement.TryGetProperty("alertaQrCodeExpirandoMinutos", out var qrExpirando))
                {
                    config.AlertaQrCodeExpirandoMinutos = qrExpirando.GetInt32();
                }

                if (dataElement.TryGetProperty("ativo", out var ativo))
                {
                    config.Ativo = ativo.GetBoolean();
                }

                Console.WriteLine($"[AtualizarConfigMonitoramentoHandler] Atualizando configuração...");

                _monitoramentoService.AtualizarConfiguracao(config);

                Console.WriteLine($"[AtualizarConfigMonitoramentoHandler] ? Configuração atualizada");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        config.IntervaloVerificacaoSegundos,
                        config.LimiteTempoAbertaMinutos,
                        config.LimiteMesaSemPedidoMinutos,
                        config.LimiteValorAlto,
                        config.LimiteOcupacaoPercentual,
                        config.AlertaQrCodeExpirandoMinutos,
                        config.Ativo,
                        mensagem = "Configuração atualizada com sucesso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AtualizarConfigMonitoramentoHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "ATUALIZAR_CONFIG_ERROR");
            }
        }
    }
}
