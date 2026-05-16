import { useState, useEffect } from 'react';
import {
  Hash, UserCheck, LogIn, Users, Clock, RefreshCw, Calendar
} from 'lucide-react';
import { dashboardService, type DashboardMetrics, type HeatmapUsoData } from '../services/dashboardService';
import { MetricCard } from '../../../shared/components/MetricCard';
import { VerticalBarChart } from '../../../shared/components/VerticalBarChart';
import { LineChart } from '../../../shared/components/LineChart';
import { Loading } from '../../../shared/components/Loading';
import { HeatmapUsoComandas } from './HeatmapUsoComandas';

const currentYear = new Date().getFullYear();
const DASHBOARD_ACTIVATION_FEEDBACK_KEY = 'mh-dashboard-activation-feedback';

const formatDateInput = (date: Date) => date.toISOString().slice(0, 10);
const getCurrentDateInput = () => formatDateInput(new Date());

const getCurrentWeekInput = () => {
  const date = new Date();
  const target = new Date(Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()));
  const dayNumber = target.getUTCDay() || 7;
  target.setUTCDate(target.getUTCDate() + 4 - dayNumber);
  const yearStart = new Date(Date.UTC(target.getUTCFullYear(), 0, 1));
  const weekNumber = Math.ceil((((target.getTime() - yearStart.getTime()) / 86400000) + 1) / 7);
  return `${target.getUTCFullYear()}-W${String(weekNumber).padStart(2, '0')}`;
};

const getWeekRange = (weekValue: string) => {
  const match = /^(\d{4})-W(\d{2})$/.exec(weekValue);
  if (!match) {
    const today = new Date();
    return { start: formatDateInput(today), end: formatDateInput(today) };
  }

  const year = Number(match[1]);
  const week = Number(match[2]);
  const jan4 = new Date(Date.UTC(year, 0, 4));
  const jan4Day = jan4.getUTCDay() || 7;
  const monday = new Date(jan4);
  monday.setUTCDate(jan4.getUTCDate() - jan4Day + 1 + (week - 1) * 7);

  const sunday = new Date(monday);
  sunday.setUTCDate(monday.getUTCDate() + 6);

  return {
    start: monday.toISOString().slice(0, 10),
    end: sunday.toISOString().slice(0, 10),
  };
};

function DateFilterInput({
  value,
  onChange,
  type = 'date',
  compact = false,
}: {
  value: string;
  onChange: (value: string) => void;
  type?: 'date' | 'week';
  compact?: boolean;
}) {
  return (
    <label
      className={`dashboard-filter relative inline-flex items-center rounded-lg border border-gray-200 bg-gray-50 text-xs font-medium text-gray-600 ${
        compact
          ? 'gap-0 px-2.5 py-2 xl:gap-2 xl:px-3'
          : 'gap-2 px-3 py-2'
      }`}
      title="Selecionar data"
    >
      <Calendar className="h-4 w-4 text-primary-600" />
      <input
        type={type}
        value={value}
        min={type === 'date' ? `${currentYear}-01-01` : `${currentYear}-W01`}
        max={type === 'date' ? `${currentYear}-12-31` : `${currentYear}-W53`}
        onChange={(event) => onChange(event.target.value)}
        className={`bg-transparent text-gray-700 outline-none ${
          compact
            ? 'absolute inset-0 h-full w-full cursor-pointer opacity-0 xl:static xl:h-auto xl:w-auto xl:cursor-text xl:opacity-100'
            : ''
        }`}
        aria-label="Selecionar data"
      />
    </label>
  );
}

export function DashboardContent() {
  const [metrics, setMetrics] = useState<DashboardMetrics | null>(null);
  const [heatmapUso, setHeatmapUso] = useState<HeatmapUsoData[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [activationFeedback, setActivationFeedback] = useState<string | null>(null);
  const [entradasSemana, setEntradasSemana] = useState(getCurrentWeekInput());
  const [heatmapSemana, setHeatmapSemana] = useState(getCurrentWeekInput());
  const [picoHorarioData, setPicoHorarioData] = useState(getCurrentDateInput());
  const [clientesAtendidosData, setClientesAtendidosData] = useState(getCurrentDateInput());
  const comandasDisponiveis = metrics ? Math.max(metrics.totalComandas - metrics.comandasEmUso, 0) : 0;

  // Carregar métricas ao montar e sempre que filtros de data mudarem.
  useEffect(() => {
    loadMetrics();

    // Atualizar métricas a cada 15 minutos (900000ms)
    // Durante esse período, o usuário pode atualizar manualmente pelo botão
    const interval = setInterval(loadMetrics, 15 * 60 * 1000);

    return () => clearInterval(interval);
  }, [entradasSemana, heatmapSemana, picoHorarioData, clientesAtendidosData]);

  useEffect(() => {
    const message = sessionStorage.getItem(DASHBOARD_ACTIVATION_FEEDBACK_KEY);
    if (!message) {
      return;
    }

    setActivationFeedback(message);
    sessionStorage.removeItem(DASHBOARD_ACTIVATION_FEEDBACK_KEY);

    const timeout = window.setTimeout(() => {
      setActivationFeedback(null);
    }, 6000);

    return () => window.clearTimeout(timeout);
  }, []);

  const loadMetrics = async (filters?: {
    entradasSemana: string;
    heatmapSemana: string;
    picoHorarioData: string;
    clientesAtendidosData: string;
  }) => {
    try {
      setLoading(true);
      setError(null);
      const activeFilters = filters ?? {
        entradasSemana,
        heatmapSemana,
        picoHorarioData,
        clientesAtendidosData,
      };
      const semana = getWeekRange(activeFilters.entradasSemana);
      const heatmapPeriodo = getWeekRange(activeFilters.heatmapSemana);
      const [data, heatmap] = await Promise.all([
        dashboardService.getMetrics({
          entradasSemanaInicio: semana.start,
          entradasSemanaFim: semana.end,
          picoHorarioData: activeFilters.picoHorarioData,
          clientesAtendidosData: activeFilters.clientesAtendidosData,
        }),
        dashboardService.getHeatmapUso({
          dataInicio: heatmapPeriodo.start,
          dataFim: heatmapPeriodo.end,
        }),
      ]);
      setMetrics(data);
      setHeatmapUso(heatmap);
    } catch (err: any) {
      console.error('[DashboardContent] Erro ao carregar métricas:', err);
      setError(err.message || 'Erro ao carregar métricas');
    } finally {
      setLoading(false);
    }
  };

  const handleRefreshDashboard = () => {
    const currentFilters = {
      entradasSemana: getCurrentWeekInput(),
      heatmapSemana: getCurrentWeekInput(),
      picoHorarioData: getCurrentDateInput(),
      clientesAtendidosData: getCurrentDateInput(),
    };

    const filtersChanged =
      currentFilters.entradasSemana !== entradasSemana ||
      currentFilters.heatmapSemana !== heatmapSemana ||
      currentFilters.picoHorarioData !== picoHorarioData ||
      currentFilters.clientesAtendidosData !== clientesAtendidosData;

    setEntradasSemana(currentFilters.entradasSemana);
    setHeatmapSemana(currentFilters.heatmapSemana);
    setPicoHorarioData(currentFilters.picoHorarioData);
    setClientesAtendidosData(currentFilters.clientesAtendidosData);

    if (!filtersChanged) {
      loadMetrics(currentFilters);
    }
  };

  // Formatar tempo médio
  const formatTempoMedio = (minutos: number): string => {
    if (minutos === 0) return '0min';

    const horas = Math.floor(minutos / 60);
    const mins = minutos % 60;

    if (horas > 0) {
      return `${horas}h ${mins}min`;
    }
    return `${mins}min`;
  };

  // Formatar valor em moeda (R$) - para uso futuro
  // const formatCurrency = (value: number): string => {
  //   return value.toLocaleString('pt-BR', {
  //     style: 'currency',
  //     currency: 'BRL',
  //     minimumFractionDigits: 2,
  //     maximumFractionDigits: 2
  //   });
  // };

  return (
    <div className="h-full w-full overflow-y-auto bg-dark-50">
      <div className="dashboard-content p-4 xl:p-6 space-y-4 xl:space-y-6">
        {/* Header */}
        <div className="mb-8 animate-fade-in">
          <div className="flex items-center justify-between">
            <div>
              <h2 className="text-2xl font-bold text-gray-800 mb-2">Dashboard Administrativo</h2>
              <p className="text-gray-500">Métricas operacionais e fluxo de clientes em tempo real</p>
            </div>
            <button
              onClick={handleRefreshDashboard}
              disabled={loading}
              className="dashboard-toolbar-button flex items-center gap-2 px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600 transition-colors disabled:opacity-50 disabled:cursor-not-allowed shadow-sm hover:shadow-md"
              title="Atualizar métricas"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
              <span>Atualizar</span>
            </button>
          </div>
        </div>

        {/* Loading State */}
        {loading && !metrics && (
          <Loading message="Carregando métricas..." />
        )}

        {/* Error State */}
        {error && (
          <div className="bg-error-50 border border-error-200 rounded-lg p-4 text-error-800 animate-fade-in">
            {error}
          </div>
        )}

        {activationFeedback && (
          <div className="animate-fade-in rounded-lg border border-green-200 bg-green-50 p-4 text-green-800 shadow-sm">
            {activationFeedback}
          </div>
        )}

        {/* Métricas */}
        {metrics && (
          <>
            {/* ═══════════════════════════════════════════════════════════════════ */}
            {/* SEÇÃO FINANCEIRA - Implementar em versão futura */}
            {/* ═══════════════════════════════════════════════════════════════════ */}

            {/* ═══════════════════════════════════════════════════════════════════ */}
            {/* SEÇÃO OPERACIONAL - Métricas de Uso das Comandas */}
            {/* ═══════════════════════════════════════════════════════════════════ */}
            <div className="animate-fade-in" style={{ animationDelay: '100ms' }}>
              <div className="dashboard-section-title flex items-center gap-2 mb-3 xl:mb-4">
                <Hash className="w-5 h-5 text-primary-600" />
                <h3 className="text-lg font-semibold text-gray-800">Métricas Operacionais</h3>
              </div>
              
              <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-5 gap-4 xl:gap-6">
                <MetricCard
                  title="Cartões em Operação"
                  value={metrics.totalComandas}
                  icon={Hash}
                  bgColor="bg-primary-50"
                  iconColor="text-primary-700"
                  animationDelay={0}
                />

                <MetricCard
                  title="Entradas Hoje"
                  value={metrics.entradasHoje}
                  icon={LogIn}
                  bgColor="bg-purple-50"
                  iconColor="text-purple-600"
                  animationDelay={100}
                />

                <div
                  className="metric-card bg-white rounded-xl border border-gray-200 p-4 xl:p-6 shadow-sm hover:shadow-md transition-all duration-300 animate-fade-in"
                  style={{ animationDelay: '200ms' }}
                >
                  <div className="flex items-start justify-between gap-3 mb-2">
                    <p className="text-sm text-gray-500 font-medium">Clientes Atendidos</p>
                    <DateFilterInput compact value={clientesAtendidosData} onChange={setClientesAtendidosData} />
                  </div>
                  <div className="flex items-center justify-between">
                    <p className="text-3xl font-bold text-gray-800">{metrics.clientesAtendidosHoje}</p>
                    <div className="metric-card-icon w-12 h-12 xl:w-14 xl:h-14 bg-success-50 rounded-xl flex items-center justify-center flex-shrink-0">
                      <UserCheck className="w-6 h-6 xl:w-7 xl:h-7 text-success-600" />
                    </div>
                  </div>
                </div>

                <MetricCard
                  title="Comandas em Uso"
                  value={metrics.comandasEmUso}
                  icon={Users}
                  bgColor="bg-warning-50"
                  iconColor="text-warning-600"
                  animationDelay={300}
                />

                <MetricCard
                  title="Tempo Médio"
                  value={formatTempoMedio(metrics.tempoMedioPermanencia)}
                  icon={Clock}
                  bgColor="bg-primary-50"
                  iconColor="text-primary-600"
                  animationDelay={400}
                />
              </div>
            </div>

            {/* Informações Adicionais */}
            <div className="mt-6">
              {/* Card de Taxa de Ocupação */}
              <div className="chart-card bg-white rounded-xl border border-gray-200 p-4 xl:p-6 shadow-sm animate-fade-in" style={{ animationDelay: '500ms' }}>
                <h3 className="text-lg font-semibold text-gray-800 mb-1">Taxa de Ocupação</h3>
                <p className="mb-4 text-sm text-gray-500">
                  Baseada nos cartões físicos ativos em operação.
                </p>

                <div className="space-y-4">
                  <div>
                    <div className="flex items-center justify-between mb-2">
                      <span className="text-sm text-gray-600">Em Uso</span>
                      <span className="text-sm font-semibold text-gray-800">
                        {metrics.comandasEmUso} / {metrics.totalComandas}
                      </span>
                    </div>
                    <div className="w-full bg-gray-200 rounded-full h-2 overflow-hidden">
                      <div 
                        className="bg-warning-500 h-2 rounded-full transition-all duration-500"
                        style={{ 
                          width: `${metrics.totalComandas > 0 ? (metrics.comandasEmUso / metrics.totalComandas * 100) : 0}%` 
                        }}
                      ></div>
                    </div>
                  </div>

                  <div>
                    <div className="flex items-center justify-between mb-2">
                      <span className="text-sm text-gray-600">Livres para uso</span>
                      <span className="text-sm font-semibold text-gray-800">
                        {comandasDisponiveis}
                      </span>
                    </div>
                    <div className="w-full bg-gray-200 rounded-full h-2 overflow-hidden">
                      <div 
                        className="bg-success-500 h-2 rounded-full transition-all duration-500"
                        style={{ 
                          width: `${metrics.totalComandas > 0 ? (comandasDisponiveis / metrics.totalComandas * 100) : 0}%`
                        }}
                      ></div>
                    </div>
                  </div>
                </div>
              </div>

              {/* Resumo do Dia - Implementar em versão futura */}
            </div>

            {/* Gráficos Financeiros - Implementar em versão futura */}
            {/* Faturamento Diário, Evolução Mensal, Ticket Médio por Mês */}

            {/* Gráficos Operacionais */}
            <div className="grid grid-cols-1 xl:grid-cols-2 gap-4 xl:gap-6 mt-4 xl:mt-6">
              {/* Pico de Horário */}
              <div className="animate-fade-in h-full" style={{ animationDelay: '700ms' }}>
                <VerticalBarChart
                  data={metrics.picoHorario
                    .filter(h => h.value > 0)
                    .slice(0, 10)
                    .map(h => ({ label: h.hour, value: h.value }))}
                  title="Pico de Horário (Top 10)"
                  color="#f59e0b"
                  height={320}
                  headerAction={
                    <DateFilterInput
                      value={picoHorarioData}
                      onChange={setPicoHorarioData}
                    />
                  }
                />
              </div>

              {/* Heatmap de Uso */}
              <div className="animate-fade-in h-full" style={{ animationDelay: '800ms' }}>
                <HeatmapUsoComandas
                  data={heatmapUso}
                  headerAction={
                    <DateFilterInput
                      type="week"
                      value={heatmapSemana}
                      onChange={setHeatmapSemana}
                    />
                  }
                />
              </div>
            </div>

            <div className="grid grid-cols-1 xl:grid-cols-2 gap-4 xl:gap-6 mt-4 xl:mt-6">
              {/* Entradas por Dia da Semana */}
              <div className="animate-fade-in h-full" style={{ animationDelay: '900ms' }}>
                <VerticalBarChart
                  data={metrics.entradasPorDiaSemana.map(d => ({ label: d.day, value: d.value }))}
                  title="Entradas por Dia da Semana"
                  color="#9333ea"
                  height={320}
                  headerAction={
                    <DateFilterInput
                      type="week"
                      value={entradasSemana}
                      onChange={setEntradasSemana}
                    />
                  }
                />
              </div>

              {/* Clientes Atendidos por Mês */}
              <div className="animate-fade-in h-full" style={{ animationDelay: '1000ms' }}>
                <LineChart
                  data={metrics.clientesAtendidosPorMes.map(m => ({ label: m.month, value: m.value }))}
                  title="Clientes Atendidos por Mês (Ano Atual)"
                  color="#10b981"
                  height={320}
                />
              </div>
            </div>
          </>
        )}
      </div>
    </div>
  );
}
