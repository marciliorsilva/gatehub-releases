import type { ReactNode } from 'react';

interface VerticalBarChartProps {
  data: Array<{ label: string; value: number }>;
  title: string;
  color?: string;
  height?: number;
  headerAction?: ReactNode;
}

function ChartHeader({ title, headerAction }: { title: string; headerAction?: ReactNode }) {
  return (
    <div className="dashboard-section-title mb-4 xl:mb-6 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
      <h3 className="text-base xl:text-lg font-semibold text-gray-800">{title}</h3>
      {headerAction && <div className="shrink-0">{headerAction}</div>}
    </div>
  );
}

/**
 * Componente de grafico de barras verticais
 */
export function VerticalBarChart({ data, title, color = '#9333ea', height = 280, headerAction }: VerticalBarChartProps) {
  // Validacao de dados para evitar erros
  if (!data || data.length === 0) {
    return (
      <div className="chart-card flex h-full flex-col rounded-xl border border-gray-200 bg-white p-4 xl:p-6 shadow-sm">
        <ChartHeader title={title} headerAction={headerAction} />
        <div className="flex flex-1 items-center justify-center text-gray-400">
          Sem dados para exibir
        </div>
      </div>
    );
  }

  const maxValue = Math.max(...data.map(d => d.value), 1);
  const chartHeight = height - 80; // Espaco para titulo e labels

  return (
    <div className="chart-card flex h-full flex-col rounded-xl border border-gray-200 bg-white p-4 xl:p-6 shadow-sm">
      <ChartHeader title={title} headerAction={headerAction} />
      
      <div className="flex flex-1 items-end justify-around gap-2" style={{ minHeight: `${chartHeight}px` }}>
        {data.map((item, index) => {
          const barHeight = (item.value / maxValue) * 100;
          
          return (
            <div key={index} className="flex flex-col items-center gap-2 flex-1">
              {/* Valor acima da barra */}
              {item.value > 0 && (
                <span className="text-xs font-bold text-gray-700 mb-1">
                  {item.value}
                </span>
              )}
              
              {/* Barra */}
              <div className="w-full flex items-end" style={{ height: '100%' }}>
                <div
                  className="w-full rounded-t-lg transition-all duration-500 relative group"
                  style={{
                    height: `${barHeight}%`,
                    backgroundColor: color,
                    minHeight: item.value > 0 ? '20px' : '0'
                  }}
                >
                  {/* Tooltip on hover */}
                  <div className="absolute -top-8 left-1/2 transform -translate-x-1/2 bg-gray-800 text-white text-xs px-2 py-1 rounded opacity-0 group-hover:opacity-100 transition-opacity whitespace-nowrap">
                    {item.value}
                  </div>
                </div>
              </div>
              
              {/* Label */}
              <span className="text-sm font-medium text-gray-600 mt-2">
                {item.label}
              </span>
            </div>
          );
        })}
      </div>
    </div>
  );
}
