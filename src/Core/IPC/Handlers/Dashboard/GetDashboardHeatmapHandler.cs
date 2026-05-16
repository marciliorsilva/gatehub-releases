using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Dashboard
{
    public class GetDashboardHeatmapHandler : IIPCHandler
    {
        private readonly DashboardService _dashboardService;

        public string ActionName => "get-dashboard-heatmap";

        public GetDashboardHeatmapHandler(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[GetDashboardHeatmapHandler] Buscando heatmap de uso...");

                var filters = HeatmapFilter.FromMessageData(message.Data);
                var heatmap = await _dashboardService.GetHeatmapUsoAsync(filters.DataInicio, filters.DataFim);

                Console.WriteLine("[GetDashboardHeatmapHandler] Heatmap obtido");

                return IPCResponse.CreateSuccess(
                    new { heatmap },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetDashboardHeatmapHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }

        private class HeatmapFilter
        {
            public DateTime? DataInicio { get; set; }
            public DateTime? DataFim { get; set; }

            public static HeatmapFilter FromMessageData(object? data)
            {
                var filter = new HeatmapFilter();

                if (data is not JsonElement element || element.ValueKind != JsonValueKind.Object)
                {
                    return filter;
                }

                filter.DataInicio = ReadDate(element, "dataInicio");
                filter.DataFim = ReadDate(element, "dataFim");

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
}
