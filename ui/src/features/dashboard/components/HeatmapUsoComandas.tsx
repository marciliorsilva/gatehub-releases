import type { ReactNode } from 'react';
import type { HeatmapUsoData } from '../services/dashboardService';

interface HeatmapUsoComandasProps {
  data: HeatmapUsoData[];
  headerAction?: ReactNode;
}

const dayOrder = ['Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sab', 'Dom'];
const dayLabels: Record<string, string> = {
  Seg: 'Seg',
  Ter: 'Ter',
  Qua: 'Qua',
  Qui: 'Qui',
  Sex: 'Sex',
  Sab: 'Sab',
  Dom: 'Dom',
};

const hours = Array.from({ length: 24 }, (_, hour) => hour);

const heatmapRanges = [
  {
    label: 'Sem uso',
    description: '0',
    min: 0,
    max: 0,
    backgroundColor: '#F3F4F6',
    borderColor: '#E5E7EB',
    textColor: '#9CA3AF',
  },
  {
    label: 'Baixo',
    description: '1 a 3',
    min: 1,
    max: 3,
    backgroundColor: '#BFDBFE',
    borderColor: '#93C5FD',
    textColor: '#1E3A8A',
  },
  {
    label: 'Moderado',
    description: '4 a 8',
    min: 4,
    max: 8,
    backgroundColor: '#FACC15',
    borderColor: '#EAB308',
    textColor: '#0F172A',
  },
  {
    label: 'Alto',
    description: '9 a 15',
    min: 9,
    max: 15,
    backgroundColor: '#FDBA74',
    borderColor: '#FB923C',
    textColor: '#7C2D12',
  },
  {
    label: 'Pico',
    description: '16+',
    min: 16,
    max: Number.POSITIVE_INFINITY,
    backgroundColor: '#F87171',
    borderColor: '#EF4444',
    textColor: '#7F1D1D',
  },
];

function getHeatmapRange(value: number) {
  return heatmapRanges.find((range) => value >= range.min && value <= range.max) ?? heatmapRanges[0];
}

function getCellStyle(value: number) {
  const range = getHeatmapRange(value);

  return {
    backgroundColor: range.backgroundColor,
    color: range.textColor,
    borderColor: range.borderColor,
  };
}

export function HeatmapUsoComandas({ data, headerAction }: HeatmapUsoComandasProps) {
  const maxValue = Math.max(...data.map((item) => item.valor), 0);
  const hasMovement = maxValue > 0;
  const valuesByKey = new Map(data.map((item) => [`${item.diaSemana}-${item.hora}`, item.valor]));

  return (
    <div className="heatmap-card h-full rounded-xl border border-gray-200 bg-white p-4 xl:p-6 shadow-sm">
      <div className="dashboard-section-title mb-4 xl:mb-5 flex flex-col gap-3 xl:flex-row xl:items-start xl:justify-between">
        <div>
          <h3 className="text-base xl:text-lg font-semibold text-gray-800">Heatmap de Uso</h3>
          <p className="mt-1 text-sm text-gray-500">
            Comandas simultaneamente em uso por dia da semana e horário.
          </p>
        </div>

        {headerAction && <div className="shrink-0">{headerAction}</div>}
      </div>

      <div className="mb-4 flex flex-wrap gap-2">
        {heatmapRanges.map((range) => (
          <div
            key={range.label}
            className="inline-flex items-center gap-2 rounded-full border border-gray-200 bg-gray-50 px-3 py-1.5 text-[11px] text-gray-600"
          >
            <span
              className="h-2.5 w-2.5 rounded-full border"
              style={{ backgroundColor: range.backgroundColor, borderColor: range.borderColor }}
            />
            <span className="font-semibold text-gray-700">{range.label}</span>
            <span className="text-gray-400">({range.description})</span>
          </div>
        ))}
      </div>

      {!hasMovement && (
        <div className="mb-4 rounded-lg border border-dashed border-gray-200 bg-gray-50 px-4 py-3 text-sm text-gray-500">
          Sem movimentação no período selecionado. O mapa será preenchido conforme houver comandas em uso.
        </div>
      )}

      <div className="overflow-x-auto pb-3">
        <div
          className="grid min-w-[860px] gap-1"
          style={{ gridTemplateColumns: '56px repeat(24, minmax(28px, 1fr))' }}
        >
          <div />
          {hours.map((hour) => (
            <div key={hour} className="text-center text-[11px] font-semibold text-gray-400">
              {hour}
            </div>
          ))}

          {dayOrder.map((day) => (
            <div key={day} className="contents">
              <div className="flex h-8 items-center text-xs font-semibold text-gray-600">
                {dayLabels[day]}
              </div>

              {hours.map((hour) => {
                const value = valuesByKey.get(`${day}-${hour}`) ?? 0;
                const label = `${dayLabels[day]} ${String(hour).padStart(2, '0')}:00`;

                return (
                  <div
                    key={`${day}-${hour}`}
                    title={`${label} - ${value} comanda${value === 1 ? '' : 's'} em uso`}
                    aria-label={`${label}: ${value} comandas em uso`}
                    className="flex h-8 items-center justify-center rounded-md border text-[11px] font-semibold transition-transform hover:scale-105 hover:shadow-sm"
                    style={getCellStyle(value)}
                  >
                    {value > 0 ? value : ''}
                  </div>
                );
              })}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
