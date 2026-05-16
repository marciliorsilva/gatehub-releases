import { useState, useEffect, useRef, useCallback } from 'react';
import { UtensilsCrossed, X, Loader2, CheckCircle, AlertCircle, RefreshCw } from 'lucide-react';
import { comandaService, type MesaDisponivel } from '../services/comandaService';
import { logger } from '../../../shared/services/loggerService';

interface SelecaoMesaRapidaProps {
  usuarioId: number;
  anchorPosition?: { top: number; right: number };
  onSuccess: (resultado: { usoId: number; mensagem: string; numeroMesa: number }) => void;
  onError: (erro: string) => void;
  onClose: () => void;
}

type EstadoSelecao = 'carregando' | 'selecionando' | 'processando' | 'sucesso' | 'erro';

/**
 * Componente Popover para selecao rapida de mesa
 * Exibe grid de mesas livres - um clique abre a comanda
 * Otimizado para velocidade operacional em PDV
 */
export function SelecaoMesaRapida({
  usuarioId,
  anchorPosition,
  onSuccess,
  onError,
  onClose
}: SelecaoMesaRapidaProps) {
  const [estado, setEstado] = useState<EstadoSelecao>('carregando');
  const [mesas, setMesas] = useState<MesaDisponivel[]>([]);
  const [mesaSelecionada, setMesaSelecionada] = useState<number | null>(null);
  const [mensagem, setMensagem] = useState('');
  const popoverRef = useRef<HTMLDivElement>(null);

  // Carregar mesas ao montar
  useEffect(() => {
    carregarMesas();
  }, []);

  // Fechar ao clicar fora
  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (popoverRef.current && !popoverRef.current.contains(e.target as Node)) {
        if (estado === 'selecionando' || estado === 'carregando') {
          onClose();
        }
      }
    };

    // Fechar com ESC
    const handleEsc = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        onClose();
      }
    };

    document.addEventListener('mousedown', handleClickOutside);
    document.addEventListener('keydown', handleEsc);
    
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      document.removeEventListener('keydown', handleEsc);
    };
  }, [estado, onClose]);

  const carregarMesas = async () => {
    try {
      setEstado('carregando');
      const lista = await comandaService.listarMesasDisponiveis();
      setMesas(lista);
      setEstado('selecionando');
    } catch (error: any) {
      logger.error('Erro ao carregar mesas', 'SelecaoMesaRapida', error instanceof Error ? error : undefined);
      setMensagem(error.message || 'Erro ao carregar mesas');
      setEstado('erro');
    }
  };

  const handleSelecionarMesa = useCallback(async (mesa: MesaDisponivel) => {
    setEstado('processando');
    setMesaSelecionada(mesa.numeroMesa);

    try {
      const resultado = await comandaService.abrirPorMesa(mesa.numeroMesa, usuarioId);
      
      setEstado('sucesso');
      setMensagem(`Mesa ${mesa.numeroMesa} aberta!`);

      // Callback de sucesso apos breve delay para feedback visual
      setTimeout(() => {
        onSuccess({
          usoId: resultado.usoId,
          mensagem: resultado.mensagem,
          numeroMesa: mesa.numeroMesa
        });
      }, 600);

    } catch (error: any) {
      setEstado('erro');
      setMensagem(error.message || 'Erro ao abrir comanda');
      
      // Reset apos erro
      setTimeout(() => {
        setEstado('selecionando');
        setMesaSelecionada(null);
        setMensagem('');
      }, 2000);
    }
  }, [usuarioId, onSuccess]);

  // Estilos baseados no estado
  const getHeaderStyle = () => {
    switch (estado) {
      case 'sucesso': return 'bg-green-500';
      case 'erro': return 'bg-red-500';
      case 'processando': return 'bg-primary-500';
      default: return 'bg-amber-500';
    }
  };

  return (
    <div 
      ref={popoverRef}
      className="absolute z-50 animate-slide-in-right"
      style={{
        top: anchorPosition?.top ?? 0,
        right: anchorPosition?.right ?? 0,
      }}
    >
      {/* Popover Card */}
      <div className="bg-white rounded-2xl shadow-2xl border border-gray-200 overflow-hidden w-80">
        {/* Header colorido */}
        <div className={`${getHeaderStyle()} px-4 py-3 flex items-center justify-between transition-colors duration-200`}>
          <div className="flex items-center gap-3">
            {estado === 'processando' ? (
              <Loader2 className="w-5 h-5 text-white animate-spin" />
            ) : estado === 'sucesso' ? (
              <CheckCircle className="w-5 h-5 text-white" />
            ) : estado === 'erro' ? (
              <AlertCircle className="w-5 h-5 text-white" />
            ) : (
              <UtensilsCrossed className="w-5 h-5 text-white" />
            )}
            <span className="font-semibold text-white">
              {estado === 'processando' ? 'Abrindo...' :
               estado === 'sucesso' ? 'Sucesso!' :
               estado === 'erro' ? 'Erro' :
               'Selecionar Mesa'}
            </span>
          </div>
          
          <button
            onClick={onClose}
            className="p-1 rounded-lg text-white/80 hover:text-white hover:bg-white/20 transition-colors"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        {/* Conteudo */}
        <div className="p-4">
          {/* Loading */}
          {estado === 'carregando' && (
            <div className="flex flex-col items-center justify-center py-8">
              <Loader2 className="w-8 h-8 animate-spin text-amber-500 mb-3" />
              <p className="text-sm text-gray-500">Carregando mesas...</p>
            </div>
          )}

          {/* Erro ao carregar */}
          {estado === 'erro' && mesas.length === 0 && (
            <div className="flex flex-col items-center justify-center py-6">
              <AlertCircle className="w-10 h-10 text-red-400 mb-3" />
              <p className="text-sm text-red-600 text-center mb-3">{mensagem}</p>
              <button
                onClick={carregarMesas}
                className="flex items-center gap-2 px-4 py-2 bg-gray-100 text-gray-700 rounded-lg hover:bg-gray-200 transition-colors"
              >
                <RefreshCw className="w-4 h-4" />
                Tentar novamente
              </button>
            </div>
          )}

          {/* Nenhuma mesa disponivel */}
          {estado === 'selecionando' && mesas.length === 0 && (
            <div className="flex flex-col items-center justify-center py-6">
              <UtensilsCrossed className="w-10 h-10 text-gray-300 mb-3" />
              <p className="text-sm text-gray-500 text-center">Nenhuma mesa disponivel</p>
              <p className="text-xs text-gray-400 text-center mt-1">Todas as mesas estao ocupadas</p>
            </div>
          )}

          {/* Grid de mesas */}
          {(estado === 'selecionando' || estado === 'processando' || estado === 'sucesso' || (estado === 'erro' && mesas.length > 0)) && mesas.length > 0 && (
            <>
              <p className="text-xs text-gray-500 mb-3">
                {mesas.length} mesa{mesas.length > 1 ? 's' : ''} disponivel{mesas.length > 1 ? 'is' : ''}
              </p>
              
              <div className="grid grid-cols-4 gap-2 max-h-64 overflow-y-auto">
                {mesas.map((mesa) => {
                  const isSelected = mesaSelecionada === mesa.numeroMesa;
                  const isDisabled = estado === 'processando' || estado === 'sucesso';
                  
                  return (
                    <button
                      key={mesa.id}
                      onClick={() => handleSelecionarMesa(mesa)}
                      disabled={isDisabled}
                      className={`
                        relative aspect-square rounded-xl flex flex-col items-center justify-center
                        transition-all duration-200 font-bold text-lg
                        ${isSelected && estado === 'sucesso'
                          ? 'bg-green-500 text-white scale-110 shadow-lg'
                          : isSelected && estado === 'processando'
                          ? 'bg-primary-500 text-white animate-pulse'
                          : isSelected && estado === 'erro'
                          ? 'bg-red-500 text-white'
                          : 'bg-amber-50 text-amber-700 hover:bg-amber-100 hover:scale-105 active:scale-95'
                        }
                        ${isDisabled && !isSelected ? 'opacity-50 cursor-not-allowed' : 'cursor-pointer'}
                      `}
                    >
                      <span className="text-xl">{mesa.numeroMesa}</span>
                      {isSelected && estado === 'processando' && (
                        <Loader2 className="w-4 h-4 animate-spin absolute top-1 right-1" />
                      )}
                      {isSelected && estado === 'sucesso' && (
                        <CheckCircle className="w-4 h-4 absolute top-1 right-1" />
                      )}
                    </button>
                  );
                })}
              </div>
            </>
          )}

          {/* Mensagem de sucesso */}
          {estado === 'sucesso' && (
            <div className="mt-3 p-2 bg-green-50 rounded-lg text-center">
              <p className="text-sm text-green-700 font-medium">{mensagem}</p>
            </div>
          )}

          {/* Mensagem de erro (com mesas) */}
          {estado === 'erro' && mesas.length > 0 && (
            <div className="mt-3 p-2 bg-red-50 rounded-lg text-center">
              <p className="text-sm text-red-700">{mensagem}</p>
            </div>
          )}
        </div>

        {/* Footer com dica */}
        {estado === 'selecionando' && (
          <div className="px-4 py-2 bg-gray-50 border-t border-gray-100">
            <p className="text-xs text-gray-400 text-center">
              Clique em uma mesa para abrir a comanda
            </p>
          </div>
        )}
      </div>
    </div>
  );
}
