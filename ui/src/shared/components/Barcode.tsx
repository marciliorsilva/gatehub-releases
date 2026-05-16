import { useMemo } from 'react';

interface BarcodeProps {
  value: string | number;
  height?: number;
  className?: string;
}

/**
 * Componente de código de barras visual
 * Gera um padrão de barras realista alternando espessuras (finas, médias e grossas)
 * Simula uma comanda física real
 */
export function Barcode({ value, height = 60, className = '' }: BarcodeProps) {
  // Converter valor para string e garantir que tem conteúdo
  const barcodeValue = String(value).padStart(6, '0');
  
  // Gerar padrão de barras com espessuras variadas
  const bars = useMemo(() => {
    const pattern: { width: 'thin' | 'medium' | 'thick'; isBlack: boolean }[] = [];
    
    // Barra inicial (guarda de início) - fina
    pattern.push({ width: 'thin', isBlack: true });
    pattern.push({ width: 'thin', isBlack: false });
    pattern.push({ width: 'thin', isBlack: true });
    
    // Espaço
    pattern.push({ width: 'thin', isBlack: false });
    
    // Converter cada dígito em barras com espessuras variadas
    for (let i = 0; i < barcodeValue.length; i++) {
      const digit = parseInt(barcodeValue[i]);
      
      // Padrões de codificação com espessuras variadas (thin, medium, thick)
      // Cada dígito gera barras alternando espessuras para criar padrão visual rico
      const patterns: { width: 'thin' | 'medium' | 'thick'; isBlack: boolean }[][] = [
        // 0
        [
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'thick', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 1
        [
          { width: 'thick', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'medium', isBlack: false },
        ],
        // 2
        [
          { width: 'thin', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'thick', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 3
        [
          { width: 'thick', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 4
        [
          { width: 'thin', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thick', isBlack: false },
          { width: 'thick', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 5
        [
          { width: 'thick', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'medium', isBlack: false },
        ],
        // 6
        [
          { width: 'thin', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'thick', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 7
        [
          { width: 'medium', isBlack: true },
          { width: 'thick', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 8
        [
          { width: 'thin', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'thick', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
        // 9
        [
          { width: 'medium', isBlack: true },
          { width: 'thin', isBlack: false },
          { width: 'medium', isBlack: true },
          { width: 'medium', isBlack: false },
          { width: 'thin', isBlack: true },
          { width: 'thin', isBlack: false },
        ],
      ];
      
      const digitPattern = patterns[digit];
      
      // Adicionar barras do dígito
      digitPattern.forEach((bar) => {
        pattern.push(bar);
      });
      
      // Separador fino entre dígitos
      if (i < barcodeValue.length - 1) {
        pattern.push({ width: 'thin', isBlack: false });
      }
    }
    
    // Espaço antes da guarda final
    pattern.push({ width: 'thin', isBlack: false });
    
    // Barra final (guarda de fim) - fina
    pattern.push({ width: 'thin', isBlack: true });
    pattern.push({ width: 'thin', isBlack: false });
    pattern.push({ width: 'thin', isBlack: true });
    
    return pattern;
  }, [barcodeValue]);
  
  // Mapear espessuras para pixels
  const widthMap = {
    thin: 2,
    medium: 4,
    thick: 6,
  };
  
  return (
    <div className={`flex flex-col items-center ${className}`}>
      {/* Container das barras com padding lateral e fundo cinza claro */}
      <div
        className="flex items-center justify-center bg-gray-50 px-4 py-3 rounded w-full border border-gray-200"
        style={{
          height: `${height}px`,
        }}
      >
        <div className="flex items-stretch justify-center bg-white px-2" style={{ height: '85%' }}>
          {bars.map((bar, index) => (
            <div
              key={index}
              style={{
                width: `${widthMap[bar.width]}px`,
                height: '100%',
                backgroundColor: bar.isBlack ? '#000000' : '#FFFFFF',
                flexShrink: 0,
              }}
            />
          ))}
        </div>
      </div>
      
      {/* Texto do código embaixo */}
      <div className="mt-1.5 text-xs font-mono font-bold text-gray-700 tracking-[0.3em]">
        {barcodeValue}
      </div>
    </div>
  );
}
