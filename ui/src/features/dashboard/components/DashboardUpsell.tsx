import { useState, type ElementType } from 'react';
import {
  AlertCircle,
  BarChart3,
  Calendar,
  CheckCircle2,
  Clock,
  Hash,
  Lock,
  LogIn,
  Mail,
  MessageCircle,
  Phone,
  RefreshCw,
  Sparkles,
  TrendingUp,
  UserCheck,
  Users,
} from 'lucide-react';
import { useLicense } from '../../../app/contexts/LicenseContext';

const DASHBOARD_ACTIVATION_FEEDBACK_KEY = 'mh-dashboard-activation-feedback';

/**
 * Componente de upsell para o Dashboard.
 * Exibido quando a feature premium ainda não está ativa na licença.
 */
export function DashboardUpsell() {
  const { checkLicense, isChecking } = useLicense();
  const [feedback, setFeedback] = useState<{ type: 'success' | 'warning'; message: string } | null>(null);

  const fakeMetrics = {
    totalComandas: 150,
    entradasHoje: 87,
    clientesAtendidos: 234,
    comandasEmUso: 42,
    tempoMedio: '18min',
  };

  const beneficios = [
    {
      icon: Clock,
      title: 'Horários de Pico',
      description: 'Identifique os momentos de maior movimento com filtro por data.',
    },
    {
      icon: BarChart3,
      title: 'Heatmap de Uso',
      description: 'Veja dias e horários com maior uso simultâneo de comandas.',
    },
    {
      icon: TrendingUp,
      title: 'Tempo Médio de Atendimento',
      description: 'Otimize a rotatividade de clientes.',
    },
    {
      icon: UserCheck,
      title: 'Clientes Atendidos',
      description: 'Acompanhe o fluxo diário e mensal.',
    },
    {
      icon: Calendar,
      title: 'Entradas por Dia da Semana',
      description: 'Planeje sua equipe com base em dados.',
    },
    {
      icon: Users,
      title: 'Taxa de Ocupação',
      description: 'Monitore o uso das comandas em tempo real.',
    },
  ];

  const handleVerifyActivation = async () => {
    const status = await checkLicense();

    if (status.isLicensed && (status.entitlements?.dashboardPremium ?? status.dashboardEnabled)) {
      const message = 'Dashboard premium ativado com sucesso. O acesso já está disponível.';
      sessionStorage.setItem(DASHBOARD_ACTIVATION_FEEDBACK_KEY, message);
      setFeedback({
        type: 'success',
        message,
      });
      return;
    }

    setFeedback({
      type: 'warning',
      message: status.isLicensed
        ? 'A licença foi atualizada, mas o dashboard premium ainda não está ativo para este cliente.'
        : 'Não foi possível confirmar a ativação do dashboard no momento. Verifique a licença e tente novamente.',
    });
  };

  return (
    <div className="h-full w-full overflow-y-auto bg-gradient-to-br from-gray-50 via-gray-50 to-primary-50/30">
      <div className="space-y-8 p-6">
        <div className="animate-fade-in py-8 text-center">
          <div className="mb-4 inline-flex items-center gap-2 rounded-full bg-primary-100 px-4 py-2 text-sm font-medium text-primary-700">
            <Sparkles className="h-4 w-4" />
            <span>Recurso Premium</span>
          </div>

          <h1 className="mb-4 text-3xl font-bold text-gray-800 md:text-4xl">
            Gestão Inteligente de Comandas
          </h1>

          <p className="mx-auto max-w-2xl text-lg text-gray-600">
            Tome decisões estratégicas baseadas em dados reais. Aumente seu faturamento
            identificando padrões, horários de pico e oportunidades de otimização.
          </p>
        </div>

        <div className="mx-auto max-w-4xl">
          <h2 className="mb-4 text-center text-xl font-semibold text-gray-800">
            O que você terá acesso:
          </h2>

          <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
            {beneficios.map((beneficio, index) => (
              <div
                key={beneficio.title}
                className="animate-fade-in rounded-xl border border-gray-200 bg-white p-5 transition-all duration-300 hover:shadow-md"
                style={{ animationDelay: `${index * 100}ms` }}
              >
                <div className="flex items-start gap-4">
                  <div className="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-lg bg-primary-100">
                    <beneficio.icon className="h-5 w-5 text-primary-600" />
                  </div>
                  <div>
                    <h3 className="mb-1 font-semibold text-gray-800">{beneficio.title}</h3>
                    <p className="text-sm text-gray-500">{beneficio.description}</p>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </div>

        <div className="relative mx-auto max-w-6xl animate-fade-in" style={{ animationDelay: '400ms' }}>
          <h2 className="mb-4 text-center text-xl font-semibold text-gray-800">
            Preview do Dashboard:
          </h2>

          <div className="relative overflow-hidden rounded-2xl border border-gray-200 shadow-lg">
            <div className="pointer-events-none select-none opacity-60 blur-[3px]">
              <div className="bg-gray-50 p-6">
                <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-5">
                  <FakeMetricCard title="Total de Comandas" value={fakeMetrics.totalComandas} icon={Hash} bgColor="bg-blue-50" iconColor="text-blue-600" />
                  <FakeMetricCard title="Entradas Hoje" value={fakeMetrics.entradasHoje} icon={LogIn} bgColor="bg-purple-50" iconColor="text-purple-600" />
                  <FakeMetricCard title="Clientes Atendidos" value={fakeMetrics.clientesAtendidos} icon={UserCheck} bgColor="bg-green-50" iconColor="text-green-600" />
                  <FakeMetricCard title="Comandas em Uso" value={fakeMetrics.comandasEmUso} icon={Users} bgColor="bg-amber-50" iconColor="text-amber-600" />
                  <FakeMetricCard title="Tempo Médio" value={fakeMetrics.tempoMedio} icon={Clock} bgColor="bg-primary-50" iconColor="text-primary-600" />
                </div>

                <div className="mt-6 rounded-xl border border-gray-200 bg-white p-6">
                  <h3 className="mb-4 text-lg font-semibold text-gray-800">Taxa de Ocupação</h3>
                  <div className="space-y-4">
                    <FakeProgress label="Em Uso" value="42 / 150" width="28%" color="bg-amber-500" />
                    <FakeProgress label="Disponíveis" value="108" width="72%" color="bg-green-500" />
                  </div>
                </div>

                <div className="mt-6 grid grid-cols-1 gap-6 lg:grid-cols-2">
                  <FakeChartCard title="Pico de Horário (Top 10)" />
                  <FakeHeatmapCard />
                </div>

                <div className="mt-6 grid grid-cols-1 gap-6 lg:grid-cols-2">
                  <FakeChartCard title="Entradas por Dia da Semana" />
                  <FakeLineChartCard title="Clientes Atendidos por Mês" />
                </div>
              </div>
            </div>

            <div className="absolute inset-0 flex items-center justify-center bg-gray-900/40 backdrop-blur-[1px]">
              <div className="mx-4 max-w-md rounded-2xl border border-gray-200 bg-white/95 p-8 text-center shadow-2xl">
                <div className="mx-auto mb-4 flex h-16 w-16 items-center justify-center rounded-full bg-primary-100">
                  <Lock className="h-8 w-8 text-primary-600" />
                </div>
                <h3 className="mb-2 text-xl font-bold text-gray-800">
                  Disponível na Versão Completa
                </h3>
                <p className="mb-6 text-gray-600">
                  Desbloqueie métricas avançadas e tome decisões baseadas em dados reais do seu negócio.
                </p>

                <div className="space-y-3">
                  {feedback && (
                    <div
                      className={`rounded-xl border px-4 py-3 text-sm ${
                        feedback.type === 'success'
                          ? 'border-green-200 bg-green-50 text-green-800'
                          : 'border-amber-200 bg-amber-50 text-amber-800'
                      }`}
                    >
                      <div className="flex items-start gap-2">
                        {feedback.type === 'success' ? (
                          <CheckCircle2 className="mt-0.5 h-4 w-4 flex-shrink-0" />
                        ) : (
                          <AlertCircle className="mt-0.5 h-4 w-4 flex-shrink-0" />
                        )}
                        <span>{feedback.message}</span>
                      </div>
                    </div>
                  )}

                  <button
                    type="button"
                    onClick={handleVerifyActivation}
                    disabled={isChecking}
                    className="mx-auto inline-flex items-center justify-center gap-2 rounded-lg border border-gray-200 bg-white px-4 py-2 text-sm font-medium text-gray-700 shadow-sm transition-colors hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-60"
                  >
                    <RefreshCw className={`h-4 w-4 text-primary-600 ${isChecking ? 'animate-spin' : ''}`} />
                    <span>{isChecking ? 'Verificando ativação...' : 'Verificar ativação do dashboard'}</span>
                  </button>

                  <p className="text-xs text-gray-400">
                    Use após a ativação pelo suporte para atualizar sua licença online sem reiniciar o sistema.
                  </p>

                  <p className="text-sm font-medium text-gray-500">
                    Entre em contato com o suporte para ativar:
                  </p>

                  <div className="flex flex-col justify-center gap-2 sm:flex-row">
                    <a
                      href="mailto:marcelomhacesso@gmail.com"
                      className="inline-flex items-center justify-center gap-2 rounded-lg bg-primary-500 px-4 py-2.5 text-sm font-medium text-gray-900 transition-colors hover:bg-primary-600"
                    >
                      <Mail className="h-4 w-4" />
                      <span>marcelomhacesso@gmail.com</span>
                    </a>
                  </div>

                  <div className="flex items-center justify-center gap-4 text-sm text-gray-500">
                    <span className="flex items-center gap-1">
                      <Phone className="h-4 w-4" />
                      +55 81 97116-2817
                    </span>
                    <span className="flex items-center gap-1">
                      <MessageCircle className="h-4 w-4" />
                      WhatsApp
                    </span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>

        <div className="animate-fade-in py-4 text-center text-sm text-gray-500" style={{ animationDelay: '600ms' }}>
          <p>
            Upgrade disponível •{' '}
            <a href="mailto:marcelomhacesso@gmail.com" className="text-primary-600 hover:underline">
              Fale conosco
            </a>
          </p>
        </div>
      </div>
    </div>
  );
}

interface FakeMetricCardProps {
  title: string;
  value: number | string;
  icon: ElementType;
  bgColor: string;
  iconColor: string;
}

function FakeMetricCard({ title, value, icon: Icon, bgColor, iconColor }: FakeMetricCardProps) {
  return (
    <div className="rounded-xl border border-gray-200 bg-white p-4 shadow-sm">
      <div className="flex items-center justify-between">
        <div className="flex-1">
          <p className="mb-1 text-xs font-medium text-gray-500">{title}</p>
          <p className="text-2xl font-bold text-gray-800">{value}</p>
        </div>
        <div className={`flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-lg ${bgColor}`}>
          <Icon className={`h-5 w-5 ${iconColor}`} />
        </div>
      </div>
    </div>
  );
}

function FakeProgress({ label, value, width, color }: { label: string; value: string; width: string; color: string }) {
  return (
    <div>
      <div className="mb-2 flex items-center justify-between">
        <span className="text-sm text-gray-600">{label}</span>
        <span className="text-sm font-semibold text-gray-800">{value}</span>
      </div>
      <div className="h-2 w-full rounded-full bg-gray-200">
        <div className={`h-2 rounded-full ${color}`} style={{ width }} />
      </div>
    </div>
  );
}

function FakeChartCard({ title }: { title: string }) {
  return (
    <div className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
      <h4 className="mb-4 text-sm font-semibold text-gray-800">{title}</h4>
      <div className="flex h-32 items-end justify-between gap-2">
        {[40, 65, 45, 80, 55, 70, 90].map((height, index) => (
          <div
            key={index}
            className="flex-1 rounded-t bg-gradient-to-t from-primary-500 to-primary-300"
            style={{ height: `${height}%` }}
          />
        ))}
      </div>
      <div className="mt-2 flex justify-between text-xs text-gray-400">
        <span>Seg</span>
        <span>Ter</span>
        <span>Qua</span>
        <span>Qui</span>
        <span>Sex</span>
        <span>Sab</span>
        <span>Dom</span>
      </div>
    </div>
  );
}

function FakeHeatmapCard() {
  const values = [
    0, 1, 2, 4, 8, 12, 18,
    0, 0, 3, 5, 9, 14, 20,
    1, 2, 4, 7, 11, 16, 13,
  ];

  const getColor = (value: number) => {
    if (value === 0) return '#F3F4F6';
    if (value <= 3) return '#BFDBFE';
    if (value <= 8) return '#FACC15';
    if (value <= 15) return '#FDBA74';
    return '#F87171';
  };

  return (
    <div className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
      <h4 className="mb-4 text-sm font-semibold text-gray-800">Heatmap de Uso</h4>
      <div className="grid grid-cols-7 gap-1">
        {values.map((value, index) => (
          <div
            key={index}
            className="h-7 rounded-md border border-white/70"
            style={{ backgroundColor: getColor(value) }}
          />
        ))}
      </div>
      <div className="mt-3 flex items-center justify-between text-xs text-gray-400">
        <span>Sem uso</span>
        <span>Baixo</span>
        <span>Pico</span>
      </div>
    </div>
  );
}

function FakeLineChartCard({ title }: { title: string }) {
  return (
    <div className="rounded-xl border border-gray-200 bg-white p-6 shadow-sm">
      <h4 className="mb-4 text-sm font-semibold text-gray-800">{title}</h4>
      <div className="relative h-32">
        <svg className="h-full w-full" viewBox="0 0 300 100" preserveAspectRatio="none">
          <path
            d="M0,80 L30,60 L60,70 L90,40 L120,50 L150,30 L180,45 L210,25 L240,35 L270,20 L300,30"
            fill="none"
            stroke="#10b981"
            strokeWidth="3"
            strokeLinecap="round"
            strokeLinejoin="round"
          />
          <path
            d="M0,80 L30,60 L60,70 L90,40 L120,50 L150,30 L180,45 L210,25 L240,35 L270,20 L300,30 L300,100 L0,100 Z"
            fill="url(#dashboardPremiumGradient)"
            opacity="0.2"
          />
          <defs>
            <linearGradient id="dashboardPremiumGradient" x1="0%" y1="0%" x2="0%" y2="100%">
              <stop offset="0%" stopColor="#10b981" />
              <stop offset="100%" stopColor="#10b981" stopOpacity="0" />
            </linearGradient>
          </defs>
        </svg>
      </div>
      <div className="mt-2 flex justify-between text-xs text-gray-400">
        <span>Jan</span>
        <span>Fev</span>
        <span>Mar</span>
        <span>Abr</span>
        <span>Mai</span>
        <span>Jun</span>
        <span>Jul</span>
        <span>Ago</span>
        <span>Set</span>
        <span>Out</span>
        <span>Nov</span>
        <span>Dez</span>
      </div>
    </div>
  );
}
