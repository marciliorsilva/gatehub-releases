import { CreditCard, UtensilsCrossed, QrCode } from 'lucide-react';

export type TipoOrigem = 'cartao' | 'mesa' | 'qrcode';

interface AcoesRapidasAberturaProps {
  onSelect: (tipo: TipoOrigem) => void;
  disabled?: boolean;
  loading?: boolean;
}

/**
 * Componente de Acoes Rapidas para Abertura de Comandas
 * Layout horizontal, botoes grandes, touch-friendly
 * Cartao Fisico e a acao principal (destaque visual)
 */
export function AcoesRapidasAbertura({ onSelect, disabled, loading }: AcoesRapidasAberturaProps) {
  const acoes = [
    {
      tipo: 'cartao' as TipoOrigem,
      label: 'Cartao Fisico',
      sublabel: 'Acao principal',
      icon: CreditCard,
      isPrimary: true,
      bgColor: 'bg-primary-500 hover:bg-primary-600',
      iconBg: 'bg-primary-400',
      textColor: 'text-white',
      sublabelColor: 'text-primary-200',
    },
    {
      tipo: 'mesa' as TipoOrigem,
      label: 'Mesa',
      sublabel: 'Por numero',
      icon: UtensilsCrossed,
      isPrimary: false,
      bgColor: 'bg-white hover:bg-gray-50 border-2 border-gray-200 hover:border-primary-300',
      iconBg: 'bg-amber-100',
      textColor: 'text-gray-800',
      sublabelColor: 'text-gray-500',
      iconColor: 'text-amber-600',
    },
    {
      tipo: 'qrcode' as TipoOrigem,
      label: 'QR Code',
      sublabel: 'Escanear',
      icon: QrCode,
      isPrimary: false,
      bgColor: 'bg-white hover:bg-gray-50 border-2 border-gray-200 hover:border-primary-300',
      iconBg: 'bg-violet-100',
      textColor: 'text-gray-800',
      sublabelColor: 'text-gray-500',
      iconColor: 'text-violet-600',
    },
  ];

  return (
    <div className="flex items-stretch gap-3">
      {acoes.map((acao) => {
        const Icon = acao.icon;
        
        return (
          <button
            key={acao.tipo}
            onClick={() => onSelect(acao.tipo)}
            disabled={disabled || loading}
            className={`
              relative flex items-center gap-3 px-5 py-4 rounded-xl font-medium
              transition-all duration-200 shadow-md hover:shadow-lg
              disabled:opacity-50 disabled:cursor-not-allowed
              hover:-translate-y-0.5 active:translate-y-0 active:scale-[0.98]
              ${acao.bgColor}
              ${acao.isPrimary ? 'min-w-[180px]' : 'min-w-[140px]'}
            `}
          >
            {/* Icone */}
            <div className={`
              w-11 h-11 rounded-lg flex items-center justify-center flex-shrink-0
              ${acao.isPrimary ? acao.iconBg : acao.iconBg}
            `}>
              <Icon className={`w-6 h-6 ${acao.isPrimary ? 'text-white' : acao.iconColor}`} />
            </div>
            
            {/* Texto */}
            <div className="text-left">
              <span className={`block text-sm font-semibold ${acao.textColor}`}>
                {acao.label}
              </span>
              <span className={`block text-xs ${acao.sublabelColor}`}>
                {acao.sublabel}
              </span>
            </div>

            {/* Indicador de acao principal */}
            {acao.isPrimary && (
              <div className="absolute -top-1 -right-1 w-3 h-3 bg-green-400 rounded-full border-2 border-white shadow animate-pulse" />
            )}

            {/* Loading state */}
            {loading && (
              <div className="absolute inset-0 flex items-center justify-center bg-white/50 rounded-xl">
                <div className="w-5 h-5 border-2 border-primary-500 border-t-transparent rounded-full animate-spin" />
              </div>
            )}
          </button>
        );
      })}
    </div>
  );
}
