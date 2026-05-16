interface RevenueLineChartProps {
  data: Array<{ label: string; value: number }>;
  title: string;
  color?: string;
  height?: number;
}

/**
 * Componente de grafico de linha para valores monetarios (R$)
 * Inclui area preenchida, pontos interativos e indicador de tendencia
 */
export function RevenueLineChart({ data, title, color = '#10b981', height = 320 }: RevenueLineChartProps) {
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
  const padding = 50;
  const svgWidth = 1000;
  const svgHeight = height - 80;
  
  // Calcular pontos da linha (evitar divisao por zero)
  const divisor = data.length > 1 ? data.length - 1 : 1;
  const points = data.map((item, index) => {
    const x = padding + (index * (svgWidth - padding * 2) / divisor);
    const y = padding + (1 - item.value / maxValue) * (svgHeight - padding * 2);
    return { x, y, value: item.value, label: item.label };
  });

  // Criar path com curvas suaves (Cubic Bezier)
  const createSmoothPath = (pts: Array<{ x: number; y: number }>) => {
    if (pts.length < 2) return '';
    
    let path = `M ${pts[0].x} ${pts[0].y}`;
    
    for (let i = 0; i < pts.length - 1; i++) {
      const current = pts[i];
      const next = pts[i + 1];
      const controlX = (current.x + next.x) / 2;
      path += ` C ${controlX} ${current.y}, ${controlX} ${next.y}, ${next.x} ${next.y}`;
    }
    
    return path;
  };

  const pathD = createSmoothPath(points);
  const areaPathD = points.length > 1 
    ? `${pathD} L ${points[points.length - 1].x} ${svgHeight - padding} L ${padding} ${svgHeight - padding} Z`
    : '';

  // Formatar valor em moeda
  const formatCurrency = (value: number): string => {
    return value.toLocaleString('pt-BR', {
      style: 'currency',
      currency: 'BRL',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    });
  };

  // Formatar valor compacto para eixo Y
  const formatCompact = (value: number): string => {
    if (value >= 1000000) return `R$${(value / 1000000).toFixed(1)}M`;
    if (value >= 1000) return `R$${(value / 1000).toFixed(1)}k`;
    return `R$${value.toFixed(0)}`;
  };

  // Calcular tendencia (comparar ultimos 3 meses com 3 anteriores)
  const calcularTendencia = (): { tipo: 'alta' | 'baixa' | 'estavel'; percentual: number } => {
    if (data.length < 6) return { tipo: 'estavel', percentual: 0 };
    
    const ultimos3 = data.slice(-3).reduce((sum, d) => sum + d.value, 0);
    const anteriores3 = data.slice(-6, -3).reduce((sum, d) => sum + d.value, 0);
    
    if (anteriores3 === 0) return { tipo: 'estavel', percentual: 0 };
    
    const variacao = ((ultimos3 - anteriores3) / anteriores3) * 100;
    
    if (variacao > 5) return { tipo: 'alta', percentual: variacao };
    if (variacao < -5) return { tipo: 'baixa', percentual: Math.abs(variacao) };
    return { tipo: 'estavel', percentual: Math.abs(variacao) };
  };

  const tendencia = calcularTendencia();
  const hasData = data.some(d => d.value > 0);

  return (
    <div className="bg-white rounded-xl border border-gray-200 p-6 shadow-sm">
      {/* Header com titulo e indicador de tendencia */}
      <div className="flex items-center justify-between mb-4">
        <h3 className="text-lg font-semibold text-gray-800">{title}</h3>
        
        {hasData && (
          <div className={`flex items-center gap-2 px-3 py-1 rounded-full text-sm font-medium ${
            tendencia.tipo === 'alta' 
              ? 'bg-success-50 text-success-700' 
              : tendencia.tipo === 'baixa'
                ? 'bg-error-50 text-error-700'
                : 'bg-gray-100 text-gray-600'
          }`}>
            {tendencia.tipo === 'alta' && (
              <>
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 7h8m0 0v8m0-8l-8 8-4-4-6 6" />
                </svg>
                <span>+{tendencia.percentual.toFixed(1)}%</span>
              </>
            )}
            {tendencia.tipo === 'baixa' && (
              <>
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 17h8m0 0v-8m0 8l-8-8-4 4-6-6" />
                </svg>
                <span>-{tendencia.percentual.toFixed(1)}%</span>
              </>
            )}
            {tendencia.tipo === 'estavel' && (
              <>
                <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 12h14" />
                </svg>
                <span>Estavel</span>
              </>
            )}
          </div>
        )}
      </div>
      
      {!hasData ? (
        <div className="flex items-center justify-center text-gray-400" style={{ height: `${svgHeight}px` }}>
          <p>Sem dados de faturamento historico</p>
        </div>
      ) : (
        <div className="relative w-full">
          <svg 
            width="100%" 
            height={svgHeight} 
            viewBox={`0 0 ${svgWidth} ${svgHeight}`}
            preserveAspectRatio="none"
            className="overflow-visible"
          >
            {/* Grid lines horizontais */}
            {[0, 0.25, 0.5, 0.75, 1].map((percent, i) => {
              const y = padding + (1 - percent) * (svgHeight - padding * 2);
              const value = maxValue * percent;
              return (
                <g key={i}>
                  <line
                    x1={padding}
                    y1={y}
                    x2={svgWidth - padding}
                    y2={y}
                    stroke="#e5e7eb"
                    strokeWidth="1"
                    strokeDasharray="4,4"
                  />
                  {/* Labels do eixo Y */}
                  <text
                    x={padding - 10}
                    y={y + 4}
                    textAnchor="end"
                    className="text-xs fill-gray-400"
                  >
                    {formatCompact(value)}
                  </text>
                </g>
              );
            })}
            
            {/* Area preenchida */}
            {areaPathD && (
              <path
                d={areaPathD}
                fill={color}
                opacity="0.1"
              />
            )}
            
            {/* Linha principal */}
            <path
              d={pathD}
              stroke={color}
              strokeWidth="3"
              fill="none"
              strokeLinecap="round"
              strokeLinejoin="round"
            />
            
            {/* Pontos interativos */}
            {points.map((point, index) => (
              <g key={index} className="group cursor-pointer">
                {/* Area invisivel para hover */}
                <circle
                  cx={point.x}
                  cy={point.y}
                  r="20"
                  fill="transparent"
                />
                
                {/* Ponto visivel */}
                <circle
                  cx={point.x}
                  cy={point.y}
                  r="6"
                  fill="white"
                  stroke={color}
                  strokeWidth="3"
                  className="group-hover:r-8 transition-all"
                />
                
                {/* Tooltip */}
                <g className="opacity-0 group-hover:opacity-100 transition-opacity pointer-events-none">
                  <rect
                    x={point.x - 60}
                    y={point.y - 55}
                    width="120"
                    height="45"
                    rx="6"
                    fill="#1f2937"
                  />
                  <text
                    x={point.x}
                    y={point.y - 35}
                    textAnchor="middle"
                    className="text-xs fill-white font-bold"
                  >
                    {formatCurrency(point.value)}
                  </text>
                  <text
                    x={point.x}
                    y={point.y - 20}
                    textAnchor="middle"
                    className="text-xs fill-gray-300"
                  >
                    {point.label}
                  </text>
                </g>
              </g>
            ))}
          </svg>
          
          {/* Labels do eixo X */}
          <div className="flex justify-between mt-2 px-12">
            {data.map((item, index) => (
              <span 
                key={index} 
                className="text-xs text-gray-500 transform -rotate-45 origin-top-left"
                style={{ 
                  width: '1px',
                  whiteSpace: 'nowrap'
                }}
              >
                {item.label}
              </span>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
