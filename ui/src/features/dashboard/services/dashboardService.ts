import { ipcService } from '../../../shared/services/ipc.service';

export interface DashboardMetrics {
  // ===== MÉTRICAS OPERACIONAIS =====
  totalComandas: number;
  entradasHoje: number;
  clientesAtendidosHoje: number;
  comandasEmUso: number;
  tempoMedioPermanencia: number; // em minutos
  
  // ===== MÉTRICAS FINANCEIRAS =====
  faturamentoHoje: number;
  faturamentoMes: number;
  ticketMedioHoje: number;  // Média de valor por cliente hoje
  ticketMedioMes: number;   // Média de valor por cliente no mês
  totalHistoricoFaturado: number;  // Total acumulado desde o início
  mesAtual: string;  // Nome do mês atual para exibição
  
  // Dados para gráficos
  entradasPorDiaSemana: DayData[];
  clientesAtendidosPorMes: MonthData[];
  picoHorario: HourData[];
  faturamentoDiarioMes: DailyRevenueData[];  // Faturamento por dia do mês
  evolucaoFaturamentoMensal: MonthlyRevenueData[];  // Evolução últimos 12 meses
  ticketMedioPorMes: MonthlyRevenueData[];  // Ticket médio por mês (últimos 12 meses)
}

export interface DayData {
  day: string;
  value: number;
}

export interface MonthData {
  month: string;
  value: number;
}

export interface HourData {
  hour: string;
  value: number;
}

export interface HeatmapUsoData {
  diaSemana: string;
  hora: number;
  valor: number;
}

export interface DailyRevenueData {
  day: string;  // "01", "02", ..., "31"
  value: number;  // Valor faturado
}

export interface MonthlyRevenueData {
  label: string;  // "Jan/24", "Fev/24"
  value: number;  // Valor faturado no mês
  month: number;  // Mês (1-12)
  year: number;   // Ano
}

export interface DashboardMetricsFilters {
  entradasSemanaInicio?: string;
  entradasSemanaFim?: string;
  picoHorarioData?: string;
  clientesAtendidosData?: string;
}

/**
 * Serviço para buscar métricas do dashboard via IPC
 */
export const dashboardService = {
  /**
   * Busca todas as métricas do dashboard
   */
  async getMetrics(filters: DashboardMetricsFilters = {}): Promise<DashboardMetrics> {
    try {
      console.log('[dashboardService] Buscando métricas...');
      
      const response = await ipcService.send<{ metrics: DashboardMetrics }>('get-dashboard-metrics', filters);
      
      if (response.data?.metrics) {
        console.log('[dashboardService] OK - Métricas recebidas:', response.data.metrics);
        
        // Normalizar dados (backend pode retornar PascalCase)
        const metricsRaw: any = response.data.metrics;
        const metrics: DashboardMetrics = {
          // Métricas Operacionais
          totalComandas: metricsRaw.totalComandas || metricsRaw.TotalComandas || 0,
          entradasHoje: metricsRaw.entradasHoje || metricsRaw.EntradasHoje || 0,
          clientesAtendidosHoje: metricsRaw.clientesAtendidosHoje || metricsRaw.ClientesAtendidosHoje || 0,
          comandasEmUso: metricsRaw.comandasEmUso || metricsRaw.ComandasEmUso || 0,
          tempoMedioPermanencia: metricsRaw.tempoMedioPermanencia || metricsRaw.TempoMedioPermanencia || 0,
          
          // Métricas Financeiras
          faturamentoHoje: metricsRaw.faturamentoHoje || metricsRaw.FaturamentoHoje || 0,
          faturamentoMes: metricsRaw.faturamentoMes || metricsRaw.FaturamentoMes || 0,
          ticketMedioHoje: metricsRaw.ticketMedioHoje || metricsRaw.TicketMedioHoje || 0,
          ticketMedioMes: metricsRaw.ticketMedioMes || metricsRaw.TicketMedioMes || 0,
          totalHistoricoFaturado: metricsRaw.totalHistoricoFaturado || metricsRaw.TotalHistoricoFaturado || 0,
          mesAtual: metricsRaw.mesAtual || metricsRaw.MesAtual || '',
          
          // Normalizar dados dos gráficos
          entradasPorDiaSemana: (metricsRaw.entradasPorDiaSemana || metricsRaw.EntradasPorDiaSemana || []).map((d: any) => ({
            day: d.day || d.Day,
            value: d.value || d.Value || 0
          })),
          clientesAtendidosPorMes: (metricsRaw.clientesAtendidosPorMes || metricsRaw.ClientesAtendidosPorMes || []).map((m: any) => ({
            month: m.month || m.Month,
            value: m.value || m.Value || 0
          })),
          picoHorario: (metricsRaw.picoHorario || metricsRaw.PicoHorario || []).map((h: any) => ({
            hour: h.hour || h.Hour,
            value: h.value || h.Value || 0
          })),
          faturamentoDiarioMes: (metricsRaw.faturamentoDiarioMes || metricsRaw.FaturamentoDiarioMes || []).map((d: any) => ({
            day: d.day || d.Day,
            value: d.value || d.Value || 0
          })),
          evolucaoFaturamentoMensal: (metricsRaw.evolucaoFaturamentoMensal || metricsRaw.EvolucaoFaturamentoMensal || []).map((m: any) => ({
            label: m.label || m.Label,
            value: m.value || m.Value || 0,
            month: m.month || m.Month || 0,
            year: m.year || m.Year || 0
          })),
          ticketMedioPorMes: (metricsRaw.ticketMedioPorMes || metricsRaw.TicketMedioPorMes || []).map((m: any) => ({
            label: m.label || m.Label,
            value: m.value || m.Value || 0,
            month: m.month || m.Month || 0,
            year: m.year || m.Year || 0
          }))
        };
        
        return metrics;
      }
      
      throw new Error(response.error || 'Resposta inválida do servidor');
    } catch (error) {
      console.error('[dashboardService] Erro ao buscar métricas:', error);
      throw error;
    }
  },

  async getHeatmapUso(filters: { dataInicio?: string; dataFim?: string } = {}): Promise<HeatmapUsoData[]> {
    try {
      console.log('[dashboardService] Buscando heatmap de uso...');

      const response = await ipcService.send<{ heatmap: HeatmapUsoData[] }>('get-dashboard-heatmap', filters);
      const rawHeatmap: any[] = (response.data as any)?.heatmap || (response.data as any)?.Heatmap || [];

      return rawHeatmap.map((item: any) => ({
        diaSemana: item.diaSemana || item.DiaSemana || '',
        hora: item.hora ?? item.Hora ?? 0,
        valor: item.valor ?? item.Valor ?? 0,
      }));
    } catch (error) {
      console.error('[dashboardService] Erro ao buscar heatmap de uso:', error);
      throw error;
    }
  }
};
