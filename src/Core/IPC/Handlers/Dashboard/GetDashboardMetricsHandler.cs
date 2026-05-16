using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Dashboard
{
    public class GetDashboardMetricsHandler : IIPCHandler
    {
        private readonly DashboardService _dashboardService;

        public string ActionName => "get-dashboard-metrics";

        public GetDashboardMetricsHandler(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[GetDashboardMetricsHandler] Buscando métricas do dashboard...");

                var filters = DashboardMetricsFilter.FromMessageData(message.Data);
                var metrics = await _dashboardService.GetDashboardMetricsAsync(filters);

                Console.WriteLine($"[GetDashboardMetricsHandler] ? Métricas obtidas");

                return IPCResponse.CreateSuccess(
                    new { metrics },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetDashboardMetricsHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }

    public class DashboardMetricsFilter
    {
        public DateTime? EntradasSemanaInicio { get; set; }
        public DateTime? EntradasSemanaFim { get; set; }
        public DateTime? PicoHorarioData { get; set; }
        public DateTime? ClientesAtendidosData { get; set; }

        public static DashboardMetricsFilter FromMessageData(object? data)
        {
            var filter = new DashboardMetricsFilter();

            if (data is not JsonElement element || element.ValueKind != JsonValueKind.Object)
            {
                return filter;
            }

            filter.EntradasSemanaInicio = ReadDate(element, "entradasSemanaInicio");
            filter.EntradasSemanaFim = ReadDate(element, "entradasSemanaFim");
            filter.PicoHorarioData = ReadDate(element, "picoHorarioData");
            filter.ClientesAtendidosData = ReadDate(element, "clientesAtendidosData");

            return filter;
        }

        private static DateTime? ReadDate(JsonElement element, string propertyName)
        {
            if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            var value = property.GetString();
            return DateTime.TryParse(value, out var date) ? date.Date : null;
        }
    }
}

