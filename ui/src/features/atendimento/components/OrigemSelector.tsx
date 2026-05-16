import { useState } from 'react';
import { CreditCard, Grid3X3, QrCode, ArrowLeft, X } from 'lucide-react';

export type TipoOrigem = 'cartao' | 'mesa' | 'qrcode';

interface OrigemSelectorProps {
  onSelect: (tipo: TipoOrigem) => void;
  onCancel: () => void;
  titulo?: string;
  subtitulo?: string;
}

/**
 * Componente para seleção do tipo de origem da comanda
 * Apresenta as 3 opções de forma visual e intuitiva
 */
export function OrigemSelector({ 
  onSelect, 
  onCancel,
  titulo = 'Selecione a Origem',
  subtitulo = 'Como deseja identificar a comanda?'
}: OrigemSelectorProps) {
  const [hoveredOption, setHoveredOption] = useState<TipoOrigem | null>(null);

  const opcoes = [
    {
      tipo: 'cartao' as TipoOrigem,
      titulo: 'Cartão Físico',
      descricao: 'Número do cartão impresso',
      icon: CreditCard,
      cor: 'primary',
      bgHover: 'hover:bg-primary-50',
      borderHover: 'hover:border-primary-300',
      iconBg: 'bg-primary-100',
      iconColor: 'text-primary-600'
    },
    {
      tipo: 'mesa' as TipoOrigem,
      titulo: 'Mesa',
      descricao: 'Número ou identificador da mesa',
      icon: Grid3X3,
      cor: 'success',
      bgHover: 'hover:bg-success-50',
      borderHover: 'hover:border-success-300',
      iconBg: 'bg-success-100',
      iconColor: 'text-success-600'
    },
    {
      tipo: 'qrcode' as TipoOrigem,
      titulo: 'QR Code',
      descricao: 'Escaneie ou digite o código',
      icon: QrCode,
      cor: 'warning',
      bgHover: 'hover:bg-warning-50',
      borderHover: 'hover:border-warning-300',
      iconBg: 'bg-warning-100',
      iconColor: 'text-warning-600'
    }
  ];

  return (
    <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4 animate-fade-in">
      <div className="bg-white rounded-2xl max-w-2xl w-full shadow-2xl animate-scale-in overflow-hidden">
        {/* Header */}
        <div className="px-6 py-5 border-b border-gray-100 flex items-center justify-between bg-gradient-to-r from-gray-50 to-white">
          <div>
            <h2 className="text-xl font-bold text-gray-800">{titulo}</h2>
            <p className="text-sm text-gray-500 mt-1">{subtitulo}</p>
          </div>
          <button
            onClick={onCancel}
            className="p-2 hover:bg-gray-100 rounded-lg transition-colors"
            title="Fechar"
          >
            <X className="w-5 h-5 text-gray-400" />
          </button>
        </div>

        {/* Opções */}
        <div className="p-6">
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
            {opcoes.map((opcao) => {
              const Icon = opcao.icon;
              const isHovered = hoveredOption === opcao.tipo;

              return (
                <button
                  key={opcao.tipo}
                  onClick={() => onSelect(opcao.tipo)}
                  onMouseEnter={() => setHoveredOption(opcao.tipo)}
                  onMouseLeave={() => setHoveredOption(null)}
                  className={`
                    relative p-6 rounded-xl border-2 border-gray-200 
                    transition-all duration-200 ease-out
                    ${opcao.bgHover} ${opcao.borderHover}
                    focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-${opcao.cor}-500
                    group
                  `}
                >
                  {/* Ícone */}
                  <div className={`
                    w-16 h-16 rounded-xl ${opcao.iconBg} 
                    flex items-center justify-center mx-auto mb-4
                    transition-transform duration-200
                    ${isHovered ? 'scale-110' : 'scale-100'}
                  `}>
                    <Icon className={`w-8 h-8 ${opcao.iconColor}`} />
                  </div>

                  {/* Texto */}
                  <h3 className="text-lg font-semibold text-gray-800 mb-1">
                    {opcao.titulo}
                  </h3>
                  <p className="text-sm text-gray-500">
                    {opcao.descricao}
                  </p>

                  {/* Indicador de seleção */}
                  <div className={`
                    absolute inset-0 rounded-xl border-2 pointer-events-none
                    transition-opacity duration-200
                    ${isHovered ? 'opacity-100 border-' + opcao.cor + '-400' : 'opacity-0'}
                  `} />
                </button>
              );
            })}
          </div>
        </div>

        {/* Footer */}
        <div className="px-6 py-4 border-t border-gray-100 bg-gray-50 flex justify-end">
          <button
            onClick={onCancel}
            className="flex items-center gap-2 px-4 py-2 text-gray-600 hover:text-gray-800 hover:bg-gray-100 rounded-lg transition-colors"
          >
            <ArrowLeft className="w-4 h-4" />
            Voltar
          </button>
        </div>
      </div>
    </div>
  );
}
