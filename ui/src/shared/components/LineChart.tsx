interface LineChartProps {
  data: Array<{ label: string; value: number }>;
  title: string;
  color?: string;
  height?: number;
}

/**
 * Componente de gráfico de linha com curvas suaves usando SVG
 */
export function LineChart({ data, title, color = '#10b981', height = 300 }: LineChartProps) {
  // Validação de dados para evitar erros
  if (!data || data.length === 0) {
    return (
      <div className="chart-card bg-white rounded-xl border border-gray-200 p-4 xl:p-6 shadow-sm">
        <h3 className="text-base xl:text-lg font-semibold text-gray-800 mb-4">{title}</h3>
        <div className="flex items-center justify-center h-48 text-gray-400">
          Sem dados para exibir
        </div>
      </div>
    );
  }

  const maxValue = Math.max(...data.map(d => d.value), 1);
  const padding = 40;
  const svgWidth = 1000; // Largura fixa para cálculos
  const svgHeight = height - 60; // Espaço para labels
  
  // Calcular pontos da linha (evitar divisão por zero)
  const divisor = data.length > 1 ? data.length - 1 : 1;
  const points = data.map((item, index) => {
    const x = padding + (index * (svgWidth - padding * 2) / divisor);
    const y = padding + (1 - item.value / maxValue) * (svgHeight - padding * 2);
    return { x, y, value: item.value };
  });

  // Criar path com curvas suaves (Quadratic Bezier)
  const createSmoothPath = (points: Array<{ x: number; y: number }>) => {
    if (points.length < 2) return '';
    
    let path = `M ${points[0].x} ${points[0].y}`;
    
    for (let i = 0; i < points.length - 1; i++) {
      const current = points[i];
      const next = points[i + 1];
      
      // Ponto de controle para curva suave
      const controlX = (current.x + next.x) / 2;
      const controlY1 = current.y;
      const controlY2 = next.y;
      
      // Curva suave usando Cubic Bezier
      path += ` C ${controlX} ${controlY1}, ${controlX} ${controlY2}, ${next.x} ${next.y}`;
    }
    
    return path;
  };

  const pathD = createSmoothPath(points);

  // Criar path da área preenchida
  const areaPathD = `${pathD} L ${points[points.length - 1].x} ${svgHeight - padding} L ${padding} ${svgHeight - padding} Z`;

  return (
    <div className="chart-card bg-white rounded-xl border border-gray-200 p-4 xl:p-6 shadow-sm">
      <h3 className="text-base xl:text-lg font-semibold text-gray-800 mb-4">{title}</h3>
      
      <div className="relative w-full">
        {/* SVG com viewBox para responsividade */}
        <svg 
          width="100%" 
          height={svgHeight} 
          viewBox={`0 0 ${svgWidth} ${svgHeight}`}
          preserveAspectRatio="none"
          className="overflow-visible"
        >
          {/* Grid lines */}
          {[0, 0.25, 0.5, 0.75, 1].map((percent, i) => {
            const y = padding + (1 - percent) * (svgHeight - padding * 2);
            return (
              <line
                key={i}
                x1={padding}
                y1={y}
                x2={svgWidth - padding}
                y2={y}
                stroke="#e5e7eb"
                strokeWidth="1"
                strokeDasharray="4,4"
              />
            );
          })}
          
          {/* Área preenchida */}
          <path
            d={areaPathD}
            fill={color}
            opacity="0.1"
          />
          
          {/* Linha principal com curva suave */}
          <path
            d={pathD}
            stroke={color}
            strokeWidth="3"
            fill="none"
            strokeLinecap="round"
            strokeLinejoin="round"
          />
          
          {/* Pontos */}
          {points.map((point, index) => (
            <g key={index}>
              <circle
                cx={point.x}
                cy={point.y}
                r="6"
                fill="white"
                stroke={color}
                strokeWidth="3"
              />
              {point.value > 0 && (
                <text
                  x={point.x}
                  y={point.y - 15}
                  textAnchor="middle"
                  className="text-sm font-bold fill-gray-700"
                >
                  {point.value}
                </text>
              )}
            </g>
          ))}
        </svg>
        
        {/* Labels do eixo X */}
        <div className="flex justify-between mt-3 px-10">
          {data.map((item, index) => (
            <span
              key={index}
              className="text-sm text-gray-600 font-medium"
            >
              {item.label}
            </span>
          ))}
        </div>
      </div>
    </div>
  );
}
