interface RevenueBarChartProps {
  data: Array<{ label: string; value: number }>;
  title: string;
  color?: string;
  height?: number;
}

/**
 * Componente de grafico de barras verticais para valores monetarios (R$)
 * Otimizado para exibir faturamento diario com muitas barras
 */
export function RevenueBarChart({ data, title, color = '#10b981', height = 320 }: RevenueBarChartProps) {
  // Validacao de dados para evitar erros
  if (!data || data.length === 0) {
    return (
      <div className="bg-white rounded-xl border border-gray-200 p-6 shadow-sm">
        <h3 className="text-lg font-semibold text-gray-800 mb-4">{title}</h3>
        <div className="flex items-center justify-center h-48 text-gray-400">
          Sem dados para exibir
        </div>
      </div>
    );
  }

  const maxValue = Math.max(...data.map(d => d.value), 1);
  const chartHeight = height - 100; // Espaco para titulo, labels e valores

  // Formatar valor em moeda compacta
  const formatCompactCurrency = (value: number): string => {
    if (value >= 1000) {
      return `R$${(value / 1000).toFixed(1)}k`;
    }
    return `R$${value.toFixed(0)}`;
  };

  // Formatar valor completo para tooltip
  const formatFullCurrency = (value: number): string => {
    return value.toLocaleString('pt-BR', {
      style: 'currency',
      currency: 'BRL',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    });
  };

  // Filtrar apenas dias com valor (para nao poluir o grafico)
  const hasAnyValue = data.some(d => d.value > 0);

  return (
    <div className="bg-white rounded-xl border border-gray-200 p-6 shadow-sm">
      <h3 className="text-lg font-semibold text-gray-800 mb-4">{title}</h3>
      
      {!hasAnyValue ? (
        <div className="flex items-center justify-center text-gray-400" style={{ height: `${chartHeight}px` }}>
          <p>Sem dados de faturamento para o mes atual</p>
        </div>
      ) : (
        <>
          {/* Container do grafico com scroll horizontal */}
          <div className="overflow-x-auto">
            <div 
              className="flex items-end gap-1 min-w-max" 
              style={{ height: `${chartHeight}px`, paddingBottom: '30px' }}
            >
              {data.map((item, index) => {
                const barHeight = maxValue > 0 ? (item.value / maxValue) * 100 : 0;
                const isToday = parseInt(item.label) === new Date().getDate();
                
                return (
                  <div 
                    key={index} 
                    className="flex flex-col items-center justify-end"
                    style={{ width: '28px', height: '100%' }}
                  >
                    {/* Barra */}
                    <div className="w-full flex flex-col items-center justify-end flex-1">
                      {item.value > 0 && (
                        <div
                          className={`w-5 rounded-t transition-all duration-300 relative group cursor-pointer ${
                            isToday ? 'ring-2 ring-offset-1 ring-yellow-400' : ''
                          }`}
                          style={{
                            height: `${Math.max(barHeight, 3)}%`,
                            backgroundColor: isToday ? '#f59e0b' : color,
                            minHeight: '8px'
                          }}
                        >
                          {/* Tooltip on hover */}
                          <div className="absolute bottom-full left-1/2 transform -translate-x-1/2 mb-2 bg-gray-800 text-white text-xs px-2 py-1 rounded opacity-0 group-hover:opacity-100 transition-opacity whitespace-nowrap z-10 pointer-events-none">
                            <p className="font-bold">{formatFullCurrency(item.value)}</p>
                            <p className="text-gray-300">Dia {item.label}</p>
                          </div>
                        </div>
                      )}
                      {item.value === 0 && (
                        <div 
                          className="w-5 h-1 bg-gray-200 rounded"
                        />
                      )}
                    </div>
                    
                    {/* Label do dia */}
                    <span className={`text-xs mt-2 ${
                      isToday 
                        ? 'font-bold text-warning-600' 
                        : 'text-gray-500'
                    }`}>
                      {item.label}
                    </span>
                  </div>
                );
              })}
            </div>
          </div>

          {/* Legenda com escala de valores */}
          <div className="flex items-center justify-between mt-4 pt-4 border-t border-gray-100">
            <div className="flex items-center gap-4 text-xs text-gray-500">
              <div className="flex items-center gap-1">
                <div className="w-3 h-3 rounded" style={{ backgroundColor: color }}></div>
                <span>Dias anteriores</span>
              </div>
              <div className="flex items-center gap-1">
                <div className="w-3 h-3 rounded bg-warning-500"></div>
                <span>Hoje</span>
              </div>
            </div>
            <div className="text-xs text-gray-500">
              Maximo: {formatFullCurrency(maxValue)}
            </div>
          </div>
        </>
      )}
    </div>
  );
}
