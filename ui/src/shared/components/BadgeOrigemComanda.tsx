import { CreditCard, UtensilsCrossed, QrCode } from 'lucide-react';
import type { OrigemComanda, TipoOrigemComanda } from '../../features/atendimento/services/comandaService';

interface BadgeOrigemComandaProps {
  origem?: OrigemComanda | null;
  size?: 'sm' | 'md';
  showLabel?: boolean;
}

/**
 * Badge visual para indicar a origem da comanda
 * Cores e icones sutis para nao poluir o visual
 */
export function BadgeOrigemComanda({ origem, size = 'sm', showLabel = true }: BadgeOrigemComandaProps) {
  if (!origem || !origem.tipo) {
    return null;
  }

  const config = getOrigemConfig(origem.tipo);
  const iconSize = size === 'sm' ? 'w-3.5 h-3.5' : 'w-4 h-4';
  const textSize = size === 'sm' ? 'text-xs' : 'text-sm';
  const padding = size === 'sm' ? 'px-2 py-0.5' : 'px-2.5 py-1';

  // Texto do label
  const getLabel = () => {
    if (!showLabel) return null;
    
    if (origem.tipo === 'mesa' && origem.numeroMesa) {
      return `Mesa ${origem.numeroMesa}`;
    }
    if (origem.tipo === 'cartao' && origem.numeroCartao) {
      return `#${String(origem.numeroCartao).padStart(3, '0')}`;
    }
    if (origem.tipo === 'qrcode') {
      return origem.codigoQr ? origem.codigoQr.slice(0, 6) : 'QR';
    }
    return config.label;
  };

  const Icon = config.icon;

  return (
    <div
      className={`
        inline-flex items-center gap-1 rounded-full font-medium
        ${padding} ${config.bgColor} ${config.textColor}
        transition-colors duration-200
      `}
      title={origem.identificador || config.tooltip}
    >
      <Icon className={iconSize} />
      {showLabel && (
        <span className={textSize}>{getLabel()}</span>
      )}
    </div>
  );
}

/**
 * Configuracao visual para cada tipo de origem
 */
function getOrigemConfig(tipo: TipoOrigemComanda) {
  switch (tipo) {
    case 'cartao':
      return {
        icon: CreditCard,
        label: 'Cartao',
        tooltip: 'Cartao Fisico',
        bgColor: 'bg-blue-50',
        textColor: 'text-blue-600',
        borderColor: 'border-blue-200',
      };
    case 'mesa':
      return {
        icon: UtensilsCrossed,
        label: 'Mesa',
        tooltip: 'Mesa',
        bgColor: 'bg-amber-50',
        textColor: 'text-amber-600',
        borderColor: 'border-amber-200',
      };
    case 'qrcode':
      return {
        icon: QrCode,
        label: 'QR Code',
        tooltip: 'QR Code',
        bgColor: 'bg-violet-50',
        textColor: 'text-violet-600',
        borderColor: 'border-violet-200',
      };
    default:
      return {
        icon: CreditCard,
        label: 'Desconhecido',
        tooltip: 'Origem desconhecida',
        bgColor: 'bg-gray-50',
        textColor: 'text-gray-500',
        borderColor: 'border-gray-200',
      };
  }
}

// Export para uso externo
export { getOrigemConfig };
